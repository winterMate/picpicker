using System.Text.Json;
using PicPicker.Core.Model;
using PicPicker.Core.Projects;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public class ProjectLifecycleTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creating_a_project_writes_a_json_project_file_listing_all_source_folders()
    {
        await using var fixture = new ProjectFixture();
        var third = fixture.Folder.CreateFolder("scans");

        await fixture.CreateAsync(fixture.Camera, fixture.Phone, third);

        using var document = JsonDocument.Parse(File.ReadAllText(fixture.ProjectFilePath));
        var paths = document.RootElement.GetProperty("sources").EnumerateArray().Select(source => source.GetProperty("path").GetString());
        Assert.Equal([fixture.Camera, fixture.Phone, third], paths);
    }

    [Fact]
    public async Task Creating_a_project_in_a_folder_that_already_has_one_does_not_overwrite_it()
    {
        await using var fixture = new ProjectFixture();
        await fixture.CreateAsync();
        var existing = File.ReadAllText(fixture.ProjectFilePath);

        var second = await fixture.Service.CreateAsync(new NewProjectRequest("Other", [fixture.Phone], fixture.Target), TestContext.Current.CancellationToken);

        Assert.False(second.IsSuccess);
        Assert.Equal(existing, File.ReadAllText(fixture.ProjectFilePath));
    }

    [Fact]
    public async Task Creating_a_project_that_is_cancelled_writes_nothing()
    {
        await using var fixture = new ProjectFixture();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var creating = fixture.Service.CreateAsync(new NewProjectRequest("Cancelled", [fixture.Camera], fixture.Target), cancellation.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
        Assert.False(File.Exists(fixture.ProjectFilePath));
    }

    [Fact]
    public async Task Every_decision_and_assignment_reaches_the_project_file_without_an_explicit_save()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        var recipient = project.Project.AddRecipient("Nora", "cat");

        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), recipient.Id);
        await project.FlushAsync();

        using var document = JsonDocument.Parse(File.ReadAllText(fixture.ProjectFilePath));
        var image = document.RootElement.GetProperty("images")[0];
        Assert.Equal("keep", image.GetProperty("decision").GetString());
        Assert.Equal([recipient.Id], image.GetProperty("assignedTo").EnumerateArray().Select(id => id.GetString()));
    }

    [Fact]
    public async Task Reopening_a_project_restores_decisions_assignments_recipients_and_pending_changes()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        fixture.Folder.CreateFile("camera/b.jpg");
        fixture.Folder.CreateFile("camera/c.jpg");
        var project = await fixture.CreateAsync();
        var recipient = project.Project.AddRecipient("Nora", "cat");
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), recipient.Id);
        project.Project.SetDecision(ProjectFixture.Key("b.jpg"), Decision.Reject);
        project.Project.SetLastPosition(ProjectFixture.Key("b.jpg"));
        await project.FlushAsync();

        var reopened = await fixture.ReopenAsync();

        Assert.Equal(new ProjectStatistics(Total: 3, Kept: 1, Rejected: 1), reopened.Statistics);
        Assert.Equal(recipient, Assert.Single(reopened.Project.Snapshot.Recipients));
        Assert.Equal(StringSet.Of(recipient.Id), reopened.Project.Snapshot.StateOf(ProjectFixture.Key("a.jpg")).AssignedTo);
        Assert.Equal(ProjectFixture.Key("b.jpg"), reopened.Project.Snapshot.LastPosition);
        Assert.Equal(project.PendingSelectionChanges, reopened.PendingSelectionChanges);
        Assert.Equal(project.PendingFinalizeChanges, reopened.PendingFinalizeChanges);
    }

    [Fact]
    public async Task Images_added_since_the_last_time_are_open_and_vanished_ones_are_passed_over()
    {
        await using var fixture = new ProjectFixture();
        var vanishing = fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        await project.SaveSelectionAsync(progress: null, Cancellation);
        await project.FlushAsync();
        File.Delete(vanishing);
        fixture.Folder.CreateFile("camera/new.jpg");

        var reopened = await fixture.ReopenAsync();

        Assert.Equal(new ProjectStatistics(Total: 1, Kept: 0, Rejected: 0), reopened.Statistics);
        Assert.Equal("a.jpg", reopened.Project.Snapshot.StateOf(ProjectFixture.Key("a.jpg")).SelectionCopy);
        Assert.Equal(0, reopened.PendingSelectionChanges);
    }

    [Fact]
    public async Task Two_projects_keep_separate_states()
    {
        await using var first = new ProjectFixture();
        await using var second = new ProjectFixture();
        first.Folder.CreateFile("camera/a.jpg");
        second.Folder.CreateFile("camera/a.jpg");
        var firstProject = await first.CreateAsync();
        var secondProject = await second.CreateAsync();

        firstProject.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        secondProject.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Reject);
        await firstProject.FlushAsync();
        await secondProject.FlushAsync();

        Assert.Equal(1, (await first.ReopenAsync()).Statistics.Kept);
        Assert.Equal(1, (await second.ReopenAsync()).Statistics.Rejected);
    }

    [Fact]
    public async Task A_moved_target_folder_still_opens_as_the_same_project()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        await project.SaveSelectionAsync(progress: null, Cancellation);
        await project.FlushAsync();
        var movedTarget = fixture.Folder.PathOf("moved");
        Directory.Move(fixture.Target, movedTarget);

        var opened = await fixture.Service.OpenAsync(Path.Combine(movedTarget, "picpicker-project.json"), TestContext.Current.CancellationToken);
        await opened.Value!.ScanAsync(progress: null, Cancellation);

        Assert.Equal(movedTarget, opened.Value.TargetFolder);
        Assert.Equal(0, opened.Value.PendingSelectionChanges);
    }

    [Fact]
    public async Task Rapid_changes_all_end_up_in_the_project_file()
    {
        await using var fixture = new ProjectFixture();
        for (var index = 0; index < 200; index++)
        {
            fixture.Folder.CreateFile($"camera/img{index}.jpg");
        }

        var project = await fixture.CreateAsync();
        foreach (var image in project.Catalog.Images)
        {
            project.Project.SetDecision(image.Key, Decision.Keep);
        }

        Assert.Null(await project.FlushAsync());

        Assert.Equal(200, (await fixture.ReopenAsync()).Statistics.Kept);
    }
}
