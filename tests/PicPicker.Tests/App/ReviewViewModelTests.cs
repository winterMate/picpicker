using PicPicker.App.Localization;
using PicPicker.App.ViewModels;
using PicPicker.Core.Model;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public class ReviewViewModelTests
{
    [Fact]
    public async Task A_new_project_starts_at_the_first_picture()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");

        Assert.Equal("a.jpg", review.FileName);
        Assert.Equal("1 / 3", review.PositionText);
        Assert.Equal(Path.Combine(fixture.Camera, "a.jpg"), review.SourcePath);
        Assert.NotNull(review.CurrentImage);
    }

    [Fact]
    public async Task Thumbs_up_keeps_the_picture_and_shows_the_next_one()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg");

        review.KeepCommand.Execute(null);

        Assert.Equal("b.jpg", review.FileName);
        Assert.Equal((1, 0, 1), (review.KeptCount, review.RejectedCount, review.OpenCount));
        Assert.True(review.IsKeepFeedbackVisible);
    }

    [Fact]
    public async Task Thumbs_down_rejects_the_picture_and_shows_the_next_one()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg");

        review.RejectCommand.Execute(null);

        Assert.Equal("b.jpg", review.FileName);
        Assert.Equal(1, review.RejectedCount);
    }

    [Fact]
    public async Task Paging_back_and_forth_decides_nothing_and_shows_earlier_decisions()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);

        review.NextCommand.Execute(null);
        review.PreviousCommand.Execute(null);
        review.PreviousCommand.Execute(null);

        Assert.Equal("a.jpg", review.FileName);
        Assert.True(review.IsKept);
        Assert.Equal(1, review.OpenCount);
    }

    [Fact]
    public async Task A_decision_can_be_changed_at_any_time()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);

        review.PreviousCommand.Execute(null);
        review.RejectCommand.Execute(null);

        Assert.Equal((0, 1), (review.KeptCount, review.RejectedCount));
    }

    [Fact]
    public async Task After_the_last_picture_the_summary_appears_and_names_the_next_step()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg");

        review.KeepCommand.Execute(null);

        Assert.True(review.IsSummaryVisible);
        Assert.False(review.CanDecide);
        Assert.Equal(1, review.PendingChanges);
        Assert.Contains("save the selection", review.SummaryHint, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_reopened_project_continues_at_the_first_open_picture()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);
        await review.OpenProject.FlushAsync();

        var reopened = await OpenReviewAsync(fixture);

        Assert.Equal("c.jpg", reopened.FileName);
        Assert.Equal((1, 1, 1), (reopened.KeptCount, reopened.RejectedCount, reopened.OpenCount));
    }

    [Fact]
    public async Task A_broken_picture_shows_a_placeholder_and_can_be_skipped_or_decided()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a-broken.jpg", "b.jpg");

        Assert.True(review.IsImageBroken);
        Assert.Null(review.CurrentImage);

        review.NextCommand.Execute(null);

        Assert.Equal("b.jpg", review.FileName);
        Assert.False(review.IsImageBroken);
    }

    [Fact]
    public async Task Undo_takes_back_the_last_decision_and_returns_to_its_picture()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);

        review.UndoCommand.Execute(null);

        Assert.Equal("b.jpg", review.FileName);
        Assert.Equal((1, 0, 1), (review.KeptCount, review.RejectedCount, review.OpenCount));

        review.UndoCommand.Execute(null);

        Assert.Equal("a.jpg", review.FileName);
        Assert.Equal(2, review.OpenCount);
    }

    [Fact]
    public async Task Refining_walks_through_the_kept_pictures_only()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);
        review.KeepCommand.Execute(null);

        review.ToggleRefineCommand.Execute(null);

        Assert.True(review.IsRefineMode);
        Assert.Equal(("a.jpg", "1 / 2"), (review.FileName, review.PositionText));
        review.NextCommand.Execute(null);
        Assert.Equal("c.jpg", review.FileName);
    }

    [Fact]
    public async Task While_refining_the_list_stays_stable_so_that_a_rejection_can_be_corrected()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.ToggleRefineCommand.Execute(null);

        review.RejectCommand.Execute(null);
        review.PreviousCommand.Execute(null);

        Assert.Equal(("a.jpg", "1 / 2"), (review.FileName, review.PositionText));
        Assert.True(review.IsRejected);

        review.KeepCommand.Execute(null);

        Assert.Equal(2, review.KeptCount);
    }

    [Fact]
    public async Task After_refining_and_saving_only_the_remaining_pictures_are_in_the_target_folder()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        await review.SaveSelectionCommand.ExecuteAsync(null);

        review.ShowRefiningCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);
        review.KeepCommand.Execute(null);
        Assert.True(review.IsSummaryVisible);
        await review.SaveSelectionCommand.ExecuteAsync(null);

        Assert.Equal(["a.jpg", "c.jpg"], CopiesIn(fixture.Target));
        Assert.Equal(0, review.PendingChanges);
    }

    [Fact]
    public async Task Leaving_refining_returns_to_all_pictures_at_the_same_picture()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.NextCommand.Execute(null);
        review.NextCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.ToggleRefineCommand.Execute(null);

        review.ToggleRefineCommand.Execute(null);

        Assert.True(review.IsAllMode);
        Assert.Equal(("c.jpg", "3 / 3"), (review.FileName, review.PositionText));
    }

    [Fact]
    public async Task Assigning_without_any_names_opens_the_name_editor_first()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg");
        review.KeepCommand.Execute(null);

        var assigning = review.ShowAssigningCommand.ExecuteAsync(null);

        Assert.NotNull(review.RecipientsEditor);
        review.RecipientsEditor.NameInput = "Nora";
        review.RecipientsEditor.SubmitCommand.Execute(null);
        review.RecipientsEditor.CloseCommand.Execute(null);
        await assigning;

        Assert.True(review.IsAssignMode);
        Assert.Equal(["Nora", "All"], review.RecipientChoices.Select(choice => choice.Name));
    }

    [Fact]
    public async Task Assigning_walks_through_the_kept_pictures_and_number_keys_choose_the_name()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg", "b.jpg", "c.jpg", "d.jpg");
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);

        review.AssignByNumber(2);
        review.NextCommand.Execute(null);
        review.AssignByNumber(0);
        review.NextCommand.Execute(null);

        Assert.Equal(("d.jpg", "3 / 3"), (review.FileName, review.PositionText));
        Assert.Equal([0, 1, 1], review.RecipientChoices.Select(choice => choice.Count));
        Assert.Equal(1, review.UnassignedCount);
    }

    [Fact]
    public async Task While_assigning_thumbs_up_and_down_are_switched_off_and_the_assignment_is_shown()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);

        review.PreviousCommand.Execute(null);
        review.RejectCommand.Execute(null);

        Assert.False(review.CanDecide);
        Assert.True(review.IsKept);
        Assert.True(review.HasAssignment);
        Assert.EndsWith("Nora", review.AssignmentText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_picture_can_get_several_names_and_stays_on_screen_while_they_are_chosen()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);

        review.AssignByNumber(1);
        review.AssignByNumber(2);

        Assert.Equal("a.jpg", review.FileName);
        Assert.Equal([true, true, false], review.RecipientChoices.Select(choice => choice.IsAssigned));
        Assert.Contains("Nora", review.AssignmentText, StringComparison.Ordinal);
        Assert.Contains("Ben", review.AssignmentText, StringComparison.Ordinal);
        Assert.Equal([1, 1, 0], review.RecipientChoices.Select(choice => choice.Count));
        Assert.Equal(1, review.UnassignedCount);
    }

    [Fact]
    public async Task Choosing_a_name_again_takes_it_away_and_undo_brings_it_back()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);
        review.AssignByNumber(2);

        review.AssignByNumber(1);
        Assert.Equal([false, true, false], review.RecipientChoices.Select(choice => choice.IsAssigned));

        review.UndoCommand.Execute(null);
        Assert.Equal([true, true, false], review.RecipientChoices.Select(choice => choice.IsAssigned));
    }

    [Fact]
    public async Task Choosing_all_replaces_the_names_and_choosing_a_name_replaces_all()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);

        review.AssignByNumber(0);
        Assert.Equal([false, false, true], review.RecipientChoices.Select(choice => choice.IsAssigned));

        review.AssignByNumber(2);
        Assert.Equal([false, true, false], review.RecipientChoices.Select(choice => choice.IsAssigned));
    }

    [Fact]
    public async Task All_names_of_a_picture_can_be_removed_at_once()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);
        review.AssignByNumber(2);

        review.ClearAssignmentCommand.Execute(null);

        Assert.False(review.HasAssignment);
        Assert.Equal("a.jpg", review.FileName);
    }

    [Fact]
    public async Task Assigning_starts_at_the_first_picture_without_a_name()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);
        review.ShowSelectionCommand.Execute(null);

        await review.ShowAssigningCommand.ExecuteAsync(null);

        Assert.Equal("b.jpg", review.FileName);
    }

    [Fact]
    public async Task Clicking_a_name_in_the_overview_walks_through_the_pictures_of_that_name_only()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithThreeAssignedPicturesAsync(fixture);

        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[0]);

        Assert.True(review.IsViewingRecipient);
        Assert.Equal("Pictures for Nora", review.ModeText);
        Assert.Equal(("a.jpg", "1 / 2"), (review.FileName, review.PositionText));
        review.NextCommand.Execute(null);
        Assert.Equal(("b.jpg", "2 / 2"), (review.FileName, review.PositionText));
        review.NextCommand.Execute(null);
        Assert.True(review.IsSummaryVisible);
    }

    [Fact]
    public async Task From_the_pictures_of_a_name_one_step_leads_back_to_the_overview()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithThreeAssignedPicturesAsync(fixture);
        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[0]);

        review.ShowOverviewCommand.Execute(null);

        Assert.True(review.IsOverviewVisible);
        Assert.False(review.CanAssign);
        Assert.Equal([2, 2, 0], review.RecipientChoices.Select(choice => choice.Count));

        // From the overview, another name can be looked through right away.
        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[1]);
        Assert.Equal(("Pictures for Ben", "b.jpg"), (review.ModeText, review.FileName));
    }

    [Fact]
    public async Task The_overview_takes_the_place_of_the_picture_and_the_pass_continues_where_it_was()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.KeepCommand.Execute(null);

        review.ShowOverviewCommand.Execute(null);

        Assert.True(review.IsOverviewVisible);
        Assert.True(review.IsOverviewStepActive);
        Assert.False(review.IsSelectStepActive);
        Assert.False(review.IsSummaryVisible);
        Assert.Equal("Overview", review.OverviewTitle);

        // Nothing is decided while no picture is shown.
        review.KeepCommand.Execute(null);
        Assert.False(review.CanDecide);
        Assert.Equal(1, review.KeptCount);

        review.ShowSelectionCommand.Execute(null);

        Assert.True(review.IsSelectStepActive);
        Assert.Equal(("b.jpg", "2 / 3"), (review.FileName, review.PositionText));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Paging_from_the_overview_returns_to_the_picture_it_was_opened_on(bool forward)
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.NextCommand.Execute(null);
        review.ShowOverviewCommand.Execute(null);
        Assert.True(review.CanGoBack && review.CanGoForward);

        (forward ? review.NextCommand : review.PreviousCommand).Execute(null);

        Assert.False(review.IsOverviewVisible);
        Assert.Equal("b.jpg", review.FileName);
    }

    [Fact]
    public async Task The_steps_show_how_far_each_one_is()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg", "b.jpg", "c.jpg", "d.jpg");
        Assert.False(review.CanStartLaterSteps);
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);

        Assert.True(review.CanStartLaterSteps);
        Assert.Equal(("3 / 4", "2 kept", "0 / 2"), (review.SelectStepText, review.RefineStepText, review.AssignStepText));
        Assert.Equal((0.75, 0, 0), (review.SelectProgress, review.RefineProgress, review.AssignProgress));

        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);

        Assert.True(review.IsAssignStepActive);
        Assert.Equal(("1 / 2", 0.5), (review.AssignStepText, review.AssignProgress));

        review.ShowRefiningCommand.Execute(null);
        review.KeepCommand.Execute(null);

        Assert.True(review.IsRefineStepActive);
        Assert.Equal(0.5, review.RefineProgress);
    }

    [Fact]
    public async Task Choosing_the_step_that_is_running_goes_back_into_it_instead_of_starting_over()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.ShowRefiningCommand.Execute(null);
        review.NextCommand.Execute(null);
        review.ShowOverviewCommand.Execute(null);
        Assert.Equal("Refine", review.RefineLabel);

        review.ShowRefiningCommand.Execute(null);

        Assert.Equal(("b.jpg", "2 / 3"), (review.FileName, review.PositionText));

        // After the last picture the pass is over; choosing the step again starts a new one.
        review.NextCommand.Execute(null);
        review.NextCommand.Execute(null);
        Assert.Equal(("Refining pass finished", "Refine again"), (review.OverviewTitle, review.RefineLabel));

        review.ShowRefiningCommand.Execute(null);

        Assert.Equal(("a.jpg", "1 / 3"), (review.FileName, review.PositionText));
    }

    [Fact]
    public async Task When_everything_is_decided_selecting_starts_again_at_the_first_picture()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);
        Assert.True(review.IsOverviewVisible);

        review.ShowSelectionCommand.Execute(null);

        Assert.Equal(("a.jpg", "1 / 2"), (review.FileName, review.PositionText));
    }

    [Fact]
    public async Task The_pictures_of_a_name_can_be_opened_from_the_overview_of_any_step()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithThreeAssignedPicturesAsync(fixture);
        review.ShowSelectionCommand.Execute(null);
        review.ShowOverviewCommand.Execute(null);

        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[0]);

        Assert.True(review.IsAssignStepActive);
        Assert.Equal(("Pictures for Nora", "1 / 2"), (review.ModeText, review.PositionText));
    }

    [Fact]
    public async Task While_looking_through_a_name_its_pictures_can_still_be_reassigned()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithThreeAssignedPicturesAsync(fixture);
        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[0]);

        review.AssignByNumber(1);

        Assert.Equal("a.jpg", review.FileName);
        Assert.Equal([1, 2, 0], review.RecipientChoices.Select(choice => choice.Count));
        Assert.Equal(1, review.UnassignedCount);
    }

    [Fact]
    public async Task The_pictures_without_a_name_can_be_looked_through_and_all_kept_pictures_come_back()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithThreeAssignedPicturesAsync(fixture);
        review.ClearAssignmentCommand.Execute(null);
        review.NextCommand.Execute(null);
        review.NextCommand.Execute(null);
        review.NextCommand.Execute(null);

        review.ViewUnassignedImagesCommand.Execute(null);
        Assert.Equal(("Pictures without an album", "a.jpg", "1 / 1"), (review.ModeText, review.FileName, review.PositionText));

        review.ViewAllKeptImagesCommand.Execute(null);
        Assert.False(review.IsViewingRecipient);
        Assert.Equal(("Assigning to albums", "1 / 3"), (review.ModeText, review.PositionText));
    }

    [Fact]
    public async Task A_name_without_pictures_cannot_be_looked_through()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithThreeAssignedPicturesAsync(fixture);

        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[2]);

        Assert.False(review.IsViewingRecipient);
        Assert.Equal("1 / 3", review.PositionText);
    }

    [Fact]
    public async Task Leaving_the_assigning_ends_looking_through_a_name()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewWithThreeAssignedPicturesAsync(fixture);
        review.ViewRecipientImagesCommand.Execute(review.RecipientChoices[1]);

        review.ShowSelectionCommand.Execute(null);
        Assert.Equal("All pictures", review.ModeText);

        await review.ShowAssigningCommand.ExecuteAsync(null);
        Assert.False(review.IsViewingRecipient);
    }

    /// <summary>Three kept pictures while assigning: a for Nora, b for Nora and Ben, c for Ben; a is shown.</summary>
    private static async Task<ReviewViewModel> CreateReviewWithThreeAssignedPicturesAsync(ProjectFixture fixture)
    {
        var review = await CreateReviewWithTwoNamesAsync(fixture, "a.jpg", "b.jpg", "c.jpg");
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);
        review.NextCommand.Execute(null);
        review.AssignByNumber(1);
        review.AssignByNumber(2);
        review.NextCommand.Execute(null);
        review.AssignByNumber(2);
        review.PreviousCommand.Execute(null);
        review.PreviousCommand.Execute(null);
        return review;
    }

    [Fact]
    public async Task Finalizing_asks_where_pictures_for_all_go_and_offers_every_name_folder_first()
    {
        await using var fixture = new ProjectFixture();
        var shell = new FakeShell();
        var review = await CreateReviewWithTwoNamesAsync(fixture, shell, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(0);

        await review.FinalizeCommand.ExecuteAsync(null);

        var question = shell.Dialogs[0];
        Assert.Equal(["every-folder", "own-folder", "cancel"], question.Choices.Select(choice => choice.Id));
        Assert.True(question.Choices[0].IsPrimary);
        Assert.True(File.Exists(Path.Combine(fixture.Target, "Nora", "a.jpg")));
        Assert.True(File.Exists(Path.Combine(fixture.Target, "Ben", "a.jpg")));
    }

    [Fact]
    public async Task Choosing_a_separate_folder_for_all_is_applied_and_offered_first_the_next_time()
    {
        await using var fixture = new ProjectFixture();
        var shell = new FakeShell { AskAnswer = "own-folder" };
        var review = await CreateReviewWithTwoNamesAsync(fixture, shell, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(0);

        await review.FinalizeCommand.ExecuteAsync(null);
        Assert.True(File.Exists(Path.Combine(fixture.Target, "all", "a.jpg")));
        Assert.False(File.Exists(Path.Combine(fixture.Target, "Nora", "a.jpg")));

        shell.Dialogs.Clear();
        shell.AskAnswer = null;
        await review.FinalizeCommand.ExecuteAsync(null);

        var question = shell.Dialogs[0];
        Assert.Equal("own-folder", question.Choices[0].Id);
        Assert.True(question.Choices[0].IsPrimary);
        Assert.True(File.Exists(Path.Combine(fixture.Target, "all", "a.jpg")));
    }

    [Fact]
    public async Task Cancelling_the_question_about_pictures_for_all_finalizes_nothing()
    {
        await using var fixture = new ProjectFixture();
        var shell = new FakeShell { AskAnswer = "cancel" };
        var review = await CreateReviewWithTwoNamesAsync(fixture, shell, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(0);

        await review.FinalizeCommand.ExecuteAsync(null);

        Assert.Empty(Directory.GetDirectories(fixture.Target));
    }

    [Fact]
    public async Task Finalizing_without_pictures_for_all_does_not_ask_where_they_go()
    {
        await using var fixture = new ProjectFixture();
        var shell = new FakeShell();
        var review = await CreateReviewWithTwoNamesAsync(fixture, shell, "a.jpg");
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);

        await review.FinalizeCommand.ExecuteAsync(null);

        Assert.DoesNotContain(shell.Dialogs, dialog => dialog.Choices.Count == 3);
        Assert.True(File.Exists(Path.Combine(fixture.Target, "Nora", "a.jpg")));
    }

    [Fact]
    public async Task Finalizing_asks_first_if_kept_pictures_have_no_name()
    {
        await using var fixture = new ProjectFixture();
        var shell = new FakeShell { ConfirmAnswer = false };
        var review = await CreateReviewWithTwoNamesAsync(fixture, shell, "a.jpg", "b.jpg");
        review.KeepCommand.Execute(null);
        review.KeepCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);

        await review.FinalizeCommand.ExecuteAsync(null);

        Assert.Single(shell.Dialogs);
        Assert.Empty(Directory.GetDirectories(fixture.Target));

        shell.ConfirmAnswer = true;
        await review.FinalizeCommand.ExecuteAsync(null);

        Assert.True(File.Exists(Path.Combine(fixture.Target, "Nora", "a.jpg")));
        Assert.False(File.Exists(Path.Combine(fixture.Target, "Nora", "b.jpg")));
    }

    [Fact]
    public async Task Deciding_paging_and_assigning_never_open_a_dialog()
    {
        await using var fixture = new ProjectFixture();
        var shell = new FakeShell();
        var review = await CreateReviewWithTwoNamesAsync(fixture, shell, "a.jpg", "b.jpg", "c.jpg");

        review.KeepCommand.Execute(null);
        review.RejectCommand.Execute(null);
        review.PreviousCommand.Execute(null);
        review.NextCommand.Execute(null);
        review.KeepCommand.Execute(null);
        review.UndoCommand.Execute(null);
        review.ToggleRefineCommand.Execute(null);
        review.RejectCommand.Execute(null);
        await review.ShowAssigningCommand.ExecuteAsync(null);
        review.AssignByNumber(1);
        review.ClearAssignmentCommand.Execute(null);

        Assert.Empty(shell.Dialogs);
    }

    [Fact]
    public async Task A_project_without_pictures_says_so()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture);

        Assert.True(review.IsEmptyProject);
        Assert.False(review.IsSummaryVisible);
        Assert.False(review.CanDecide);
    }

    [Fact]
    public async Task Missing_source_folders_are_reported_when_the_project_is_opened()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("phone/a.jpg");
        Directory.Delete(fixture.Camera);
        var shell = new FakeShell();
        var project = await fixture.CreateAsync();
        var review = new ReviewViewModel(project, new Localizer(), shell, new FakeImageLoader(), new FakeFileManager(), new HintMemory());

        await review.LoadImagesAsync();

        Assert.Equal([fixture.Camera], Assert.Single(shell.Dialogs).Details);
        Assert.Equal("a.jpg", review.FileName);
    }

    [Fact]
    public async Task Reading_the_pictures_can_be_stopped_and_says_so()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        var shell = new FakeShell { OnBusy = busy => busy.CancelCommand.Execute(null) };
        var review = new ReviewViewModel(project, new Localizer(), shell, new FakeImageLoader(), new FakeFileManager(), new HintMemory());

        var wasRead = await review.LoadImagesAsync();

        Assert.False(wasRead);
        var busy = Assert.Single(shell.BusyDisplays);
        Assert.True(busy.CanCancel);
        Assert.True(busy.IsReadOnly);
    }

    [Fact]
    public async Task A_picture_that_fails_to_load_in_an_unexpected_way_is_reported_instead_of_lost()
    {
        await using var fixture = new ProjectFixture();
        fixture.Folder.CreateFile("camera/a.jpg");
        var project = await fixture.CreateAsync();
        var shell = new FakeShell();
        var loader = new FakeImageLoader { Failure = new InvalidOperationException("The decoder broke.") };
        var review = new ReviewViewModel(project, new Localizer(), shell, loader, new FakeFileManager(), new HintMemory());

        await review.LoadImagesAsync();
        await Wait.UntilAsync(() => shell.UnexpectedFailures.Count > 0, "the failure to be reported");

        Assert.Equal("The decoder broke.", Assert.Single(shell.UnexpectedFailures).Message);
    }

    [Fact]
    public async Task Saving_reports_what_was_done_and_clears_the_pending_changes()
    {
        await using var fixture = new ProjectFixture();
        var review = await CreateReviewAsync(fixture, "a.jpg");
        review.KeepCommand.Execute(null);
        Assert.Equal("1 unsaved change", review.PendingText);

        await review.SaveSelectionCommand.ExecuteAsync(null);

        Assert.Equal("Everything saved", review.PendingText);
        Assert.Equal("Selection saved: 1 copied, 0 removed.", review.StatusText);
    }

    private static Task<ReviewViewModel> CreateReviewAsync(ProjectFixture fixture, params string[] cameraFiles)
    {
        return CreateReviewAsync(fixture, new FakeShell(), cameraFiles);
    }

    private static async Task<ReviewViewModel> CreateReviewAsync(ProjectFixture fixture, FakeShell shell, params string[] cameraFiles)
    {
        foreach (var file in cameraFiles)
        {
            fixture.Folder.CreateFile("camera/" + file);
        }

        var project = await fixture.CreateAsync();
        var review = new ReviewViewModel(project, new Localizer(), shell, new FakeImageLoader(), new FakeFileManager(), new HintMemory());
        await review.LoadImagesAsync();
        return review;
    }

    private static Task<ReviewViewModel> CreateReviewWithTwoNamesAsync(ProjectFixture fixture, params string[] cameraFiles)
    {
        return CreateReviewWithTwoNamesAsync(fixture, new FakeShell(), cameraFiles);
    }

    private static async Task<ReviewViewModel> CreateReviewWithTwoNamesAsync(ProjectFixture fixture, FakeShell shell, params string[] cameraFiles)
    {
        var review = await CreateReviewAsync(fixture, shell, cameraFiles);
        review.OpenProject.Project.AddRecipient("Nora", "cat");
        review.OpenProject.Project.AddRecipient("Ben", "rocket");
        return review;
    }

    private static async Task<ReviewViewModel> OpenReviewAsync(ProjectFixture fixture)
    {
        var project = await fixture.ReopenAsync();
        var review = new ReviewViewModel(project, new Localizer(), new FakeShell(), new FakeImageLoader(), new FakeFileManager(), new HintMemory());
        await review.LoadImagesAsync();
        return review;
    }

    private static List<string> CopiesIn(string folder)
    {
        return Directory.GetFiles(folder, "*.jpg").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList()!;
    }
}
