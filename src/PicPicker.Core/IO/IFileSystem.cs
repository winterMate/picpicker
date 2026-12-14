namespace PicPicker.Core.IO;

/// <summary>
/// The file system operations PicPicker needs. Kept narrow so that the logic can be
/// tested against failures (full disk, missing rights) without provoking them for real.
/// Methods throw <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> on failure.
/// </summary>
public interface IFileSystem
{
    /// <summary>Returns true if the folder exists.</summary>
    bool DirectoryExists(string path);

    /// <summary>Returns true if the file exists.</summary>
    bool FileExists(string path);

    /// <summary>Lists the direct children of a folder.</summary>
    IReadOnlyList<FileSystemEntry> ListDirectory(string path);

    /// <summary>Creates the folder and all missing parents. Does nothing if it exists.</summary>
    void CreateDirectory(string path);

    /// <summary>Deletes the folder. Fails if it is not empty.</summary>
    void DeleteEmptyDirectory(string path);

    /// <summary>
    /// Copies a file byte for byte and keeps its modification time.
    /// Never overwrites: fails if the destination exists.
    /// </summary>
    void CopyFile(string sourcePath, string destinationPath);

    /// <summary>Deletes the file. Does nothing if it does not exist.</summary>
    void DeleteFile(string path);

    /// <summary>Reads a text file as UTF-8.</summary>
    string ReadAllText(string path);

    /// <summary>
    /// Replaces the file's content in one step, so that readers see either the old
    /// or the new content but never a half-written file.
    /// </summary>
    void WriteAllTextAtomically(string path, string content);
}
