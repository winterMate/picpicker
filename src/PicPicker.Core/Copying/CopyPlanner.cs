using PicPicker.Core.IO;
using PicPicker.Core.Model;
using PicPicker.Core.Scanning;

namespace PicPicker.Core.Copying;

/// <summary>Works out which copies are missing in the target folder and which are no longer wanted.</summary>
public static class CopyPlanner
{
    /// <summary>Returns the steps that bring the target folder in line with the project.</summary>
    /// <param name="project">The project state.</param>
    /// <param name="catalog">The images currently present in the source folders.</param>
    /// <param name="layout">Where copies belong.</param>
    /// <param name="copyExists">
    /// Tells whether a noted copy is still on disk, so that copies deleted by hand are restored.
    /// Null skips this check, which keeps counting pending changes cheap.
    /// </param>
    public static IReadOnlyList<CopyStep> Plan(
        ProjectSnapshot project,
        ImageCatalog catalog,
        CopyLayout layout,
        Func<string, bool>? copyExists = null)
    {
        var steps = new List<CopyStep>();

        foreach (var state in project.States.Values)
        {
            var missingFolders = layout.DesiredFolders(project, state).ToList();
            var unwantedCopies = new List<string>();

            foreach (var copy in layout.CurrentCopies(state))
            {
                var folder = missingFolders.FindIndex(candidate => IsCopyIn(candidate, copy));
                if (folder >= 0 && (copyExists is null || copyExists(copy)))
                {
                    missingFolders.RemoveAt(folder);
                }
                else
                {
                    unwantedCopies.Add(copy);
                }
            }

            // Without the original, a new copy cannot be made; an unwanted one can still be removed.
            var originalPath = missingFolders.Count == 0 ? null : catalog.Find(state.Key)?.FullPath;
            if (originalPath is null)
            {
                missingFolders.Clear();
            }

            // A removal and a new copy share one step, so that moving an image counts as one change.
            for (var index = 0; index < Math.Max(unwantedCopies.Count, missingFolders.Count); index++)
            {
                var folderToCopyTo = missingFolders.ElementAtOrDefault(index);
                steps.Add(new CopyStep(
                    state.Key,
                    unwantedCopies.ElementAtOrDefault(index),
                    folderToCopyTo,
                    folderToCopyTo is null ? null : originalPath));
            }
        }

        return steps;
    }

    private static bool IsCopyIn(string folder, string copy)
    {
        return string.Equals(PathRules.PortableDirectoryOf(copy), folder, StringComparison.OrdinalIgnoreCase);
    }
}
