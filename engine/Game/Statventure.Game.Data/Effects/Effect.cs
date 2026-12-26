using System.Reflection;
using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The effect records (GM2-P3; Docs/Game/Hero.md, "The effect interpreter" and "How it works", step 1): one union,
// `effect`, with a subtype per type string of the old game, its record name `effect.<the old type>` and its fields the
// ones the old code reads for that type. GM2 brought the 22 types the races' passives use and `trap-limit-flat`, which the
// old race fold reads though no race uses it (version 1, Effect.V1). GM3 step 8 (GM3-P28; Docs/Game/Arms.md, "The
// records" and "How it works", step 8) made version 2: the kinds the items' effects name (the old artifacts' and
// masterworks' `kind`, the same strings as the races' `type` where both use one), each a subtype with the fields the old
// loaders and rules read (ArtifactEffects.cs, EquipmentEffects.cs), and `spell-cost-percent` grown to its version 2 with
// the fields items give it. GM6 step A2 (GM6-P6; Docs/Game/Towns.md, "How it works", step A2) made version 3: the 27 kinds
// only the consumables' effects name (ConsumableEffects.cs), `turn-start-restore-percent` grown by Mana and
// `element-resistance-percent` by a list of elements; who receives a consumable's effect and for how long is the record
// around it (AppliedEffect.cs), so every kind stays the same whether an item is worn or drunk. GM5 step A8 (GM5-P10;
// Docs/Game/Combat.md, "How it works", step A8) made version 4: the kinds only a class, its passives and its skills have
// (ClassEffects.cs, SkillEffects.cs; who has one and when is the record around it, Classes/StandingEffect.cs). GM7 step A3
// (Docs/Game/Magic.md, "How it works", step A3) made version 5: what only a spell puts on somebody (SpellEffects.cs); whom, how
// likely and for how long is the part of the spell around it (Magic/SpellPart.cs). The sheet
// side (what a race's effects add up to on the character sheet) is RaceTotals' fold, an artifact's the artifact fold's
// (Items/ArtifactFold.cs), a class's the class fold's (Classes/ClassFold.cs); the battle side of every type is GM5's. A later
// milestone that adds types makes a new version of the union (M9's rule); none changes what an existing type means. Numbers are the old game's JavaScript numbers (doubles);
// where the old code reads a number with toNumber or toInteger, the rules do the same with the field (JsValues), so a value the old
// code would have passed by (not finite) counts as the same default. No field has limits or choices the old loader didn't
// have (G4): a target the old code doesn't know is passed by, as there; what the artifacts' loader refused is the
// artifact's check (Items/ItemArtifact.cs), not the effect's, since the forge's masterworks hold effects with no loader.

/// <summary>
/// An effect of a passive or an item (the old game's <c>{ type, … }</c> objects of the races and the consumables,
/// <c>{ kind, … }</c> of the artifacts and the masterworks), one subtype per effect type.
/// </summary>
[Record("effect", 5)]
[Kind("Effect")]
[Help("What a passive or an item does: one effect type with its own values. A race's passive, an artifact, a masterwork, a consumable and a spell can hold several.")]
[Subtype(1, typeof(MaxHpPerLevels))]
[Subtype(2, typeof(MaxManaPerLevels))]
[Subtype(3, typeof(MaxHpPercent))]
[Subtype(4, typeof(UnarmedPowerPerLevels))]
[Subtype(5, typeof(UnarmedName))]
[Subtype(6, typeof(SpellCostPercent))]
[Subtype(7, typeof(TrapLimitFlat))]
[Subtype(8, typeof(HealingDisabled))]
[Subtype(9, typeof(SpellcastingDisabled))]
[Subtype(10, typeof(DebuffImmunity))]
[Subtype(11, typeof(StatPermanentPercent))]
[Subtype(12, typeof(DefensePermanentPercent))]
[Subtype(13, typeof(DefenseFlatPerEnemy))]
[Subtype(14, typeof(DefenseCap))]
[Subtype(15, typeof(EquipmentRestriction))]
[Subtype(16, typeof(AllStatsFlatPerLevelUp))]
[Subtype(17, typeof(IncomingSpellDamagePercent))]
[Subtype(18, typeof(TurnStartRestorePercent))]
[Subtype(19, typeof(SpellDamageManaBurnPercent))]
[Subtype(20, typeof(IncomingSpellMissChance))]
[Subtype(21, typeof(ConditionalStatsPercentVsHigherMaxHp))]
[Subtype(22, typeof(DeathSaveDecay))]
[Subtype(23, typeof(SpellPowerPercent))]
[Subtype(24, typeof(StatFlat))]
[Subtype(25, typeof(StatPercent))]
[Subtype(26, typeof(MaxHpFlat))]
[Subtype(27, typeof(MaxManaFlat))]
[Subtype(28, typeof(MaxManaPercent))]
[Subtype(29, typeof(WeaponPowerFlat))]
[Subtype(30, typeof(WeaponPowerPercent))]
[Subtype(31, typeof(ArmorFlat))]
[Subtype(32, typeof(ArmorPercent))]
[Subtype(33, typeof(EvasionFlat))]
[Subtype(34, typeof(EvasionPercent))]
[Subtype(35, typeof(WeaponHitFlat))]
[Subtype(36, typeof(WeaponHitPercent))]
[Subtype(37, typeof(WeaponCritFlat))]
[Subtype(38, typeof(SpellCostFlat))]
[Subtype(39, typeof(SpellPowerFlat))]
[Subtype(40, typeof(LowHpTurnStartHealPercent))]
[Subtype(41, typeof(LowHpSummon))]
[Subtype(42, typeof(MeleeHitGuardPerRarity))]
[Subtype(43, typeof(RangedSplashPercent))]
[Subtype(44, typeof(MoneyPercent))]
[Subtype(45, typeof(ExpPercent))]
[Subtype(46, typeof(WeaponLifestealPercent))]
[Subtype(47, typeof(DamageLifestealPercent))]
[Subtype(48, typeof(MeleeThornsPercent))]
[Subtype(49, typeof(TurnStartHealPercent))]
[Subtype(50, typeof(TurnStartManaPercent))]
[Subtype(51, typeof(FirstHitGuardPercent))]
[Subtype(52, typeof(FirstStrikeDamagePercent))]
[Subtype(53, typeof(DamagePercentVsRace))]
[Subtype(54, typeof(ElementResistancePercent))]
[Subtype(55, typeof(HealingReceivedPercent))]
[Subtype(56, typeof(HealingGivenPercent))]
[Subtype(57, typeof(SpellHitManaPercent))]
[Subtype(58, typeof(DamagePercentVsLowHp))]
[Subtype(59, typeof(DamagePercentVsLargerMaxHp))]
[Subtype(60, typeof(BattleStartWeaponPowerPercent))]
[Subtype(61, typeof(FreeSpellChance))]
[Subtype(62, typeof(BattleStartBarrierPercent))]
[Subtype(63, typeof(BattleStartPartyStatsPercent))]
[Subtype(64, typeof(OnHitBurn))]
[Subtype(65, typeof(OnHitSlow))]
[Subtype(66, typeof(OnHitArmorShred))]
[Subtype(67, typeof(TurnStartCleanseChance))]
[Subtype(68, typeof(KillRestorePercent))]
[Subtype(69, typeof(EvadeNextAttackPercent))]
[Subtype(70, typeof(DeathSave))]
[Subtype(71, typeof(SpellChainPercent))]
[Subtype(72, typeof(FirstTurnAp))]
[Subtype(73, typeof(AllyLowHpBarrier))]
[Subtype(74, typeof(OnHitStunChance))]
[Subtype(75, typeof(OnHitPoison))]
[Subtype(76, typeof(LowHpFury))]
[Subtype(77, typeof(PartyRevive))]
[Subtype(78, typeof(TurnStartStar))]
[Subtype(79, typeof(PartyDamageArmorPercent))]
[Subtype(80, typeof(CritDamagePercent))]
[Subtype(81, typeof(AllMoneyPercent))]
[Subtype(82, typeof(LuckPerPlatinum))]
[Subtype(83, typeof(SpellAddElement))]
[Subtype(84, typeof(DamagePercentVsSlower))]
[Subtype(85, typeof(DamageAndPierceVsLargerMaxHp))]
[Subtype(86, typeof(BonusBasicAttackPercent))]
[Subtype(87, typeof(GoldenApexChoice))]
[Subtype(88, typeof(UnreducibleCleavePercent))]
[Subtype(89, typeof(CleavePercent))]
[Subtype(90, typeof(WeaponPowerFromArmorPercent))]
[Subtype(91, typeof(PartyManaDrainOnHitPercent))]
[Subtype(92, typeof(BonusDamageFromArmorPercent))]
[Subtype(93, typeof(MarkOnHit))]
[Subtype(94, typeof(AllStatsOnDamage))]
[Subtype(95, typeof(SummonEmpowerment))]
[Subtype(96, typeof(OffhandArmorPiercePercent))]
[Subtype(97, typeof(WeaponCritPercentVsClass))]
[Subtype(98, typeof(ManaRetaliation))]
[Subtype(99, typeof(IncomingRaceDamagePercent))]
[Subtype(100, typeof(RestoreManaOnElementalHitPercent))]
[Subtype(101, typeof(AllStatsOnNonbasicSpellDamagePerTier))]
[Subtype(102, typeof(DamageCharge))]
[Subtype(103, typeof(ArmorFromMaxHpPercent))]
[Subtype(104, typeof(MissingHpSpellWard))]
[Subtype(105, typeof(DamagePercentVsWounded))]
[Subtype(106, typeof(ElementResistance))]
[Subtype(107, typeof(CritVsTargets))]
[Subtype(108, typeof(AlwaysHit))]
[Subtype(109, typeof(CriticalChainDamagePercent))]
[Subtype(110, typeof(PrismBasicDamage))]
[Subtype(111, typeof(AbsorbElementSpellChance))]
[Subtype(112, typeof(TurningSeasons))]
[Subtype(113, typeof(ArmorPierceBonus))]
[Subtype(114, typeof(StunOnHitChance))]
[Subtype(115, typeof(TurnAndSpeedLock))]
[Subtype(116, typeof(SpellReflectPercent))]
[Subtype(117, typeof(ExtraTargetSpell))]
[Subtype(118, typeof(SecondStrike))]
[Subtype(119, typeof(FifthAttackBoost))]
[Subtype(120, typeof(SpellCostMarkOnDamage))]
[Subtype(121, typeof(AvalancheCounters))]
[Subtype(122, typeof(ArmorBreakOnHit))]
[Subtype(123, typeof(LethalSurviveChance))]
[Subtype(124, typeof(DamagePerEvasion))]
[Subtype(125, typeof(PerRuneDamagePierce))]
[Subtype(126, typeof(SharedBurden))]
[Subtype(127, typeof(Heal))]
[Subtype(128, typeof(RestoreMana))]
[Subtype(129, typeof(Cure))]
[Subtype(130, typeof(RootAp))]
[Subtype(131, typeof(PoisonDot))]
[Subtype(132, typeof(StunChance))]
[Subtype(133, typeof(AllStatsPercent))]
[Subtype(134, typeof(DefensePercent))]
[Subtype(135, typeof(CritChancePercent))]
[Subtype(136, typeof(ArmorPiercePercent))]
[Subtype(137, typeof(OutgoingAttackDamagePercent))]
[Subtype(138, typeof(EliteDamagePercent))]
[Subtype(139, typeof(IncomingWeaponDamagePercent))]
[Subtype(140, typeof(TurnStartAp))]
[Subtype(141, typeof(ControlImmune))]
[Subtype(142, typeof(DebuffImmune))]
[Subtype(143, typeof(BarrierPercent))]
[Subtype(144, typeof(RiseAgainPercent))]
[Subtype(145, typeof(Undying))]
[Subtype(146, typeof(TrapSpring))]
[Subtype(147, typeof(TrapSpellRune))]
[Subtype(148, typeof(TrapSentry))]
[Subtype(149, typeof(TrapTripwire))]
[Subtype(150, typeof(TrapSmoke))]
[Subtype(151, typeof(TrapFrostGlyph))]
[Subtype(152, typeof(TrapWeightedNet))]
[Subtype(153, typeof(TrapGravityWell))]
public abstract partial record Effect
{
    /// <summary>The record names' common start: a subtype is <c>effect.&lt;the old type&gt;</c>.</summary>
    public const string Prefix = "effect.";

