using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// What a fighter's timed effects (a potion's, a poison's, a curse's …) add up to for its numbers, as
/// <see cref="RaceTotals"/> does for its race: each a sum over the effects on it (Docs/Game/Survey/combat-rules-a.md, 2).
/// </summary>
public sealed record TimedTotals
{
    public static TimedTotals None { get; } = new();

    /// <summary>Percent for each attribute (the old <c>stat-percent</c> and <c>all-stats-percent</c>), after the permanent percentages.</summary>
    public AttributeValues StatPercent { get; init; } = AttributeValues.Zero;

    /// <summary>
    /// Speed's percentages above 0 alone: what counts for one whose Speed can't be lowered (Peace and Balance,
    /// <see cref="TurnAndSpeedLock"/>).
    /// </summary>
    public double SpeedPercentRaised { get; init; }

    /// <summary>Percent for each attribute, added to the permanent ones (<c>stat-permanent-percent</c>).</summary>
    public AttributeValues StatPermanentPercent { get; init; } = AttributeValues.Zero;

    /// <summary>Percent for Armor and Evasion (<c>defense-percent</c>), after the permanent percentages.</summary>
    public DefenseValues DefensePercent { get; init; } = DefenseValues.Zero;

    /// <summary>Armor and Evasion added last, after the stance (<c>defense-flat</c>).</summary>
    public DefenseValues DefenseFlat { get; init; } = DefenseValues.Zero;

    /// <summary>Percent for Armor and Evasion, added to the permanent ones (<c>defense-permanent-percent</c>).</summary>
    public DefenseValues DefensePermanentPercent { get; init; } = DefenseValues.Zero;

    /// <summary>Accuracy added (<c>weapon-hit-flat</c>).</summary>
    public double Accuracy { get; init; }

    /// <summary>Action Points more (or fewer) at each turn's start (<c>turn-start-ap</c>).</summary>
    public double ActionPoints { get; init; }
}
