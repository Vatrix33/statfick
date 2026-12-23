namespace Statventure.Game.Data.Battles;

/// <summary>What an effect leaves behind as it ends (Elixir of Ascendance's toll): it can't be refused.</summary>
public sealed record Aftermath(BattleEffect Effect, int Turns)
{
    /// <summary>What the player sees it called; none: the toll of what it follows.</summary>
    public string? Name { get; init; }
}

/// <summary>
/// An effect that lasts on a fighter (the old <c>actor.effects</c>' entries; Docs/Game/Survey/combat-rules-a.md, 6). Time is
/// counted in its bearer's own turns.
/// </summary>
/// <param name="Key">Where it comes from, not shown: the same source's same effect again replaces it.</param>
/// <param name="Name">What the player sees it called.</param>
/// <param name="Effect">What it does.</param>
public sealed record TimedEffect(string Key, string Name, BattleEffect Effect)
{
    /// <summary>The number of its bearer's own turn at whose start it ends; none: no turn ends it.</summary>
    public int? Ends { get; init; }

    /// <summary>The number of its bearer's own turn from which it acts (a <see cref="BattleEffect.Burn"/> that smoulders first).</summary>
    public int Begins { get; init; }

    /// <summary>The id of the fighter who caused it, if one did.</summary>
    public string? By { get; init; }

    /// <summary>
    /// It ends as this fighter's next turn begins (a Smoke Trap's cover, by its owner's id); when that one has fallen, as its
    /// bearer's does.
    /// </summary>
    public string? UntilTurnOf { get; init; }

    /// <summary>No immunity keeps it off.</summary>
    public bool Unpreventable { get; init; }

    /// <summary>No cure takes it away.</summary>
    public bool Incurable { get; init; }

    /// <summary>What follows as it ends, on a bearer who still stands.</summary>
    public IReadOnlyList<Aftermath> Aftermath { get; init; } = [];

    /// <summary>Whether a cure can take it away.</summary>
    public bool Curable => Effect.Harmful && !Incurable;
}
