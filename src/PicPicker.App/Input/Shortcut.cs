namespace PicPicker.App.Input;

/// <summary>A recognized keyboard shortcut.</summary>
/// <param name="Action">What it does.</param>
/// <param name="Number">The digit pressed, for <see cref="ShortcutAction.AssignByNumber"/>.</param>
/// <param name="WorksWhileTyping">True if the shortcut also applies while a text field has the focus.</param>
internal readonly record struct Shortcut(ShortcutAction Action, int Number = 0, bool WorksWhileTyping = false);
