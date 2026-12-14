namespace PicPicker.App.Services;

/// <summary>Lets the user choose folders and files with the dialogs of the operating system.</summary>
internal interface IFolderPicker
{
    /// <summary>Asks for one or more folders. Returns an empty list if the user cancels.</summary>
    Task<IReadOnlyList<string>> PickFoldersAsync(string title, bool allowMultiple);

    /// <summary>Asks for a project file. Returns null if the user cancels.</summary>
    Task<string?> PickProjectFileAsync(string title);
}
