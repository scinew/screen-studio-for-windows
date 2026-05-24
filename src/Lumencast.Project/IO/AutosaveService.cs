using Lumencast.Project.Model;

namespace Lumencast.Project.IO;

/// <summary>
/// Debounced autosave. Call <see cref="MarkDirty"/> when the project changes; the service
/// schedules a save after the configured idle window. Multiple calls in quick succession
/// coalesce into a single save.
/// </summary>
public sealed class AutosaveService : IAsyncDisposable
{
    private readonly Func<ProjectModel> _snapshot;
    private readonly string _projectJsonPath;
    private readonly TimeSpan _debounce;
    private readonly object _lock = new();
    private CancellationTokenSource? _cts;
    private Task? _pending;
    private bool _disposed;

    public AutosaveService(Func<ProjectModel> snapshot, string projectJsonPath, TimeSpan? debounce = null)
    {
        _snapshot = snapshot;
        _projectJsonPath = projectJsonPath;
        _debounce = debounce ?? TimeSpan.FromMilliseconds(1500);
    }

    public event Action<Exception>? SaveFailed;
    public event Action<DateTimeOffset>? Saved;

    public void MarkDirty()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _pending = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(_debounce, token).ConfigureAwait(false);
                    var snapshot = _snapshot();
                    ProjectSerializer.SaveAtomic(snapshot, _projectJsonPath);
                    Saved?.Invoke(DateTimeOffset.UtcNow);
                }
                catch (TaskCanceledException) { /* superseded */ }
                catch (Exception ex)
                {
                    SaveFailed?.Invoke(ex);
                }
            }, token);
        }
    }

    /// <summary>Force a synchronous save without waiting for the debounce window.</summary>
    public void Flush()
    {
        lock (_lock)
        {
            _cts?.Cancel();
        }
        var snapshot = _snapshot();
        ProjectSerializer.SaveAtomic(snapshot, _projectJsonPath);
        Saved?.Invoke(DateTimeOffset.UtcNow);
    }

    public async ValueTask DisposeAsync()
    {
        Task? pending;
        lock (_lock)
        {
            _disposed = true;
            _cts?.Cancel();
            pending = _pending;
        }
        if (pending != null)
        {
            try { await pending.ConfigureAwait(false); }
            catch { /* swallow */ }
        }
    }
}
