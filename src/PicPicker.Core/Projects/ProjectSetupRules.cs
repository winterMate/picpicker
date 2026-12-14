using PicPicker.Core.IO;

namespace PicPicker.Core.Projects;

/// <summary>The rules for choosing the folders of a project.</summary>
public static class ProjectSetupRules
{
    /// <summary>Returns the rules the chosen folders break; empty if they can form a project.</summary>
    public static IReadOnlyList<ProjectSetupError> Validate(IReadOnlyList<string> sourceFolders, string? targetFolder)
    {
        var errors = new List<ProjectSetupError>();

        if (sourceFolders.Count == 0)
        {
            errors.Add(ProjectSetupError.NoSourceFolder);
        }

        if (sourceFolders.Select(PathRules.Normalize).Distinct(PathRules.Comparer).Count() < sourceFolders.Count)
        {
            errors.Add(ProjectSetupError.DuplicateSourceFolder);
        }

        if (string.IsNullOrWhiteSpace(targetFolder))
        {
            errors.Add(ProjectSetupError.NoTargetFolder);
        }
        else if (sourceFolders.Any(source => PathRules.AreSame(source, targetFolder)))
        {
            errors.Add(ProjectSetupError.TargetIsSourceFolder);
        }

        return errors;
    }
}
