namespace Lumencast.Core.Camera;

/// <summary>
/// Knobs for the smart-zoom keyframe generator. Defaults are tuned for 1080p sources; pass through
/// the source resolution at evaluation time and the generator will scale spatial fields accordingly.
/// </summary>
public sealed record SmartZoomConfig(
    double MaxScale = 2.0,
    double MinDwellSeconds = 0.45,
    double DwellRadiusPx = 24.0,
    double ClickAttention = 1.2,
    double DwellAttention = 0.6,
    double FocusAttention = 0.8,
    double TemporalDecaySeconds = 1.8,
    double SpatialKernelPx = 220.0,
    double AttentionThreshold = 0.45,
    double MinSegmentSeconds = 0.7,
    double MaxSegmentSeconds = 6.0,
    double EaseInSeconds = 0.55,
    double EaseOutSeconds = 0.7,
    double HoldMargin = 0.15,
    double SafeMarginPct = 0.08,
    double DeadZonePx = 14.0,
    double FastVelocityPxPerSec = 1800.0,
    double FollowLagSeconds = 0.18,
    double SmoothingMinCutoff = 1.0,
    double SmoothingBeta = 0.012)
{
    public static SmartZoomConfig Default { get; } = new();

    /// <summary>
    /// Returns a copy with spatial parameters scaled from the calibration resolution (1920×1080)
    /// to the actual source frame. Cheap, allocation-light.
    /// </summary>
    public SmartZoomConfig ScaleToFrame(double frameWidth, double frameHeight)
    {
        var s = Math.Min(frameWidth / 1920.0, frameHeight / 1080.0);
        if (Math.Abs(s - 1.0) < 1e-6) return this;
        return this with
        {
            DwellRadiusPx = DwellRadiusPx * s,
            SpatialKernelPx = SpatialKernelPx * s,
            DeadZonePx = DeadZonePx * s,
            FastVelocityPxPerSec = FastVelocityPxPerSec * s,
        };
    }
}
