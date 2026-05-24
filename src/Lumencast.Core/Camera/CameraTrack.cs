using Lumencast.Core.Animation;
using Lumencast.Core.Geometry;
using Lumencast.Core.Time;

namespace Lumencast.Core.Camera;

/// <summary>
/// Immutable sorted list of camera keyframes plus an evaluator. Used by both the live preview
/// renderer and the export pipeline — they share this single source of truth so what you see
/// is always what gets encoded.
/// </summary>
public sealed class CameraTrack
{
    private readonly CameraKeyframe[] _keys;

    public CameraTrack(IEnumerable<CameraKeyframe> keys)
    {
        _keys = keys.OrderBy(k => k.T.Microseconds).ToArray();
    }

    public IReadOnlyList<CameraKeyframe> Keyframes => _keys;

    public static readonly CameraTrack Empty = new(Array.Empty<CameraKeyframe>());

    /// <summary>
    /// Evaluate the camera at time t. Before the first keyframe and after the last, the camera
    /// holds the boundary keyframe (no extrapolation). With zero keyframes returns identity.
    /// </summary>
    public CameraTransform Evaluate(Timestamp t)
    {
        if (_keys.Length == 0) return CameraTransform.Identity;
        if (t <= _keys[0].T) return new CameraTransform(_keys[0].Center, _keys[0].Scale);
        if (t >= _keys[^1].T) return new CameraTransform(_keys[^1].Center, _keys[^1].Scale);

        var (a, b) = FindBracket(t);
        var dur = (b.T - a.T).Seconds;
        if (dur <= 0) return new CameraTransform(b.Center, b.Scale);

        var u = ((t - a.T).Seconds) / dur;
        var e = Easing.Evaluate(b.Easing, u);
        var center = Vec2.Lerp(a.Center, b.Center, e);
        var scale = a.Scale + (b.Scale - a.Scale) * e;
        return new CameraTransform(center, scale);
    }

    private (CameraKeyframe a, CameraKeyframe b) FindBracket(Timestamp t)
    {
        // Binary search; _keys is non-empty here and t is strictly between endpoints.
        int lo = 0, hi = _keys.Length - 1;
        while (hi - lo > 1)
        {
            var mid = (lo + hi) >> 1;
            if (_keys[mid].T <= t) lo = mid;
            else hi = mid;
        }
        return (_keys[lo], _keys[hi]);
    }
}
