using System.Diagnostics.CodeAnalysis;

namespace PicPicker.App.Imaging;

/// <summary>An image decoded to raw pixels, upright and at most display size.</summary>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="Pixels">Pixel data, four bytes per pixel in the order blue, green, red, alpha.</param>
/// <param name="IsPremultiplied">True if the color values are already multiplied by alpha.</param>
[SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "The pixels are handed to the bitmap as one block of memory; copying them into a collection would double the largest allocation there is.")]
internal sealed record DecodedImage(int Width, int Height, byte[] Pixels, bool IsPremultiplied)
{
    /// <summary>Number of bytes per pixel.</summary>
    public const int BytesPerPixel = 4;
}
