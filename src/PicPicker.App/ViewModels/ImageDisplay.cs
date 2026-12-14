using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using PicPicker.App.Services;

namespace PicPicker.App.ViewModels;

/// <summary>
/// The one image on screen. Loads it in the background and keeps the images around it loaded,
/// so that moving on is instant; never shows an image that has been moved away from meanwhile.
/// </summary>
internal sealed partial class ImageDisplay(IImageLoader loader, Action<Exception> onFailure) : ObservableObject, IDisposable
{
    private readonly ImageCache _cache = new(loader);
    private int _version;

    /// <summary>The image shown; null while loading, if it is broken, or if there is none to show.</summary>
    [ObservableProperty]
    public partial IImage? Image { get; private set; }

    /// <summary>True while the image to show is still being loaded.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; private set; }

    /// <summary>True if the file cannot be shown as an image.</summary>
    [ObservableProperty]
    public partial bool IsBroken { get; private set; }

    /// <summary>Shows the image in the given file, or none for null.</summary>
    /// <param name="path">The file to show.</param>
    /// <param name="nearby">The files to keep loaded, the one shown among them; every other image is released.</param>
    public void Show(string? path, IReadOnlyCollection<string> nearby)
    {
        _cache.KeepOnly(nearby);
        ShowAsync(path).Forget(onFailure);
    }

    /// <inheritdoc />
    public void Dispose() => _cache.Dispose();

    private async Task ShowAsync(string? path)
    {
        var version = ++_version;
        if (path is null)
        {
            (Image, IsLoading, IsBroken) = (null, false, false);
            return;
        }

        var loading = _cache.GetAsync(path);
        if (!loading.IsCompleted)
        {
            // Never show the previous image under the new file name.
            (Image, IsLoading, IsBroken) = (null, true, false);
        }

        var image = await loading;
        if (version == _version)
        {
            (Image, IsLoading, IsBroken) = (image, false, image is null);
        }
    }
}
