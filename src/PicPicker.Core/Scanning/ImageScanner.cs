using PicPicker.Core.IO;
using PicPicker.Core.Model;

namespace PicPicker.Core.Scanning;

/// <summary>Finds the images in the source folders of a project.</summary>
public sealed class ImageScanner(IFileSystem fileSystem)
{
    private const char HiddenPrefix = '.';
    private const char WindowsSeparator = '\\';
    private const int ProgressInterval = 200;

    /// <summary>
    /// Scans the folders recursively. Hidden entries and the target folder are skipped,
    /// and a file reachable through several source folders is listed only once.
    /// </summary>
    /// <param name="sources">Folders to scan, in display order.</param>
    /// <param name="targetFolder">The project's target folder, never scanned; null if there is none.</param>
    /// <param name="progress">Receives the number of images found so far.</param>
    /// <param name="cancellationToken">Cancels the scan.</param>
    public Task<ImageCatalog> ScanAsync(
        IReadOnlyList<SourceFolder> sources,
        string? targetFolder,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        return Task.Run(() => Scan(sources, targetFolder, progress, cancellationToken), cancellationToken);
    }

    private ImageCatalog Scan(
        IReadOnlyList<SourceFolder> sources,
        string? targetFolder,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        var images = new List<CatalogImage>();
        var unreadable = new List<SourceFolder>();
        var seenFiles = new HashSet<string>(PathRules.Comparer);

        foreach (var source in sources)
        {
            var found = new List<CatalogImage>();
            var walk = new FolderWalk(source, targetFolder, found, seenFiles, progress, images.Count, cancellationToken);

            if (!fileSystem.DirectoryExists(source.Path) || !TryCollect(source.Path, string.Empty, walk))
            {
                unreadable.Add(source);
                continue;
            }

            found.Sort((first, second) => NaturalStringComparer.Instance.Compare(first.Key.RelativePath, second.Key.RelativePath));
            images.AddRange(found);
        }

        progress?.Report(images.Count);
        return new ImageCatalog(images, unreadable);
    }

    /// <summary>Collects the images of one folder and its subfolders. Returns false if the folder itself is unreadable.</summary>
    private bool TryCollect(string folder, string relativeFolder, FolderWalk walk)
    {
        walk.CancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<FileSystemEntry> entries;
        try
        {
            entries = fileSystem.ListDirectory(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        foreach (var entry in entries.Where(entry => !IsSkipped(entry)))
        {
            var relativePath = relativeFolder.Length == 0 ? entry.Name : relativeFolder + PathRules.PortableSeparator + entry.Name;

            if (entry.IsDirectory)
            {
                // An unreadable subfolder does not make the whole source folder unreadable.
                if (!entry.IsLink && !IsTargetFolder(entry.FullPath, walk))
                {
                    TryCollect(entry.FullPath, relativePath, walk);
                }
            }
            else if (SupportedImageFormats.IsSupported(entry.Name) && walk.SeenFiles.Add(entry.FullPath))
            {
                walk.Found.Add(new CatalogImage(new ImageKey(walk.Source.Id, relativePath), entry.FullPath));
                walk.ReportProgress();
            }
        }

        return true;
    }

    private static bool IsSkipped(FileSystemEntry entry)
    {
        // A backslash in a name (possible on Linux and macOS) cannot be stored in the portable path format.
        return entry.IsHidden || entry.Name.StartsWith(HiddenPrefix) || entry.Name.Contains(WindowsSeparator, StringComparison.Ordinal);
    }

    private static bool IsTargetFolder(string folder, FolderWalk walk)
    {
        return walk.TargetFolder is not null && PathRules.AreSame(folder, walk.TargetFolder);
    }

    /// <summary>What stays the same while one source folder is walked.</summary>
    private sealed record FolderWalk(
        SourceFolder Source,
        string? TargetFolder,
        List<CatalogImage> Found,
        HashSet<string> SeenFiles,
        IProgress<int>? Progress,
        int FoundBefore,
        CancellationToken CancellationToken)
    {
        public void ReportProgress()
        {
            if (Found.Count % ProgressInterval == 0)
            {
                Progress?.Report(FoundBefore + Found.Count);
            }
        }
    }
}
