namespace PicPicker.Core.Copying;

/// <summary>Result of reconciling the target folder with the project.</summary>
/// <param name="Copied">Number of copies created.</param>
/// <param name="Removed">Number of copies removed.</param>
/// <param name="Failures">Images that could not be handled; they stay pending.</param>
/// <param name="WasCancelled">True if the user stopped before all images were handled.</param>
public sealed record CopyReport(int Copied, int Removed, IReadOnlyList<CopyFailure> Failures, bool WasCancelled);
