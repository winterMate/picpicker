namespace PicPicker.Core.Projects;

/// <summary>What the user chose for a new project.</summary>
/// <param name="Name">Project name.</param>
/// <param name="SourceFolders">Folders to read images from, in display order.</param>
/// <param name="TargetFolder">Folder for copies and the project file.</param>
public sealed record NewProjectRequest(string Name, IReadOnlyList<string> SourceFolders, string TargetFolder);
