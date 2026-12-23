using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The artifacts' effect kinds (GM3 step 8, GM3-P28; Docs/Game/Arms.md, "The records" and "How it works", step 8): the
// kinds the old artifacts' loader takes (parseArtifactEffects' list and ARTIFACT_EFFECT_KINDS, old-game/scripts/app.js
// 252–274 and 3297–3305) that the races' version 1 hadn't, tags 24–82 in that order, each with the fields the loader keeps
// (ARTIFACT_EFFECT_FIELDS, the weapon effects' weaponType, the spell effects' element and maxTier, the low-HP kinds'
// threshold and summons, 3472–3526). The fields the loader takes as an optional "number" (an evasion, a Mana share, an
// armour share, a summon's strength) are not set when the old object has none, as its rules read the two differently.
// Stat-flat, stat-percent, max-hp-flat, max-mana-flat, weapon-power-flat, armor-flat, spell-cost-flat and
// spell-power-flat are the loader's and the fold's though no artifact of the old data uses them.

// ---------- The sheet side: what the artifact fold reads (calculateArtifactEffectsUncached, app.js 498–544) ----------

/// <summary><c>stat-flat</c>: an attribute + amount.</summary>
[Record("effect.stat-flat", 1)]
[Kind("Stat flat")]
[Help("Raises (or lowers) one attribute by an amount.")]
public sealed record StatFlat : Effect
{
    [Field(1)] [Help(EffectHelp.Attribute)] public string Target { get; init; } = "";
    [Field(2)] [Help("The amount added to the attribute.")] public double Amount { get; init; }
}

