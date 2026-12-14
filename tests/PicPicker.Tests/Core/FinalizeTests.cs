using PicPicker.Core.Model;
using PicPicker.Core.Projects;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public class FinalizeTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Assigning_creates_no_folders_until_the_project_is_finalized()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);

        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        await project.FlushAsync();

        Assert.Empty(Directory.GetDirectories(fixture.Target));
        Assert.Equal(1, project.PendingFinalizeChanges);
    }

    [Fact]
    public async Task Finalizing_creates_a_folder_per_recipient_and_copies_images_for_all_into_each_of_them()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        project.Project.ToggleAssignment(ProjectFixture.Key("b.jpg"), Recipient.AllId);

        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(["Ben", "Nora"], FolderNamesIn(fixture.Target));
        Assert.Equal(["Ben/b.jpg", "Nora/a.jpg", "Nora/b.jpg"], FilesBelow(fixture.Target));
        Assert.Equal(
            File.ReadAllBytes(Path.Combine(fixture.Camera, "a.jpg")),
            File.ReadAllBytes(Path.Combine(fixture.Target, "Nora", "a.jpg")));
    }

    [Fact]
    public async Task With_a_folder_for_all_images_for_all_go_only_into_that_folder()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        project.Project.ToggleAssignment(ProjectFixture.Key("b.jpg"), Recipient.AllId);
        project.Project.SetAllFolder("alle");

        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(["Ben", "Nora", "alle"], FolderNamesIn(fixture.Target));
        Assert.Equal(["Nora/a.jpg", "alle/b.jpg"], FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task Changing_where_images_for_all_go_moves_them_on_the_next_finalize()
    {
        await using var fixture = new ProjectFixture();
        var (project, _, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("b.jpg"), Recipient.AllId);
        await project.FinalizeAsync(progress: null, Cancellation);
        Assert.Equal(["Ben/b.jpg", "Nora/b.jpg"], FilesBelow(fixture.Target));

        project.Project.SetAllFolder("alle");
        await project.FinalizeAsync(progress: null, Cancellation);
        Assert.Equal(["alle/b.jpg"], FilesBelow(fixture.Target));

        project.Project.SetAllFolder(null);
        await project.FinalizeAsync(progress: null, Cancellation);
        Assert.Equal(["Ben/b.jpg", "Nora/b.jpg"], FilesBelow(fixture.Target));
        Assert.Equal(["Ben", "Nora"], FolderNamesIn(fixture.Target));
    }

    [Fact]
    public async Task The_choice_of_a_folder_for_all_survives_closing_and_reopening_the_project()
    {
        await using var fixture = new ProjectFixture();
        var (project, _, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.SetAllFolder("alle");
        await project.FlushAsync();

        var reopened = await fixture.ReopenAsync();

        Assert.Equal("alle", reopened.Project.Snapshot.AllFolder);
    }

    [Fact]
    public async Task An_image_for_all_follows_recipients_that_are_added_or_deleted_later()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("b.jpg"), Recipient.AllId);
        await project.FinalizeAsync(progress: null, Cancellation);

        project.Project.RemoveRecipient(nora.Id);
        project.Project.AddRecipient("Mama", "heart");
        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(["Ben/b.jpg", "Mama/b.jpg"], FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task An_image_for_all_goes_nowhere_as_long_as_there_are_no_recipients()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), Recipient.AllId);

        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Empty(FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task Changing_an_assignment_moves_the_image_to_the_new_folder_on_the_next_finalize()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, ben) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), ben.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(["Ben/a.jpg"], FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task An_image_assigned_to_several_recipients_is_copied_into_the_folder_of_each()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, ben) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), ben.Id);

        var report = await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(2, report.Copied);
        Assert.Equal(["Ben/a.jpg", "Nora/a.jpg"], FilesBelow(fixture.Target));
        Assert.Equal(
            StringSet.Of("Ben/a.jpg", "Nora/a.jpg"),
            project.Project.Snapshot.StateOf(ProjectFixture.Key("a.jpg")).FinalCopies);
        Assert.Equal(0, project.PendingFinalizeChanges);
    }

    [Fact]
    public async Task Taking_one_of_several_recipients_away_removes_only_that_copy()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, ben) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), ben.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        var report = await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal((0, 1), (report.Copied, report.Removed));
        Assert.Equal(["Ben/a.jpg"], FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task Deleting_one_of_several_recipients_keeps_the_other_assignments()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, ben) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), ben.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        project.Project.RemoveRecipient(nora.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(StringSet.Of(ben.Id), project.Project.Snapshot.StateOf(ProjectFixture.Key("a.jpg")).AssignedTo);
        Assert.Equal(["Ben/a.jpg"], FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task All_stands_alone_and_replaces_or_is_replaced_by_recipients()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, ben) = await CreateProjectWithTwoRecipientsAsync(fixture);
        var key = ProjectFixture.Key("a.jpg");
        project.Project.ToggleAssignment(key, nora.Id);
        project.Project.ToggleAssignment(key, ben.Id);

        project.Project.ToggleAssignment(key, Recipient.AllId);
        Assert.Equal(StringSet.Of(Recipient.AllId), project.Project.Snapshot.StateOf(key).AssignedTo);

        project.Project.ToggleAssignment(key, ben.Id);
        Assert.Equal(StringSet.Of(ben.Id), project.Project.Snapshot.StateOf(key).AssignedTo);

        project.Project.ToggleAssignment(key, ben.Id);
        Assert.True(project.Project.Snapshot.StateOf(key).AssignedTo.IsEmpty);
    }

    [Fact]
    public async Task Rejecting_or_unassigning_an_image_removes_it_from_its_folder()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        project.Project.ToggleAssignment(ProjectFixture.Key("b.jpg"), nora.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Reject);
        project.Project.ClearAssignments(ProjectFixture.Key("b.jpg"));
        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Empty(FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task Renaming_a_recipient_moves_its_images_and_deletes_the_old_folder()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        project.Project.UpdateRecipient(nora.Id, "Mama", nora.Icon);
        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(["Ben", "Mama"], FolderNamesIn(fixture.Target));
        Assert.Equal(["Mama/a.jpg"], FilesBelow(fixture.Target));
    }

    [Fact]
    public async Task Deleting_a_recipient_removes_its_assignments_and_its_folder_but_no_foreign_files()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);
        await project.FinalizeAsync(progress: null, Cancellation);
        var foreign = fixture.Folder.CreateFile("target/Nora/notes.txt");

        project.Project.RemoveRecipient(nora.Id);
        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.True(project.Project.Snapshot.StateOf(ProjectFixture.Key("a.jpg")).AssignedTo.IsEmpty);
        Assert.True(File.Exists(foreign));
        Assert.False(File.Exists(Path.Combine(fixture.Target, "Nora", "a.jpg")));
    }

    [Fact]
    public async Task Finalizing_leaves_the_flat_selection_untouched()
    {
        await using var fixture = new ProjectFixture();
        var (project, nora, _) = await CreateProjectWithTwoRecipientsAsync(fixture);
        await project.SaveSelectionAsync(progress: null, Cancellation);
        project.Project.ToggleAssignment(ProjectFixture.Key("a.jpg"), nora.Id);

        await project.FinalizeAsync(progress: null, Cancellation);

        Assert.Equal(["Nora/a.jpg", "a.jpg", "b.jpg"], FilesBelow(fixture.Target));
    }

    private static async Task<(OpenProject Project, Recipient Nora, Recipient Ben)> CreateProjectWithTwoRecipientsAsync(ProjectFixture fixture)
    {
        fixture.Folder.CreateFile("camera/a.jpg");
        fixture.Folder.CreateFile("camera/b.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        project.Project.SetDecision(ProjectFixture.Key("b.jpg"), Decision.Keep);

        var nora = project.Project.AddRecipient("Nora", "cat");
        var ben = project.Project.AddRecipient("Ben", "rocket");
        return (project, nora, ben);
    }

    private static List<string> FolderNamesIn(string folder)
    {
        return Directory.GetDirectories(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList()!;
    }

    /// <summary>Lists all image copies below the folder, relative to it and with "/" separators.</summary>
    private static List<string> FilesBelow(string folder)
    {
        return Directory.EnumerateFiles(folder, "*.jpg", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal)
            .ToList();
    }
}
