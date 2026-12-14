using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public class ImageScannerTests
{
    [Fact]
    public async Task Images_of_all_source_folders_are_listed_once_in_the_defined_order()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/day2/b.jpg");
        fixture.Folder.CreateFile("camera/day1/img10.JPG");
        fixture.Folder.CreateFile("camera/day1/img2.jpeg");
        fixture.Folder.CreateFile("camera/a.png");
        fixture.Folder.CreateFile("phone/z.heic");
        fixture.Folder.CreateFile("phone/sub/y.webp");

        var project = await fixture.CreateAsync();

        var listed = project.Catalog.Images.Select(image => $"{image.Key.SourceId}:{image.Key.RelativePath}");
        Assert.Equal(
            ["s1:a.png", "s1:day1/img2.jpeg", "s1:day1/img10.JPG", "s1:day2/b.jpg", "s2:sub/y.webp", "s2:z.heic"],
            listed);
    }

    [Fact]
    public async Task A_file_reachable_through_two_source_folders_is_listed_once()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/day1/a.jpg");

        var project = await fixture.CreateAsync(fixture.Camera, fixture.Folder.PathOf("camera/day1"));

        Assert.Single(project.Catalog.Images);
    }

    [Fact]
    public async Task Hidden_entries_and_other_file_types_are_ignored()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/visible.jpg");
        fixture.Folder.CreateFile("camera/.hidden.jpg");
        fixture.Folder.CreateFile("camera/.thumbnails/small.jpg");
        fixture.Folder.CreateFile("camera/notes.txt");
        fixture.Folder.CreateFile("camera/video.mp4");

        var project = await fixture.CreateAsync();

        Assert.Equal(["visible.jpg"], project.Catalog.Images.Select(image => image.Key.RelativePath));
    }

    [Fact]
    public async Task A_target_folder_inside_a_source_folder_is_skipped()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        fixture.Folder.CreateFile("camera/selection/copy.jpg");
        var target = fixture.Folder.PathOf("camera/selection");
        var created = await fixture.Service.CreateAsync(new("Nested", [fixture.Camera], target), TestContext.Current.CancellationToken);

        await created.Value!.ScanAsync(progress: null, TestContext.Current.CancellationToken);

        Assert.Equal(["a.jpg"], created.Value.Catalog.Images.Select(image => image.Key.RelativePath));
    }

    [Fact]
    public async Task A_missing_source_folder_is_reported_and_the_others_are_still_read()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("phone/a.jpg");
        Directory.Delete(fixture.Camera);

        var project = await fixture.CreateAsync();

        Assert.Equal(["s1"], project.Catalog.UnreadableSources.Select(source => source.Id));
        Assert.Single(project.Catalog.Images);
    }
}
