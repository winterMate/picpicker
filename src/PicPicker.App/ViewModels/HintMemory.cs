namespace PicPicker.App.ViewModels;

/// <summary>
/// Knows which hints the user still wants to see. It belongs to the application, not to a
/// project: whoever has learned a step in one project knows it in the next.
/// </summary>
internal sealed class HintMemory
{
    private readonly HashSet<Hint> _seen;

    /// <summary>Creates a memory in which no hint has been seen.</summary>
    public HintMemory()
        : this([], isOff: false)
    {
    }

    /// <summary>Creates a memory from what was stored.</summary>
    /// <param name="seenNames">Names of the hints seen; names that no hint has are ignored.</param>
    /// <param name="isOff">True if the user asked for no more hints.</param>
    public HintMemory(IEnumerable<string> seenNames, bool isOff)
    {
        _seen = [];
        foreach (var name in seenNames)
        {
            if (Enum.TryParse<Hint>(name, out var hint) && Enum.IsDefined(hint))
            {
                _seen.Add(hint);
            }
        }

        IsOff = isOff;
    }

    /// <summary>Raised when what is remembered has changed and should be stored.</summary>
    public event EventHandler? Changed;

    /// <summary>True if the user asked for no more hints.</summary>
    public bool IsOff { get; private set; }

    /// <summary>Names of the hints seen, as they are stored.</summary>
    public IReadOnlyList<string> SeenNames => _seen.Order().Select(hint => hint.ToString()).ToList();

    /// <summary>True if the hint should be shown when it fits.</summary>
    public bool IsWanted(Hint hint) => !IsOff && !_seen.Contains(hint);

    /// <summary>Remembers that the user has dealt with the hint: acknowledged it, or done what it describes.</summary>
    public void MarkSeen(Hint hint)
    {
        if (_seen.Add(hint))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Shows no hint any more.</summary>
    public void SwitchOff()
    {
        if (!IsOff)
        {
            IsOff = true;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Shows every hint again, as on the first start.</summary>
    public void Restart()
    {
        if (IsOff || _seen.Count > 0)
        {
            IsOff = false;
            _seen.Clear();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
