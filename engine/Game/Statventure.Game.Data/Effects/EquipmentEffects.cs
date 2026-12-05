using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The weapons' and armour's effect kinds (GM3 step 8, GM3-P28; Docs/Game/Arms.md, "How it works", step 8), tags 83–126:
// first the kinds the old weapons' and armour's JSON loader took (old-game/scripts/app.js 3393, weapons then armour, with
// its per-kind fields 3397–3449; six of them, from spell-add-element to restore-mana-on-elemental-hit-percent, used by no
// item of the old data since the forge took the catalogue's place), then the masterworks' and Exotics' kinds in the order
// forge-engine.js's MASTERWORKS first names them (1101–1383), each with the fields its entries give and the battle reads
// (combat.js). A field the old rules read with a default has that default; one whose default the old rules don't agree
// on, or can't hold in a record (Critical Chain's uncapped maxAmount), is not set when absent. All are the battle's
// (GM5) but where a comment names another reader.

/// <summary><c>spell-add-element</c>: spells not of an element also gain it (a unique weapon's; combat.js 4309).</summary>
[Record("effect.spell-add-element", 1)]
[Kind("Spell add element")]
[Help("Spells not of an element also gain that element. A weapon's or armour's effect of the old catalogue no item has had since the forge; the battle reads it when its rules come.")]
public sealed record SpellAddElement : Effect
{
    [Field(1)] [Help("Always 0 (the old loader refused any other).")] public double Amount { get; init; }
    [Field(2)] [Help("The element added, in small letters.")] public string Element { get; init; } = "";
}

/// <summary><c>damage-percent-vs-slower</c>: damage + amount % against slower targets.</summary>
[Record("effect.damage-percent-vs-slower", 1)]
[Kind("Damage percent vs slower")]
[Help("More damage against targets slower than the character. A weapon's or armour's effect of the old catalogue no item has had since the forge; the battle reads it when its rules come.")]
public sealed record DamagePercentVsSlower : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary>
/// <c>damage-and-pierce-vs-larger-max-hp</c>: against targets with more maximum HP, more damage and Armor Pierce, either a
/// step of damage for every <c>stepPercent</c> more up to <c>maxAmount</c> (Giantslayer), or the whole amount from
/// <c>thresholdPercent</c> more (combat.js 2445–2454).
/// </summary>
[Record("effect.damage-and-pierce-vs-larger-max-hp", 1)]
[Kind("Damage and pierce vs larger max HP")]
[Help("Against targets with more maximum HP than the character: more damage, growing with the difference or from a threshold, and more Armor Pierce.")]
public sealed record DamageAndPierceVsLargerMaxHp : Effect
{
    [Field(1)] [Help("The percentage added to damage (for each step when growing).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Growing: a step for every this much more maximum HP, in % of the character's (0: the threshold form).")] [Unit("%")] public double StepPercent { get; init; }
    [Field(3)] [Help("Growing: the most damage added (not set: no limit).")] [Unit("%")] public double? MaxAmount { get; init; }
    [Field(4)] [Help("The threshold form: from this much more maximum HP, in % of the character's.")] [Unit("%")] public double ThresholdPercent { get; init; }
    [Field(5)] [Help("The Armor Pierce added against them.")] [Unit("%")] public double ArmorPiercePercent { get; init; }
}

/// <summary><c>bonus-basic-attack-percent</c>: each hit deals more Basic damage and pierces Armor.</summary>
[Record("effect.bonus-basic-attack-percent", 1)]
[Kind("Bonus basic attack percent")]
[Help("Each hit deals more Basic damage and pierces more Armor. A weapon's or armour's effect of the old catalogue no item has had since the forge; the battle reads it when its rules come.")]
public sealed record BonusBasicAttackPercent : Effect
{
    [Field(1)] [Help("The percentage of Basic damage added.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The Armor Pierce added.")] [Unit("%")] public double ArmorPiercePercent { get; init; }
}

