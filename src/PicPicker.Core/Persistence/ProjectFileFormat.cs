namespace PicPicker.Core.Persistence;

/// <summary>Fixed values of the project file format.</summary>
public static class ProjectFileFormat
{
    /// <summary>Name of the project file inside the target folder.</summary>
    public const string FileName = "picpicker-project.json";

    /// <summary>Value of the "format" property.</summary>
    public const string FormatMarker = "picpicker-project";

    /// <summary>The format version this application writes.</summary>
    public const int Version = 2;

    /// <summary>The oldest format version this application still reads; older ones are upgraded on reading.</summary>
    public const int OldestReadableVersion = 1;

    /// <summary>Value of "decision" for a kept image.</summary>
    public const string DecisionKeep = "keep";

    /// <summary>Value of "decision" for a rejected image.</summary>
    public const string DecisionReject = "reject";

    /// <summary>Format of timestamps: ISO 8601 in UTC with second precision.</summary>
    public const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <summary>Returns the path of the project file for a target folder.</summary>
    public static string PathIn(string targetFolder) => Path.Combine(targetFolder, FileName);
}
