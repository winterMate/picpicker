namespace PicPicker.App.Services;

/// <summary>
/// Conveniences the application remembers outside of any project.
/// Nothing in here is needed to continue a project.
/// </summary>
internal sealed record AppSettings
{
    /// <summary>Name of the chosen language, such as "de"; null to follow the operating system.</summary>
    public string? Language { get; init; }

    /// <summary>Projects opened before, most recent first.</summary>
    public IReadOnlyList<RecentProject> RecentProjects { get; init; } = [];

    /// <summary>Window width when the application was last closed; null for the default.</summary>
    public double? WindowWidth { get; init; }

    /// <summary>Window height when the application was last closed; null for the default.</summary>
    public double? WindowHeight { get; init; }

    /// <summary>True if the window was maximized when the application was last closed.</summary>
    public bool IsWindowMaximized { get; init; }

    /// <summary>True once the introduction was shown and closed, so that it does not come up by itself again.</summary>
    public bool IsIntroductionSeen { get; init; }

    /// <summary>Names of the hints the user has dealt with; they are not shown again.</summary>
    public IReadOnlyList<string> SeenHints { get; init; } = [];

    /// <summary>True if the user asked for no more hints.</summary>
    public bool AreHintsOff { get; init; }
}
