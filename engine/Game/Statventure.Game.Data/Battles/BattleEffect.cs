using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// What a lasting effect does to the fighter who bears it (GM5 step A3; Docs/Game/Combat.md, "How it works", step A3): the
/// battle's own list, not a record. The data's effects (a potion's, a spell's, an artifact's) are turned into these where they
/// are applied, so the rules know one kind for everything that slows, burns or heals.
/// </summary>
public abstract partial record BattleEffect
{
    BattleEffect()
    {
    }

    /// <summary>
    /// Whether it harms its bearer: the one answer for who is immune to it and what a cure takes away (GM5-6; the old game
    /// had two lists, and they differed).
    /// </summary>
    public abstract bool Harmful { get; }

    /// <summary>What tells two effects of one source apart (its kind and target): the same again replaces the one before.</summary>
    internal virtual object Slot => GetType();

    /// <summary>Percent for one attribute, or for all eight (<see cref="Attribute"/> none).</summary>
    public sealed record AttributePercent(string? Attribute, double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Attribute);
    }

    /// <summary>Percent for an attribute, summed with the permanent ones.</summary>
    public sealed record PermanentAttributePercent(string Attribute, double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Attribute);
    }

    /// <summary>Percent for Armor or Evasion.</summary>
    public sealed record DefensePercent(string Defense, double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Defense);
    }

    /// <summary>Percent for Armor or Evasion, summed with the permanent ones.</summary>
    public sealed record PermanentDefensePercent(string Defense, double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Defense);
    }

    /// <summary>Armor or Evasion added last, after the stance.</summary>
    public sealed record DefenseFlat(string Defense, double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Defense);
    }

    /// <summary>Accuracy added.</summary>
    public sealed record AccuracyFlat(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Action Points more (or fewer) at the start of each of its turns.</summary>
    public sealed record TurnActionPoints(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Accuracy raised by a percentage; <see cref="Ranged"/>: only for ranged weapons, or only for the others.</summary>
    public sealed record AccuracyPercent(double Amount, bool? Ranged = null) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Ranged);
    }

    /// <summary>Points added to the chance of a critical hit, for a weapon that can have one.</summary>
    public sealed record CritChancePoints(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Points added to what a weapon's critical hit adds.</summary>
    public sealed record CritDamagePercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Armor Pierce added to its weapons.</summary>
    public sealed record ArmorPiercePercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for the damage of its weapons (the Warcry Horn's); <see cref="Ranged"/>: only of ranged ones, or only of the others.</summary>
    public sealed record WeaponDamagePercent(double Amount, bool? Ranged = null) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Ranged);
    }

    /// <summary>Percent for the damage of its spells, after what resists them.</summary>
    public sealed record SpellDamagePercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for all the damage it deals.</summary>
    public sealed record DamagePercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for the power of all it does to bosses and to Empowered and Sparkling enemies (Giantsbane Draught).</summary>
    public sealed record EliteDamagePercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for the power of weapons used against it, one sum with the weapon's own percentages.</summary>
    public sealed record WeaponPowerTakenPercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
    }

    /// <summary>Percent for the damage weapons do to it, after its Armor (the Claw of Beowulf's mark).</summary>
    public sealed record WeaponDamageTakenPercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
    }

    /// <summary>Percent for all the damage enemies do to it, after its Armor (Wraithguard's).</summary>
    public sealed record DamageTakenPercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
    }

    /// <summary>Percent for the damage fighters of some races do to it, after its Armor.</summary>
    public sealed record RaceDamageTakenPercent(IReadOnlyList<string> Races, double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
        internal override object Slot => (GetType(), string.Join('+', Races));
    }

    /// <summary>
    /// Percent for the damage spells do to it, or those of one element: more is less resistance (<see cref="Battle.ResistanceOf"/>).
    /// </summary>
    public sealed record SpellDamageTakenPercent(double Amount, string? Element = null) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
        internal override object Slot => (GetType(), Element);
    }

    /// <summary>The chance in percent that a spell cast at it misses, added to its race's (Wraithstep Elixir; GM7's to read).</summary>
    public sealed record SpellsMissPercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Its resistance to some elements, or to all of them (<see cref="Elements"/> empty), in points (the wards, Hexing Vial).</summary>
    public sealed record ResistancePercent(IReadOnlyList<string> Elements, double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), string.Join('+', Elements));
    }

    /// <summary>Percent for the power of its spells, or those of one element (GM7's to read).</summary>
    public sealed record SpellPowerPercent(double Amount, string? Element = null) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Element);
    }

    /// <summary>Percent its spells, or those of one element, cost less Mana; below 0: more (Kugelblitz's mark; GM7's to read).</summary>
    public sealed record SpellCostPercent(double Amount, string? Element = null) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Element);
    }

    /// <summary>Whoever strikes it with a melee weapon takes a share of the damage back, as a spell of an element (Rootbark's autumn).</summary>
    public sealed record MeleeRetaliation(double Percent, string Element) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Percent for every healing it receives, whatever heals (GM5-6; the old game left most kinds out).</summary>
    public sealed record HealingPercent(double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Guard or Evade.</summary>
    public sealed record Stanced(Stance Stance) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>It loses its turns. A fighter bears one at most, the longest (<see cref="Battle.Put"/>).</summary>
    public sealed record Stun : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>Not stunned, and no Action Points lost (Potion of Steadfastness).</summary>
    public sealed record Steadfast : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Nothing harmful takes hold.</summary>
    public sealed record DebuffImmune : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>
    /// A share of its maximum HP and Mana restored at each turn's start; <see cref="TimedEffect.By"/> is who heals (whose
    /// healing bonuses count).
    /// </summary>
    public sealed record Regeneration(double Hp, double Mana) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>A share of its maximum HP lost at each turn's start, at least 1; <see cref="Element"/> none: of no element.</summary>
    public sealed record Burn(double Percent, string? Element = null) : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>
    /// HP lost at each turn's start: an amount and a share of its maximum HP. Nature damage; <see cref="Resisted"/>: lowered
    /// by its resistance to Nature (a thrown poison's). <see cref="HealingPenalty"/>: percent taken off every healing its bearer
    /// receives; of several poisons' the largest (the Poisoner's).
    /// </summary>
    public sealed record Poison(double Amount, double PercentMaxHp = 0, bool Resisted = false, double HealingPenalty = 0) : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>A share of the HP it has then, lost once, as the effect ends.</summary>
    public sealed record DelayedLoss(double Percent) : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>Damage that would bring it down leaves it at 1 HP; as it ends, a share of its maximum HP is healed (Undying Draught).</summary>
    public sealed record Undying(double HealPercent) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>The season its armour is in (Rootbark); what the season does is in effects of their own.</summary>
    public sealed record Season(string Id) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Damage that would bring it down uses this up and leaves it at a share of its maximum HP (Phoenix Tonic).</summary>
    public sealed record RiseAgain(double Percent) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>
    /// A barrier for a while: what is left of it soaks damage before HP and goes with the effect. One of its own beside
    /// <see cref="Fighter.Barrier"/>, so its end takes nothing else along (GM5-8).
    /// </summary>
    public sealed record TimedBarrier(double Amount) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>
    /// An effect of a class's that a skill has put on it and that no kind above says (GM5 step A8): it is read where the same kind is
    /// read as it stands (<see cref="Battle"/>'s ClassEffects).
    /// </summary>
    /// <param name="Hits">After how many hits it is about it is used up; none: hits don't end it.</param>
    public sealed record Held(Effect Effect, int? Hits = null) : BattleEffect
    {
        public override bool Harmful => Effect switch
        {
            IncomingAttackDamagePercent e => e.Amount > 0,
            IncomingWeaponHitAlways => true,
            TargetPriorityFlat e => e.Amount > 0,
            _ => false,
        };

        internal override object Slot => (GetType(), Effect.GetType(), Effect is IncomingAttackDamagePercent e ? string.Join('+', e.AttackKinds) : "");
    }

    /// <summary>
    /// A mark of <see cref="TimedEffect.By"/>'s, for the battle: whoever has it is hurt more by them, or, <see cref="Shared"/>, by
    /// their whole side.
    /// </summary>
    /// <param name="MoreDamage">Percent added to the damage.</param>
    /// <param name="MoreAccuracy">Percent added to the Accuracy.</param>
    /// <param name="Skill">The id of the skill that is ready again if the marked one falls by the marker; none: no skill.</param>
    /// <param name="Advance">How far a blow or a spell on it pushes the attacker's allies' turn meters on.</param>
    public sealed record Mark(double MoreDamage, double MoreAccuracy, bool Shared, double Advance, string? Skill) : BattleEffect
    {
        public override bool Harmful => true;
        internal override object Slot => (GetType(), Shared);
    }

    /// <summary>
    /// <see cref="TimedEffect.By"/> foretold what it does first in its next turn (<see cref="Battle.Foretellable"/>). Shown right they
    /// have <paramref name="Defense"/> percent more Armor and Evasion for <paramref name="Turns"/> turns and take <paramref name="DamageTaken"/>
    /// percent more (less) damage; shown wrong <paramref name="WrongDefense"/> percent for one turn.
    /// </summary>
    public sealed record Foretold(string Action, double Defense, double DamageTaken, int Turns, double WrongDefense) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>It is in a duel with somebody: while both have the lock of the other's, they can only choose each other, and nobody else can choose them.</summary>
    public sealed record Duel(string Partner) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Attacks meant for it strike <see cref="TimedEffect.By"/> instead.</summary>
    public sealed record Guarded : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>
    /// A trap laid around it: it waits, no turn ends it, and it goes off when an enemy does what sets it off
    /// (Battle.Traps.cs), once or as often as who laid it can make it.
    /// </summary>
    /// <param name="Amount">Its size: a share of the enemy's maximum HP, Action Points, Evasion or Speed in percent, by its kind.</param>
    /// <param name="Cap">The most damage it does, a Spring and a Sentry Trap.</param>
    /// <param name="Turns">How many turns the enemy is slowed, a Frost Glyph.</param>
    public sealed record Trap(TrapKind Kind, double Amount = 0, double Cap = 0, double Turns = 0) : BattleEffect
    {
        public override bool Harmful => false;

        /// <summary>How often it still goes off.</summary>
        public int Left { get; init; } = 1;

        /// <summary>Percent more damage, by who laid it.</summary>
        public double MoreDamage { get; init; }

        /// <summary>The percentage of Armor its damage ignores, by who laid it.</summary>
        public double Pierce { get; init; }
    }
}

/// <summary>The eight traps, each by what sets it off and what it does.</summary>
public enum TrapKind
{
    /// <summary>A melee attack on anybody of its bearer's side: damage.</summary>
    Spring,

    /// <summary>A shot or a spell that hurts its bearer: a part of the damage goes back.</summary>
    SpellRune,

    /// <summary>Any attack on its bearer, a spell too: damage.</summary>
    Sentry,

    /// <summary>A melee attack on its bearer: the attacker loses Action Points.</summary>
    Tripwire,

    /// <summary>Any attack on its bearer: the bearer's side is harder to hit until the bearer's next turn.</summary>
    Smoke,

    /// <summary>A spell that strikes its bearer: the caster is slowed.</summary>
    FrostGlyph,

    /// <summary>A melee attack on its bearer: the attacker is stunned for a turn.</summary>
    WeightedNet,

    /// <summary>Any attack on its bearer: every enemy loses Action Points.</summary>
    GravityWell,
}
