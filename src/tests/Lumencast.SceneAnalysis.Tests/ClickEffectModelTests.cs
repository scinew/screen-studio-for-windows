using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;
using Xunit;

namespace Lumencast.SceneAnalysis.Tests;

public class ClickEffectModelTests
{
    [Fact]
    public void BeforeClickReturnsNull()
    {
        var c = new ClickEvent(Timestamp.FromSeconds(1.0), new Vec2(0, 0), MouseButtons.Left, true);
        Assert.Null(ClickEffectModel.StateFor(c, Timestamp.FromSeconds(0.5)));
    }

    [Fact]
    public void AfterDurationReturnsNull()
    {
        var c = new ClickEvent(Timestamp.FromSeconds(1.0), new Vec2(0, 0), MouseButtons.Left, true);
        Assert.Null(ClickEffectModel.StateFor(c, Timestamp.FromSeconds(2.0), durationMs: 600));
    }

    [Fact]
    public void RingRadiusIncreasesMonotonically()
    {
        var c = new ClickEvent(Timestamp.FromSeconds(0.0), new Vec2(0, 0), MouseButtons.Left, true);
        double prevR = -1;
        for (var ms = 0.0; ms <= 600; ms += 30)
        {
            var s = ClickEffectModel.StateFor(c, Timestamp.FromMilliseconds(ms));
            Assert.NotNull(s);
            Assert.True(s!.RingRadiusPx >= prevR - 1e-6, $"ring radius decreased at t={ms}ms");
            prevR = s.RingRadiusPx;
        }
    }

    [Fact]
    public void OpacityDecreasesMonotonically()
    {
        var c = new ClickEvent(Timestamp.FromSeconds(0.0), new Vec2(0, 0), MouseButtons.Left, true);
        double prev = double.MaxValue;
        for (var ms = 0.0; ms <= 600; ms += 30)
        {
            var s = ClickEffectModel.StateFor(c, Timestamp.FromMilliseconds(ms));
            Assert.NotNull(s);
            Assert.True(s!.RingOpacity <= prev + 1e-6, $"opacity increased at t={ms}ms");
            prev = s.RingOpacity;
        }
    }
}
