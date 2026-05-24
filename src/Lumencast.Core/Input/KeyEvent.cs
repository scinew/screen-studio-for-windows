using Lumencast.Core.Time;

namespace Lumencast.Core.Input;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Ctrl = 1 << 0,
    Alt = 1 << 1,
    Shift = 1 << 2,
    Win = 1 << 3,
}

public readonly record struct KeyEvent(
    Timestamp T,
    int VirtualKey,
    KeyModifiers Modifiers,
    bool IsDown,
    string? DisplayText);