    /// <summary>The old game's type string of this effect (<c>max-hp-per-levels</c> …): its record name without <see cref="Prefix"/>.</summary>
    public string Type => TypeOf(GetType());

    /// <summary>The old game's type string of the effect subtype <paramref name="type"/>.</summary>
    public static string TypeOf(Type type) => type.GetCustomAttribute<RecordAttribute>(false)!.Name[Prefix.Length..];

    /// <summary>Every subtype, in tag order, by the old game's type string.</summary>
    public static IReadOnlyDictionary<string, Type> Types { get; } =
        typeof(Effect).GetCustomAttributes<SubtypeAttribute>(false).OrderBy(s => s.Tag).ToDictionary(s => TypeOf(s.Type), s => s.Type);

    /// <summary>The union's version 1 (GM2 step 1): the 22 types the races use and <c>trap-limit-flat</c>, tags 1–23 as every later version keeps them.</summary>
    [Record("effect", 1)]
    [Subtype(1, typeof(MaxHpPerLevels))]
    [Subtype(2, typeof(MaxManaPerLevels))]
    [Subtype(3, typeof(MaxHpPercent))]
    [Subtype(4, typeof(UnarmedPowerPerLevels))]
    [Subtype(5, typeof(UnarmedName))]
    [Subtype(6, typeof(SpellCostPercent))]
    [Subtype(7, typeof(TrapLimitFlat))]
    [Subtype(8, typeof(HealingDisabled))]
    [Subtype(9, typeof(SpellcastingDisabled))]
    [Subtype(10, typeof(DebuffImmunity))]
    [Subtype(11, typeof(StatPermanentPercent))]
    [Subtype(12, typeof(DefensePermanentPercent))]
    [Subtype(13, typeof(DefenseFlatPerEnemy))]
    [Subtype(14, typeof(DefenseCap))]
    [Subtype(15, typeof(EquipmentRestriction))]
    [Subtype(16, typeof(AllStatsFlatPerLevelUp))]
    [Subtype(17, typeof(IncomingSpellDamagePercent))]
    [Subtype(18, typeof(TurnStartRestorePercent))]
    [Subtype(19, typeof(SpellDamageManaBurnPercent))]
    [Subtype(20, typeof(IncomingSpellMissChance))]
    [Subtype(21, typeof(ConditionalStatsPercentVsHigherMaxHp))]
    [Subtype(22, typeof(DeathSaveDecay))]
    [Subtype(23, typeof(SpellPowerPercent))]
    public abstract record V1;

