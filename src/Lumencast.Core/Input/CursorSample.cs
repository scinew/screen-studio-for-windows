using Lumencast.Core.Geometry;
using Lumencast.Core.Time;

namespace Lumencast.Core.Input;

[Flags]
public enum MouseButtons
{
    None = 0,
    Left = 1 << 0,
    Right = 1 << 1,
    Middle = 1 << 2,
    XButton1 = 1 << 3,
    XButton2 = 1 << 4,
}

public readonly record struct CursorSample(
    Timestamp T,
    Vec2 Position,
    MouseButtons Buttons,
    int ScreenId,
    bool IsVisible);

public readonly record struct ClickEvent(
    Timestamp T,
    Vec2 Position,
    MouseButtons Button,
    bool IsDown);

public readonly record struct FocusChangeEvent(
    Timestamp T,
    Rect WindowBounds,
    string? WindowTitle);
