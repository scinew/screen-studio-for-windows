using Lumencast.Core.Filters;
using Lumencast.Core.Geometry;
using Lumencast.Core.Input;

namespace Lumencast.SceneAnalysis;

/// <summary>
/// Render-time cursor smoother. Distinct from the analysis-time smoother used by the scorer
/// because the failure modes differ: analysis must not lag (the camera would chase late),
/// rendering must not jitter (the cursor would look chattery).
/// </summary>
public sealed class CursorPathSmoother
{
    private readonly OneEuroFilter2D _filter;
    private readonly double _renderRateHz;

    public CursorPathSmoother(double renderRateHz = 60.0, double minCutoff = 1.2, double beta = 0.004)
    {
        _filter = new OneEuroFilter2D(minCutoff, beta);
        _renderRateHz = renderRateHz;
    }

    public void Reset() => _filter.Reset();

    /// <summary>
    /// Samples are assumed sorted by time. Produces one smoothed point per render frame between the
    /// first and last sample.
    /// </summary>
    public IEnumerable<(double tSec, Vec2 position)> SmoothToRenderTicks(IReadOnlyList<CursorSample> samples)
    {
        if (samples.Count == 0) yield break;

        Reset();
        var dt = 1.0 / _renderRateHz;
        var tStart = samples[0].T.Seconds;
        var tEnd = samples[^1].T.Seconds;
        var sampleIdx = 0;

        for (var t = tStart; t <= tEnd + 1e-9; t += dt)
        {
            // Walk through samples to find the bracket [a, b] containing t.
            while (sampleIdx + 1 < samples.Count && samples[sampleIdx + 1].T.Seconds <= t)
            {
                sampleIdx++;
            }

            Vec2 raw;
            if (sampleIdx + 1 >= samples.Count)
            {
                raw = samples[^1].Position;
            }
            else
            {
                var a = samples[sampleIdx];
                var b = samples[sampleIdx + 1];
                var aT = a.T.Seconds;
                var bT = b.T.Seconds;
                var u = bT > aT ? Math.Clamp((t - aT) / (bT - aT), 0, 1) : 0;
                raw = Vec2.Lerp(a.Position, b.Position, u);
            }

            yield return (t, _filter.Filter(raw, t));
        }
    }
}