    /// <summary>The union's version 2 (GM3 step 8): version 1's and the kinds the artifacts, weapons and armour hold, tags 1–126 as version 3 keeps them.</summary>
    [Record("effect", 2)]
    [Subtype(1, typeof(MaxHpPerLevels))]
    [Subtype(2, typeof(MaxManaPerLevels))]
    [Subtype(3, typeof(MaxHpPercent))]
    [Subtype(4, typeof(UnarmedPowerPerLevels))]
    [Subtype(5, typeof(UnarmedName))]
    [Subtype(6, typeof(SpellCostPercent))]
    [Subtype(7, typeof(TrapLimitFlat))]
    [Subtype(8, typeof(HealingDisabled))]
    [Subtype(9, typeof(SpellcastingDisabled))]
    [Subtype(10, typeof(DebuffImmunity))]
    [Subtype(11, typeof(StatPermanentPercent))]
    [Subtype(12, typeof(DefensePermanentPercent))]
    [Subtype(13, typeof(DefenseFlatPerEnemy))]
    [Subtype(14, typeof(DefenseCap))]
    [Subtype(15, typeof(EquipmentRestriction))]
    [Subtype(16, typeof(AllStatsFlatPerLevelUp))]
    [Subtype(17, typeof(IncomingSpellDamagePercent))]
    [Subtype(18, typeof(TurnStartRestorePercent))]
    [Subtype(19, typeof(SpellDamageManaBurnPercent))]
    [Subtype(20, typeof(IncomingSpellMissChance))]
    [Subtype(21, typeof(ConditionalStatsPercentVsHigherMaxHp))]
    [Subtype(22, typeof(DeathSaveDecay))]
    [Subtype(23, typeof(SpellPowerPercent))]
    [Subtype(24, typeof(StatFlat))]
    [Subtype(25, typeof(StatPercent))]
    [Subtype(26, typeof(MaxHpFlat))]
    [Subtype(27, typeof(MaxManaFlat))]
    [Subtype(28, typeof(MaxManaPercent))]
    [Subtype(29, typeof(WeaponPowerFlat))]
    [Subtype(30, typeof(WeaponPowerPercent))]
    [Subtype(31, typeof(ArmorFlat))]
    [Subtype(32, typeof(ArmorPercent))]
    [Subtype(33, typeof(EvasionFlat))]
    [Subtype(34, typeof(EvasionPercent))]
    [Subtype(35, typeof(WeaponHitFlat))]
    [Subtype(36, typeof(WeaponHitPercent))]
    [Subtype(37, typeof(WeaponCritFlat))]
    [Subtype(38, typeof(SpellCostFlat))]
    [Subtype(39, typeof(SpellPowerFlat))]
    [Subtype(40, typeof(LowHpTurnStartHealPercent))]
    [Subtype(41, typeof(LowHpSummon))]
    [Subtype(42, typeof(MeleeHitGuardPerRarity))]
    [Subtype(43, typeof(RangedSplashPercent))]
    [Subtype(44, typeof(MoneyPercent))]
    [Subtype(45, typeof(ExpPercent))]
    [Subtype(46, typeof(WeaponLifestealPercent))]
    [Subtype(47, typeof(DamageLifestealPercent))]
    [Subtype(48, typeof(MeleeThornsPercent))]
    [Subtype(49, typeof(TurnStartHealPercent))]
    [Subtype(50, typeof(TurnStartManaPercent))]
    [Subtype(51, typeof(FirstHitGuardPercent))]
    [Subtype(52, typeof(FirstStrikeDamagePercent))]
    [Subtype(53, typeof(DamagePercentVsRace))]
    [Subtype(54, typeof(ElementResistancePercent))]
    [Subtype(55, typeof(HealingReceivedPercent))]
    [Subtype(56, typeof(HealingGivenPercent))]
    [Subtype(57, typeof(SpellHitManaPercent))]
    [Subtype(58, typeof(DamagePercentVsLowHp))]
    [Subtype(59, typeof(DamagePercentVsLargerMaxHp))]
    [Subtype(60, typeof(BattleStartWeaponPowerPercent))]
    [Subtype(61, typeof(FreeSpellChance))]
    [Subtype(62, typeof(BattleStartBarrierPercent))]
    [Subtype(63, typeof(BattleStartPartyStatsPercent))]
    [Subtype(64, typeof(OnHitBurn))]
    [Subtype(65, typeof(OnHitSlow))]
    [Subtype(66, typeof(OnHitArmorShred))]
    [Subtype(67, typeof(TurnStartCleanseChance))]
    [Subtype(68, typeof(KillRestorePercent))]
    [Subtype(69, typeof(EvadeNextAttackPercent))]
    [Subtype(70, typeof(DeathSave))]
    [Subtype(71, typeof(SpellChainPercent))]
    [Subtype(72, typeof(FirstTurnAp))]
    [Subtype(73, typeof(AllyLowHpBarrier))]
    [Subtype(74, typeof(OnHitStunChance))]
    [Subtype(75, typeof(OnHitPoison))]
    [Subtype(76, typeof(LowHpFury))]
    [Subtype(77, typeof(PartyRevive))]
    [Subtype(78, typeof(TurnStartStar))]
    [Subtype(79, typeof(PartyDamageArmorPercent))]
    [Subtype(80, typeof(CritDamagePercent))]
    [Subtype(81, typeof(AllMoneyPercent))]
    [Subtype(82, typeof(LuckPerPlatinum))]
    [Subtype(83, typeof(SpellAddElement))]
    [Subtype(84, typeof(DamagePercentVsSlower))]
    [Subtype(85, typeof(DamageAndPierceVsLargerMaxHp))]
    [Subtype(86, typeof(BonusBasicAttackPercent))]
    [Subtype(87, typeof(GoldenApexChoice))]
    [Subtype(88, typeof(UnreducibleCleavePercent))]
    [Subtype(89, typeof(CleavePercent))]
    [Subtype(90, typeof(WeaponPowerFromArmorPercent))]
    [Subtype(91, typeof(PartyManaDrainOnHitPercent))]
    [Subtype(92, typeof(BonusDamageFromArmorPercent))]
    [Subtype(93, typeof(MarkOnHit))]
    [Subtype(94, typeof(AllStatsOnDamage))]
    [Subtype(95, typeof(SummonEmpowerment))]
    [Subtype(96, typeof(OffhandArmorPiercePercent))]
    [Subtype(97, typeof(WeaponCritPercentVsClass))]
    [Subtype(98, typeof(ManaRetaliation))]
    [Subtype(99, typeof(IncomingRaceDamagePercent))]
    [Subtype(100, typeof(RestoreManaOnElementalHitPercent))]
    [Subtype(101, typeof(AllStatsOnNonbasicSpellDamagePerTier))]
    [Subtype(102, typeof(DamageCharge))]
    [Subtype(103, typeof(ArmorFromMaxHpPercent))]
    [Subtype(104, typeof(MissingHpSpellWard))]
    [Subtype(105, typeof(DamagePercentVsWounded))]
    [Subtype(106, typeof(ElementResistance))]
    [Subtype(107, typeof(CritVsTargets))]
    [Subtype(108, typeof(AlwaysHit))]
    [Subtype(109, typeof(CriticalChainDamagePercent))]
    [Subtype(110, typeof(PrismBasicDamage))]
    [Subtype(111, typeof(AbsorbElementSpellChance))]
    [Subtype(112, typeof(TurningSeasons))]
    [Subtype(113, typeof(ArmorPierceBonus))]
    [Subtype(114, typeof(StunOnHitChance))]
    [Subtype(115, typeof(TurnAndSpeedLock))]
    [Subtype(116, typeof(SpellReflectPercent))]
    [Subtype(117, typeof(ExtraTargetSpell))]
    [Subtype(118, typeof(SecondStrike))]
    [Subtype(119, typeof(FifthAttackBoost))]
    [Subtype(120, typeof(SpellCostMarkOnDamage))]
    [Subtype(121, typeof(AvalancheCounters))]
    [Subtype(122, typeof(ArmorBreakOnHit))]
    [Subtype(123, typeof(LethalSurviveChance))]
    [Subtype(124, typeof(DamagePerEvasion))]
    [Subtype(125, typeof(PerRuneDamagePierce))]
    [Subtype(126, typeof(SharedBurden))]
    public abstract record V2;

