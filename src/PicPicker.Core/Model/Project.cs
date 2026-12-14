using System.Collections.Immutable;
using System.Globalization;
using PicPicker.Core.IO;

namespace PicPicker.Core.Model;

/// <summary>
/// The one place where the state of the open project changes. All changes go through
/// named operations; each of them raises <see cref="Changed"/> so the state can be saved.
/// </summary>
public sealed class Project
{
    private const string SourceIdPrefix = "s";
    private const string RecipientIdPrefix = "n";

    private readonly TimeProvider _clock;

    /// <summary>Creates a project that continues from a stored state.</summary>
    public Project(ProjectSnapshot snapshot, TimeProvider clock)
    {
        Snapshot = snapshot;
        _clock = clock;
    }

    /// <summary>Raised after every change.</summary>
    public event EventHandler? Changed;

    /// <summary>The current state.</summary>
    public ProjectSnapshot Snapshot { get; private set; }

    /// <summary>Source folders that are scanned, in display order.</summary>
    public IReadOnlyList<SourceFolder> ActiveSources => Snapshot.Sources.Where(source => !source.IsRemoved).ToList();

    /// <summary>Creates the state of a new, empty project.</summary>
    public static ProjectSnapshot CreateNew(string name, IEnumerable<string> sourcePaths, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        var sources = sourcePaths
            .Select((path, index) => new SourceFolder(FormatId(SourceIdPrefix, index + 1), PathRules.Normalize(path)))
            .ToImmutableList();

        return new ProjectSnapshot(
            name,
            AllFolder: null,
            CreatedAt: now,
            ModifiedAt: now,
            sources,
            ImmutableList<Recipient>.Empty,
            ImmutableDictionary<ImageKey, ImageState>.Empty,
            LastPosition: null);
    }

    /// <summary>Marks an image as keep, reject or open again.</summary>
    public void SetDecision(ImageKey key, Decision decision)
    {
        UpdateState(key, state => state with { Decision = decision });
    }

    /// <summary>
    /// Adds the image to a recipient, or takes it away again if it is already assigned to it.
    /// "All" stands alone: choosing it replaces the recipients, choosing a recipient replaces "All".
    /// </summary>
    public void ToggleAssignment(ImageKey key, string recipientId)
    {
        UpdateState(key, state => state with { AssignedTo = Toggle(state.AssignedTo, recipientId) });
    }

    /// <summary>Removes every assignment of an image.</summary>
    public void ClearAssignments(ImageKey key)
    {
        UpdateState(key, state => state with { AssignedTo = StringSet.Empty });
    }

    /// <summary>Notes the copy made by "save selection"; null notes that it was removed.</summary>
    public void RecordSelectionCopy(ImageKey key, string? copy)
    {
        UpdateState(key, state => state with { SelectionCopy = copy });
    }

    /// <summary>Notes a copy made by "finalize".</summary>
    public void RecordFinalCopyAdded(ImageKey key, string copy)
    {
        UpdateState(key, state => state with { FinalCopies = state.FinalCopies.With(copy) });
    }

    /// <summary>Notes that a copy made by "finalize" was removed.</summary>
    public void RecordFinalCopyRemoved(ImageKey key, string copy)
    {
        UpdateState(key, state => state with { FinalCopies = state.FinalCopies.Without(copy) });
    }

    /// <summary>Puts an image back into an earlier state. Used for undo.</summary>
    public void RestoreState(ImageState earlier)
    {
        // Copies are facts about the target folder, not something undo may rewind.
        UpdateState(earlier.Key, state => state with { Decision = earlier.Decision, AssignedTo = earlier.AssignedTo });
    }

    /// <summary>
    /// Chooses where images assigned to "All" go when finalizing: into a folder of their own
    /// with the given name, or (null) into the folder of every recipient.
    /// </summary>
    public void SetAllFolder(string? folderName)
    {
        if (Snapshot.AllFolder != folderName)
        {
            Apply(Snapshot with { AllFolder = folderName });
        }
    }

    /// <summary>Remembers which image is shown.</summary>
    public void SetLastPosition(ImageKey? position)
    {
        if (Snapshot.LastPosition != position)
        {
            Apply(Snapshot with { LastPosition = position });
        }
    }

