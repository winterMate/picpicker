namespace PicPicker.Core.Persistence;

/// <summary>Describes why the project file could not be written.</summary>
/// <param name="Path">The file that could not be written.</param>
/// <param name="Detail">Message of the operating system.</param>
public sealed record ProjectStorageError(string Path, string Detail);
