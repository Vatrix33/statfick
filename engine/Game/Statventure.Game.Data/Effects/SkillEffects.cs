using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The effect kinds a class's skill or passive puts on somebody, or that act at once (GM5 step A8; Docs/Game/Combat.md, "How it
// works", step A8), tags 221–242: each is one of the effects of a ClassTrigger (Classes/ClassTrigger.cs), as an AppliedEffect
// with its recipient and its turns. Their battle side is Battle.Skills.cs' and its neighbours'. What the old game had a type of
// its own for and an existing kind does (restore-resource-percent, restore-full-resources, restore-summons-percent: Heal and
// RestoreMana; hex-on-hit: DefensePercent; target-all-stats-percent: AllStatsPercent; remove-random-debuff: Cure;
// lifesteal-percent: WeaponLifestealPercent while the skill runs; sunflare: two triggers, by day and by night) has none here.
// Two more are MindEffects.cs'.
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
public abstract partial record Effect;

/// <summary>
/// The power of what a skill does by itself (record <c>effect.skill-power</c>; the old <c>basePower</c>, <c>primary</c> and
/// <c>secondary</c> of <c>apply-skill-effects</c>, combat.js 4527–4537): a base and a part of two attributes, never below 0, then
/// the user's <see cref="SkillPowerPercent"/>.
/// </summary>
[Record("effect.skill-power", 1)]
[Help("How strong something a skill does is: a base and a part of two attributes of its user.")]
public sealed record SkillPower
{
    [Field(1)] [Help("basePower: what it has whatever the attributes are.")] public double Base { get; init; }
    [Field(2)] [Help("The first attribute it grows with (empty: none).")] public string Primary { get; init; } = "";
    [Field(3)] [Help("The power added for each point of it.")] public double PrimaryRatio { get; init; }
    [Field(4)] [Help("The second attribute it grows with (empty: none).")] public string Secondary { get; init; } = "";
    [Field(5)] [Help("The power added for each point of it.")] public double SecondaryRatio { get; init; }

    /// <summary>What it is worth with somebody's attributes.</summary>
    internal double With(AttributeValues attributes)
    {
        double Part(string attribute, double ratio) => AttributeValues.Has(attribute) ? attributes[attribute] * ratio : 0;
        return Base + Part(Primary, PrimaryRatio) + Part(Secondary, SecondaryRatio);
    }
}

// ---------- What lasts for some turns ----------

/// <summary><c>stun</c>: the turns are lost, without a draw (Flash Freeze, combat.js 2342 and 1057–1059).</summary>
[Record("effect.stun", 1)]
[Kind("Stun")]
[Help("The target loses its next turns, as many as the effect lasts.")]
public sealed record StunFor : Effect;

/// <summary>
/// <c>class-poison</c>, <c>poison-on-hit</c>, <c>enhanced-poison-on-hit</c> and <c>poison-all-enemies</c>: HP lost at each turn's
/// start, which no resistance lowers (Toxic Edge, combat.js 1021–1032 and 2375–2388). All of one hit's are one poison, and a new
/// one of the same attacker's takes the place of the one before.
/// </summary>
[Record("effect.class-poison", 1)]
[Kind("Poison")]
[Help("HP lost at the start of each of the target's turns, which no resistance lowers: an amount and a share of its maximum HP.")]
public sealed record ClassPoison : Effect
{
    [Field(1)] [Help("The damage each turn.")] [Unit("HP")] public double Amount { get; init; }
    [Field(2)] [Help("The share of its maximum HP it loses each turn as well.")] [Unit("%")] public double PercentMaxHp { get; init; }
}

/// <summary><c>start-duel</c>: the user and the target can only fight each other, and nobody else can choose them (Duel, combat.js 69–91 and 4728–4736).</summary>
[Record("effect.start-duel", 1)]
[Kind("Duel")]
[Help("The user and the target can only fight each other, and no other enemy can choose them.")]
public sealed record DuelLock : Effect;

