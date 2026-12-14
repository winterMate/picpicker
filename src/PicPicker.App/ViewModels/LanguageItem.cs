using System.Globalization;

namespace PicPicker.App.ViewModels;

/// <summary>A language in the language menu.</summary>
/// <param name="Culture">The language.</param>
/// <param name="Name">Its name in the language itself, such as "Deutsch".</param>
/// <param name="IsCurrent">True if this is the language shown.</param>
internal sealed record LanguageItem(CultureInfo Culture, string Name, bool IsCurrent);
