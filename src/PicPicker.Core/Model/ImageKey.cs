namespace PicPicker.Core.Model;

/// <summary>Identifies an image independently of where its source folder currently lives.</summary>
/// <param name="SourceId">ID of the source folder.</param>
/// <param name="RelativePath">Path inside the source folder, with "/" as separator.</param>
public readonly record struct ImageKey(string SourceId, string RelativePath);
