using Statventure.Game.Data.Battles;

namespace Statventure.Tools.BattleStudy;

/// <summary>
/// What a caster of the study casts: <b>made up until GM7</b>, whose spells take its place. A bolt of the approved curve
/// (Docs/Port-Tasks/12_Spell_Rework/Spell-Augmentation.md, 8) that always hits and is never critical, with the statuses it brings.
/// </summary>
/// <param name="Element">Its element; <see cref="Plain"/>: none, so nothing resists it and it reacts with nothing.</param>
/// <param name="Statuses">What it puts on whom it hits, or helps.</param>
sealed record Spell(string Element, params IReadOnlyList<StatusChance> Statuses)
{
    public const string Plain = "none";

    /// <summary>Its Action Points.</summary>
    public const double Cost = 3;

    /// <summary>It strikes all enemies, with three quarters of the power (SP18).</summary>
    public bool AtAll { get; init; }

    /// <summary>It heals the most wounded of the side as soon as one has less than <see cref="Wounded"/> of its HP; else it is a bolt that brings nothing.</summary>
    public bool Heals { get; init; }

    const double Wounded = 0.7;

    // From which level on, its Mana, base power, and what Intelligence and Wisdom add: the reference spell of each tier.
    static readonly (int From, double Mana, double Power, double Intelligence, double Wisdom)[] Curve =
    [
        (1, 12, 6, 0.35, 0.10), (10, 22, 9, 0.54, 0.16), (20, 35, 13, 0.77, 0.22), (30, 50, 16, 0.94, 0.27), (40, 75, 21, 1.22, 0.35),
        (50, 100, 25, 1.47, 0.42), (60, 140, 31, 1.82, 0.52), (70, 180, 36, 2.10, 0.60), (80, 250, 45, 2.62, 0.75), (90, 350, 69, 4.02, 1.15),
    ];

    static readonly Cause Cause = new(CauseKind.Item, "spell", "Spell");

    /// <summary>
    /// The one whose turn it is casts the best tier it has the level and the Mana for; false, and nothing has happened, if it has none or too few
    /// Action Points. A bolt goes at the enemy with the fewest HP: at one that bears <paramref name="wanted"/>, or if <paramref name="spreads"/> at one that doesn't.
    /// </summary>
    public bool Cast(Battle battle, string? wanted, bool spreads, Func<double> random, List<BattleEvent> happened)
    {
        if (battle.Current is not { } caster || battle.ActionPoints < Cost)
            return false;
        var share = 1 - battle.Total<BattleEffect.SpellCostPercent>(caster, effect => effect.Amount) / 100;
        double ManaOf(double mana) => Math.Ceiling(mana * share);
        if (Curve.LastOrDefault(tier => tier.From <= caster.Sheet.Level && ManaOf(tier.Mana) <= caster.Sheet.Mana) is not { From: > 0 } best)
            return false;
        var power = Math.Floor((best.Power + best.Intelligence * caster.Sheet.Attributes["intelligence"] + best.Wisdom * caster.Sheet.Attributes["wisdom"]) * (AtAll ? 0.75 : 1));
        battle.Pay(Cost, null, "Cast");
        caster.Sheet = caster.Sheet with { Mana = caster.Sheet.Mana - (int)ManaOf(best.Mana) };
        double Whole(Fighter fighter) => fighter.Sheet.Hp / fighter.MaxHp!.Value;
        if (Heals && battle.Fighters.Where(fighter => fighter.Alive && fighter.Side == caster.Side).MinBy(Whole) is { } hurt && Whole(hurt) < Wounded)
        {
            happened.AddRange(battle.Happened(() => battle.HelpWith(Element, power, caster, hurt, new(Statuses), Cause)));
            return true;
        }
        var foes = battle.FoesOf(caster).OrderBy(foe => foe.Sheet.Hp).ToList();
        bool Fits(Fighter foe) => wanted is null || foe.Effects.Any(timed => timed.Effect is BattleEffect.Status status && IsOf(battle.Rules.Elements, status.Id, wanted)) != spreads;
        IEnumerable<Fighter> targets = AtAll ? foes : [foes.FirstOrDefault(Fits) ?? foes[0]];
        // A Mana Storm lets some fail.
        targets = [.. targets.Where(target => battle.Total<BattleEffect.SpellsMissPercent>(target, effect => effect.Amount) is var miss && (miss <= 0 || random() * 100 >= miss))];
        if (targets.Any())
            happened.AddRange(battle.Happened(() => battle.StrikeWith(new(power, [Element], HitKind.Spell, caster, Cause), [.. targets], new(Heals ? [] : Statuses))));
        return true;
    }

    // Frozen is a Chill too: what reacts with the one does with the other.
    static bool IsOf(BattleElements elements, string status, string wanted) => status == wanted || elements.Statuses.GetValueOrDefault(wanted)?.Becomes == status;
}
