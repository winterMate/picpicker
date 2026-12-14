namespace PicPicker.Core.Scanning;

/// <summary>
/// Compares strings the way people expect file names to be sorted:
/// runs of digits count as numbers ("image2" before "image10") and case is ignored.
/// </summary>
public sealed class NaturalStringComparer : IComparer<string>
{
    /// <summary>The shared instance.</summary>
    public static NaturalStringComparer Instance { get; } = new();

    /// <inheritdoc />
    public int Compare(string? x, string? y)
    {
        if (x is null || y is null)
        {
            return (x is null ? 0 : 1) - (y is null ? 0 : 1);
        }

        var result = CompareNaturally(x, y);

        // Names that differ only in case or leading zeros still need a stable order.
        return result != 0 ? result : string.CompareOrdinal(x, y);
    }

    private static int CompareNaturally(ReadOnlySpan<char> x, ReadOnlySpan<char> y)
    {
        var xIndex = 0;
        var yIndex = 0;

        while (xIndex < x.Length && yIndex < y.Length)
        {
            int result;
            if (char.IsAsciiDigit(x[xIndex]) && char.IsAsciiDigit(y[yIndex]))
            {
                result = CompareNumbers(ReadDigits(x, ref xIndex), ReadDigits(y, ref yIndex));
            }
            else
            {
                result = char.ToUpperInvariant(x[xIndex++]).CompareTo(char.ToUpperInvariant(y[yIndex++]));
            }

            if (result != 0)
            {
                return result;
            }
        }

        return (x.Length - xIndex).CompareTo(y.Length - yIndex);
    }

    private static ReadOnlySpan<char> ReadDigits(ReadOnlySpan<char> text, ref int index)
    {
        var start = index;
        while (index < text.Length && char.IsAsciiDigit(text[index]))
        {
            index++;
        }

        return text[start..index].TrimStart('0');
    }

    private static int CompareNumbers(ReadOnlySpan<char> x, ReadOnlySpan<char> y)
    {
        // Without leading zeros, the longer number is the larger one.
        return x.Length != y.Length ? x.Length.CompareTo(y.Length) : x.SequenceCompareTo(y);
    }
}
