namespace PicPicker.Core.Persistence;

/// <summary>A source folder in the project file.</summary>
internal sealed record SourceDocument
{
    public required string Id { get; init; }

    public required string Path { get; init; }

    public bool? Removed { get; init; }
}
