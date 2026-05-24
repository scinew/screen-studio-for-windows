using System;

namespace Glimmer.Core.Math;

/// <summary>
/// One-Euro filter (Casiez, Roussel, Vogel — CHI 2012). A low-pass filter with
/// an adaptive cutoff frequency: lower when the signal moves slowly (better
/// jitter removal) and higher when it moves fast (lower latency).
///
/// Parameter intuition:
///   minCutoff — the noise floor; raise to remove more jitter at the cost of latency
///   beta      — the responsiveness; raise to track fast motion more tightly
///   dCutoff   — the cutoff applied to the velocity signal itself
///
/// Defaults are tuned for desktop mouse paths sampled at ~120 Hz.
/// </summary>
public sealed class OneEuroFilter
{
    private readonly LowPass _xFilter = new();
    private readonly LowPass _dxFilter = new();

    public double MinCutoff { get; set; }
    public double Beta { get; set; }
    public double DCutoff { get; set; }

    private double _lastTime = double.NaN;

    public OneEuroFilter(double minCutoff = 1.0, double beta = 0.007, double dCutoff = 1.0)
    {
        if (minCutoff <= 0) throw new ArgumentOutOfRangeException(nameof(minCutoff));
        if (beta < 0) throw new ArgumentOutOfRangeException(nameof(beta));
        if (dCutoff <= 0) throw new ArgumentOutOfRangeException(nameof(dCutoff));
        MinCutoff = minCutoff;
        Beta = beta;
        DCutoff = dCutoff;
    }

    public void Reset()
    {
        _xFilter.Reset();
        _dxFilter.Reset();
        _lastTime = double.NaN;
    }

    /// <param name="x">Signal value.</param>
    /// <param name="timeSeconds">Monotonic timestamp in seconds.</param>
    public double Filter(double x, double timeSeconds)
    {
        if (double.IsNaN(_lastTime))
        {
            _lastTime = timeSeconds;
            return _xFilter.FilterFirst(x);
        }

        var dt = timeSeconds - _lastTime;
        _lastTime = timeSeconds;
        if (dt <= 0)
        {
            // Out-of-order or duplicate timestamp: return last filtered value.
            return _xFilter.Last;
        }

        var dx = (x - _xFilter.Last) / dt;
        var edx = _dxFilter.Filter(dx, Alpha(DCutoff, dt));
        var cutoff = MinCutoff + Beta * System.Math.Abs(edx);
        return _xFilter.Filter(x, Alpha(cutoff, dt));
    }

    private static double Alpha(double cutoff, double dt)
    {
        var tau = 1.0 / (2.0 * System.Math.PI * cutoff);
        return 1.0 / (1.0 + tau / dt);
    }

    private sealed class LowPass
    {
        private bool _initialized;
        public double Last { get; private set; }

        public double FilterFirst(double x)
        {
            Last = x;
            _initialized = true;
            return x;
        }

        public double Filter(double x, double alpha)
        {
            if (!_initialized)
            {
                return FilterFirst(x);
            }
            Last = alpha * x + (1 - alpha) * Last;
            return Last;
        }

        public void Reset()
        {
            _initialized = false;
            Last = 0;
        }
    }
}

/// <summary>2D companion: independent One-Euro per axis.</summary>
public sealed class OneEuroFilter2D
{
    private readonly OneEuroFilter _fx;
    private readonly OneEuroFilter _fy;

    public OneEuroFilter2D(double minCutoff = 1.0, double beta = 0.007, double dCutoff = 1.0)
    {
        _fx = new OneEuroFilter(minCutoff, beta, dCutoff);
        _fy = new OneEuroFilter(minCutoff, beta, dCutoff);
    }

    public double MinCutoff
    {
        get => _fx.MinCutoff;
        set { _fx.MinCutoff = value; _fy.MinCutoff = value; }
    }

    public double Beta
    {
        get => _fx.Beta;
        set { _fx.Beta = value; _fy.Beta = value; }
    }

    public Vec2 Filter(Vec2 p, double timeSeconds) =>
        new(_fx.Filter(p.X, timeSeconds), _fy.Filter(p.Y, timeSeconds));

    public void Reset()
    {
        _fx.Reset();
        _fy.Reset();
    }
}
