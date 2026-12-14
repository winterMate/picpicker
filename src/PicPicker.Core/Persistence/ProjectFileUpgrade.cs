using System.Text.Json;
using System.Text.Json.Nodes;

namespace PicPicker.Core.Persistence;

/// <summary>
/// Rewrites a project file of an older format version into the current one before it is
/// validated, so that the rest of the application only ever deals with the current format.
/// </summary>
internal static class ProjectFileUpgrade
{
    private const string VersionProperty = "version";
    private const string ImagesProperty = "images";
    private const string AssignedToProperty = "assignedTo";
    private const string FinalCopyProperty = "finalCopy";
    private const string FinalCopiesProperty = "finalCopies";

    /// <summary>Returns the document in the current format version; a current document is returned as it is.</summary>
    public static JsonElement ToCurrentVersion(JsonElement root)
    {
        if (!root.TryGetProperty(VersionProperty, out var version)
            || version.ValueKind != JsonValueKind.Number
            || !version.TryGetInt32(out var number)
            || number != 1)
        {
            return root;
        }

        var document = JsonNode.Parse(root.GetRawText())!.AsObject();
        UpgradeFromVersion1(document);
        return JsonSerializer.SerializeToElement(document, ProjectJsonContext.Default.JsonObject);
    }

    /// <summary>
    /// Version 1 allowed one assignment and one final copy per image. Version 2 stores both as lists.
    /// Anything that is not shaped like version 1 is left alone and rejected by the schema afterwards.
    /// </summary>
    private static void UpgradeFromVersion1(JsonObject document)
    {
        document[VersionProperty] = 2;

        if (document[ImagesProperty] is not JsonArray images)
        {
            return;
        }

        foreach (var image in images.OfType<JsonObject>())
        {
            if (image[AssignedToProperty] is JsonValue assignedTo)
            {
                image[AssignedToProperty] = new JsonArray(assignedTo.DeepClone());
            }

            if (image[FinalCopyProperty] is JsonValue finalCopy)
            {
                image.Remove(FinalCopyProperty);
                image[FinalCopiesProperty] = new JsonArray(finalCopy.DeepClone());
            }
        }
    }
}
