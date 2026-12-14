namespace PicPicker.Core.Persistence;

/// <summary>Describes why a project file was rejected.</summary>
/// <param name="Kind">The kind of problem.</param>
/// <param name="Location">Where in the document the problem is, as a JSON pointer; null if not applicable.</param>
/// <param name="Detail">Technical detail in English; null if there is none.</param>
public sealed record ProjectLoadError(ProjectLoadErrorKind Kind, string? Location = null, string? Detail = null);
