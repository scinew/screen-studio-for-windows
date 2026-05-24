using Lumencast.Core.Camera;
using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.SceneAnalysis;

public readonly record struct AttentionSample(Timestamp T, Vec2 Center, double Score);

/// <summary>
/// Produces a sequence of (time, centre, score) tuples that summarise where the user's attention
/// is at each step of the recording. The score combines:
///
///   - click events (sharp spikes)
///   - dwell events (sustained mid-magnitude attention)
///   - focus-change events (one-shot pulses on window centre)
///
/// Each event contributes a kernel in space (2D isotropic Gaussian) and a kernel in time
/// (right-sided exponential decay). The peak of the spatio-temporal field at each timeline tick is
/// taken as the attention centre for that tick.
///
/// The scorer does NOT directly produce keyframes — it produces a *trajectory* that
/// <see cref="ZoomKeyframeGenerator"/> then segments into camera keyframes.
/// </summary>
public static class AttentionScorer
{
    public static IReadOnlyList<AttentionSample> Score(
        IReadOnlyList<ClickEvent> clicks,
        IReadOnlyList<DwellEvent> dwells,
        IReadOnlyList<FocusChangeEvent> focusChanges,
        Timestamp start,
        Timestamp end,
        SmartZoomConfig cfg,
        double tickSeconds = 0.05)
    {
        var ticks = new List<AttentionSample>();
        if (end <= start) return ticks;

        var tickUs = (long)(tickSeconds * 1_000_000);
        var sigma = cfg.SpatialKernelPx;
        var twoSigmaSq = 2 * sigma * sigma;
        var decay = cfg.TemporalDecaySeconds;

        for (var t = start.Microseconds; t <= end.Microseconds; t += tickUs)
        {
            var tt = new Timestamp(t);
            var contributions = new List<(Vec2 c, double w)>();

            foreach (var c in clicks)
            {
                var dt = (tt - c.T).Seconds;
                if (dt < 0) continue;
                var w = cfg.ClickAttention * Math.Exp(-dt / decay);
                if (w > 1e-4) contributions.Add((c.Position, w));
            }

            foreach (var d in dwells)
            {
                var dt = (tt - d.T).Seconds;
                if (dt < -d.DurationSeconds) continue;
                // Plateau during the dwell, exponential tail afterwards.
                var w = dt < 0
                    ? cfg.DwellAttention * Math.Exp(dt / 0.3)
                    : dt <= d.DurationSeconds
                        ? cfg.DwellAttention
                        : cfg.DwellAttention * Math.Exp(-(dt - d.DurationSeconds) / decay);
                if (w > 1e-4) contributions.Add((d.Position, w));
            }

            foreach (var f in focusChanges)
            {
                var dt = (tt - f.T).Seconds;
                if (dt < 0) continue;
                var w = cfg.FocusAttention * Math.Exp(-dt / decay);
                if (w > 1e-4) contributions.Add((f.WindowBounds.Center, w));
            }

            if (contributions.Count == 0)
            {
                ticks.Add(new AttentionSample(tt, Vec2.Zero, 0));
                continue;
            }

            // Compute the centroid weighted by spatial Gaussian — equivalent to the peak of a
            // sum-of-Gaussians field, projected back onto the data. This is O(k) per tick where
            // k is the number of *recent* events.
            var anchor = contributions[0].c;
            for (var pass = 0; pass < 3; pass++)
            {
                double sumWx = 0, sumWy = 0, sumW = 0;
                foreach (var (c, w) in contributions)
                {
                    var d2 = (c - anchor).LengthSquared;
                    var g = w * Math.Exp(-d2 / twoSigmaSq);
                    sumWx += c.X * g;
                    sumWy += c.Y * g;
                    sumW += g;
                }
                if (sumW <= 1e-9) break;
                anchor = new Vec2(sumWx / sumW, sumWy / sumW);
            }

            double score = 0;
            foreach (var (c, w) in contributions)
            {
                var d2 = (c - anchor).LengthSquared;
                score += w * Math.Exp(-d2 / twoSigmaSq);
            }

            ticks.Add(new AttentionSample(tt, anchor, score));
        }

        return ticks;
    }
}
