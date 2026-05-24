using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;
using Lumencast.SceneAnalysis;
using Xunit;

namespace Lumencast.SceneAnalysis.Tests;

public class ClickDetectorTests
{
    [Fact]
    public void SimpleDownUpYieldsClick()
    {
        var samples = new[]
        {
            new CursorSample(Timestamp.FromSeconds(0.0), new Vec2(100, 100), MouseButtons.None, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.05), new Vec2(100, 100), MouseButtons.Left, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.15), new Vec2(101, 100), MouseButtons.None, 0, true),
        };
        var clicks = ClickDetector.Detect(samples);
        Assert.Single(clicks);
        Assert.Equal(MouseButtons.Left, clicks[0].Button);
    }

    [Fact]
    public void DragIsNotAClick()
    {
        var samples = new[]
        {
            new CursorSample(Timestamp.FromSeconds(0.0), new Vec2(100, 100), MouseButtons.None, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.05), new Vec2(100, 100), MouseButtons.Left, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.10), new Vec2(200, 100), MouseButtons.Left, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.40), new Vec2(300, 100), MouseButtons.None, 0, true),
        };
        var clicks = ClickDetector.Detect(samples);
        Assert.Empty(clicks);
    }

    [Fact]
    public void LeftAndRightAreIndependent()
    {
        var samples = new[]
        {
            new CursorSample(Timestamp.FromSeconds(0.0), new Vec2(100, 100), MouseButtons.None, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.05), new Vec2(100, 100), MouseButtons.Left, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.10), new Vec2(100, 100), MouseButtons.Left | MouseButtons.Right, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.15), new Vec2(100, 100), MouseButtons.Right, 0, true),
            new CursorSample(Timestamp.FromSeconds(0.20), new Vec2(100, 100), MouseButtons.None, 0, true),
        };
        var clicks = ClickDetector.Detect(samples);
        Assert.Equal(2, clicks.Count);
        Assert.Contains(clicks, c => c.Button == MouseButtons.Left);
        Assert.Contains(clicks, c => c.Button == MouseButtons.Right);
    }
}
