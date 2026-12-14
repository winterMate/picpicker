using System.Collections.Immutable;

namespace PicPicker.Core.Model;

/// <summary>
/// Immutable state of a project at one moment. Because it never changes, it can be handed
/// to a background thread for writing while the user continues to work.
/// </summary>
/// <param name="Name">Project name.</param>
/// <param name="AllFolder">
/// Name of the folder of its own for images assigned to "All"; null if such images
/// go into the folder of every recipient instead.
/// </param>
/// <param name="CreatedAt">Creation time.</param>
/// <param name="ModifiedAt">Time of the last change.</param>
/// <param name="Sources">Source folders in display order, removed ones last.</param>
/// <param name="Recipients">Recipients in display order.</param>
/// <param name="States">State of every image that is not simply open.</param>
/// <param name="LastPosition">Image shown last, if known.</param>
public sealed record ProjectSnapshot(
    string Name,
    string? AllFolder,
    DateTimeOffset CreatedAt,
    DateTimeOffset ModifiedAt,
    ImmutableList<SourceFolder> Sources,
    ImmutableList<Recipient> Recipients,
    ImmutableDictionary<ImageKey, ImageState> States,
    ImageKey? LastPosition)
{
    /// <summary>Returns the stored state of an image, or an open state if nothing is stored.</summary>
    public ImageState StateOf(ImageKey key)
    {
        return States.TryGetValue(key, out var state) ? state : new ImageState(key);
    }

    /// <summary>
    /// Returns the folders an assignment leads to. "All" leads to its own folder if the project
    /// has one, otherwise to the folder of every recipient. IDs of unknown recipients lead nowhere.
    /// </summary>
    public IReadOnlyList<string> FoldersOf(StringSet assignedTo)
    {
        if (AllFolder is not null && assignedTo.Contains(Recipient.AllId))
        {
            return [AllFolder];
        }

        return Recipients
            .Where(recipient => assignedTo.Contains(Recipient.AllId) || assignedTo.Contains(recipient.Id))
            .Select(recipient => recipient.Name)
            .ToList();
    }
}
