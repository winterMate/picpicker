using System.Globalization;
using System.Text.RegularExpressions;
using PicPicker.App.Input;
using PicPicker.App.ViewModels;
using PicPicker.Core.Persistence;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class MainWindowViewModelTests
{
    [Fact]
    public async Task The_first_start_asks_for_a_new_project_and_creating_it_writes_the_project_file()
    {
        await using var harness = new WindowHarness();
        var sources = new[]
        {
            harness.CreatePictures("camera", "a.jpg"),
            harness.CreatePictures("phone", "b.jpg"),
            harness.CreatePictures("scans", "c.jpg"),
        };

        var starting = harness.Window.StartAsync(pathArgument: null);
        await harness.FillInSetupAsync(harness.Folder.PathOf("selection"), sources);
        await starting;

        Assert.True(File.Exists(harness.Folder.PathOf("selection/picpicker-project.json")));
        Assert.Equal(3, harness.Review.TotalCount);
        Assert.Equal("selection – PicPicker", harness.Window.WindowTitle);
        Assert.Equal("selection", Assert.Single(harness.Window.RecentProjects).Name);
    }

    [Fact]
    public async Task Stopping_the_reading_of_the_pictures_closes_the_project_and_keeps_its_file()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg");
        harness.Window.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(MainWindowViewModel.Busy) && harness.Window.Busy is { IsReadOnly: true } reading)
            {
                reading.CancelCommand.Execute(null);
            }
        };

        await harness.CreateProjectAsync("selection", camera);

        Assert.IsType<StartViewModel>(harness.Window.CurrentPage);
        Assert.False(harness.Window.HasProject);
        Assert.Null(harness.Window.Busy);
        Assert.True(File.Exists(harness.Folder.PathOf("selection/picpicker-project.json")));
    }

    [Fact]
    public async Task An_unexpected_failure_is_logged_and_shown_once_however_many_follow()
    {
        await using var harness = new WindowHarness();

        harness.Window.ReportUnexpected(new InvalidOperationException("First."));
        harness.Window.ReportUnexpected(new InvalidOperationException("Second."));

        Assert.Equal(2, harness.ErrorLog.Entries.Count);
        var dialog = await harness.AnswerDialogAsync(choice => choice.IsPrimary);
        Assert.Equal("Something unexpected happened", dialog.Title);
        Assert.Equal(["First.", harness.ErrorLog.FilePath], dialog.Details);
        Assert.Null(harness.Window.Dialog);
    }

    [Fact]
    public async Task The_version_set_for_the_build_is_shown_on_the_start_page_and_in_the_menu()
    {
        await using var harness = new WindowHarness();
        var buildProperties = File.ReadAllText(RepositoryFiles.PathOf("Directory.Build.props"));
        var version = Regex.Match(buildProperties, "<Version>(.*)</Version>").Groups[1].Value;

        var start = Assert.IsType<StartViewModel>(harness.Window.CurrentPage);

        // Semantic Versioning: MAJOR.MINOR.PATCH, optionally followed by a pre-release such as "-beta.1".
        const string number = "(0|[1-9][0-9]*)";
        const string identifier = "(0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)";
        Assert.Matches($@"^{number}\.{number}\.{number}(-{identifier}(\.{identifier})*)?$", version);
        Assert.Equal($"Version {version}", harness.Window.VersionText);
        Assert.Equal(harness.Window.VersionText, start.VersionText);
    }

    [Fact]
    public async Task With_known_projects_the_start_page_lists_them_with_their_progress()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg"));
        harness.Review.KeepCommand.Execute(null);

        await harness.RestartAsync();

        var start = Assert.IsType<StartViewModel>(harness.Window.CurrentPage);
        var recent = Assert.Single(start.RecentProjects);
        Assert.Equal("1 kept · 0 rejected · 1 open", recent.ProgressText);
        Assert.False(recent.IsMissing);
    }

    [Fact]
    public async Task Cancelling_a_new_project_returns_to_where_the_user_was()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        var review = harness.Review;

        var creating = harness.Window.NewProjectCommand.ExecuteAsync(null);
        ((ProjectSetupViewModel)harness.Window.CurrentPage).CancelCommand.Execute(null);
        await creating;

        Assert.Same(review, harness.Window.CurrentPage);
    }

    [Fact]
    public async Task A_target_folder_that_already_holds_a_project_is_opened_instead_of_overwritten()
    {
        await using var harness = new WindowHarness();
        var camera = harness.CreatePictures("camera", "a.jpg");
        await harness.CreateProjectAsync("selection", camera);
        harness.Review.KeepCommand.Execute(null);
        await harness.RestartAsync();

        var creating = harness.Window.NewProjectCommand.ExecuteAsync(null);
        await harness.FillInSetupAsync(harness.Folder.PathOf("selection"), harness.CreatePictures("phone", "x.jpg"));
        await harness.AnswerDialogAsync(choice => choice.IsPrimary);
        await creating;

        Assert.Equal((1, 1), (harness.Review.TotalCount, harness.Review.KeptCount));
    }

    [Fact]
    public async Task Projects_can_be_switched_without_quitting_and_each_keeps_its_own_state()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("first", harness.CreatePictures("camera", "a.jpg", "b.jpg"));
        harness.Review.RejectCommand.Execute(null);
        await harness.CreateProjectAsync("second", harness.CreatePictures("phone", "c.jpg"));
        Assert.Equal((1, 0), (harness.Review.TotalCount, harness.Review.RejectedCount));

        var first = harness.Window.RecentProjects.Single(project => project.Name == "first");
        await harness.Window.OpenRecentProjectCommand.ExecuteAsync(first);

        Assert.Equal("first – PicPicker", harness.Window.WindowTitle);
        Assert.Equal((2, 1), (harness.Review.TotalCount, harness.Review.RejectedCount));
        Assert.Equal("b.jpg", harness.Review.FileName);
    }

    [Fact]
    public async Task Leaving_a_project_with_unsaved_selection_points_it_out_and_can_be_cancelled()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        var review = harness.Review;
        review.KeepCommand.Execute(null);

        var closing = harness.Window.CloseProjectCommand.ExecuteAsync(null);
        var dialog = await harness.AnswerDialogAsync(choice => choice.IsCancel);
        await closing;

        Assert.Contains("1 change", dialog.Message, StringComparison.Ordinal);
        Assert.Same(review, harness.Window.CurrentPage);
    }

    [Fact]
    public async Task Leaving_can_save_the_selection_first()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        harness.Review.KeepCommand.Execute(null);

        var closing = harness.Window.CloseProjectCommand.ExecuteAsync(null);
        await harness.AnswerDialogAsync(choice => choice.IsPrimary);
        await closing;

        Assert.IsType<StartViewModel>(harness.Window.CurrentPage);
        Assert.True(File.Exists(harness.Folder.PathOf("selection/a.jpg")));
    }

    [Fact]
    public async Task An_unfinished_project_is_exactly_as_it_was_left_after_a_restart()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg", "c.jpg"));
        var review = harness.Review;
        review.OpenProject.Project.AddRecipient("Nora", "cat");
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);

        await harness.RestartAsync();
        await harness.Window.OpenRecentProjectCommand.ExecuteAsync(harness.Window.RecentProjects[0]);

        var reopened = harness.Review;
        Assert.True(reopened.IsAllMode);
        Assert.Equal("c.jpg", reopened.FileName);
        Assert.Equal((1, 1, 1), (reopened.KeptCount, reopened.RejectedCount, reopened.OpenCount));
        Assert.Equal(1, reopened.PendingChanges);
        Assert.Equal(0, reopened.UnassignedCount);
        Assert.False(File.Exists(harness.Folder.PathOf("selection/a.jpg")));
    }

    [Fact]
    public async Task A_project_file_that_is_invalid_is_refused_with_a_message_and_left_unchanged()
    {
        await using var harness = new WindowHarness();
        var path = harness.Folder.CreateFile("broken/picpicker-project.json");
        const string Content = """{ "format": "picpicker-project", "version": 1, "name": "x", "images": [ { "decision": "maybe" } ] }""";
        await File.WriteAllTextAsync(path, Content, TestContext.Current.CancellationToken);
        harness.Picker.ProjectFileChoice = path;

        var opening = harness.Window.OpenProjectCommand.ExecuteAsync(null);
        var dialog = await harness.AnswerDialogAsync(choice => choice.IsPrimary);
        await opening;

        Assert.Contains("invalid", dialog.Message, StringComparison.Ordinal);
        Assert.IsType<StartViewModel>(harness.Window.CurrentPage);
        Assert.Equal(Content, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_project_can_be_opened_by_passing_its_target_folder_at_startup()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        await harness.Window.CloseProjectCommand.ExecuteAsync(null);

        await harness.Window.StartAsync(harness.Folder.PathOf("selection"));

        Assert.Equal(1, harness.Review.TotalCount);
    }

    [Fact]
    public async Task A_recent_project_whose_file_is_gone_is_marked_and_can_be_forgotten()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        await harness.Window.CloseProjectCommand.ExecuteAsync(null);
        File.Delete(ProjectFileFormat.PathIn(harness.Folder.PathOf("selection")));

        var missing = Assert.Single(harness.Window.RecentProjects);
        Assert.True(missing.IsMissing);

        harness.Window.ForgetRecentProjectCommand.Execute(missing);

        Assert.Empty(harness.Window.RecentProjects);
    }

    [Fact]
    public async Task Switching_the_language_takes_effect_at_once_keeps_the_project_open_and_is_remembered()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        var review = harness.Review;
        review.KeepCommand.Execute(null);
        var german = harness.Window.Languages.Single(language => language.Culture.Name == "de");

        harness.Window.SetLanguageCommand.Execute(german);

        Assert.Same(review, harness.Window.CurrentPage);
        Assert.Equal("1 ungespeicherte Änderung", review.PendingText);
        Assert.Equal("Alle Bilder", review.ModeText);
        Assert.True(harness.Window.Languages.Single(language => language.IsCurrent).Culture.Name == "de");

        await harness.RestartAsync();
        Assert.Equal("de", harness.Texts.Language.Name);
    }

    [Fact]
    public async Task Pictures_for_all_without_any_names_count_as_going_into_no_folder()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        var review = harness.Review;
        review.KeepCommand.Execute(null);

        // Without names, the name editor opens first; closing it starts the assigning.
        var assigning = review.ShowAssigningCommand.ExecuteAsync(null);
        review.RecipientsEditor!.CloseCommand.Execute(null);
        await assigning;

        review.AssignByNumber(0);

        Assert.Equal((0, 1), (review.UnassignedCount, review.WithoutFolderCount));
        Assert.Empty(Directory.GetDirectories(harness.Folder.PathOf("selection")));
    }

    [Fact]
    public async Task A_complete_pass_works_with_the_keyboard_alone_and_without_any_dialog()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg", "c.jpg"));
        var window = harness.Window;

        Press(window, ShortcutAction.Keep);
        Press(window, ShortcutAction.Reject);
        Press(window, ShortcutAction.Next);
        Press(window, ShortcutAction.Previous);
        Press(window, ShortcutAction.Keep);
        Press(window, ShortcutAction.ToggleRefine);
        Press(window, ShortcutAction.Reject);
        Press(window, ShortcutAction.Undo);
        Press(window, ShortcutAction.Next);
        Press(window, ShortcutAction.Reject);
        Press(window, ShortcutAction.SaveSelection);
        await Wait.UntilAsync(() => harness.Review.PendingChanges == 0, "the selection to be saved");

        Assert.Null(window.Dialog);
        Assert.Equal(["a.jpg"], Directory.GetFiles(harness.Folder.PathOf("selection"), "*.jpg").Select(Path.GetFileName));
    }

    [Fact]
    public async Task Escape_takes_back_one_layer_at_a_time_before_it_quits()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        var window = harness.Window;
        var quitRequests = 0;
        window.CloseRequested += (_, _) => quitRequests++;
        Press(window, ShortcutAction.ToggleFullScreen);
        Press(window, ShortcutAction.ShowShortcuts);

        Press(window, ShortcutAction.Escape);
        Assert.False(window.IsFullScreen);
        Assert.True(window.IsShortcutHelpVisible);

        Press(window, ShortcutAction.Escape);
        Assert.False(window.IsShortcutHelpVisible);
        Assert.Equal(0, quitRequests);

        Press(window, ShortcutAction.Escape);
        Assert.Equal(1, quitRequests);
    }

    [Fact]
    public async Task While_a_dialog_is_open_keys_answer_the_dialog_and_do_nothing_else()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg", "b.jpg"));
        harness.Review.KeepCommand.Execute(null);
        var closing = harness.Window.CloseProjectCommand.ExecuteAsync(null);
        await Wait.UntilAsync(() => harness.Window.Dialog is not null, "the dialog");

        Press(harness.Window, ShortcutAction.Reject);
        Assert.Equal(0, harness.Review.RejectedCount);

        Press(harness.Window, ShortcutAction.Escape);
        await closing;
        Assert.Null(harness.Window.Dialog);
        Assert.True(harness.Window.HasProject);
    }

    [Fact]
    public async Task Source_folders_can_be_added_later_and_their_pictures_are_open()
    {
        await using var harness = new WindowHarness();
        await harness.CreateProjectAsync("selection", harness.CreatePictures("camera", "a.jpg"));
        harness.Review.KeepCommand.Execute(null);
        var phone = harness.CreatePictures("phone", "b.jpg", "c.jpg");

        var editing = harness.Window.EditSourceFoldersCommand.ExecuteAsync(null);
        var setup = Assert.IsType<ProjectSetupViewModel>(harness.Window.CurrentPage);
        harness.Picker.FolderChoices.Enqueue([phone]);
        await setup.AddSourceFoldersCommand.ExecuteAsync(null);
        await setup.ConfirmCommand.ExecuteAsync(null);
        await editing;

        Assert.Equal((3, 1, 2), (harness.Review.TotalCount, harness.Review.KeptCount, harness.Review.OpenCount));
        Assert.Equal("b.jpg", harness.Review.FileName);
    }

    private static void Press(MainWindowViewModel window, ShortcutAction action) => window.Handle(new Shortcut(action));
}
