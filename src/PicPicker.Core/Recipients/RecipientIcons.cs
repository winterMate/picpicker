namespace PicPicker.Core.Recipients;

/// <summary>The icons a recipient can have, as language-neutral identifiers stored in the project file.</summary>
public static class RecipientIcons
{
    /// <summary>Icon used when a project file names an icon this version does not know.</summary>
    public const string Default = "star";

    /// <summary>All icons the user can choose from.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        "woman", "man", "girl", "boy", "grandma", "grandpa", "person", "baby",
        "dog", "cat", "fox", "bear", "panda", "lion", "frog", "penguin",
        "owl", "unicorn", "bee", "butterfly", "flower", "sunflower", "tree", "rainbow",
        "sun", "moon", "star", "fire", "heart", "heart-blue", "heart-green", "heart-yellow",
        "heart-purple", "ball", "guitar", "music", "palette", "camera", "bicycle", "rocket",
        "mountain", "beach", "pizza", "crown", "gift",
    ];
}
