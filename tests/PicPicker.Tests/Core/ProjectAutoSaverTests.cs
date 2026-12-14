using PicPicker.Core.Model;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public class ProjectAutoSaverTests
{
    [Fact]
    public async Task A_change_that_cannot_be_written_is_reported_and_written_once_the_disk_is_back()
    {
        var fileSystem = new FailingWriteFileSystem();
        await using var fixture = new ProjectFixture(fileSystem);
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();

        fileSystem.WriteFailure = new IOException("The disk is gone.");
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        var error = await project.FlushAsync();

        Assert.Equal("The disk is gone.", error?.Detail);
        Assert.DoesNotContain("keep", File.ReadAllText(fixture.ProjectFilePath), StringComparison.Ordinal);

        fileSystem.WriteFailure = null;

        Assert.Null(await project.FlushAsync());
        Assert.Contains("keep", File.ReadAllText(fixture.ProjectFilePath), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failure_nobody_expected_neither_passes_for_saved_nor_ends_the_saving()
    {
        var fileSystem = new FailingWriteFileSystem();
        await using var fixture = new ProjectFixture(fileSystem);
        fixture.Folder.CreateFile("camera/a.jpg");
        fixture.Folder.CreateFile("camera/b.jpg");
        var project = await fixture.CreateAsync();

        fileSystem.WriteFailure = new InvalidOperationException("Something else entirely.");
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        var error = await project.FlushAsync();

        Assert.Equal(fixture.ProjectFilePath, error?.Path);
        Assert.Equal("Something else entirely.", error?.Detail);

        fileSystem.WriteFailure = null;
        project.Project.SetDecision(ProjectFixture.Key("b.jpg"), Decision.Reject);

        Assert.Null(await project.FlushAsync());
        var reopened = await fixture.ReopenAsync();
        Assert.Equal(Decision.Keep, reopened.Project.Snapshot.StateOf(ProjectFixture.Key("a.jpg")).Decision);
        Assert.Equal(Decision.Reject, reopened.Project.Snapshot.StateOf(ProjectFixture.Key("b.jpg")).Decision);
    }
}