/// <summary><c>stat-percent</c>: an attribute + amount % (the sheet's percentage, beside the permanent one).</summary>
[Record("effect.stat-percent", 1)]
[Kind("Stat percent")]
[Help("Raises (or lowers) one attribute by a percentage.")]
public sealed record StatPercent : Effect
{
    [Field(1)] [Help(EffectHelp.Attribute)] public string Target { get; init; } = "";
    [Field(2)] [Help("The percentage added to the attribute.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>max-hp-flat</c>: maximum HP + amount.</summary>
[Record("effect.max-hp-flat", 1)]
[Kind("Max HP flat")]
[Help("Maximum HP raised (or lowered) by an amount.")]
public sealed record MaxHpFlat : Effect
{
    [Field(1)] [Help("The maximum HP added.")] [Unit("HP")] public double Amount { get; init; }
}

/// <summary><c>max-mana-flat</c>: maximum Mana + amount.</summary>
[Record("effect.max-mana-flat", 1)]
[Kind("Max Mana flat")]
[Help("Maximum Mana raised (or lowered) by an amount.")]
public sealed record MaxManaFlat : Effect
{
    [Field(1)] [Help("The maximum Mana added.")] [Unit("Mana")] public double Amount { get; init; }
}

/// <summary><c>max-mana-percent</c>: maximum Mana + amount %.</summary>
[Record("effect.max-mana-percent", 1)]
[Kind("Max Mana percent")]
[Help("Maximum Mana raised (or lowered) by a percentage.")]
public sealed record MaxManaPercent : Effect
{
    [Field(1)] [Help("The percentage added to maximum Mana (below 0 lowers it).")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>weapon-power-flat</c>: weapon power + amount, every weapon or one type's.</summary>
[Record("effect.weapon-power-flat", 1)]
[Kind("Weapon power flat")]
[Help("Weapons (or one type of weapon) gain power.")]
public sealed record WeaponPowerFlat : Effect
{
    [Field(1)] [Help("The power added.")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>weapon-power-percent</c>: weapon power + amount %, every weapon or one type's.</summary>
[Record("effect.weapon-power-percent", 1)]
[Kind("Weapon power percent")]
[Help("Weapons (or one type of weapon) gain power by a percentage.")]
public sealed record WeaponPowerPercent : Effect
{
    [Field(1)] [Help("The percentage added to weapon power.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>armor-flat</c>: Armor + amount.</summary>
[Record("effect.armor-flat", 1)]
[Kind("Armor flat")]
[Help("Armor raised (or lowered) by an amount.")]
public sealed record ArmorFlat : Effect
{
    [Field(1)] [Help("The Armor added.")] public double Amount { get; init; }
}

/// <summary><c>armor-percent</c>: Armor + amount %.</summary>
[Record("effect.armor-percent", 1)]
[Kind("Armor percent")]
[Help("Armor raised (or lowered) by a percentage.")]
public sealed record ArmorPercent : Effect
{
    [Field(1)] [Help("The percentage added to Armor.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>evasion-flat</c>: Evasion + amount (an artifact's on the sheet, worn armour's in its defence).</summary>
[Record("effect.evasion-flat", 1)]
[Kind("Evasion flat")]
[Help("Evasion raised (or lowered) by an amount.")]
public sealed record EvasionFlat : Effect
{
    [Field(1)] [Help("The Evasion added.")] public double Amount { get; init; }
}

/// <summary><c>evasion-percent</c>: Evasion + amount %.</summary>
[Record("effect.evasion-percent", 1)]
[Kind("Evasion percent")]
[Help("Evasion raised (or lowered) by a percentage.")]
public sealed record EvasionPercent : Effect
{
    [Field(1)] [Help("The percentage added to Evasion.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>weapon-hit-flat</c>: Accuracy + amount, every weapon or one type's.</summary>
[Record("effect.weapon-hit-flat", 1)]
[Kind("Weapon hit flat")]
[Help("Weapons (or one type of weapon) gain Accuracy.")]
public sealed record WeaponHitFlat : Effect
{
    [Field(1)] [Help("The Accuracy added.")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>weapon-hit-percent</c>: Accuracy + amount %, every weapon or one type's.</summary>
[Record("effect.weapon-hit-percent", 1)]
[Kind("Weapon hit percent")]
[Help("Weapons (or one type of weapon) gain Accuracy by a percentage.")]
public sealed record WeaponHitPercent : Effect
{
    [Field(1)] [Help("The percentage added to Accuracy.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>weapon-crit-flat</c>: Crit Rating + amount, every weapon or one type's.</summary>
[Record("effect.weapon-crit-flat", 1)]
[Kind("Weapon crit flat")]
[Help("Weapons (or one type of weapon) gain Crit Rating.")]
public sealed record WeaponCritFlat : Effect
{
    [Field(1)] [Help("The Crit Rating added.")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
}

/// <summary><c>spell-cost-flat</c>: spells' Mana cost − amount, every spell or one element's, up to a tier.</summary>
[Record("effect.spell-cost-flat", 1)]
[Kind("Spell cost flat")]
[Help("Makes spells (or one element's, up to a tier) cost less Mana by an amount.")]
public sealed record SpellCostFlat : Effect
{
    [Field(1)] [Help("The Mana taken off the cost (below 0 makes spells dearer).")] [Unit("Mana")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Element)] public string Element { get; init; } = "";
    [Field(3)] [Help(EffectHelp.MaxTier)] public double? MaxTier { get; init; }
}

/// <summary><c>spell-power-flat</c>: spell power + amount, every spell or one element's, up to a tier.</summary>
[Record("effect.spell-power-flat", 1)]
[Kind("Spell power flat")]
[Help("Spells (or one element's, up to a tier) gain power.")]
public sealed record SpellPowerFlat : Effect
{
    [Field(1)] [Help("The power added.")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Element)] public string Element { get; init; } = "";
    [Field(3)] [Help(EffectHelp.MaxTier)] public double? MaxTier { get; init; }
}

/// <summary><c>luck-per-platinum</c>: Luck + amount for every whole Platinum's worth of money held (Treasure Seeker; app.js 507).</summary>
[Record("effect.luck-per-platinum", 1)]
[Kind("Luck per Platinum")]
[Help("Luck rises with the money held: the amount for every Platinum's worth, rounded down.")]
public sealed record LuckPerPlatinum : Effect
{
    [Field(1)] [Help("The Luck for each Platinum's worth of money (10,000 silver).")] public double Amount { get; init; }
}

// ---------- Outside the sheet: money and EXP (GM5's battle rewards, GM6's sales) ----------

/// <summary><c>money-percent</c>: silver from battles + amount % (combat.js 1481).</summary>
[Record("effect.money-percent", 1)]
[Kind("Money percent")]
[Help("More silver from battles, by a percentage.")]
public sealed record MoneyPercent : Effect
{
    [Field(1)] [Help("The percentage added to the silver battles give.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>all-money-percent</c>: money from every source + amount %, the best one worn in the party (treasureMoneyPercent, app.js 487–492).</summary>
[Record("effect.all-money-percent", 1)]
[Kind("All money percent")]
[Help("More money from battles, quests and sales, by a percentage; the best one worn in the party counts, copies don't add up.")]
public sealed record AllMoneyPercent : Effect
{
    [Field(1)] [Help("The percentage added to money from every source.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>exp-percent</c>: EXP from battles + amount % (combat.js 1515–1518).</summary>
[Record("effect.exp-percent", 1)]
[Kind("EXP percent")]
[Help("More EXP from battles, by a percentage.")]
public sealed record ExpPercent : Effect
{
    [Field(1)] [Help("The percentage added to the EXP battles give.")] [Unit("%")] public double Amount { get; init; }
}

// ---------- The battle side (GM5's to interpret): records the sheet doesn't read ----------

/// <summary><c>low-hp-turn-start-heal-percent</c>: at a turn's start below a share of HP, restore a share of maximum HP (combat.js 941).</summary>
[Record("effect.low-hp-turn-start-heal-percent", 1)]
[Kind("Low HP turn start heal percent")]
[Help("At the start of each of its turns below a share of its HP, the character regains a share of its maximum HP.")]
public sealed record LowHpTurnStartHealPercent : Effect
{
    [Field(1)] [Help("The share of maximum HP regained.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Threshold)] [Unit("%")] public double ThresholdPercent { get; init; }
}

/// <summary><c>low-hp-summon</c>: once a combat below a share of HP, summon helpers (combat.js 3964–3976).</summary>
[Record("effect.low-hp-summon", 1)]
[Kind("Low HP summon")]
[Help("Once a combat, below a share of its HP, the character summons helpers to protect its allies.")]
public sealed record LowHpSummon : Effect
{
    [Field(1)] [Help("How many are summoned (1 to 5).")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Threshold)] [Unit("%")] public double ThresholdPercent { get; init; }
    [Field(3)] [Help("The enemy summoned, by id (steelguard-golem …).")] public string EnemyId { get; init; } = "";
    [Field(4)] [Help("The summons' strength as a share of the enemy's (not set: the summoning rule's own).")] [Unit("%")] public double? StrengthPercent { get; init; }
}

/// <summary><c>melee-hit-guard-per-rarity</c>: after a melee hit, less damage taken for each rarity step of the weapon (combat.js 2470).</summary>
[Record("effect.melee-hit-guard-per-rarity", 1)]
[Kind("Melee hit guard per rarity")]
[Help("After a melee hit the character takes less damage until its next turn: a percentage for each rarity step of its weapon.")]
public sealed record MeleeHitGuardPerRarity : Effect
{
    [Field(1)] [Help("The percentage taken off damage for each rarity step.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>ranged-splash-percent</c>: ranged hits deal a share of their damage to every other enemy (combat.js 2599).</summary>
[Record("effect.ranged-splash-percent", 1)]
[Kind("Ranged splash percent")]
[Help("Ranged hits deal a share of their damage to all other enemies.")]
public sealed record RangedSplashPercent : Effect
{
    [Field(1)] [Help("The share of the damage dealt to each other enemy.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>weapon-lifesteal-percent</c>: weapon hits heal a share of the damage dealt (combat.js 2557).</summary>
[Record("effect.weapon-lifesteal-percent", 1)]
[Kind("Weapon lifesteal percent")]
[Help("Weapon hits heal the character for a share of the damage dealt.")]
public sealed record WeaponLifestealPercent : Effect
{
    [Field(1)] [Help("The share of the damage healed.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>damage-lifesteal-percent</c>: weapon and spell damage heals a share of itself (combat.js 2187).</summary>
[Record("effect.damage-lifesteal-percent", 1)]
[Kind("Damage lifesteal percent")]
[Help("Damage the character deals with weapons and spells heals it for a share of the damage.")]
public sealed record DamageLifestealPercent : Effect
{
    [Field(1)] [Help("The share of the damage healed.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>melee-thorns-percent</c>: melee attackers take a share of the damage they deal (combat.js 2551).</summary>
[Record("effect.melee-thorns-percent", 1)]
[Kind("Melee thorns percent")]
[Help("Melee attackers take a share of the damage they deal the character.")]
public sealed record MeleeThornsPercent : Effect
{
    [Field(1)] [Help("The share of the damage returned.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>turn-start-heal-percent</c>: a share of maximum HP restored at each turn's start (combat.js 632).</summary>
[Record("effect.turn-start-heal-percent", 1)]
[Kind("Turn start heal percent")]
[Help("At the start of each of its turns the character regains a share of its maximum HP.")]
public sealed record TurnStartHealPercent : Effect
{
    [Field(1)] [Help("The share of maximum HP regained.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>turn-start-mana-percent</c>: a share of maximum Mana restored at each turn's start (combat.js 637).</summary>
[Record("effect.turn-start-mana-percent", 1)]
[Kind("Turn start Mana percent")]
[Help("At the start of each of its turns the character regains a share of its maximum Mana.")]
public sealed record TurnStartManaPercent : Effect
{
    [Field(1)] [Help("The share of maximum Mana regained.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>first-hit-guard-percent</c>: the first hit taken each battle deals less damage (combat.js 702).</summary>
[Record("effect.first-hit-guard-percent", 1)]
[Kind("First hit guard percent")]
[Help("The first hit the character takes each battle deals less damage.")]
public sealed record FirstHitGuardPercent : Effect
{
    [Field(1)] [Help("The percentage taken off that hit's damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>first-strike-damage-percent</c>: the first damaging attack or spell each battle deals more (combat.js 584).</summary>
[Record("effect.first-strike-damage-percent", 1)]
[Kind("First strike damage percent")]
[Help("The character's first attack or spell that deals damage each battle deals more.")]
public sealed record FirstStrikeDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to that damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>damage-percent-vs-race</c>: damage + amount % against the races named (combat.js 573, 1859).</summary>
[Record("effect.damage-percent-vs-race", 1)]
[Kind("Damage percent vs race")]
[Help("More damage against some races.")]
public sealed record DamagePercentVsRace : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Races)] public IReadOnlyList<string> RaceIds { get; init; } = [];
}

/// <summary>
/// <c>element-resistance-percent</c>: an element's damage taken − amount %, added to the race's and the armour's resistance
/// (combat.js 1811). Version 2 (GM6 step A2) adds the wards' list: a consumable's effect is of every element it names, or of
/// every element there is when it names none (combat.js 1813); an artifact's is of its one element (its check).
/// </summary>
[Record("effect.element-resistance-percent", 2)]
[Kind("Element resistance percent")]
[Help("Damage of one element, some or all hurts the character less (or more).")]
public sealed record ElementResistancePercent : Effect
{
    [Field(1)] [Help("The percentage taken off damage of the element (below 0: more damage).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("An artifact's element, in small letters (fire, holy …); a consumable's elements are the list below.")] public string Element { get; init; } = "";
    [Field(3)] [Help("A consumable's elements (none: every element). An artifact names one element above and leaves this empty.")]
    [Choices("basic", "fire", "water", "holy", "lightning", "blood", "dark", "ice", "earth", "wind", "nature", "death")]
    public IReadOnlyList<string> Elements { get; init; } = [];

    /// <summary>Version 1 (GM3 step 8): the artifacts' fields.</summary>
    [Record("effect.element-resistance-percent", 1)]
    public new sealed record V1
    {
        [Field(1)] public double Amount { get; init; }
        [Field(2)] public string Element { get; init; } = "";

        /// <summary>Every field kept; no list.</summary>
        public ElementResistancePercent Upgrade() => new() { Amount = Amount, Element = Element };
    }
}

/// <summary><c>healing-received-percent</c>: healing received in battle, and from a potion outside one (GM6-13), + amount % (combat.js 503–507; a masterwork's too).</summary>
[Record("effect.healing-received-percent", 1)]
[Kind("Healing received percent")]
[Help("Healing the character receives, in battle and from a potion outside one, is stronger (or weaker) by a percentage; resting and camping are not changed.")]
public sealed record HealingReceivedPercent : Effect
{
    [Field(1)] [Help("The percentage added to healing received.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>healing-given-percent</c>: every heal the character causes in battle, and by a potion outside one (GM6-13), + amount % (combat.js 504–507; a masterwork's too).</summary>
[Record("effect.healing-given-percent", 1)]
[Kind("Healing given percent")]
[Help("Every heal the character causes, in battle and by a potion outside one, is stronger (or weaker) by a percentage.")]
public sealed record HealingGivenPercent : Effect
{
    [Field(1)] [Help("The percentage added to healing given.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>spell-hit-mana-percent</c>: an enemy's damaging spell restores a share of maximum Mana (combat.js 2170).</summary>
[Record("effect.spell-hit-mana-percent", 1)]
[Kind("Spell hit Mana percent")]
[Help("When an enemy's spell damages the character, it regains a share of its maximum Mana.")]
public sealed record SpellHitManaPercent : Effect
{
    [Field(1)] [Help("The share of maximum Mana regained.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>damage-percent-vs-low-hp</c>: damage + amount % against enemies below a share of their HP (combat.js 574).</summary>
[Record("effect.damage-percent-vs-low-hp", 1)]
[Kind("Damage percent vs low HP")]
[Help("More damage against enemies below a share of their HP.")]
public sealed record DamagePercentVsLowHp : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Against enemies below this share of their maximum HP.")] [Unit("%")] public double ThresholdPercent { get; init; }
}

/// <summary><c>damage-percent-vs-larger-max-hp</c>: damage + amount % against enemies with more maximum HP (combat.js 575).</summary>
[Record("effect.damage-percent-vs-larger-max-hp", 1)]
[Kind("Damage percent vs larger max HP")]
[Help("More damage against enemies with more maximum HP than the character.")]
public sealed record DamagePercentVsLargerMaxHp : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>battle-start-weapon-power-percent</c>: weapon power + amount % for the first turns of a battle (combat.js 659).</summary>
[Record("effect.battle-start-weapon-power-percent", 1)]
[Kind("Battle start weapon power percent")]
[Help("At the start of a battle the character's weapon power rises by a percentage for some turns.")]
public sealed record BattleStartWeaponPowerPercent : Effect
{
    [Field(1)] [Help("The percentage added to weapon power.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>free-spell-chance</c>: a chance a spell costs no Mana (combat.js 4298).</summary>
[Record("effect.free-spell-chance", 1)]
[Kind("Free spell chance")]
[Help("A chance that a spell costs no Mana.")]
public sealed record FreeSpellChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>battle-start-barrier-percent</c>: a barrier of a share of maximum HP at a battle's start (combat.js 664).</summary>
[Record("effect.battle-start-barrier-percent", 1)]
[Kind("Battle start barrier percent")]
[Help("At the start of a battle the character gets a barrier of a share of its maximum HP.")]
public sealed record BattleStartBarrierPercent : Effect
{
    [Field(1)] [Help("The barrier's share of maximum HP.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>battle-start-party-stats-percent</c>: the character and its allies get all attributes + amount % for the first turns (combat.js 669).</summary>
[Record("effect.battle-start-party-stats-percent", 1)]
[Kind("Battle start party stats percent")]
[Help("At the start of a battle the character and its allies get all attributes raised by a percentage for some turns.")]
public sealed record BattleStartPartyStatsPercent : Effect
{
    [Field(1)] [Help("The percentage added to every attribute.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>on-hit-burn</c>: a chance on a weapon hit to burn the target (combat.js 2564).</summary>
[Record("effect.on-hit-burn", 1)]
[Kind("On hit burn")]
[Help("A chance on a weapon hit to burn the target for a share of its maximum HP each turn.")]
public sealed record OnHitBurn : Effect
{
    [Field(1)] [Help("The share of the target's maximum HP it burns each turn.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Chance)] [Unit("%")] public double Chance { get; init; }
    [Field(3)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>on-hit-slow</c>: a chance on a weapon hit to slow the target (combat.js 2570).</summary>
[Record("effect.on-hit-slow", 1)]
[Kind("On hit slow")]
[Help("A chance on a weapon hit to lower the target's Speed by a percentage for some turns.")]
public sealed record OnHitSlow : Effect
{
    [Field(1)] [Help("The percentage taken off the target's Speed.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Chance)] [Unit("%")] public double Chance { get; init; }
    [Field(3)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>on-hit-armor-shred</c>: weapon hits lower the target's Armor, stacking (combat.js 2575).</summary>
[Record("effect.on-hit-armor-shred", 1)]
[Kind("On hit armor shred")]
[Help("Weapon hits lower the target's Armor by a percentage for some turns, stacking up to a number of times.")]
public sealed record OnHitArmorShred : Effect
{
    [Field(1)] [Help("The percentage taken off the target's Armor for each stack.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
    [Field(3)] [Help("How many times it stacks at most.")] public double MaxStacks { get; init; }
}

/// <summary><c>turn-start-cleanse-chance</c>: a chance at each turn's start to remove a debuff.</summary>
[Record("effect.turn-start-cleanse-chance", 1)]
[Kind("Turn start cleanse chance")]
[Help("A chance at the start of each of its turns that one debuff is removed from the character.")]
public sealed record TurnStartCleanseChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>kill-restore-percent</c>: when an enemy falls, restore a share of maximum HP (and Mana) (combat.js 601–606).</summary>
[Record("effect.kill-restore-percent", 1)]
[Kind("Kill restore percent")]
[Help("When an enemy falls, the character regains a share of its maximum HP, and of its maximum Mana when given.")]
public sealed record KillRestorePercent : Effect
{
    [Field(1)] [Help("The share of maximum HP regained.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The share of maximum Mana regained (not set: none).")] [Unit("%")] public double? Mana { get; init; }
}

/// <summary><c>evade-next-attack-percent</c>: after evading, the next weapon attack deals more.</summary>
[Record("effect.evade-next-attack-percent", 1)]
[Kind("Evade next attack percent")]
[Help("After the character evades an attack, its next weapon attack deals more damage.")]
public sealed record EvadeNextAttackPercent : Effect
{
    [Field(1)] [Help("The percentage added to that attack's damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>death-save</c>: once a battle, a blow that would defeat the character leaves it at some HP.</summary>
[Record("effect.death-save", 1)]
[Kind("Death save")]
[Help("Once a battle, damage that would defeat the character leaves it standing with some HP.")]
public sealed record DeathSave : Effect
{
    [Field(1)] [Help("The HP it is left with.")] [Unit("HP")] public double Amount { get; init; }
}

/// <summary><c>spell-chain-percent</c>: damaging spells also strike one other random enemy for a share.</summary>
[Record("effect.spell-chain-percent", 1)]
[Kind("Spell chain percent")]
[Help("Damaging spells also strike one other random enemy for a share of the damage.")]
public sealed record SpellChainPercent : Effect
{
    [Field(1)] [Help("The share of the damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>first-turn-ap</c>: more AP on the first turn of each battle.</summary>
[Record("effect.first-turn-ap", 1)]
[Kind("First turn AP")]
[Help("More AP on the character's first turn of each battle.")]
public sealed record FirstTurnAp : Effect
{
    [Field(1)] [Help("The AP added.")] [Unit("AP")] public double Amount { get; init; }
}

/// <summary><c>ally-low-hp-barrier</c>: the first time each ally drops below a share of HP, a barrier (combat.js 777).</summary>
[Record("effect.ally-low-hp-barrier", 1)]
[Kind("Ally low HP barrier")]
[Help("The first time each ally drops below a share of its HP, it gets a barrier of a share of its maximum HP.")]
public sealed record AllyLowHpBarrier : Effect
{
    [Field(1)] [Help("The barrier's share of the ally's maximum HP.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Threshold)] [Unit("%")] public double ThresholdPercent { get; init; }
}

/// <summary><c>on-hit-stun-chance</c>: a chance on a weapon hit to stun the target for a turn.</summary>
[Record("effect.on-hit-stun-chance", 1)]
[Kind("On hit stun chance")]
[Help("A chance on a weapon hit to stun the target for 1 turn.")]
public sealed record OnHitStunChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>on-hit-poison</c>: weapon hits poison the target (combat.js 2590).</summary>
[Record("effect.on-hit-poison", 1)]
[Kind("On hit poison")]
[Help("Weapon hits poison the target for a share of its maximum HP each turn.")]
public sealed record OnHitPoison : Effect
{
    [Field(1)] [Help("The share of the target's maximum HP it loses each turn.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>low-hp-fury</c>: below a share of HP, more damage and Evasion (combat.js 577, 591–594).</summary>
[Record("effect.low-hp-fury", 1)]
[Kind("Low HP fury")]
[Help("Below a share of its HP the character deals more damage and gains Evasion.")]
public sealed record LowHpFury : Effect
{
    [Field(1)] [Help("The percentage added to damage.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Threshold)] [Unit("%")] public double ThresholdPercent { get; init; }
    [Field(3)] [Help("The Evasion added (not set: none).")] public double? Evasion { get; init; }
}

/// <summary><c>party-revive</c>: once a battle the first hero to fall rises again.</summary>
[Record("effect.party-revive", 1)]
[Kind("Party revive")]
[Help("Once a battle, the first of the heroes to fall rises with a share of its HP at the start of the next turn.")]
public sealed record PartyRevive : Effect
{
    [Field(1)] [Help("The share of maximum HP it rises with.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>turn-start-star</c>: at each turn's start, damage of an element to a random enemy (combat.js 649).</summary>
[Record("effect.turn-start-star", 1)]
[Kind("Turn start star")]
[Help("At the start of each of its turns the character strikes a random enemy with damage of an element, a share of its maximum Mana.")]
public sealed record TurnStartStar : Effect
{
    [Field(1)] [Help("The damage as a share of maximum Mana.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The damage's element, in small letters (holy …).")] public string Element { get; init; } = "";
}

/// <summary><c>party-damage-armor-percent</c>: the character's side deals more damage and gains Armor for the battle (combat.js 673–677).</summary>
[Record("effect.party-damage-armor-percent", 1)]
[Kind("Party damage armor percent")]
[Help("The character and every ally deal more damage and gain Armor by a percentage for the battle.")]
public sealed record PartyDamageArmorPercent : Effect
{
    [Field(1)] [Help("The percentage added to damage.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The percentage added to Armor (not set: none).")] [Unit("%")] public double? Armor { get; init; }
}

/// <summary><c>crit-damage-percent</c>: critical hits deal more damage.</summary>
[Record("effect.crit-damage-percent", 1)]
[Kind("Crit damage percent")]
[Help("Critical hits deal more damage.")]
public sealed record CritDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to critical damage.")] [Unit("%")] public double Amount { get; init; }
}
