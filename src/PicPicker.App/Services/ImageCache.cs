using System.Diagnostics.CodeAnalysis;
using Avalonia.Media;

namespace PicPicker.App.Services;

/// <summary>
/// Keeps the images around the current one loaded, so that moving to the next image is
/// instant, without ever holding more than a handful of images in memory.
/// </summary>
internal sealed class ImageCache(IImageLoader loader) : IDisposable
{
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    /// <summary>Returns the image for a file, starting to load it if that has not happened yet.</summary>
    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The entry keeps the source; Release disposes it.")]
    public Task<IImage?> GetAsync(string path)
    {
        if (!_entries.TryGetValue(path, out var entry))
        {
            var cancellation = new CancellationTokenSource();
            entry = new Entry(loader.LoadAsync(path, cancellation.Token), cancellation);
            _entries[path] = entry;
        }

        return entry.Loading;
    }

    /// <summary>Starts loading the given files and releases every other image.</summary>
    public void KeepOnly(IReadOnlyCollection<string> paths)
    {
        foreach (var path in _entries.Keys.Except(paths).ToList())
        {
            Release(_entries[path]);
            _entries.Remove(path);
        }

        foreach (var path in paths)
        {
            // Only started here; whoever shows the image later awaits it.
            _ = GetAsync(path);
        }
    }

    /// <inheritdoc />
    public void Dispose() => KeepOnly([]);

    private static void Release(Entry entry)
    {
        entry.Cancellation.Cancel();
        entry.Cancellation.Dispose();

        // The image may still be loading; it is disposed as soon as it arrives.
        _ = entry.Loading.ContinueWith(
            loading => (loading.Result as IDisposable)?.Dispose(),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
    }

    private sealed record Entry(Task<IImage?> Loading, CancellationTokenSource Cancellation);
}
