using Lumencast.Core.Input;

namespace Lumencast.Capture;

public interface IKeyboardEventCapture : IAsyncDisposable
{
    event Action<KeyEvent>? KeyEvent;
    Task StartAsync(CancellationToken ct = default);
    Task StopAsync();
    bool IsRunning { get; }
}
