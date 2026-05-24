namespace Lumencast.Core.Time;

/// <summary>
/// Abstracts the source of time so the recording pipeline and analysis are testable.
/// Implementations must be monotonic, never going backwards.
/// </summary>
public interface IClock
{
    Timestamp Now { get; }
}

public sealed class StopwatchClock : IClock
{
    private readonly System.Diagnostics.Stopwatch _sw = System.Diagnostics.Stopwatch.StartNew();
    public Timestamp Now => new(_sw.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency);
}

public sealed class ManualClock : IClock
{
    private long _us;

    public Timestamp Now => new(_us);

    public void Set(Timestamp t) => _us = t.Microseconds;

    public void Advance(Timestamp delta)
    {
        if (delta.Microseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "ManualClock cannot move backwards.");
        }
        _us += delta.Microseconds;
    }
}
