using CommunityToolkit.Mvvm.Input;

namespace PicPicker.App.ViewModels;

/// <summary>A dialog that is shown until the user picks one of its answers.</summary>
internal sealed partial class DialogViewModel(DialogRequest request) : ViewModelBase
{
    private readonly TaskCompletionSource<string> _answer = new();

    /// <summary>Heading.</summary>
    public string Title => request.Title;

    /// <summary>The question or message.</summary>
    public string Message => request.Message;

    /// <summary>Additional lines, such as file names.</summary>
    public IReadOnlyList<string> Details => request.Details ?? [];

    /// <summary>True if there are additional lines to show.</summary>
    public bool HasDetails => Details.Count > 0;

    /// <summary>The possible answers.</summary>
    public IReadOnlyList<DialogChoice> Choices => request.Choices;

    /// <summary>Completes with the ID of the chosen answer.</summary>
    public Task<string> Answer => _answer.Task;

    /// <summary>Answers with the primary choice, as the Enter key does.</summary>
    public void Confirm() => ChooseFirst(choice => choice.IsPrimary);

    /// <summary>Answers with the cancelling choice, as the Escape key does.</summary>
    public void Cancel() => ChooseFirst(choice => choice.IsCancel);

    [RelayCommand]
    private void Choose(DialogChoice choice) => _answer.TrySetResult(choice.Id);

    private void ChooseFirst(Func<DialogChoice, bool> predicate)
    {
        // A plain message has a single choice, which both keys should close.
        var choice = Choices.FirstOrDefault(predicate) ?? (Choices.Count == 1 ? Choices[0] : null);
        if (choice is not null)
        {
            Choose(choice);
        }
    }
}
