using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace PicPicker.Core.Persistence;

/// <summary>
/// The code that reads and writes the project file as JSON, generated at build time, so that
/// nothing about the format depends on reflection at run time.
/// </summary>
[JsonSerializable(typeof(ProjectDocument))]
[JsonSerializable(typeof(JsonObject))]
internal sealed partial class ProjectJsonContext : JsonSerializerContext;
