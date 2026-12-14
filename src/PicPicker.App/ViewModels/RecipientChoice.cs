namespace PicPicker.App.ViewModels;

/// <summary>A recipient as offered while assigning images, including the built-in "All".</summary>
/// <param name="Id">Assignment value: a recipient ID or "all".</param>
/// <param name="Name">Name shown.</param>
/// <param name="Glyph">Picture shown.</param>
/// <param name="Shortcut">The key that adds the image to this recipient or takes it away again; empty if there is none.</param>
/// <param name="Count">Number of kept images assigned to this recipient.</param>
/// <param name="IsAssigned">True if the image currently shown is assigned to this recipient.</param>
internal sealed record RecipientChoice(string Id, string Name, string Glyph, string Shortcut, int Count, bool IsAssigned)
{
    /// <summary>True if there are images of this recipient to look through.</summary>
    public bool HasImages => Count > 0;
}
