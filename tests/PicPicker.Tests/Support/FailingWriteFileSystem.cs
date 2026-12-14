using PicPicker.Core.IO;

namespace PicPicker.Tests.Support;

/// <summary>A file system in which writing a file fails with whatever the test has prepared.</summary>
internal sealed class FailingWriteFileSystem : IFileSystem
{
    private readonly PhysicalFileSystem _inner = new();

    /// <summary>What writing fails with; null lets it succeed.</summary>
    public Exception? WriteFailure { get; set; }

    /// <summary>Number of attempts to write a file, failed ones included.</summary>
    public int WriteAttempts { get; private set; }

    public bool DirectoryExists(string path) => _inner.DirectoryExists(path);

    public bool FileExists(string path) => _inner.FileExists(path);

    public IReadOnlyList<FileSystemEntry> ListDirectory(string path) => _inner.ListDirectory(path);

    public void CreateDirectory(string path) => _inner.CreateDirectory(path);

    public void DeleteEmptyDirectory(string path) => _inner.DeleteEmptyDirectory(path);

    public void CopyFile(string sourcePath, string destinationPath) => _inner.CopyFile(sourcePath, destinationPath);

    public void DeleteFile(string path) => _inner.DeleteFile(path);

    public string ReadAllText(string path) => _inner.ReadAllText(path);

    public void WriteAllTextAtomically(string path, string content)
    {
        WriteAttempts++;
        if (WriteFailure is not null)
        {
            throw WriteFailure;
        }

        _inner.WriteAllTextAtomically(path, content);
    }
}
