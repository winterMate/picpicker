using PicPicker.Core.IO;
using PicPicker.Core.Model;
using PicPicker.Core.Persistence;
using PicPicker.Core.Projects;

namespace PicPicker.Tests.Support;

/// <summary>
/// A project on disk for one test: two source folders ("camera" and "phone") and a target folder.
/// </summary>
internal sealed class ProjectFixture : IAsyncDisposable
{

    private readonly IFileSystem _fileSystem;
    private readonly List<OpenProject> _openedProjects = [];

    public ProjectFixture(IFileSystem? fileSystem = null)
    {
        _fileSystem = fileSystem ?? new PhysicalFileSystem();
        Camera = Folder.CreateFolder("camera");
        Phone = Folder.CreateFolder("phone");
        Target = Folder.PathOf("target");
    }

    public TemporaryFolder Folder { get; } = new();

    public string Camera { get; }

    public string Phone { get; }

    public string Target { get; }

    public string ProjectFilePath => ProjectFileFormat.PathIn(Target);

    public ProjectService Service => new(_fileSystem, FixedClock.Default);

    /// <summary>Creates the project, scans its source folders and returns it.</summary>
    public async Task<OpenProject> CreateAsync(params string[] sourceFolders)
    {
        var sources = sourceFolders.Length > 0 ? sourceFolders : [Camera, Phone];
        var created = await Service.CreateAsync(new NewProjectRequest("Test project", sources, Target));
        Assert.True(created.IsSuccess, created.Error?.Detail);

        _openedProjects.Add(created.Value);
        await created.Value.ScanAsync(progress: null, TestContext.Current.CancellationToken);
        return created.Value;
    }

    /// <summary>Opens the project again from its project file and scans its source folders.</summary>
    public async Task<OpenProject> ReopenAsync()
    {
        var opened = await Service.OpenAsync(ProjectFilePath);
        Assert.True(opened.IsSuccess, opened.Error?.Detail);

        _openedProjects.Add(opened.Value);
        await opened.Value.ScanAsync(progress: null, TestContext.Current.CancellationToken);
        return opened.Value;
    }

    /// <summary>Creates the project even if the target folder already contains other files.</summary>
    public Task<OpenProject> ReopenOrCreateAsync()
    {
        return File.Exists(ProjectFilePath) ? ReopenAsync() : CreateAsync();
    }

    /// <summary>Returns the key of the image with the given path inside the first or the given source folder.</summary>
    public static ImageKey Key(string relativePath, string sourceId = "s1") => new(sourceId, relativePath);

    public async ValueTask DisposeAsync()
    {
        // Background writes must be finished before the folder can be deleted.
        foreach (var project in _openedProjects)
        {
            await project.FlushAsync();
        }

        Folder.Dispose();
    }
}
