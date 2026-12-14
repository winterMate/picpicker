namespace PicPicker.Core.Scanning;

/// <summary>The image formats PicPicker shows, recognized by file extension.</summary>
public static class SupportedImageFormats
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".tif", ".tiff", ".heic", ".heif",
    };

    /// <summary>Returns true if the file name has the extension of a supported image format.</summary>
    public static bool IsSupported(string fileName) => Extensions.Contains(Path.GetExtension(fileName));
}
