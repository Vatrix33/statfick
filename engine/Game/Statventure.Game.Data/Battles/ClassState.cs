using Statventure.Game.Data.Classes;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>What a skill has done in this battle (the old <c>activeSkills</c>' entry).</summary>
/// <param name="Running">Whether it runs now.</param>
/// <param name="Ends">The number of its user's own turn at whose start it ends; none: no turn ends it.</param>
/// <param name="AttacksLeft">For how many more attacks it runs; none: attacks don't end it.</param>
/// <param name="Uses">How often it was used, a failed throw of its die not counted.</param>
/// <param name="UsedInTurn">The number of its user's own turn it was last tried in, 0: never.</param>
[NotAPackKind]
[Record("battle.class-state.skill", 1)]
public sealed record SkillState([property: Field(1)] bool Running = false, [property: Field(2)] int? Ends = null, [property: Field(3)] int? AttacksLeft = null,
    [property: Field(4)] int Uses = 0, [property: Field(5)] int UsedInTurn = 0);

/// <summary>
/// What a fighter's classes give and what the battle has made of it (GM5 step A8), for one battle: a value, so a copy of the fighter
/// needs nothing more (GM5-P6). What stays after a battle GM8 takes from here: <see cref="BloodSupplies"/> and <see cref="Resting"/>.
/// </summary>
[NotAPackKind]
[Record("battle.class-state", 1)]
public sealed record ClassState
{
    public static ClassState None { get; } = new();

    /// <summary>The state a battle starts with: nothing used, the Blood Supplies as they were.</summary>
    public static ClassState Of(ClassKit kit) => ReferenceEquals(kit, ClassKit.None) ? None : new() { Kit = kit, BloodSupplies = Math.Max(0, kit.BloodSupplies), Resting = [.. kit.Resting.Order(StringComparer.Ordinal)] };

    /// <summary>What the classes give. Not in a saved battle's record: the sheet's classes are asked again (<see cref="BattleRules.Classes"/>).</summary>
    public ClassKit Kit { get; init; } = ClassKit.None;

    /// <summary>The skills used in this battle, by id.</summary>
    [Field(1)] public IReadOnlyDictionary<string, SkillState> Skills { get; init; } = new Dictionary<string, SkillState>();

    /// <summary>The Ki left (<see cref="Battle.KiMaximumOf"/> is the most).</summary>
    [Field(2)] public double Ki { get; init; }

    /// <summary>The Blood Supplies left.</summary>
    [Field(3)] public int BloodSupplies { get; init; }

    /// <summary>The ids of the skills and passives that rest: those that did as it began, and those with a rest of days it has used.</summary>
    [Field(4)] public IReadOnlyList<string> Resting { get; init; } = [];

    /// <summary>The ids of those it has attacked in its last turn, and in the one that is on.</summary>
    [Field(5)] public IReadOnlyList<string> StruckLastTurn { get; init; } = [];

    /// <inheritdoc cref="StruckLastTurn"/>
    [Field(6)] public IReadOnlyList<string> StruckThisTurn { get; init; } = [];

    /// <summary>The number of its own turn its blow last echoed in; not set: never. The same of a riposte and of Action Points given back for a miss.</summary>
    [Field(7)] public int? EchoTurn { get; init; }

    /// <inheritdoc cref="EchoTurn"/>
    [Field(8)] public int? RiposteTurn { get; init; }

    /// <inheritdoc cref="EchoTurn"/>
    [Field(9)] public int? RefundTurn { get; init; }

    /// <summary>What a skill has done, by its id; nothing for one not used.</summary>
    public SkillState Of(string skill) => Skills.GetValueOrDefault(skill) ?? Unused;

    static SkillState Unused { get; } = new();

    internal ClassState With(string skill, SkillState state) => this with { Skills = new Dictionary<string, SkillState>(Skills) { [skill] = state } };

    /// <summary>With a skill or passive that rests from now on.</summary>
    internal ClassState Rest(string id) => Resting.Contains(id) ? this : this with { Resting = [.. Resting, id] };

    /// <summary>With one that rests no more.</summary>
    internal ClassState Wake(string id) => this with { Resting = [.. Resting.Where(other => other != id)] };

    /// <summary>With a skill as if it had never been used.</summary>
    internal ClassState Refresh(string id) => Wake(id) with { Skills = new Dictionary<string, SkillState>(Skills.Where(used => used.Key != id)) };

    /// <summary>With somebody it has attacked in the turn that is on.</summary>
    internal ClassState Strike(string fighter) => StruckThisTurn.Contains(fighter) ? this : this with { StruckThisTurn = [.. StruckThisTurn, fighter] };

    /// <summary>The skills that run, in the kit's order.</summary>
    internal IEnumerable<ClassSkill> Running => Skills.Count == 0 ? [] : Kit.Skills.Where(skill => Of(skill.Id).Running);
}
