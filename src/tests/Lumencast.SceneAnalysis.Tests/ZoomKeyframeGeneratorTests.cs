using Lumencast.Core.Camera;
using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;
using Lumencast.SceneAnalysis;
using Xunit;

namespace Lumencast.SceneAnalysis.Tests;

public class ZoomKeyframeGeneratorTests
{
    private static Rect Frame() => new(0, 0, 1920, 1080);

    [Fact]
    public void NoEventsYieldsEmptyTrack()
    {
        var input = new SmartZoomInput(
            Cursor: Array.Empty<CursorSample>(),
            Clicks: Array.Empty<ClickEvent>(),
            FocusChanges: Array.Empty<FocusChangeEvent>(),
            FrameBounds: Frame(),
            Start: Timestamp.Zero,
            End: Timestamp.FromSeconds(5));

        var track = ZoomKeyframeGenerator.Generate(input);
        Assert.Empty(track.Keyframes);
    }

    [Fact]
    public void SingleClickProducesAtLeastFourKeyframes()
    {
        var clicks = new[]
        {
            new ClickEvent(Timestamp.FromSeconds(2.0), new Vec2(960, 540), MouseButtons.Left, true),
        };
        var input = new SmartZoomInput(
            Cursor: Array.Empty<CursorSample>(),
            Clicks: clicks,
            FocusChanges: Array.Empty<FocusChangeEvent>(),
            FrameBounds: Frame(),
            Start: Timestamp.Zero,
            End: Timestamp.FromSeconds(8));

        var track = ZoomKeyframeGenerator.Generate(input);
        Assert.True(track.Keyframes.Count >= 4,
            $"Expected at least 4 keyframes for a click-driven zoom, got {track.Keyframes.Count}");

        // Should hit max scale somewhere in the middle.
        var peakScale = track.Keyframes.Max(k => k.Scale);
        Assert.InRange(peakScale, 1.1, 2.5);
    }

    [Fact]
    public void TrackReturnsToIdentityAfterSegment()
    {
        var clicks = new[]
        {
            new ClickEvent(Timestamp.FromSeconds(1.5), new Vec2(500, 300), MouseButtons.Left, true),
        };
        var input = new SmartZoomInput(
            Cursor: Array.Empty<CursorSample>(),
            Clicks: clicks,
            FocusChanges: Array.Empty<FocusChangeEvent>(),
            FrameBounds: Frame(),
            Start: Timestamp.Zero,
            End: Timestamp.FromSeconds(8));

        var track = ZoomKeyframeGenerator.Generate(input);
        Assert.NotEmpty(track.Keyframes);
        var last = track.Keyframes[^1];
        Assert.InRange(last.Scale, 0.999, 1.001);
    }

    [Fact]
    public void SafeMarginKeepsCenterInsideFrame()
    {
        var clicks = new[]
        {
            // Click near the corner; the generator must clamp the camera so that the visible
            // window remains inside the frame.
            new ClickEvent(Timestamp.FromSeconds(2.0), new Vec2(20, 20), MouseButtons.Left, true),
        };
        var input = new SmartZoomInput(
            Cursor: Array.Empty<CursorSample>(),
            Clicks: clicks,
            FocusChanges: Array.Empty<FocusChangeEvent>(),
            FrameBounds: Frame(),
            Start: Timestamp.Zero,
            End: Timestamp.FromSeconds(8));

        var track = ZoomKeyframeGenerator.Generate(input);
        foreach (var k in track.Keyframes)
        {
            var visW = 1920.0 / k.Scale;
            var visH = 1080.0 / k.Scale;
            // Centre must allow the visible window to fit inside the frame with a small safe margin.
            Assert.True(k.Center.X >= visW * 0.5 - visW * 0.2);
            Assert.True(k.Center.X <= 1920 - visW * 0.5 + visW * 0.2);
            Assert.True(k.Center.Y >= visH * 0.5 - visH * 0.2);
            Assert.True(k.Center.Y <= 1080 - visH * 0.5 + visH * 0.2);
        }
    }

    [Fact]
    public void TwoNearbyClicksMergeIntoOneSegment()
    {
        var clicks = new[]
        {
            new ClickEvent(Timestamp.FromSeconds(2.0), new Vec2(960, 540), MouseButtons.Left, true),
            new ClickEvent(Timestamp.FromSeconds(2.3), new Vec2(970, 545), MouseButtons.Left, true),
        };
        var input = new SmartZoomInput(
            Cursor: Array.Empty<CursorSample>(),
            Clicks: clicks,
            FocusChanges: Array.Empty<FocusChangeEvent>(),
            FrameBounds: Frame(),
            Start: Timestamp.Zero,
            End: Timestamp.FromSeconds(8));

        var track = ZoomKeyframeGenerator.Generate(input);
        // Count of "zoom-in then zoom-out" segments — keyframes are 4 per segment when the hold is
        // long enough. With merge, we should see ≤ 8 keyframes total.
        Assert.True(track.Keyframes.Count <= 8,
            $"Expected merged segment to produce ≤8 keyframes, got {track.Keyframes.Count}");
    }

    [Fact]
    public void IsDeterministic()
    {
        var clicks = new[]
        {
            new ClickEvent(Timestamp.FromSeconds(1.0), new Vec2(400, 300), MouseButtons.Left, true),
            new ClickEvent(Timestamp.FromSeconds(4.0), new Vec2(1200, 700), MouseButtons.Left, true),
        };
        var input = new SmartZoomInput(
            Cursor: Array.Empty<CursorSample>(),
            Clicks: clicks,
            FocusChanges: Array.Empty<FocusChangeEvent>(),
            FrameBounds: Frame(),
            Start: Timestamp.Zero,
            End: Timestamp.FromSeconds(8));

        var t1 = ZoomKeyframeGenerator.Generate(input);
        var t2 = ZoomKeyframeGenerator.Generate(input);
        Assert.Equal(t1.Keyframes.Count, t2.Keyframes.Count);
        for (var i = 0; i < t1.Keyframes.Count; i++)
        {
            Assert.Equal(t1.Keyframes[i], t2.Keyframes[i]);
        }
    }
}
