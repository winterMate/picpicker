using System.Collections.Immutable;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using PicPicker.Core.Common;
using PicPicker.Core.Model;

namespace PicPicker.Core.Persistence;

/// <summary>Converts between a project state and the JSON text of the project file.</summary>
public static class ProjectSerializer
{
    private const string FormatProperty = "format";
    private const string VersionProperty = "version";

    private static readonly ProjectJsonContext Json = new(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,

        // Keeps umlauts and other non-ASCII characters readable in the file.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    /// <summary>Writes a project state as JSON text.</summary>
    public static string Serialize(ProjectSnapshot snapshot)
    {
        return JsonSerializer.Serialize(ToDocument(snapshot), Json.ProjectDocument);
    }

    /// <summary>Reads a project state from JSON text, rejecting anything that is not a valid project file.</summary>
    public static Result<ProjectSnapshot, ProjectLoadError> Deserialize(string json)
    {
        try
        {
            using var parsed = JsonDocument.Parse(json);

            var error = FindFormatProblem(parsed.RootElement);
            if (error is not null)
            {
                return Result<ProjectSnapshot, ProjectLoadError>.Failure(error);
            }

            var current = ProjectFileUpgrade.ToCurrentVersion(parsed.RootElement);
            error = ProjectSchema.FindFirstViolation(current);
            if (error is not null)
            {
                return Result<ProjectSnapshot, ProjectLoadError>.Failure(error);
            }

            var document = current.Deserialize(Json.ProjectDocument)!;
            error = ProjectIntegrity.FindFirstProblem(document);

            return error is null
                ? Result<ProjectSnapshot, ProjectLoadError>.Success(ToSnapshot(document))
                : Result<ProjectSnapshot, ProjectLoadError>.Failure(error);
        }
        catch (JsonException exception)
        {
            return Result<ProjectSnapshot, ProjectLoadError>.Failure(
                new ProjectLoadError(ProjectLoadErrorKind.InvalidJson, Detail: exception.Message));
        }
    }

    /// <summary>
    /// Checks format marker and version before the schema, so that a file from an unknown
    /// version is reported as such and not as an arbitrary schema violation.
    /// </summary>
    private static ProjectLoadError? FindFormatProblem(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty(FormatProperty, out var format)
            || format.ValueKind != JsonValueKind.String
            || format.GetString() != ProjectFileFormat.FormatMarker)
        {
            return new ProjectLoadError(ProjectLoadErrorKind.NotAProjectFile);
        }

        if (root.TryGetProperty(VersionProperty, out var version)
            && version.ValueKind == JsonValueKind.Number
            && version.TryGetInt32(out var number)
            && number is < ProjectFileFormat.OldestReadableVersion or > ProjectFileFormat.Version)
        {
            return new ProjectLoadError(ProjectLoadErrorKind.UnsupportedVersion, Detail: number.ToString(CultureInfo.InvariantCulture));
        }

        return null;
    }

    private static ProjectDocument ToDocument(ProjectSnapshot snapshot)
    {
        return new ProjectDocument
        {
            Format = ProjectFileFormat.FormatMarker,
            Version = ProjectFileFormat.Version,
            Name = snapshot.Name,
            AllFolder = snapshot.AllFolder,
            CreatedAt = FormatTimestamp(snapshot.CreatedAt),
            ModifiedAt = FormatTimestamp(snapshot.ModifiedAt),
            Sources = snapshot.Sources
                .Select(source => new SourceDocument { Id = source.Id, Path = source.Path, Removed = source.IsRemoved ? true : null })
                .ToList(),
            Names = snapshot.Recipients
                .Select(recipient => new RecipientDocument { Id = recipient.Id, Name = recipient.Name, Icon = recipient.Icon })
                .ToList(),
            Images = snapshot.States.Values
                .OrderBy(state => state.Key.SourceId, StringComparer.Ordinal)
                .ThenBy(state => state.Key.RelativePath, StringComparer.Ordinal)
                .Select(ToDocument)
                .ToList(),
            LastPosition = snapshot.LastPosition is { } position
                ? new ImageReferenceDocument { Source = position.SourceId, Path = position.RelativePath }
                : null,
        };
    }

    private static ImageDocument ToDocument(ImageState state)
    {
        return new ImageDocument
        {
            Source = state.Key.SourceId,
            Path = state.Key.RelativePath,
            Decision = state.Decision switch
            {
                Decision.Keep => ProjectFileFormat.DecisionKeep,
                Decision.Reject => ProjectFileFormat.DecisionReject,
                _ => null,
            },
            AssignedTo = ToListOrNull(state.AssignedTo),
            SavedCopy = state.SelectionCopy,
            FinalCopies = ToListOrNull(state.FinalCopies),
        };
    }

    private static ProjectSnapshot ToSnapshot(ProjectDocument document)
    {
        return new ProjectSnapshot(
            document.Name,
            document.AllFolder,
            ParseTimestamp(document.CreatedAt),
            ParseTimestamp(document.ModifiedAt),
            document.Sources
                .Select(source => new SourceFolder(source.Id, source.Path, source.Removed == true))
                .ToImmutableList(),
            document.Names
                .Select(recipient => new Recipient(recipient.Id, recipient.Name, recipient.Icon))
                .ToImmutableList(),
            document.Images
                .Select(ToState)
                .Where(state => !state.IsDefault)
                .ToImmutableDictionary(state => state.Key),
            document.LastPosition is { } position ? new ImageKey(position.Source, position.Path) : null);
    }

    private static ImageState ToState(ImageDocument image)
    {
        var decision = image.Decision switch
        {
            ProjectFileFormat.DecisionKeep => Decision.Keep,
            ProjectFileFormat.DecisionReject => Decision.Reject,
            _ => Decision.Open,
        };

        return new ImageState(new ImageKey(image.Source, image.Path), decision)
        {
            AssignedTo = StringSet.Of(image.AssignedTo ?? []),
            SelectionCopy = image.SavedCopy,
            FinalCopies = StringSet.Of(image.FinalCopies ?? []),
        };
    }

    /// <summary>Empty lists are left out of the file.</summary>
    private static List<string>? ToListOrNull(StringSet set)
    {
        return set.IsEmpty ? null : [.. set.Items];
    }

    private static string FormatTimestamp(DateTimeOffset timestamp)
    {
        return timestamp.UtcDateTime.ToString(ProjectFileFormat.TimestampFormat, CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset ParseTimestamp(string text)
    {
        return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    }
}
