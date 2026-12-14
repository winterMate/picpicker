namespace PicPicker.Tests.Support;

/// <summary>A folder for one test that is deleted afterwards.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    public TemporaryFolder()
    {
        Root = Path.Combine(Path.GetTempPath(), "picpicker-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    /// <summary>Returns the path of a file or folder below the root, given with "/" separators.</summary>
    public string PathOf(string relativePath)
    {
        return Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>Creates a folder below the root and returns its path.</summary>
    public string CreateFolder(string relativePath)
    {
        var path = PathOf(relativePath);
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Creates a file whose content is derived from its path, so that every file is different.
    /// The scanner recognizes images by extension, so no real image data is needed.
    /// </summary>
    public string CreateFile(string relativePath)
    {
        var path = PathOf(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "content of " + relativePath);
        return path;
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}
