using PicPicker.Core.Model;

namespace PicPicker.App.ViewModels;

/// <summary>
/// Says that the user did something in the preview that needs a project, and what it was,
/// so that it can be carried out once the project exists.
/// </summary>
/// <param name="imagePath">Full path of the image shown; null if none was shown.</param>
/// <param name="decision">The decision the user made for that image; null if it was another action.</param>
internal sealed class ProjectRequiredEventArgs(string? imagePath, Decision? decision) : EventArgs
{
    /// <summary>Full path of the image shown; null if none was shown.</summary>
    public string? ImagePath { get; } = imagePath;

    /// <summary>The decision the user made for that image; null if it was another action.</summary>
    public Decision? Decision { get; } = decision;
}
