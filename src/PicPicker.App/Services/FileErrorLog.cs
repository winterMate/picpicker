using System.Globalization;

namespace PicPicker.App.Services;

/// <summary>
/// Writes the error log as a text file. Writing it never fails towards the caller: a log that
/// cannot be written must not become the next problem.
/// </summary>
internal sealed class FileErrorLog(string filePath, TimeProvider clock) : IErrorLog
{
    private const string FileName = "picpicker.log";
    private const string PreviousSuffix = ".1";
    private const long MaxFileLength = 1024 * 1024;
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    private readonly Lock _gate = new();

    /// <summary>The log file next to the settings file, in the user's configuration folder.</summary>
    public static string DefaultPath { get; } = Path.Combine(Path.GetDirectoryName(AppSettingsStore.DefaultPath)!, FileName);

    /// <inheritdoc />
    public string FilePath => filePath;

    /// <inheritdoc />
    public void Write(string message)
    {
        var timestamp = clock.GetUtcNow().UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        var entry = $"{timestamp} PicPicker {AppVersion.Current}{Environment.NewLine}{message}{Environment.NewLine}{Environment.NewLine}";

        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                StartNewFileIfFull();
                File.AppendAllText(filePath, entry);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Deliberately ignored, see summary.
            }
        }
    }

    /// <inheritdoc />
    public void Write(string context, Exception exception) => Write($"{context}{Environment.NewLine}{exception}");

    /// <summary>Keeps the log from growing without end: a full file becomes the one previous file.</summary>
    private void StartNewFileIfFull()
    {
        var file = new FileInfo(filePath);
        if (file.Exists && file.Length > MaxFileLength)
        {
            File.Move(filePath, filePath + PreviousSuffix, overwrite: true);
        }
    }
}
