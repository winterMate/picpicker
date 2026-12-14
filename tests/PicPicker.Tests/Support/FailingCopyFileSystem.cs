using PicPicker.Core.IO;

namespace PicPicker.Tests.Support;

/// <summary>A file system in which copying files with a certain name fails, as with a full disk.</summary>
internal sealed class FailingCopyFileSystem(string failingFileName) : IFileSystem
{
    private readonly PhysicalFileSystem _inner = new();

    public bool IsFailing { get; set; } = true;

    public bool DirectoryExists(string path) => _inner.DirectoryExists(path);

    public bool FileExists(string path) => _inner.FileExists(path);

    public IReadOnlyList<FileSystemEntry> ListDirectory(string path) => _inner.ListDirectory(path);

    public void CreateDirectory(string path) => _inner.CreateDirectory(path);

    public void DeleteEmptyDirectory(string path) => _inner.DeleteEmptyDirectory(path);

    public void CopyFile(string sourcePath, string destinationPath)
    {
        if (IsFailing && Path.GetFileName(sourcePath) == failingFileName)
        {
            throw new IOException("There is not enough space on the disk.");
        }

        _inner.CopyFile(sourcePath, destinationPath);
    }

    public void DeleteFile(string path) => _inner.DeleteFile(path);

    public string ReadAllText(string path) => _inner.ReadAllText(path);

    public void WriteAllTextAtomically(string path, string content) => _inner.WriteAllTextAtomically(path, content);
}
