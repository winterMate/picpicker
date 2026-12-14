using PicPicker.Core.Model;

namespace PicPicker.Core.Copying;

/// <summary>"Save selection": every kept image lies flat in the target folder.</summary>
public sealed class SelectionLayout : CopyLayout
{
    /// <inheritdoc />
    public override IReadOnlyList<string> DesiredFolders(ProjectSnapshot project, ImageState state)
    {
        return state.Decision == Decision.Keep ? [string.Empty] : [];
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> CurrentCopies(ImageState state)
    {
        return state.SelectionCopy is null ? [] : [state.SelectionCopy];
    }

    /// <inheritdoc />
    public override void RecordCopied(Project project, ImageKey key, string copy) => project.RecordSelectionCopy(key, copy);

    /// <inheritdoc />
    public override void RecordRemoved(Project project, ImageKey key, string copy) => project.RecordSelectionCopy(key, null);
}
