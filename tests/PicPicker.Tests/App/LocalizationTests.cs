using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using PicPicker.App.Localization;
using PicPicker.Tests.Support;

namespace PicPicker.Tests.App;

public partial class LocalizationTests
{
    private const string BaseFileName = "Strings.resx";
    private const string PluralRuleKey = "PluralRule";

    private static readonly string LocalizationFolder = RepositoryFiles.PathOf("src", "PicPicker.App", "Localization");
    private static readonly string[] PluralSuffixes = ["_one", "_few", "_many", "_other"];

    public static TheoryData<string> TranslationFiles()
    {
        var files = Directory.GetFiles(LocalizationFolder, "Strings.*.resx").Select(Path.GetFileName);
        return new TheoryData<string>(files!);
    }

    [Fact]
    public void Every_shipped_language_is_found_without_being_listed_in_code()
    {
        var languages = new Localizer().AvailableLanguages.Select(language => language.Name);

        Assert.Equal(["en", "de", "es", "fr", "it", "sv"], languages);
    }

    [Theory]
    [MemberData(nameof(TranslationFiles))]
    public void Every_language_has_the_same_keys_as_the_base_language(string fileName)
    {
        var baseKeys = ReadTexts(BaseFileName).Keys.Where(key => !IsPluralForm(key)).Order();

        var keys = ReadTexts(fileName).Keys.Where(key => !IsPluralForm(key)).Order();

        Assert.Equal(baseKeys, keys);
    }

    [Theory]
    [MemberData(nameof(TranslationFiles))]
    public void Every_plural_text_has_its_general_form_in_every_language(string fileName)
    {
        var texts = ReadTexts(fileName);

        var missing = ReadTexts(BaseFileName).Keys
            .Where(key => key.EndsWith("_other", StringComparison.Ordinal))
            .Where(key => !texts.ContainsKey(key));

        Assert.Empty(missing);
    }

    [Theory]
    [MemberData(nameof(TranslationFiles))]
    public void Every_text_uses_the_same_placeholders_as_the_base_language(string fileName)
    {
        var baseTexts = ReadTexts(BaseFileName);

        var different = ReadTexts(fileName)
            .Where(text => baseTexts.ContainsKey(text.Key))
            .Where(text => !PlaceholdersOf(text.Value).SetEquals(PlaceholdersOf(baseTexts[text.Key])))
            .Select(text => text.Key);

        Assert.Empty(different);
    }

    [Theory]
    [InlineData(BaseFileName)]
    [MemberData(nameof(TranslationFiles))]
    public void No_text_is_empty(string fileName)
    {
        var empty = ReadTexts(fileName).Where(text => string.IsNullOrWhiteSpace(text.Value)).Select(text => text.Key);

        Assert.Empty(empty);
    }

    [Fact]
    public void Every_key_used_in_code_and_views_exists()
    {
        var texts = ReadTexts(BaseFileName);

        var unknown = KeysUsedInSources().Where(key => !texts.ContainsKey(key) && !texts.ContainsKey(key + "_other"));

        Assert.Empty(unknown);
    }

    [Fact]
    public void Every_text_is_used_somewhere()
    {
        var used = KeysUsedInSources();

        var unused = ReadTexts(BaseFileName).Keys
            .Where(key => key != PluralRuleKey)
            .Select(WithoutPluralSuffix)
            .Distinct()
            .Where(key => !used.Contains(key));

        Assert.Empty(unused);
    }

    [Fact]
    public void Texts_follow_the_language_while_the_application_runs()
    {
        var texts = new Localizer();
        var languageChanges = 0;
        texts.LanguageChanged += (_, _) => languageChanges++;

        texts.SetLanguage(CultureInfo.GetCultureInfo("de"));

        Assert.Equal("Auswahl speichern", texts.Text("Review_SaveSelection"));
        Assert.Equal(1, languageChanges);
    }

