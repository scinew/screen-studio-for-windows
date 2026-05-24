namespace Lumencast.Core.Filters;

/// <summary>
/// One-Euro filter (Casiez, Roussel, Vogel 2012). An adaptive low-pass: low cutoff frequency when
/// the signal is slow (heavy smoothing, useful for resting cursors), high cutoff when the signal
/// moves fast (low latency, useful for tracking). The defaults here are tuned for pointer-style
/// input at 100–250Hz.
/// </summary>
public sealed class OneEuroFilter
{
    private readonly double _minCutoff;
    private readonly double _beta;
    private readonly double _dCutoff;

    private double _xPrev;
    private double _dxPrev;
    private double _tPrevSeconds = double.NaN;
    private bool _hasPrev;

    public OneEuroFilter(double minCutoff = 1.0, double beta = 0.007, double dCutoff = 1.0)
    {
        if (minCutoff <= 0) throw new ArgumentOutOfRangeException(nameof(minCutoff));
        if (dCutoff <= 0) throw new ArgumentOutOfRangeException(nameof(dCutoff));
        _minCutoff = minCutoff;
        _beta = beta;
        _dCutoff = dCutoff;
    }

    public void Reset()
    {
        _hasPrev = false;
        _tPrevSeconds = double.NaN;
    }

    public double Filter(double value, double tSeconds)
    {
        if (!_hasPrev)
        {
            _xPrev = value;
            _dxPrev = 0;
            _tPrevSeconds = tSeconds;
            _hasPrev = true;
            return value;
        }

        var dt = tSeconds - _tPrevSeconds;
        if (dt <= 0)
        {
            // Out-of-order or duplicate timestamp — skip update but return last filtered value.
            return _xPrev;
        }

        var rate = 1.0 / dt;
        var dx = (value - _xPrev) * rate;
        var aD = Alpha(_dCutoff, rate);
        var dxHat = aD * dx + (1 - aD) * _dxPrev;

        var cutoff = _minCutoff + _beta * Math.Abs(dxHat);
        var aX = Alpha(cutoff, rate);
        var xHat = aX * value + (1 - aX) * _xPrev;

        _xPrev = xHat;
        _dxPrev = dxHat;
        _tPrevSeconds = tSeconds;
        return xHat;
    }

    private static double Alpha(double cutoff, double rate)
    {
        var tau = 1.0 / (2 * Math.PI * cutoff);
        var te = 1.0 / rate;
        return 1.0 / (1.0 + tau / te);
    }
}
