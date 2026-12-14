namespace PicPicker.App.Services;

/// <summary>What the application remembers about a project it has opened before.</summary>
/// <param name="ProjectFilePath">Path of the project file.</param>
/// <param name="Name">Project name when it was last open.</param>
/// <param name="LastUsed">When it was last open.</param>
/// <param name="Kept">Number of kept images when it was last open.</param>
/// <param name="Rejected">Number of rejected images when it was last open.</param>
/// <param name="Open">Number of undecided images when it was last open.</param>
internal sealed record RecentProject(string ProjectFilePath, string Name, DateTimeOffset LastUsed, int Kept, int Rejected, int Open);
