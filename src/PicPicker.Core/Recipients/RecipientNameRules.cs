namespace PicPicker.Core.Recipients;

/// <summary>
/// The rules a recipient name must follow so that it works as a folder name
/// on Windows, macOS and Linux alike.
/// </summary>
public static class RecipientNameRules
{
    /// <summary>Longest allowed name.</summary>
    public const int MaxLength = 40;

    private const string ForbiddenCharacters = "/\\:*?\"<>|";

    private static readonly HashSet<string> WindowsDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>Checks a name. Returns null if it is allowed, otherwise the first rule it breaks.</summary>
    /// <param name="name">The name to check.</param>
    /// <param name="otherRecipientNames">Names of all other recipients of the project.</param>
    /// <param name="namesReservedForAll">Names that stand for "All": its labels and the project's folder for it.</param>
    public static RecipientNameError? Validate(
        string name,
        IEnumerable<string> otherRecipientNames,
        IEnumerable<string> namesReservedForAll)
    {
        if (name.Length == 0)
        {
            return RecipientNameError.Empty;
        }

        if (name.Length > MaxLength)
        {
            return RecipientNameError.TooLong;
        }

        if (name.Any(character => ForbiddenCharacters.Contains(character, StringComparison.Ordinal) || char.IsControl(character)))
        {
            return RecipientNameError.InvalidCharacter;
        }

        if (IsDotOrSpace(name[0]) || IsDotOrSpace(name[^1]))
        {
            return RecipientNameError.InvalidStartOrEnd;
        }

        // Windows reserves device names even when an extension follows ("CON.txt").
        if (WindowsDeviceNames.Contains(name.Split('.')[0]))
        {
            return RecipientNameError.ReservedDeviceName;
        }

        if (namesReservedForAll.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return RecipientNameError.ReservedForAll;
        }

        if (otherRecipientNames.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return RecipientNameError.Duplicate;
        }

        return null;
    }

    private static bool IsDotOrSpace(char character) => character is '.' or ' ';
}
