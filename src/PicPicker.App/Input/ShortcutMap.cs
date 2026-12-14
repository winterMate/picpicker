using Avalonia.Input;

namespace PicPicker.App.Input;

/// <summary>
/// The keyboard shortcuts of the application. They are the same in every language,
/// and no key changes its meaning between modes.
/// </summary>
internal static class ShortcutMap
{
    private static readonly Dictionary<Key, ShortcutAction> PlainKeys = new()
    {
        [Key.Up] = ShortcutAction.Keep,
        [Key.J] = ShortcutAction.Keep,
        [Key.Y] = ShortcutAction.Keep,
        [Key.Down] = ShortcutAction.Reject,
        [Key.N] = ShortcutAction.Reject,
        [Key.Right] = ShortcutAction.Next,
        [Key.Space] = ShortcutAction.Next,
        [Key.Left] = ShortcutAction.Previous,
        [Key.V] = ShortcutAction.ToggleRefine,
        [Key.S] = ShortcutAction.SaveSelection,
        [Key.A] = ShortcutAction.AssignToAll,
        [Key.Back] = ShortcutAction.ClearAssignment,
        [Key.F] = ShortcutAction.ToggleFullScreen,
        [Key.Q] = ShortcutAction.Quit,
    };

    private static readonly Dictionary<Key, ShortcutAction> KeysWithCommandModifier = new()
    {
        [Key.S] = ShortcutAction.SaveSelection,
        [Key.Z] = ShortcutAction.Undo,
        [Key.N] = ShortcutAction.NewProject,
        [Key.O] = ShortcutAction.OpenProject,
        [Key.W] = ShortcutAction.CloseProject,
    };

    /// <summary>Returns the shortcut for a key press, or null if the key has no meaning.</summary>
    public static Shortcut? Resolve(Key key, KeyModifiers modifiers)
    {
        if (modifiers is KeyModifiers.Control or KeyModifiers.Meta)
        {
            return KeysWithCommandModifier.TryGetValue(key, out var action)
                ? new Shortcut(action, WorksWhileTyping: true)
                : null;
        }

        if (modifiers != KeyModifiers.None)
        {
            return null;
        }

        if (key == Key.Escape)
        {
            return new Shortcut(ShortcutAction.Escape, WorksWhileTyping: true);
        }

        if (key == Key.Enter)
        {
            return new Shortcut(ShortcutAction.Confirm, WorksWhileTyping: true);
        }

        if (DigitOf(key) is { } digit)
        {
            return new Shortcut(ShortcutAction.AssignByNumber, digit);
        }

        return PlainKeys.TryGetValue(key, out var plainAction) ? new Shortcut(plainAction) : null;
    }

    /// <summary>Returns the shortcut for typed text, or null. Covers "?", whose key differs between keyboard layouts.</summary>
    public static Shortcut? Resolve(string? typedText)
    {
        return typedText == "?" ? new Shortcut(ShortcutAction.ShowShortcuts) : null;
    }

    private static int? DigitOf(Key key)
    {
        return key switch
        {
            >= Key.D0 and <= Key.D9 => key - Key.D0,
            >= Key.NumPad0 and <= Key.NumPad9 => key - Key.NumPad0,
            _ => null,
        };
    }
}
