using PicPicker.App.Input;
using PicPicker.App.Services;
using PicPicker.App.ViewModels;
using PicPicker.Core.IO;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class IntroductionTests
{
    [Fact]
    public async Task The_first_start_shows_the_introduction_and_remembers_that_it_was_closed()
    {
        await using var harness = new WindowHarness();

        var starting = harness.Window.StartAsync(pathArgument: null);
        await Wait.UntilAsync(() => harness.Window.CurrentPage is ProjectSetupViewModel, "the project setup page");
        Assert.NotNull(harness.Window.Introduction);
        Assert.False(StoredSettings(harness).IsIntroductionSeen);

        Assert.True(harness.Window.Handle(new Shortcut(ShortcutAction.Escape)));
        await Wait.UntilAsync(() => harness.Window.Introduction is null, "the introduction to close");

        // Escape closed what lay on top and nothing more: the new project is still being set up.
        var setup = Assert.IsType<ProjectSetupViewModel>(harness.Window.CurrentPage);
        Assert.True(StoredSettings(harness).IsIntroductionSeen);

        setup.CancelCommand.Execute(null);
        await starting;
    }

    [Fact]
    public async Task Once_closed_the_introduction_only_comes_back_when_asked_for()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));

        harness.Window.ShowIntroductionCommand.Execute(null);
        Assert.NotNull(harness.Window.Introduction);
        Assert.True(harness.Window.Handle(new Shortcut(ShortcutAction.Confirm)));
        await Wait.UntilAsync(() => harness.Window.Introduction is null, "the introduction to close");

        await harness.RestartAsync();

        Assert.Null(harness.Window.Introduction);
    }

    [Fact]
    public async Task Starting_with_a_folder_shows_its_pictures_without_introduction_and_hints()
    {
        await using var harness = new WindowHarness();

        await harness.Window.StartAsync(harness.CreatePictures("camera", "a.jpg"));

        Assert.Null(harness.Window.Introduction);
        Assert.True(harness.Review.IsPreview);
        Assert.False(harness.Review.IsHintVisible);
        Assert.False(StoredSettings(harness).IsIntroductionSeen);
    }

    [Fact]
    public async Task While_the_introduction_is_shown_the_keys_do_not_reach_the_pictures_below()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        harness.Window.ShowIntroductionCommand.Execute(null);

        Assert.False(harness.Window.Handle(new Shortcut(ShortcutAction.Keep)));

        Assert.Equal(0, harness.Review.KeptCount);
    }

    private static AppSettings StoredSettings(WindowHarness harness)
    {
        return new AppSettingsStore(harness.SettingsPath, new PhysicalFileSystem()).Load();
    }
}