    /// <summary>Adds a recipient. The caller has validated the name.</summary>
    public Recipient AddRecipient(string name, string icon)
    {
        var recipient = new Recipient(NextId(RecipientIdPrefix, Snapshot.Recipients.Select(r => r.Id)), name, icon);
        Apply(Snapshot with { Recipients = Snapshot.Recipients.Add(recipient) });
        return recipient;
    }

    /// <summary>Changes name and icon of a recipient. The caller has validated the name.</summary>
    public void UpdateRecipient(string recipientId, string name, string icon)
    {
        var index = Snapshot.Recipients.FindIndex(recipient => recipient.Id == recipientId);
        if (index < 0)
        {
            return;
        }

        var updated = Snapshot.Recipients[index] with { Name = name, Icon = icon };
        Apply(Snapshot with { Recipients = Snapshot.Recipients.SetItem(index, updated) });
    }

    /// <summary>Removes a recipient. Images assigned to it lose that assignment.</summary>
    public void RemoveRecipient(string recipientId)
    {
        var states = Snapshot.States;
        foreach (var state in Snapshot.States.Values.Where(state => state.AssignedTo.Contains(recipientId)))
        {
            states = WithState(states, state with { AssignedTo = state.AssignedTo.Without(recipientId) });
        }

        Apply(Snapshot with
        {
            Recipients = Snapshot.Recipients.RemoveAll(recipient => recipient.Id == recipientId),
            States = states,
        });
    }

    /// <summary>
    /// Sets the folders to scan, in display order. Known folders keep their ID and thereby
    /// their decisions. Folders no longer listed are marked removed if images still refer to them.
    /// </summary>
    public void SetSourceFolders(IEnumerable<string> paths)
    {
        var active = new List<SourceFolder>();
        foreach (var path in paths.Select(PathRules.Normalize))
        {
            var known = Snapshot.Sources.Find(source => PathRules.AreSame(source.Path, path));
            var usedIds = Snapshot.Sources.Concat(active).Select(source => source.Id);
            active.Add(known is null
                ? new SourceFolder(NextId(SourceIdPrefix, usedIds), path)
                : known with { IsRemoved = false });
        }

        var referencedIds = Snapshot.States.Keys.Select(key => key.SourceId).ToHashSet();
        var removed = Snapshot.Sources
            .Where(source => active.TrueForAll(kept => kept.Id != source.Id) && referencedIds.Contains(source.Id))
            .Select(source => source with { IsRemoved = true });

        Apply(Snapshot with { Sources = [.. active, .. removed] });
    }

    /// <summary>Points a source folder to a new location, for example after it was moved.</summary>
    public void RelocateSourceFolder(string sourceId, string newPath)
    {
        var index = Snapshot.Sources.FindIndex(source => source.Id == sourceId);
        if (index < 0)
        {
            return;
        }

        var relocated = Snapshot.Sources[index] with { Path = PathRules.Normalize(newPath) };
        Apply(Snapshot with { Sources = Snapshot.Sources.SetItem(index, relocated) });
    }

    private static ImmutableDictionary<ImageKey, ImageState> WithState(
        ImmutableDictionary<ImageKey, ImageState> states,
        ImageState state)
    {
        return state.IsDefault ? states.Remove(state.Key) : states.SetItem(state.Key, state);
    }

    private static StringSet Toggle(StringSet assignedTo, string recipientId)
    {
        if (assignedTo.Contains(recipientId))
        {
            return assignedTo.Without(recipientId);
        }

        return recipientId == Recipient.AllId
            ? StringSet.Of(Recipient.AllId)
            : assignedTo.Without(Recipient.AllId).With(recipientId);
    }

    private static string NextId(string prefix, IEnumerable<string> usedIds)
    {
        var highest = usedIds
            .Where(id => id.StartsWith(prefix, StringComparison.Ordinal))
            .Select(id => int.TryParse(id.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max();

        return FormatId(prefix, highest + 1);
    }

    private static string FormatId(string prefix, int number)
    {
        return prefix + number.ToString(CultureInfo.InvariantCulture);
    }

    private void UpdateState(ImageKey key, Func<ImageState, ImageState> change)
    {
        var before = Snapshot.StateOf(key);
        var after = change(before);
        if (after != before)
        {
            Apply(Snapshot with { States = WithState(Snapshot.States, after) });
        }
    }

    private void Apply(ProjectSnapshot changed)
    {
        Snapshot = changed with { ModifiedAt = _clock.GetUtcNow() };
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
