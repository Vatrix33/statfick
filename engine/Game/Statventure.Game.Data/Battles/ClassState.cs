using System.Collections.Immutable;
using Statventure.Game.Data.Classes;

namespace Statventure.Game.Data.Battles;

/// <summary>What a skill has done in this battle (the old <c>activeSkills</c>' entry).</summary>
/// <param name="Running">Whether it runs now.</param>
/// <param name="Ends">The number of its user's own turn at whose start it ends; none: no turn ends it.</param>
/// <param name="AttacksLeft">For how many more attacks it runs; none: attacks don't end it.</param>
/// <param name="Uses">How often it was used, a failed throw of its die not counted.</param>
/// <param name="UsedInTurn">The number of its user's own turn it was last tried in, 0: never.</param>
public sealed record SkillState(bool Running = false, int? Ends = null, int? AttacksLeft = null, int Uses = 0, int UsedInTurn = 0);

/// <summary>
/// What a fighter's classes give and what the battle has made of it (GM5 step A8), for one battle: a value, so a copy of the fighter
/// needs nothing more (GM5-P6). What stays after a battle GM8 takes from here: <see cref="BloodSupplies"/> and <see cref="Resting"/>.
/// </summary>
public sealed record ClassState
{
    public static ClassState None { get; } = new();

    /// <summary>The state a battle starts with: nothing used, the Blood Supplies as they were.</summary>
    public static ClassState Of(ClassKit kit) => ReferenceEquals(kit, ClassKit.None) ? None : new() { Kit = kit, BloodSupplies = Math.Max(0, kit.BloodSupplies), Resting = [.. kit.Resting] };

    public ClassKit Kit { get; init; } = ClassKit.None;

    /// <summary>The skills used in this battle, by id.</summary>
    public ImmutableDictionary<string, SkillState> Skills { get; init; } = ImmutableDictionary<string, SkillState>.Empty;

    /// <summary>The Ki left (<see cref="Battle.KiMaximumOf"/> is the most).</summary>
    public double Ki { get; init; }

    /// <summary>The Blood Supplies left.</summary>
    public int BloodSupplies { get; init; }

    /// <summary>The ids of the skills and passives that rest: those that did as it began, and those with a rest of days it has used.</summary>
    public ImmutableHashSet<string> Resting { get; init; } = [];

    /// <summary>The ids of those it has attacked in its last turn, and in the one that is on.</summary>
    public ImmutableHashSet<string> StruckLastTurn { get; init; } = [];

    /// <inheritdoc cref="StruckLastTurn"/>
    public ImmutableHashSet<string> StruckThisTurn { get; init; } = [];

    /// <summary>Whether it has done anything yet in its turn.</summary>
    public bool Acted { get; init; }

    /// <summary>The number of its own turn its blow last echoed in; not set: never. The same of a riposte and of Action Points given back for a miss.</summary>
    public int? EchoTurn { get; init; }

    /// <inheritdoc cref="EchoTurn"/>
    public int? RiposteTurn { get; init; }

    /// <inheritdoc cref="EchoTurn"/>
    public int? RefundTurn { get; init; }

    /// <summary>What a skill has done, by its id; nothing for one not used.</summary>
    public SkillState Of(string skill) => Skills.GetValueOrDefault(skill) ?? Unused;

    static SkillState Unused { get; } = new();

    internal ClassState With(string skill, SkillState state) => this with { Skills = Skills.SetItem(skill, state) };

    /// <summary>The skills that run, in the kit's order.</summary>
    internal IEnumerable<ClassSkill> Running => Skills.IsEmpty ? [] : Kit.Skills.Where(skill => Of(skill.Id).Running);
}
