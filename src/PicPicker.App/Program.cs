using System.Diagnostics;
using Avalonia;
using PicPicker.App.Services;

namespace PicPicker.App;

/// <summary>Entry point of the application.</summary>
internal static class Program
{
    /// <summary>Starts the application. The first argument may be a project file or a target folder to open.</summary>
    [STAThread]
    public static void Main(string[] args)
    {
        var log = new FileErrorLog(FileErrorLog.DefaultPath, TimeProvider.System);
        LogWhatNobodyHandles(log);

        BuildAvaloniaApp(log).StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Configures Avalonia. Also used by the visual designer.</summary>
    public static AppBuilder BuildAvaloniaApp() => BuildAvaloniaApp(new FileErrorLog(FileErrorLog.DefaultPath, TimeProvider.System));

    private static AppBuilder BuildAvaloniaApp(FileErrorLog log)
    {
        return AppBuilder.Configure(() => new App(log))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
    }

    /// <summary>
    /// Makes sure that nothing goes wrong without a trace. Failures on the UI thread are dealt
    /// with by <see cref="App"/>, which can also tell the user; these are the ones beyond it.
    /// </summary>
    private static void LogWhatNobodyHandles(FileErrorLog log)
    {
        // What Avalonia has to report, such as a binding that does not work, goes to Trace.
        Trace.Listeners.Add(new ErrorLogTraceListener(log));

        AppDomain.CurrentDomain.UnhandledException += (_, failure) =>
        {
            var context = failure.IsTerminating ? "Unhandled failure; the application ends." : "Unhandled failure.";
            if (failure.ExceptionObject is Exception exception)
            {
                log.Write(context, exception);
            }
            else
            {
                log.Write($"{context}{Environment.NewLine}{failure.ExceptionObject}");
            }
        };

        TaskScheduler.UnobservedTaskException += (_, failure) =>
        {
            log.Write("A task failed and nobody looked at its result.", failure.Exception);
            failure.SetObserved();
        };
    }
}
