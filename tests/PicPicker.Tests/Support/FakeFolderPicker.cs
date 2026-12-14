using PicPicker.App.Services;

namespace PicPicker.Tests.Support;

/// <summary>A folder picker that returns what the test has queued, as if the user had chosen it.</summary>
internal sealed class FakeFolderPicker : IFolderPicker
{
    /// <summary>The folder choices of the next dialogs, in order.</summary>
    public Queue<IReadOnlyList<string>> FolderChoices { get; } = new();

    /// <summary>The project file chosen in the next dialog.</summary>
    public string? ProjectFileChoice { get; set; }

    public Task<IReadOnlyList<string>> PickFoldersAsync(string title, bool allowMultiple)
    {
        return Task.FromResult(FolderChoices.Count > 0 ? FolderChoices.Dequeue() : []);
    }

    public Task<string?> PickProjectFileAsync(string title) => Task.FromResult(ProjectFileChoice);
}
