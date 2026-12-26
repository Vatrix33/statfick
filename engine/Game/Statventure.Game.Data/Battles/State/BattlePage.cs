using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>What a line of the log is about, which is its colour (<c>game.css</c>, <c>.log-hit</c> …).</summary>
public enum LineKind
{
    Note,
    Turn,
    Hit,
    Heal,
    Spell,
    Miss,
    Fall,
    Result,
}

/// <summary>A line of the battle's log as it was told.</summary>
[NotAPackKind]
[Record("battle.log-line", 1)]
public sealed record LogLine([property: Field(1)] LineKind Kind, [property: Field(2)] string Text);

/// <summary>
/// What the battle's page shows that the rules don't know (<c>battle.page</c>; GM5 step A11): a part of a saved battle, so the page
/// is the same when it is opened again.
/// </summary>
[NotAPackKind]
[Help("What the battle's page shows beside the fighters.")]
[Record("battle.page", 1)]
public sealed record BattlePage
{
    /// <summary>The most lines the page's log holds, as the old one: the last ones.</summary>
    public const int MostLines = 200;

    /// <summary>The most of them a save holds: the last ones (GM5-147).</summary>
    public const int MostSavedLines = 20;

    public static BattlePage Empty { get; } = new();

    /// <summary>The id of the target the player has chosen; none: the first enemy that stands.</summary>
    [Field(1)] [Help("The id of the target chosen (none: the first enemy that stands).")]
    public string? Target { get; init; }

    /// <summary>The chance in percent of the last try to escape, which the result names; none: nobody tried.</summary>
    [Field(2)] [Help("The chance of the last try to escape, in percent (none: nobody tried).")]
    public double? EscapeChance { get; init; }

    /// <summary>The log's last lines, the latest last, those the page hasn't shown yet too.</summary>
    [Field(3)] [Help("The log's last lines, the latest last.")]
    public IReadOnlyList<LogLine> Log { get; init; } = [];

    /// <summary>Whose turn the battle ended in, which the turn order still shows; none: it goes on, and the rules know whose turn it is.</summary>
    [Field(4)] [Help("The id of the one in whose turn the battle ended (none: it goes on).")]
    public string? EndedIn { get; init; }
}
