using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The effect kinds only the consumables' data names (GM6 step A2, GM6-P6; Docs/Game/Towns.md, "How it works", step A2), tags
// 127–153: what a potion, a poison or a trap does (old-game/objects/consumables.json, combat.js's applyEffects 4069–4255 and
// triggerControlTraps 2030–2109). Ten more kinds of theirs the union had already (stat-percent, spell-power-percent …). Who
// receives an effect and for how many turns is the record around it (AppliedEffect.cs), so no kind here has a duration but
// the Frost Glyph's, whose turns are those of the slowed enemy, not the trap's. Left out of a kind: a number the old data
// gives and no rule reads (the 1 of debuff-immune, control-immune, undying and the Weighted Net). What each does in a
// battle is GM5's step A5; the words are EffectWords'.

// ---------- What acts at once ----------

/// <summary><c>heal</c>: HP restored, an amount and a share of the maximum (combat.js 4157–4170).</summary>
[Record("effect.heal", 1)]
[Kind("Heal")]
[Help("Restores HP: an amount and a share of the maximum HP.")]
public sealed record Heal : Effect
{
    [Field(1)] [Help("The HP restored.")] [Unit("HP")] public double Amount { get; init; }
    [Field(2)] [Help("The share of maximum HP restored as well.")] [Unit("%")] public double MaxPercent { get; init; }
}

/// <summary><c>restore-mana</c>: Mana restored, an amount and a share of the maximum (combat.js 4157–4170).</summary>
[Record("effect.restore-mana", 1)]
[Kind("Restore Mana")]
[Help("Restores Mana: an amount and a share of the maximum Mana.")]
public sealed record RestoreMana : Effect
{
    [Field(1)] [Help("The Mana restored.")] [Unit("Mana")] public double Amount { get; init; }
    [Field(2)] [Help("The share of maximum Mana restored as well.")] [Unit("%")] public double MaxPercent { get; init; }
}

/// <summary><c>cure</c>: negative effects removed (combat.js 4201–4206).</summary>
[Record("effect.cure", 1)]
[Kind("Cure")]
[Help("Removes negative effects in battle.")]
public sealed record Cure : Effect
{
    /// <summary>From this <see cref="Amount"/> on a cure removes everything.</summary>
    public const double Everything = 99;

    [Field(1)] [Help("How many it removes (99 or more: every one).")] public double Amount { get; init; }
    [Field(2)] [Help("A poison goes first, if there is one.")] public bool PoisonFirst { get; init; }
}

/// <summary><c>root-ap</c>: Action Points lost on the next turn (combat.js 4090–4099).</summary>
[Record("effect.root-ap", 1)]
[Kind("Root AP")]
[Help("The target loses Action Points on its next turn.")]
public sealed record RootAp : Effect
{
    [Field(1)] [Help("The Action Points lost.")] [Unit("AP")] public double Amount { get; init; }
}

// ---------- What lasts for some turns ----------

/// <summary><c>poison-dot</c>: Nature damage at each of the bearer's turns' start (combat.js 4207–4215, 1025–1032).</summary>
[Record("effect.poison-dot", 1)]
[Kind("Poison damage")]
[Help("Nature damage at the start of each of the target's turns: an amount and a share of its maximum HP.")]
public sealed record PoisonDot : Effect
{
    [Field(1)] [Help("The damage each turn.")] [Unit("HP")] public double Amount { get; init; }
    [Field(2)] [Help("The share of its maximum HP it loses each turn as well.")] [Unit("%")] public double PercentMaxHp { get; init; }
}

