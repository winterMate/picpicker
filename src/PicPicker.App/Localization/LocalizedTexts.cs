using System.ComponentModel;

namespace PicPicker.App.Localization;

/// <summary>
/// Makes the texts of the <see cref="Localizer"/> available to bindings in the views:
/// an indexer by key that announces a change whenever the language changes.
/// </summary>
internal sealed class LocalizedTexts : INotifyPropertyChanged
{
    private const string IndexerName = "Item[]";

    private Localizer? _localizer;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// The instance the views bind to. Views are created by the XAML loader, which cannot
    /// pass them dependencies, hence this single shared access point.
    /// </summary>
    public static LocalizedTexts Instance { get; } = new();

    /// <summary>Returns the text for a key in the current language.</summary>
    public string this[string key] => _localizer?.Text(key) ?? key;

    /// <summary>Connects the views to the localizer. Called once at startup.</summary>
    public void Attach(Localizer localizer)
    {
        _localizer = localizer;
        localizer.LanguageChanged += (_, _) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(IndexerName));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(IndexerName));
    }
}
