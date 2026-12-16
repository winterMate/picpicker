using PicPicker.App.Services;
using PicPicker.App.ViewModels;
using PicPicker.Core.IO;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class AppSettingsStoreTests
{
    [Fact]
    public void Settings_written_by_an_older_version_lack_nothing_after_loading()
    {
        using var folder = new TemporaryFolder();
        var path = folder.PathOf("settings.json");
        File.WriteAllText(path, """{ "language": "de", "windowWidth": 1320 }""");

        var settings = new AppSettingsStore(path, new PhysicalFileSystem()).Load();

        Assert.Equal("de", settings.Language);
        Assert.Empty(settings.RecentProjects);
        Assert.Empty(settings.SeenHints);
    }

    [Fact]
    public void Lists_stored_as_null_are_read_as_empty()
    {
        using var folder = new TemporaryFolder();
        var path = folder.PathOf("settings.json");
        File.WriteAllText(path, """{ "recentProjects": null, "seenHints": null }""");

        var settings = new AppSettingsStore(path, new PhysicalFileSystem()).Load();

        Assert.Empty(settings.RecentProjects);
        Assert.Empty(settings.SeenHints);
    }

    [Fact]
    public async Task The_application_starts_with_settings_written_before_there_were_hints()
    {
        await using var harness = new WindowHarness();
        Directory.CreateDirectory(Path.GetDirectoryName(harness.SettingsPath)!);
        await File.WriteAllTextAsync(harness.SettingsPath, """{ "language": "de", "isIntroductionSeen": true }""", TestContext.Current.CancellationToken);

        // Without a project to continue, starting leads to the setup of a new one and waits there.
        var starting = harness.RestartAsync();
        await Wait.UntilAsync(() => starting.IsCompleted || harness.Window.CurrentPage is ProjectSetupViewModel, "the project setup page");
        Assert.IsType<ProjectSetupViewModel>(harness.Window.CurrentPage).CancelCommand.Execute(null);
        await starting;
    }
}
