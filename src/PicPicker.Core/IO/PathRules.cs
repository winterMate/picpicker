namespace PicPicker.Core.IO;

/// <summary>Rules for comparing and normalizing folder paths on the current platform.</summary>
public static class PathRules
{
    /// <summary>Separator used for relative paths inside the project file, on every platform.</summary>
    public const char PortableSeparator = '/';

    /// <summary>Compares absolute paths the way the current platform's file system usually does.</summary>
    public static StringComparer Comparer { get; } =
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>Returns the absolute form of a path without a trailing separator.</summary>
    public static string Normalize(string path)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }

    /// <summary>Returns true if both paths denote the same folder.</summary>
    public static bool AreSame(string first, string second)
    {
        return Comparer.Equals(Normalize(first), Normalize(second));
    }

    /// <summary>Returns true if <paramref name="path"/> lies somewhere below <paramref name="folder"/>.</summary>
    public static bool IsInside(string path, string folder)
    {
        var prefix = Normalize(folder) + Path.DirectorySeparatorChar;
        var comparison = Comparer == StringComparer.Ordinal ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return Normalize(path).StartsWith(prefix, comparison);
    }

    /// <summary>Turns a portable relative path from the project file into a path below <paramref name="folder"/>.</summary>
    public static string Combine(string folder, string portableRelativePath)
    {
        return Path.Combine(folder, portableRelativePath.Replace(PortableSeparator, Path.DirectorySeparatorChar));
    }

    /// <summary>Returns the folder part of a portable relative path, or an empty string if it has none.</summary>
    public static string PortableDirectoryOf(string portableRelativePath)
    {
        var separatorIndex = portableRelativePath.LastIndexOf(PortableSeparator);
        return separatorIndex < 0 ? string.Empty : portableRelativePath[..separatorIndex];
    }

    /// <summary>Returns the file name part of a portable relative path.</summary>
    public static string PortableFileNameOf(string portableRelativePath)
    {
        var separatorIndex = portableRelativePath.LastIndexOf(PortableSeparator);
        return portableRelativePath[(separatorIndex + 1)..];
    }
}
