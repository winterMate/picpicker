using System.Text.Json;
using Json.Schema;

namespace PicPicker.Core.Persistence;

/// <summary>The JSON schema of the project file, embedded in this assembly.</summary>
public static class ProjectSchema
{
    private const string ResourceName = "picpicker-project.schema.json";

    private static readonly string SchemaText = ReadEmbeddedSchema();

    private static readonly Lazy<JsonSchema> Schema = new(() => JsonSchema.FromText(SchemaText));

    private static readonly EvaluationOptions Options = new()
    {
        OutputFormat = OutputFormat.List,
        RequireFormatValidation = true,
    };

    /// <summary>The schema as JSON text.</summary>
    public static string Text => SchemaText;

    /// <summary>
    /// Checks a document against the schema.
    /// Returns null if it is valid, otherwise the first violation.
    /// </summary>
    public static ProjectLoadError? FindFirstViolation(JsonElement document)
    {
        var results = Schema.Value.Evaluate(document, Options);
        if (results.IsValid)
        {
            return null;
        }

        var failed = (results.Details ?? []).FirstOrDefault(detail => detail.Errors is { Count: > 0 });
        var location = failed?.InstanceLocation.ToString();
        var reason = failed?.Errors?.Values.FirstOrDefault();

        return new ProjectLoadError(ProjectLoadErrorKind.SchemaViolation, string.IsNullOrEmpty(location) ? "/" : location, reason);
    }

    private static string ReadEmbeddedSchema()
    {
        using var stream = typeof(ProjectSchema).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
