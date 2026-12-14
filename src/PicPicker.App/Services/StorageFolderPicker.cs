using Avalonia.Controls;
using Avalonia.Platform.Storage;
using PicPicker.Core.Persistence;

namespace PicPicker.App.Services;

/// <summary>Chooses folders and files with the native dialogs of the platform.</summary>
internal sealed class StorageFolderPicker(TopLevel owner) : IFolderPicker
{
    private const string ProjectFileTypeName = "PicPicker";
    private const string JsonPattern = "*.json";

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> PickFoldersAsync(string title, bool allowMultiple)
    {
        var options = new FolderPickerOpenOptions { Title = title, AllowMultiple = allowMultiple };
        var folders = await owner.StorageProvider.OpenFolderPickerAsync(options);

        return folders.Select(folder => folder.TryGetLocalPath()).OfType<string>().ToList();
    }

    /// <inheritdoc />
    public async Task<string?> PickProjectFileAsync(string title)
    {
        var options = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType(ProjectFileTypeName) { Patterns = [ProjectFileFormat.FileName, JsonPattern] }],
        };

        var files = await owner.StorageProvider.OpenFilePickerAsync(options);
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }
}
