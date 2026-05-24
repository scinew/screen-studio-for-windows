using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.Capture.Windows;

/// <summary>
/// Low-level keyboard hook (WH_KEYBOARD_LL). Records key-down events with the active modifier mask
/// and a Windows-native display string (Ctrl, Alt, Shift, Win). Disabled by default — the App layer
/// must call <see cref="StartAsync"/> only after the user opts in to keyboard overlay capture.
///
/// Skeleton: the hook procedure is wired and demonstrates the contract, but the display-text
/// normalisation table is a starting point; for v1 it must be extended with localised key names.
/// </summary>
[SupportedOSPlatform("windows5.1.2600")]
public sealed class Win32KeyboardHook : IKeyboardEventCapture
{
    private readonly IClock _clock;
    private IntPtr _hookHandle;
    private LowLevelKeyboardProc? _proc;

    public Win32KeyboardHook(IClock clock) => _clock = clock;

    public event Action<KeyEvent>? KeyEvent;
    public bool IsRunning => _hookHandle != IntPtr.Zero;

    public Task StartAsync(CancellationToken ct = default)
    {
        if (IsRunning) return Task.CompletedTask;
        _proc = HookCallback;
        _hookHandle = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hookHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Failed to install keyboard hook.");
        }
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        if (_hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }
        return Task.CompletedTask;
    }

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            var msg = wParam.ToInt32();
            if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
            {
                var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                var mods = ReadModifiers();
                var display = NormaliseDisplay((int)data.vkCode, mods);
                KeyEvent?.Invoke(new KeyEvent(_clock.Now, (int)data.vkCode, mods, IsDown: true, DisplayText: display));
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    private static KeyModifiers ReadModifiers()
    {
        var m = KeyModifiers.None;
        if ((GetKeyState(VK_CONTROL) & 0x8000) != 0) m |= KeyModifiers.Ctrl;
        if ((GetKeyState(VK_MENU) & 0x8000) != 0) m |= KeyModifiers.Alt;
        if ((GetKeyState(VK_SHIFT) & 0x8000) != 0) m |= KeyModifiers.Shift;
        if ((GetKeyState(VK_LWIN) & 0x8000) != 0 || (GetKeyState(VK_RWIN) & 0x8000) != 0) m |= KeyModifiers.Win;
        return m;
    }

    private static string NormaliseDisplay(int vk, KeyModifiers mods)
    {
        // TODO: extend with localised key names. For v1 we render Windows-native names only.
        var modText = string.Concat(
            mods.HasFlag(KeyModifiers.Ctrl) ? "Ctrl+" : "",
            mods.HasFlag(KeyModifiers.Alt) ? "Alt+" : "",
            mods.HasFlag(KeyModifiers.Shift) ? "Shift+" : "",
            mods.HasFlag(KeyModifiers.Win) ? "Win+" : "");

        var keyText = vk switch
        {
            >= 0x30 and <= 0x39 => ((char)vk).ToString(),
            >= 0x41 and <= 0x5A => ((char)vk).ToString(),
            0x08 => "Backspace",
            0x09 => "Tab",
            0x0D => "Enter",
            0x1B => "Esc",
            0x20 => "Space",
            0x25 => "←", 0x26 => "↑", 0x27 => "→", 0x28 => "↓",
            >= 0x70 and <= 0x7B => $"F{vk - 0x6F}",
            _ => $"VK{vk:X2}",
        };

        return modText + keyText;
    }

    public ValueTask DisposeAsync()
    {
        StopAsync().GetAwaiter().GetResult();
        return ValueTask.CompletedTask;
    }

    // Win32 interop ---------------------------------------------------------------------------

    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12;
    private const int VK_SHIFT = 0x10;
    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);
}
