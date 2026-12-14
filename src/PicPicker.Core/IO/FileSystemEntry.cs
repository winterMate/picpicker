namespace PicPicker.Core.IO;

/// <summary>One file or folder inside a directory listing.</summary>
/// <param name="Name">Name without any path.</param>
/// <param name="FullPath">Absolute path.</param>
/// <param name="IsDirectory">True for a folder, false for a file.</param>
/// <param name="IsHidden">True if the operating system marks the entry as hidden.</param>
/// <param name="IsLink">True for symbolic links and other reparse points.</param>
public readonly record struct FileSystemEntry(string Name, string FullPath, bool IsDirectory, bool IsHidden, bool IsLink);
