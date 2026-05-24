using Lumencast.Core.Input;
using Lumencast.Core.Time;

namespace Lumencast.SceneAnalysis;

public readonly record struct KeystrokeChip(
    Timestamp StartT,
    Timestamp EndT,
    string Display);

/// <summary>
/// Groups raw key-down events into display chips for the on-screen keyboard overlay. A burst of
/// printable characters within <paramref name="groupingWindowMs"/> of each other collapses into one
/// chip; any modifier-led shortcut (Ctrl/Alt/Win) always renders as its own chip.
/// </summary>
public static class KeystrokeBucketer
{
    public static IReadOnlyList<KeystrokeChip> Bucket(
        IReadOnlyList<KeyEvent> downs,
        double groupingWindowMs = 250,
        double chipHoldMs = 1600)
    {
        var chips = new List<KeystrokeChip>();
        if (downs.Count == 0) return chips;

        var burstStart = downs[0].T;
        var burstEnd = downs[0].T;
        var burstText = downs[0].DisplayText ?? "";
        var burstIsShortcut = (downs[0].Modifiers & ~KeyModifiers.Shift) != 0;

        void Flush()
        {
            if (burstText.Length == 0) return;
            chips.Add(new KeystrokeChip(burstStart, burstEnd + Timestamp.FromMilliseconds(chipHoldMs), burstText));
        }

        for (int i = 1; i < downs.Count; i++)
        {
            var k = downs[i];
            var isShortcut = (k.Modifiers & ~KeyModifiers.Shift) != 0;
            var gap = (k.T - burstEnd).Milliseconds;
            if (burstIsShortcut || isShortcut || gap > groupingWindowMs)
            {
                Flush();
                burstStart = k.T;
                burstText = k.DisplayText ?? "";
                burstIsShortcut = isShortcut;
            }
            else
            {
                burstText += k.DisplayText ?? "";
            }
            burstEnd = k.T;
        }
        Flush();

        return chips;
    }
}
