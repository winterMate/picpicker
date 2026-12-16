using PicPicker.App.Services;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class ErrorHandlingTests
{
    [Fact]
    public async Task Work_nobody_awaits_hands_its_failure_on_instead_of_losing_it()
    {
        var failures = new List<Exception>();
        var work = new TaskCompletionSource();

        work.Task.Forget(failures.Add);
        work.SetException(new InvalidOperationException("It broke."));
        await Wait.UntilAsync(() => failures.Count > 0, "the failure to be handed on");

        Assert.Equal("It broke.", Assert.Single(failures).Message);
    }

    [Fact]
    public async Task Work_nobody_awaits_may_be_cancelled_without_that_counting_as_a_failure()
    {
        var failures = new List<Exception>();
        var cancelled = Task.FromCanceled(new CancellationToken(canceled: true));
        var finished = Task.CompletedTask;

        cancelled.Forget(failures.Add);
        finished.Forget(failures.Add);
        await Task.Yield();

        Assert.Empty(failures);
    }

    [Fact]
    public void The_error_log_notes_when_what_happened_and_in_which_version()
    {
        using var folder = new TemporaryFolder();
        var path = folder.PathOf("logs/picpicker.log");
        var log = new FileErrorLog(path, FixedClock.Default);

        log.Write("While opening the project.", new InvalidOperationException("It broke."));

        var entry = File.ReadAllText(path);
        Assert.StartsWith($"{FixedClock.Default.GetUtcNow():yyyy-MM-dd}", entry, StringComparison.Ordinal);
        Assert.Contains($"PicPicker {AppVersion.Current}", entry, StringComparison.Ordinal);
        Assert.Contains("While opening the project.", entry, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException: It broke.", entry, StringComparison.Ordinal);
    }

    [Fact]
    public void A_full_error_log_becomes_the_previous_one_so_that_it_never_grows_without_end()
    {
        using var folder = new TemporaryFolder();
        var path = folder.PathOf("picpicker.log");
        File.WriteAllText(path, new string('x', 1024 * 1024 + 1));
        var log = new FileErrorLog(path, FixedClock.Default);

        log.Write("A new entry.");

        Assert.StartsWith("xxx", File.ReadAllText(path + ".1"), StringComparison.Ordinal);
        Assert.DoesNotContain("xxx", File.ReadAllText(path), StringComparison.Ordinal);
        Assert.Contains("A new entry.", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void An_error_log_that_cannot_be_written_does_not_become_the_next_failure()
    {
        using var folder = new TemporaryFolder();
        var fileInTheWay = folder.CreateFile("not-a-folder");
        var log = new FileErrorLog(Path.Combine(fileInTheWay, "picpicker.log"), FixedClock.Default);

        log.Write("Nobody will read this.");

        Assert.False(Directory.Exists(fileInTheWay));
    }

    [Fact]
    public void Settings_survive_being_stored_and_read_again()
    {
        using var folder = new TemporaryFolder();
        var store = new AppSettingsStore(folder.PathOf("settings/settings.json"), new PicPicker.Core.IO.PhysicalFileSystem());
        var settings = new AppSettings
        {
            Language = "de",
            WindowWidth = 1200,
            WindowHeight = 800,
            IsWindowMaximized = true,
            IsIntroductionSeen = true,
            AreHintsOff = true,
            SeenHints = ["Decide", "Save"],
            RecentProjects = [new RecentProject("/pictures/picpicker-project.json", "Urlaub", FixedClock.Default.GetUtcNow(), 3, 2, 1)],
        };

        store.Save(settings);
        var read = store.Load();

        Assert.Equal(settings with { RecentProjects = [], SeenHints = [] }, read with { RecentProjects = [], SeenHints = [] });
        Assert.Equal(settings.RecentProjects, read.RecentProjects);
        Assert.Equal(settings.SeenHints, read.SeenHints);
        Assert.Contains("\"recentProjects\"", File.ReadAllText(folder.PathOf("settings/settings.json")), StringComparison.Ordinal);
    }
}
