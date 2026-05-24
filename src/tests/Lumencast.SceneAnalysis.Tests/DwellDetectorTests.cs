using Lumencast.Core.Geometry;
using Lumencast.Core.Input;
using Lumencast.Core.Time;
using Lumencast.SceneAnalysis;
using Xunit;

namespace Lumencast.SceneAnalysis.Tests;

public class DwellDetectorTests
{
    private static CursorSample S(double t, double x, double y) =>
        new(Timestamp.FromSeconds(t), new Vec2(x, y), MouseButtons.None, 0, true);

    [Fact]
    public void DetectsSingleDwell()
    {
        var samples = new List<CursorSample>();
        for (var i = 0; i < 30; i++) samples.Add(S(i * 0.05, 100 + i * 0.2, 100));
        var dwells = DwellDetector.Detect(samples, dwellRadiusPx: 10, minDwellSeconds: 0.5);
        Assert.NotEmpty(dwells);
        Assert.InRange(dwells[0].Position.X, 99, 110);
    }

    [Fact]
    public void IgnoresFastMotion()
    {
        var samples = new List<CursorSample>();
        for (var i = 0; i < 30; i++) samples.Add(S(i * 0.05, i * 50, 100));
        var dwells = DwellDetector.Detect(samples, dwellRadiusPx: 10, minDwellSeconds: 0.5);
        Assert.Empty(dwells);
    }

    [Fact]
    public void IgnoresTooShortDwell()
    {
        var samples = new List<CursorSample>
        {
            S(0.0, 100, 100), S(0.05, 100, 100), S(0.10, 100, 100), S(0.15, 500, 500),
        };
        var dwells = DwellDetector.Detect(samples, dwellRadiusPx: 10, minDwellSeconds: 0.5);
        Assert.Empty(dwells);
    }
}
