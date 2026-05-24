using Lumencast.Core.Geometry;

namespace Lumencast.Core.Filters;

public sealed class OneEuroFilter2D
{
    private readonly OneEuroFilter _x;
    private readonly OneEuroFilter _y;

    public OneEuroFilter2D(double minCutoff = 1.0, double beta = 0.007, double dCutoff = 1.0)
    {
        _x = new OneEuroFilter(minCutoff, beta, dCutoff);
        _y = new OneEuroFilter(minCutoff, beta, dCutoff);
    }

    public void Reset()
    {
        _x.Reset();
        _y.Reset();
    }

    public Vec2 Filter(Vec2 p, double tSeconds) => new(_x.Filter(p.X, tSeconds), _y.Filter(p.Y, tSeconds));
}
