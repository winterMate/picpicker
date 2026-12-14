namespace PicPicker.App.ViewModels;

/// <summary>A project in the list of recently opened projects.</summary>
/// <param name="ProjectFilePath">Path of the project file.</param>
/// <param name="Name">Project name.</param>
/// <param name="TargetFolder">The project's target folder.</param>
/// <param name="LastUsedText">When the project was last open, in the user's language.</param>
/// <param name="ProgressText">Kept, rejected and open images, in the user's language.</param>
/// <param name="IsMissing">True if the project file can no longer be found.</param>
internal sealed record RecentProjectItem(
    string ProjectFilePath,
    string Name,
    string TargetFolder,
    string LastUsedText,
    string ProgressText,
    bool IsMissing)
{
    /// <summary>True if the project can be opened.</summary>
    public bool IsAvailable => !IsMissing;
}
