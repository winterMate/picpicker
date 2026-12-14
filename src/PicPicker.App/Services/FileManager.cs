using System.ComponentModel;
using System.Diagnostics;

namespace PicPicker.App.Services;

/// <summary>Opens folders in Explorer, Finder or the Linux desktop's file manager.</summary>
internal sealed class FileManager : IFileManager
{
    private const string WindowsCommand = "explorer.exe";
    private const string MacCommand = "open";
    private const string LinuxCommand = "xdg-open";

    /// <inheritdoc />
    public bool ShowFolder(string folder)
    {
        var command = OperatingSystem.IsWindows() ? WindowsCommand
            : OperatingSystem.IsMacOS() ? MacCommand
            : LinuxCommand;

        try
        {
            var startInfo = new ProcessStartInfo(command) { UseShellExecute = false };
            startInfo.ArgumentList.Add(folder);
            using var process = Process.Start(startInfo);
            return process is not null;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}
