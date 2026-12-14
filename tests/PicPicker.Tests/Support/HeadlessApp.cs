using Avalonia;
using Avalonia.Headless;

namespace PicPicker.Tests.Support;

/// <summary>Starts the real application without a screen, rendering with the real renderer.</summary>
internal static class HeadlessApp
{
    private static readonly Lazy<HeadlessUnitTestSession> LazySession = new(() => HeadlessUnitTestSession.StartNew(typeof(HeadlessApp)));

    /// <summary>
    /// The one session of the test run. Avalonia can be started only once per process,
    /// so the session is shared and lives until the process ends.
    /// </summary>
    public static HeadlessUnitTestSession Session => LazySession.Value;

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<PicPicker.App.App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .WithInterFont();
    }
}
