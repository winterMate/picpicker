namespace PicPicker.App.ViewModels;

/// <summary>A question or message for the user.</summary>
/// <param name="Title">Heading.</param>
/// <param name="Message">The question or message.</param>
/// <param name="Choices">The possible answers, in display order.</param>
/// <param name="Details">Additional lines, such as file names; null if there are none.</param>
internal sealed record DialogRequest(string Title, string Message, IReadOnlyList<DialogChoice> Choices, IReadOnlyList<string>? Details = null);
