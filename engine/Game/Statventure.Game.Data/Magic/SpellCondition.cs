using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Races;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// When a part of a spell counts (record <c>spell.condition</c>; GM7 step A3): everything it names must hold, and what it doesn't
/// name doesn't matter. It is asked of the one the part is for, one by one, as they were before the spell, and inside a part that waits
/// for a moment as they are at that moment; a part that goes by the hit (<see cref="SpellPart.Drain"/>) asks the one struck. "Otherwise"
/// is a second part with the opposite condition.
/// <para>
/// Three things only come of the spell itself, <see cref="Defeated"/>, <see cref="Resisted"/> and <see cref="Resting"/>: they ask the one the spell struck as it
/// is now, after the parts before, whoever the part is for (an Action Point for the caster, a creature called). One who is among those struck is asked
/// for itself; for anybody else it is enough if one of them was defeated, resisted or couldn't be held again.
/// </para>
/// </summary>
[Record("spell.condition", 1)]
[Help("When a part of a spell counts: everything set here must hold for the one it is for, as it was before the spell; inside a part that waits for a moment, as it is at that moment. Only defeated, resisted and resting ask what the spell has just done.")]
public sealed record SpellCondition
{
    [Field(1)] [Help("Has this status (not set: whatever it has).")] [References(typeof(BattleStatus))] public string? Status { get; init; }
    [Field(2)] [Help("Doesn't have this status (not set: whatever it has).")] [References(typeof(BattleStatus))] public string? Without { get; init; }
    [Field(3)] [Help("Its HP are below this share of the maximum (not set: whatever they are).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? HpBelowPercent { get; init; }
    [Field(4)] [Help("Is of one of these races, by id (not set: whoever it is).")] [References(typeof(Race))] public IReadOnlyList<string>? Races { get; init; }
    [Field(5)] [Help("Has no buff.")] public bool? NoBuff { get; init; }
    [Field(6)] [Help("The spell has just defeated the one it struck, whoever this part is for (the caster gains something for it). A part before it must be able to defeat.")] public bool? Defeated { get; init; }
    [Field(7)] [Help("The one the spell struck is a boss that has just resisted the last part before this one that says how likely a boss does (bossResistsPercent).")] public bool? Resisted { get; init; }
    [Field(8)] [Help("The attack is of one of these kinds (not set: whatever it is). Only in a part that waits for one: a trigger at struck, missed or hits, or a weapon charge.")]
    [Choices("melee", "ranged", "spell")]
    public IReadOnlyList<string>? AttackKinds { get; init; }

    [Field(9)] [Help("The one the spell struck could not be held once more: the last hold before this part that can't be put on the same one again for some turns (restTurns) found it still so.")] public bool? Resting { get; init; }

    /// <summary>It asks something.</summary>
    [Check]
    static void Usable(SpellCondition condition, CheckContext check)
    {
        if (condition is { Status: null, Without: null, HpBelowPercent: null, Races: null or { Count: 0 }, NoBuff: not true, Defeated: not true, Resisted: not true, Resting: not true, AttackKinds: null or { Count: 0 } })
            check.Report("the condition asks nothing: set something, or leave it out");
    }
}

/// <summary>
/// More of what a part does (record <c>spell.more</c>; GM7 step A3): a percentage added once, for each one of something, or if a
/// condition holds. All of a part's are added up.
/// </summary>
[Record("spell.more", 1)]
[Help("A percentage added to what a part of a spell does: always, for each one of something, or only if a condition holds.")]
public sealed record SpellMore
{
    /// <summary>Casts of this very spell by the same caster, one after another, before this one.</summary>
    public const string CastsInARow = "casts-in-a-row";
    /// <summary>Stacks of <see cref="Status"/> on the target.</summary>
    public const string Stacks = "stacks";
    /// <summary>The target's Armor.</summary>
    public const string TargetArmor = "target-armor";
    /// <summary>The caster's Speed over the target's.</summary>
    public const string SpeedAhead = "speed-ahead";
    /// <summary>Spells of the spell's element the caster has cast in this battle before this one.</summary>
    public const string ElementCasts = "element-casts";
    /// <summary>Enemies defeated in this battle.</summary>
    public const string EnemiesDefeated = "enemies-defeated";
    /// <summary>The share of its maximum HP the caster is missing, in percent.</summary>
    public const string HpMissing = "hp-missing";

    [Field(1)] [Help("The percentage added.")] [Unit("%")] public double Percent { get; init; }
    [Field(2)] [Help("Only if this holds (not set: always).")] public SpellCondition? When { get; init; }
    [Field(3)] [Help("Added for each of these (not set: once): casts of this spell in a row before this one (casts-in-a-row), stacks of a status on the target (stacks), points of the target's Armor (target-armor), points of Speed the caster has more than the target (speed-ahead), spells of this element the caster has cast this battle (element-casts), enemies defeated this battle (enemies-defeated), percent of its maximum HP the caster is missing (hp-missing).")]
    [Choices(CastsInARow, Stacks, TargetArmor, SpeedAhead, ElementCasts, EnemiesDefeated, HpMissing)]
    public string? Per { get; init; }
    [Field(4)] [Help("For stacks: the status, by id.")] [References(typeof(BattleStatus))] public string? Status { get; init; }
    [Field(5)] [Help("How many of them it is added for (2: once for every two; not set: for each one).")] [Limits(1, 1000)] public int? Every { get; init; }
    [Field(6)] [Help("The most it comes to (not set: no limit).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Most { get; init; }

    /// <summary>A percentage, a status where stacks are counted and only there, and a step and a limit only where something is counted.</summary>
    [Check]
    static void Usable(SpellMore more, CheckContext check)
    {
        void At(string field, string message) => check.Report(RecordPath.Root.Field(field), message);
        if (!(double.IsFinite(more.Percent) && more.Percent != 0))
            At("percent", "it adds nothing: give it a percentage");
        if (more.Per == Stacks != more.Status is not null)
            At("status", more.Per == Stacks ? "stacks of which status? Name it" : $"a status is only counted by its stacks: per \"{Stacks}\"");
        if (more.Per is null && more.Every is not null)
            At("every", "it is added once: say what is counted (per)");
        if (more.Per is null && more.Most is not null)
            At("most", "it is added once: say what is counted (per)");
    }
}
