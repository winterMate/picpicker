using PicPicker.Core.IO;
using PicPicker.Core.Projects;

namespace PicPicker.App.Services;

/// <summary>Everything the view models reach the outside world through; the tests pass in fakes.</summary>
/// <param name="Projects">Creates and opens projects.</param>
/// <param name="FileSystem">Tells whether files and folders exist.</param>
/// <param name="Settings">Stores the settings of the application.</param>
/// <param name="FolderPicker">Lets the user choose folders and files.</param>
/// <param name="FileManager">Shows folders in the file manager of the operating system.</param>
/// <param name="ImageLoader">Loads images for display.</param>
/// <param name="ErrorLog">Takes note of unexpected failures.</param>
/// <param name="Clock">The time.</param>
internal sealed record AppServices(
    ProjectService Projects,
    IFileSystem FileSystem,
    AppSettingsStore Settings,
    IFolderPicker FolderPicker,
    IFileManager FileManager,
    IImageLoader ImageLoader,
    IErrorLog ErrorLog,
    TimeProvider Clock);
