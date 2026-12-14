using PicPicker.Core.Common;
using PicPicker.Core.IO;
using PicPicker.Core.Model;

namespace PicPicker.Core.Persistence;

/// <summary>Reads and writes project files.</summary>
public sealed class ProjectRepository(IFileSystem fileSystem)
{
    /// <summary>Returns true if the folder already contains a project file.</summary>
    public bool ExistsIn(string targetFolder) => fileSystem.FileExists(ProjectFileFormat.PathIn(targetFolder));

    /// <summary>Reads the project file at the given path. The file is never modified.</summary>
    public Result<ProjectSnapshot, ProjectLoadError> Load(string projectFilePath)
    {
        if (!fileSystem.FileExists(projectFilePath))
        {
            return Result<ProjectSnapshot, ProjectLoadError>.Failure(new ProjectLoadError(ProjectLoadErrorKind.FileNotFound));
        }

        try
        {
            return ProjectSerializer.Deserialize(fileSystem.ReadAllText(projectFilePath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result<ProjectSnapshot, ProjectLoadError>.Failure(
                new ProjectLoadError(ProjectLoadErrorKind.Unreadable, Detail: exception.Message));
        }
    }

    /// <summary>
    /// Writes the project file into the target folder, creating the folder if needed.
    /// Returns null on success.
    /// </summary>
    public ProjectStorageError? Save(ProjectSnapshot snapshot, string targetFolder)
    {
        var path = ProjectFileFormat.PathIn(targetFolder);
        try
        {
            fileSystem.CreateDirectory(targetFolder);
            fileSystem.WriteAllTextAtomically(path, ProjectSerializer.Serialize(snapshot));
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new ProjectStorageError(path, exception.Message);
        }
    }
}
