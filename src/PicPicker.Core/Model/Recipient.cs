namespace PicPicker.Core.Model;

/// <summary>Someone images can be assigned to. The name becomes a folder name when finalizing.</summary>
/// <param name="Id">Stable ID referenced by assignments.</param>
/// <param name="Name">Name chosen by the user.</param>
/// <param name="Icon">Language-neutral icon identifier.</param>
public sealed record Recipient(string Id, string Name, string Icon)
{
    /// <summary>Assignment value "All": the image is meant for every recipient of the project.</summary>
    public const string AllId = "all";
}