/// <summary><c>golden-apex-choice</c>: before each spell, a choice of two empowerments (a unique weapon's; combat.js 4309).</summary>
[Record("effect.golden-apex-choice", 1)]
[Kind("Golden apex choice")]
[Help("Before each spell the character chooses: all-enemy effects with more damage, or more unreducible damage. A weapon's or armour's effect of the old catalogue no item has had since the forge; the battle reads it when its rules come.")]
public sealed record GoldenApexChoice : Effect
{
    [Field(1)] [Help("Always 0 (the old loader refused any other).")] public double Amount { get; init; }
}

/// <summary><c>unreducible-cleave-percent</c>: other enemies take a share of the attack's damage, unreducible (combat.js 2496).</summary>
[Record("effect.unreducible-cleave-percent", 1)]
[Kind("Unreducible cleave percent")]
[Help("Other enemies take a share of the attack's damage, which their defences don't reduce.")]
public sealed record UnreducibleCleavePercent : Effect
{
    [Field(1)] [Help("The share of the damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>cleave-percent</c>: other enemies take a share of the attack's damage, their defences applying (combat.js 2502).</summary>
[Record("effect.cleave-percent", 1)]
[Kind("Cleave percent")]
[Help("Other enemies take a share of the attack's damage; their defences apply.")]
public sealed record CleavePercent : Effect
{
    [Field(1)] [Help("The share of the damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>weapon-power-from-armor-percent</c>: weapon power + a share of current Armor (app.js 3621, combat.js 2288).</summary>
[Record("effect.weapon-power-from-armor-percent", 1)]
[Kind("Weapon power from armor percent")]
[Help("The weapon gains power equal to a share of the wielder's current Armor.")]
public sealed record WeaponPowerFromArmorPercent : Effect
{
    [Field(1)] [Help("The share of Armor added as power.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>party-mana-drain-on-hit-percent</c>: a hit drains a share of the target's Mana for the party (combat.js 2520).</summary>
[Record("effect.party-mana-drain-on-hit-percent", 1)]
[Kind("Party Mana drain on hit percent")]
[Help("A hit drains a share of the target's current Mana and shares it with the party.")]
public sealed record PartyManaDrainOnHitPercent : Effect
{
    [Field(1)] [Help("The share of the target's Mana drained.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>bonus-damage-from-armor-percent</c>: a damaging hit deals a share of the wielder's Armor more (combat.js 2492).</summary>
[Record("effect.bonus-damage-from-armor-percent", 1)]
[Kind("Bonus damage from armor percent")]
[Help("A damaging hit deals a share of the wielder's Armor as bonus damage.")]
public sealed record BonusDamageFromArmorPercent : Effect
{
    [Field(1)] [Help("The share of Armor dealt.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>mark-on-hit</c>: a chance on a hit to mark the target, which then takes more melee and ranged damage (combat.js 2488).</summary>
[Record("effect.mark-on-hit", 1)]
[Kind("Mark on hit")]
[Help("A chance on a hit to mark the target for some turns: it takes more melee and ranged damage.")]
public sealed record MarkOnHit : Effect
{
    [Field(1)] [Help("The percentage added to the melee and ranged damage the target takes.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Chance)] [Unit("%")] public double Chance { get; init; }
    [Field(3)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>all-stats-on-damage</c>: after taking damage, all basic stats + amount % for some turns, stacking (combat.js 790).</summary>
[Record("effect.all-stats-on-damage", 1)]
[Kind("All stats on damage")]
[Help("After taking damage the wearer's basic attributes rise by a percentage for some turns, stacking up to a number of times.")]
public sealed record AllStatsOnDamage : Effect
{
    [Field(1)] [Help("The percentage added to every basic attribute for each stack.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("How many times it stacks at most (1 or less: it doesn't stack).")] public double MaxStacks { get; init; }
    [Field(3)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>summon-empowerment</c>: the wielder's summons gain HP, Mana and damage (combat.js 2894).</summary>
[Record("effect.summon-empowerment", 1)]
[Kind("Summon empowerment")]
[Help("The wielder's summons gain maximum HP, maximum Mana and damage by percentages.")]
public sealed record SummonEmpowerment : Effect
{
    [Field(1)] [Help("The percentage added to the summons' maximum HP.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The percentage added to their maximum Mana.")] [Unit("%")] public double ManaPercent { get; init; }
    [Field(3)] [Help("The percentage added to their damage.")] [Unit("%")] public double DamagePercent { get; init; }
}

/// <summary><c>offhand-armor-pierce-percent</c>: off-hand attacks pierce more Armor (combat.js 2602).</summary>
[Record("effect.offhand-armor-pierce-percent", 1)]
[Kind("Offhand armor pierce percent")]
[Help("Attacks with the weapon in the off hand gain Armor Pierce.")]
public sealed record OffhandArmorPiercePercent : Effect
{
    [Field(1)] [Help("The Armor Pierce added.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>weapon-crit-percent-vs-class</c>: crit chance × (1 + amount / 100) against classes named.</summary>
[Record("effect.weapon-crit-percent-vs-class", 1)]
[Kind("Weapon crit percent vs class")]
[Help("A higher crit chance against some classes: multiplied by one plus the percentage. A weapon's or armour's effect of the old catalogue no item has had since the forge; the battle reads it when its rules come.")]
public sealed record WeaponCritPercentVsClass : Effect
{
    [Field(1)] [Help("The percentage the crit chance is raised by.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Classes)] public IReadOnlyList<string> ClassIds { get; init; } = [];
}

/// <summary><c>mana-retaliation</c>: after taking damage, spend Mana to return a share as an element's damage (combat.js 806, 853).</summary>
[Record("effect.mana-retaliation", 1)]
[Kind("Mana retaliation")]
[Help("After taking damage the wielder may spend Mana to return a share of it as damage of an element (0 AP).")]
public sealed record ManaRetaliation : Effect
{
    [Field(1)] [Help("The share of the damage returned.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The element of the damage returned, in small letters.")] public string Element { get; init; } = "";
    [Field(3)] [Help("The Mana it costs.")] [Unit("Mana")] public double ManaCost { get; init; }
}

/// <summary><c>incoming-race-damage-percent</c>: damage taken from the races named + amount % (combat.js 1876).</summary>
[Record("effect.incoming-race-damage-percent", 1)]
[Kind("Incoming race damage percent")]
[Help("Damage the wearer takes from some races changes by a percentage (below 0: less damage).")]
public sealed record IncomingRaceDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to damage taken from them.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Races)] public IReadOnlyList<string> RaceIds { get; init; } = [];
}

/// <summary><c>restore-mana-on-elemental-hit-percent</c>: after taking an element's damage, restore a share of maximum Mana.</summary>
[Record("effect.restore-mana-on-elemental-hit-percent", 1)]
[Kind("Restore Mana on elemental hit percent")]
[Help("After taking damage of an element the wearer regains a share of its maximum Mana. A weapon's or armour's effect of the old catalogue no item has had since the forge; the battle reads it when its rules come.")]
public sealed record RestoreManaOnElementalHitPercent : Effect
{
    [Field(1)] [Help("The share of maximum Mana regained.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The element, in small letters.")] public string Element { get; init; } = "";
}

/// <summary><c>all-stats-on-nonbasic-spell-damage-per-tier</c>: after non-Basic spell damage, all basic stats + amount % per tier (combat.js 2199).</summary>
[Record("effect.all-stats-on-nonbasic-spell-damage-per-tier", 1)]
[Kind("All stats on nonbasic spell damage per tier")]
[Help("After dealing non-Basic spell damage the wearer's basic attributes rise by a percentage for each tier of the spell, for some turns.")]
public sealed record AllStatsOnNonbasicSpellDamagePerTier : Effect
{
    [Field(1)] [Help("The percentage added to every basic attribute for each spell tier.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>damage-charge</c>: taking damage charges the next attack or spell (combat.js 799, 828).</summary>
[Record("effect.damage-charge", 1)]
[Kind("Damage charge")]
[Help("Taking damage gives a charge: the next attack or spell deals more for each, and a full set gives a bonus of its own.")]
public sealed record DamageCharge : Effect
{
    [Field(1)] [Help("The percentage added to damage for each charge.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The most charges.")] public double Maximum { get; init; }
    [Field(3)] [Help("The percentage added at the most charges, in place of the charges' sum.")] [Unit("%")] public double FullBonusPercent { get; init; }
}

/// <summary><c>armor-from-max-hp-percent</c>: Armor + a share of maximum HP (app.js 3617).</summary>
[Record("effect.armor-from-max-hp-percent", 1)]
[Kind("Armor from max HP percent")]
[Help("The wearer gains Armor equal to a share of its maximum HP.")]
public sealed record ArmorFromMaxHpPercent : Effect
{
    [Field(1)] [Help("The share of maximum HP added as Armor.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>missing-hp-spell-ward</c>: spell damage − amount % at full HP, a point less for every share missing (combat.js 1906).</summary>
[Record("effect.missing-hp-spell-ward", 1)]
[Kind("Missing HP spell ward")]
[Help("Spell damage taken is reduced by a percentage at full HP, one point less for every share of HP missing.")]
public sealed record MissingHpSpellWard : Effect
{
    [Field(1)] [Help("The percentage taken off spell damage at full HP.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The share of HP missing that takes a point off.")] [Unit("%")] public double MissingHpPercentPerPoint { get; init; }
}

/// <summary><c>damage-percent-vs-wounded</c>: damage + amount % against targets at or below a share of HP, more against some races (combat.js 1848–1851).</summary>
[Record("effect.damage-percent-vs-wounded", 1)]
[Kind("Damage percent vs wounded")]
[Help("More damage against targets at or below a share of their HP, and a different amount against some races.")]
public sealed record DamagePercentVsWounded : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("At or below this share of their maximum HP.")] [Unit("%")] public double HpPercent { get; init; } = 30;
    [Field(3)] [Help("The percentage against a race in place of the amount, by race id.")] [Unit("%")] public IReadOnlyDictionary<string, double> RaceBonus { get; init; } = new Dictionary<string, double>();
}

/// <summary><c>element-resistance</c>: damage of the elements named taken − amount % (combat.js 1798).</summary>
[Record("effect.element-resistance", 1)]
[Kind("Element resistance")]
[Help("Damage of some elements hurts the wearer less.")]
public sealed record ElementResistance : Effect
{
    [Field(1)] [Help("The percentage taken off damage of those elements.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The elements, in small letters.")] public IReadOnlyList<string> Elements { get; init; } = [];
}

/// <summary><c>crit-vs-targets</c>: against the classes or races named, more crit chance and damage (combat.js 1853).</summary>
[Record("effect.crit-vs-targets", 1)]
[Kind("Crit vs targets")]
[Help("Against enemies of some classes or races: a higher crit chance and more crit damage.")]
public sealed record CritVsTargets : Effect
{
    [Field(1)] [Help(EffectHelp.Classes)] public IReadOnlyList<string> ClassIds { get; init; } = [];
    [Field(2)] [Help(EffectHelp.Races)] public IReadOnlyList<string> RaceIds { get; init; } = [];
    [Field(3)] [Help("The crit chance added, in points.")] public double Chance { get; init; }
    [Field(4)] [Help("The percentage added to crit damage.")] [Unit("%")] public double Damage { get; init; }
}

/// <summary><c>always-hit</c>: the weapon never misses (combat.js 2290).</summary>
[Record("effect.always-hit", 1)]
[Kind("Always hit")]
[Help("The weapon never misses.")]
public sealed record AlwaysHit : Effect
{
    [Field(1)] [Help("Not read (the old masterwork gives 1).")] public double Amount { get; init; }
}

/// <summary><c>critical-chain-damage-percent</c>: each critical hit charges the next attack, a run of them further (combat.js 2656–2658).</summary>
[Record("effect.critical-chain-damage-percent", 1)]
[Kind("Critical chain damage percent")]
[Help("Each critical hit charges the next attack with more damage, each further one in a row adds more, up to a limit; a hit that isn't critical uses the charge up.")]
public sealed record CriticalChainDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added for each critical hit in the run.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The most added (not set: the old rules' own: no limit on the damage, a run of 300 % on the count).")] [Unit("%")] public double? MaxAmount { get; init; }
}

/// <summary><c>prism-basic-damage</c>: Basic damage splits into four quarters of random elements (combat.js 2146).</summary>
[Record("effect.prism-basic-damage", 1)]
[Kind("Prism basic damage")]
[Help("The wielder's Basic damage splits into four quarters: one stays Basic, the other three become random other elements.")]
public sealed record PrismBasicDamage : Effect
{
    [Field(1)] [Help("Not read (the old masterwork gives 25).")] public double Amount { get; init; }
}

/// <summary><c>absorb-element-spell-chance</c>: a chance to absorb a hostile spell of an element (combat.js 4009).</summary>
[Record("effect.absorb-element-spell-chance", 1)]
[Kind("Absorb element spell chance")]
[Help("A chance to absorb a hostile spell of an element and regain the Mana it cost.")]
public sealed record AbsorbElementSpellChance : Effect
{
    [Field(1)] [Help("The spells' element, in small letters (empty: any).")] public string Element { get; init; } = "";
    [Field(2)] [Help("The chance.")] [Unit("%")] public double Chance { get; init; }
}

/// <summary>
/// <c>turning-seasons</c>: the armour turns through its seasons every few of the wearer's turns, each with its own effects
/// (Rootbark; combat.js 3863–3880).
/// </summary>
[Record("effect.turning-seasons", 1)]
[Kind("Turning seasons")]
[Help("The armour turns through seasons every few of the wearer's turns in battle; each season regains HP or gives timed effects.")]
public sealed record TurningSeasons : Effect
{
    [Field(1)] [Help("Not read (the old masterwork gives 0).")] public double Amount { get; init; }
    [Field(2)] [Help("How many of the wearer's turns each season lasts (0: 2).")] [Unit("turns")] public double Turns { get; init; } = 2;
    [Field(3)] [Help("The seasons, in their order.")] public IReadOnlyList<TurningSeason> Seasons { get; init; } = [];
}

/// <summary>A season of <see cref="TurningSeasons"/> (record <c>effect.turning-seasons.season</c>; the old <c>seasons</c>' objects).</summary>
[Record("effect.turning-seasons.season", 1)]
[Help("A season of turning armour: its name, the HP it regains each turn and the timed effects it gives.")]
public sealed record TurningSeason
{
    [Field(1)] [Help("id: the season's id (spring …).")] public string Id { get; init; } = "";
    [Field(2)] [Help("name: its name as the battle shows it.")] public string Name { get; init; } = "";
    [Field(3)] [Help("regenHpPercent: the share of maximum HP regained each turn (0: none).")] [Unit("%")] public double RegenHpPercent { get; init; }
    [Field(4)] [Help("effects: the battle's timed effects it gives while it lasts.")] public IReadOnlyList<TurningSeasonEffect> Effects { get; init; } = [];
}

/// <summary>
/// A timed effect a season gives (record <c>effect.turning-seasons.timed</c>; the old season's <c>effects</c>' objects, the
/// battle's timed effects keyed <c>type</c>, GM5's: <c>outgoing-attack-damage-percent</c>, <c>spell-power-percent</c>,
/// <c>melee-retaliation-percent</c>, <c>incoming-weapon-damage-percent</c>, <c>incoming-spell-damage-percent</c>).
/// </summary>
[Record("effect.turning-seasons.timed", 1)]
[Help("A timed effect of the battle that a season gives: its type and amount, and the attack kinds or element it is for.")]
public sealed record TurningSeasonEffect
{
    [Field(1)] [Help("type: the battle's timed effect (outgoing-attack-damage-percent, melee-retaliation-percent …).")] public string Type { get; init; } = "";
    [Field(2)] [Help("amount: its amount.")] public double Amount { get; init; }
    [Field(3)] [Help("attackKinds: only for these attack kinds (melee, ranged …; empty: every kind).")] public IReadOnlyList<string> AttackKinds { get; init; } = [];
    [Field(4)] [Help("element: its element, in small letters (empty: none).")] public string Element { get; init; } = "";
}

/// <summary><c>armor-pierce-bonus</c>: attacks ignore more of the target's Armor.</summary>
[Record("effect.armor-pierce-bonus", 1)]
[Kind("Armor pierce bonus")]
[Help("Attacks ignore more of the target's Armor, added to the weapon's Armor Pierce (up to 100 %).")]
public sealed record ArmorPierceBonus : Effect
{
    [Field(1)] [Help("The Armor Pierce added.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>stun-on-hit-chance</c>: a chance on a damaging hit to stun the target for a turn (combat.js 2508).</summary>
[Record("effect.stun-on-hit-chance", 1)]
[Kind("Stun on hit chance")]
[Help("A chance on a damaging hit to stun the target for 1 turn.")]
public sealed record StunOnHitChance : Effect
{
    [Field(1)] [Help("The chance the label shows.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The chance the battle rolls.")] [Unit("%")] public double Chance { get; init; }
}

/// <summary><c>turn-and-speed-lock</c>: the wielder's turn meter can't be pushed back nor its Speed lowered (app.js 1193).</summary>
[Record("effect.turn-and-speed-lock", 1)]
[Kind("Turn and speed lock")]
[Help("The wielder's turn meter can't be pushed back and its Speed can't be lowered.")]
public sealed record TurnAndSpeedLock : Effect
{
    [Field(1)] [Help("Not read (the old masterwork gives 0).")] public double Amount { get; init; }
}

/// <summary><c>spell-reflect-percent</c>: a share of an enemy's spell damage strikes its caster back (combat.js 2178).</summary>
[Record("effect.spell-reflect-percent", 1)]
[Kind("Spell reflect percent")]
[Help("When an enemy's spell damages the wearer, a share of the damage strikes its caster back in the spell's element.")]
public sealed record SpellReflectPercent : Effect
{
    [Field(1)] [Help("The share of the damage reflected.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>extra-target-spell</c>: a single-target spell can take a second target for more Mana (combat.js 4051).</summary>
[Record("effect.extra-target-spell", 1)]
[Kind("Extra target spell")]
[Help("A single-target spell can take a second target for more Mana.")]
public sealed record ExtraTargetSpell : Effect
{
    [Field(1)] [Help("The percentage added to the spell's Mana cost.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>second-strike</c>: less damage, but each hit strikes again for the same (combat.js 2625).</summary>
[Record("effect.second-strike", 1)]
[Kind("Second strike")]
[Help("The weapon deals less damage, but each hit strikes the target again for the same amount.")]
public sealed record SecondStrike : Effect
{
    [Field(1)] [Help("The percentage taken off each strike's damage.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>fifth-attack-boost</c>: every few attacks in a battle deal more and echo to the other enemies (combat.js 2621–2677).</summary>
[Record("effect.fifth-attack-boost", 1)]
[Kind("Fifth attack boost")]
[Help("Every few attacks with the weapon in a battle deal more damage (more still on a critical hit) and echo a share to every other enemy.")]
public sealed record FifthAttackBoost : Effect
{
    [Field(1)] [Help("The percentage added to that attack's damage.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Which attack: every this many (below 1: 1).")] public double Every { get; init; } = 5;
    [Field(3)] [Help("The percentage added when it is a critical hit.")] [Unit("%")] public double CriticalAmount { get; init; }
    [Field(4)] [Help("The share of the damage echoed to every other enemy.")] [Unit("%")] public double EchoPercent { get; init; }
}

/// <summary><c>spell-cost-mark-on-damage</c>: enemies damaged pay more Mana for spells for a while (combat.js 2515).</summary>
[Record("effect.spell-cost-mark-on-damage", 1)]
[Kind("Spell cost mark on damage")]
[Help("Enemies the weapon damages are marked: their spells cost more Mana for some turns.")]
public sealed record SpellCostMarkOnDamage : Effect
{
    [Field(1)] [Help("The percentage added to their spells' Mana cost.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>avalanche-counters</c>: damage taken adds counters; a full set slows every enemy (combat.js 798).</summary>
[Record("effect.avalanche-counters", 1)]
[Kind("Avalanche counters")]
[Help("Each damage taken adds a counter; at the most, every enemy loses Speed for some turns and the counters reset.")]
public sealed record AvalancheCounters : Effect
{
    [Field(1)] [Help("The percentage of Speed every enemy loses.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The counters that set it off.")] public double Maximum { get; init; }
    [Field(3)] [Help(EffectHelp.Turns)] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>armor-break-on-hit</c>: every hit removes a share of the target's Armor for a while, stacking (combat.js 2460–2467).</summary>
[Record("effect.armor-break-on-hit", 1)]
[Kind("Armor break on hit")]
[Help("Every hit removes a share of the target's Armor for some turns (more on a critical hit); each hit stacks.")]
public sealed record ArmorBreakOnHit : Effect
{
    [Field(1)] [Help("The percentage of Armor removed.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The percentage removed on a critical hit.")] [Unit("%")] public double CritAmount { get; init; }
    [Field(3)] [Help("How many turns it lasts (below 1: 1).")] [Unit("turns")] public double DurationTurns { get; init; } = 1;
}

/// <summary><c>lethal-survive-chance</c>: a chance to survive a lethal blow at 1 HP (combat.js 727–728).</summary>
[Record("effect.lethal-survive-chance", 1)]
[Kind("Lethal survive chance")]
[Help("When damage would bring the wearer to 0 HP: a chance to survive at 1 HP instead.")]
public sealed record LethalSurviveChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>damage-per-evasion</c>: damage + amount % for every few points of the wielder's Evasion (combat.js 1856–1857).</summary>
[Record("effect.damage-per-evasion", 1)]
[Kind("Damage per evasion")]
[Help("More damage for every few points of the wielder's Evasion.")]
public sealed record DamagePerEvasion : Effect
{
    [Field(1)] [Help("The percentage added for each step.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("The Evasion each step takes (below 1: 1).")] public double Evasion { get; init; } = 4;
}

/// <summary><c>per-rune-damage-pierce</c>: every rune attached adds damage and Armor Pierce (Cherubim's; counted in its stats by the forge).</summary>
[Record("effect.per-rune-damage-pierce", 1)]
[Kind("Per rune damage pierce")]
[Help("Every rune attached adds a percentage of damage and as many points of Armor Pierce.")]
public sealed record PerRuneDamagePierce : Effect
{
    [Field(1)] [Help("The percentage of damage and the Armor Pierce each rune adds.")] public double Amount { get; init; }
}

/// <summary><c>shared-burden</c>: damage and healing received − amount %, the part taken off shared by the allies (combat.js 532–533).</summary>
[Record("effect.shared-burden", 1)]
[Kind("Shared burden")]
[Help("Damage and healing the wearer receives in battle are lowered by a percentage; the part taken off is shared by its living allies.")]
public sealed record SharedBurden : Effect
{
    [Field(1)] [Help("The percentage taken off (0 to 100).")] [Unit("%")] public double Amount { get; init; }
}
