using Lumencast.Core.Animation;
using Lumencast.Core.Geometry;
using Lumencast.Core.Time;

namespace Lumencast.Core.Camera;

/// <summary>
/// A single anchor on the virtual camera's track. Between two keyframes the camera interpolates
/// position and scale using the easing curve of the *second* keyframe — i.e. the easing describes
/// how the camera arrives at this keyframe from the previous one.
/// </summary>
public readonly record struct CameraKeyframe(
    Timestamp T,
    Vec2 Center,
    double Scale,
    EasingKind Easing,
    KeyframeSource Source);

public enum KeyframeSource
{
    Auto,
    Manual,
}

public readonly record struct CameraTransform(Vec2 Center, double Scale)
{
    public static readonly CameraTransform Identity = new(Vec2.Zero, 1.0);
}
