namespace PicPicker.Core.Copying;

/// <summary>An image whose copy could not be created or removed.</summary>
/// <param name="FilePath">The file the operation failed on.</param>
/// <param name="Detail">Message of the operating system.</param>
public sealed record CopyFailure(string FilePath, string Detail);
