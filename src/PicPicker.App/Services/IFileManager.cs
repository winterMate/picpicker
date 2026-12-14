namespace PicPicker.App.Services;

/// <summary>The file manager of the operating system (Explorer, Finder, ...).</summary>
internal interface IFileManager
{
    /// <summary>Shows a folder in the file manager. Returns false if that was not possible.</summary>
    bool ShowFolder(string folder);
}