    [Theory]
    [InlineData("en", 1, "1 picture found")]
    [InlineData("en", 2, "2 pictures found")]
    [InlineData("en", 12345, "12,345 pictures found")]
    [InlineData("de", 1, "1 Bild gefunden")]
    [InlineData("de", 12345, "12.345 Bilder gefunden")]
    [InlineData("es", 1, "1 imagen encontrada")]
    [InlineData("es", 12345, "12.345 imágenes encontradas")]
    [InlineData("fr", 0, "0 image trouvée")]
    [InlineData("fr", 1, "1 image trouvée")]
    [InlineData("fr", 2, "2 images trouvées")]
    [InlineData("it", 1, "1 immagine trovata")]
    [InlineData("it", 12345, "12.345 immagini trovate")]
    [InlineData("sv", 1, "1 bild hittades")]
    [InlineData("sv", 2, "2 bilder hittades")]
    public void Plural_forms_and_numbers_follow_the_language(string language, int count, string expected)
    {
        var texts = new Localizer();
        texts.SetLanguage(CultureInfo.GetCultureInfo(language));

        Assert.Equal(expected, texts.Plural("Busy_ImagesFound", count));
    }

    [Theory]
    [InlineData("de-AT", "de")]
    [InlineData("de", "de")]
    [InlineData("en-GB", "en")]
    [InlineData("es-MX", "es")]
    [InlineData("fr-FR", "fr")]
    [InlineData("it-CH", "it")]
    [InlineData("sv-SE", "sv")]
    [InlineData("ja-JP", "en")]
    public void The_language_of_the_operating_system_is_matched_or_english_is_used(string system, string expected)
    {
        var match = new Localizer().BestMatchFor(CultureInfo.GetCultureInfo(system));

        Assert.Equal(expected, match.Name);
    }

    [Theory]
    [InlineData("one-other", 0, "other")]
    [InlineData("one-other", 1, "one")]
    [InlineData("zero-one-other", 0, "one")]
    [InlineData("one-few-many", 1, "one")]
    [InlineData("one-few-many", 3, "few")]
    [InlineData("one-few-many", 5, "many")]
    [InlineData("one-few-many", 12, "many")]
    [InlineData("one-few-many", 22, "few")]
    [InlineData("other", 1, "other")]
    public void Plural_rules_cover_languages_with_more_than_two_forms(string rule, int count, string expectedForm)
    {
        Assert.Equal(expectedForm, PluralRules.FormFor(rule, count));
    }

    [GeneratedRegex(@"\{([a-z]+)\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"\{l:T ([A-Za-z0-9_]+)\}")]
    private static partial Regex KeyInView();

    [GeneratedRegex("\"([A-Z][A-Za-z]*_[A-Za-z0-9_]+)\"")]
    private static partial Regex KeyInCode();

    private static Dictionary<string, string> ReadTexts(string fileName)
    {
        return XDocument.Load(Path.Combine(LocalizationFolder, fileName)).Root!
            .Elements("data")
            .ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")!.Value);
    }

    private static HashSet<string> PlaceholdersOf(string text)
    {
        return Placeholder().Matches(text).Select(match => match.Groups[1].Value).ToHashSet();
    }

    private static bool IsPluralForm(string key) => PluralSuffixes.Any(suffix => key.EndsWith(suffix, StringComparison.Ordinal));

    private static string WithoutPluralSuffix(string key)
    {
        var suffix = PluralSuffixes.FirstOrDefault(suffix => key.EndsWith(suffix, StringComparison.Ordinal));
        return suffix is null ? key : key[..^suffix.Length];
    }

    /// <summary>Collects every text key that appears in the application's code and views.</summary>
    private static HashSet<string> KeysUsedInSources()
    {
        var appFolder = RepositoryFiles.PathOf("src", "PicPicker.App");
        var keys = new HashSet<string>();

        foreach (var file in SourceFiles(appFolder, "*.axaml"))
        {
            keys.UnionWith(KeyInView().Matches(File.ReadAllText(file)).Select(match => match.Groups[1].Value));
        }

        foreach (var file in SourceFiles(appFolder, "*.cs"))
        {
            keys.UnionWith(KeyInCode().Matches(File.ReadAllText(file)).Select(match => match.Groups[1].Value));
        }

        return keys;
    }

    private static IEnumerable<string> SourceFiles(string folder, string pattern)
    {
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{separator}obj{separator}", StringComparison.Ordinal)
                && !file.Contains($"{separator}bin{separator}", StringComparison.Ordinal));
    }
}
