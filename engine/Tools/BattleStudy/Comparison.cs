namespace Statventure.Tools.BattleStudy;

/// <summary>A mean with one standard error of it.</summary>
readonly record struct Measured(double Mean, double Error)
{
    public static Measured Of(IReadOnlyCollection<double> values)
    {
        var mean = values.Average();
        return new(mean, values.Count < 2 ? 0 : Math.Sqrt(values.Sum(value => (value - mean) * (value - mean)) / (values.Count - 1) / values.Count));
    }
}

/// <summary>
/// What something is worth: the same fights (the same party, enemies and draws) played with it and without it, compared one by one, so that
/// what a fight owes to luck falls out. In percentage points, for the party.
/// </summary>
/// <param name="Odds">Of the fights won.</param>
/// <param name="Hp">Of <see cref="Outcome.Margin"/>.</param>
/// <param name="Length">Of the turns taken, in percent of those without it.</param>
/// <param name="WonBefore">The fights won without it, in percent.</param>
/// <param name="Same">How many of the fights went just as without it.</param>
sealed record Comparison(int Fights, Measured Odds, Measured Hp, double Length, double WonBefore, int Same)
{
    public static Comparison Of(IReadOnlyList<Outcome> with, IReadOnlyList<Outcome> without)
    {
        var pairs = with.Zip(without).ToList();
        return new(pairs.Count, Measured.Of([.. pairs.Select(pair => 100 * (pair.First.Win - pair.Second.Win))]), Measured.Of([.. pairs.Select(pair => 100 * (pair.First.Margin - pair.Second.Margin))]),
            100.0 * pairs.Sum(pair => pair.First.Turns - pair.Second.Turns) / without.Sum(one => one.Turns), 100 * without.Average(one => one.Win), pairs.Count(pair => pair.First == pair.Second));
    }
}

/// <summary>Which cases tell anything: those that can go either way. Most always end the same way, whatever is changed.</summary>
static class EvenFights
{
    /// <summary>How often each candidate is played to find them.</summary>
    public const int Tries = 5;

    /// <summary>Of each party and level the <paramref name="most"/> nearest to even, less those that aren't open at all.</summary>
    public static IReadOnlyList<StudyCase> Of(IReadOnlyList<(StudyCase Case, IReadOnlyList<Outcome> Played)> candidates, int most) =>
        [.. candidates.GroupBy(one => (one.Case.Party, one.Case.Level)).SelectMany(group => group.Select(one => (one.Case, Won: one.Played.Average(played => played.Win), Margin: Math.Abs(one.Played.Average(played => played.Margin))))
            .OrderBy(one => Math.Abs(one.Won - 0.5) + one.Margin).ThenBy(one => one.Case.Index).Take(most).Where(one => one.Won is > 0.15 and < 0.85 || one.Margin < 0.35).Select(one => one.Case)).OrderBy(one => one.Index)];
}