/// <summary><c>stun-chance</c>: a chance that the target is stunned, for one turn whatever the duration says (combat.js 4181–4188).</summary>
[Record("effect.stun-chance", 1)]
[Kind("Stun chance")]
[Help("A chance that the target loses its next turn.")]
public sealed record StunChance : Effect
{
    [Field(1)] [Help("The chance.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>all-stats-percent</c>: every attribute + amount % (combat.js 114).</summary>
[Record("effect.all-stats-percent", 1)]
[Kind("All stats percent")]
[Help("Raises (or lowers) every attribute by a percentage.")]
public sealed record AllStatsPercent : Effect
{
    [Field(1)] [Help("The percentage added to every attribute.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>defense-percent</c>: Armor or Evasion + amount % (combat.js 132).</summary>
[Record("effect.defense-percent", 1)]
[Kind("Defense percent")]
[Help("Raises (or lowers) Armor or Evasion by a percentage.")]
public sealed record DefensePercent : Effect
{
    [Field(1)] [Help("Armor or Evasion.")] [Choices("armor", "evasion")] public string Target { get; init; } = "armor";
    [Field(2)] [Help("The percentage added.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>crit-chance-percent</c>: weapon attacks' chance of a critical hit + amount points (combat.js 2632).</summary>
[Record("effect.crit-chance-percent", 1)]
[Kind("Crit chance percent")]
[Help("Weapon attacks hit critically more often: points added to the chance.")]
public sealed record CritChancePercent : Effect
{
    [Field(1)] [Help("Added to the chance of a critical hit.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>armor-pierce-percent</c>: weapon attacks ignore a share of the target's Armor (combat.js 2140).</summary>
[Record("effect.armor-pierce-percent", 1)]
[Kind("Armor pierce percent")]
[Help("Weapon attacks ignore a share of the target's Armor.")]
public sealed record ArmorPiercePercent : Effect
{
    [Field(1)] [Help("The share of Armor ignored.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>outgoing-attack-damage-percent</c>: damage dealt + amount %, by every attack or some kinds of attack (combat.js 1899).</summary>
[Record("effect.outgoing-attack-damage-percent", 1)]
[Kind("Outgoing attack damage percent")]
[Help("Attacks deal more (or less) damage: every attack, or only some kinds.")]
public sealed record OutgoingAttackDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to the damage dealt.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Only attacks of these kinds (none: every attack).")] [Choices("melee", "ranged", "spell")]
    public IReadOnlyList<string> AttackKinds { get; init; } = [];
}

/// <summary><c>elite-damage-percent</c>: damage against bosses, Empowered and Sparkling enemies + amount % (combat.js 2139).</summary>
[Record("effect.elite-damage-percent", 1)]
[Kind("Elite damage percent")]
[Help("More damage against bosses, Empowered and Sparkling enemies.")]
public sealed record EliteDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to damage against them.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>incoming-weapon-damage-percent</c>: weapon damage taken + amount % (combat.js 2635).</summary>
[Record("effect.incoming-weapon-damage-percent", 1)]
[Kind("Incoming weapon damage percent")]
[Help("Weapon attacks hurt the character more or less: a percentage added to the weapon damage it takes.")]
public sealed record IncomingWeaponDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to weapon damage taken (below 0: less damage).")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>turn-start-ap</c>: more Action Points at each turn's start (combat.js 319).</summary>
[Record("effect.turn-start-ap", 1)]
[Kind("Turn start AP")]
[Help("The character has more Action Points at the start of each of its turns.")]
public sealed record TurnStartAp : Effect
{
    [Field(1)] [Help("The Action Points added.")] [Unit("AP")] public double Amount { get; init; }
}

/// <summary><c>control-immune</c>: no stun and no loss of Action Points takes hold (combat.js 184, 1274).</summary>
[Record("effect.control-immune", 1)]
[Kind("Control immune")]
[Help("The character can't be stunned and loses no Action Points.")]
public sealed record ControlImmune : Effect;

/// <summary><c>debuff-immune</c>: no negative effect takes hold (combat.js 180); a race's is <see cref="DebuffImmunity"/>.</summary>
[Record("effect.debuff-immune", 1)]
[Kind("Debuff immune")]
[Help("No negative effect takes hold on the character while it lasts.")]
public sealed record DebuffImmune : Effect;

/// <summary><c>barrier-percent</c>: a barrier that soaks damage before HP (combat.js 4216–4226).</summary>
[Record("effect.barrier-percent", 1)]
[Kind("Barrier percent")]
[Help("A barrier that takes damage before HP does, a share of the maximum HP.")]
public sealed record BarrierPercent : Effect
{
    [Field(1)] [Help("The barrier as a share of maximum HP.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>rise-again-percent</c>: one who falls rises once with a share of its HP (combat.js 738).</summary>
[Record("effect.rise-again-percent", 1)]
[Kind("Rise again percent")]
[Help("A character who falls while it lasts rises again once with a share of its maximum HP.")]
public sealed record RiseAgainPercent : Effect
{
    [Field(1)] [Help("The share of maximum HP it rises with.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>undying</c>: HP can't fall below 1; as it ends, a share of the maximum is healed (combat.js 737, 919).</summary>
[Record("effect.undying", 1)]
[Kind("Undying")]
[Help("The character's HP can't fall below 1 while it lasts, and it is healed as it ends.")]
public sealed record Undying : Effect
{
    [Field(1)] [Help("The share of maximum HP healed as it ends.")] [Unit("%")] public double HealPercent { get; init; }
}

// ---------- The traps: laid on their bearer until they trigger ----------

/// <summary><c>trap-spring</c>: an enemy's melee attack on the party springs it (combat.js 2054).</summary>
[Record("effect.trap-spring", 1)]
[Kind("Spring Trap")]
[Help("Triggers when an enemy uses a melee attack on the party: it takes damage, a share of its maximum HP up to a limit.")]
public sealed record TrapSpring : Effect
{
    [Field(1)] [Help(EffectHelp.TrapShare)] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.TrapCap)] public double Cap { get; init; }
}

/// <summary><c>trap-spell-rune</c>: a ranged attack or spell is weakened, the prevented damage thrown back (combat.js 2157).</summary>
[Record("effect.trap-spell-rune", 1)]
[Kind("Spell Rune Trap")]
[Help("Triggers when an enemy damages its bearer with a ranged attack or a spell: a share of the damage hits the attacker instead.")]
public sealed record TrapSpellRune : Effect
{
    [Field(1)] [Help("The share of the damage turned back.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>trap-sentry</c>: any attack on its bearer springs it (combat.js 2057); it can be laid around an ally.</summary>
[Record("effect.trap-sentry", 1)]
[Kind("Sentry Trap")]
[Help("Triggers when an enemy attacks its bearer: it takes damage, a share of its maximum HP up to a limit.")]
public sealed record TrapSentry : Effect
{
    [Field(1)] [Help(EffectHelp.TrapShare)] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help(EffectHelp.TrapCap)] public double Cap { get; init; }
}

/// <summary><c>trap-tripwire</c>: a melee attacker loses Action Points on its next turn (combat.js 2071).</summary>
[Record("effect.trap-tripwire", 1)]
[Kind("Tripwire")]
[Help("Triggers when an enemy uses a melee attack on its bearer: it loses Action Points on its next turn.")]
public sealed record TrapTripwire : Effect
{
    [Field(1)] [Help("The Action Points lost.")] [Unit("AP")] public double Amount { get; init; }
}

/// <summary><c>trap-smoke</c>: any attack on its bearer gives its side Evasion until the bearer's next turn (combat.js 2094).</summary>
[Record("effect.trap-smoke", 1)]
[Kind("Smoke Trap")]
[Help("Triggers when an enemy attacks its bearer: the whole party gains Evasion until the bearer's next turn.")]
public sealed record TrapSmoke : Effect
{
    [Field(1)] [Help("The percentage added to Evasion.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>trap-frost-glyph</c>: a spell that damages its bearer slows the caster for some of the caster's turns (combat.js 2084).</summary>
[Record("effect.trap-frost-glyph", 1)]
[Kind("Frost Glyph")]
[Help("Triggers when an enemy damages its bearer with a spell: its Speed drops for some turns.")]
public sealed record TrapFrostGlyph : Effect
{
    [Field(1)] [Help("The percentage taken off the enemy's Speed.")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("How many of its turns the enemy is slowed (the trap itself waits until it triggers).")] [Unit("turns")] public double DurationTurns { get; init; }
}

/// <summary><c>trap-weighted-net</c>: a melee attacker is stunned for one turn (combat.js 2073).</summary>
[Record("effect.trap-weighted-net", 1)]
[Kind("Weighted Net")]
[Help("Triggers when an enemy uses a melee attack on its bearer: it is stunned for 1 turn.")]
public sealed record TrapWeightedNet : Effect;

/// <summary><c>trap-gravity-well</c>: any attack on its bearer costs every enemy Action Points on its next turn (combat.js 2103).</summary>
[Record("effect.trap-gravity-well", 1)]
[Kind("Gravity Well")]
[Help("Triggers when an enemy attacks its bearer: every enemy loses Action Points on its next turn.")]
public sealed record TrapGravityWell : Effect
{
    [Field(1)] [Help("The Action Points lost.")] [Unit("AP")] public double Amount { get; init; }
}