    /// <summary>The union's version 3 (GM6 step A2): version 2 and the 27 kinds only the consumables name, tags 1–153.</summary>
    [Record("effect", 3)]
    [Subtype(1, typeof(MaxHpPerLevels))]
    [Subtype(2, typeof(MaxManaPerLevels))]
    [Subtype(3, typeof(MaxHpPercent))]
    [Subtype(4, typeof(UnarmedPowerPerLevels))]
    [Subtype(5, typeof(UnarmedName))]
    [Subtype(6, typeof(SpellCostPercent))]
    [Subtype(7, typeof(TrapLimitFlat))]
    [Subtype(8, typeof(HealingDisabled))]
    [Subtype(9, typeof(SpellcastingDisabled))]
    [Subtype(10, typeof(DebuffImmunity))]
    [Subtype(11, typeof(StatPermanentPercent))]
    [Subtype(12, typeof(DefensePermanentPercent))]
    [Subtype(13, typeof(DefenseFlatPerEnemy))]
    [Subtype(14, typeof(DefenseCap))]
    [Subtype(15, typeof(EquipmentRestriction))]
    [Subtype(16, typeof(AllStatsFlatPerLevelUp))]
    [Subtype(17, typeof(IncomingSpellDamagePercent))]
    [Subtype(18, typeof(TurnStartRestorePercent))]
    [Subtype(19, typeof(SpellDamageManaBurnPercent))]
    [Subtype(20, typeof(IncomingSpellMissChance))]
    [Subtype(21, typeof(ConditionalStatsPercentVsHigherMaxHp))]
    [Subtype(22, typeof(DeathSaveDecay))]
    [Subtype(23, typeof(SpellPowerPercent))]
    [Subtype(24, typeof(StatFlat))]
    [Subtype(25, typeof(StatPercent))]
    [Subtype(26, typeof(MaxHpFlat))]
    [Subtype(27, typeof(MaxManaFlat))]
    [Subtype(28, typeof(MaxManaPercent))]
    [Subtype(29, typeof(WeaponPowerFlat))]
    [Subtype(30, typeof(WeaponPowerPercent))]
    [Subtype(31, typeof(ArmorFlat))]
    [Subtype(32, typeof(ArmorPercent))]
    [Subtype(33, typeof(EvasionFlat))]
    [Subtype(34, typeof(EvasionPercent))]
    [Subtype(35, typeof(WeaponHitFlat))]
    [Subtype(36, typeof(WeaponHitPercent))]
    [Subtype(37, typeof(WeaponCritFlat))]
    [Subtype(38, typeof(SpellCostFlat))]
    [Subtype(39, typeof(SpellPowerFlat))]
    [Subtype(40, typeof(LowHpTurnStartHealPercent))]
    [Subtype(41, typeof(LowHpSummon))]
    [Subtype(42, typeof(MeleeHitGuardPerRarity))]
    [Subtype(43, typeof(RangedSplashPercent))]
    [Subtype(44, typeof(MoneyPercent))]
    [Subtype(45, typeof(ExpPercent))]
    [Subtype(46, typeof(WeaponLifestealPercent))]
    [Subtype(47, typeof(DamageLifestealPercent))]
    [Subtype(48, typeof(MeleeThornsPercent))]
    [Subtype(49, typeof(TurnStartHealPercent))]
    [Subtype(50, typeof(TurnStartManaPercent))]
    [Subtype(51, typeof(FirstHitGuardPercent))]
    [Subtype(52, typeof(FirstStrikeDamagePercent))]
    [Subtype(53, typeof(DamagePercentVsRace))]
    [Subtype(54, typeof(ElementResistancePercent))]
    [Subtype(55, typeof(HealingReceivedPercent))]
    [Subtype(56, typeof(HealingGivenPercent))]
    [Subtype(57, typeof(SpellHitManaPercent))]
    [Subtype(58, typeof(DamagePercentVsLowHp))]
    [Subtype(59, typeof(DamagePercentVsLargerMaxHp))]
    [Subtype(60, typeof(BattleStartWeaponPowerPercent))]
    [Subtype(61, typeof(FreeSpellChance))]
    [Subtype(62, typeof(BattleStartBarrierPercent))]
    [Subtype(63, typeof(BattleStartPartyStatsPercent))]
    [Subtype(64, typeof(OnHitBurn))]
    [Subtype(65, typeof(OnHitSlow))]
    [Subtype(66, typeof(OnHitArmorShred))]
    [Subtype(67, typeof(TurnStartCleanseChance))]
    [Subtype(68, typeof(KillRestorePercent))]
    [Subtype(69, typeof(EvadeNextAttackPercent))]
    [Subtype(70, typeof(DeathSave))]
    [Subtype(71, typeof(SpellChainPercent))]
    [Subtype(72, typeof(FirstTurnAp))]
    [Subtype(73, typeof(AllyLowHpBarrier))]
    [Subtype(74, typeof(OnHitStunChance))]
    [Subtype(75, typeof(OnHitPoison))]
    [Subtype(76, typeof(LowHpFury))]
    [Subtype(77, typeof(PartyRevive))]
    [Subtype(78, typeof(TurnStartStar))]
    [Subtype(79, typeof(PartyDamageArmorPercent))]
    [Subtype(80, typeof(CritDamagePercent))]
    [Subtype(81, typeof(AllMoneyPercent))]
    [Subtype(82, typeof(LuckPerPlatinum))]
    [Subtype(83, typeof(SpellAddElement))]
    [Subtype(84, typeof(DamagePercentVsSlower))]
    [Subtype(85, typeof(DamageAndPierceVsLargerMaxHp))]
    [Subtype(86, typeof(BonusBasicAttackPercent))]
    [Subtype(87, typeof(GoldenApexChoice))]
    [Subtype(88, typeof(UnreducibleCleavePercent))]
    [Subtype(89, typeof(CleavePercent))]
    [Subtype(90, typeof(WeaponPowerFromArmorPercent))]
    [Subtype(91, typeof(PartyManaDrainOnHitPercent))]
    [Subtype(92, typeof(BonusDamageFromArmorPercent))]
    [Subtype(93, typeof(MarkOnHit))]
    [Subtype(94, typeof(AllStatsOnDamage))]
    [Subtype(95, typeof(SummonEmpowerment))]
    [Subtype(96, typeof(OffhandArmorPiercePercent))]
    [Subtype(97, typeof(WeaponCritPercentVsClass))]
    [Subtype(98, typeof(ManaRetaliation))]
    [Subtype(99, typeof(IncomingRaceDamagePercent))]
    [Subtype(100, typeof(RestoreManaOnElementalHitPercent))]
    [Subtype(101, typeof(AllStatsOnNonbasicSpellDamagePerTier))]
    [Subtype(102, typeof(DamageCharge))]
    [Subtype(103, typeof(ArmorFromMaxHpPercent))]
    [Subtype(104, typeof(MissingHpSpellWard))]
    [Subtype(105, typeof(DamagePercentVsWounded))]
    [Subtype(106, typeof(ElementResistance))]
    [Subtype(107, typeof(CritVsTargets))]
    [Subtype(108, typeof(AlwaysHit))]
    [Subtype(109, typeof(CriticalChainDamagePercent))]
    [Subtype(110, typeof(PrismBasicDamage))]
    [Subtype(111, typeof(AbsorbElementSpellChance))]
    [Subtype(112, typeof(TurningSeasons))]
    [Subtype(113, typeof(ArmorPierceBonus))]
    [Subtype(114, typeof(StunOnHitChance))]
    [Subtype(115, typeof(TurnAndSpeedLock))]
    [Subtype(116, typeof(SpellReflectPercent))]
    [Subtype(117, typeof(ExtraTargetSpell))]
    [Subtype(118, typeof(SecondStrike))]
    [Subtype(119, typeof(FifthAttackBoost))]
    [Subtype(120, typeof(SpellCostMarkOnDamage))]
    [Subtype(121, typeof(AvalancheCounters))]
    [Subtype(122, typeof(ArmorBreakOnHit))]
    [Subtype(123, typeof(LethalSurviveChance))]
    [Subtype(124, typeof(DamagePerEvasion))]
    [Subtype(125, typeof(PerRuneDamagePierce))]
    [Subtype(126, typeof(SharedBurden))]
    [Subtype(127, typeof(Heal))]
    [Subtype(128, typeof(RestoreMana))]
    [Subtype(129, typeof(Cure))]
    [Subtype(130, typeof(RootAp))]
    [Subtype(131, typeof(PoisonDot))]
    [Subtype(132, typeof(StunChance))]
    [Subtype(133, typeof(AllStatsPercent))]
    [Subtype(134, typeof(DefensePercent))]
    [Subtype(135, typeof(CritChancePercent))]
    [Subtype(136, typeof(ArmorPiercePercent))]
    [Subtype(137, typeof(OutgoingAttackDamagePercent))]
    [Subtype(138, typeof(EliteDamagePercent))]
    [Subtype(139, typeof(IncomingWeaponDamagePercent))]
    [Subtype(140, typeof(TurnStartAp))]
    [Subtype(141, typeof(ControlImmune))]
    [Subtype(142, typeof(DebuffImmune))]
    [Subtype(143, typeof(BarrierPercent))]
    [Subtype(144, typeof(RiseAgainPercent))]
    [Subtype(145, typeof(Undying))]
    [Subtype(146, typeof(TrapSpring))]
    [Subtype(147, typeof(TrapSpellRune))]
    [Subtype(148, typeof(TrapSentry))]
    [Subtype(149, typeof(TrapTripwire))]
    [Subtype(150, typeof(TrapSmoke))]
    [Subtype(151, typeof(TrapFrostGlyph))]
    [Subtype(152, typeof(TrapWeightedNet))]
    [Subtype(153, typeof(TrapGravityWell))]
    public abstract record V3;

