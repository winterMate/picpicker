using System.Text;

namespace PicPicker.Core.IO;

/// <summary>The real file system.</summary>
public sealed class PhysicalFileSystem : IFileSystem
{
    private const string TemporarySuffix = ".tmp";

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <inheritdoc />
    public bool DirectoryExists(string path) => Directory.Exists(path);

    /// <inheritdoc />
    public bool FileExists(string path) => File.Exists(path);

    /// <inheritdoc />
    public IReadOnlyList<FileSystemEntry> ListDirectory(string path)
    {
        return new DirectoryInfo(path)
            .EnumerateFileSystemInfos()
            .Select(info => new FileSystemEntry(
                info.Name,
                info.FullName,
                IsDirectory: info.Attributes.HasFlag(FileAttributes.Directory),
                IsHidden: info.Attributes.HasFlag(FileAttributes.Hidden),
                IsLink: info.Attributes.HasFlag(FileAttributes.ReparsePoint)))
            .ToList();
    }

    /// <inheritdoc />
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    /// <inheritdoc />
    public void DeleteEmptyDirectory(string path) => Directory.Delete(path, recursive: false);

    /// <inheritdoc />
    public void CopyFile(string sourcePath, string destinationPath)
    {
        File.Copy(sourcePath, destinationPath, overwrite: false);

        // File.Copy keeps the modification time on most platforms, but not guaranteed on all.
        File.SetLastWriteTimeUtc(destinationPath, File.GetLastWriteTimeUtc(sourcePath));
    }

    /// <inheritdoc />
    public void DeleteFile(string path) => File.Delete(path);

    /// <inheritdoc />
    public string ReadAllText(string path) => File.ReadAllText(path, Utf8WithoutBom);

    /// <inheritdoc />
    public void WriteAllTextAtomically(string path, string content)
    {
        var temporaryPath = path + TemporarySuffix;

        using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(Utf8WithoutBom.GetBytes(content));
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporaryPath, path, overwrite: true);
    }
}