/// <summary><c>guard-ally</c>: attacks meant for the target strike the user instead (Interpose, combat.js 2427–2432 and 4737–4742).</summary>
[Record("effect.guard-ally", 1)]
[Kind("Guards an ally")]
[Help("Attacks meant for the target strike the user instead, as long as the user can be chosen.")]
public sealed record GuardAlly : Effect;

/// <summary><c>consume-all-blood-supplies-stat-percent</c>: all Blood Supplies are drunk, each raises every attribute (Blood Frenzy, combat.js 4641–4647).</summary>
[Record("effect.all-stats-percent-per-blood-supply", 1)]
[Kind("Attributes by Blood Supplies")]
[Help("The user drinks all its Blood Supplies; every attribute rises by a percentage for each.")]
public sealed record AllStatsPercentPerBloodSupply : Effect
{
    [Field(1)] [Help("The percentage for each Blood Supply (the old amountPerStack).")] [Unit("%")] public double Amount { get; init; }
}

// ---------- What acts at once ----------

/// <summary>The old <c>damage</c> in <c>apply-skill-effects</c>, and <c>sunflare</c>: damage of a skill's own power, as a spell does it (Telekinetic Burst, combat.js 4712–4714).</summary>
[Record("effect.skill-damage", 1)]
[Kind("Skill damage")]
[Help("Damage of the skill's own power. Armor doesn't stop it, resistances do, as with a spell.")]
public sealed record SkillDamage : Effect
{
    [Field(1)] [Help("How strong it is.")] public SkillPower Power { get; init; } = new();
    [Field(2)] [Help("Its elements, in small letters (none: Basic); of several the one the target resists least counts.")] public IReadOnlyList<string> Elements { get; init; } = [];
}

/// <summary>The old <c>heal</c> in <c>apply-skill-effects</c>: healing of a skill's own power (Healing Halo, combat.js 4712–4714).</summary>
[Record("effect.skill-heal", 1)]
[Kind("Skill healing")]
[Help("Healing of the skill's own power.")]
public sealed record SkillHeal : Effect
{
    [Field(1)] [Help("How much it heals.")] public SkillPower Power { get; init; } = new();
}

/// <summary><c>ki-restore-mana</c>: Mana by a share of the maximum and an attribute (Ki Infusion, combat.js 4666–4671).</summary>
[Record("effect.skill-mana", 1)]
[Kind("Skill Mana")]
[Help("Restores Mana: a share of the maximum and what the skill's own power gives.")]
public sealed record SkillMana : Effect
{
    [Field(1)] [Help("What its own power gives.")] public SkillPower Power { get; init; } = new();
    [Field(2)] [Help("The share of maximum Mana.")] [Unit("%")] public double MaxPercent { get; init; }
}

/// <summary><c>bonus-damage-max-mana-percent</c>: damage by the user's maximum Mana, which Armor and resistances lower (Divine Smite, combat.js 2331–2335).</summary>
[Record("effect.bonus-damage-max-mana-percent", 1)]
[Kind("Damage by maximum Mana")]
[Help("Damage of a share of the user's maximum Mana. Armor and resistances lower it.")]
public sealed record DamageMaxManaPercent : Effect
{
    [Field(1)] [Help("The share of the user's maximum Mana.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Its elements, in small letters (none: Physical); of several the one the target resists least counts.")] public IReadOnlyList<string> Elements { get; init; } = [];
}

/// <summary>
/// <c>weapon-attack-all-enemies</c>, <c>gambit-strike</c> and <c>execute-strike</c>: a strike with the first weapon as a part of
/// the skill, without an attack's price (Rampage, Double Down, Final Blow, combat.js 4692–4711, 4760–4768).
/// </summary>
[Record("effect.weapon-strike", 1)]
[Kind("Strike")]
[Help("A strike with the first weapon, at no further cost.")]
public sealed record WeaponStrike : Effect
{
    [Field(1)] [Help("The percentage added to its power (−25: three quarters of it).")] [Unit("%")] public double PowerPercent { get; init; }
    [Field(2)] [Help("The percentage added to its Accuracy.")] [Unit("%")] public double HitPercent { get; init; }
    [Field(3)] [Help("Below this share of the target's maximum HP it is stronger (0: never).")] [Unit("%")] public double ThresholdPercent { get; init; }
    [Field(4)] [Help("The percentage added to its power then, instead of the other.")] [Unit("%")] public double ThresholdPowerPercent { get; init; }
    [Field(5)] [Help("The Action Points given back if it lands, up to what a turn starts with.")] [Unit("AP")] public double RefundAp { get; init; }
    [Field(6)] [Help("If it misses, all Action Points left are lost.")] public bool MissEndsTurn { get; init; }
}