    /// <summary>The union's version 4 (GM5 steps A8 and A10): version 3 and the 91 kinds of the classes, tags 1–244.</summary>
    [Record("effect", 4)]
    [Subtype(1, typeof(MaxHpPerLevels))]
    [Subtype(2, typeof(MaxManaPerLevels))]
    [Subtype(3, typeof(MaxHpPercent))]
    [Subtype(4, typeof(UnarmedPowerPerLevels))]
    [Subtype(5, typeof(UnarmedName))]
    [Subtype(6, typeof(SpellCostPercent))]
    [Subtype(7, typeof(TrapLimitFlat))]
    [Subtype(8, typeof(HealingDisabled))]
    [Subtype(9, typeof(SpellcastingDisabled))]
    [Subtype(10, typeof(DebuffImmunity))]
    [Subtype(11, typeof(StatPermanentPercent))]
    [Subtype(12, typeof(DefensePermanentPercent))]
    [Subtype(13, typeof(DefenseFlatPerEnemy))]
    [Subtype(14, typeof(DefenseCap))]
    [Subtype(15, typeof(EquipmentRestriction))]
    [Subtype(16, typeof(AllStatsFlatPerLevelUp))]
    [Subtype(17, typeof(IncomingSpellDamagePercent))]
    [Subtype(18, typeof(TurnStartRestorePercent))]
    [Subtype(19, typeof(SpellDamageManaBurnPercent))]
    [Subtype(20, typeof(IncomingSpellMissChance))]
    [Subtype(21, typeof(ConditionalStatsPercentVsHigherMaxHp))]
    [Subtype(22, typeof(DeathSaveDecay))]
    [Subtype(23, typeof(SpellPowerPercent))]
    [Subtype(24, typeof(StatFlat))]
    [Subtype(25, typeof(StatPercent))]
    [Subtype(26, typeof(MaxHpFlat))]
    [Subtype(27, typeof(MaxManaFlat))]
    [Subtype(28, typeof(MaxManaPercent))]
    [Subtype(29, typeof(WeaponPowerFlat))]
    [Subtype(30, typeof(WeaponPowerPercent))]
    [Subtype(31, typeof(ArmorFlat))]
    [Subtype(32, typeof(ArmorPercent))]
    [Subtype(33, typeof(EvasionFlat))]
    [Subtype(34, typeof(EvasionPercent))]
    [Subtype(35, typeof(WeaponHitFlat))]
    [Subtype(36, typeof(WeaponHitPercent))]
    [Subtype(37, typeof(WeaponCritFlat))]
    [Subtype(38, typeof(SpellCostFlat))]
    [Subtype(39, typeof(SpellPowerFlat))]
    [Subtype(40, typeof(LowHpTurnStartHealPercent))]
    [Subtype(41, typeof(LowHpSummon))]
    [Subtype(42, typeof(MeleeHitGuardPerRarity))]
    [Subtype(43, typeof(RangedSplashPercent))]
    [Subtype(44, typeof(MoneyPercent))]
    [Subtype(45, typeof(ExpPercent))]
    [Subtype(46, typeof(WeaponLifestealPercent))]
    [Subtype(47, typeof(DamageLifestealPercent))]
    [Subtype(48, typeof(MeleeThornsPercent))]
    [Subtype(49, typeof(TurnStartHealPercent))]
    [Subtype(50, typeof(TurnStartManaPercent))]
    [Subtype(51, typeof(FirstHitGuardPercent))]
    [Subtype(52, typeof(FirstStrikeDamagePercent))]
    [Subtype(53, typeof(DamagePercentVsRace))]
    [Subtype(54, typeof(ElementResistancePercent))]
    [Subtype(55, typeof(HealingReceivedPercent))]
    [Subtype(56, typeof(HealingGivenPercent))]
    [Subtype(57, typeof(SpellHitManaPercent))]
    [Subtype(58, typeof(DamagePercentVsLowHp))]
    [Subtype(59, typeof(DamagePercentVsLargerMaxHp))]
    [Subtype(60, typeof(BattleStartWeaponPowerPercent))]
    [Subtype(61, typeof(FreeSpellChance))]
    [Subtype(62, typeof(BattleStartBarrierPercent))]
    [Subtype(63, typeof(BattleStartPartyStatsPercent))]
    [Subtype(64, typeof(OnHitBurn))]
    [Subtype(65, typeof(OnHitSlow))]
    [Subtype(66, typeof(OnHitArmorShred))]
    [Subtype(67, typeof(TurnStartCleanseChance))]
    [Subtype(68, typeof(KillRestorePercent))]
    [Subtype(69, typeof(EvadeNextAttackPercent))]
    [Subtype(70, typeof(DeathSave))]
    [Subtype(71, typeof(SpellChainPercent))]
    [Subtype(72, typeof(FirstTurnAp))]
    [Subtype(73, typeof(AllyLowHpBarrier))]
    [Subtype(74, typeof(OnHitStunChance))]
    [Subtype(75, typeof(OnHitPoison))]
    [Subtype(76, typeof(LowHpFury))]
    [Subtype(77, typeof(PartyRevive))]
    [Subtype(78, typeof(TurnStartStar))]
    [Subtype(79, typeof(PartyDamageArmorPercent))]
    [Subtype(80, typeof(CritDamagePercent))]
    [Subtype(81, typeof(AllMoneyPercent))]
    [Subtype(82, typeof(LuckPerPlatinum))]
    [Subtype(83, typeof(SpellAddElement))]
    [Subtype(84, typeof(DamagePercentVsSlower))]
    [Subtype(85, typeof(DamageAndPierceVsLargerMaxHp))]
    [Subtype(86, typeof(BonusBasicAttackPercent))]
    [Subtype(87, typeof(GoldenApexChoice))]
    [Subtype(88, typeof(UnreducibleCleavePercent))]
    [Subtype(89, typeof(CleavePercent))]
    [Subtype(90, typeof(WeaponPowerFromArmorPercent))]
    [Subtype(91, typeof(PartyManaDrainOnHitPercent))]
    [Subtype(92, typeof(BonusDamageFromArmorPercent))]
    [Subtype(93, typeof(MarkOnHit))]
    [Subtype(94, typeof(AllStatsOnDamage))]
    [Subtype(95, typeof(SummonEmpowerment))]
    [Subtype(96, typeof(OffhandArmorPiercePercent))]
    [Subtype(97, typeof(WeaponCritPercentVsClass))]
    [Subtype(98, typeof(ManaRetaliation))]
    [Subtype(99, typeof(IncomingRaceDamagePercent))]
    [Subtype(100, typeof(RestoreManaOnElementalHitPercent))]
    [Subtype(101, typeof(AllStatsOnNonbasicSpellDamagePerTier))]
    [Subtype(102, typeof(DamageCharge))]
    [Subtype(103, typeof(ArmorFromMaxHpPercent))]
    [Subtype(104, typeof(MissingHpSpellWard))]
    [Subtype(105, typeof(DamagePercentVsWounded))]
    [Subtype(106, typeof(ElementResistance))]
    [Subtype(107, typeof(CritVsTargets))]
    [Subtype(108, typeof(AlwaysHit))]
    [Subtype(109, typeof(CriticalChainDamagePercent))]
    [Subtype(110, typeof(PrismBasicDamage))]
    [Subtype(111, typeof(AbsorbElementSpellChance))]
    [Subtype(112, typeof(TurningSeasons))]
    [Subtype(113, typeof(ArmorPierceBonus))]
    [Subtype(114, typeof(StunOnHitChance))]
    [Subtype(115, typeof(TurnAndSpeedLock))]
    [Subtype(116, typeof(SpellReflectPercent))]
    [Subtype(117, typeof(ExtraTargetSpell))]
    [Subtype(118, typeof(SecondStrike))]
    [Subtype(119, typeof(FifthAttackBoost))]
    [Subtype(120, typeof(SpellCostMarkOnDamage))]
    [Subtype(121, typeof(AvalancheCounters))]
    [Subtype(122, typeof(ArmorBreakOnHit))]
    [Subtype(123, typeof(LethalSurviveChance))]
    [Subtype(124, typeof(DamagePerEvasion))]
    [Subtype(125, typeof(PerRuneDamagePierce))]
    [Subtype(126, typeof(SharedBurden))]
    [Subtype(127, typeof(Heal))]
    [Subtype(128, typeof(RestoreMana))]
    [Subtype(129, typeof(Cure))]
    [Subtype(130, typeof(RootAp))]
    [Subtype(131, typeof(PoisonDot))]
    [Subtype(132, typeof(StunChance))]
    [Subtype(133, typeof(AllStatsPercent))]
    [Subtype(134, typeof(DefensePercent))]
    [Subtype(135, typeof(CritChancePercent))]
    [Subtype(136, typeof(ArmorPiercePercent))]
    [Subtype(137, typeof(OutgoingAttackDamagePercent))]
    [Subtype(138, typeof(EliteDamagePercent))]
    [Subtype(139, typeof(IncomingWeaponDamagePercent))]
    [Subtype(140, typeof(TurnStartAp))]
    [Subtype(141, typeof(ControlImmune))]
    [Subtype(142, typeof(DebuffImmune))]
    [Subtype(143, typeof(BarrierPercent))]
    [Subtype(144, typeof(RiseAgainPercent))]
    [Subtype(145, typeof(Undying))]
    [Subtype(146, typeof(TrapSpring))]
    [Subtype(147, typeof(TrapSpellRune))]
    [Subtype(148, typeof(TrapSentry))]
    [Subtype(149, typeof(TrapTripwire))]
    [Subtype(150, typeof(TrapSmoke))]
    [Subtype(151, typeof(TrapFrostGlyph))]
    [Subtype(152, typeof(TrapWeightedNet))]
    [Subtype(153, typeof(TrapGravityWell))]
    [Subtype(154, typeof(AllStatsPermanentPercent))]
    [Subtype(155, typeof(AllStatsPermanentPercentPerClassLevel))]
    [Subtype(156, typeof(StatPermanentPercentPerEnemy))]
    [Subtype(157, typeof(CombatAllStatsPercentPerGold))]
    [Subtype(158, typeof(CombatAllStatsPercentPerTurn))]
    [Subtype(159, typeof(ShareArtifactStatsPercent))]
    [Subtype(160, typeof(ArtifactStatPowerPercent))]
    [Subtype(161, typeof(StanceBonusPercent))]
    [Subtype(162, typeof(TurnMeterGainPercent))]
    [Subtype(163, typeof(EquipmentArmorPercent))]
    [Subtype(164, typeof(HeavyArmorEvasionPenaltyReduction))]
    [Subtype(165, typeof(SummonBaseStatsPercent))]
    [Subtype(166, typeof(NaturalWeapon))]
    [Subtype(167, typeof(WeaponPowerMultiplier))]
    [Subtype(168, typeof(WeaponScaling))]
    [Subtype(169, typeof(WeaponHitPercentPerEnemy))]
    [Subtype(170, typeof(WeaponHitAlways))]
    [Subtype(171, typeof(WeaponCritAlways))]
    [Subtype(172, typeof(WeaponCritDisabled))]
    [Subtype(173, typeof(WeaponArmorPiercePercent))]
    [Subtype(174, typeof(WeaponPowerPercentVsRace))]
    [Subtype(175, typeof(WeaponPowerPercentVsClass))]
    [Subtype(176, typeof(WeaponPowerPercentByUntouched))]
    [Subtype(177, typeof(FirstAttackDamagePercent))]
    [Subtype(178, typeof(WeaponDamageBeforeFirstTurnPercent))]
    [Subtype(179, typeof(RepeatTargetDamagePercent))]
    [Subtype(180, typeof(MeleeRandomBonusDamage))]
    [Subtype(181, typeof(EchoWeaponHit))]
    [Subtype(182, typeof(Riposte))]
    [Subtype(183, typeof(GambitMissRefundAp))]
    [Subtype(184, typeof(OutgoingDamagePercentPerEnemy))]
    [Subtype(185, typeof(DamagePercentVsClass))]
    [Subtype(186, typeof(DamagePercentByUntouched))]
    [Subtype(187, typeof(DamagePercentVsStunned))]
    [Subtype(188, typeof(RandomDamagePercent))]
    [Subtype(189, typeof(OffensePowerPercent))]
    [Subtype(190, typeof(SkillPowerPercent))]
    [Subtype(191, typeof(NextDamageUnreducible))]
    [Subtype(192, typeof(NextDamageOverload))]
    [Subtype(193, typeof(IncomingAttackDamagePercent))]
    [Subtype(194, typeof(IncomingDamagePercentVsClass))]
    [Subtype(195, typeof(IncomingSpellDamagePercentVsRace))]
    [Subtype(196, typeof(IncomingSpellExtraReductionChance))]
    [Subtype(197, typeof(IncomingWeaponHitPercent))]
    [Subtype(198, typeof(IncomingWeaponHitAlways))]
    [Subtype(199, typeof(ArmorPercentOnWeaponHit))]
    [Subtype(200, typeof(LichManaBarrier))]
    [Subtype(201, typeof(ReflectSpellDamagePercent))]
    [Subtype(202, typeof(ManaFromElementalSpellDamage))]
    [Subtype(203, typeof(StunImmunity))]
    [Subtype(204, typeof(UntargetableWhileOwnSummonAlive))]
    [Subtype(205, typeof(InterceptAllyAttackChance))]
    [Subtype(206, typeof(TauntChance))]
    [Subtype(207, typeof(OverhealBarrierPercent))]
    [Subtype(208, typeof(LowHpHealingPercent))]
    [Subtype(209, typeof(PoisonHealingReductionPercent))]
    [Subtype(210, typeof(BloodSupplyTurnRestore))]
    [Subtype(211, typeof(KiPoolPercentLevel))]
    [Subtype(212, typeof(KiRegenTurns))]
    [Subtype(213, typeof(TurnStartMaxHpLossPercent))]
    [Subtype(214, typeof(TrapDamagePercent))]
    [Subtype(215, typeof(TrapArmorPiercePercent))]
    [Subtype(216, typeof(TrapAdditionalTriggers))]
    [Subtype(217, typeof(TrapRetentionChance))]
    [Subtype(218, typeof(ConsumableRetentionChance))]
    [Subtype(219, typeof(ConsumablePowerPercent))]
    [Subtype(220, typeof(ActionRestriction))]
    [Subtype(221, typeof(StunFor))]
    [Subtype(222, typeof(ClassPoison))]
    [Subtype(223, typeof(DuelLock))]
    [Subtype(224, typeof(GuardAlly))]
    [Subtype(225, typeof(AllStatsPercentPerBloodSupply))]
    [Subtype(226, typeof(SkillDamage))]
    [Subtype(227, typeof(SkillHeal))]
    [Subtype(228, typeof(SkillMana))]
    [Subtype(229, typeof(DamageMaxManaPercent))]
    [Subtype(230, typeof(WeaponStrike))]
    [Subtype(231, typeof(ShiftTurnMeter))]
    [Subtype(232, typeof(Dispel))]
    [Subtype(233, typeof(StealWeapon))]
    [Subtype(234, typeof(GainBloodSupplies))]
    [Subtype(235, typeof(SetResources))]
    [Subtype(236, typeof(RefreshSkills))]
    [Subtype(237, typeof(SpreadAffliction))]
    [Subtype(238, typeof(MarkTarget))]
    [Subtype(239, typeof(PredictAction))]
    [Subtype(240, typeof(RaiseStandard))]
    [Subtype(241, typeof(SummonCreature))]
    [Subtype(242, typeof(SummonAnimals))]
    [Subtype(243, typeof(TargetPriorityFlat))]
    [Subtype(244, typeof(ReadIntent))]
    public abstract record V4;
}

