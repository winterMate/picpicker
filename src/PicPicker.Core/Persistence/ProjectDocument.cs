namespace PicPicker.Core.Persistence;

/// <summary>Shape of the project file as it is written to and read from JSON.</summary>
internal sealed record ProjectDocument
{
    public required string Format { get; init; }

    public required int Version { get; init; }

    public required string Name { get; init; }

    public string? AllFolder { get; init; }

    public required string CreatedAt { get; init; }

    public required string ModifiedAt { get; init; }

    public required IReadOnlyList<SourceDocument> Sources { get; init; }

    public required IReadOnlyList<RecipientDocument> Names { get; init; }

    public required IReadOnlyList<ImageDocument> Images { get; init; }

    public ImageReferenceDocument? LastPosition { get; init; }
}
