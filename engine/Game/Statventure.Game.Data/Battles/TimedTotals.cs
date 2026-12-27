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

    /// <summary>Percent for every healing received (<c>healing-received-percent</c>), less what the worst poison takes off it.</summary>
    public double HealingPercent { get; init; }

    /// <summary>Percent for the battle's fixed maximum of HP (<c>max-hp-percent</c> put on somebody for a while).</summary>
    public double MaxHpPercent { get; init; }

    /// <summary>The stance: the first one found, as the old game looks for it.</summary>
    public Stance Stance { get; init; }

    /// <summary>These and <paramref name="other"/>'s together, in the stance these have.</summary>
    public TimedTotals And(TimedTotals other)
    {
        static AttributeValues Sum(AttributeValues one, AttributeValues two) => AttributeValues.Of(key => one[key] + two[key]);
        static DefenseValues Both(DefenseValues one, DefenseValues two) => new(one.Armor + two.Armor, one.Evasion + two.Evasion);
        return this with
        {
            StatPercent = Sum(StatPercent, other.StatPercent),
            SpeedPercentRaised = SpeedPercentRaised + other.SpeedPercentRaised,
            StatPermanentPercent = Sum(StatPermanentPercent, other.StatPermanentPercent),
            DefensePercent = Both(DefensePercent, other.DefensePercent),
            DefenseFlat = Both(DefenseFlat, other.DefenseFlat),
            DefensePermanentPercent = Both(DefensePermanentPercent, other.DefensePermanentPercent),
            Accuracy = Accuracy + other.Accuracy,
            ActionPoints = ActionPoints + other.ActionPoints,
            HealingPercent = HealingPercent + other.HealingPercent,
            MaxHpPercent = MaxHpPercent + other.MaxHpPercent,
        };
    }

    /// <summary>What <paramref name="effects"/> add up to. A target nobody knows counts for nothing.</summary>
    public static TimedTotals Of(IEnumerable<TimedEffect> effects)
    {
        var (totals, penalty) = (None, 0.0);
        foreach (var effect in effects.SelectMany(timed => timed.Effect.Of<BattleEffect>()))
        {
            if (effect is BattleEffect.Poison poison)
                penalty = Math.Max(penalty, poison.HealingPenalty);
            totals = effect switch
            {
                BattleEffect.AttributePercent { Attribute: null, Amount: var amount } => totals with
                {
                    StatPercent = AttributeKeys.All.Aggregate(totals.StatPercent, (sum, key) => sum.With(key, sum[key] + amount)),
                    SpeedPercentRaised = totals.SpeedPercentRaised + Math.Max(0, amount),
                },
                BattleEffect.AttributePercent { Attribute: { } key, Amount: var amount } when AttributeValues.Has(key) => totals with
                {
                    StatPercent = totals.StatPercent.With(key, totals.StatPercent[key] + amount),
                    SpeedPercentRaised = totals.SpeedPercentRaised + (key == AttributeKeys.Speed ? Math.Max(0, amount) : 0),
                },
                BattleEffect.PermanentAttributePercent { Attribute: var key, Amount: var amount } when AttributeValues.Has(key) =>
                    totals with { StatPermanentPercent = totals.StatPermanentPercent.With(key, totals.StatPermanentPercent[key] + amount) },
                BattleEffect.DefensePercent { Defense: var key, Amount: var amount } when DefenseValues.Has(key) =>
                    totals with { DefensePercent = totals.DefensePercent.With(key, totals.DefensePercent[key] + amount) },
                BattleEffect.PermanentDefensePercent { Defense: var key, Amount: var amount } when DefenseValues.Has(key) =>
                    totals with { DefensePermanentPercent = totals.DefensePermanentPercent.With(key, totals.DefensePermanentPercent[key] + amount) },
                BattleEffect.DefenseFlat { Defense: var key, Amount: var amount } when DefenseValues.Has(key) =>
                    totals with { DefenseFlat = totals.DefenseFlat.With(key, totals.DefenseFlat[key] + amount) },
                BattleEffect.AccuracyFlat { Amount: var amount } => totals with { Accuracy = totals.Accuracy + amount },
                BattleEffect.TurnActionPoints { Amount: var amount } => totals with { ActionPoints = totals.ActionPoints + amount },
                BattleEffect.HealingPercent { Amount: var amount } => totals with { HealingPercent = totals.HealingPercent + amount },
                BattleEffect.Held { Effect: MaxHpPercent { Amount: var amount } } => totals with { MaxHpPercent = totals.MaxHpPercent + amount },
                BattleEffect.Stanced { Stance: var stance } when totals.Stance == Stance.None => totals with { Stance = stance },
                _ => totals,
            };
        }
        return penalty > 0 ? totals with { HealingPercent = totals.HealingPercent - penalty } : totals;
    }
}
