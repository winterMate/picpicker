using PicPicker.App.ViewModels;

namespace PicPicker.Tests.Support;

/// <summary>A shell that records every dialog and answers with what the test has prepared.</summary>
internal sealed class FakeShell : IShell
{
    /// <summary>Every dialog shown, in order.</summary>
    public List<DialogRequest> Dialogs { get; } = [];

    /// <summary>The answer to yes/no questions.</summary>
    public bool ConfirmAnswer { get; set; } = true;

    /// <summary>The ID of the answer to give to questions with several answers; null takes the first one.</summary>
    public string? AskAnswer { get; set; }

    public Task<string> AskAsync(DialogRequest request)
    {
        Dialogs.Add(request);
        return Task.FromResult(AskAnswer ?? request.Choices[0].Id);
    }

    public Task InformAsync(string title, string message, IReadOnlyList<string>? details = null)
    {
        Dialogs.Add(new DialogRequest(title, message, [], details));
        return Task.CompletedTask;
    }

    public Task<bool> ConfirmAsync(string title, string message, string confirmLabel)
    {
        Dialogs.Add(new DialogRequest(title, message, []));
        return Task.FromResult(ConfirmAnswer);
    }

    /// <summary>Every failure reported as unexpected, in order.</summary>
    public List<Exception> UnexpectedFailures { get; } = [];

    /// <summary>Every progress display shown, in order.</summary>
    public List<BusyViewModel> BusyDisplays { get; } = [];

    /// <summary>Called with every progress display as it is shown, for tests that act while work is running.</summary>
    public Action<BusyViewModel>? OnBusy { get; set; }

    public BusyViewModel ShowBusy(string title, bool canCancel, bool isReadOnly = false)
    {
        var busy = new BusyViewModel(title, canCancel, _ => { }, isReadOnly);
        BusyDisplays.Add(busy);
        OnBusy?.Invoke(busy);
        return busy;
    }

    public void ReportUnexpected(Exception exception) => UnexpectedFailures.Add(exception);
}
