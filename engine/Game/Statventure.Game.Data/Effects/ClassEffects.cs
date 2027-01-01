using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The effect kinds only a class, its passives and its skills have (GM5 step A8; Docs/Game/Combat.md, "How it works", step A8),
// tags 154–220: what they do for as long as they are there. What acts once, or is put on somebody for some turns, is in
// SkillEffects.cs. The old game had about 116 (old-game/classes/*.json, app.js 685–935, combat.js); a third of them the union
// had already. Each doc comment names the old types a kind stands for. Whom an effect reaches (the old `party-…`,
// `allied-…`, `enemy-…`, `team-…` and `animal-summon-…` kinds) and under which condition (`conditional-…`, `fencer-…`,
// `daylight-…`, `journey-…`, `quest-…`, `stance-…`, `artifact-count-…`) is the record around it (Classes/StandingEffect.cs),
// so none of those is a kind of its own. What a class gives outside a battle is GM8's, what only a spell reads GM7's.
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
public abstract partial record Effect;

/// <summary>Help texts the classes' effects share.</summary>
static class ClassHelp
{
    public const string AttackKinds = "Only attacks of these kinds (none: every damage).";
    public const string Untouched = "The share of its maximum HP lost at which the bonus is gone.";
}

// ---------- The numbers a fighter fights with ----------

