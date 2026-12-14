using System.Globalization;
using PicPicker.Core.Model;

namespace PicPicker.Core.Persistence;

/// <summary>Checks the rules of the project file that a JSON schema cannot express.</summary>
internal static class ProjectIntegrity
{
    /// <summary>Returns null if the document is consistent, otherwise the first problem.</summary>
    public static ProjectLoadError? FindFirstProblem(ProjectDocument document)
    {
        return FindDuplicateId(document.Sources.Select(source => source.Id), "sources")
            ?? FindDuplicateId(document.Names.Select(recipient => recipient.Id), "names")
            ?? FindBrokenImageReference(document)
            ?? FindBrokenLastPosition(document);
    }

    private static ProjectLoadError? FindDuplicateId(IEnumerable<string> ids, string listName)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var index = 0;
        foreach (var id in ids)
        {
            if (!seen.Add(id))
            {
                return Problem($"/{listName}/{index.ToString(CultureInfo.InvariantCulture)}/id", $"Duplicate ID '{id}'.");
            }

            index++;
        }

        return null;
    }

    private static ProjectLoadError? FindBrokenImageReference(ProjectDocument document)
    {
        var sourceIds = document.Sources.Select(source => source.Id).ToHashSet(StringComparer.Ordinal);
        var assignmentTargets = document.Names.Select(recipient => recipient.Id).Append(Recipient.AllId).ToHashSet(StringComparer.Ordinal);
        var seenImages = new HashSet<ImageKey>();

        for (var index = 0; index < document.Images.Count; index++)
        {
            var image = document.Images[index];
            var location = $"/images/{index.ToString(CultureInfo.InvariantCulture)}";

            if (!sourceIds.Contains(image.Source))
            {
                return Problem(location + "/source", $"Unknown source ID '{image.Source}'.");
            }

            var assignedTo = image.AssignedTo ?? [];
            var unknown = assignedTo.Find(id => !assignmentTargets.Contains(id));
            if (unknown is not null)
            {
                return Problem(location + "/assignedTo", $"Unknown recipient ID '{unknown}'.");
            }

            if (assignedTo.Count > 1 && assignedTo.Contains(Recipient.AllId))
            {
                return Problem(location + "/assignedTo", $"'{Recipient.AllId}' cannot be combined with recipient IDs.");
            }

            if (!seenImages.Add(new ImageKey(image.Source, image.Path)))
            {
                return Problem(location, "The image is listed more than once.");
            }
        }

        return null;
    }

    private static ProjectLoadError? FindBrokenLastPosition(ProjectDocument document)
    {
        var position = document.LastPosition;
        if (position is null || document.Sources.Any(source => source.Id == position.Source))
        {
            return null;
        }

        return Problem("/lastPosition/source", $"Unknown source ID '{position.Source}'.");
    }

    private static ProjectLoadError Problem(string location, string detail)
    {
        return new ProjectLoadError(ProjectLoadErrorKind.InconsistentData, location, detail);
    }
}
