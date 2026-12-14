using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PicPicker.App.Input;
using PicPicker.App.Services;
using PicPicker.App.ViewModels;

namespace PicPicker.App.Views;

/// <summary>
/// The window. Translates what only a window can know into calls on its view model:
/// key presses, closing, full screen and window size.
/// </summary>
internal partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;
    private WindowState _stateBeforeFullScreen = WindowState.Normal;
    private bool _isClosingConfirmed;

    /// <summary>Creates the window.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ShowWindowMenuUnlessInMenuBar();

        // Tunnelling handlers see every key before the focused control does.
        AddHandler(KeyDownEvent, OnKeyPressed, RoutingStrategies.Tunnel);
        AddHandler(TextInputEvent, OnTextTyped, RoutingStrategies.Tunnel);
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = DataContext as MainWindowViewModel;
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested += OnCloseRequested;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            RestoreWindowSize(_viewModel);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == NativeMenu.IsNativeMenuExportedProperty)
        {
            ShowWindowMenuUnlessInMenuBar();
        }
    }

    /// <inheritdoc />
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (_isClosingConfirmed || _viewModel is null)
        {
            return;
        }

        // Closing waits until unsaved work is dealt with; the window is closed again afterwards.
        e.Cancel = true;
        RememberWindowSize(_viewModel);
        CloseOnceAllowedAsync(_viewModel).Forget(_viewModel.ReportUnexpected);
    }

    private async Task CloseOnceAllowedAsync(MainWindowViewModel viewModel)
    {
        if (await viewModel.TryQuitAsync())
        {
            _isClosingConfirmed = true;
            Close();
        }
    }

    /// <summary>On macOS the menus are in the menu bar of the screen; a second set in the window would be one too many.</summary>
    private void ShowWindowMenuUnlessInMenuBar()
    {
        WindowMenu.IsVisible = !(OperatingSystem.IsMacOS() && NativeMenu.GetIsNativeMenuExported(this));
    }

    private void OnCloseRequested(object? sender, EventArgs e) => Close();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainWindowViewModel.IsFullScreen) || _viewModel is null)
        {
            return;
        }

        if (_viewModel.IsFullScreen)
        {
            _stateBeforeFullScreen = WindowState;
            WindowState = WindowState.FullScreen;
        }
        else
        {
            WindowState = _stateBeforeFullScreen;
        }
    }

    private void OnKeyPressed(object? sender, KeyEventArgs e)
    {
        if (ShortcutMap.Resolve(e.Key, e.KeyModifiers) is { } shortcut)
        {
            e.Handled = TryHandle(shortcut);
        }
    }

    private void OnTextTyped(object? sender, TextInputEventArgs e)
    {
        if (ShortcutMap.Resolve(e.Text) is { } shortcut)
        {
            e.Handled = TryHandle(shortcut);
        }
    }

    private bool TryHandle(Shortcut shortcut)
    {
        var focused = FocusManager?.GetFocusedElement();

        // An open menu keeps its own keys; a text field keeps everything that is text.
        var isKeptByFocusedControl = focused is MenuItem || (focused is TextBox && !shortcut.WorksWhileTyping);

        return !isKeptByFocusedControl && _viewModel is not null && _viewModel.Handle(shortcut);
    }

    private void RestoreWindowSize(MainWindowViewModel viewModel)
    {
        var settings = viewModel.Settings;
        if (settings.WindowWidth is { } width && settings.WindowHeight is { } height)
        {
            Width = Math.Max(width, MinWidth);
            Height = Math.Max(height, MinHeight);
        }

        if (settings.IsWindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void RememberWindowSize(MainWindowViewModel viewModel)
    {
        var isNormal = WindowState == WindowState.Normal;
        viewModel.Settings = viewModel.Settings with
        {
            IsWindowMaximized = WindowState == WindowState.Maximized,
            WindowWidth = isNormal ? Width : viewModel.Settings.WindowWidth,
            WindowHeight = isNormal ? Height : viewModel.Settings.WindowHeight,
        };
    }
}
