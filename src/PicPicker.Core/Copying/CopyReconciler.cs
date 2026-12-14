using PicPicker.Core.IO;
using PicPicker.Core.Model;
using PicPicker.Core.Scanning;

namespace PicPicker.Core.Copying;

/// <summary>
/// Brings the target folder in line with the project: creates missing copies and removes
/// copies that are no longer wanted. Only files noted in the project are ever removed.
/// </summary>
public sealed class CopyReconciler(IFileSystem fileSystem)
{
    /// <summary>Reconciles the target folder for the given layout.</summary>
    /// <remarks>
    /// One failing image does not stop the others. Every finished step is noted in the
    /// project right away, so a cancelled or crashed run leaves a consistent state behind.
    /// </remarks>
    public async Task<CopyReport> RunAsync(
        Project project,
        ImageCatalog catalog,
        CopyLayout layout,
        string targetFolder,
        IProgress<CopyProgress>? progress,
        CancellationToken cancellationToken)
    {
        var run = new Run(project, layout, targetFolder, new UniqueFileNamer(fileSystem));
        var steps = await Task
            .Run(() => CopyPlanner.Plan(project.Snapshot, catalog, layout, copy => CopyExists(targetFolder, copy)), cancellationToken)
            .ConfigureAwait(true);

        var wasCancelled = false;
        for (var index = 0; index < steps.Count; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                wasCancelled = true;
                break;
            }

            // The file work runs off the calling thread; noting the result happens back on it,
            // because the project is only ever changed from one thread.
            await ExecuteAsync(steps[index], run).ConfigureAwait(true);
            progress?.Report(new CopyProgress(index + 1, steps.Count));
        }

        if (!wasCancelled)
        {
            await Task.Run(() => TidyFolders(run), CancellationToken.None).ConfigureAwait(true);
        }

        return new CopyReport(run.Copied, run.Removed, run.Failures, wasCancelled);
    }

    private bool CopyExists(string targetFolder, string copy)
    {
        return fileSystem.FileExists(PathRules.Combine(targetFolder, copy));
    }

    private async Task ExecuteAsync(CopyStep step, Run run)
    {
        if (step.CopyToRemove is not null)
        {
            var removed = await Task.Run(() => TryRemove(step.CopyToRemove, run)).ConfigureAwait(true);
            if (!removed)
            {
                return;
            }

            run.Layout.RecordRemoved(run.Project, step.Key, step.CopyToRemove);
            run.Removed++;
        }

        if (step.FolderToCopyTo is not null && step.OriginalPath is not null)
        {
            var copy = await Task.Run(() => TryCopy(step.OriginalPath, step.FolderToCopyTo, run)).ConfigureAwait(true);
            if (copy is null)
            {
                return;
            }

            run.Layout.RecordCopied(run.Project, step.Key, copy);
            run.Copied++;
        }
    }

    private bool TryRemove(string copy, Run run)
    {
        var path = PathRules.Combine(run.TargetFolder, copy);
        try
        {
            fileSystem.DeleteFile(path);
            run.FoldersWithRemovals.Add(PathRules.PortableDirectoryOf(copy));
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            run.Failures.Add(new CopyFailure(path, exception.Message));
            return false;
        }
    }

    /// <summary>Copies the original into the folder. Returns the copy relative to the target folder, or null on failure.</summary>
    private string? TryCopy(string originalPath, string relativeFolder, Run run)
    {
        var folder = PathRules.Combine(run.TargetFolder, relativeFolder);
        try
        {
            fileSystem.CreateDirectory(folder);
            var fileName = run.Namer.Reserve(folder, Path.GetFileName(originalPath));
            fileSystem.CopyFile(originalPath, Path.Combine(folder, fileName));

            return relativeFolder.Length == 0 ? fileName : relativeFolder + PathRules.PortableSeparator + fileName;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            run.Failures.Add(new CopyFailure(originalPath, exception.Message));
            return null;
        }
    }

    /// <summary>Creates the folders the layout requires and deletes folders that became empty.</summary>
    private void TidyFolders(Run run)
    {
        var requiredFolders = run.Layout.RequiredFolders(run.Project.Snapshot).ToHashSet(StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (var folder in requiredFolders)
            {
                fileSystem.CreateDirectory(PathRules.Combine(run.TargetFolder, folder));
            }

            foreach (var folder in run.FoldersWithRemovals.Where(folder => folder.Length > 0 && !requiredFolders.Contains(folder)))
            {
                var path = PathRules.Combine(run.TargetFolder, folder);
                if (fileSystem.DirectoryExists(path) && fileSystem.ListDirectory(path).Count == 0)
                {
                    fileSystem.DeleteEmptyDirectory(path);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            run.Failures.Add(new CopyFailure(run.TargetFolder, exception.Message));
        }
    }

    /// <summary>Everything that belongs to one reconciling run.</summary>
    private sealed class Run(Project project, CopyLayout layout, string targetFolder, UniqueFileNamer namer)
    {
        public Project Project { get; } = project;

        public CopyLayout Layout { get; } = layout;

        public string TargetFolder { get; } = targetFolder;

        public UniqueFileNamer Namer { get; } = namer;

        public List<CopyFailure> Failures { get; } = [];

        public HashSet<string> FoldersWithRemovals { get; } = new(StringComparer.OrdinalIgnoreCase);

        public int Copied { get; set; }

        public int Removed { get; set; }
    }
}
