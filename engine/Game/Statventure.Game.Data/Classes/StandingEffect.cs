using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Classes;

/// <summary>
/// An effect that is there as long as what it belongs to (record <c>class.standing</c>; GM5 step A8): a class's or a passive's always, a
/// skill's while the skill runs. It says what it does, whom it reaches and when it counts. An aura isn't a kind of its own but one of
/// these that reaches others (the old <c>party-…</c>, <c>allied-…</c>, <c>enemy-…</c>, <c>team-…</c> and
/// <c>animal-summon-…</c> kinds and <c>targetEffects</c>). One that reaches others does so only while its bearer stands.
/// </summary>
[Record("class.standing", 1)]
[Help("An effect that is there as long as the passive or the running skill it belongs to: what it does, whom it reaches and when it counts.")]
public sealed record StandingEffect
{
    /// <summary>The one whose class it is.</summary>
    public const string Self = "self";
    /// <summary>Its whole side, itself among them.</summary>
    public const string AllAllies = "all-allies";
    /// <summary>Its side without itself.</summary>
    public const string OtherAllies = "other-allies";
    /// <summary>Every enemy.</summary>
    public const string AllEnemies = "all-enemies";
    /// <summary>Every enemy of a lower level than its own.</summary>
    public const string WeakerEnemies = "weaker-enemies";
    /// <summary>Whoever was summoned to its side, by whomever.</summary>
    public const string Summons = "summons";

    [Field(1)] [Help("What it does.")] public required Effect Effect { get; init; }
    [Field(2)] [Help("Whom it reaches: the one whose class it is (self), its whole side (all-allies), its side without itself (other-allies), every enemy (all-enemies), every enemy of a lower level (weaker-enemies) or whoever was summoned to its side (summons).")]
    [Choices(Self, AllAllies, OtherAllies, AllEnemies, WeakerEnemies, Summons)]
    public string Recipient { get; init; } = Self;
    [Field(3)] [Help("Only those of these races among them, by id (none: every race).")] public IReadOnlyList<string> Races { get; init; } = [];
    [Field(4)] [Help("When it counts (not set: always).")] public EffectCondition? While { get; init; }

