namespace PicPicker.App.Localization;

/// <summary>
/// Chooses the plural form for a number. Each language names its rule in the resource
/// "PluralRule", so that a new language needs no code as long as one of these rules fits.
/// </summary>
internal static class PluralRules
{
    /// <summary>Form for exactly one, as in English and German.</summary>
    public const string One = "one";

    /// <summary>Form for a few (2–4 in Slavic languages).</summary>
    public const string Few = "few";

    /// <summary>Form for many (5 and more in Slavic languages).</summary>
    public const string Many = "many";

    /// <summary>The general form. Every text must have it.</summary>
    public const string Other = "other";

    private const string OneOtherRule = "one-other";
    private const string ZeroOneOtherRule = "zero-one-other";
    private const string OneFewManyRule = "one-few-many";

    /// <summary>Returns the form to use for <paramref name="count"/> under the named rule.</summary>
    /// <param name="rule">
    /// "one-other" (1 is singular), "zero-one-other" (0 and 1 are singular, as in French),
    /// "one-few-many" (Slavic languages) or "other" (no plural forms, as in Japanese).
    /// </param>
    /// <param name="count">The number the text is about.</param>
    public static string FormFor(string rule, int count)
    {
        var number = Math.Abs(count);
        return rule switch
        {
            OneOtherRule => number == 1 ? One : Other,
            ZeroOneOtherRule => number <= 1 ? One : Other,
            OneFewManyRule => SlavicFormFor(number),
            _ => Other,
        };
    }

    private static string SlavicFormFor(int number)
    {
        var lastDigit = number % 10;
        var lastTwoDigits = number % 100;

        if (lastDigit == 1 && lastTwoDigits != 11)
        {
            return One;
        }

        var endsInTwoToFour = lastDigit is >= 2 and <= 4;
        var isTeen = lastTwoDigits is >= 12 and <= 14;
        return endsInTwoToFour && !isTeen ? Few : Many;
    }
}
