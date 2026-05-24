using Lumencast.Core.Animation;
using Lumencast.Core.Camera;
using Lumencast.Core.Filters;
using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.SceneAnalysis;

public sealed record SmartZoomInput(
    IReadOnlyList<CursorSample> Cursor,
    IReadOnlyList<ClickEvent> Clicks,
    IReadOnlyList<FocusChangeEvent> FocusChanges,
    Rect FrameBounds,
    Timestamp Start,
    Timestamp End);

/// <summary>
/// Pure transform: input streams → camera keyframe track. No I/O, no platform calls. The output
/// is deterministic for a given input and config, which makes it cheap to memoise and easy to test.
/// </summary>
public static class ZoomKeyframeGenerator
{
    public static CameraTrack Generate(SmartZoomInput input, SmartZoomConfig? config = null)
    {
        var cfg = (config ?? SmartZoomConfig.Default)
            .ScaleToFrame(input.FrameBounds.Width, input.FrameBounds.Height);

        var dwells = DwellDetector.Detect(input.Cursor, cfg.DwellRadiusPx, cfg.MinDwellSeconds);
        var attention = AttentionScorer.Score(
            input.Clicks, dwells, input.FocusChanges,
            input.Start, input.End, cfg);

        var segments = BuildSegments(attention, cfg);
        if (segments.Count == 0)
        {
            return CameraTrack.Empty;
        }

        var keys = new List<CameraKeyframe>(segments.Count * 4);
        var prevAnchor = input.FrameBounds.Center;
        var prevVelocity = 0.0;

        foreach (var seg in segments)
        {
            var anchor = ClampSafe(seg.Center, input.FrameBounds, seg.Scale, cfg.SafeMarginPct);
            var startT = seg.Start;
            var endT = seg.End;
            var holdStart = startT + Timestamp.FromSeconds(cfg.EaseInSeconds);
            var holdEnd = endT - Timestamp.FromSeconds(cfg.EaseOutSeconds);
            if (holdEnd <= holdStart)
            {
                // Segment too short to have a sustained hold — collapse to a single ease through.
                var midT = new Timestamp((startT.Microseconds + endT.Microseconds) / 2);
                keys.Add(new CameraKeyframe(startT, prevAnchor, 1.0,
                    Easing.ForVelocities(prevVelocity, seg.IncomingVelocity, cfg.FastVelocityPxPerSec),
                    KeyframeSource.Auto));
                keys.Add(new CameraKeyframe(midT, anchor, seg.Scale, EasingKind.EaseOutCubic, KeyframeSource.Auto));
                keys.Add(new CameraKeyframe(endT, input.FrameBounds.Center, 1.0,
                    EasingKind.EaseInOutCubic, KeyframeSource.Auto));
            }
            else
            {
                keys.Add(new CameraKeyframe(startT, prevAnchor, 1.0,
                    Easing.ForVelocities(prevVelocity, seg.IncomingVelocity, cfg.FastVelocityPxPerSec),
                    KeyframeSource.Auto));
                keys.Add(new CameraKeyframe(holdStart, anchor, seg.Scale, EasingKind.EaseOutCubic, KeyframeSource.Auto));
                keys.Add(new CameraKeyframe(holdEnd, anchor, seg.Scale, EasingKind.Linear, KeyframeSource.Auto));
                keys.Add(new CameraKeyframe(endT, input.FrameBounds.Center, 1.0,
                    EasingKind.EaseInOutCubic, KeyframeSource.Auto));
            }

            prevAnchor = input.FrameBounds.Center;
            prevVelocity = 0;
        }

        // Smooth the resulting centre path through a One-Euro pass to take the edge off the
        // segmentation boundaries. We only smooth the *centre*, not the scale, because scale
        // changes are intentionally crisp (a zoom should feel like a decision, not a drift).
        return new CameraTrack(SmoothCenters(keys, cfg));
    }

    private readonly record struct Segment(Timestamp Start, Timestamp End, Vec2 Center, double Scale, double IncomingVelocity);

    private static List<Segment> BuildSegments(IReadOnlyList<AttentionSample> attention, SmartZoomConfig cfg)
    {
        var segments = new List<Segment>();
        if (attention.Count == 0) return segments;

        bool inSegment = false;
        int segStart = 0;
        double scoreMax = 0;
        Vec2 centerAcc = Vec2.Zero;
        double centerWeight = 0;

        for (int i = 0; i < attention.Count; i++)
        {
            var a = attention[i];
            var above = a.Score >= cfg.AttentionThreshold;

            if (above && !inSegment)
            {
                inSegment = true;
                segStart = i;
                scoreMax = a.Score;
                centerAcc = a.Center * a.Score;
                centerWeight = a.Score;
            }
            else if (above)
            {
                if (a.Score > scoreMax) scoreMax = a.Score;
                centerAcc += a.Center * a.Score;
                centerWeight += a.Score;
            }
            else if (inSegment)
            {
                Flush(segments, attention, segStart, i, centerAcc, centerWeight, scoreMax, cfg);
                inSegment = false;
            }
        }

        if (inSegment)
        {
            Flush(segments, attention, segStart, attention.Count, centerAcc, centerWeight, scoreMax, cfg);
        }

        return MergeAdjacent(segments, cfg);
    }

