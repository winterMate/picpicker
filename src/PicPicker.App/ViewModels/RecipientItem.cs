namespace PicPicker.App.ViewModels;

/// <summary>A recipient in the list of the recipient editor.</summary>
/// <param name="Id">ID of the recipient.</param>
/// <param name="Name">Its name.</param>
/// <param name="Icon">Identifier of its icon.</param>
/// <param name="Glyph">The picture shown for the icon.</param>
internal sealed record RecipientItem(string Id, string Name, string Icon, string Glyph);
