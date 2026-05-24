using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.Capture.Windows;

/// <summary>
/// High-rate cursor sampler. Polls GetCursorInfo at the requested rate on a dedicated thread.
/// Mouse-button state is sampled with GetAsyncKeyState to capture transitions even if WM_MOUSE
/// messages are intercepted by another process. This gives us deterministic input for the
/// scene-analysis pipeline regardless of which app has focus.
///
/// A future pass should add RawInput via WM_INPUT for sub-pixel deltas and to honour the user's
/// pointer-precision setting cleanly (see RISKS R5).
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
public sealed class Win32CursorCapture : ICursorCapture
{
    private readonly IClock _clock;
    private Thread? _thread;
    private CancellationTokenSource? _cts;

    public Win32CursorCapture(IClock clock) => _clock = clock;

    public event Action<CursorSample>? Sampled;
    public bool IsRunning => _thread != null && _thread.IsAlive;

    public Task StartAsync(int sampleHz = 240, CancellationToken ct = default)
    {
        if (IsRunning) return Task.CompletedTask;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token = _cts.Token;
        var periodMs = Math.Max(1, (int)Math.Round(1000.0 / sampleHz));

        _thread = new Thread(() => Loop(token, periodMs))
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "Lumencast.Cursor",
        };
        _thread.Start();
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        _cts?.Cancel();
        _thread?.Join(500);
        _thread = null;
        return Task.CompletedTask;
    }

    private void Loop(CancellationToken token, int periodMs)
    {
        var nextTickMs = Environment.TickCount;
        while (!token.IsCancellationRequested)
        {
            if (TryGetCursorInfo(out var pt, out var visible))
            {
                var buttons = ReadButtons();
                Sampled?.Invoke(new CursorSample(
                    _clock.Now,
                    new Vec2(pt.X, pt.Y),
                    buttons,
                    ScreenId: 0,
                    IsVisible: visible));
            }

            nextTickMs += periodMs;
            var waitMs = nextTickMs - Environment.TickCount;
            if (waitMs > 0) Thread.Sleep(waitMs);
            else nextTickMs = Environment.TickCount;
        }
    }

    private static bool TryGetCursorInfo(out POINT pt, out bool visible)
    {
        var info = new CURSORINFO { cbSize = (uint)Marshal.SizeOf<CURSORINFO>() };
        if (!GetCursorInfo(ref info))
        {
            pt = default;
            visible = false;
            return false;
        }
        pt = info.ptScreenPos;
        visible = (info.flags & CURSOR_SHOWING) != 0;
        return true;
    }

    private static MouseButtons ReadButtons()
    {
        var b = MouseButtons.None;
        if ((GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0) b |= MouseButtons.Left;
        if ((GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0) b |= MouseButtons.Right;
        if ((GetAsyncKeyState(VK_MBUTTON) & 0x8000) != 0) b |= MouseButtons.Middle;
        if ((GetAsyncKeyState(VK_XBUTTON1) & 0x8000) != 0) b |= MouseButtons.XButton1;
        if ((GetAsyncKeyState(VK_XBUTTON2) & 0x8000) != 0) b |= MouseButtons.XButton2;
        return b;
    }

    public ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _thread?.Join(500);
        return ValueTask.CompletedTask;
    }

    // Win32 interop ---------------------------------------------------------------------------

    private const int CURSOR_SHOWING = 0x00000001;
    private const int VK_LBUTTON = 0x01;
    private const int VK_RBUTTON = 0x02;
    private const int VK_MBUTTON = 0x04;
    private const int VK_XBUTTON1 = 0x05;
    private const int VK_XBUTTON2 = 0x06;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct CURSORINFO
    {
        public uint cbSize;
        public uint flags;
        public IntPtr hCursor;
        public POINT ptScreenPos;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorInfo(ref CURSORINFO pci);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
}
