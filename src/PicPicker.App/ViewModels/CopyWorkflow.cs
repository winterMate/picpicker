using PicPicker.App.Localization;
using PicPicker.Core.Copying;
using PicPicker.Core.Model;
using PicPicker.Core.Projects;

namespace PicPicker.App.ViewModels;

/// <summary>
/// "Save selection" and "finalize" as the user goes through them: the questions before,
/// the progress display while copying, and what there is to say afterwards.
/// </summary>
internal sealed class CopyWorkflow(OpenProject project, Localizer texts, IShell shell)
{
    private const string ChoiceEveryFolder = "every-folder";
    private const string ChoiceOwnFolder = "own-folder";

    /// <summary>Makes the target folder contain exactly the kept images.</summary>
    public Task<CopyReport> SaveSelectionAsync() => RunAsync("Busy_SavingSelection", project.SaveSelectionAsync);

    /// <summary>
    /// Makes the recipient folders contain exactly the assigned images, after asking what is
    /// open about them. Returns null if the user decided against it.
    /// </summary>
    public async Task<CopyReport?> FinalizeAsync()
    {
        if (!await TryChooseAllDestinationAsync())
        {
            return null;
        }

        var withoutFolder = ReviewTally.Of(project).WithoutFolder;
        if (withoutFolder > 0)
        {
            var isConfirmed = await shell.ConfirmAsync(
                texts.Text("Finalize_Unassigned_Title"),
                texts.Plural("Finalize_Unassigned_Message", withoutFolder),
                texts.Text("Review_Finalize"));
            if (!isConfirmed)
            {
                return null;
            }
        }

        return await RunAsync("Busy_Finalizing", project.FinalizeAsync);
    }

    /// <summary>Says in one line how copying went.</summary>
    /// <param name="report">What was done.</param>
    /// <param name="successKey">Key of the text for a run that was not cancelled.</param>
    public string Describe(CopyReport report, string successKey)
    {
        return report.WasCancelled
            ? texts.Text("Status_CopyCancelled")
            : texts.Format(successKey, ("copied", report.Copied), ("removed", report.Removed));
    }

    /// <summary>Tells the user which files could not be copied or removed, if any.</summary>
    public async Task ShowFailuresAsync(CopyReport report)
    {
        if (report.Failures.Count > 0)
        {
            await shell.InformAsync(
                texts.Text("Copy_Failures_Title"),
                texts.Plural("Copy_Failures_Message", report.Failures.Count),
                report.Failures.Select(failure => $"{failure.FilePath}: {failure.Detail}").ToList());
        }
    }

    /// <summary>
    /// Asks where the images assigned to "All" should go, if there are any, and notes the answer
    /// in the project. The choice made last comes first. Returns false if the user cancelled.
    /// </summary>
    private async Task<bool> TryChooseAllDestinationAsync()
    {
        var allCount = ReviewTally.Of(project).AssignedTo(Recipient.AllId);
        if (allCount == 0)
        {
            return true;
        }

        var currentFolder = project.Project.Snapshot.AllFolder;
        var ownFolder = currentFolder ?? texts.Text("Recipient_All_Folder");
        var everyFolder = new DialogChoice(ChoiceEveryFolder, texts.Text("Finalize_All_EveryFolder"), IsPrimary: currentFolder is null);
        var oneFolder = new DialogChoice(
            ChoiceOwnFolder,
            texts.Format("Finalize_All_OwnFolder", ("folder", ownFolder)),
            IsPrimary: currentFolder is not null);
        var cancel = new DialogChoice(ShellOverlays.ChoiceCancel, texts.Text("Dialog_Cancel"), IsCancel: true);

        var answer = await shell.AskAsync(new DialogRequest(
            texts.Text("Finalize_All_Title"),
            texts.Plural("Finalize_All_Message", allCount),
            currentFolder is null ? [everyFolder, oneFolder, cancel] : [oneFolder, everyFolder, cancel]));

        if (answer == ShellOverlays.ChoiceCancel)
        {
            return false;
        }

        project.Project.SetAllFolder(answer == ChoiceOwnFolder ? ownFolder : null);
        return true;
    }

    private async Task<CopyReport> RunAsync(
        string titleKey,
        Func<IProgress<CopyProgress>?, CancellationToken, Task<CopyReport>> copy)
    {
        using var busy = shell.ShowBusy(texts.Text(titleKey), canCancel: true);
        var progress = new Progress<CopyProgress>(step => busy.SetProgress(step.Completed, step.Total));
        return await copy(progress, busy.CancellationToken);
    }
}
