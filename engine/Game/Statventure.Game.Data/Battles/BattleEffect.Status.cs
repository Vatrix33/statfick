using Statventure.Records;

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

        /// <summary>How many turns it was put on for, with those a spell added since: what it starts again with (Searing Ray). What it has left is <see cref="TimedEffect.Ends"/>'s.</summary>
        public int Turns { get; init; }

        /// <summary>A spell has made it stronger already: no second one does (Hemorrhage Halo, GM7-83).</summary>
        public bool Strengthened { get; init; }

        /// <summary>What it changes, all its stacks together.</summary>
        public IReadOnlyList<BattleEffect> Parts { get; }

        public override bool Harmful => !Kind.Helps;

        /// <summary>Whether it takes or gives HP as each of the bearer's turns starts.</summary>
        internal bool ActsEachTurn => Kind.EachTurn != BattleStatus.Nothing || Kind.MaxHpLossPercent > 0;
    }

    /// <summary>
    /// A <see cref="Status"/> as a saved battle keeps it: what the battle made of it, without the numbers of its kind, which are the
    /// data's and are asked again as the battle is opened (<see cref="Battle.Open"/>). Never on a fighter.
    /// </summary>
    [NotAPackKind] [Record("battle.effect.status", 1)]
    public sealed record SavedStatus([property: Field(1)] string Id, [property: Field(2)] int Stacks, [property: Field(3)] double Strength, [property: Field(4)] double Amount) : BattleEffect
    {
        /// <summary><see cref="Status.Turns"/>.</summary>
        [Field(5)] public int Turns { get; init; }

        /// <summary><see cref="Status.Strengthened"/>.</summary>
        [Field(6)] public bool Strengthened { get; init; }

        public override bool Harmful => throw new InvalidOperationException($"the status {Id} is only in a saved battle's record");
    }

    /// <summary>Some statuses, by id, can't be put on it (a Frozen one, thawed; a ward of a spell's).</summary>
    [NotAPackKind] [Record("battle.effect.status-ward", 1)]
    public sealed record StatusWard([property: Field(1)] IReadOnlyList<string> Statuses) : BattleEffect
    {
        public override bool Harmful => false;

        /// <summary>A turn its bearer loses doesn't count for its time: a respite's, which would else be over before the bearer could act.</summary>
        [Field(2)] public bool LostTurnsDontCount { get; init; }
    }

    /// <summary>What it does of one kind: itself if it is one, a status's parts that are.</summary>
    internal IEnumerable<T> Of<T>() where T : BattleEffect => this is Status status ? status.Parts.OfType<T>() : this is T one ? [one] : [];
}
