using PicPicker.Core.Model;

namespace PicPicker.Core.Scanning;

/// <summary>All images found in the source folders of a project, in display order.</summary>
public sealed class ImageCatalog
{
    private readonly Dictionary<ImageKey, CatalogImage> _byKey;

    /// <summary>Creates a catalog.</summary>
    /// <param name="images">The images in display order.</param>
    /// <param name="unreadableSources">Source folders that are missing or could not be read.</param>
    public ImageCatalog(IReadOnlyList<CatalogImage> images, IReadOnlyList<SourceFolder> unreadableSources)
    {
        Images = images;
        UnreadableSources = unreadableSources;
        _byKey = images.ToDictionary(image => image.Key);
    }

    /// <summary>A catalog without images.</summary>
    public static ImageCatalog Empty { get; } = new([], []);

    /// <summary>The images in display order.</summary>
    public IReadOnlyList<CatalogImage> Images { get; }

    /// <summary>Source folders that are missing or could not be read.</summary>
    public IReadOnlyList<SourceFolder> UnreadableSources { get; }

    /// <summary>Returns the image with the given key, or null if it is not (or no longer) present.</summary>
    public CatalogImage? Find(ImageKey key) => _byKey.GetValueOrDefault(key);
}
