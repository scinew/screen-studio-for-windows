using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.SceneAnalysis;

public readonly record struct DwellEvent(Timestamp T, Vec2 Position, double DurationSeconds);

/// <summary>
/// Finds intervals during which the cursor stays inside a small circle for at least the configured
/// duration. The output position is the centroid of the dwell, not the start, so the camera lands
/// where the user *settled*, not where they entered.
/// </summary>
public static class DwellDetector
{
    public static IReadOnlyList<DwellEvent> Detect(
        IEnumerable<CursorSample> samples,
        double dwellRadiusPx,
        double minDwellSeconds)
    {
        var result = new List<DwellEvent>();
        var arr = samples as IReadOnlyList<CursorSample> ?? samples.ToArray();
        if (arr.Count == 0) return result;

        int i = 0;
        while (i < arr.Count)
        {
            var anchor = arr[i].Position;
            int j = i;
            double sumX = 0, sumY = 0;
            int n = 0;
            while (j < arr.Count && (arr[j].Position - anchor).Length <= dwellRadiusPx)
            {
                sumX += arr[j].Position.X;
                sumY += arr[j].Position.Y;
                n++;
                j++;
            }

            if (j - 1 > i)
            {
                var t0 = arr[i].T;
                var t1 = arr[j - 1].T;
                var dur = (t1 - t0).Seconds;
                if (dur >= minDwellSeconds)
                {
                    var centroid = new Vec2(sumX / n, sumY / n);
                    result.Add(new DwellEvent(t0, centroid, dur));
                }
            }

            i = Math.Max(i + 1, j);
        }

        return result;
    }
}
