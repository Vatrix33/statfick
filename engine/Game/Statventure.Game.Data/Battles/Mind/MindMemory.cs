using Statventure.Game.Data.Actors;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>One thing a fighter did, as it remembers it.</summary>
/// <param name="Key">What it was (<see cref="Choice.Key"/>).</param>
/// <param name="Turn">The number of its own turn then.</param>
/// <param name="Phase">The phase it was in (a boss's, GM9; 0 for all others).</param>
/// <param name="Damage">The HP its enemies lost by it.</param>
[NotAPackKind]
[Record("battle.memory.deed", 1)]
public sealed record Deed([property: Field(1)] string Key, [property: Field(2)] ChoiceKind Kind, [property: Field(3)] int Turn, [property: Field(4)] int Phase,
    [property: Field(5)] string? Target, [property: Field(6)] double Damage);

/// <summary>
/// What a fighter no player leads remembers of its own actions in a battle (GM5 step A10; the old <c>combat-ai.js</c>'s
/// <c>memory</c>): whom it is after, what it is preparing, its last sixteen actions. Never changed, always replaced, so a
/// copy of the battle has its own; a part of a saved battle (A11).
/// </summary>
[NotAPackKind]
[Record("battle.memory", 1)]
public sealed record MindMemory
{
    /// <summary>How many actions it remembers.</summary>
    public const int Remembered = 16;

    public static MindMemory None { get; } = new();

    /// <summary>The id of the last enemy it turned against, or none.</summary>
    [Field(1)] public string? Focus { get; init; }

    /// <summary>The key of the action it has prepared for (a charge's blow), or none.</summary>
    [Field(2)] public string? Plan { get; init; }

    /// <summary>Its last actions, the latest last.</summary>
    [Field(3)] public IReadOnlyList<Deed> History { get; init; } = [];

    /// <summary>The memory after one more action.</summary>
    public MindMemory Remember(Choice choice, int turn, int phase, double damage)
    {
        var tactics = choice.Tactics;
        return new()
        {
            History = [.. History.Append(new(choice.Key, choice.Kind, turn, phase, choice.Target, Math.Max(0, JsNumbers.OrZero(damage)))).TakeLast(Remembered)],
            Focus = tactics.AtEnemy ? choice.Target : Focus,
            // A plan is done with once it is carried out, or by any spell, except the plan to strike.
            Plan = tactics.Prepares ?? (choice.Key == Plan || choice.Kind == ChoiceKind.Spell && Plan != Choice.AttackKey ? null : Plan),
        };
    }
}
