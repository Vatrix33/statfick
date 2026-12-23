namespace Statventure.Game.Data.Battles;

/// <summary>
/// Who comes next (GM5 step A3; the old <c>CombatRules.nextTurn</c>, combat-engine.js 53–65): every fighter's meter rises
/// with its Speed, and the first to reach 1000 has the turn.
/// </summary>
public static class TurnMeter
{
    /// <summary>A full meter: a turn.</summary>
    public const double Full = 1000;

    /// <summary>The most a meter can be pushed to: a push never gives a turn by itself.</summary>
    public const double Pushed = 999;

    const double Slight = 1e-7;

    /// <summary>
    /// The index of the one whose turn is next, or −1 when nobody's meter rises. All meters rise by the time that takes and
    /// the winner's falls by a full one; of two as quick the first in the list goes first.
    /// </summary>
    public static int Next(Span<double> meters, ReadOnlySpan<double> speeds)
    {
        var next = -1;
        var shortest = double.PositiveInfinity;
        for (var i = 0; i < meters.Length; i++)
        {
            var speed = Speed(speeds[i]);
            var wait = meters[i] >= Full - Slight ? 0 : speed > 0 ? (Full - meters[i]) / speed : double.PositiveInfinity;
            if (wait < shortest - Slight)
                (next, shortest) = (i, wait);
        }
        if (next < 0)
            return -1;
        for (var i = 0; i < meters.Length; i++)
            meters[i] += Speed(speeds[i]) * shortest;
        meters[next] = Math.Max(0, meters[next] - Full);
        return next;
    }

    static double Speed(double value) => Math.Max(0, Actors.JsNumbers.OrZero(value));
}
