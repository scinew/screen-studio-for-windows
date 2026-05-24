using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Lumencast.App.Services;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x0001,
    Ctrl = 0x0002,
    Shift = 0x0004,
    Win = 0x0008,
}

public sealed record Hotkey(HotkeyModifiers Modifiers, int VirtualKey);

/// <summary>
/// Registers app-wide hotkeys via RegisterHotKey. A message-only window owns the WM_HOTKEY pump.
///
/// Skeleton: the registration and unregistration plumbing is here; building the message-only
/// window's HWND requires a small interop bridge that I'm deferring to a later commit so the
/// interface lands first.
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
public sealed class HotkeyService : IDisposable
{
    private readonly Dictionary<int, Action> _handlers = new();
    private int _nextId = 1;

    public int Register(Hotkey hotkey, Action onPressed)
    {
        var id = _nextId++;
        _handlers[id] = onPressed;
        // TODO: RegisterHotKey(messageWindow, id, (uint)hotkey.Modifiers, (uint)hotkey.VirtualKey);
        return id;
    }

    public void Unregister(int id)
    {
        if (_handlers.Remove(id))
        {
            // TODO: UnregisterHotKey(messageWindow, id);
        }
    }

    public void Dispose()
    {
        foreach (var id in _handlers.Keys.ToArray()) Unregister(id);
    }

    // P/Invoke kept here for the wiring stage.
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
