using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.SceneAnalysis;

/// <summary>
/// Reduces a stream of button-down / button-up samples into discrete click events.
/// A click is a button-down followed by a button-up within <paramref name="maxClickDurationMs"/>
/// and a movement smaller than <paramref name="maxDragPx"/>. Anything else is a drag and is
/// emitted as a <see cref="DragEvent"/>.
/// </summary>
public static class ClickDetector
{
    public static IReadOnlyList<ClickEvent> Detect(
        IEnumerable<CursorSample> samples,
        double maxClickDurationMs = 350,
        double maxDragPx = 6.0)
    {
        var clicks = new List<ClickEvent>();
        var prev = default(CursorSample);
        var hasPrev = false;
        var downPositions = new Dictionary<MouseButtons, (CursorSample at, MouseButtons button)>();

        foreach (var s in samples)
        {
            if (hasPrev)
            {
                var changed = s.Buttons ^ prev.Buttons;
                foreach (var b in EnumerateButtons(changed))
                {
                    var nowDown = (s.Buttons & b) != 0;
                    if (nowDown)
                    {
                        downPositions[b] = (s, b);
                    }
                    else if (downPositions.TryGetValue(b, out var down))
                    {
                        var dt = (s.T - down.at.T).Milliseconds;
                        var d = Lumencast.Core.Geometry.Vec2.Distance(s.Position, down.at.Position);
                        if (dt <= maxClickDurationMs && d <= maxDragPx)
                        {
                            clicks.Add(new ClickEvent(down.at.T, down.at.Position, b, IsDown: true));
                        }
                        downPositions.Remove(b);
                    }
                }
            }
            prev = s;
            hasPrev = true;
        }

        return clicks;
    }

    private static IEnumerable<MouseButtons> EnumerateButtons(MouseButtons mask)
    {
        if ((mask & MouseButtons.Left) != 0) yield return MouseButtons.Left;
        if ((mask & MouseButtons.Right) != 0) yield return MouseButtons.Right;
        if ((mask & MouseButtons.Middle) != 0) yield return MouseButtons.Middle;
        if ((mask & MouseButtons.XButton1) != 0) yield return MouseButtons.XButton1;
        if ((mask & MouseButtons.XButton2) != 0) yield return MouseButtons.XButton2;
    }
}
