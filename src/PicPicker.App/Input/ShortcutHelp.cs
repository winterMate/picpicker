using PicPicker.App.Localization;

namespace PicPicker.App.Input;

/// <summary>Builds the overview of keyboard shortcuts shown to the user.</summary>
internal static class ShortcutHelp
{
    private const string MacCommandKey = "⌘";

    /// <summary>Returns the key as it is pressed together with the command key of the system, such as "Ctrl + Z".</summary>
    public static string WithCommandKey(Localizer texts, string key)
    {
        return (OperatingSystem.IsMacOS() ? MacCommandKey : texts.Text("Key_Control")) + " + " + key;
    }

    /// <summary>Returns all shortcuts with their descriptions in the current language.</summary>
    public static IReadOnlyList<ShortcutHelpItem> Build(Localizer texts)
    {
        var or = $" {texts.Text("Key_Or")} ";
        var command = WithCommandKey(texts, string.Empty);

        return
        [
            new ShortcutHelpItem("↑" + or + "J" + or + "Y", texts.Text("Help_Keep")),
            new ShortcutHelpItem("↓" + or + "N", texts.Text("Help_Reject")),
            new ShortcutHelpItem("→" + or + texts.Text("Key_Space"), texts.Text("Help_Next")),
            new ShortcutHelpItem("←", texts.Text("Help_Previous")),
            new ShortcutHelpItem("V", texts.Text("Help_Refine")),
            new ShortcutHelpItem("S" + or + command + "S", texts.Text("Help_Save")),
            new ShortcutHelpItem("1 … 9", texts.Text("Help_AssignNumber")),
            new ShortcutHelpItem("0" + or + "A", texts.Text("Help_AssignAll")),
            new ShortcutHelpItem(texts.Text("Key_Backspace"), texts.Text("Help_ClearAssignment")),
            new ShortcutHelpItem(command + "Z", texts.Text("Help_Undo")),
            new ShortcutHelpItem(command + "N", texts.Text("Help_NewProject")),
            new ShortcutHelpItem(command + "O", texts.Text("Help_OpenProject")),
            new ShortcutHelpItem(command + "W", texts.Text("Help_CloseProject")),
            new ShortcutHelpItem("F", texts.Text("Help_FullScreen")),
            new ShortcutHelpItem("?", texts.Text("Help_Shortcuts")),
            new ShortcutHelpItem("Esc" + or + "Q", texts.Text("Help_Quit")),
        ];
    }
}
