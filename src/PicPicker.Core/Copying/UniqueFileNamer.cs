using System.Globalization;
using PicPicker.Core.IO;

namespace PicPicker.Core.Copying;

/// <summary>
/// Chooses file names for new copies so that no existing file is ever overwritten:
/// "holiday.jpg" becomes "holiday_2.jpg" if the name is taken.
/// </summary>
public sealed class UniqueFileNamer(IFileSystem fileSystem)
{
    private const int FirstSuffix = 2;

    // Names are compared without regard to case so that a target folder behaves the same on every platform.
    private readonly Dictionary<string, HashSet<string>> _takenNamesByFolder = new(PathRules.Comparer);

    /// <summary>Returns a free file name in the folder and marks it as taken.</summary>
    public string Reserve(string folder, string wantedFileName)
    {
        var takenNames = TakenNamesIn(folder);
        var baseName = Path.GetFileNameWithoutExtension(wantedFileName);
        var extension = Path.GetExtension(wantedFileName);

        var candidate = wantedFileName;
        for (var suffix = FirstSuffix; !takenNames.Add(candidate); suffix++)
        {
            candidate = $"{baseName}_{suffix.ToString(CultureInfo.InvariantCulture)}{extension}";
        }

        return candidate;
    }

    private HashSet<string> TakenNamesIn(string folder)
    {
        if (!_takenNamesByFolder.TryGetValue(folder, out var takenNames))
        {
            var existingNames = fileSystem.DirectoryExists(folder)
                ? fileSystem.ListDirectory(folder).Select(entry => entry.Name)
                : [];
            takenNames = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
            _takenNamesByFolder[folder] = takenNames;
        }

        return takenNames;
    }
}
