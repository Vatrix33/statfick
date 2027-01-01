namespace Statventure.Game.Data.Battles;

// Trying things on copies (GM5 step A10, GM5-P6): what the minds judge by. Nothing here draws, and nothing reaches the battle
// it is asked of. The rules are the real ones, so what a mind expects of a blow, a potion or a poison is what comes (fault 24).
public sealed partial class Battle
{
    /// <summary>One way an action can go: how likely, 0 to 1, and the battle after it.</summary>
    internal readonly record struct Way(double Chance, Battle After);

    /// <summary>
    /// Every way an action on this battle can go, each on a copy of its own: at every draw all it can bring is followed, until a
    /// way is so unlikely (<see cref="Fork.Least"/>) that only the likelier is. Their chances make 1 together.
    /// </summary>
    internal IEnumerable<Way> WaysOf(Action<Battle> action)
    {
        var open = new Stack<int[]>([[]]);
        while (open.TryPop(out var turns))
        {
            var fork = new Fork(turns, open);
            var copy = new Battle(this) { _ways = fork };
            action(copy);
            copy._ways = null;
            yield return new(fork.Chance, copy);
        }
    }

    // The numbers of those asked about already, on a copy only to be looked at (Still); else none.
    Dictionary<Fighter, FighterValues>? _seen;

    /// <summary>
    /// A copy only to be looked at: nothing may be done to it once it was asked something, for each fighter's numbers are worked
    /// out once. A judgement asks for them some hundred times.
    /// </summary>
    internal Battle Still() => new(this) { _seen = [] };

    FighterValues? Seen(Fighter fighter)
    {
        if (_seen is null)
            return null;
        if (!_seen.TryGetValue(fighter, out var known))
            _seen[fighter] = known = WorkOut(fighter);
        return known;
    }

    // Which of so many a draw picks, from 0; the first where only what is sure is looked at.
    internal int Index(int count) => _ways?.Pick(count) ?? (_foretelling ? 0 : (int)(_random() * count));

    // A draw for how much of something there is, 0 to 1: the middle where every way is tried or nothing is drawn.
    double Draw() => _ways is null && !_foretelling ? _random() : 0.5;

    /// <summary>One way through an action's draws: the turns taken so far are given, at every later draw the likeliest is taken and the others are left open.</summary>
    /// <param name="given">Which of a draw's results it takes, for its first draws.</param>
    /// <param name="open">Where the ways not taken go.</param>
    sealed class Fork(int[] given, Stack<int[]> open)
    {
        /// <summary>A way less likely than this doesn't part any more.</summary>
        internal const double Least = 1 / 64.0;

        readonly List<int> _taken = [];

        /// <summary>How likely this way is, 0 to 1.</summary>
        public double Chance { get; private set; } = 1;

        /// <summary>Whether something comes that does so with a chance of 0 to 1.</summary>
        public bool Comes(double chance) => chance > 0 && (chance >= 1 || Take([chance, 1 - chance]) == 0);

        /// <summary>One of so many, each as likely.</summary>
        public int Pick(int count) => Take([.. Enumerable.Repeat(1.0 / count, count)]);

        int Take(double[] chances)
        {
            var taken = Array.IndexOf(chances, chances.Max());
            if (Chance < Least)
                return taken;
            if (_taken.Count < given.Length)
                taken = given[_taken.Count];
            else
                for (var other = 0; other < chances.Length; other++)
                    if (other != taken)
                        open.Push([.. _taken, other]);
            _taken.Add(taken);
            Chance *= chances[taken];
            return taken;
        }
    }

    /// <summary>A copy in which it is <paramref name="fighter"/>'s turn, with so many Action Points.</summary>
    internal Battle InTurnOf(Fighter fighter, double actionPoints)
    {
        var copy = new Battle(this) { _current = fighter.Id, ActionPoints = actionPoints };
        copy._reactions.Clear();
        return copy;
    }

    /// <summary>A copy to look ahead on, where no chance comes true (<see cref="Forecast"/>).</summary>
    internal Battle Ahead() => new(this) { _foretelling = true };

    /// <summary>
    /// A fighter's next turn starts, with all that does: on a copy to look ahead on. Gives the Action Points it has then, none if it
    /// can't act.
    /// </summary>
    internal double? NextTurnOf(Fighter fighter) => Begin(fighter) == true ? ActionPoints : null;

    /// <summary>What of an amount of damage a fighter's barriers soak up; it is gone from them.</summary>
    internal double SoakedBy(Fighter fighter, double amount) => fighter.BarrierTotal > 0 ? Absorb(fighter, amount, []) : 0;

    /// <summary>The HP somebody has after damage that was more than all of theirs, if something saves them (<see cref="SaviourOf"/>); none: they fall.</summary>
    internal double? SavedBy(Fighter fighter) => SaviourOf(fighter, hostile: true)?.Hp;
}
