using Lumencast.Core.Geometry;
using Xunit;

namespace Lumencast.Core.Tests;

public class RectTests
{
    [Fact]
    public void ContainsIncludesLeftAndTopExcludesRightAndBottom()
    {
        var r = new Rect(0, 0, 10, 10);
        Assert.True(r.Contains(new Vec2(0, 0)));
        Assert.True(r.Contains(new Vec2(9.99, 9.99)));
        Assert.False(r.Contains(new Vec2(10, 5)));
        Assert.False(r.Contains(new Vec2(5, 10)));
        Assert.False(r.Contains(new Vec2(-0.01, 5)));
    }

    [Fact]
    public void ClampInsideHonoursBounds()
    {
        var bounds = new Rect(0, 0, 100, 100);
        var clamped = new Rect(-10, 50, 30, 30).ClampInside(bounds);
        Assert.Equal(0, clamped.X);
        Assert.Equal(50, clamped.Y);
    }

    [Fact]
    public void ScaleAroundCenterPreservesCenter()
    {
        var r = new Rect(10, 10, 100, 50);
        var s = r.ScaleAroundCenter(0.5);
        Assert.Equal(r.Center, s.Center);
        Assert.Equal(50, s.Width);
        Assert.Equal(25, s.Height);
    }
}
