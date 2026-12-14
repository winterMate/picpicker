using System.Collections.Immutable;

namespace PicPicker.Core.Model;

/// <summary>
/// An immutable set of texts that compares by content, so that records holding one
/// still compare by value. Items are kept in a stable (ordinal) order.
/// </summary>
public sealed record StringSet
{
    private StringSet(ImmutableSortedSet<string> items)
    {
        Items = items;
    }

    /// <summary>The set without items.</summary>
    public static StringSet Empty { get; } = new(ImmutableSortedSet.Create<string>(StringComparer.Ordinal));

    /// <summary>The items in ordinal order.</summary>
    public ImmutableSortedSet<string> Items { get; }

    /// <summary>True if the set has no items.</summary>
    public bool IsEmpty => Items.IsEmpty;

    /// <summary>Creates a set from the given items; duplicates collapse.</summary>
    public static StringSet Of(params IEnumerable<string> items) => new(Empty.Items.Union(items));

    /// <summary>Tells whether the item is in the set.</summary>
    public bool Contains(string item) => Items.Contains(item);

    /// <summary>Returns the set with the item added.</summary>
    public StringSet With(string item) => new(Items.Add(item));

    /// <summary>Returns the set with the item removed.</summary>
    public StringSet Without(string item) => new(Items.Remove(item));

    /// <inheritdoc />
    public bool Equals(StringSet? other) => other is not null && Items.SetEquals(other.Items);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var item in Items)
        {
            hash.Add(item, StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }
}
