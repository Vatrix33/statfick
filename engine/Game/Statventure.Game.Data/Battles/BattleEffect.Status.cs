namespace Statventure.Game.Data.Battles;

// The elements' statuses as what lasts on a fighter (GM5 step A6; Battle.Statuses.cs makes and reads them).
public abstract partial record BattleEffect
{
    /// <summary>
    /// One of the statuses (<see cref="BattleStatus"/>) with its stacks: one effect whatever it does, so a cure takes it away as
    /// one and it is shown as one. What it changes in the bearer's numbers is in <see cref="Parts"/>, which every rule reads as
    /// if they were on the bearer themselves. Made anew whenever something of it changes.
    /// </summary>
    public sealed record Status : BattleEffect
    {
        internal Status(string id, BattleStatus kind, int stacks, double strength, double amount, IReadOnlyList<BattleEffect> parts) =>
            (Id, Kind, Stacks, Strength, Amount, Parts) = (id, kind, stacks, strength, amount, parts);

        /// <summary>The status's id (<c>burning</c>).</summary>
        public string Id { get; }

        public BattleStatus Kind { get; }

        public int Stacks { get; }

        /// <summary>The factor on its record's numbers: 1, more by a spell's Effect strength (SP14).</summary>
        public double Strength { get; }

        /// <summary>The HP it takes or gives at each of the bearer's turns' starts, if the spell handed that in (<see cref="BattleStatus.EachTurn"/>).</summary>
        public double Amount { get; }

        /// <summary>What it changes, all its stacks together.</summary>
        public IReadOnlyList<BattleEffect> Parts { get; }

        public override bool Harmful => !Kind.Helps;

        /// <summary>Whether it takes or gives HP as each of the bearer's turns starts.</summary>
        internal bool ActsEachTurn => Kind.EachTurn != BattleStatus.Nothing || Kind.MaxHpLossPercent > 0;
    }

    /// <summary>Some statuses, by id, can't be put on it (a Frozen one, thawed; a ward of a spell's).</summary>
    public sealed record StatusWard(IReadOnlyList<string> Statuses) : BattleEffect
    {
        public override bool Harmful => false;

        /// <summary>A turn its bearer loses doesn't count for its time: a respite's, which would else be over before the bearer could act.</summary>
        public bool LostTurnsDontCount { get; init; }
    }

    /// <summary>What it does of one kind: itself if it is one, a status's parts that are.</summary>
    internal IEnumerable<T> Of<T>() where T : BattleEffect => this is Status status ? status.Parts.OfType<T>() : this is T one ? [one] : [];
}