/// <summary><c>all-stats-permanent-percent</c> (also <c>conditional-all-stats-permanent-percent</c>): a percentage of every attribute, summed with the permanent ones (app.js 693).</summary>
[Record("effect.all-stats-permanent-percent", 1)]
[Kind("All attributes, permanent percent")]
[Help("Every attribute rises (or falls) by a percentage, summed with the permanent ones.")]
public sealed record AllStatsPermanentPercent : Effect
{
    [Field(1)] [Help("The percentage added to every attribute.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>all-stats-permanent-percent-per-class-level</c>: a percentage of every attribute for each class at a level or higher (Learner of All, app.js 1019–1026).</summary>
[Record("effect.all-stats-permanent-percent-per-class-level", 1)]
[Kind("All attributes per class")]
[Help("Every attribute rises by a percentage for each class that has reached a level.")]
public sealed record AllStatsPermanentPercentPerClassLevel : Effect
{
    [Field(1)] [Help("The percentage added for each such class.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The level a class counts from.")] public int MinimumLevel { get; init; } = 1;
}

/// <summary><c>stat-permanent-percent-per-enemy</c>: a percentage of an attribute for each living enemy (Arena Champion, app.js 702).</summary>
[Record("effect.stat-permanent-percent-per-enemy", 1)]
[Kind("Attribute per enemy")]
[Help("An attribute rises by a percentage for each living enemy.")]
public sealed record StatPermanentPercentPerEnemy : Effect
{
    [Field(1)] [Help(EffectHelp.Attribute)] public string Target { get; init; } = "";
    [Field(2)] [Help("The percentage added for each enemy.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>combat-all-stats-percent-per-gold</c>: in a battle a percentage of every attribute for the money held (Liquid Assets, app.js 705–711).</summary>
[Record("effect.combat-all-stats-percent-per-gold", 1)]
[Kind("All attributes per gold")]
[Help("In a battle every attribute rises by a percentage for every few gold held, up to a most.")]
public sealed record CombatAllStatsPercentPerGold : Effect
{
    [Field(1)] [Help("The percentage added for each full step.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("How much gold a step is (below 1: 1).")] public double GoldPerStep { get; init; } = 5;
    [Field(3)] [Help("The most it adds.")] [Unit("%")] public double Maximum { get; init; } = 20;
}

/// <summary><c>combat-all-stats-percent-per-turn</c>: a percentage of every attribute for each of its own turns that has started (Battle-Hardened, combat.js 226–233).</summary>
[Record("effect.combat-all-stats-percent-per-turn", 1)]
[Kind("All attributes per turn")]
[Help("In a battle every attribute rises by a percentage with each of the fighter's own turns, up to a number of them.")]
public sealed record CombatAllStatsPercentPerTurn : Effect
{
    [Field(1)] [Help("The percentage added for each turn.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The most turns that count.")] [Unit("turns")] public double MaximumTurns { get; init; } = 5;
}

/// <summary><c>share-artifact-stats-percent</c>: a share of what one's artifacts add to the attributes, for the allies (Shared Relics, combat.js 208–213).</summary>
[Record("effect.share-artifact-stats-percent", 1)]
[Kind("Shares artifacts' attributes")]
[Help("The others of its side get a share of what its artifacts add to its attributes.")]
public sealed record ShareArtifactStatsPercent : Effect
{
    [Field(1)] [Help("The share they get.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>artifact-stat-power-percent</c>: what the worn artifacts add to the attributes, raised (Relic Warden, app.js 546–549).</summary>
[Record("effect.artifact-stat-power-percent", 1)]
[Kind("Artifacts' attributes percent")]
[Help("What the worn artifacts add to the attributes rises by a percentage.")]
public sealed record ArtifactStatPowerPercent : Effect
{
    [Field(1)] [Help("The percentage added.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>stance-bonus-percent</c> and <c>party-stance-bonus-percent</c>: Guard's Armor and Evade's Evasion raised further (combat.js 131–135).</summary>
[Record("effect.stance-bonus-percent", 1)]
[Kind("Stance bonus")]
[Help("Guard adds more Armor, Evade more Evasion.")]
public sealed record StanceBonusPercent : Effect
{
    [Field(1)] [Help("Percentage points added to the 50 % a stance gives.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>turn-meter-gain-percent</c>: the turn meter fills faster (Temporal Drift, combat.js 1262).</summary>
[Record("effect.turn-meter-gain-percent", 1)]
[Kind("Turn meter gain")]
[Help("The turn meter fills faster, Speed staying what it is.")]
public sealed record TurnMeterGainPercent : Effect
{
    [Field(1)] [Help("The percentage added to what the meter gains.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>equipment-armor-percent</c>: the Armor of worn armour of a type raised (Void-Forged Plate, app.js 1304–1307).</summary>
[Record("effect.equipment-armor-percent", 1)]
[Kind("Worn Armor percent")]
[Help("The Armor of worn armour rises by a percentage: of every piece, or of one armour type.")]
public sealed record EquipmentArmorPercent : Effect
{
    [Field(1)] [Help("The percentage added to each such piece's Armor.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Only armour of this type: heavy, medium, light, clothing or shield (empty: every piece).")] public string ArmorType { get; init; } = "";
}

/// <summary><c>heavy-armor-evasion-penalty-reduction</c>: heavy armour takes less Evasion (Warrior, app.js 1311–1323).</summary>
[Record("effect.heavy-armor-evasion-penalty-reduction", 1)]
[Kind("Heavy armour's Evasion loss")]
[Help("Worn heavy armour takes away less Evasion.")]
public sealed record HeavyArmorEvasionPenaltyReduction : Effect
{
    [Field(1)] [Help("The share of the loss that is spared.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>summon-base-stats-percent</c>: the attributes of what one summons raised (Powerful Friends, combat.js 2936–2941).</summary>
[Record("effect.summon-base-stats-percent", 1)]
[Kind("Summons' attributes")]
[Help("Creatures it summons come with higher attributes.")]
public sealed record SummonBaseStatsPercent : Effect
{
    [Field(1)] [Help("The percentage added to each attribute.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>natural-weapon</c>: what one strikes with who holds no weapon (the Beast's claws, combat.js 392–409).</summary>
[Record("effect.natural-weapon", 1)]
[Kind("Natural weapon")]
[Help("A natural weapon to strike with while no weapon is held.")]
public sealed record NaturalWeapon : Effect
{
    [Field(1)] [Help("The natural weapon, by its id (beast-claws …).")] public string Weapon { get; init; } = "";
}

// ---------- Weapons ----------

/// <summary><c>weapon-power-multiplier</c>: a factor for weapon power, after every percentage (All or Nothing, app.js 847).</summary>
[Record("effect.weapon-power-multiplier", 1)]
[Kind("Weapon power multiplier")]
[Help("Weapon power times a number, after every percentage.")]
public sealed record WeaponPowerMultiplier : Effect
{
    [Field(1)] [Help("The factor (3: three times the power).")] public double Amount { get; init; } = 1;
}

/// <summary><c>weapon-scaling</c> and <c>unarmed-scaling</c>: a part of an attribute added to weapon power (Arcane Edge, app.js 848–854).</summary>
[Record("effect.weapon-scaling", 1)]
[Kind("Weapon scaling")]
[Help("Weapons gain power from one more attribute.")]
public sealed record WeaponScaling : Effect
{
    [Field(1)] [Help("The power added for each point of the attribute.")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Attribute)] public string Stat { get; init; } = "";
    [Field(3)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>conditional-weapon-hit-percent-per-enemy</c>: Accuracy raised, by less for each living enemy (Single Target, app.js 858–870).</summary>
[Record("effect.conditional-weapon-hit-percent-per-enemy", 1)]
[Kind("Accuracy, less per enemy")]
[Help("Weapons gain Accuracy, less of it for each living enemy.")]
public sealed record WeaponHitPercentPerEnemy : Effect
{
    [Field(1)] [Help("The percentage added before anything comes off.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("What each living enemy takes off it.")] [Unit("%")] public double ReductionPerEnemy { get; init; }
    [Field(3)] [Help("The least it adds.")] [Unit("%")] public double Minimum { get; init; }
    [Field(4)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>weapon-hit-always</c>: attacks never miss (combat.js 2293).</summary>
[Record("effect.weapon-hit-always", 1)]
[Kind("Never misses")]
[Help("Attacks never miss.")]
public sealed record WeaponHitAlways : Effect
{
    [Field(1)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>weapon-crit-always</c>: every hit is critical, unless its weapon can't be (combat.js 2283).</summary>
[Record("effect.weapon-crit-always", 1)]
[Kind("Always critical")]
[Help("Every hit is a critical one.")]
public sealed record WeaponCritAlways : Effect
{
    [Field(1)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>weapon-crit-disabled</c>: no hit is critical, whatever else would make it one (Mighty Charge, app.js 855).</summary>
[Record("effect.weapon-crit-disabled", 1)]
[Kind("Never critical")]
[Help("No hit is ever a critical one.")]
public sealed record WeaponCritDisabled : Effect;

/// <summary><c>weapon-armor-pierce-percent</c>: weapons ignore a share of Armor (app.js 787–791).</summary>
[Record("effect.weapon-armor-pierce-percent", 1)]
[Kind("Weapon Armor Pierce")]
[Help("Weapons ignore a share of the target's Armor.")]
public sealed record WeaponArmorPiercePercent : Effect
{
    [Field(1)] [Help("The share of Armor ignored.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>weapon-power-percent-vs-race</c>: weapon power raised against some races (Banish Evil, combat.js 2633).</summary>
[Record("effect.weapon-power-percent-vs-race", 1)]
[Kind("Weapon power vs races")]
[Help("Weapons strike some races harder.")]
public sealed record WeaponPowerPercentVsRace : Effect
{
    [Field(1)] [Help("The percentage added to weapon power against them.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Races)] public IReadOnlyList<string> RaceIds { get; init; } = [];
}

/// <summary><c>weapon-power-percent-vs-class</c>: weapon power raised against some classes (Cull the Aberration, combat.js 2632).</summary>
[Record("effect.weapon-power-percent-vs-class", 1)]
[Kind("Weapon power vs classes")]
[Help("Weapons strike some classes harder.")]
public sealed record WeaponPowerPercentVsClass : Effect
{
    [Field(1)] [Help("The percentage added to weapon power against them.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Classes)] public IReadOnlyList<string> ClassIds { get; init; } = [];
}

/// <summary><c>weapon-power-percent-by-untouched</c>: weapon power by how little damage one has taken in the battle (Untouched Edge, combat.js 1843–1846).</summary>
[Record("effect.weapon-power-percent-by-untouched", 1)]
[Kind("Weapon power while unhurt")]
[Help("Weapons strike harder the less damage their wielder has taken in this battle.")]
public sealed record WeaponPowerPercentByUntouched : Effect
{
    [Field(1)] [Help("The percentage added while it has taken none (the old maxAmount).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(ClassHelp.Untouched)] [Unit("%")] public double CutoffPercent { get; init; } = 50;
}

/// <summary><c>first-attack-damage-percent</c>: more damage with the first blow of one's first turn (First Strike, combat.js 2640).</summary>
[Record("effect.first-attack-damage-percent", 1)]
[Kind("First attack")]
[Help("The first attack of the battle, in the fighter's own first turn, does more damage.")]
public sealed record FirstAttackDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to its damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>weapon-damage-before-first-turn-percent</c>: more damage with weapons against an enemy that has had no turn yet (Silent Killer, combat.js 2634).</summary>
[Record("effect.weapon-damage-before-first-turn-percent", 1)]
[Kind("Before its first turn")]
[Help("Weapons do more damage to an enemy that has had no turn yet.")]
public sealed record WeaponDamageBeforeFirstTurnPercent : Effect
{
    [Field(1)] [Help("The percentage added to weapon damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>repeat-target-damage-percent</c>: more damage with weapons against whoever one attacked in one's turn before (Seeing Red, combat.js 2637).</summary>
[Record("effect.repeat-target-damage-percent", 1)]
[Kind("Same target again")]
[Help("Weapons do more damage to an enemy attacked in the turn before as well.")]
public sealed record RepeatTargetDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to weapon damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>melee-random-bonus-damage</c>: a chance of a few points more power with a melee hit (Tavern Brawler, combat.js 2652–2657).</summary>
[Record("effect.melee-random-bonus-damage", 1)]
[Kind("Melee bonus by chance")]
[Help("A melee hit sometimes has a few points more power.")]
public sealed record MeleeRandomBonusDamage : Effect
{
    [Field(1)] [Help(EffectHelp.Chance)] [Unit("%")] public double Chance { get; init; }
    [Field(2)] [Help("The least power added.")] public double Minimum { get; init; }
    [Field(3)] [Help("The most power added.")] public double Maximum { get; init; }
}

/// <summary><c>echo-weapon-hit</c> and <c>echo-next-attack-percent</c>: a hit strikes once more for a share of its damage (Echo Blade, combat.js 2391–2407).</summary>
[Record("effect.echo-weapon-hit", 1)]
[Kind("Echo")]
[Help("A weapon hit strikes the same target once more for a share of its damage.")]
public sealed record EchoWeaponHit : Effect
{
    [Field(1)] [Help("The share of the hit's damage.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("With every hit (otherwise with the first of each of its turns).")] public bool EveryHit { get; init; }
}

/// <summary><c>fencer-riposte</c>: a blow back at whoever misses, once between its turns (Riposte, combat.js 2620–2628).</summary>
[Record("effect.riposte", 1)]
[Kind("Riposte")]
[Help("Whoever misses it with a weapon is struck back, once until its next turn.")]
public sealed record Riposte : Effect
{
    [Field(1)] [Help("The share of its weapon's power the blow has.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>gambit-miss-refund-ap</c>: Action Points back when an attack misses, once a turn (Second Chance, combat.js 2771–2776).</summary>
[Record("effect.gambit-miss-refund-ap", 1)]
[Kind("AP back for a miss")]
[Help("An attack that misses with every blow gives Action Points back, once a turn.")]
public sealed record GambitMissRefundAp : Effect
{
    [Field(1)] [Help("The Action Points given back.")] [Unit("AP")] public double Amount { get; init; }
}

// ---------- Damage dealt ----------

/// <summary><c>outgoing-damage-percent-per-enemy</c>: more damage for each living enemy (Battle Hunger, app.js 783–786).</summary>
[Record("effect.outgoing-damage-percent-per-enemy", 1)]
[Kind("Damage per enemy")]
[Help("All its damage rises by a percentage for each living enemy, up to a number of them.")]
public sealed record OutgoingDamagePercentPerEnemy : Effect
{
    [Field(1)] [Help("The percentage added for each enemy.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The most enemies that count.")] public double MaximumEnemies { get; init; } = 5;
}

/// <summary><c>damage-percent-vs-class</c>: more damage to some classes (Sworn Oath, combat.js 1861–1866).</summary>
[Record("effect.damage-percent-vs-class", 1)]
[Kind("Damage vs classes")]
[Help("All its damage is higher against some classes.")]
public sealed record DamagePercentVsClass : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Classes)] public IReadOnlyList<string> ClassIds { get; init; } = [];
}

/// <summary><c>damage-percent-by-untouched</c>: more damage the less one has taken in the battle (Unscathed Presence, combat.js 1843–1846).</summary>
[Record("effect.damage-percent-by-untouched", 1)]
[Kind("Damage while unhurt")]
[Help("All its damage is higher the less damage it has taken in this battle.")]
public sealed record DamagePercentByUntouched : Effect
{
    [Field(1)] [Help("The percentage added while it has taken none (the old maxAmount).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(ClassHelp.Untouched)] [Unit("%")] public double CutoffPercent { get; init; } = 50;
}

/// <summary><c>damage-percent-vs-stunned</c>: more damage to whoever is stunned or lost its last turn (Nightmare Harvest, combat.js 2131).</summary>
[Record("effect.damage-percent-vs-stunned", 1)]
[Kind("Damage vs stunned")]
[Help("All its damage is higher against enemies that are stunned or lost their last turn to a stun.")]
public sealed record DamagePercentVsStunned : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>random-damage-percent</c>: by a chance of its Luck, more damage by its Luck (All Things Random, combat.js 2117–2126).</summary>
[Record("effect.random-damage-percent", 1)]
[Kind("Damage by chance")]
[Help("Every damage it does may be higher by a random percentage: the chance and the size grow with its Luck.")]
public sealed record RandomDamagePercent : Effect
{
    [Field(1)] [Help("The chance for each point of Luck.")] [Unit("%")] public double ChancePerLuck { get; init; }
    [Field(2)] [Help("The least percentage for each point of Luck.")] [Unit("%")] public double MinimumPerLuck { get; init; }
    [Field(3)] [Help("The most for each point of Luck.")] [Unit("%")] public double MaximumPerLuck { get; init; }
}

/// <summary>The old skill field <c>offensePowerPercent</c>: the power of the next attack or spell, after everything else (Ki Focus, combat.js 1760–1764).</summary>
[Record("effect.offense-power-percent", 1)]
[Kind("Attack and spell power")]
[Help("Attacks and spells have more power, after every other percentage.")]
public sealed record OffensePowerPercent : Effect
{
    [Field(1)] [Help("The percentage added to the power.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>psychic-skill-damage-percent</c>: what one's skills do by their own power, raised (Mental Pressure, combat.js 4534).</summary>
[Record("effect.skill-power-percent", 1)]
[Kind("Skill power percent")]
[Help("The damage and healing its skills do by their own power rises by a percentage.")]
public sealed record SkillPowerPercent : Effect
{
    [Field(1)] [Help("The percentage added to the power.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Only skills of this class, by its id (empty: every skill).")] public string ClassId { get; init; } = "";
}

/// <summary><c>next-damage-unreducible</c>: its next damage is lowered by nothing (World Saver, combat.js 2150–2160).</summary>
[Record("effect.next-damage-unreducible", 1)]
[Kind("Unreducible damage")]
[Help("Its damage with a weapon or a spell is lowered by nothing: no Armor, no resistance, no protection.")]
public sealed record NextDamageUnreducible : Effect;

/// <summary><c>next-damage-overload</c>: its next damage is far higher, passes Armor and burns its Mana (World Ender, combat.js 2137–2141 and 2215–2220).</summary>
[Record("effect.next-damage-overload", 1)]
[Kind("Overload")]
[Help("Its damage with a weapon or a spell is far higher and costs it Mana.")]
public sealed record NextDamageOverload : Effect
{
    [Field(1)] [Help("The percentage added to the damage, after every other (the old damagePercent).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The share of Armor it ignores as well.")] [Unit("%")] public double ArmorPiercePercent { get; init; }
    [Field(3)] [Help("The Mana lost: this share of the damage done.")] [Unit("%")] public double ManaBurnPercent { get; init; }
}

// ---------- Damage taken, and who takes it ----------

/// <summary>
/// <c>incoming-attack-damage-percent</c>, <c>incoming-damage-percent</c>, <c>stance-incoming-damage-percent</c>,
/// <c>team-incoming-damage-percent</c> and <c>animal-summon-incoming-damage-percent</c>: damage taken raised or lowered, after
/// Armor and resistance (combat.js 1867–1909). A side's shield lowers damage too, which it didn't in the old game (GM5-6, fault 1).
/// </summary>
[Record("effect.incoming-attack-damage-percent", 1)]
[Kind("Damage taken percent")]
[Help("Damage taken rises or falls by a percentage: all of it, or that of attacks of some kinds.")]
public sealed record IncomingAttackDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to the damage taken (below 0: less damage).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(ClassHelp.AttackKinds)] [Choices("melee", "ranged", "spell")] public IReadOnlyList<string> AttackKinds { get; init; } = [];
    [Field(3)] [Help("durationHits: put on somebody, how many such hits it lasts at most (0: hits don't end it).")] [Unit("hits")] public int Hits { get; init; }
}

/// <summary><c>incoming-damage-percent-vs-class</c>: damage taken from some classes (Sworn Oath, combat.js 1870).</summary>
[Record("effect.incoming-damage-percent-vs-class", 1)]
[Kind("Damage taken from classes")]
[Help("Damage taken from some classes rises or falls by a percentage.")]
public sealed record IncomingDamagePercentVsClass : Effect
{
    [Field(1)] [Help("The percentage added to damage taken from them (below 0: less damage).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Classes)] public IReadOnlyList<string> ClassIds { get; init; } = [];
}

/// <summary><c>incoming-spell-damage-percent-vs-race</c>: spell damage taken from some races (Breath Reader, combat.js 1874).</summary>
[Record("effect.incoming-spell-damage-percent-vs-race", 1)]
[Kind("Spell damage taken from races")]
[Help("Damage taken from the spells of some races rises or falls by a percentage.")]
public sealed record IncomingSpellDamagePercentVsRace : Effect
{
    [Field(1)] [Help("The percentage added to the damage of their spells (below 0: less damage).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Races)] public IReadOnlyList<string> RaceIds { get; init; } = [];
}

/// <summary><c>incoming-spell-extra-reduction-chance</c>: a chance that a spell's damage is lowered further (Discipline Training, combat.js 2166–2171).</summary>
[Record("effect.incoming-spell-extra-reduction-chance", 1)]
[Kind("Spell damage cut by chance")]
[Help("A spell that hurts it sometimes does less damage.")]
public sealed record IncomingSpellExtraReductionChance : Effect
{
    [Field(1)] [Help("The chance with each such spell.")] [Unit("%")] public double Chance { get; init; }
    [Field(2)] [Help("The percentage taken off the damage then.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>incoming-weapon-hit-percent</c>: weapons aimed at one are less (or more) accurate (Draconic Flight, combat.js 2616).</summary>
[Record("effect.incoming-weapon-hit-percent", 1)]
[Kind("Accuracy against it")]
[Help("Weapons aimed at it lose (or gain) Accuracy by a percentage.")]
public sealed record IncomingWeaponHitPercent : Effect
{
    [Field(1)] [Help("The percentage added to the attacker's Accuracy (below 0: harder to hit).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>incoming-weapon-hit-always</c>: no weapon misses one (All or Nothing's end, combat.js 2618).</summary>
[Record("effect.incoming-weapon-hit-always", 1)]
[Kind("Can't be missed")]
[Help("No weapon aimed at it misses.")]
public sealed record IncomingWeaponHitAlways : Effect;

/// <summary><c>armor-percent-on-weapon-hit</c>: Armor grows with each melee or ranged hit that hurts, for the battle (Ramping Defense, combat.js 2236–2243).</summary>
[Record("effect.armor-percent-on-weapon-hit", 1)]
[Kind("Armor per hit taken")]
[Help("Each melee or ranged hit that hurts it raises its Armor for the battle, up to a most.")]
public sealed record ArmorPercentOnWeaponHit : Effect
{
    [Field(1)] [Help("The percentage each such hit adds.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The most it adds in all.")] [Unit("%")] public double Maximum { get; init; } = 100;
}

/// <summary><c>lich-mana-barrier</c>: as long as one has Mana, damage that would bring one down is taken from it (Immortal Body, combat.js 752–765).</summary>
[Record("effect.lich-mana-barrier", 1)]
[Kind("Mana before death")]
[Help("While it has Mana, damage that would bring it down is taken from its Mana first.")]
public sealed record LichManaBarrier : Effect;

/// <summary><c>reflect-spell-damage-percent</c>: a share of an enemy's spell damage back at the caster, which nothing lowers (Reflective Veil, combat.js 2209–2213).</summary>
[Record("effect.reflect-spell-damage-percent", 1)]
[Kind("Spell damage back")]
[Help("A share of the damage an enemy's spell does to it goes back to the caster; nothing lowers it.")]
public sealed record ReflectSpellDamagePercent : Effect
{
    [Field(1)] [Help("The share that goes back.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>mana-from-elemental-spell-damage</c>: Mana for the damage elemental spells do to one (Arcane Intake, combat.js 2203–2208).</summary>
[Record("effect.mana-from-elemental-spell-damage", 1)]
[Kind("Mana from spell damage")]
[Help("A share of the damage elemental spells do to it (not Basic, Holy, Dark, Nature, Blood and Death) comes back as Mana.")]
public sealed record ManaFromElementalSpellDamage : Effect
{
    [Field(1)] [Help("The share of the damage regained as Mana.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>stun-immunity</c>: never stunned (Bones of Iron, app.js 797).</summary>
[Record("effect.stun-immunity", 1)]
[Kind("Stun immunity")]
[Help("It can't be stunned.")]
public sealed record StunImmunity : Effect;

/// <summary><c>untargetable-while-own-summon-alive</c>: no enemy can choose one as long as one of one's summons stands (Overprotective, combat.js 66–68).</summary>
[Record("effect.untargetable-while-own-summon-alive", 1)]
[Kind("Hidden behind its summons")]
[Help("No enemy can choose it as a target while one of its own summons stands.")]
public sealed record UntargetableWhileOwnSummonAlive : Effect;

/// <summary>
/// <c>intercept-ally-attack-chance</c>: a chance to take an attack meant for an ally (Interpose, combat.js 2434–2441). Version 2 (GM7 step
/// A3) adds which attacks and for whom: the Greater Earth Spirit takes the weapon attacks aimed at whoever called it.
/// </summary>
[Record("effect.intercept-ally-attack-chance", 2)]
[Kind("Steps between")]
[Help("It sometimes takes an attack aimed at an ally.")]
public sealed record InterceptAllyAttackChance : Effect
{
    [Field(1)] [Help("The chance with each such attack.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Only attacks of these kinds (none: every attack and spell).")] [Choices("melee", "ranged", "spell")] public IReadOnlyList<string> AttackKinds { get; init; } = [];
    [Field(3)] [Help("Only for whoever summoned it (else for every ally).")] public bool OnlySummoner { get; init; }

    /// <summary>Version 1 (GM5 step A8): every attack on every ally.</summary>
    [Record("effect.intercept-ally-attack-chance", 1)]
    public new sealed record V1
    {
        [Field(1)] public double Amount { get; init; }

        /// <summary>The chance kept, for every attack on every ally.</summary>
        public InterceptAllyAttackChance Upgrade() => new() { Amount = Amount };
    }
}

/// <summary><c>taunt-chance</c>: a chance that an enemy who chose an ally strikes one instead (Taunt, combat.js 2409–2419).</summary>
[Record("effect.taunt-chance", 1)]
[Kind("Taunt")]
[Help("An enemy that chose one of its allies sometimes strikes it instead.")]
public sealed record TauntChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

// ---------- Healing, and what a turn's start brings ----------

/// <summary><c>overheal-barrier-percent</c>: what its skills heal above the maximum becomes a barrier (Overflow Ward, combat.js 4659–4662).</summary>
[Record("effect.overheal-barrier-percent", 1)]
[Kind("Overhealing as a barrier")]
[Help("What its skills would heal above the maximum HP becomes a barrier.")]
public sealed record OverhealBarrierPercent : Effect
{
    [Field(1)] [Help("The largest barrier it can make: this share of the healed one's maximum HP.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>low-hp-healing-percent</c>: the healing of one's skills raised while one is hurt oneself (Red Triage, combat.js 4771).</summary>
[Record("effect.low-hp-healing-percent", 1)]
[Kind("Healing given while hurt")]
[Help("Its skills heal others more while it is low on HP itself.")]
public sealed record LowHpHealingPercent : Effect
{
    [Field(1)] [Help("The percentage added to the healing.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Threshold)] [Unit("%")] public double ThresholdPercent { get; init; } = 50;
}

/// <summary><c>poison-healing-reduction-percent</c>: whoever bears one's poison is healed less (Poisoner, combat.js 4163).</summary>
[Record("effect.poison-healing-reduction-percent", 1)]
[Kind("Poison lowers healing")]
[Help("Enemies that bear a poison of its weapons are healed less.")]
public sealed record PoisonHealingReductionPercent : Effect
{
    [Field(1)] [Help("The percentage taken off their healing.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>blood-supply-turn-restore</c>: a Blood Supply drunk at each turn's start (Heart of Crimson, combat.js 989–998).</summary>
[Record("effect.blood-supply-turn-restore", 1)]
[Kind("Blood Supply each turn")]
[Help("Each of its turns starts with a Blood Supply, if it has one: HP and Mana come back.")]
public sealed record BloodSupplyTurnRestore : Effect
{
    [Field(1)] [Help("The share of maximum HP regained.")] [Unit("%")] public double Hp { get; init; }
    [Field(2)] [Help("The share of maximum Mana regained.")] [Unit("%")] public double Mana { get; init; }
}

/// <summary><c>ki-pool-percent-level</c>: Ki to spend on skills, by the level (Inner Ki, combat.js 332–341).</summary>
[Record("effect.ki-pool-percent-level", 1)]
[Kind("Ki")]
[Help("Ki to use skills with, 1 at least: each battle starts with all of it.")]
public sealed record KiPoolPercentLevel : Effect
{
    [Field(1)] [Help("The most Ki it can have: this share of its level.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>ki-regen-turns</c>: Ki back every few turns (Flow of Ki, combat.js 957–962).</summary>
[Record("effect.ki-regen-turns", 1)]
[Kind("Ki comes back")]
[Help("Some Ki comes back every few turns.")]
public sealed record KiRegenTurns : Effect
{
    [Field(1)] [Help("Every how many of its turns.")] [Unit("turns")] public int Turns { get; init; } = 2;
    [Field(2)] [Help("The Ki that comes back.")] public double Amount { get; init; } = 1;
}

/// <summary>
/// <c>turn-start-max-hp-loss-percent</c>: HP lost at each turn's start, no damage of an enemy's (Lucid Change, combat.js 1015–1020). Version 2 (GM7 step
/// A5) adds that the last HP may stay: Immolate doesn't defeat its own caster (GM7-65).
/// </summary>
[Record("effect.turn-start-max-hp-loss-percent", 2)]
[Kind("HP lost each turn")]
[Help("Each of its turns starts with a loss of HP.")]
public sealed record TurnStartMaxHpLossPercent : Effect
{
    [Field(1)] [Help("The share of maximum HP lost.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("It leaves the last HP (else it can defeat its bearer).")] public bool LeavesLastHp { get; init; }

    /// <summary>Version 1 (GM5 step A8): it takes the last HP too.</summary>
    [Record("effect.turn-start-max-hp-loss-percent", 1)]
    public new sealed record V1
    {
        [Field(1)] public double Amount { get; init; }

        /// <summary>The share kept, of the last HP too.</summary>
        public TurnStartMaxHpLossPercent Upgrade() => new() { Amount = Amount };
    }
}

// ---------- Traps and items, and what is forbidden ----------

/// <summary><c>trap-damage-percent</c>: one's traps do more damage (app.js 717).</summary>
[Record("effect.trap-damage-percent", 1)]
[Kind("Trap damage")]
[Help("Its traps do more damage.")]
public sealed record TrapDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>trap-armor-pierce-percent</c>: one's traps ignore a share of Armor (app.js 718).</summary>
[Record("effect.trap-armor-pierce-percent", 1)]
[Kind("Trap Armor Pierce")]
[Help("Its traps ignore a share of Armor.")]
public sealed record TrapArmorPiercePercent : Effect
{
    [Field(1)] [Help("The share of Armor ignored.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>trap-additional-triggers</c>: a trap that does damage goes off more than once (app.js 720).</summary>
[Record("effect.trap-additional-triggers", 1)]
[Kind("Traps go off again")]
[Help("Each of its traps goes off more than once before it is gone.")]
public sealed record TrapAdditionalTriggers : Effect
{
    [Field(1)] [Help("How many times more.")] public double Amount { get; init; }
}

/// <summary><c>trap-retention-chance</c>: a chance that a trap laid isn't used up (app.js 719).</summary>
[Record("effect.trap-retention-chance", 1)]
[Kind("Trap kept")]
[Help("A trap it lays is sometimes not used up.")]
public sealed record TrapRetentionChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>consumable-retention-chance</c>: a chance that an item other than a trap isn't used up (app.js 725).</summary>
[Record("effect.consumable-retention-chance", 1)]
[Kind("Item kept")]
[Help("A potion or a poison it uses is sometimes not used up.")]
public sealed record ConsumableRetentionChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>party-consumable-power-percent</c>: healing and Mana of items raised (Shared Supplies, combat.js 4428–4431).</summary>
[Record("effect.consumable-power-percent", 1)]
[Kind("Item power")]
[Help("Items it uses restore more HP and Mana.")]
public sealed record ConsumablePowerPercent : Effect
{
    [Field(1)] [Help("The percentage added to what they restore.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>action-restriction</c>: nothing but some actions (Rage, app.js 798–800, combat.js 319–327).</summary>
[Record("effect.action-restriction", 1)]
[Kind("Only some actions")]
[Help("It can do nothing but the actions named here (ending its turn is always allowed).")]
public sealed record ActionRestriction : Effect
{
    /// <summary>The actions there are (<see cref="AllowedActions"/>).</summary>
    public const string Attack = "attack", Spell = "spell", Skill = "skill", Item = "item", Guard = "guard", Evade = "evade", Meditate = "meditate", Run = "run";

    [Field(1)] [Help("The actions it can still do.")] [Choices(Attack, Spell, Skill, Item, Guard, Evade, Meditate, Run)]
    public IReadOnlyList<string> AllowedActions { get; init; } = [];
}