/// <summary><c>shift-turn-meters</c> and <c>kill-turn-advance</c>: the turn comes sooner or later (Time Shift, Killing Momentum, combat.js 4755–4757 and 1949).</summary>
[Record("effect.shift-turn-meter", 1)]
[Kind("Turn meter pushed")]
[Help("Pushes a turn meter on, or back. The turn comes at 1000; nothing pushes further than 999.")]
public sealed record ShiftTurnMeter : Effect
{
    [Field(1)] [Help("How far (below 0: back).")] public double Amount { get; init; }
}

/// <summary><c>dispel-on-hit</c>: takes helpful effects away, the oldest first (Unraveling Edge, combat.js 2392–2395).</summary>
[Record("effect.dispel", 1)]
[Kind("Dispel")]
[Help("Takes helpful effects away, the oldest first.")]
public sealed record Dispel : Effect
{
    [Field(1)] [Help("How many.")] public double Amount { get; init; } = 1;
}

/// <summary><c>steal-equipped-weapon-on-crit</c>: the weapon in the target's hand changes hands, if it can be dropped (Grand Theft, combat.js 2340–2353).</summary>
[Record("effect.steal-weapon", 1)]
[Kind("Steals the weapon")]
[Help("Takes the weapon out of the target's hand into the user's pack, unless it can't be dropped.")]
public sealed record StealWeapon : Effect;

/// <summary><c>blood-supplies-flat</c>: Blood Supplies gained (Bloodfeed, combat.js 2329).</summary>
[Record("effect.gain-blood-supplies", 1)]
[Kind("Blood Supplies")]
[Help("Gives Blood Supplies.")]
public sealed record GainBloodSupplies : Effect
{
    [Field(1)] [Help("How many.")] public double Amount { get; init; }
}

/// <summary><c>set-resources-flat</c>: HP and Mana set to a number, up or down (Blood Frenzy's end, combat.js 1050–1056).</summary>
[Record("effect.set-resources", 1)]
[Kind("HP and Mana set")]
[Help("Sets HP and Mana to a number, whatever they were.")]
public sealed record SetResources : Effect
{
    [Field(1)] [Help("The HP it has then (not set: as they are).")] [Unit("HP")] public double? Hp { get; init; }
    [Field(2)] [Help("The Mana it has then (not set: as it is).")] public double? Mana { get; init; }
}

/// <summary><c>refresh-other-skills</c>: every other skill ends and can be used again (Lucid Change, combat.js 4629–4635).</summary>
[Record("effect.refresh-skills", 1)]
[Kind("Skills refreshed")]
[Help("All its other skills end and can be used again.")]
public sealed record RefreshSkills : Effect;

/// <summary><c>spread-affliction-on-kill</c>: the target's first poison or lowered defence goes on to another of its side (Contagion, combat.js 1950–1954); GM7 adds what weakens a spell.</summary>
[Record("effect.spread-affliction", 1)]
[Kind("Spreads an affliction")]
[Help("The target's oldest poison, or its oldest loss of Armor or Evasion, goes on to another of its side for the turns it had left.")]
public sealed record SpreadAffliction : Effect;

/// <summary><c>mark-target</c> and <c>tactical-mark</c>: whoever has the mark is hurt more, for the battle (Hunter's Mark, Focus Fire, combat.js 4601–4614).</summary>
[Record("effect.mark-target", 1)]
[Kind("Mark")]
[Help("Marks the target for the battle: it is hurt more. One of a kind at a time: a new one takes the old one's place.")]
public sealed record MarkTarget : Effect
{
    [Field(1)] [Help("The percentage added to the damage done to it, after every other.")] [Unit("%")] public double DamagePercent { get; init; }
    [Field(2)] [Help("The percentage added to weapons' Accuracy against it.")] [Unit("%")] public double HitPercent { get; init; }
    [Field(3)] [Help("The user's whole side profits (otherwise only the user, and the skill is ready again if the marked one falls by them).")] public bool Shared { get; init; }
    [Field(4)] [Help("How far an attack or spell of one of the side on the marked one pushes the others' turn meters on (a shared mark).")] public double TurnAdvance { get; init; }
}

