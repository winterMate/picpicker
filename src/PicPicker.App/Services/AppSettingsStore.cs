using System.Text.Json;
using PicPicker.Core.IO;

namespace PicPicker.App.Services;

/// <summary>Reads and writes the application's settings file.</summary>
internal sealed class AppSettingsStore(string settingsFilePath, IFileSystem fileSystem)
{
    private const string ApplicationFolderName = "PicPicker";
    private const string SettingsFileName = "settings.json";

    /// <summary>
    /// The settings file in the user's configuration folder: %AppData%\PicPicker on Windows,
    /// ~/Library/Application Support/PicPicker on macOS, ~/.config/PicPicker on Linux.
    /// </summary>
    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
        ApplicationFolderName,
        SettingsFileName);

    /// <summary>Returns the stored settings, or defaults if there are none or they cannot be read.</summary>
    public AppSettings Load()
    {
        try
        {
            return fileSystem.FileExists(settingsFilePath)
                ? JsonSerializer.Deserialize(fileSystem.ReadAllText(settingsFilePath), AppSettingsJsonContext.Default.AppSettings) ?? new AppSettings()
                : new AppSettings();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Settings are only conveniences; starting with defaults beats not starting.
            return new AppSettings();
        }
    }

    /// <summary>Stores the settings. Failing to do so is not worth interrupting the user for.</summary>
    public void Save(AppSettings settings)
    {
        try
        {
            fileSystem.CreateDirectory(Path.GetDirectoryName(settingsFilePath)!);
            fileSystem.WriteAllTextAtomically(settingsFilePath, JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Deliberately ignored, see summary.
        }
    }
}