/// <summary>Help texts the effects share.</summary>
static class EffectHelp
{
    public const string Interval = "How many character levels each step takes: the amount is added once for every full interval of the level (below 1: 1; a fraction rounded down).";
    public const string Element = "A spell element in small letters (fire, water, holy …); empty: every element.";
    public const string Attribute = "The attribute: strength, vitality, mind, dexterity, intelligence, wisdom, speed or luck (any other counts for nothing).";
    public const string WeaponType = "Only weapons of this type: melee, ranged, bow, magic-wand or spell-staff (empty: every weapon); a class's also one-handed, one-handed-or-bow, unarmed or natural (claws, horns).";
    public const string MaxTier = "Only spells of this tier or lower (not set: every tier).";
    public const string Threshold = "Below this share of maximum HP.";
    public const string Turns = "How many turns it lasts.";
    public const string Chance = "The chance on each hit.";
    public const string Races = "The races, by id (goblin, undead …).";
    public const string Classes = "The classes, by id (monster …).";
    public const string TrapShare = "The share of the enemy's maximum HP the trap deals.";
    public const string TrapCap = "The most damage it deals.";
}

// ---------- The sheet side: what the old race fold reads (calculateRaceEffectsUncached, app.js 1101–1164) ----------

/// <summary><c>max-hp-per-levels</c>: maximum HP + amount for every full interval of the level (Rulers of the World).</summary>
[Record("effect.max-hp-per-levels", 1)]
[Kind("Max HP per levels")]
[Help("Maximum HP rises by the amount every few character levels.")]
public sealed record MaxHpPerLevels : Effect
{
    [Field(1)] [Help("The maximum HP added for each full interval.")] [Unit("HP")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Interval)] [Unit("levels")] public double Interval { get; init; } = 1;
}

