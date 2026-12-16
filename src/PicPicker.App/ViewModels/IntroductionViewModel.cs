using CommunityToolkit.Mvvm.Input;

namespace PicPicker.App.ViewModels;

/// <summary>
/// The introduction shown on top of the window on the first start: the steps of a project
/// at a glance. Everything it says is fixed text, so all it has to know is how to close.
/// </summary>
internal sealed partial class IntroductionViewModel : ViewModelBase
{
    private readonly TaskCompletionSource _closed = new();

    /// <summary>Completes when the user closes the introduction.</summary>
    public Task Closed => _closed.Task;

    [RelayCommand]
    private void Close() => _closed.TrySetResult();
}
