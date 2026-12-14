using PicPicker.Core.Common;
using PicPicker.Core.IO;
using PicPicker.Core.Model;
using PicPicker.Core.Persistence;

namespace PicPicker.Core.Projects;

/// <summary>Creates new projects and opens existing ones.</summary>
public sealed class ProjectService(IFileSystem fileSystem, TimeProvider clock)
{
    private readonly ProjectRepository _repository = new(fileSystem);

    /// <summary>Returns true if the folder already holds a project.</summary>
    public bool ProjectExistsIn(string targetFolder) => _repository.ExistsIn(targetFolder);

    /// <summary>
    /// Creates a project and writes its project file into the target folder,
    /// creating the folder if needed. An existing project is never overwritten.
    /// </summary>
    /// <param name="request">Name, source folders and target folder of the project.</param>
    /// <param name="cancellationToken">Gives up as long as nothing is written; a project file once written stays.</param>
    public Task<Result<OpenProject, ProjectStorageError>> CreateAsync(NewProjectRequest request, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Create(request, cancellationToken), cancellationToken);
    }

    /// <summary>Opens the project stored in the given project file.</summary>
    /// <param name="projectFilePath">The project file.</param>
    /// <param name="cancellationToken">Gives up as long as the file is not read.</param>
    public Task<Result<OpenProject, ProjectLoadError>> OpenAsync(string projectFilePath, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Open(projectFilePath, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Shows the images of a folder without creating a project: nothing is written anywhere.
    /// A real project is created with <see cref="CreateAsync"/> once the user starts deciding.
    /// </summary>
    public OpenProject OpenPreview(string sourceFolder)
    {
        var folder = PathRules.Normalize(sourceFolder);
        var name = Path.GetFileName(folder) is { Length: > 0 } folderName ? folderName : folder;
        return new OpenProject(new Project(Project.CreateNew(name, [folder], clock), clock), fileSystem);
    }

    private Result<OpenProject, ProjectStorageError> Create(NewProjectRequest request, CancellationToken cancellationToken)
    {
        var targetFolder = PathRules.Normalize(request.TargetFolder);
        if (_repository.ExistsIn(targetFolder))
        {
            var path = ProjectFileFormat.PathIn(targetFolder);
            return Result<OpenProject, ProjectStorageError>.Failure(new ProjectStorageError(path, "A project already exists in this folder."));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = Project.CreateNew(request.Name, request.SourceFolders, clock);
        var error = _repository.Save(snapshot, targetFolder);

        return error is null
            ? Result<OpenProject, ProjectStorageError>.Success(Open(snapshot, targetFolder))
            : Result<OpenProject, ProjectStorageError>.Failure(error);
    }

    private Result<OpenProject, ProjectLoadError> Open(string projectFilePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fullPath = Path.GetFullPath(projectFilePath);
        var loaded = _repository.Load(fullPath);

        return loaded.IsSuccess
            ? Result<OpenProject, ProjectLoadError>.Success(Open(loaded.Value, Path.GetDirectoryName(fullPath)!))
            : Result<OpenProject, ProjectLoadError>.Failure(loaded.Error);
    }

    private OpenProject Open(ProjectSnapshot snapshot, string targetFolder)
    {
        return new OpenProject(new Project(snapshot, clock), targetFolder, fileSystem, _repository);
    }
}
