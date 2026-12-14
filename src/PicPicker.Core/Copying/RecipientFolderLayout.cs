using PicPicker.Core.Model;

namespace PicPicker.Core.Copying;

/// <summary>
/// "Finalize": every kept image lies in the folder of each recipient it is assigned to.
/// An image assigned to "All" lies in the project's folder for "All" if it has one, otherwise in the folder of every recipient.
/// </summary>
public sealed class RecipientFolderLayout : CopyLayout
{
    /// <inheritdoc />
    public override IReadOnlyList<string> DesiredFolders(ProjectSnapshot project, ImageState state)
    {
        return state.Decision == Decision.Keep
            ? project.FoldersOf(state.AssignedTo)
            : [];
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> CurrentCopies(ImageState state) => state.FinalCopies.Items;

    /// <inheritdoc />
    public override void RecordCopied(Project project, ImageKey key, string copy) => project.RecordFinalCopyAdded(key, copy);

    /// <inheritdoc />
    public override void RecordRemoved(Project project, ImageKey key, string copy) => project.RecordFinalCopyRemoved(key, copy);

    /// <inheritdoc />
    public override IEnumerable<string> RequiredFolders(ProjectSnapshot project)
    {
        var recipientFolders = project.Recipients.Select(recipient => recipient.Name);
        return project.AllFolder is null ? recipientFolders : recipientFolders.Append(project.AllFolder);
    }
}
