namespace PicPicker.App.Input;

/// <summary>One line of the shortcut overview.</summary>
/// <param name="Keys">The keys, as shown to the user.</param>
/// <param name="Description">What they do.</param>
internal sealed record ShortcutHelpItem(string Keys, string Description);
