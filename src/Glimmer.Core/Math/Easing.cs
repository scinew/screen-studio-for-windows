namespace Glimmer.Core.Math;

public enum EasingKind
{
    Linear,
    EaseInQuad,
    EaseOutQuad,
    EaseInOutQuad,
    EaseInCubic,
    EaseOutCubic,
    EaseInOutCubic,
    EaseOutBack,
}

public static class Easing
{
    public static double Apply(EasingKind kind, double t)
    {
        t = System.Math.Clamp(t, 0.0, 1.0);
        return kind switch
        {
            EasingKind.Linear => t,
            EasingKind.EaseInQuad => t * t,
            EasingKind.EaseOutQuad => 1 - (1 - t) * (1 - t),
            EasingKind.EaseInOutQuad => t < 0.5 ? 2 * t * t : 1 - System.Math.Pow(-2 * t + 2, 2) / 2,
            EasingKind.EaseInCubic => t * t * t,
            EasingKind.EaseOutCubic => 1 - System.Math.Pow(1 - t, 3),
            EasingKind.EaseInOutCubic => t < 0.5 ? 4 * t * t * t : 1 - System.Math.Pow(-2 * t + 2, 3) / 2,
            EasingKind.EaseOutBack => EaseOutBack(t),
            _ => t,
        };
    }

    private static double EaseOutBack(double t)
    {
        const double c1 = 1.70158;
        const double c3 = c1 + 1;
        var u = t - 1;
        return 1 + c3 * u * u * u + c1 * u * u;
    }
}
