namespace PicPicker.Core.Persistence;

/// <summary>A recipient in the project file.</summary>
internal sealed record RecipientDocument
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Icon { get; init; }
}
