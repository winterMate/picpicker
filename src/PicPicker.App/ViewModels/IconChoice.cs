namespace PicPicker.App.ViewModels;

/// <summary>An icon the user can pick for a recipient.</summary>
/// <param name="Icon">Language-neutral identifier stored in the project file.</param>
/// <param name="Glyph">The picture shown.</param>
internal sealed record IconChoice(string Icon, string Glyph);
