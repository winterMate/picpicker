using PicPicker.App.Services;

namespace PicPicker.Tests.Support;

/// <summary>A file manager that only remembers which folders it was asked to show.</summary>
internal sealed class FakeFileManager : IFileManager
{
    public List<string> ShownFolders { get; } = [];

    public bool ShowFolder(string folder)
    {
        ShownFolders.Add(folder);
        return true;
    }
}
