using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.Core.IO;

namespace PicPicker.App.ViewModels;

/// <summary>The rules of the list of recently opened projects: most recent first, each project once, not endless.</summary>
internal static class RecentProjectList
{
    private const int MaxCount = 12;

    /// <summary>Returns the list with the project at its top.</summary>
    public static IReadOnlyList<RecentProject> With(IReadOnlyList<RecentProject> projects, RecentProject project)
    {
        return projects
            .Where(recent => !PathRules.AreSame(recent.ProjectFilePath, project.ProjectFilePath))
            .Prepend(project)
            .Take(MaxCount)
            .ToList();
    }

    /// <summary>Returns the list without the project stored in the given file.</summary>
    public static IReadOnlyList<RecentProject> Without(IReadOnlyList<RecentProject> projects, string projectFilePath)
    {
        return projects.Where(recent => recent.ProjectFilePath != projectFilePath).ToList();
    }

    /// <summary>Describes a project of the list in the user's language.</summary>
    public static RecentProjectItem ToItem(RecentProject recent, Localizer texts, IFileSystem fileSystem)
    {
        return new RecentProjectItem(
            recent.ProjectFilePath,
            recent.Name,
            Path.GetDirectoryName(recent.ProjectFilePath) ?? string.Empty,
            texts.FormatDateTime(recent.LastUsed),
            texts.Format("Start_Progress", ("kept", recent.Kept), ("rejected", recent.Rejected), ("open", recent.Open)),
            IsMissing: !fileSystem.FileExists(recent.ProjectFilePath));
    }
}
