using CommunityToolkit.Mvvm.ComponentModel;
using PicPicker.Core.IO;

namespace PicPicker.App.ViewModels;

/// <summary>A source folder in the list of the project setup page.</summary>
internal sealed partial class SourceFolderItem : ObservableObject
{
    private readonly IFileSystem _fileSystem;

    /// <summary>Creates an item.</summary>
    /// <param name="fileSystem">Tells whether the folder exists.</param>
    /// <param name="path">The folder.</param>
    /// <param name="sourceId">ID of the source folder if it already belongs to the project; null for a new one.</param>
    public SourceFolderItem(IFileSystem fileSystem, string path, string? sourceId = null)
    {
        _fileSystem = fileSystem;
        Path = path;
        SourceId = sourceId;
    }

    /// <summary>ID of the source folder if it already belongs to the project; null for a new one.</summary>
    public string? SourceId { get; }

    /// <summary>The folder.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMissing))]
    public partial string Path { get; set; }

    /// <summary>True if the folder does not exist at the moment.</summary>
    public bool IsMissing => !_fileSystem.DirectoryExists(Path);
}