/// <summary><c>max-mana-per-levels</c>: maximum Mana + amount for every full interval of the level (Sylvan Heritage).</summary>
[Record("effect.max-mana-per-levels", 1)]
[Kind("Max Mana per levels")]
[Help("Maximum Mana rises by the amount every few character levels.")]
public sealed record MaxManaPerLevels : Effect
{
    [Field(1)] [Help("The maximum Mana added for each full interval.")] [Unit("Mana")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Interval)] [Unit("levels")] public double Interval { get; init; } = 1;
}

/// <summary><c>max-hp-percent</c>: maximum HP + amount % (Giant's Blood).</summary>
[Record("effect.max-hp-percent", 1)]
[Kind("Max HP percent")]
[Help("Maximum HP raised (or lowered) by a percentage.")]
public sealed record MaxHpPercent : Effect
{
    [Field(1)] [Help("The percentage added to maximum HP (below 0 lowers it).")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>unarmed-power-per-levels</c>: unarmed attacks' base power + amount for every full interval of the level (Natural Claws).</summary>
[Record("effect.unarmed-power-per-levels", 1)]
[Kind("Unarmed power per levels")]
[Help("Unarmed attacks gain base power every few character levels.")]
public sealed record UnarmedPowerPerLevels : Effect
{
    [Field(1)] [Help("The base power added to unarmed attacks for each full interval.")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Interval)] [Unit("levels")] public double Interval { get; init; } = 1;
}

/// <summary>
/// <c>unarmed-name</c>: what unarmed attacks are called (Natural Claws: "Claws"). Version 2 (GM5-174) adds what they are seen and
/// heard as: a race with claws strikes with them, though it counts as unarmed.
/// </summary>
[Record("effect.unarmed-name", 2)]
[Kind("Unarmed name")]
[Help("Names the character's unarmed attacks, and says what they look and sound like.")]
public sealed record UnarmedName : Effect
{
    /// <summary>What <see cref="Strikes"/> may say beside nothing, a bare fist.</summary>
    public const string Claws = "claws", Blunt = "blunt", Point = "point", Blade = "blade";

    [Field(1)] [Help("The unarmed attacks' name, as Claws (empty: no name; with several, the last one counts).")] public string Name { get; init; } = "";
    [Field(2)] [Help("What the unarmed attacks look and sound like: claws, something blunt, a point or a blade (empty: bare fists; with several, the last one named counts). It changes no number.")]
    [Choices("", Claws, Blunt, Point, Blade)] public string Strikes { get; init; } = "";

    /// <summary>Version 1 (GM2 step 1): the name alone.</summary>
    [Record("effect.unarmed-name", 1)]
    public new sealed record V1
    {
        [Field(1)] public string Name { get; init; } = "";

        /// <summary>The name kept; seen and heard as bare fists, as before.</summary>
        public UnarmedName Upgrade() => new() { Name = Name };
    }
}

/// <summary>
/// <c>spell-cost-percent</c>: spells' Mana cost − amount % (a positive amount a discount: the old cost is
/// <c>cost × (1 − total / 100)</c>, <c>app.js</c> 2387), all spells or those of a name's start, an element, a tier range,
/// summons or categories. Version 2 (GM3 step 8) adds what items give it: the artifacts' highest tier (<c>maxTier</c>,
/// <c>app.js</c> 3520–3523), the equipment's lowest tier and summons only (3397–3399, a masterwork's <c>summonOnly</c>), the
/// casters' categories and excluded element (FE <c>casterItemEffects</c>, 667–709).
/// </summary>
[Record("effect.spell-cost-percent", 2)]
[Kind("Spell cost percent")]
[Help("Makes spells cheaper (or dearer) in Mana by a percentage: every spell, or only spells whose name starts with a text, of one element, of some tiers, summons or of some categories.")]
public sealed record SpellCostPercent : Effect
{
    [Field(1)] [Help("The percentage taken off the Mana cost (below 0 makes spells dearer).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Only spells whose name starts with this text, in any case (empty: not limited by name).")] public string NamePrefix { get; init; } = "";
    [Field(3)] [Help("Only spells of this element (empty: not limited by element).")] public string Element { get; init; } = "";
    [Field(4)] [Help("Only spells of this tier or higher (not set: no lowest tier).")] public double? MinTier { get; init; }
    [Field(5)] [Help("Only spells of this tier or lower (not set: no highest tier).")] public double? MaxTier { get; init; }
    [Field(6)] [Help("Only summoning spells.")] public bool SummonOnly { get; init; }
    [Field(7)] [Help("Only spells of these categories, as a caster's stone or ink names them (empty: not limited by category).")] public IReadOnlyList<string> Categories { get; init; } = [];
    [Field(8)] [Help("Not spells of this element (empty: none left out).")] public string ExcludeElement { get; init; } = "";

