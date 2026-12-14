using PicPicker.Core.Model;

namespace PicPicker.Core.Persistence;

/// <summary>
/// Writes the project file in the background after every change without ever making the
/// user wait. If changes arrive faster than they can be written, only the newest state is written.
/// </summary>
public sealed class ProjectAutoSaver(ProjectRepository repository, string targetFolder)
{
    private readonly Lock _gate = new();
    private ProjectSnapshot? _waiting;
    private ProjectSnapshot? _unwritten;
    private Task _writing = Task.CompletedTask;
    private bool _isWriting;
    private ProjectStorageError? _lastError;

    /// <summary>Schedules the given state to be written.</summary>
    public void Request(ProjectSnapshot snapshot)
    {
        lock (_gate)
        {
            _waiting = snapshot;
            StartWritingIfIdle();
        }
    }

    /// <summary>
    /// Waits until everything requested so far is written. A state that could not be written
    /// before is tried once more: what stood in the way may be gone.
    /// Returns null if the newest state is safely on disk, otherwise the error.
    /// </summary>
    public async Task<ProjectStorageError?> FlushAsync()
    {
        lock (_gate)
        {
            _waiting ??= _unwritten;
            StartWritingIfIdle();
        }

        while (true)
        {
            Task writing;
            lock (_gate)
            {
                if (!_isWriting)
                {
                    return _lastError;
                }

                writing = _writing;
            }

            // A failure of the writing is not thrown here: it is returned as the error.
            await writing.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Must be called with the gate held.</summary>
    private void StartWritingIfIdle()
    {
        if (!_isWriting && _waiting is not null)
        {
            _isWriting = true;
            _writing = Task.Run(WriteUntilNothingWaits);
        }
    }

    private void WriteUntilNothingWaits()
    {
        ProjectSnapshot? snapshot = null;
        try
        {
            while ((snapshot = TakeWaiting()) is not null)
            {
                var error = repository.Save(snapshot, targetFolder);
                lock (_gate)
                {
                    _lastError = error;
                    _unwritten = error is null ? null : snapshot;
                }
            }
        }
        catch (Exception exception)
        {
            // Writing failed in a way nobody expected. It must neither end the saving for good
            // nor pass for success: the next change or flush starts writing again, and until
            // then the state counts as not written.
            lock (_gate)
            {
                _isWriting = false;
                _lastError = new ProjectStorageError(ProjectFileFormat.PathIn(targetFolder), exception.Message);
                _unwritten = snapshot;
            }

            throw;
        }
    }

    /// <summary>Returns the state to write next. If none waits, returns null, and writing has ended.</summary>
    private ProjectSnapshot? TakeWaiting()
    {
        lock (_gate)
        {
            var snapshot = _waiting;
            _waiting = null;
            _isWriting = snapshot is not null;
            return snapshot;
        }
    }
}
