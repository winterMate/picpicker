using Avalonia.Media;

namespace PicPicker.App.Services;

/// <summary>Loads image files for display.</summary>
internal interface IImageLoader
{
    /// <summary>
    /// Loads the image, upright and scaled down to display size.
    /// Returns null if the file cannot be shown as an image.
    /// </summary>
    Task<IImage?> LoadAsync(string path, CancellationToken cancellationToken);
}
