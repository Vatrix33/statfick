using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// A spell's numbers as it was cast, for what it leaves waiting on somebody (GM7 step A10): what that does later goes by them, whatever has become of its
/// caster since.
/// </summary>
/// <param name="Element">The spell's element.</param>
/// <param name="Power">Its power ([X]).</param>
/// <param name="Mana">The Mana it cost.</param>
/// <param name="Place">Which of the spell's parts that wait it is, from 0: several of one spell lie side by side.</param>
[NotAPackKind]
[Record("battle.cast", 1)]
public sealed record CastNumbers([property: Field(1)] string Element, [property: Field(2)] double Power, [property: Field(3)] int Mana, [property: Field(4)] int Place)
{
    /// <summary>The points of resistance the damage of a charged weapon passes by (<see cref="SpellNumbers.ChargePenetration"/>).</summary>
    [Field(5)] public double Penetration { get; init; }
}

// What spells put on somebody that waits for something (GM7 step A10; Docs/Game/Magic.md, "Effects"; Battle.SpellCharges.cs asks for it): a spell's own part, its
// numbers raised by the ranks bought for it, with those of the cast.
public abstract partial record BattleEffect
{
    /// <summary>A part of a spell that waits on its bearer for a moment (<see cref="SpellPart.Trigger"/>) and does its parts then.</summary>
    /// <param name="Part">What it waits for, and what happens then.</param>
    /// <param name="Cast">The numbers of the spell that left it.</param>
    [NotAPackKind] [Record("battle.effect.trigger", 1)]
    public sealed record Trigger([property: Field(1)] SpellPart.Trigger Part, [property: Field(2)] CastNumbers Cast) : BattleEffect
    {
        /// <summary>How often it still happens; none: every time.</summary>
        [Field(3)] public int? Left { get; init; }

        /// <summary>The number of the bearer's own turn in which it happened last, and how often in that one (<see cref="SpellPart.Trigger.UsesEachTurn"/>).</summary>
        [Field(4)] public int LastIn { get; init; }
        [Field(5)] public int TimesThen { get; init; }

        /// <summary>It lies on an enemy of whoever cast it: a harm, and what it takes is a toll (GM7-P9).</summary>
        [Field(6)] public bool Harms { get; init; }

        public override bool Harmful => Harms;
        internal override object Slot => (GetType(), Cast.Place);
    }

    /// <summary>A charge on its bearer's weapon (<see cref="SpellPart.Charge"/>): its attacks deal more.</summary>
    /// <param name="Part">What each attack does more.</param>
    /// <param name="Cast">The numbers of the spell that left it.</param>
    [NotAPackKind] [Record("battle.effect.charge", 1)]
    public sealed record Charge([property: Field(1)] SpellPart.Charge Part, [property: Field(2)] CastNumbers Cast) : BattleEffect
    {
        /// <summary>How many attacks that hit it still lasts; none: attacks don't end it.</summary>
        [Field(3)] public int? Left { get; init; }

        public override bool Harmful => false;
        internal override object Slot => (GetType(), Cast.Place);
    }

    /// <summary>What the next spell its bearer casts is more or less (<see cref="SpellPart.NextSpell"/>).</summary>
    /// <param name="Part">What it changes of that spell.</param>
    /// <param name="Place"><see cref="CastNumbers.Place"/>.</param>
    [NotAPackKind] [Record("battle.effect.next-spell", 1)]
    public sealed record NextSpell([property: Field(1)] SpellPart.NextSpell Part, [property: Field(2)] int Place) : BattleEffect
    {
        /// <summary>Only one that has nothing good (a weaker spell, a dearer one).</summary>
        public override bool Harmful => Part is { RepeatPercent: null, PowerPercent: null or <= 0, ManaPercent: null or >= 0 };
        internal override object Slot => (GetType(), Place);
    }
}
