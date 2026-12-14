using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PicPicker.App.Services;

namespace PicPicker.App.Imaging;

/// <summary>Loads image files in the background and hands them over ready for display.</summary>
internal sealed class ImageLoader : IImageLoader
{
    private static readonly Vector StandardDpi = new(96, 96);

    /// <inheritdoc />
    public Task<IImage?> LoadAsync(string path, CancellationToken cancellationToken)
    {
        return Task.Run(
            () =>
            {
                var decoded = ImageDecoder.Decode(path);
                cancellationToken.ThrowIfCancellationRequested();
                return decoded is null ? null : (IImage)ToBitmap(decoded);
            },
            cancellationToken);
    }

    private static Bitmap ToBitmap(DecodedImage image)
    {
        var alphaFormat = image.IsPremultiplied ? AlphaFormat.Premul : AlphaFormat.Unpremul;
        var pinned = GCHandle.Alloc(image.Pixels, GCHandleType.Pinned);
        try
        {
            // The bitmap copies the pixels, so the buffer can be released right after.
            return new Bitmap(
                PixelFormat.Bgra8888,
                alphaFormat,
                pinned.AddrOfPinnedObject(),
                new PixelSize(image.Width, image.Height),
                StandardDpi,
                image.Width * DecodedImage.BytesPerPixel);
        }
        finally
        {
            pinned.Free();
        }
    }
}
