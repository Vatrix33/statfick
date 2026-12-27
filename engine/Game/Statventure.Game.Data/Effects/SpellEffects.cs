using Statventure.Game.Data.Battles;
using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The effect kinds only a spell puts on somebody for a while (GM7 step A3; Docs/Game/Magic.md, "How it works", step A3), tags
// 245–259, the union's version 5: numbers and bans of a fighter that no kind before had. What a spell does with them is the part
// around them (Magic/SpellPart.Lasting: whom, how likely, for how many turns). No battle asks them yet: each comes with the step
// that gives it its rule (the tests' SpellKindsTests has the list).
[Subtype(245, typeof(FleeDisabled))]
[Subtype(246, typeof(StatusImmune))]
[Subtype(247, typeof(IncomingElementDamagePercent))]
[Subtype(248, typeof(IncomingAttackMissChance))]
[Subtype(249, typeof(DamageDealtPercent))]
[Subtype(250, typeof(SpeedLossImmune))]
[Subtype(251, typeof(Untargetable))]
[Subtype(252, typeof(DrainHealingPercent))]
[Subtype(253, typeof(HealingManaPercent))]
[Subtype(254, typeof(DefeatChanceTimes))]
[Subtype(255, typeof(IncomingDefeatChanceTimes))]
[Subtype(256, typeof(DefeatImmune))]
[Subtype(257, typeof(StatusFullAt))]
[Subtype(258, typeof(DamageImmune))]
[Subtype(259, typeof(DebuffsWait))]
public abstract partial record Effect;

/// <summary><c>flee-disabled</c>: no attempt to flee (Static Cage, Pressure Vortex; an old kind that only enemies' spells had, combat.js 2795).</summary>
[Record("effect.flee-disabled", 1)]
[Kind("Can't flee")]
[Help("Its bearer can't try to flee.")]
public sealed record FleeDisabled : Effect;

/// <summary><c>status-immune</c>: some statuses don't take hold (Phoenix Mantle, Grounding).</summary>
[Record("effect.status-immune", 1)]
[Kind("Immune to statuses")]
[Help("These statuses can't be put on its bearer. One it already has stays: a spell ends that with a part of its own.")]
public sealed record StatusImmune : Effect
{
    [Field(1)] [Help("The statuses, by id (burning, chilled …).")] [References(typeof(BattleStatus))] public IReadOnlyList<string> Statuses { get; init; } = [];

    /// <summary>One status at least.</summary>
    [Check]
    static void Usable(StatusImmune effect, CheckContext check)
    {
        if (effect.Statuses.Count == 0)
            check.Report(RecordPath.Root.Field("statuses"), "it keeps no status off: name one");
    }
}

