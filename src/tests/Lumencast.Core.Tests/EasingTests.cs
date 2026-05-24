using Lumencast.Core.Animation;
using Xunit;

namespace Lumencast.Core.Tests;

public class EasingTests
{
    [Theory]
    [InlineData(EasingKind.Linear)]
    [InlineData(EasingKind.EaseInQuad)]
    [InlineData(EasingKind.EaseOutQuad)]
    [InlineData(EasingKind.EaseInOutCubic)]
    [InlineData(EasingKind.EaseOutQuint)]
    [InlineData(EasingKind.Smoothstep)]
    [InlineData(EasingKind.Smootherstep)]
    public void EndpointsAreExact(EasingKind kind)
    {
        Assert.Equal(0.0, Easing.Evaluate(kind, 0.0));
        Assert.Equal(1.0, Easing.Evaluate(kind, 1.0));
    }

    [Theory]
    [InlineData(EasingKind.Linear)]
    [InlineData(EasingKind.EaseInQuad)]
    [InlineData(EasingKind.EaseOutQuad)]
    [InlineData(EasingKind.EaseInOutCubic)]
    [InlineData(EasingKind.Smoothstep)]
    [InlineData(EasingKind.Smootherstep)]
    public void MonotonicallyIncreasing(EasingKind kind)
    {
        double prev = -1;
        for (var i = 0; i <= 100; i++)
        {
            var v = Easing.Evaluate(kind, i / 100.0);
            Assert.True(v >= prev - 1e-9, $"{kind} non-monotonic at t={i / 100.0}: {v} < {prev}");
            prev = v;
        }
    }

    [Fact]
    public void OutOfRangeClamps()
    {
        Assert.Equal(0.0, Easing.Evaluate(EasingKind.EaseInOutCubic, -1));
        Assert.Equal(1.0, Easing.Evaluate(EasingKind.EaseInOutCubic, 2));
    }

    [Fact]
    public void ForVelocitiesPicksCorrectCurve()
    {
        Assert.Equal(EasingKind.EaseInOutCubic, Easing.ForVelocities(2000, 2000, fastThreshold: 1500));
        Assert.Equal(EasingKind.EaseOutCubic, Easing.ForVelocities(2000, 100, fastThreshold: 1500));
        Assert.Equal(EasingKind.EaseInCubic, Easing.ForVelocities(100, 2000, fastThreshold: 1500));
        Assert.Equal(EasingKind.Smootherstep, Easing.ForVelocities(100, 100, fastThreshold: 1500));
    }
}
