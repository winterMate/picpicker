namespace PicPicker.Core.Model;

/// <summary>Everything the project knows about one image.</summary>
/// <param name="Key">The image.</param>
/// <param name="Decision">Keep, reject or still open.</param>
public sealed record ImageState(ImageKey Key, Decision Decision = Decision.Open)
{
    /// <summary>
    /// What the image is assigned to: any number of recipient IDs, or <see cref="Recipient.AllId"/>
    /// alone. Empty without assignment.
    /// </summary>
    public StringSet AssignedTo { get; init; } = StringSet.Empty;

    /// <summary>Copy made by "save selection", relative to the target folder; null if none.</summary>
    public string? SelectionCopy { get; init; }

    /// <summary>Copies made by "finalize", one per recipient folder, relative to the target folder.</summary>
    public StringSet FinalCopies { get; init; } = StringSet.Empty;

    /// <summary>True if the state carries no information and need not be stored.</summary>
    public bool IsDefault =>
        Decision == Decision.Open && AssignedTo.IsEmpty && SelectionCopy is null && FinalCopies.IsEmpty;
}
