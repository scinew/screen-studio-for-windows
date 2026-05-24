using Lumencast.Core.Camera;
using Lumencast.Core.Geometry;
using Lumencast.Core.Time;

namespace Lumencast.Render.Composition;

/// <summary>
/// Pure (testable) transform helper used by the Composer. Given a frame, a camera track, and the
/// presentation time, computes the source rectangle that should be sampled (post-zoom/pan) and a
/// destination rectangle in the output canvas.
/// </summary>
public static class VirtualCamera
{
    public static (Rect SourceRect, Rect DestRect) ComputeRects(
        Rect frameBounds,
        Rect canvasBounds,
        CameraTrack track,
        Timestamp t,
        double paddingPct)
    {
        var transform = track.Evaluate(t);
        var visW = frameBounds.Width / transform.Scale;
        var visH = frameBounds.Height / transform.Scale;
        var src = new Rect(
            transform.Center.X - visW * 0.5,
            transform.Center.Y - visH * 0.5,
            visW,
            visH).ClampInside(frameBounds);

        var pad = paddingPct;
        var padX = canvasBounds.Width * pad;
        var padY = canvasBounds.Height * pad;
        var innerW = canvasBounds.Width - 2 * padX;
        var innerH = canvasBounds.Height - 2 * padY;
        // Fit the source aspect inside the inner canvas.
        var srcAspect = src.Width / src.Height;
        var innerAspect = innerW / innerH;
        double dstW, dstH;
        if (srcAspect > innerAspect)
        {
            dstW = innerW;
            dstH = innerW / srcAspect;
        }
        else
        {
            dstH = innerH;
            dstW = innerH * srcAspect;
        }
        var dstX = canvasBounds.Left + (canvasBounds.Width - dstW) * 0.5;
        var dstY = canvasBounds.Top + (canvasBounds.Height - dstH) * 0.5;
        return (src, new Rect(dstX, dstY, dstW, dstH));
    }
}
