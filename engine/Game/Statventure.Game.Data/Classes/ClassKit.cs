using System.Collections.Immutable;

namespace Statventure.Game.Data.Classes;

/// <summary>
/// What a character's classes give for a battle (GM5 step A8): their levels, the passives and skills of the ranks reached, with every
/// improvement of them already in the numbers, and what the battle draws on. Not a record: GM8 makes it of the class files and
/// the sheet (<see cref="Battles.BattleRules.Classes"/>), and takes back what a battle used up (<see cref="Battles.Fighter"/>).
/// </summary>
public sealed record ClassKit
{
    public static ClassKit None { get; } = new();

    /// <summary>The classes and their levels, by the class's id; a level of 0 is no class.</summary>
    public IReadOnlyDictionary<string, int> Levels { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>The passives, in their classes' order.</summary>
    public IReadOnlyList<ClassPassive> Passives { get; init; } = [];

    /// <summary>The skills, each id once.</summary>
    public IReadOnlyList<ClassSkill> Skills { get; init; } = [];

    /// <summary>The Blood Supplies carried (the Vampire's; what is left after a battle is <see cref="Battles.Fighter.BloodSupplies"/>).</summary>
    public int BloodSupplies { get; init; }

    /// <summary>The ids of the skills, and of the passives with something daily, that rest today.</summary>
    public IReadOnlySet<string> Resting { get; init; } = ImmutableHashSet<string>.Empty;

    /// <summary>Whether it has a class, by the class's id.</summary>
    public bool Has(string classId) => Levels.GetValueOrDefault(classId) > 0;

    /// <summary>The skill with this id, or none.</summary>
    public ClassSkill? Skill(string id) => Skills.FirstOrDefault(skill => skill.Id == id);
}
