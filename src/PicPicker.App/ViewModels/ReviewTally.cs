using PicPicker.Core.Model;
using PicPicker.Core.Projects;

namespace PicPicker.App.ViewModels;

/// <summary>The numbers of a project at one moment: how many images are decided, saved and assigned.</summary>
/// <param name="Total">Number of images in the project.</param>
/// <param name="Kept">Number of kept images.</param>
/// <param name="Rejected">Number of rejected images.</param>
/// <param name="PendingChanges">Number of changes "save selection" would still carry out.</param>
/// <param name="Unassigned">Number of kept images that are not assigned to anyone.</param>
/// <param name="WithoutFolder">
/// Number of kept images that finalizing would put into no folder: the unassigned ones and,
/// as long as there are neither names nor a folder for "All", the ones assigned to "All".
/// </param>
/// <param name="PerRecipient">Number of kept images per recipient ID, "All" included.</param>
internal sealed record ReviewTally(
    int Total,
    int Kept,
    int Rejected,
    int PendingChanges,
    int Unassigned,
    int WithoutFolder,
    IReadOnlyDictionary<string, int> PerRecipient)
{
    /// <summary>The numbers of a project without images.</summary>
    public static ReviewTally Empty { get; } = new(0, 0, 0, 0, 0, 0, new Dictionary<string, int>());

    /// <summary>Number of images without a decision.</summary>
    public int Open => Total - Kept - Rejected;

    /// <summary>Number of kept images assigned to the given recipient.</summary>
    public int AssignedTo(string recipientId) => PerRecipient.GetValueOrDefault(recipientId);

    /// <summary>Counts the project as it is now.</summary>
    public static ReviewTally Of(OpenProject project)
    {
        var snapshot = project.Project.Snapshot;
        var statistics = project.Statistics;
        var kept = project.Catalog.Images
            .Select(image => snapshot.StateOf(image.Key))
            .Where(state => state.Decision == Decision.Keep)
            .ToList();

        return new ReviewTally(
            statistics.Total,
            statistics.Kept,
            statistics.Rejected,
            project.PendingSelectionChanges,
            kept.Count(state => state.AssignedTo.IsEmpty),
            kept.Count(state => snapshot.FoldersOf(state.AssignedTo).Count == 0),
            kept.SelectMany(state => state.AssignedTo.Items)
                .CountBy(recipientId => recipientId)
                .ToDictionary(pair => pair.Key, pair => pair.Value));
    }
}
