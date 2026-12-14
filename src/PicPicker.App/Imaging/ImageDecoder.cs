using System.Diagnostics.CodeAnalysis;
using ImageMagick;
using SkiaSharp;

namespace PicPicker.App.Imaging;

/// <summary>
/// Decodes image files for display: scaled down while decoding where the format allows it,
/// and turned upright according to the orientation stored in the file.
/// </summary>
internal static class ImageDecoder
{
    /// <summary>Longest edge of a decoded image. Larger images are scaled down, which keeps decoding fast.</summary>
    public const int MaxDimension = 3200;

    // Formats Skia cannot read on every platform; ImageMagick handles them everywhere.
    private static readonly HashSet<string> MagickOnlyExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".heic", ".heif", ".tif", ".tiff",
    };

    /// <summary>Decodes the file. Returns null if it cannot be read as an image.</summary>
    public static DecodedImage? Decode(string path)
    {
        try
        {
            return MagickOnlyExtensions.Contains(Path.GetExtension(path))
                ? DecodeWithMagick(path)
                : DecodeWithSkia(path) ?? DecodeWithMagick(path);
        }
        catch (Exception exception) when (exception is MagickException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
        catch (Exception exception) when (exception is DllNotFoundException or TypeInitializationException)
        {
            // ImageMagick has no native library for this platform. The picture cannot be shown,
            // but it can still be decided on and copied, so this must not stop the application.
            return null;
        }
    }

    [SuppressMessage("Maintainability", "CA1508:Avoid dead conditional code", Justification = "Skia answers with null for a file it cannot read, whatever its annotations promise.")]
    private static DecodedImage? DecodeWithSkia(string path)
    {
        using var codec = SKCodec.Create(path);
        if (codec is null)
        {
            return null;
        }

        // JPEG and WebP can be decoded directly at a fraction of their size, which is much faster.
        var decodeSize = codec.GetScaledDimensions(ScaleToFit(codec.Info.Width, codec.Info.Height));
        var decodeInfo = new SKImageInfo(decodeSize.Width, decodeSize.Height, SKColorType.Bgra8888, SKAlphaType.Premul);

        using var decoded = new SKBitmap(decodeInfo);
        var result = codec.GetPixels(decodeInfo, decoded.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            return null;
        }

        var scale = ScaleToFit(decodeInfo.Width, decodeInfo.Height);
        if (codec.EncodedOrigin == SKEncodedOrigin.TopLeft && scale >= 1f)
        {
            return new DecodedImage(decodeInfo.Width, decodeInfo.Height, decoded.Bytes, IsPremultiplied: true);
        }

        return ScaleAndTurnUpright(decoded, scale, codec.EncodedOrigin);
    }

    private static DecodedImage ScaleAndTurnUpright(SKBitmap decoded, float scale, SKEncodedOrigin origin)
    {
        var width = Math.Max(1, (int)MathF.Round(decoded.Width * scale));
        var height = Math.Max(1, (int)MathF.Round(decoded.Height * scale));
        var swapsAxes = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var outputInfo = new SKImageInfo(swapsAxes ? height : width, swapsAxes ? width : height, SKColorType.Bgra8888, SKAlphaType.Premul);

        using var output = new SKBitmap(outputInfo);
        using (var canvas = new SKCanvas(output))
        using (var image = SKImage.FromBitmap(decoded))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.SetMatrix(UprightMatrix(origin, width, height));
            canvas.Scale(scale);
            canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }

        return new DecodedImage(outputInfo.Width, outputInfo.Height, output.Bytes, IsPremultiplied: true);
    }

    /// <summary>
    /// Returns the transformation that maps an image of the given size, stored with the given
    /// orientation, to its upright position.
    /// </summary>
    private static SKMatrix UprightMatrix(SKEncodedOrigin origin, float width, float height)
    {
        // Rows of the matrix: x' = a*x + b*y + c, y' = d*x + e*y + f.
        return origin switch
        {
            SKEncodedOrigin.TopRight => Matrix(-1, 0, width, 0, 1, 0),
            SKEncodedOrigin.BottomRight => Matrix(-1, 0, width, 0, -1, height),
            SKEncodedOrigin.BottomLeft => Matrix(1, 0, 0, 0, -1, height),
            SKEncodedOrigin.LeftTop => Matrix(0, 1, 0, 1, 0, 0),
            SKEncodedOrigin.RightTop => Matrix(0, -1, height, 1, 0, 0),
            SKEncodedOrigin.RightBottom => Matrix(0, -1, height, -1, 0, width),
            SKEncodedOrigin.LeftBottom => Matrix(0, 1, 0, -1, 0, width),
            _ => SKMatrix.Identity,
        };
    }

    private static SKMatrix Matrix(float a, float b, float c, float d, float e, float f)
    {
        return new SKMatrix(a, b, c, d, e, f, 0, 0, 1);
    }

    private static DecodedImage DecodeWithMagick(string path)
    {
        using var image = new MagickImage(path);
        image.AutoOrient();

        if (Math.Max(image.Width, image.Height) > MaxDimension)
        {
            image.Resize(MaxDimension, MaxDimension);
        }

        image.ColorSpace = ColorSpace.sRGB;

        using var pixels = image.GetPixels();
        var bytes = pixels.ToByteArray(PixelMapping.BGRA)
            ?? throw new MagickCorruptImageErrorException("The image has no pixel data.");

        return new DecodedImage((int)image.Width, (int)image.Height, bytes, IsPremultiplied: false);
    }

    private static float ScaleToFit(int width, int height)
    {
        return Math.Min(1f, (float)MaxDimension / Math.Max(width, height));
    }
}