/// <summary>
/// <c>incoming-element-damage-percent</c>: damage of some elements taken, whatever it comes from (Phoenix Mantle's Fire damage of every
/// kind), or from spells of several elements (Elemental Screen). <see cref="IncomingSpellDamagePercent"/> is of the spells of one element or of
/// all, <see cref="IncomingAttackDamagePercent"/> of attacks whatever their element, <see cref="IncomingWeaponDamagePercent"/> of weapons.
/// </summary>
[Record("effect.incoming-element-damage-percent", 1)]
[Kind("Damage taken from elements")]
[Help("Its bearer takes more or less damage of some elements, whether it comes from a weapon, a spell, a status or anything else.")]
public sealed record IncomingElementDamagePercent : Effect
{
    [Field(1)] [Help("The percentage added to the damage taken (below 0: less damage).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Damage of these elements.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public IReadOnlyList<string> Elements { get; init; } = [];
    [Field(3)] [Help("Only from attacks of these kinds (none: whatever it comes from, a status too).")] [Choices("melee", "ranged", "spell")] public IReadOnlyList<string> AttackKinds { get; init; } = [];

    /// <summary>What another kind of effect says already is said by that one alone.</summary>
    [Check]
    static void Usable(IncomingElementDamagePercent effect, CheckContext check)
    {
        if (effect.Elements.Count == 0)
            check.Report(RecordPath.Root.Field("elements"), "name an element: damage whatever its element is effect.incoming-attack-damage-percent");
        else if (effect is { Elements.Count: 1, AttackKinds: ["spell"] })
            check.Report(RecordPath.Root.Field("attackKinds"), "damage from the spells of one element is effect.incoming-spell-damage-percent");
    }
}

/// <summary><c>incoming-attack-miss-chance</c>: attacks of some kinds that would hit miss (Tempest Veil's ranged ones; a spell's is <see cref="IncomingSpellMissChance"/>).</summary>
[Record("effect.incoming-attack-miss-chance", 1)]
[Kind("Attacks miss")]
[Help("An attack on its bearer that would hit may miss.")]
public sealed record IncomingAttackMissChance : Effect
{
    [Field(1)] [Help("The chance with each such attack.")] [Unit("%")] [Limits(0, 100)] public double Amount { get; init; }
    [Field(2)] [Help("Only attacks of these kinds (none: every attack).")] [Choices("melee", "ranged", "spell")] public IReadOnlyList<string> AttackKinds { get; init; } = [];

    /// <summary>What another kind of effect says already is said by that one alone.</summary>
    [Check]
    static void Usable(IncomingAttackMissChance effect, CheckContext check)
    {
        if (effect.AttackKinds is ["spell"])
            check.Report(RecordPath.Root.Field("attackKinds"), "a chance that spells miss is effect.incoming-spell-miss-chance");
    }
}

/// <summary>
/// <c>damage-dealt-percent</c>: damage dealt against one alone or for a number of attacks (Contempt, Reprimand). Without either it is
/// <see cref="OutgoingAttackDamagePercent"/>.
/// </summary>
[Record("effect.damage-dealt-percent", 1)]
[Kind("Damage dealt percent")]
[Help("Its bearer's attacks and spells deal more or less damage, only against whoever put this on it or only the next few.")]
public sealed record DamageDealtPercent : Effect
{
    [Field(1)] [Help("The percentage added to the damage dealt (below 0: less damage).")] [Unit("%")] public double Amount { get; init; }
    [Field(2)] [Help("Only attacks of these kinds (none: every attack and spell).")] [Choices("melee", "ranged", "spell")] public IReadOnlyList<string> AttackKinds { get; init; } = [];
    [Field(3)] [Help("Only against whoever put it on its bearer.")] public bool AgainstCaster { get; init; }
    [Field(4)] [Help("How many attacks or spells it lasts at most (0: they don't end it).")] [Unit("hits")] [Limits(0, 1000)] public int Hits { get; init; }

    /// <summary>What another kind of effect says already is said by that one alone.</summary>
    [Check]
    static void Usable(DamageDealtPercent effect, CheckContext check)
    {
        if (effect is { AgainstCaster: false, Hits: 0 })
            check.Report(RecordPath.Root, "against everybody and whatever the number of attacks it is effect.outgoing-attack-damage-percent");
    }
}

/// <summary><c>speed-loss-immune</c>: nothing lowers its bearer's Speed (Eye of the Gale, Calm Within). A status that would (Chilled, Soaked) takes hold all the same, without the loss of Speed (GM7-24).</summary>
[Record("effect.speed-loss-immune", 1)]
[Kind("Can't be slowed")]
[Help("No effect lowers its bearer's Speed.")]
public sealed record SpeedLossImmune : Effect;

/// <summary><c>untargetable</c>: what strikes one alone can't choose its bearer (Shadow Step); what strikes everybody strikes it.</summary>
[Record("effect.untargetable", 1)]
[Kind("Can't be chosen")]
[Help("No attack and no spell that strikes one alone can choose its bearer.")]
public sealed record Untargetable : Effect;

/// <summary><c>drain-healing-percent</c>: what a drain heals its bearer (Blood Moon); other healing is <see cref="HealingReceivedPercent"/>'s.</summary>
[Record("effect.drain-healing-percent", 1)]
[Kind("Drains heal percent")]
[Help("Life its bearer drains heals it more or less.")]
public sealed record DrainHealingPercent : Effect
{
    [Field(1)] [Help("The percentage added to the healing.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>healing-mana-percent</c>: who heals regains Mana (Wellspring).</summary>
[Record("effect.healing-mana-percent", 1)]
[Kind("Healing restores Mana")]
[Help("Each time its bearer heals somebody it regains a share of that healing as Mana.")]
public sealed record HealingManaPercent : Effect
{
    [Field(1)] [Help("The share of the healing.")] [Unit("%")] public double Amount { get; init; }
}

/// <summary><c>defeat-chance-times</c>: every chance its bearer has to defeat an enemy outright (the Pale Monarch's side).</summary>
[Record("effect.defeat-chance-times", 1)]
[Kind("Chances to defeat outright")]
[Help("Every chance its bearer has to defeat an enemy outright is so many times as high.")]
public sealed record DefeatChanceTimes : Effect
{
    [Field(1)] [Help("How many times as high (2: doubled).")] [Limits(0, 1000)] public double Times { get; init; } = 1;
}

/// <summary><c>incoming-defeat-chance-times</c>: every chance to defeat its bearer outright (Requiem Mark).</summary>
[Record("effect.incoming-defeat-chance-times", 1)]
[Kind("Chances to be defeated outright")]
[Help("Every chance to defeat its bearer outright is so many times as high.")]
public sealed record IncomingDefeatChanceTimes : Effect
{
    [Field(1)] [Help("How many times as high (3: tripled).")] [Limits(0, 1000)] public double Times { get; init; } = 1;
}

/// <summary><c>defeat-immune</c>: nothing defeats its bearer outright (Death Ward); damage still does.</summary>
[Record("effect.defeat-immune", 1)]
[Kind("Can't be defeated outright")]
[Help("Nothing defeats its bearer outright. Damage still can.")]
public sealed record DefeatImmune : Effect;

/// <summary><c>status-full-at</c>: a status turns into the next one with fewer stacks on its bearer (the Ice Elemental: Frozen at 2 stacks of Chilled).</summary>
[Record("effect.status-full-at", 1)]
[Kind("A status turns sooner")]
[Help("A status that turns into another at its last stack does so with fewer stacks on its bearer.")]
public sealed record StatusFullAt : Effect
{
    [Field(1)] [Help("The status, by id (chilled).")] [References(typeof(BattleStatus))] public string Status { get; init; } = "";
    [Field(2)] [Help("The stacks at which it turns.")] [Limits(1, 100)] public int Stacks { get; init; } = 1;
}

/// <summary><c>damage-immune</c>: its bearer takes no damage at all (Ice Block, Cryostasis).</summary>
[Record("effect.damage-immune", 1)]
[Kind("Takes no damage")]
[Help("Its bearer takes no damage, whatever it comes from.")]
public sealed record DamageImmune : Effect;

/// <summary><c>debuffs-wait</c>: its bearer's harmful effects don't count its turns (Ice Block).</summary>
[Record("effect.debuffs-wait", 1)]
[Kind("Debuffs wait")]
[Help("The turns of its bearer's harmful effects aren't counted meanwhile.")]
public sealed record DebuffsWait : Effect;
