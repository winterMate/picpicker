using CommunityToolkit.Mvvm.ComponentModel;
using PicPicker.App.Localization;
using PicPicker.App.Services;

namespace PicPicker.App.ViewModels;

/// <summary>
/// What the window shows on top of its page on behalf of the pages: the dialog waiting for an
/// answer and the progress display. Both are view models rendered inside the window.
/// </summary>
internal sealed partial class ShellOverlays(Localizer texts, IErrorLog errorLog) : ObservableObject, IShell
{
    /// <summary>ID of the answer that cancels, in every dialog that has one.</summary>
    public const string ChoiceCancel = "cancel";

    private const string ChoiceOk = "ok";
    private const string ChoiceConfirm = "confirm";

    private bool _isReportingFailure;

    /// <summary>The dialog waiting for an answer; null if there is none.</summary>
    [ObservableProperty]
    public partial DialogViewModel? Dialog { get; private set; }

    /// <summary>The progress display while something takes time; null otherwise.</summary>
    [ObservableProperty]
    public partial BusyViewModel? Busy { get; private set; }

    /// <inheritdoc />
    public async Task<string> AskAsync(DialogRequest request)
    {
        var dialog = new DialogViewModel(request);
        var outer = Dialog;
        Dialog = dialog;

        var answer = await dialog.Answer;
        Dialog = outer;
        return answer;
    }

    /// <inheritdoc />
    public Task InformAsync(string title, string message, IReadOnlyList<string>? details = null)
    {
        var ok = new DialogChoice(ChoiceOk, texts.Text("Dialog_Ok"), IsPrimary: true, IsCancel: true);
        return AskAsync(new DialogRequest(title, message, [ok], details));
    }

    /// <inheritdoc />
    public async Task<bool> ConfirmAsync(string title, string message, string confirmLabel)
    {
        var answer = await AskAsync(new DialogRequest(
            title,
            message,
            [
                new DialogChoice(ChoiceConfirm, confirmLabel, IsPrimary: true),
                new DialogChoice(ChoiceCancel, texts.Text("Dialog_Cancel"), IsCancel: true),
            ]));

        return answer == ChoiceConfirm;
    }

    /// <inheritdoc />
    public BusyViewModel ShowBusy(string title, bool canCancel, bool isReadOnly = false)
    {
        Busy = new BusyViewModel(
            title,
            canCancel,
            finished =>
            {
                if (ReferenceEquals(Busy, finished))
                {
                    Busy = null;
                }
            },
            isReadOnly);

        return Busy;
    }

    /// <inheritdoc />
    public void ReportUnexpected(Exception exception)
    {
        errorLog.Write("Unexpected failure; the application goes on.", exception);

        // One failure often brings more of its kind; they are all in the log, one message is enough.
        if (!_isReportingFailure)
        {
            _isReportingFailure = true;
            TellAboutFailureAsync(exception).Forget(failure => errorLog.Write("The failure could not be shown.", failure));
        }
    }

    private async Task TellAboutFailureAsync(Exception exception)
    {
        try
        {
            await InformAsync(
                texts.Text("Error_Unexpected_Title"),
                texts.Text("Error_Unexpected_Message"),
                [exception.Message, errorLog.FilePath]);
        }
        finally
        {
            _isReportingFailure = false;
        }
    }
}
