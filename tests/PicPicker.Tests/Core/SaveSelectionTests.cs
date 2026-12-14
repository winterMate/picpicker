using PicPicker.Core.Model;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.Core;

public class SaveSelectionTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Deciding_copies_nothing_until_the_selection_is_saved()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();

        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        await project.FlushAsync();

        Assert.Equal([fixture.ProjectFilePath], Directory.GetFileSystemEntries(fixture.Target));
        Assert.Equal(1, project.PendingSelectionChanges);
    }

    [Fact]
    public async Task Saving_copies_kept_images_byte_for_byte_and_no_rejected_ones()
    {
        await using var fixture = new ProjectFixture();
        var kept = fixture.Folder.CreateFile("camera/kept.jpg");
        fixture.Folder.CreateFile("camera/rejected.jpg");
        fixture.Folder.CreateFile("camera/open.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("kept.jpg"), Decision.Keep);
        project.Project.SetDecision(ProjectFixture.Key("rejected.jpg"), Decision.Reject);

        var report = await project.SaveSelectionAsync(progress: null, Cancellation);

        Assert.Equal(1, report.Copied);
        Assert.Empty(report.Failures);
        Assert.Equal(File.ReadAllBytes(kept), File.ReadAllBytes(Path.Combine(fixture.Target, "kept.jpg")));
        Assert.False(File.Exists(Path.Combine(fixture.Target, "rejected.jpg")));
        Assert.False(File.Exists(Path.Combine(fixture.Target, "open.jpg")));
        Assert.Equal(0, project.PendingSelectionChanges);
    }

    [Fact]
    public async Task A_copy_keeps_the_modification_time_of_the_original()
    {
        await using var fixture = new ProjectFixture();
        var original = fixture.Folder.CreateFile("camera/a.jpg");
        var takenAt = new DateTime(2020, 5, 17, 14, 30, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(original, takenAt);
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);

        await project.SaveSelectionAsync(progress: null, Cancellation);

        Assert.Equal(takenAt, File.GetLastWriteTimeUtc(Path.Combine(fixture.Target, "a.jpg")));
    }

    [Fact]
    public async Task Rejecting_a_saved_image_removes_its_copy_on_the_next_save()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        await project.SaveSelectionAsync(progress: null, Cancellation);

        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Reject);
        var report = await project.SaveSelectionAsync(progress: null, Cancellation);

        Assert.Equal(1, report.Removed);
        Assert.False(File.Exists(Path.Combine(fixture.Target, "a.jpg")));
    }

    [Fact]
    public async Task Two_kept_images_with_the_same_file_name_both_end_up_in_the_target_folder()
    {
        await using var fixture = new ProjectFixture();
        var fromCamera = fixture.Folder.CreateFile("camera/holiday.jpg");
        var fromPhone = fixture.Folder.CreateFile("phone/holiday.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("holiday.jpg", "s1"), Decision.Keep);
        project.Project.SetDecision(ProjectFixture.Key("holiday.jpg", "s2"), Decision.Keep);

        await project.SaveSelectionAsync(progress: null, Cancellation);

        string[] originals = [File.ReadAllText(fromCamera), File.ReadAllText(fromPhone)];
        string[] copies =
        [
            File.ReadAllText(Path.Combine(fixture.Target, "holiday.jpg")),
            File.ReadAllText(Path.Combine(fixture.Target, "holiday_2.jpg")),
        ];
        Assert.Equal(originals.Order(), copies.Order());
    }

    [Fact]
    public async Task A_file_that_was_already_in_the_target_folder_is_neither_overwritten_nor_removed()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var foreign = fixture.Folder.CreateFile("target/A.JPG");
        var foreignContent = File.ReadAllText(foreign);
        var project = await fixture.ReopenOrCreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        await project.SaveSelectionAsync(progress: null, Cancellation);

        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Reject);
        await project.SaveSelectionAsync(progress: null, Cancellation);

        Assert.Equal(foreignContent, File.ReadAllText(foreign));
        Assert.False(File.Exists(Path.Combine(fixture.Target, "a_2.jpg")));
    }

    [Fact]
    public async Task One_failing_copy_does_not_stop_the_others_and_stays_pending()
    {
        var fileSystem = new FailingCopyFileSystem("broken.jpg");
        await using var fixture = new ProjectFixture(fileSystem);
        fixture.Folder.CreateFile("camera/broken.jpg");
        fixture.Folder.CreateFile("camera/fine.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("broken.jpg"), Decision.Keep);
        project.Project.SetDecision(ProjectFixture.Key("fine.jpg"), Decision.Keep);

        var report = await project.SaveSelectionAsync(progress: null, Cancellation);

        Assert.Single(report.Failures);
        Assert.True(File.Exists(Path.Combine(fixture.Target, "fine.jpg")));
        Assert.Equal(1, project.PendingSelectionChanges);

        fileSystem.IsFailing = false;
        await project.SaveSelectionAsync(progress: null, Cancellation);
        Assert.True(File.Exists(Path.Combine(fixture.Target, "broken.jpg")));
    }

    [Fact]
    public async Task A_copy_deleted_by_hand_is_restored_on_the_next_save()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        await project.SaveSelectionAsync(progress: null, Cancellation);
        File.Delete(Path.Combine(fixture.Target, "a.jpg"));

        await project.SaveSelectionAsync(progress: null, Cancellation);

        Assert.True(File.Exists(Path.Combine(fixture.Target, "a.jpg")));
    }

    [Fact]
    public async Task Cancelling_keeps_what_was_copied_so_far_as_copied()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        fixture.Folder.CreateFile("camera/b.jpg");
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("a.jpg"), Decision.Keep);
        project.Project.SetDecision(ProjectFixture.Key("b.jpg"), Decision.Keep);
        using var cancellation = new CancellationTokenSource();
        var cancelAfterFirst = new CancelOnFirstReport(cancellation);

        var report = await project.SaveSelectionAsync(cancelAfterFirst, cancellation.Token);

        Assert.True(report.WasCancelled);
        Assert.Equal(report.Copied, Directory.GetFiles(fixture.Target, "*.jpg").Length);
        Assert.Equal(2 - report.Copied, project.PendingSelectionChanges);
    }

    [Fact]
    public async Task The_source_folders_are_unchanged_after_a_complete_run()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/day1/a.jpg");
        fixture.Folder.CreateFile("camera/b.jpg");
        fixture.Folder.CreateFile("phone/c.jpg");
        var before = DescribeSources(fixture);
        var project = await fixture.CreateAsync();
        project.Project.SetDecision(ProjectFixture.Key("day1/a.jpg"), Decision.Keep);
        project.Project.SetDecision(ProjectFixture.Key("b.jpg"), Decision.Reject);
        project.Project.SetDecision(ProjectFixture.Key("c.jpg", "s2"), Decision.Keep);
        project.Project.ToggleAssignment(ProjectFixture.Key("c.jpg", "s2"), Recipient.AllId);

        await project.SaveSelectionAsync(progress: null, Cancellation);
        await project.FinalizeAsync(progress: null, Cancellation);
        await project.FlushAsync();

        Assert.Equal(before, DescribeSources(fixture));
    }

    private static List<string> DescribeSources(ProjectFixture fixture)
    {
        return new[] { fixture.Camera, fixture.Phone }
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal)
            .Select(path => $"{path}|{File.GetLastWriteTimeUtc(path):O}|{File.ReadAllText(path)}")
            .ToList();
    }

    /// <summary>Cancels as soon as the first image has been handled.</summary>
    private sealed class CancelOnFirstReport(CancellationTokenSource cancellation) : IProgress<PicPicker.Core.Copying.CopyProgress>
    {
        public void Report(PicPicker.Core.Copying.CopyProgress value)
        {
            if (value.Completed >= 1)
            {
                cancellation.Cancel();
            }
        }
    }
}
