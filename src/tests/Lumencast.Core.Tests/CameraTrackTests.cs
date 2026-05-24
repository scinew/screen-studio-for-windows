using Lumencast.Core.Animation;
using Lumencast.Core.Camera;
using Lumencast.Core.Geometry;
using Lumencast.Core.Time;
using Xunit;

namespace Lumencast.Core.Tests;

public class CameraTrackTests
{
    [Fact]
    public void EmptyTrackReturnsIdentity()
    {
        var t = CameraTrack.Empty.Evaluate(Timestamp.FromSeconds(5));
        Assert.Equal(CameraTransform.Identity, t);
    }

    [Fact]
    public void HoldsBoundariesOutsideRange()
    {
        var keys = new[]
        {
            new CameraKeyframe(Timestamp.FromSeconds(1), new Vec2(0, 0), 1.0, EasingKind.Linear, KeyframeSource.Auto),
            new CameraKeyframe(Timestamp.FromSeconds(2), new Vec2(100, 0), 2.0, EasingKind.Linear, KeyframeSource.Auto),
        };
        var track = new CameraTrack(keys);
        Assert.Equal(new CameraTransform(new Vec2(0, 0), 1.0), track.Evaluate(Timestamp.FromSeconds(0.5)));
        Assert.Equal(new CameraTransform(new Vec2(100, 0), 2.0), track.Evaluate(Timestamp.FromSeconds(3.0)));
    }

    [Fact]
    public void LinearInterpolationHitsMidpoint()
    {
        var keys = new[]
        {
            new CameraKeyframe(Timestamp.FromSeconds(0), new Vec2(0, 0), 1.0, EasingKind.Linear, KeyframeSource.Auto),
            new CameraKeyframe(Timestamp.FromSeconds(1), new Vec2(100, 0), 2.0, EasingKind.Linear, KeyframeSource.Auto),
        };
        var track = new CameraTrack(keys);
        var mid = track.Evaluate(Timestamp.FromSeconds(0.5));
        Assert.InRange(mid.Center.X, 49.99, 50.01);
        Assert.InRange(mid.Scale, 1.49, 1.51);
    }
}
