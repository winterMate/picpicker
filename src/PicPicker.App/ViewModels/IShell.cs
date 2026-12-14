namespace PicPicker.App.ViewModels;

/// <summary>
/// What the pages of the application can ask of the window around them:
/// put a question to the user, or show that something takes time.
/// </summary>
internal interface IShell
{
    /// <summary>Shows a dialog and returns the ID of the answer the user chose.</summary>
    Task<string> AskAsync(DialogRequest request);

    /// <summary>Shows a message the user has to acknowledge.</summary>
    Task InformAsync(string title, string message, IReadOnlyList<string>? details = null);

    /// <summary>Asks a yes/no question. Returns true if the user confirmed.</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmLabel);

    /// <summary>Shows that something takes time until the returned object is disposed.</summary>
    /// <param name="title">What is happening.</param>
    /// <param name="canCancel">True if the user may stop the work.</param>
    /// <param name="isReadOnly">True if the work changes nothing, so that quitting need not wait for it.</param>
    BusyViewModel ShowBusy(string title, bool canCancel, bool isReadOnly = false);

    /// <summary>
    /// Takes note of a failure nobody expected and tells the user about it. This is where
    /// failures of work end up that runs on without anyone awaiting it.
    /// </summary>
    void ReportUnexpected(Exception exception);
}
