using System.Diagnostics.CodeAnalysis;

namespace PicPicker.App.Services;

/// <summary>Lets work run on without anyone awaiting it, yet without losing its failure.</summary>
internal static class TaskObservation
{
    /// <summary>
    /// Lets the task run on. Being cancelled is no failure; anything else it fails with is
    /// handed to <paramref name="onFailure"/> instead of disappearing with the task.
    /// </summary>
    public static void Forget(this Task task, Action<Exception> onFailure) => _ = ObserveAsync(task, onFailure);

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "This is where every failure nobody awaits ends up, whatever its kind.")]
    private static async Task ObserveAsync(Task task, Action<Exception> onFailure)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // The work was stopped on purpose.
        }
        catch (Exception exception)
        {
            onFailure(exception);
        }
    }
}
