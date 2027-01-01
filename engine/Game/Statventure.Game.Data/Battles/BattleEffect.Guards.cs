using Statventure.Records;

namespace Statventure.Game.Data.Battles;

// The guards and wards spells leave on somebody (GM7 step A11; Battle.SpellGuards.cs makes them and says what each does).
public abstract partial record BattleEffect
{
    /// <summary>The next enemy spell that is for its bearer does nothing to it and uses this up (Spellstop).</summary>
    /// <param name="ReflectPercent">It comes back on its caster with this share of its power (Arcane Reversal); 0: it is gone.</param>
    /// <param name="ManaPercent">The bearer gains this share of the Mana it costs.</param>
    [NotAPackKind] [Record("battle.effect.spell-guard", 1)]
    public sealed record SpellGuard([property: Field(1)] double ReflectPercent, [property: Field(2)] double ManaPercent) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>The next enemy hit that would take more than this share of its bearer's maximum HP does no damage and uses this up (Aegis of Faith).</summary>
    [NotAPackKind] [Record("battle.effect.hit-guard", 1)]
    public sealed record HitGuard([property: Field(1)] double OverMaxHpPercent) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>The next harmful effect that would take hold on its bearer is gone at once and uses this up (Tide Ward).</summary>
    [NotAPackKind] [Record("battle.effect.debuff-guard", 1)]
    public sealed record DebuffGuard : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Damage that would defeat its bearer leaves it at 1 HP, heals it by an amount and uses this up (Dawn Shelter).</summary>
    [NotAPackKind] [Record("battle.effect.death-guard", 1)]
    public sealed record DeathGuard([property: Field(1)] double Healing) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>An attack or a spell aimed at its bearer alone strikes an image instead with a chance (Ice Mirror).</summary>
    /// <param name="Left">How many attacks and spells they still stand for, whichever those strike.</param>
    [NotAPackKind] [Record("battle.effect.images", 1)]
    public sealed record Images([property: Field(1)] double CatchPercent, [property: Field(2)] int Left) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Enemy spells at its bearer's side strike its bearer alone (Lightning Rod).</summary>
    /// <param name="Elements">Only spells of these; none: every spell.</param>
    /// <param name="Percent">Added to the damage they do to it (below 0: less).</param>
    /// <param name="ManaPercent">Its bearer regains Mana, this share of the damage.</param>
    [NotAPackKind] [Record("battle.effect.draw-spells", 1)]
    public sealed record DrawSpells([property: Field(1)] IReadOnlyList<string>? Elements, [property: Field(2)] double Percent, [property: Field(3)] double ManaPercent) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>A share of the damage its bearer takes goes to others as well, or to somebody instead.</summary>
    /// <param name="Onto">The id of the one it goes to (Blood Link, Sanguine Bond); none: every other one of its bearer's side (Sunfire Brand).</param>
    /// <param name="Percent">The share.</param>
    /// <param name="Elements">Only damage of these; none: every damage.</param>
    /// <param name="Moves">The bearer doesn't take that share itself.</param>
    [NotAPackKind] [Record("battle.effect.link", 1)]
    public sealed record Link([property: Field(1)] string? Onto, [property: Field(2)] double Percent, [property: Field(3)] IReadOnlyList<string>? Elements, [property: Field(4)] bool Moves) : BattleEffect
    {
        /// <summary>Of the others only those that bear the same link (Superconductor).</summary>
        [Field(5)] public bool Linked { get; init; }

        /// <summary>One that brings its own side damage. One onto an enemy, or onto who offered themselves, helps.</summary>
        public override bool Harmful => Onto is null || Statventure.Game.Data.Mutant.Is(127);

        internal override object Slot => Statventure.Game.Data.Mutant.Is(128) ? GetType() : (GetType(), Onto);
    }
}
