using PicPicker.Core.Model;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public class SourceFolderTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Images_of_an_added_source_folder_are_open()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        fixture.Folder.CreateFile("phone/b.jpg");
        var project = await fixture.CreateAsync(fixture.Camera);

        project.Project.SetSourceFolders([fixture.Camera, fixture.Phone]);
        await project.ScanAsync(progress: null, Cancellation);

        Assert.Equal(new ProjectStatistics(Total: 2, Kept: 0, Rejected: 0), project.Statistics);
    }

    [Fact]
    public async Task Images_of_a_removed_source_folder_are_passed_over_but_their_copies_stay_known()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        fixture.Folder.CreateFile("phone/b.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        await project.SaveSelectionAsync(progress: null, Cancellation);

        project.Project.SetSourceFolders([fixture.Phone]);
        await project.ScanAsync(progress: null, Cancellation);
        await project.FlushAsync();

        Assert.Equal(["b.jpg"], project.Catalog.Images.Select(image => image.Key.RelativePath));
        var reopened = await fixture.ReopenAsync();
        Assert.Equal("a.jpg", reopened.Project.Snapshot.StateOf(ProjectFixture.Key("a.jpg")).SelectionCopy);
    }

    [Fact]
    public async Task Adding_a_removed_source_folder_again_brings_its_decisions_back()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        project.Project.SetSourceFolders([fixture.Phone]);

        project.Project.SetSourceFolders([fixture.Phone, fixture.Camera]);
        await project.ScanAsync(progress: null, Cancellation);

        Assert.Equal(1, project.Statistics.Kept);
        Assert.Equal(["s2", "s1"], project.Project.ActiveSources.Select(source => source.Id));
    }

    [Fact]
    public async Task A_removed_source_folder_without_any_decisions_is_forgotten()
    {
        await using var fixture = new ProjectFixture();
        var project = await fixture.CreateAsync();

        project.Project.SetSourceFolders([fixture.Phone]);

        Assert.Equal(["s2"], project.Project.Snapshot.Sources.Select(source => source.Id));
    }

    [Fact]
    public async Task Decisions_survive_when_a_source_folder_is_moved_and_relocated()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        var movedCamera = fixture.Folder.PathOf("camera-moved");
        Directory.Move(fixture.Camera, movedCamera);

        project.Project.RelocateSourceFolder("s1", movedCamera);
        await project.ScanAsync(progress: null, Cancellation);

        Assert.Equal(1, project.Statistics.Kept);
    }
}
