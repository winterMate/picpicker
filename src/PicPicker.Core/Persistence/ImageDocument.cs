namespace PicPicker.Core.Persistence;

/// <summary>The state of one image in the project file.</summary>
internal sealed record ImageDocument
{
    public required string Source { get; init; }

    public required string Path { get; init; }

    public string? Decision { get; init; }

    public List<string>? AssignedTo { get; init; }

    public string? SavedCopy { get; init; }

    public List<string>? FinalCopies { get; init; }
}
