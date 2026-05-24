namespace Lumencast.Core.Animation;

public enum EasingKind
{
    Linear,
    EaseInQuad,
    EaseOutQuad,
    EaseInOutQuad,
    EaseInCubic,
    EaseOutCubic,
    EaseInOutCubic,
    EaseOutQuint,
    EaseInOutQuint,
    EaseOutExpo,
    EaseInOutExpo,
    /// <summary>Classic smoothstep (3t² - 2t³).</summary>
    Smoothstep,
    /// <summary>Smootherstep (6t⁵ - 15t⁴ + 10t³): zero first AND second derivatives at endpoints.</summary>
    Smootherstep,
}

/// <summary>
/// Pure easing functions. All take t in [0,1] and return a value in [0,1] (or close to it for
/// the back/elastic variants). They are referentially transparent, allocation-free, and safe to
/// evaluate at high frequency in render loops.
/// </summary>
public static class Easing
{
    public static double Evaluate(EasingKind kind, double t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        return kind switch
        {
            EasingKind.Linear => t,
            EasingKind.EaseInQuad => t * t,
            EasingKind.EaseOutQuad => 1 - (1 - t) * (1 - t),
            EasingKind.EaseInOutQuad => t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2,
            EasingKind.EaseInCubic => t * t * t,
            EasingKind.EaseOutCubic => 1 - Math.Pow(1 - t, 3),
            EasingKind.EaseInOutCubic => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2,
            EasingKind.EaseOutQuint => 1 - Math.Pow(1 - t, 5),
            EasingKind.EaseInOutQuint => t < 0.5 ? 16 * t * t * t * t * t : 1 - Math.Pow(-2 * t + 2, 5) / 2,
            EasingKind.EaseOutExpo => 1 - Math.Pow(2, -10 * t),
            EasingKind.EaseInOutExpo => t < 0.5
                ? Math.Pow(2, 20 * t - 10) / 2
                : (2 - Math.Pow(2, -20 * t + 10)) / 2,
            EasingKind.Smoothstep => t * t * (3 - 2 * t),
            EasingKind.Smootherstep => t * t * t * (t * (t * 6 - 15) + 10),
            _ => t,
        };
    }

    /// <summary>
    /// Picks a curve given the velocity entering and leaving a transition. Used by the smart-zoom
    /// generator to make zooms feel kinetically right: fast incoming motion → ease-out (the camera
    /// catches up), cold start → ease-in-out, both ends fast → ease-in-out cubic.
    /// </summary>
    public static EasingKind ForVelocities(double vIn, double vOut, double fastThreshold)
    {
        var fastIn = Math.Abs(vIn) > fastThreshold;
        var fastOut = Math.Abs(vOut) > fastThreshold;
        return (fastIn, fastOut) switch
        {
            (true, true) => EasingKind.EaseInOutCubic,
            (true, false) => EasingKind.EaseOutCubic,
            (false, true) => EasingKind.EaseInCubic,
            (false, false) => EasingKind.Smootherstep,
        };
    }
}
