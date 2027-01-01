using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// What a lasting effect does to the fighter who bears it (GM5 step A3; Docs/Game/Combat.md, "How it works", step A3): the
/// battle's own list. The data's effects (a potion's, a spell's, an artifact's) are turned into these where they are applied, so
/// the rules know one kind for everything that slows, burns or heals. A record only for a battle that is saved (step A11,
/// <see cref="BattleState"/>): no entry of the data holds one. All are in it but <see cref="Status"/>, whose numbers are the
/// data's (<see cref="SavedStatus"/>).
/// </summary>
[NotAPackKind]
[Record("battle.effect", 1)]
[Subtype(1, typeof(AttributePercent))]
[Subtype(2, typeof(PermanentAttributePercent))]
[Subtype(3, typeof(DefensePercent))]
[Subtype(4, typeof(PermanentDefensePercent))]
[Subtype(5, typeof(DefenseFlat))]
[Subtype(6, typeof(AccuracyFlat))]
[Subtype(7, typeof(TurnActionPoints))]
[Subtype(8, typeof(AccuracyPercent))]
[Subtype(9, typeof(CritChancePoints))]
[Subtype(10, typeof(CritDamagePercent))]
[Subtype(11, typeof(ArmorPiercePercent))]
[Subtype(12, typeof(WeaponDamagePercent))]
[Subtype(13, typeof(SpellDamagePercent))]
[Subtype(14, typeof(DamagePercent))]
[Subtype(15, typeof(EliteDamagePercent))]
[Subtype(16, typeof(WeaponPowerTakenPercent))]
[Subtype(17, typeof(WeaponDamageTakenPercent))]
[Subtype(18, typeof(DamageTakenPercent))]
[Subtype(19, typeof(RaceDamageTakenPercent))]
[Subtype(20, typeof(SpellDamageTakenPercent))]
[Subtype(21, typeof(SpellsMissPercent))]
[Subtype(22, typeof(ResistancePercent))]
[Subtype(23, typeof(SpellPowerPercent))]
[Subtype(24, typeof(SpellCostPercent))]
[Subtype(25, typeof(MeleeRetaliation))]
[Subtype(26, typeof(HealingPercent))]
[Subtype(27, typeof(Stanced))]
[Subtype(28, typeof(Stun))]
[Subtype(29, typeof(Steadfast))]
[Subtype(30, typeof(DebuffImmune))]
[Subtype(31, typeof(Regeneration))]
[Subtype(32, typeof(Burn))]
[Subtype(33, typeof(Poison))]
[Subtype(34, typeof(DelayedLoss))]
[Subtype(35, typeof(Undying))]
[Subtype(36, typeof(Season))]
[Subtype(37, typeof(RiseAgain))]
[Subtype(38, typeof(TimedBarrier))]
[Subtype(39, typeof(Held))]
[Subtype(40, typeof(Mark))]
[Subtype(41, typeof(Foretold))]
[Subtype(42, typeof(Duel))]
[Subtype(43, typeof(Guarded))]
[Subtype(44, typeof(Trap))]
[Subtype(45, typeof(StatusWard))]
[Subtype(46, typeof(SavedStatus))]
[Subtype(47, typeof(Trigger))]
[Subtype(48, typeof(Charge))]
[Subtype(49, typeof(NextSpell))]
[Subtype(57, typeof(SpellGuard))]
[Subtype(58, typeof(HitGuard))]
[Subtype(59, typeof(DebuffGuard))]
[Subtype(60, typeof(DeathGuard))]
[Subtype(61, typeof(Images))]
[Subtype(62, typeof(DrawSpells))]
[Subtype(63, typeof(Link))]
[Subtype(79, typeof(Cowering))]
[Subtype(80, typeof(Rest))]
[Subtype(89, typeof(Stands))]
[Subtype(90, typeof(EachHitFlat))]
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
    [NotAPackKind] [Record("battle.effect.attribute-percent", 1)]
    public sealed record AttributePercent([property: Field(1)] string? Attribute, [property: Field(2)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Attribute);
    }

    /// <summary>Percent for an attribute, summed with the permanent ones.</summary>
    [NotAPackKind] [Record("battle.effect.permanent-attribute-percent", 1)]
    public sealed record PermanentAttributePercent([property: Field(1)] string Attribute, [property: Field(2)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Attribute);
    }

    /// <summary>Percent for Armor or Evasion.</summary>
    [NotAPackKind] [Record("battle.effect.defense-percent", 1)]
    public sealed record DefensePercent([property: Field(1)] string Defense, [property: Field(2)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Defense);
    }

    /// <summary>Percent for Armor or Evasion, summed with the permanent ones.</summary>
    [NotAPackKind] [Record("battle.effect.permanent-defense-percent", 1)]
    public sealed record PermanentDefensePercent([property: Field(1)] string Defense, [property: Field(2)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Defense);
    }

    /// <summary>Armor or Evasion added last, after the stance.</summary>
    [NotAPackKind] [Record("battle.effect.defense-flat", 1)]
    public sealed record DefenseFlat([property: Field(1)] string Defense, [property: Field(2)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Defense);
    }

    /// <summary>Accuracy added.</summary>
    [NotAPackKind] [Record("battle.effect.accuracy-flat", 1)]
    public sealed record AccuracyFlat([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Action Points more (or fewer) at the start of each of its turns.</summary>
    [NotAPackKind] [Record("battle.effect.turn-action-points", 1)]
    public sealed record TurnActionPoints([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Accuracy raised by a percentage; <see cref="Ranged"/>: only for ranged weapons, or only for the others.</summary>
    [NotAPackKind] [Record("battle.effect.accuracy-percent", 1)]
    public sealed record AccuracyPercent([property: Field(1)] double Amount, [property: Field(2)] bool? Ranged = null) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Ranged);
    }

    /// <summary>Points added to the chance of a critical hit, for a weapon that can have one.</summary>
    [NotAPackKind] [Record("battle.effect.crit-chance-points", 1)]
    public sealed record CritChancePoints([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Points added to what a weapon's critical hit adds.</summary>
    [NotAPackKind] [Record("battle.effect.crit-damage-percent", 1)]
    public sealed record CritDamagePercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Armor Pierce added to its weapons.</summary>
    [NotAPackKind] [Record("battle.effect.armor-pierce-percent", 1)]
    public sealed record ArmorPiercePercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for the damage of its weapons (the Warcry Horn's); <see cref="Ranged"/>: only of ranged ones, or only of the others.</summary>
    [NotAPackKind] [Record("battle.effect.weapon-damage-percent", 1)]
    public sealed record WeaponDamagePercent([property: Field(1)] double Amount, [property: Field(2)] bool? Ranged = null) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Ranged);
    }

    /// <summary>Percent for the damage of its spells, after what resists them.</summary>
    [NotAPackKind] [Record("battle.effect.spell-damage-percent", 1)]
    public sealed record SpellDamagePercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for all the damage it deals.</summary>
    [NotAPackKind] [Record("battle.effect.damage-percent", 1)]
    public sealed record DamagePercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for the power of all it does to bosses and to Empowered and Sparkling enemies (Giantsbane Draught).</summary>
    [NotAPackKind] [Record("battle.effect.elite-damage-percent", 1)]
    public sealed record EliteDamagePercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Percent for the power of weapons used against it, one sum with the weapon's own percentages.</summary>
    [NotAPackKind] [Record("battle.effect.weapon-power-taken-percent", 1)]
    public sealed record WeaponPowerTakenPercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
    }

    /// <summary>Percent for the damage weapons do to it, after its Armor (the Claw of Beowulf's mark).</summary>
    [NotAPackKind] [Record("battle.effect.weapon-damage-taken-percent", 1)]
    public sealed record WeaponDamageTakenPercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
    }

    /// <summary>Percent for all the damage enemies do to it, after its Armor (Wraithguard's).</summary>
    [NotAPackKind] [Record("battle.effect.damage-taken-percent", 1)]
    public sealed record DamageTakenPercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
    }

    /// <summary>Percent for the damage fighters of some races do to it, after its Armor.</summary>
    [NotAPackKind] [Record("battle.effect.race-damage-taken-percent", 1)]
    public sealed record RaceDamageTakenPercent([property: Field(1)] IReadOnlyList<string> Races, [property: Field(2)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
        internal override object Slot => (GetType(), string.Join('+', Races));
    }

    /// <summary>
    /// Percent for the damage spells do to it, or those of one element: more is less resistance (<see cref="Battle.ResistanceOf"/>).
    /// </summary>
    [NotAPackKind] [Record("battle.effect.spell-damage-taken-percent", 1)]
    public sealed record SpellDamageTakenPercent([property: Field(1)] double Amount, [property: Field(2)] string? Element = null) : BattleEffect
    {
        public override bool Harmful => Amount > 0;
        internal override object Slot => (GetType(), Element);
    }

    /// <summary>The chance in percent that a spell cast at it misses, added to its race's (Wraithstep Elixir; GM7's to read).</summary>
    [NotAPackKind] [Record("battle.effect.spells-miss-percent", 1)]
    public sealed record SpellsMissPercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Its resistance to some elements, or to all of them (<see cref="Elements"/> empty), in points (the wards, Hexing Vial).</summary>
    [NotAPackKind] [Record("battle.effect.resistance-percent", 1)]
    public sealed record ResistancePercent([property: Field(1)] IReadOnlyList<string> Elements, [property: Field(2)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), string.Join('+', Elements));
    }

    /// <summary>Percent for the power of its spells, or of some (<see cref="Spells"/>).</summary>
    [NotAPackKind] [Record("battle.effect.spell-power-percent", 1)]
    public sealed record SpellPowerPercent([property: Field(1)] double Amount, [property: Field(2)] string? Element = null) : BattleEffect
    {
        [Field(3)] public double? MaxTier { get; init; }
        [Field(4)] public IReadOnlyList<string>? Categories { get; init; }
        [Field(5)] public string? ExcludeElement { get; init; }

        /// <summary>The spells it is for.</summary>
        internal SpellScope Spells => new() { Element = Element, MaxTier = MaxTier, Categories = Categories ?? [], ExcludeElement = ExcludeElement };

        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Spells);
    }

    /// <summary>Percent its spells, or some (<see cref="Spells"/>), cost less Mana; below 0: more (Kugelblitz's mark).</summary>
    [NotAPackKind] [Record("battle.effect.spell-cost-percent", 1)]
    public sealed record SpellCostPercent([property: Field(1)] double Amount, [property: Field(2)] string? Element = null) : BattleEffect
    {
        [Field(3)] public string? NamePrefix { get; init; }
        [Field(4)] public double? MinTier { get; init; }
        [Field(5)] public double? MaxTier { get; init; }
        [Field(6)] public bool SummonOnly { get; init; }
        [Field(7)] public IReadOnlyList<string>? Categories { get; init; }
        [Field(8)] public string? ExcludeElement { get; init; }

        /// <summary>The spells it is for.</summary>
        internal SpellScope Spells => new()
        {
            Element = Element, NamePrefix = NamePrefix, MinTier = MinTier, MaxTier = MaxTier, SummonOnly = SummonOnly, Categories = Categories ?? [], ExcludeElement = ExcludeElement,
        };

        public override bool Harmful => Amount < 0;
        internal override object Slot => (GetType(), Spells);
    }

    /// <summary>Whoever strikes it with a melee weapon takes a share of the damage back, as a spell of an element (Rootbark's autumn).</summary>
    [NotAPackKind] [Record("battle.effect.melee-retaliation", 1)]
    public sealed record MeleeRetaliation([property: Field(1)] double Percent, [property: Field(2)] string Element) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Percent for every healing it receives, whatever heals (GM5-6; the old game left most kinds out).</summary>
    [NotAPackKind] [Record("battle.effect.healing-percent", 1)]
    public sealed record HealingPercent([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => Amount < 0;
    }

    /// <summary>Guard or Evade.</summary>
    [NotAPackKind] [Record("battle.effect.stanced", 1)]
    public sealed record Stanced([property: Field(1)] Stance Stance) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>It loses its turns. Of those that only stun a fighter bears one at most, the longest (<see cref="Battle.Put"/>); what holds it in a way of its own (<see cref="As"/>) lies beside.</summary>
    [NotAPackKind] [Record("battle.effect.stun", 1)]
    public sealed record Stun : BattleEffect
    {
        /// <summary>The way, where a spell names one (<see cref="Magic.SpellPart.Hold.As"/>: held, stone, ice, asleep); none: it is stunned.</summary>
        [Field(1)] public string? As { get; init; }

        /// <summary>Its own side holds it, to shelter it (Ice Block): no harm. Nothing that keeps stuns off keeps it off or loosens it.</summary>
        [Field(2)] public bool Given { get; init; }

        /// <summary>The first hit that lands on its bearer ends it (Dark Slumber).</summary>
        [Field(3)] public bool EndsWhenHit { get; init; }

        public override bool Harmful => !Given;
    }

    /// <summary>Not stunned, and no Action Points lost (Potion of Steadfastness).</summary>
    [NotAPackKind] [Record("battle.effect.steadfast", 1)]
    public sealed record Steadfast : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Nothing harmful takes hold.</summary>
    [NotAPackKind] [Record("battle.effect.debuff-immune", 1)]
    public sealed record DebuffImmune : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>
    /// A share of its maximum HP and Mana restored at each turn's start; <see cref="TimedEffect.By"/> is who heals (whose
    /// healing bonuses count).
    /// </summary>
    [NotAPackKind] [Record("battle.effect.regeneration", 1)]
    public sealed record Regeneration([property: Field(1)] double Hp, [property: Field(2)] double Mana) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>A share of its maximum HP lost at each turn's start, at least 1; <see cref="Element"/> none: of no element.</summary>
    [NotAPackKind] [Record("battle.effect.burn", 1)]
    public sealed record Burn([property: Field(1)] double Percent, [property: Field(2)] string? Element = null) : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>
    /// HP lost at each turn's start: an amount and a share of its maximum HP. Nature damage; <see cref="Resisted"/>: lowered
    /// by its resistance to Nature (a thrown poison's). <see cref="HealingPenalty"/>: percent taken off every healing its bearer
    /// receives; of several poisons' the largest (the Poisoner's).
    /// </summary>
    [NotAPackKind] [Record("battle.effect.poison", 1)]
    public sealed record Poison([property: Field(1)] double Amount, [property: Field(2)] double PercentMaxHp = 0, [property: Field(3)] bool Resisted = false, [property: Field(4)] double HealingPenalty = 0) : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>A share of the HP it has then, lost once, as the effect ends.</summary>
    [NotAPackKind] [Record("battle.effect.delayed-loss", 1)]
    public sealed record DelayedLoss([property: Field(1)] double Percent) : BattleEffect
    {
        public override bool Harmful => true;
    }

    /// <summary>Damage that would bring it down leaves it at 1 HP; as it ends, a share of its maximum HP is healed (Undying Draught).</summary>
    [NotAPackKind] [Record("battle.effect.undying", 1)]
    public sealed record Undying([property: Field(1)] double HealPercent) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>The season its armour is in (Rootbark); what the season does is in effects of their own.</summary>
    [NotAPackKind] [Record("battle.effect.season", 1)]
    public sealed record Season([property: Field(1)] string Id) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Damage that would bring it down uses this up and leaves it at a share of its maximum HP (Phoenix Tonic).</summary>
    [NotAPackKind] [Record("battle.effect.rise-again", 1)]
    public sealed record RiseAgain([property: Field(1)] double Percent) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>
    /// A barrier for a while: what is left of it soaks damage before HP and goes with the effect. One of its own beside
    /// <see cref="Fighter.Barrier"/>, so its end takes nothing else along (GM5-8).
    /// </summary>
    [NotAPackKind] [Record("battle.effect.timed-barrier", 1)]
    public sealed record TimedBarrier([property: Field(1)] double Amount) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>
    /// An effect of a class's that a skill or a spell has put on it and that no kind above says (GM5 step A8, GM7 step A9): it is read where
    /// the same kind is read as it stands (<see cref="Battle"/>'s ClassEffects).
    /// </summary>
    /// <param name="Hits">After how many hits it is about it is used up; none: hits don't end it.</param>
    [NotAPackKind] [Record("battle.effect.held", 1)]
    public sealed record Held([property: Field(1)] Effect Effect, [property: Field(2)] int? Hits = null) : BattleEffect
    {
        public override bool Harmful => Effect switch
        {
            IncomingAttackDamagePercent e => e.Amount > 0,
            IncomingWeaponHitAlways or HealingDisabled or FleeDisabled or SpellcastingDisabled => true,
            TargetPriorityFlat e => e.Amount > 0,
            TurnStartMaxHpLossPercent e => e.Amount > 0,
            HealingManaPercent e => e.Amount < 0,
            DamageLifestealPercent e => e.Amount < 0,
            WeaponLifestealPercent e => e.Amount < 0,
            IncomingElementDamagePercent e => e.Amount > 0,
            IncomingWeaponHitPercent e => e.Amount > 0,
            IncomingAttackMissChance e => e.Amount < 0,
            DamageDealtPercent e => e.Amount < 0,
            MaxHpPercent e => e.Amount < 0,
            DrainHealingPercent e => e.Amount < 0,
            StatusFullAt => true,
            HealingGivenPercent e => e.Amount < 0,
            InterceptAllyAttackChance e => e.Amount < 0,
            LowHpFury e => e.Amount < 0 || e.Evasion < 0,
            _ => false,
        };

        internal override object Slot => (GetType(), Effect.GetType(), Effect switch
        {
            IncomingAttackDamagePercent e => string.Join('+', e.AttackKinds),
            IncomingAttackMissChance e => string.Join('+', e.AttackKinds),
            IncomingElementDamagePercent e => $"{string.Join('+', e.Elements)} {string.Join('+', e.AttackKinds)}",
            IncomingWeaponHitPercent e => e.WeaponType,
            DamageDealtPercent e => $"{e.AgainstCaster} {e.Hits > 0} {string.Join('+', e.AttackKinds)}",
            StatusFullAt e => e.Status,
            InterceptAllyAttackChance e => $"{e.OnlySummoner} {string.Join('+', e.AttackKinds)}",
            _ => "",
        });
    }

    /// <summary>
    /// A mark of <see cref="TimedEffect.By"/>'s, for the battle: whoever has it is hurt more by them, or, <see cref="Shared"/>, by
    /// their whole side.
    /// </summary>
    /// <param name="MoreDamage">Percent added to the damage.</param>
    /// <param name="MoreAccuracy">Percent added to the Accuracy.</param>
    /// <param name="Skill">The id of the skill that is ready again if the marked one falls by the marker; none: no skill.</param>
    /// <param name="Advance">How far a blow or a spell on it pushes the attacker's allies' turn meters on.</param>
    [NotAPackKind] [Record("battle.effect.mark", 1)]
    public sealed record Mark([property: Field(1)] double MoreDamage, [property: Field(2)] double MoreAccuracy, [property: Field(3)] bool Shared, [property: Field(4)] double Advance, [property: Field(5)] string? Skill) : BattleEffect
    {
        public override bool Harmful => true;
        internal override object Slot => (GetType(), Shared);
    }

    /// <summary>
    /// <see cref="TimedEffect.By"/> foretold what it does first in its next turn (<see cref="Battle.Foretellable"/>). Shown right they
    /// have <paramref name="Defense"/> percent more Armor and Evasion for <paramref name="Turns"/> turns and take <paramref name="DamageTaken"/>
    /// percent more (less) damage; shown wrong <paramref name="WrongDefense"/> percent for one turn.
    /// </summary>
    [NotAPackKind] [Record("battle.effect.foretold", 1)]
    public sealed record Foretold([property: Field(1)] string Action, [property: Field(2)] double Defense, [property: Field(3)] double DamageTaken, [property: Field(4)] int Turns, [property: Field(5)] double WrongDefense) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>It is in a duel with somebody: while both have the lock of the other's, they can only choose each other, and nobody else can choose them.</summary>
    [NotAPackKind] [Record("battle.effect.duel", 1)]
    public sealed record Duel([property: Field(1)] string Partner) : BattleEffect
    {
        public override bool Harmful => false;
    }

    /// <summary>Attacks meant for it strike <see cref="TimedEffect.By"/> instead.</summary>
    [NotAPackKind] [Record("battle.effect.guarded", 1)]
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
    [NotAPackKind] [Record("battle.effect.trap", 1)]
    public sealed record Trap([property: Field(1)] TrapKind Kind, [property: Field(2)] double Amount = 0, [property: Field(3)] double Cap = 0, [property: Field(4)] double Turns = 0) : BattleEffect
    {
        public override bool Harmful => false;

        /// <summary>How often it still goes off.</summary>
        [Field(5)] public int Left { get; init; } = 1;

        /// <summary>Percent more damage, by who laid it.</summary>
        [Field(6)] public double MoreDamage { get; init; }

        /// <summary>The percentage of Armor its damage ignores, by who laid it.</summary>
        [Field(7)] public double Pierce { get; init; }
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
