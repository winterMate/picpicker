using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace PicPicker.App.ViewModels;

/// <summary>Shown while something takes time. Disposing it removes the display.</summary>
internal sealed partial class BusyViewModel : ViewModelBase, IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();
    private readonly Action<BusyViewModel> _onFinished;

    /// <summary>Creates the display.</summary>
    /// <param name="title">What is happening.</param>
    /// <param name="canCancel">True if the user may stop the work.</param>
    /// <param name="onFinished">Called when the display is disposed.</param>
    /// <param name="isReadOnly">True if the work changes nothing.</param>
    public BusyViewModel(string title, bool canCancel, Action<BusyViewModel> onFinished, bool isReadOnly = false)
    {
        Title = title;
        CanCancel = canCancel;
        IsReadOnly = isReadOnly;
        _onFinished = onFinished;
    }

    /// <summary>What is happening.</summary>
    public string Title { get; }

    /// <summary>True if the user may stop the work.</summary>
    public bool CanCancel { get; }

    /// <summary>True if the work changes nothing, so that it can be left behind without asking.</summary>
    public bool IsReadOnly { get; }

    /// <summary>Signals that the user wants to stop the work.</summary>
    public CancellationToken CancellationToken => _cancellation.Token;

    /// <summary>Text describing how far the work is; empty if unknown.</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    /// <summary>Number of finished steps.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIndeterminate))]
    public partial int Completed { get; set; }

    /// <summary>Number of steps; zero if unknown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIndeterminate))]
    public partial int Total { get; set; }

    /// <summary>True as long as the number of steps is unknown.</summary>
    public bool IsIndeterminate => Total == 0;

    /// <summary>Reports how far the work is.</summary>
    public void SetProgress(int completed, int total)
    {
        Completed = completed;
        Total = total;
        Status = $"{completed} / {total}";
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _onFinished(this);
        _cancellation.Dispose();
    }

    [RelayCommand]
    private void Cancel()
    {
        if (CanCancel)
        {
            _cancellation.Cancel();
        }
    }
}
