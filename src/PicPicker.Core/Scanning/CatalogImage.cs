using PicPicker.Core.Model;

namespace PicPicker.Core.Scanning;

/// <summary>An image found in a source folder.</summary>
/// <param name="Key">Identity of the image within the project.</param>
/// <param name="FullPath">Absolute path of the original file.</param>
public sealed record CatalogImage(ImageKey Key, string FullPath)
{
    /// <summary>File name without folder.</summary>
    public string FileName => Path.GetFileName(FullPath);
}
