using Lumencast.Core.Input;
using Lumencast.Core.Time;
using Lumencast.SceneAnalysis;
using Xunit;

namespace Lumencast.SceneAnalysis.Tests;

public class KeystrokeBucketerTests
{
    private static KeyEvent K(double t, string text, KeyModifiers mods = KeyModifiers.None) =>
        new(Timestamp.FromSeconds(t), 0, mods, true, text);

    [Fact]
    public void ConsecutiveCharsCollapse()
    {
        var downs = new[] { K(0.0, "h"), K(0.1, "i") };
        var chips = KeystrokeBucketer.Bucket(downs);
        Assert.Single(chips);
        Assert.Equal("hi", chips[0].Display);
    }

    [Fact]
    public void ShortcutBreaksBurst()
    {
        var downs = new[]
        {
            K(0.0, "h"),
            K(0.1, "Ctrl+S", KeyModifiers.Ctrl),
            K(0.2, "i"),
        };
        var chips = KeystrokeBucketer.Bucket(downs);
        Assert.Equal(3, chips.Count);
    }

    [Fact]
    public void LongGapBreaksBurst()
    {
        var downs = new[] { K(0.0, "h"), K(1.0, "i") };
        var chips = KeystrokeBucketer.Bucket(downs, groupingWindowMs: 250);
        Assert.Equal(2, chips.Count);
    }
}
