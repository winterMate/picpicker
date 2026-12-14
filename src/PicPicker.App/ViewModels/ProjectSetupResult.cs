namespace PicPicker.App.ViewModels;

/// <summary>What the user confirmed on the project setup page.</summary>
/// <param name="Name">Project name.</param>
/// <param name="SourceFolders">The source folders in display order.</param>
/// <param name="TargetFolder">The target folder.</param>
/// <param name="OpenExisting">True if the target folder already holds a project that should be opened instead.</param>
internal sealed record ProjectSetupResult(string Name, IReadOnlyList<SourceFolderItem> SourceFolders, string TargetFolder, bool OpenExisting = false);
