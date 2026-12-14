namespace PicPicker.Core.Model;

/// <summary>A folder images are read from.</summary>
/// <param name="Id">Stable ID referenced by images.</param>
/// <param name="Path">Absolute path of the folder.</param>
/// <param name="IsRemoved">
/// True if the user removed the folder from the project. It is kept so that its images
/// and their copies stay attributable, but it is no longer scanned.
/// </param>
public sealed record SourceFolder(string Id, string Path, bool IsRemoved = false);
