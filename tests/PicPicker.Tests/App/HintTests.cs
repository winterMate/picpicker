using PicPicker.App.Input;
using PicPicker.App.Services;
using PicPicker.App.ViewModels;
using PicPicker.Core.IO;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class HintTests
{
    [Fact]
    public async Task The_hint_on_deciding_gives_way_to_the_one_on_undoing_once_the_user_has_decided()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg", "c.jpg"));
        var review = harness.Review;
        Assert.True(review.IsHintVisible);
        Assert.Equal(harness.Texts.Text("Hint_Decide"), review.HintText);

        review.KeepCommand.Execute(null);

        var undo = ShortcutHelp.WithCommandKey(harness.Texts, "Z");
        Assert.Equal(harness.Texts.Format("Hint_Undo", ("undo", undo)), review.HintText);

        review.UndoCommand.Execute(null);

        Assert.False(review.IsHintVisible);
        Assert.Equal(string.Empty, review.HintText);
    }

    [Fact]
    public async Task A_hint_that_was_acknowledged_stays_away_after_a_restart()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg"));

        harness.Review.AcknowledgeHintCommand.Execute(null);

        Assert.False(harness.Review.IsHintVisible);
        Assert.Equal(["Decide"], StoredSettings(harness).SeenHints);

        await harness.RestartAsync();
        await harness.Window.OpenRecentProjectCommand.ExecuteAsync(harness.Window.RecentProjects[0]);

        Assert.False(harness.Review.IsHintVisible);
    }

    [Fact]
    public async Task Switching_the_hints_off_hides_them_all_until_the_introduction_is_opened_again()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg", "c.jpg"));
        var review = harness.Review;

        review.SwitchHintsOffCommand.Execute(null);
        review.KeepCommand.Execute(null);

        Assert.False(review.IsHintVisible);
        Assert.True(StoredSettings(harness).AreHintsOff);

        harness.Window.ShowIntroductionCommand.Execute(null);
        harness.Window.Handle(new Shortcut(ShortcutAction.Escape));
        await Wait.UntilAsync(() => harness.Window.Introduction is null, "the introduction to close");

        Assert.Equal(harness.Texts.Text("Hint_Decide"), review.HintText);
        Assert.False(StoredSettings(harness).AreHintsOff);
    }

    [Fact]
    public async Task The_overview_explains_saving_until_the_selection_is_saved()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        var review = harness.Review;

        review.KeepCommand.Execute(null);

        Assert.True(review.IsOverviewVisible);
        Assert.Equal(harness.Texts.Text("Hint_Save"), review.HintText);

        await review.SaveSelectionCommand.ExecuteAsync(null);

        Assert.False(review.IsHintVisible);
    }

    [Fact]
    public async Task Refining_is_explained_until_the_first_picture_is_decided_there()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg"));
        var review = harness.Review;
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);

        review.ShowRefiningCommand.Execute(null);

        Assert.Equal(harness.Texts.Text("Hint_Refine"), review.HintText);

        review.RejectCommand.Execute(null);

        Assert.NotEqual(harness.Texts.Text("Hint_Refine"), review.HintText);
        Assert.Contains("Refine", StoredSettings(harness).SeenHints);
    }

    [Fact]
    public void Stored_names_that_no_hint_has_are_ignored()
    {
        var hints = new HintMemory(["Decide", "Nonsense", "7"], isOff: false);

        Assert.Equal(["Decide"], hints.SeenNames);
        Assert.False(hints.IsWanted(Hint.Decide));
        Assert.True(hints.IsWanted(Hint.Save));
    }

    private static AppSettings StoredSettings(WindowHarness harness)
    {
        return new AppSettingsStore(harness.SettingsPath, new PhysicalFileSystem()).Load();
    }
}
