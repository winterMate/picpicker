using PicPicker.Core.Copying;
using PicPicker.Core.IO;
using PicPicker.Core.Model;
using PicPicker.Core.Persistence;
using PicPicker.Core.Scanning;

namespace PicPicker.Core.Projects;

/// <summary>
/// A project the user is working on: its state, the images found in its source folders,
/// and the operations that touch the target folder. Every change is saved automatically.
/// </summary>
/// <remarks>
/// A preview is the exception: it only shows the images of a folder. It has no target folder
/// and no project file, so nothing is saved and nothing can be copied.
/// </remarks>
public sealed class OpenProject
{
    private static readonly SelectionLayout Selection = new();
    private static readonly RecipientFolderLayout RecipientFolders = new();

    private readonly IFileSystem _fileSystem;
    private readonly ProjectAutoSaver? _autoSaver;

    internal OpenProject(Project project, string targetFolder, IFileSystem fileSystem, ProjectRepository repository)
    {
        Project = project;
        TargetFolder = targetFolder;
        _fileSystem = fileSystem;
        _autoSaver = new ProjectAutoSaver(repository, targetFolder);

        Project.Changed += (_, _) => _autoSaver.Request(Project.Snapshot);
    }

    /// <summary>Creates a preview: the images of the project's source folders without a target folder.</summary>
    internal OpenProject(Project project, IFileSystem fileSystem)
    {
        Project = project;
        TargetFolder = string.Empty;
        _fileSystem = fileSystem;
    }

    /// <summary>The project state and the operations that change it.</summary>
    public Project Project { get; }

    /// <summary>The folder that holds the copies and the project file; empty for a preview.</summary>
    public string TargetFolder { get; }

    /// <summary>True if this only shows images and is not stored anywhere yet.</summary>
    public bool IsPreview => _autoSaver is null;

    /// <summary>The images currently found in the source folders. Empty until the first scan.</summary>
    public ImageCatalog Catalog { get; private set; } = ImageCatalog.Empty;

    /// <summary>Counts decisions over the images currently found.</summary>
    public ProjectStatistics Statistics
    {
        get
        {
            var snapshot = Project.Snapshot;
            var kept = 0;
            var rejected = 0;

            foreach (var image in Catalog.Images)
            {
                switch (snapshot.StateOf(image.Key).Decision)
                {
                    case Decision.Keep:
                        kept++;
                        break;
                    case Decision.Reject:
                        rejected++;
                        break;
                }
            }

            return new ProjectStatistics(Catalog.Images.Count, kept, rejected);
        }
    }

    /// <summary>Number of images whose copy in the target folder does not match the selection yet.</summary>
    public int PendingSelectionChanges => CopyPlanner.Plan(Project.Snapshot, Catalog, Selection).Count;

    /// <summary>Number of images whose copy in a recipient folder does not match the assignments yet.</summary>
    public int PendingFinalizeChanges => CopyPlanner.Plan(Project.Snapshot, Catalog, RecipientFolders).Count;

    /// <summary>Reads the source folders again and replaces <see cref="Catalog"/>.</summary>
    public async Task ScanAsync(IProgress<int>? progress, CancellationToken cancellationToken)
    {
        var scanner = new ImageScanner(_fileSystem);

        // Back on the thread of the caller: the catalog is read from there.
        Catalog = await scanner
            .ScanAsync(Project.ActiveSources, IsPreview ? null : TargetFolder, progress, cancellationToken)
            .ConfigureAwait(true);
    }

    /// <summary>"Save selection": makes the target folder contain exactly the kept images.</summary>
    public Task<CopyReport> SaveSelectionAsync(IProgress<CopyProgress>? progress, CancellationToken cancellationToken)
    {
        return new CopyReconciler(_fileSystem).RunAsync(Project, Catalog, Selection, TargetFolder, progress, cancellationToken);
    }

    /// <summary>"Finalize": makes the recipient folders contain exactly the assigned images.</summary>
    public Task<CopyReport> FinalizeAsync(IProgress<CopyProgress>? progress, CancellationToken cancellationToken)
    {
        return new CopyReconciler(_fileSystem).RunAsync(Project, Catalog, RecipientFolders, TargetFolder, progress, cancellationToken);
    }

    /// <summary>
    /// Waits until the latest state is written to the project file.
    /// Returns null on success, otherwise the reason it could not be written.
    /// </summary>
    public Task<ProjectStorageError?> FlushAsync()
    {
        return _autoSaver?.FlushAsync() ?? Task.FromResult<ProjectStorageError?>(null);
    }
}
