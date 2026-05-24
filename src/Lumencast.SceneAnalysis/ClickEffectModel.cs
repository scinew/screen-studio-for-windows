using Lumencast.Core.Animation;
using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.SceneAnalysis;

/// <summary>
/// Pure model that describes the visual state of a click effect at a given time. The renderer
/// consumes this and draws the ring + cursor pulse. Kept separate from the D2D drawing code so
/// it's unit-testable.
/// </summary>
public static class ClickEffectModel
{
    public sealed record ClickEffectState(
        Vec2 Position,
        double RingRadiusPx,
        double RingOpacity,
        double CursorScale,
        MouseButtons Button);

    public static ClickEffectState? StateFor(ClickEvent click, Timestamp now,
        double durationMs = 600, double maxRadiusPx = 60)
    {
        var dt = (now - click.T).Milliseconds;
        if (dt < 0 || dt > durationMs) return null;
        var u = dt / durationMs;
        var ringRadius = Easing.Evaluate(EasingKind.EaseOutCubic, u) * maxRadiusPx;
        var ringOpacity = (1 - Easing.Evaluate(EasingKind.EaseInQuad, u)) * 0.85;
        // Cursor pulse: 1.0 → 1.06 → 1.0 across the first 240ms.
        double pulse = 1.0;
        if (dt < 240)
        {
            var p = dt / 240.0;
            pulse = 1.0 + 0.06 * Math.Sin(p * Math.PI);
        }
        return new ClickEffectState(click.Position, ringRadius, ringOpacity, pulse, click.Button);
    }
}
