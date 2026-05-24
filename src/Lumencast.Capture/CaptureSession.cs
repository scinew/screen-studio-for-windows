using System.Collections.Concurrent;
using Lumencast.Core.Input;

namespace Lumencast.Capture;

/// <summary>
/// Couples a screen-capture stream, cursor sampler, and (optional) keyboard hook into a single
/// session. The App layer talks to this — it doesn't need to know which Windows API is doing what.
/// </summary>
public sealed class CaptureSession : IAsyncDisposable
{
    private readonly IScreenCapture _screen;
    private readonly ICursorCapture _cursor;
    private readonly IKeyboardEventCapture? _keyboard;
    private readonly ConcurrentQueue<CursorSample> _cursorBuffer = new();
    private readonly ConcurrentQueue<KeyEvent> _keyBuffer = new();

    public CaptureSession(IScreenCapture screen, ICursorCapture cursor, IKeyboardEventCapture? keyboard = null)
    {
        _screen = screen;
        _cursor = cursor;
        _keyboard = keyboard;

        _cursor.Sampled += s => _cursorBuffer.Enqueue(s);
        if (_keyboard != null) _keyboard.KeyEvent += k => _keyBuffer.Enqueue(k);
    }

    public bool IsActive { get; private set; }

    public event Action<ICapturedFrame>? FrameArrived
    {
        add => _screen.FrameArrived += value;
        remove => _screen.FrameArrived -= value;
    }

    public async Task StartAsync(CaptureSource source, bool keyboard = false, CancellationToken ct = default)
    {
        await _cursor.StartAsync(sampleHz: 240, ct).ConfigureAwait(false);
        if (keyboard && _keyboard != null) await _keyboard.StartAsync(ct).ConfigureAwait(false);
        await _screen.StartAsync(source, ct).ConfigureAwait(false);
        IsActive = true;
    }

    public async Task StopAsync()
    {
        await _screen.StopAsync().ConfigureAwait(false);
        await _cursor.StopAsync().ConfigureAwait(false);
        if (_keyboard != null) await _keyboard.StopAsync().ConfigureAwait(false);
        IsActive = false;
    }

    public IReadOnlyList<CursorSample> DrainCursorSamples()
    {
        var list = new List<CursorSample>(_cursorBuffer.Count);
        while (_cursorBuffer.TryDequeue(out var s)) list.Add(s);
        return list;
    }

    public IReadOnlyList<KeyEvent> DrainKeyEvents()
    {
        var list = new List<KeyEvent>(_keyBuffer.Count);
        while (_keyBuffer.TryDequeue(out var e)) list.Add(e);
        return list;
    }

    public async ValueTask DisposeAsync()
    {
        await _screen.DisposeAsync().ConfigureAwait(false);
        await _cursor.DisposeAsync().ConfigureAwait(false);
        if (_keyboard != null) await _keyboard.DisposeAsync().ConfigureAwait(false);
    }
}