    /// <summary>
    /// The kinds that can stand: those the battle's rules or the sheet's (<see cref="ClassFold"/>) read of a class. What only a spell
    /// reads (<c>spell-power-percent</c>, <c>spell-cost-percent</c> and their kin) comes with GM7's rules.
    /// </summary>
    public static IReadOnlySet<Type> Kinds { get; } = new HashSet<Type>
    {
        typeof(StatPermanentPercent), typeof(AllStatsPermanentPercent), typeof(AllStatsPermanentPercentPerClassLevel), typeof(StatPermanentPercentPerEnemy),
        typeof(CombatAllStatsPercentPerGold), typeof(CombatAllStatsPercentPerTurn), typeof(StatPercent), typeof(AllStatsPercent), typeof(ShareArtifactStatsPercent),
        typeof(ArtifactStatPowerPercent), typeof(DefensePermanentPercent), typeof(DefensePercent), typeof(ArmorFlat), typeof(EvasionFlat), typeof(DefenseCap),
        typeof(EquipmentArmorPercent), typeof(HeavyArmorEvasionPenaltyReduction), typeof(StanceBonusPercent), typeof(MaxHpPercent), typeof(MaxManaPercent),
        typeof(TurnMeterGainPercent), typeof(TurnStartAp), typeof(SummonBaseStatsPercent), typeof(NaturalWeapon),
        typeof(WeaponPowerFlat), typeof(WeaponPowerPercent), typeof(WeaponPowerMultiplier), typeof(WeaponScaling), typeof(WeaponHitFlat), typeof(WeaponHitPercent),
        typeof(WeaponHitPercentPerEnemy), typeof(WeaponHitAlways), typeof(WeaponCritFlat), typeof(WeaponCritAlways), typeof(WeaponCritDisabled), typeof(CritDamagePercent),
        typeof(WeaponArmorPiercePercent), typeof(WeaponPowerPercentVsRace), typeof(WeaponPowerPercentVsClass), typeof(WeaponPowerPercentByUntouched),
        typeof(FirstAttackDamagePercent), typeof(WeaponDamageBeforeFirstTurnPercent), typeof(RepeatTargetDamagePercent), typeof(MeleeRandomBonusDamage),
        typeof(EchoWeaponHit), typeof(Riposte), typeof(GambitMissRefundAp), typeof(WeaponLifestealPercent),
        typeof(OutgoingAttackDamagePercent), typeof(OutgoingDamagePercentPerEnemy), typeof(DamagePercentVsRace), typeof(DamagePercentVsClass), typeof(DamagePercentVsLowHp),
        typeof(DamagePercentByUntouched), typeof(DamagePercentVsStunned), typeof(RandomDamagePercent), typeof(OffensePowerPercent), typeof(SkillPowerPercent),
        typeof(NextDamageUnreducible), typeof(NextDamageOverload),
        typeof(IncomingAttackDamagePercent), typeof(IncomingRaceDamagePercent), typeof(IncomingDamagePercentVsClass), typeof(IncomingSpellDamagePercent),
        typeof(IncomingSpellDamagePercentVsRace), typeof(IncomingSpellExtraReductionChance), typeof(IncomingWeaponHitPercent), typeof(IncomingWeaponHitAlways),
        typeof(ElementResistancePercent), typeof(ArmorPercentOnWeaponHit), typeof(LichManaBarrier), typeof(ReflectSpellDamagePercent), typeof(ManaFromElementalSpellDamage),
        typeof(StunImmunity), typeof(UntargetableWhileOwnSummonAlive), typeof(InterceptAllyAttackChance), typeof(TauntChance), typeof(TargetPriorityFlat),
        typeof(OverhealBarrierPercent), typeof(LowHpHealingPercent), typeof(PoisonHealingReductionPercent), typeof(TurnStartRestorePercent), typeof(BloodSupplyTurnRestore),
        typeof(KiPoolPercentLevel), typeof(KiRegenTurns), typeof(TurnStartMaxHpLossPercent),
        typeof(TrapLimitFlat), typeof(TrapDamagePercent), typeof(TrapArmorPiercePercent), typeof(TrapAdditionalTriggers), typeof(TrapRetentionChance),
        typeof(ConsumableRetentionChance), typeof(ConsumablePowerPercent), typeof(ActionRestriction),
    };

    /// <summary>
    /// Whether its condition would have to know what it gives before it can be answered: a natural weapon that asks what is held, or
    /// a hidden one (<see cref="UntargetableWhileOwnSummonAlive"/>) that asks whom its bearer can fight, which is asked of who hides
    /// from it, and so on without an end. A natural weapon that asks for opponents would come back to itself by way of a hidden one that asks what it
    /// holds. No other condition asks for anything a class gives. In a battle such an effect never counts.
    /// </summary>
    internal bool AsksForItself => Effect switch
    {
        NaturalWeapon => While is { AsksForWeapon: true } or { AsksForOpponents: true },
        UntargetableWhileOwnSummonAlive => While is { AsksForOpponents: true },
        _ => false,
    };

    /// <summary>A kind something reads, whose condition doesn't ask for itself (<see cref="AsksForItself"/>).</summary>
    [Check]
    static void Read(StandingEffect standing, CheckContext check)
    {
        var at = RecordPath.Root.Field("effect");
        if (!Kinds.Contains(standing.Effect.GetType()))
            check.Report(at, $"{standing.Effect.Type} does nothing by standing there: a trigger can put it on somebody, or it is an item's or a race's");
        if (standing.AsksForItself)
            check.Report(RecordPath.Root.Field("while"), standing.Effect is NaturalWeapon
                ? "a natural weapon can't depend on the weapon that is held, nor on how many enemies can be fought (enemiesAtMost)"
                : "who can be fought can't depend on how many can be fought (enemiesAtMost)");
    }
}
