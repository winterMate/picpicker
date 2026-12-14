using Avalonia;
using Avalonia.Media;
using PicPicker.App.Services;

namespace PicPicker.Tests.Support;

/// <summary>An image loader that needs no real image files: files named "broken" cannot be shown, all others load.</summary>
internal sealed class FakeImageLoader : IImageLoader
{
    /// <summary>What loading fails with, as no loader should; null lets it work.</summary>
    public Exception? Failure { get; set; }

    public Task<IImage?> LoadAsync(string path, CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            return Task.FromException<IImage?>(Failure);
        }

        IImage? image = Path.GetFileName(path).Contains("broken", StringComparison.Ordinal) ? null : new LoadedImage();
        return Task.FromResult(image);
    }

    private sealed class LoadedImage : IImage
    {
        public Size Size => new(4, 3);

        public void Draw(DrawingContext context, Rect sourceRect, Rect destRect)
        {
        }
    }
}
