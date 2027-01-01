using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>What an effect leaves behind as it ends (Elixir of Ascendance's toll): it can't be refused.</summary>
[NotAPackKind]
[Record("battle.aftermath", 1)]
public sealed record Aftermath([property: Field(1)] BattleEffect Effect, [property: Field(2)] int Turns)
{
    /// <summary>What the player sees it called; none: the toll of what it follows.</summary>
    [Field(3)] public string? Name { get; init; }
}

/// <summary>
/// An effect that lasts on a fighter (the old <c>actor.effects</c>' entries; Docs/Game/Survey/combat-rules-a.md, 6). Time is
/// counted in its bearer's own turns.
/// </summary>
/// <param name="Key">Where it comes from, not shown: the same source's same effect again replaces it.</param>
/// <param name="Name">What the player sees it called.</param>
/// <param name="Effect">What it does.</param>
[NotAPackKind]
[Record("battle.timed-effect", 1)]
public sealed record TimedEffect([property: Field(1)] string Key, [property: Field(2)] string Name, [property: Field(3)] BattleEffect Effect)
{
    /// <summary>The number of its bearer's own turn at whose start it ends; none: no turn ends it.</summary>
    [Field(4)] public int? Ends { get; init; }

    /// <summary>The number of its bearer's own turn from which it acts (a <see cref="BattleEffect.Burn"/> that smoulders first).</summary>
    [Field(5)] public int Begins { get; init; }

    /// <summary>The id of the fighter who caused it, if one did.</summary>
    [Field(6)] public string? By { get; init; }

    /// <summary>
    /// It ends as this fighter's next turn begins (a Smoke Trap's cover, by its owner's id); when that one has fallen, as its
    /// bearer's does.
    /// </summary>
    [Field(7)] public string? UntilTurnOf { get; init; }

    /// <summary>No immunity keeps it off.</summary>
    [Field(8)] public bool Unpreventable { get; init; }

    /// <summary>No cure takes it away.</summary>
    [Field(9)] public bool Incurable { get; init; }

    /// <summary>What follows as it ends, on a bearer who still stands.</summary>
    [Field(10)] public IReadOnlyList<Aftermath> Aftermath { get; init; } = [];

    /// <summary>
    /// It goes with a barrier, a hold or a status (<see cref="Battle.TieOf"/>): as that is used up or its time is over, this is over too, however many turns it would have. None: it stands by itself.
    /// </summary>
    [Field(11)] public string? With { get; init; }

    /// <summary>Whether a cure can take it away: not what goes with something else, which alone can be cured.</summary>
    public bool Curable => Effect.Harmful && !Incurable && With is null;
}
