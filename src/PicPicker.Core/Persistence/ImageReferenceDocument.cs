namespace PicPicker.Core.Persistence;

/// <summary>A reference to one image in the project file.</summary>
internal sealed record ImageReferenceDocument
{
    public required string Source { get; init; }

    public required string Path { get; init; }
}