/// <summary>
/// <c>predict-action</c>: the user foretells what the target does first in its next turn (Foretell, combat.js 1704–1728 and
/// 4621–4627); what a <c>prediction-upgrade</c> added is in the numbers.
/// </summary>
[Record("effect.predict-action", 1)]
[Kind("Foretells an action")]
[Help("The user foretells what the target does first in its next turn, and is safer the better the guess was.")]
public sealed record PredictAction : Effect
{
    [Field(1)] [Help("The percentage added to Armor and Evasion if it was right.")] [Unit("%")] public double DefensePercent { get; init; } = 75;
    [Field(2)] [Help("The percentage added to the damage the user takes if it was right (below 0: less).")] [Unit("%")] public double DamageTakenPercent { get; init; }
    [Field(3)] [Help("How many turns that lasts.")] [Unit("turns")] public int Turns { get; init; } = 2;
    [Field(4)] [Help("The percentage added to Armor and Evasion for one turn if it was wrong.")] [Unit("%")] public double WrongDefensePercent { get; init; } = 10;
}

/// <summary><c>raise-standard</c>: a banner that can be struck down stands beside the user and strengthens its side (Raise Standard, combat.js 4745–4759).</summary>
[Record("effect.raise-standard", 1)]
[Kind("Battle Standard")]
[Help("Raises a Battle Standard: as long as it and its bearer stand, their side does more damage.")]
public sealed record RaiseStandard : Effect
{
    [Field(1)] [Help("Its HP: this share of the user's maximum HP.")] [Unit("%")] public double HpPercent { get; init; } = 15;
    [Field(2)] [Help("The percentage added to its side's damage.")] [Unit("%")] public double DamagePercent { get; init; } = 15;
}

/// <summary><c>summon-friendly</c> in a skill: creatures come to the user's side (Raise Thrall, combat.js 2896–2956).</summary>
[Record("effect.summon-creature", 1)]
[Kind("Summons a creature")]
[Help("Calls creatures to the user's side.")]
public sealed record SummonCreature : Effect
{
    [Field(1)] [Help("enemyId: the creature, by its enemy file's id.")] public string Creature { get; init; } = "";
    [Field(2)] [Help("How many come.")] public int Count { get; init; } = 1;
    [Field(3)] [Help("maxActive: how many of them the user can have at once (not set: any number).")] public int? MostActive { get; init; }
    [Field(4)] [Help("summonBaseStatsPercent: the percentage added to each of their attributes.")] [Unit("%")] public double StatsPercent { get; init; }
}

/// <summary><c>random-animal-summon</c>, <c>combat-start-random-animal</c> and <c>low-health-random-summon</c>: beasts of a level the user is a match for, by chance (Call the Pack, combat.js 3917–3962 and 6537–6567).</summary>
[Record("effect.summon-animals", 1)]
[Kind("Summons animals")]
[Help("Calls animals to the user's side, each drawn from all that fit.")]
public sealed record SummonAnimals : Effect
{
    [Field(1)] [Help(EffectHelp.Races + " None: every race.")] public IReadOnlyList<string> RaceIds { get; init; } = [];
    [Field(2)] [Help("The class they have, by its id.")] public string ClassId { get; init; } = "beast";
    [Field(3)] [Help("maxLevelFactor: their highest level as a share of the user's (0: no such limit).")] public double LevelFactor { get; init; }
    [Field(4)] [Help("Their lowest level.")] public int MinimumLevel { get; init; } = 1;
    [Field(5)] [Help("Their highest level (not set: no such limit).")] public int? MaximumLevel { get; init; }
    [Field(6)] [Help("How many come.")] public int Count { get; init; } = 1;
}
