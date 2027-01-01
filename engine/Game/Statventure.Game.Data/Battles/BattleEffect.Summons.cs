using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

// What only one that a spell called bears (GM7 step A14; Docs/Game/Magic.md, "Summons"; Battle.Summons.cs asks for it).
public abstract partial record BattleEffect
{
    /// <summary>
    /// What its bearer holds for others as long as it stands (<see cref="SpellPart.Summon.While"/>). It lies on nobody but the bearer: whoever it is for has it when it is
    /// asked for, and has it no more the moment the bearer falls.
    /// </summary>
    /// <param name="Part">An effect that lasts, or what happens as a moment comes for one of them.</param>
    /// <param name="Cast">The numbers of the spell that called the bearer.</param>
    [NotAPackKind] [Record("battle.effect.stands", 1)]
    public sealed record Stands([property: Field(1)] SpellPart Part, [property: Field(2)] CastNumbers Cast) : BattleEffect
    {
        public override bool Harmful => false;
        internal override object Slot => (GetType(), Cast.Place);
    }

    /// <summary>So much more power for each hit and each healing of its bearer's own (<see cref="SpellPart.Summon.HitsOfPower"/>), whatever share of its weapon a strike has.</summary>
    [NotAPackKind] [Record("battle.effect.each-hit-flat", 1)]
    public sealed record EachHitFlat([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }
}
