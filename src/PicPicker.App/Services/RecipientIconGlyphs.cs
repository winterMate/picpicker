using PicPicker.Core.Recipients;

namespace PicPicker.App.Services;

/// <summary>Maps the language-neutral icon identifiers of the project file to the pictures shown.</summary>
internal static class RecipientIconGlyphs
{
    /// <summary>Picture of the built-in recipient "All".</summary>
    public const string All = "👥";

    private static readonly Dictionary<string, string> Glyphs = new(StringComparer.Ordinal)
    {
        ["woman"] = "👩",
        ["man"] = "👨",
        ["girl"] = "👧",
        ["boy"] = "👦",
        ["grandma"] = "👵",
        ["grandpa"] = "👴",
        ["person"] = "🧑",
        ["baby"] = "👶",
        ["dog"] = "🐶",
        ["cat"] = "🐱",
        ["fox"] = "🦊",
        ["bear"] = "🐻",
        ["panda"] = "🐼",
        ["lion"] = "🦁",
        ["frog"] = "🐸",
        ["penguin"] = "🐧",
        ["owl"] = "🦉",
        ["unicorn"] = "🦄",
        ["bee"] = "🐝",
        ["butterfly"] = "🦋",
        ["flower"] = "🌸",
        ["sunflower"] = "🌻",
        ["tree"] = "🌳",
        ["rainbow"] = "🌈",
        ["sun"] = "☀️",
        ["moon"] = "🌙",
        ["star"] = "⭐",
        ["fire"] = "🔥",
        ["heart"] = "❤️",
        ["heart-blue"] = "💙",
        ["heart-green"] = "💚",
        ["heart-yellow"] = "💛",
        ["heart-purple"] = "💜",
        ["ball"] = "⚽",
        ["guitar"] = "🎸",
        ["music"] = "🎵",
        ["palette"] = "🎨",
        ["camera"] = "📷",
        ["bicycle"] = "🚲",
        ["rocket"] = "🚀",
        ["mountain"] = "🏔️",
        ["beach"] = "🏖️",
        ["pizza"] = "🍕",
        ["crown"] = "👑",
        ["gift"] = "🎁",
    };

    /// <summary>Returns the picture for an icon identifier; unknown identifiers get the default picture.</summary>
    public static string GlyphOf(string icon)
    {
        return Glyphs.GetValueOrDefault(icon) ?? Glyphs[RecipientIcons.Default];
    }
}
