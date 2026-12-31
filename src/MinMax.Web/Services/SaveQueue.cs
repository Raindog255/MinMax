namespace MinMax.Web.Services;

/// <summary>
/// Sends edits one at a time, in order, while the screen stays editable. If the server can't be
/// reached the unsent edits are kept, and <see cref="RetryAsync"/> picks up where it stopped.
/// </summary>
public sealed class SaveQueue
{
    private readonly Queue<Func<Task>> _pending = new();
    private readonly Func<Task> _changed;
    private readonly Func<ApiException, Task> _rejected;
    private bool _running;

    /// <param name="changed">Called whenever the state changes, to redraw the save indicator.</param>
    /// <param name="rejected">Called when the server refuses an edit. The rest of the queue is dropped.</param>
    public SaveQueue(Func<Task> changed, Func<ApiException, Task> rejected)
    {
        _changed = changed;
        _rejected = rejected;
    }

    public bool HasUnsaved => _pending.Count > 0;

    public ApiException? Offline { get; private set; }

    public Task AddAsync(Func<Task> save)
    {
        _pending.Enqueue(save);
        return RunAsync();
    }

    public Task RetryAsync() => RunAsync();

    private async Task RunAsync()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        Offline = null;
        await _changed();
        try
        {
            while (_pending.TryPeek(out var save))
            {
                await save();
                _pending.Dequeue();
            }
        }
        catch (ApiException ex) when (ex.IsOffline)
        {
            Offline = ex;
        }
        catch (ApiException ex)
        {
            _pending.Clear();
            await _rejected(ex);
        }
        finally
        {
            _running = false;
        }

        await _changed();
    }
}
