using PicPicker.Core.Model;

namespace PicPicker.Core.Copying;

/// <summary>One change for one image so that the target folder matches the project.</summary>
/// <param name="Key">The image.</param>
/// <param name="CopyToRemove">Existing copy to delete, relative to the target folder; null if none.</param>
/// <param name="FolderToCopyTo">Folder to copy the original into, relative to the target folder; null if no copy is needed.</param>
/// <param name="OriginalPath">Absolute path of the original; null if no copy is needed.</param>
public sealed record CopyStep(ImageKey Key, string? CopyToRemove, string? FolderToCopyTo, string? OriginalPath);