    /// <summary>Version 1 (GM2 step 1): the races' fields.</summary>
    [Record("effect.spell-cost-percent", 1)]
    public new sealed record V1
    {
        [Field(1)] public double Amount { get; init; }
        [Field(2)] public string NamePrefix { get; init; } = "";
        [Field(3)] public string Element { get; init; } = "";

        /// <summary>Every field kept; not limited by tier, summons, category or an excluded element.</summary>
        public SpellCostPercent Upgrade() => new() { Amount = Amount, NamePrefix = NamePrefix, Element = Element };
    }
}

/// <summary><c>trap-limit-flat</c>: more traps active at once (no race uses it; the old race fold reads it).</summary>
[Record("effect.trap-limit-flat", 1)]
[Kind("Trap limit")]
[Help("Raises how many traps can be active at once.")]
public sealed record TrapLimitFlat : Effect
{
    [Field(1)] [Help("Traps added to the limit.")] public double Amount { get; init; }
}

/// <summary><c>healing-disabled</c>: the character can't be healed (Unliving).</summary>
[Record("effect.healing-disabled", 1)]
[Kind("Healing disabled")]
[Help("The character can't regain HP: no healing, no rest, no HP restored on level up.")]
public sealed record HealingDisabled : Effect;

/// <summary><c>spellcasting-disabled</c>: the character can't cast spells (Unliving).</summary>
[Record("effect.spellcasting-disabled", 1)]
[Kind("Spellcasting disabled")]
[Help("The character can't cast spells.")]
public sealed record SpellcastingDisabled : Effect;

/// <summary><c>debuff-immunity</c>: debuffs don't take hold (Creature of Sloth).</summary>
[Record("effect.debuff-immunity", 1)]
[Kind("Debuff immunity")]
[Help("Debuffs, stuns and poisons don't take hold on the character.")]
public sealed record DebuffImmunity : Effect;

/// <summary><c>stat-permanent-percent</c>: an attribute + amount % (Creature of Wrath).</summary>
[Record("effect.stat-permanent-percent", 1)]
[Kind("Stat permanent percent")]
[Help("Raises (or lowers) one attribute by a percentage.")]
public sealed record StatPermanentPercent : Effect
{
    [Field(1)] [Help("The attribute: strength, vitality, mind, dexterity, intelligence, wisdom, speed or luck (any other counts for nothing).")] public string Target { get; init; } = "";
    [Field(2)] [Help("The percentage added to the attribute.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>defense-permanent-percent</c>: Armor or Evasion + amount % (Mountainborn, Nimble Stature).</summary>
[Record("effect.defense-permanent-percent", 1)]
[Kind("Defense permanent percent")]
[Help("Raises (or lowers) Armor or Evasion by a percentage.")]
public sealed record DefensePermanentPercent : Effect
{
    [Field(1)] [Help("armor or evasion (any other counts for nothing).")] public string Target { get; init; } = "";
    [Field(2)] [Help("The percentage added.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>defense-flat-per-enemy</c>: Armor or Evasion + amount for each enemy in the fight (Mud Runner).</summary>
[Record("effect.defense-flat-per-enemy", 1)]
[Kind("Defense flat per enemy")]
[Help("Raises Armor or Evasion for each enemy in the fight.")]
public sealed record DefenseFlatPerEnemy : Effect
{
    [Field(1)] [Help("armor or evasion (any other counts for nothing).")] public string Target { get; init; } = "";
    [Field(2)] [Help("Added for each enemy in the fight.")] public double Amount { get; init; }
}

/// <summary><c>defense-cap</c>: Armor or Evasion never above the amount (Manaborn: Evasion 0).</summary>
[Record("effect.defense-cap", 1)]
[Kind("Defense cap")]
[Help("Armor or Evasion can't exceed a value (with several, the lowest counts).")]
public sealed record DefenseCap : Effect
{
    [Field(1)] [Help("armor or evasion (any other counts for nothing).")] public string Target { get; init; } = "";
    [Field(2)] [Help("The highest the defence can be (below 0: 0).")] public double Amount { get; init; }
}

/// <summary><c>equipment-restriction</c>: items of a category and type can't be worn (Nimble Stature: no heavy armour).</summary>
[Record("effect.equipment-restriction", 1)]
[Kind("Equipment restriction")]
[Help("Items of a category and type can't be worn.")]
public sealed record EquipmentRestriction : Effect
{
    [Field(1)] [Help("The items' category, as armor or weapons (in any case).")] public string Category { get; init; } = "";
    [Field(2)] [Help("The items' type, as heavy (in any case).")] public string TypeName { get; init; } = "";
    [Field(3)] [Help("The items' type when the type name is empty (the old game read either).")] public string Target { get; init; } = "";
}

/// <summary><c>all-stats-flat-per-level-up</c>: every attribute + amount for each level gained (Large Form), read by the attributes' base, not the fold.</summary>
[Record("effect.all-stats-flat-per-level-up", 1)]
[Kind("All stats flat per level up")]
[Help("Every attribute rises by the amount for each level the character has gained.")]
public sealed record AllStatsFlatPerLevelUp : Effect
{
    [Field(1)] [Help("Added to each attribute's base for every level above 1.")] public double Amount { get; init; }
}

// ---------- The battle side only (GM5's to interpret): records the sheet doesn't read ----------

/// <summary><c>incoming-spell-damage-percent</c>: spell damage taken + amount %, all elements or one (Fishman Physiology); read in battle (combat.js 1816–1819).</summary>
[Record("effect.incoming-spell-damage-percent", 1)]
[Kind("Incoming spell damage percent")]
[Help("Spells hurt the character more or less: a percentage added to the spell damage it takes, for one element or all.")]
public sealed record IncomingSpellDamagePercent : Effect
{
    [Field(1)] [Help("The element (empty or all: every element).")] public string Element { get; init; } = "";
    [Field(2)] [Help("The percentage added to spell damage taken (below 0: less damage).")] [Unit("%")] public double Amount { get; init; }
}

/// <summary>
/// <c>turn-start-restore-percent</c>: HP or Mana restored at each turn's start, HP unless recently hurt by an element (Creature
/// of Gluttony; the Mending Draught, the Manaflow Tonic); read in battle (combat.js 978–987, 1033). Version 2 (GM6 step
/// A2) adds the Mana the potions restore.
/// </summary>
[Record("effect.turn-start-restore-percent", 2)]
[Kind("Turn start restore percent")]
[Help("At the start of each of its turns in battle the character regains a share of its maximum HP or Mana; its HP not while an element hurt it lately.")]
public sealed record TurnStartRestorePercent : Effect
{
    [Field(1)] [Help("The share of maximum HP regained.")] [Unit("%")] public double Hp { get; init; }
    [Field(2)] [Help("Damage of this element stops it for a while (empty: nothing stops it).")] public string UnlessDamagedByElement { get; init; } = "";
    [Field(3)] [Help("How many turns that damage stops it.")] [Unit("turns")] public double LookbackTurns { get; init; }
    [Field(4)] [Help("The share of maximum Mana regained (a potion's; a race's passive restores HP only).")] [Unit("%")] public double Mana { get; init; }

    /// <summary>Version 1 (GM2 step 1): the races' fields, no Mana.</summary>
    [Record("effect.turn-start-restore-percent", 1)]
    public new sealed record V1
    {
        [Field(1)] public double Hp { get; init; }
        [Field(2)] public string UnlessDamagedByElement { get; init; } = "";
        [Field(3)] public double LookbackTurns { get; init; }

        /// <summary>Every field kept; no Mana.</summary>
        public TurnStartRestorePercent Upgrade() => new() { Hp = Hp, UnlessDamagedByElement = UnlessDamagedByElement, LookbackTurns = LookbackTurns };
    }
}

/// <summary><c>spell-damage-mana-burn-percent</c>: the target loses Mana as a share of the character's spell damage (Creature of Lust); read in battle (combat.js 4136).</summary>
[Record("effect.spell-damage-mana-burn-percent", 1)]
[Kind("Spell damage mana burn percent")]
[Help("The character's spell damage also burns the target's Mana, a share of the damage.")]
public sealed record SpellDamageManaBurnPercent : Effect
{
    [Field(1)] [Help("The share of the spell damage the target loses as Mana.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>incoming-spell-miss-chance</c>: spells aimed at the character miss more often (Creature of Pride); read in battle (combat.js 2845).</summary>
[Record("effect.incoming-spell-miss-chance", 1)]
[Kind("Incoming spell miss chance")]
[Help("Spells aimed at the character miss more often.")]
public sealed record IncomingSpellMissChance : Effect
{
    [Field(1)] [Help("The chance added that a spell aimed at the character misses.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>conditional-stats-percent-vs-higher-max-hp</c>: attributes + amount % while an enemy has more maximum HP (Creature of Envy); read in battle (combat.js 239–244).</summary>
[Record("effect.conditional-stats-percent-vs-higher-max-hp", 1)]
[Kind("Conditional stats percent vs higher max HP")]
[Help("While an enemy has more maximum HP than the character, some of its attributes rise by a percentage.")]
public sealed record ConditionalStatsPercentVsHigherMaxHp : Effect
{
    [Field(1)] [Help("The attributes that rise (strength, intelligence …).")] public IReadOnlyList<string> Targets { get; init; } = [];
    [Field(2)] [Help("The percentage added to each.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>death-save-decay</c>: a chance to defy death at 1 HP, smaller each time (Unliving); read in battle (combat.js 1920–1932).</summary>
[Record("effect.death-save-decay", 1)]
[Kind("Death save decay")]
[Help("A blow that would kill the character may leave it at 1 HP instead; the chance falls each time it does, and some elements kill it outright.")]
public sealed record DeathSaveDecay : Effect
{
    [Field(1)] [Help("The first chance to defy death (not set: none, as the old game read it).")] [Unit("%")] public double? InitialChance { get; init; }
    [Field(2)] [Help("How much the chance falls each time.")] [Unit("%")] public double Reduction { get; init; }
    [Field(3)] [Help("Damage of these elements kills at once, with no chance (holy, nature …).")] public IReadOnlyList<string> ExcludedElements { get; init; } = [];
}

/// <summary>
/// <c>spell-power-percent</c>: spells of an element + amount % power (Spirit of the Grove). In the old game nothing reads it
/// from a race: the battle's spell power takes timed effects and classes' passives, the passives' list only shows it.
/// Version 2 (GM3 step 8, GM3-P56) adds what items give it: the artifacts' highest tier (<c>maxTier</c>, <c>app.js</c>
/// 3520–3523, read by the artifact fold's spell modifiers) and the casters' categories and excluded element (FE
/// <c>casterItemEffects</c>, 667–709).
/// </summary>
[Record("effect.spell-power-percent", 2)]
[Kind("Spell power percent")]
[Help("Spells of an element (or all, up to a tier, of some categories) are stronger by a percentage.")]
public sealed record SpellPowerPercent : Effect
{
    [Field(1)] [Help(EffectHelp.Element)] public string Element { get; init; } = "";
    [Field(2)] [Help("The percentage added to spell power.")] [Unit("%")] public double Amount { get; init; }
    [Field(3)] [Help(EffectHelp.MaxTier)] public double? MaxTier { get; init; }
    [Field(4)] [Help("Only spells of these categories, as a caster's stone or ink names them (empty: not limited by category).")] public IReadOnlyList<string> Categories { get; init; } = [];
    [Field(5)] [Help("Not spells of this element (empty: none left out).")] public string ExcludeElement { get; init; } = "";

    /// <summary>Version 1 (GM2 step 1): the races' fields.</summary>
    [Record("effect.spell-power-percent", 1)]
    public new sealed record V1
    {
        [Field(1)] public string Element { get; init; } = "";
        [Field(2)] public double Amount { get; init; }

        /// <summary>Every field kept; not limited by tier, category or an excluded element.</summary>
        public SpellPowerPercent Upgrade() => new() { Element = Element, Amount = Amount };
    }
}
