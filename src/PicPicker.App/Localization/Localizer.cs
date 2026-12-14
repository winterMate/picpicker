using System.Globalization;
using System.Resources;

namespace PicPicker.App.Localization;

/// <summary>
/// Supplies every text the user sees, in the language chosen. English is the base
/// language; a text missing in another language appears in English.
/// </summary>
internal sealed class Localizer
{
    private const string ResourceBaseName = "PicPicker.App.Localization.Strings";
    private const string PluralRuleKey = "PluralRule";
    private const string BaseLanguageName = "en";
    private const string NumberFormat = "N0";

    private readonly ResourceManager _resources = new(ResourceBaseName, typeof(Localizer).Assembly);

    /// <summary>Creates a localizer that starts in the base language.</summary>
    public Localizer()
    {
        AvailableLanguages = FindAvailableLanguages();
        Language = AvailableLanguages[0];
    }

    /// <summary>Raised after the language changed.</summary>
    public event EventHandler? LanguageChanged;

    /// <summary>The languages the application ships with, base language first.</summary>
    public IReadOnlyList<CultureInfo> AvailableLanguages { get; }

    /// <summary>The language currently shown.</summary>
    public CultureInfo Language { get; private set; }

    /// <summary>
    /// Returns the shipped language that fits best: the culture itself, its parent
    /// ("de" for "de-AT"), or the base language.
    /// </summary>
    public CultureInfo BestMatchFor(CultureInfo culture)
    {
        for (var candidate = culture; !string.IsNullOrEmpty(candidate.Name); candidate = candidate.Parent)
        {
            var match = AvailableLanguages.FirstOrDefault(language => language.Name == candidate.Name);
            if (match is not null)
            {
                return match;
            }
        }

        return AvailableLanguages[0];
    }

    /// <summary>Switches to another language. Takes effect at once.</summary>
    public void SetLanguage(CultureInfo language)
    {
        if (Language.Name == language.Name)
        {
            return;
        }

        Language = language;
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Returns the text for a key in the current language.</summary>
    public string Text(string key) => TextIn(Language, key);

    /// <summary>Returns the text for a key and fills in its named placeholders, such as "{name}".</summary>
    public string Format(string key, params (string Name, object? Value)[] values)
    {
        return Fill(Text(key), values);
    }

    /// <summary>
    /// Returns the text for a number in the right plural form. The forms are separate
    /// resources named "<paramref name="key"/>_one", "_other" and so on; "{count}" stands for the number.
    /// </summary>
    public string Plural(string key, int count, params (string Name, object? Value)[] values)
    {
        var form = PluralRules.FormFor(Text(PluralRuleKey), count);
        var text = _resources.GetString($"{key}_{form}", Language) ?? Text($"{key}_{PluralRules.Other}");

        return Fill(text, [("count", count), .. values]);
    }

    /// <summary>Returns the text for a key in every shipped language.</summary>
    public IReadOnlyList<string> TextInAllLanguages(string key)
    {
        return AvailableLanguages.Select(language => TextIn(language, key)).Distinct().ToList();
    }

    /// <summary>Formats a date and time the way the current language writes it.</summary>
    public string FormatDateTime(DateTimeOffset moment)
    {
        return moment.ToLocalTime().ToString("g", Language);
    }

    private string TextIn(CultureInfo language, string key)
    {
        // A missing key shows up as the key itself, which is easy to spot and to search for.
        return _resources.GetString(key, language) ?? key;
    }

    private string Fill(string text, (string Name, object? Value)[] values)
    {
        foreach (var (name, value) in values)
        {
            var formatted = value is int number ? number.ToString(NumberFormat, Language) : Convert.ToString(value, Language);
            text = text.Replace("{" + name + "}", formatted, StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>
    /// Finds the languages by their satellite assemblies, so that a language added as a
    /// further resource file is offered without any change to the code.
    /// </summary>
    private List<CultureInfo> FindAvailableLanguages()
    {
        var baseLanguage = CultureInfo.GetCultureInfo(BaseLanguageName);
        var satelliteFileName = typeof(Localizer).Assembly.GetName().Name + ".resources.dll";

        var otherLanguages = Directory.EnumerateDirectories(AppContext.BaseDirectory)
            .Where(folder => File.Exists(Path.Combine(folder, satelliteFileName)))
            .Select(folder => TryGetCulture(Path.GetFileName(folder)))
            .OfType<CultureInfo>()
            .Where(language => language.Name != BaseLanguageName)
            .OrderBy(language => language.NativeName, StringComparer.Ordinal);

        return [baseLanguage, .. otherLanguages];
    }

    private CultureInfo? TryGetCulture(string name)
    {
        try
        {
            var culture = CultureInfo.GetCultureInfo(name);
            return _resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false) is null ? null : culture;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }
}
