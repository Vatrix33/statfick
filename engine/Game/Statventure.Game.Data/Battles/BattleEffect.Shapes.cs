using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

// Fear, what keeps a hold off for a while, a changed side and another shape (GM7 step A13; Docs/Game/Magic.md, "Effects"; Battle.Holds.cs and Battle.Shapes.cs make them and say what each does).
public abstract partial record BattleEffect
{
    /// <summary>It can't attack or cast (Dread Gaze). It keeps its turn: it may defend, use an item or a skill. No stun, so nothing that keeps stuns off keeps this off.</summary>
    [NotAPackKind] [Record("battle.effect.cowering", 1)]
    public sealed record Cowering : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>It can't be held in this way again yet (Turn to Stone; <see cref="SpellPart.Hold.RestTurns"/>).</summary>
    /// <param name="From">The way (<see cref="SpellPart.Hold.As"/>).</param>
    [NotAPackKind] [Record("battle.effect.rest", 1)]
    public sealed record Rest([property: Field(1)] string From) : BattleEffect
    {
        public override bool Harmful => false;
        internal override object Slot => (GetType(), From);
    }
}
