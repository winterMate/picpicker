namespace PicPicker.App.ViewModels;

/// <summary>One answer the user can give in a dialog.</summary>
/// <param name="Id">Identifies the answer for the caller.</param>
/// <param name="Label">Text on the button.</param>
/// <param name="IsPrimary">True for the answer chosen by the Enter key.</param>
/// <param name="IsCancel">True for the answer chosen by the Escape key.</param>
internal sealed record DialogChoice(string Id, string Label, bool IsPrimary = false, bool IsCancel = false);