    private static void Flush(List<Segment> segments, IReadOnlyList<AttentionSample> ticks,
        int segStart, int segEndExclusive, Vec2 centerAcc, double centerWeight, double scoreMax,
        SmartZoomConfig cfg)
    {
        var t0 = ticks[segStart].T;
        var t1 = ticks[segEndExclusive - 1].T;
        var dur = (t1 - t0).Seconds;
        if (dur < cfg.MinSegmentSeconds || centerWeight <= 0) return;

        // Cap at MaxSegmentSeconds to avoid the camera lock-in on long stationary periods.
        if (dur > cfg.MaxSegmentSeconds)
        {
            t1 = t0 + Timestamp.FromSeconds(cfg.MaxSegmentSeconds);
        }

        var center = centerAcc / centerWeight;
        var scale = MapScoreToScale(scoreMax, cfg);
        segments.Add(new Segment(t0, t1, center, scale, IncomingVelocity: 0));
    }

    private static double MapScoreToScale(double score, SmartZoomConfig cfg)
    {
        // Score is unbounded above, but in practice peaks at ~2.5 for a single isolated click. Map
        // through a soft saturation so scale grows fast at first and plateaus near MaxScale.
        var t = 1.0 - Math.Exp(-score * 0.9);
        return 1.0 + (cfg.MaxScale - 1.0) * t;
    }

    private static List<Segment> MergeAdjacent(List<Segment> segments, SmartZoomConfig cfg)
    {
        if (segments.Count < 2) return segments;
        var merged = new List<Segment>(segments.Count);
        var current = segments[0];
        for (int i = 1; i < segments.Count; i++)
        {
            var next = segments[i];
            var gap = (next.Start - current.End).Seconds;
            var dist = (next.Center - current.Center).Length;
            if (gap < 0.4 && dist < cfg.SpatialKernelPx * 0.6)
            {
                // Merge: prefer the higher scale, blend centres weighted by duration.
                var dur1 = (current.End - current.Start).Seconds;
                var dur2 = (next.End - next.Start).Seconds;
                var c = (current.Center * dur1 + next.Center * dur2) / (dur1 + dur2);
                current = new Segment(current.Start, next.End, c, Math.Max(current.Scale, next.Scale), current.IncomingVelocity);
            }
            else
            {
                merged.Add(current);
                current = next;
            }
        }
        merged.Add(current);
        return merged;
    }

    private static Vec2 ClampSafe(Vec2 center, Rect frame, double scale, double marginPct)
    {
        // When zoomed in by `scale`, the visible window in frame coordinates is frame / scale,
        // centred at the camera centre. Keep that window inside the frame, with a safe margin.
        var visW = frame.Width / scale;
        var visH = frame.Height / scale;
        var mx = visW * marginPct;
        var my = visH * marginPct;
        var minX = frame.Left + visW * 0.5 - mx;
        var maxX = frame.Right - visW * 0.5 + mx;
        var minY = frame.Top + visH * 0.5 - my;
        var maxY = frame.Bottom - visH * 0.5 + my;
        if (maxX < minX) maxX = minX;
        if (maxY < minY) maxY = minY;
        return new Vec2(
            Math.Clamp(center.X, minX, maxX),
            Math.Clamp(center.Y, minY, maxY));
    }

    private static List<CameraKeyframe> SmoothCenters(List<CameraKeyframe> keys, SmartZoomConfig cfg)
    {
        if (keys.Count < 3) return keys;
        var fx = new OneEuroFilter(cfg.SmoothingMinCutoff, cfg.SmoothingBeta);
        var fy = new OneEuroFilter(cfg.SmoothingMinCutoff, cfg.SmoothingBeta);
        var result = new List<CameraKeyframe>(keys.Count);
        foreach (var k in keys)
        {
            var t = k.T.Seconds;
            var sx = fx.Filter(k.Center.X, t);
            var sy = fy.Filter(k.Center.Y, t);
            result.Add(k with { Center = new Vec2(sx, sy) });
        }
        return result;
    }
}
