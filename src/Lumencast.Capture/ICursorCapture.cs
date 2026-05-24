using Lumencast.Core.Input;

namespace Lumencast.Capture;

public interface ICursorCapture : IAsyncDisposable
{
    /// <summary>Fires from a background thread; consumers must marshal if they need the UI thread.</summary>
    event Action<CursorSample>? Sampled;

    Task StartAsync(int sampleHz = 240, CancellationToken ct = default);
    Task StopAsync();
    bool IsRunning { get; }
}
