using PicPicker.App.Input;
using PicPicker.App.ViewModels;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

/// <summary>
/// Starting with a folder or a file shows its pictures at once; a project is only asked for
/// when the user starts to decide.
/// </summary>
public class PreviewTests
{
    [Fact]
    public async Task Starting_with_a_folder_shows_its_pictures_without_creating_anything()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg", "b.jpg", "c.jpg");

        await harness.Window.StartAsync(camera);

        var review = harness.Review;
        Assert.True(review.IsPreview);
        Assert.Equal(("Preview – no project yet", "a.jpg", "1 / 3"), (review.ModeText, review.FileName, review.PositionText));
        review.NextCommand.Execute(null);
        review.NextCommand.Execute(null);
        review.PreviousCommand.Execute(null);
        Assert.Equal("b.jpg", review.FileName);
        Assert.Equal("camera – PicPicker", harness.Window.WindowTitle);
        Assert.Empty(harness.Window.RecentProjects);
        Assert.Equal(["a.jpg", "b.jpg", "c.jpg"], FileNamesIn(camera));
    }

    [Fact]
    public async Task Starting_with_a_picture_shows_the_folder_it_lies_in_beginning_with_that_picture()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg", "b.jpg", "c.jpg");

        await harness.Window.StartAsync(Path.Combine(camera, "b.jpg"));

        Assert.True(harness.Review.IsPreview);
        Assert.Equal(("b.jpg", "2 / 3"), (harness.Review.FileName, harness.Review.PositionText));
    }

    [Fact]
    public async Task Starting_with_a_file_that_is_no_picture_still_shows_the_pictures_of_its_folder()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg", "notes.txt");

        await harness.Window.StartAsync(Path.Combine(camera, "notes.txt"));

        Assert.Equal(("a.jpg", "1 / 1"), (harness.Review.FileName, harness.Review.PositionText));
    }

    [Fact]
    public async Task The_first_decision_asks_for_a_project_and_is_carried_out_once_it_exists()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg", "b.jpg", "c.jpg");
        await harness.Window.StartAsync(camera);
        harness.Review.NextCommand.Execute(null);

        harness.Review.KeepCommand.Execute(null);

        var setup = await SetupPageAsync(harness);
        Assert.True(setup.HasHint);
        Assert.Equal([camera], setup.SourceFolders.Select(folder => folder.Path));
        Assert.False(setup.CanConfirm);

        await ChooseTargetAndConfirmAsync(harness, setup, "selection", review => review.KeptCount == 1);

        var review = harness.Review;
        Assert.False(review.IsPreview);
        Assert.Equal((1, 0, 2), (review.KeptCount, review.RejectedCount, review.OpenCount));
        Assert.Equal("c.jpg", review.FileName);
        review.PreviousCommand.Execute(null);
        Assert.True(review.IsKept);
        Assert.True(File.Exists(harness.Folder.PathOf("selection/picpicker-project.json")));
        Assert.Equal("selection", Assert.Single(harness.Window.RecentProjects).Name);
    }

    [Fact]
    public async Task Rejecting_in_the_preview_is_carried_out_as_well()
    {
        await using var harness = new WindowHarness();
        await harness.Window.StartAsync(harness.CreatePictures("camera", "a.jpg", "b.jpg"));

        harness.Review.RejectCommand.Execute(null);
        await ChooseTargetAndConfirmAsync(harness, await SetupPageAsync(harness), "selection", review => review.RejectedCount == 1);

        Assert.Equal((0, 1, 1), (harness.Review.KeptCount, harness.Review.RejectedCount, harness.Review.OpenCount));
    }

    [Fact]
    public async Task Cancelling_the_project_returns_to_the_same_picture_with_nothing_decided()
    {
        await using var harness = new WindowHarness();
        await harness.Window.StartAsync(harness.CreatePictures("camera", "a.jpg", "b.jpg"));
        var preview = harness.Review;
        preview.NextCommand.Execute(null);

        preview.KeepCommand.Execute(null);
        var setup = await SetupPageAsync(harness);
        setup.CancelCommand.Execute(null);
        await Wait.UntilAsync(() => ReferenceEquals(harness.Window.CurrentPage, preview), "the preview to come back");

        Assert.True(preview.IsPreview);
        Assert.Equal(("b.jpg", 0, 2), (preview.FileName, preview.KeptCount, preview.OpenCount));
    }

    [Fact]
    public async Task Every_interaction_that_needs_a_project_asks_for_one_by_button_menu_or_key()
    {
        await using var harness = new WindowHarness();
        await harness.Window.StartAsync(harness.CreatePictures("camera", "a.jpg"));
        var preview = harness.Review;

        foreach (var step in new Action[]
        {
            () => preview.ShowAssigningCommand.Execute(null),
            () => preview.ToggleRefineCommand.Execute(null),
            () => preview.SaveSelectionCommand.Execute(null),
            () => preview.ShowRefiningCommand.Execute(null),
            () => preview.FinalizeCommand.Execute(null),
            () => preview.ManageRecipientsCommand.Execute(null),
            () => preview.OpenTargetFolderCommand.Execute(null),
            () => preview.AssignByNumber(1),
            () => preview.AssignToAllCommand.Execute(null),
            () => preview.ClearAssignmentCommand.Execute(null),
            () => harness.Window.EditSourceFoldersCommand.Execute(null),
            () => harness.Window.ManageRecipientsCommand.Execute(null),
            () => harness.Window.OpenTargetFolderCommand.Execute(null),
            () => harness.Window.Handle(new Shortcut(ShortcutAction.Keep)),
            () => harness.Window.Handle(new Shortcut(ShortcutAction.SaveSelection)),
            () => harness.Window.Handle(new Shortcut(ShortcutAction.AssignByNumber, 3)),
            () => harness.Window.Handle(new Shortcut(ShortcutAction.AssignToAll)),
            () => harness.Window.Handle(new Shortcut(ShortcutAction.ClearAssignment)),
        })
        {
            step();
            var setup = await SetupPageAsync(harness);
            setup.CancelCommand.Execute(null);
            await Wait.UntilAsync(() => ReferenceEquals(harness.Window.CurrentPage, preview), "the preview to come back");
        }

        Assert.True(preview.IsPreview);
        Assert.True(preview.IsAllMode);
    }

    [Fact]
    public async Task A_step_other_than_a_decision_creates_the_project_and_stays_on_the_picture()
    {
        await using var harness = new WindowHarness();
        await harness.Window.StartAsync(harness.CreatePictures("camera", "a.jpg", "b.jpg"));
        harness.Review.NextCommand.Execute(null);

        harness.Review.ShowAssigningCommand.Execute(null);
        await ChooseTargetAndConfirmAsync(harness, await SetupPageAsync(harness), "selection", review => review.FileName == "b.jpg");

        Assert.Equal(("b.jpg", 0, 2), (harness.Review.FileName, harness.Review.KeptCount, harness.Review.OpenCount));
    }

    [Fact]
    public async Task A_new_project_asked_for_in_the_preview_starts_with_the_folder_as_source_folder()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg", "b.jpg");
        await harness.Window.StartAsync(Path.Combine(camera, "b.jpg"));

        harness.Window.Handle(new Shortcut(ShortcutAction.NewProject));

        var setup = await SetupPageAsync(harness);
        Assert.False(setup.HasHint);
        Assert.Equal([camera], setup.SourceFolders.Select(folder => folder.Path));

        await ChooseTargetAndConfirmAsync(harness, setup, "selection", review => review.TotalCount == 2);
        Assert.False(harness.Review.IsPreview);
    }

    [Fact]
    public async Task The_folder_stays_the_source_folder_of_a_new_project_after_the_preview_is_closed()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg");
        await harness.Window.StartAsync(camera);
        await harness.Window.CloseProjectCommand.ExecuteAsync(null);
        Assert.IsType<StartViewModel>(harness.Window.CurrentPage);

        harness.Window.NewProjectCommand.Execute(null);

        var setup = await SetupPageAsync(harness);
        Assert.Equal([camera], setup.SourceFolders.Select(folder => folder.Path));
    }

    [Fact]
    public async Task Once_a_project_is_open_a_new_project_no_longer_starts_with_the_folder()
    {
        await using var harness = new WindowHarness();
        await harness.Window.StartAsync(harness.CreatePictures("camera", "a.jpg"));
        harness.Review.KeepCommand.Execute(null);
        await ChooseTargetAndConfirmAsync(harness, await SetupPageAsync(harness), "selection", review => review.KeptCount == 1);

        harness.Window.NewProjectCommand.Execute(null);

        var setup = await SetupPageAsync(harness);
        Assert.Empty(setup.SourceFolders);
    }

    [Fact]
    public async Task Leaving_the_preview_asks_nothing_and_leaves_nothing_behind()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg");
        await harness.Window.StartAsync(camera);

        Assert.True(await harness.Window.TryQuitAsync());

        Assert.Null(harness.Window.Dialog);
        Assert.Empty(harness.Window.RecentProjects);
        Assert.Equal(["a.jpg"], FileNamesIn(camera));
    }

    [Fact]
    public async Task A_folder_that_holds_a_project_opens_that_project_instead_of_a_preview()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        await harness.RestartAsync();

        await harness.Window.StartAsync(harness.Folder.PathOf("selection"));

        Assert.False(harness.Review.IsPreview);
        Assert.Equal("selection", harness.Review.ProjectName);
    }

    [Fact]
    public async Task Looking_around_in_the_preview_never_asks_for_a_project()
    {
        await using var harness = new WindowHarness();
        await harness.Window.StartAsync(harness.CreatePictures("camera", "a.jpg", "b.jpg"));
        var preview = harness.Review;

        harness.Window.Handle(new Shortcut(ShortcutAction.Next));
        harness.Window.Handle(new Shortcut(ShortcutAction.Previous));
        harness.Window.Handle(new Shortcut(ShortcutAction.ToggleFullScreen));
        harness.Window.Handle(new Shortcut(ShortcutAction.ToggleFullScreen));
        harness.Window.Handle(new Shortcut(ShortcutAction.Undo));
        preview.NextCommand.Execute(null);
        preview.NextCommand.Execute(null);
        preview.JumpToFirstOpenCommand.Execute(null);

        Assert.Same(preview, harness.Window.CurrentPage);
        Assert.Null(harness.Window.Dialog);
    }

    private static async Task<ProjectSetupViewModel> SetupPageAsync(WindowHarness harness)
    {
        await Wait.UntilAsync(() => harness.Window.CurrentPage is ProjectSetupViewModel, "the project setup page");
        return (ProjectSetupViewModel)harness.Window.CurrentPage;
    }

    /// <summary>
    /// Creates the project and waits until what the user wanted in the preview is carried out. That
    /// happens a moment after the project is shown, so waiting for the project alone is too early.
    /// </summary>
    private static async Task ChooseTargetAndConfirmAsync(
        WindowHarness harness,
        ProjectSetupViewModel setup,
        string targetName,
        Func<ReviewViewModel, bool> carriedOut)
    {
        harness.Picker.FolderChoices.Enqueue([harness.Folder.PathOf(targetName)]);
        await setup.ChooseTargetFolderCommand.ExecuteAsync(null);
        await setup.ConfirmCommand.ExecuteAsync(null);
        await Wait.UntilAsync(
            () => harness.Window.CurrentPage is ReviewViewModel { IsPreview: false, TotalCount: > 0 } review && carriedOut(review),
            "the new project to be shown and the step from the preview to be carried out");
    }

    private static List<string> FileNamesIn(string folder)
    {
        return Directory.GetFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList()!;
    }
}
