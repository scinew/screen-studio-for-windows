namespace Lumencast.Core.Time;

/// <summary>
/// Monotonic timestamp in microseconds, anchored to a session-relative origin (typically the
/// first frame of a recording). Microseconds are large enough to represent multi-hour sessions
/// without overflow and precise enough to round-trip 240Hz cursor sampling without aliasing.
/// </summary>
public readonly record struct Timestamp(long Microseconds) : IComparable<Timestamp>
{
    public static readonly Timestamp Zero = new(0);

    public double Seconds => Microseconds / 1_000_000.0;
    public double Milliseconds => Microseconds / 1_000.0;

    public static Timestamp FromSeconds(double s) => new((long)Math.Round(s * 1_000_000.0));
    public static Timestamp FromMilliseconds(double ms) => new((long)Math.Round(ms * 1_000.0));

    public static Timestamp operator +(Timestamp a, Timestamp b) => new(a.Microseconds + b.Microseconds);
    public static Timestamp operator -(Timestamp a, Timestamp b) => new(a.Microseconds - b.Microseconds);
    public static bool operator <(Timestamp a, Timestamp b) => a.Microseconds < b.Microseconds;
    public static bool operator >(Timestamp a, Timestamp b) => a.Microseconds > b.Microseconds;
    public static bool operator <=(Timestamp a, Timestamp b) => a.Microseconds <= b.Microseconds;
    public static bool operator >=(Timestamp a, Timestamp b) => a.Microseconds >= b.Microseconds;

    public int CompareTo(Timestamp other) => Microseconds.CompareTo(other.Microseconds);
}
