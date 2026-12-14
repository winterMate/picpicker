using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace PicPicker.App.Localization;

/// <summary>
/// Markup extension for translated texts in views: <c>Text="{l:T Review_Keep}"</c>.
/// The text follows the language while the application runs.
/// </summary>
internal sealed class TExtension(string key) : MarkupExtension
{
    /// <summary>Key of the text in the language resources.</summary>
    public string Key { get; } = key;

    /// <inheritdoc />
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return new Binding($"[{Key}]") { Source = LocalizedTexts.Instance, Mode = BindingMode.OneWay };
    }
}
