using PicPicker.Core.Model;

namespace PicPicker.Core.Copying;

/// <summary>
/// Describes one way in which images are copied into the target folder. "Save selection" and
/// "finalize" differ only in where copies belong and where they are noted; the reconciling is shared.
/// </summary>
public abstract class CopyLayout
{
    /// <summary>
    /// Returns the folders, relative to the target folder, in each of which the image should have
    /// one copy (an empty name is the target folder itself). Empty if it should have no copy.
    /// </summary>
    public abstract IReadOnlyList<string> DesiredFolders(ProjectSnapshot project, ImageState state);

    /// <summary>Returns the copies currently noted for the image.</summary>
    public abstract IReadOnlyList<string> CurrentCopies(ImageState state);

    /// <summary>Notes a new copy of the image in the project.</summary>
    public abstract void RecordCopied(Project project, ImageKey key, string copy);

    /// <summary>Notes in the project that a copy of the image was removed.</summary>
    public abstract void RecordRemoved(Project project, ImageKey key, string copy);

    /// <summary>Returns the folders that must exist after reconciling even if they stay empty.</summary>
    public virtual IEnumerable<string> RequiredFolders(ProjectSnapshot project) => [];
}
