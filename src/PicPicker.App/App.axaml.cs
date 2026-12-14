using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using PicPicker.App.Imaging;
using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.App.ViewModels;
using PicPicker.App.Views;
using PicPicker.Core.IO;
using PicPicker.Core.Projects;

namespace PicPicker.App;

/// <summary>The application: wires all parts together and opens the window.</summary>
[SuppressMessage("Naming", "CA1724:Type names should not match namespaces", Justification = "Avalonia's name for the application class; the namespace is the name of the project.")]
internal partial class App : Application
{
    private readonly IErrorLog _errorLog;

    /// <summary>Creates the application as the designer and the tests do, with the error log in its usual place.</summary>
    public App()
        : this(new FileErrorLog(FileErrorLog.DefaultPath, TimeProvider.System))
    {
    }

    /// <summary>Creates the application.</summary>
    /// <param name="errorLog">Takes note of unexpected failures.</param>
    public App(IErrorLog errorLog) => _errorLog = errorLog;

    /// <inheritdoc />
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        if (OperatingSystem.IsMacOS())
        {
            // Must exist this early: right after this, Avalonia sets up the menu bar. It adds the
            // standard entries of macOS (Services, Hide, Quit) to the application menu it finds
            // then, and it takes no other menu later. MacMenuBar fills in the rest.
            NativeMenu.SetMenu(this, []);
        }
    }

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var texts = new Localizer();
            LocalizedTexts.Instance.Attach(texts);

            var window = new MainWindow();
            var fileSystem = new PhysicalFileSystem();
            var viewModel = new MainWindowViewModel(texts, new AppServices(
                new ProjectService(fileSystem, TimeProvider.System),
                fileSystem,
                new AppSettingsStore(AppSettingsStore.DefaultPath, fileSystem),
                new StorageFolderPicker(window),
                new FileManager(),
                new ImageLoader(),
                _errorLog,
                TimeProvider.System));

            // A failure nobody caught is noted and shown, and the application goes on: every
            // decision is saved the moment it is made, so there is nothing a crash would protect.
            Dispatcher.UIThread.UnhandledException += (_, failure) =>
            {
                viewModel.ReportUnexpected(failure.Exception);
                failure.Handled = true;
            };

            window.DataContext = viewModel;
            desktop.MainWindow = window;

            if (OperatingSystem.IsMacOS())
            {
                var menuBar = new MacMenuBar(viewModel, NativeMenu.GetMenu(this)!);
                NativeMenu.SetMenu(window, menuBar.WindowMenu);
            }

            var pathArgument = desktop.Args is { Length: > 0 } args ? args[0] : null;
            window.Opened += (_, _) => viewModel.StartAsync(pathArgument).Forget(viewModel.ReportUnexpected);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
