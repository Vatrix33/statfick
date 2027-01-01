namespace Statventure.Game.Data.Magic;

/// <summary>
/// A spell's numbers for one who casts it (GM7 step A7, GM7-P5; Docs/Game/Magic.md, "One function for a spell's numbers"; the old
/// calculateSpellValue, calculateSpellManaCost and calculateSpellActionPoints, app.js 2309–2417, with what cast added, combat.js 4283–4293). The
/// one place that works them out: what the texts show (<see cref="SpellText"/>), what the picker greys out and what a cast pays and does are
/// these.
/// </summary>
public sealed record SpellNumbers
{
    /// <summary>
    /// The spell as this caster casts it: its Mana and Action Points as the caster pays them, each part's chance, turns, share and amount with the
    /// ranks bought for it (<see cref="SpellRanks"/>).
    /// </summary>
    public required Spell Spell { get; init; }

    /// <summary>[X]: a whole number, 0 for a spell without a power.</summary>
    public double Power { get; init; }

    /// <summary>The Mana it costs.</summary>
    public int Mana => Spell.Mana;

    /// <summary>The Action Points it costs.</summary>
    public int ActionPoints => Spell.ActionPoints;

    /// <summary>
    /// The points of resistance the damage a charged weapon adds passes by for the ranks bought (A10's to ask): a charge has no field for them. A
    /// hit's own are in its part.
    /// </summary>
    public double ChargePenetration { get; init; }

    /// <summary>What the ranks bought add to a summon's maximum HP, in percent.</summary>
    public double SummonHpPercent { get; init; }

    /// <summary>What they add to its damage.</summary>
    public double SummonDamagePercent { get; init; }

    /// <summary>What they add to its Speed.</summary>
    public double SummonSpeedPercent { get; init; }

    /// <summary>The numbers of <paramref name="spell"/> for <paramref name="caster"/>, with the ranks bought for it (none: without any).</summary>
    public static SpellNumbers Of(Spell spell, SpellCaster caster, KnownSpell? known = null)
    {
        var ranks = new SpellRanks(spell, known);
        return new()
        {
            Spell = ranks.Raised(caster) with { Mana = ManaOf(spell, caster, ranks) },
            Power = PowerOf(spell, caster, ranks),
            ChargePenetration = ranks.Penetration, SummonHpPercent = ranks.VitalityPercent, SummonDamagePercent = ranks.MightPercent, SummonSpeedPercent = ranks.SpeedPercent,
        };
    }

    // What it has by itself and by the caster, then the ranks, then the battle.
    static double PowerOf(Spell spell, SpellCaster caster, SpellRanks ranks)
    {
        if (spell.Power is not { } power)
            return 0;
        var worth = (power.With(caster.Attributes) + caster.PowerFlat(spell)) * (1 + caster.PowerPercent(spell) / 100) * ranks.PowerFactor
            * (1 + SpellPercent.Sum(caster.BattlePower, spell) / 100) * caster.BattleFactor;
        return Math.Max(0, RoundsDown(spell) ? Math.Floor(worth) : Whole(worth));
    }

    // The sheet's cost is a whole number, and what the battle adds rounds down once more, as in the old game. Each time the exact number is meant (GM7-52): 25 Mana with 80 % off
    // are a hair less than 5 to the machine, and the old game asked 4.
    static int ManaOf(Spell spell, SpellCaster caster, SpellRanks ranks)
    {
        var cost = Math.Max(0, Down((spell.Mana - caster.CostFlat(spell)) * (1 - caster.CostPercent(spell) / 100) * caster.CostFactor * ranks.ManaFactor));
        return (int)Math.Clamp(Down(cost * (1 - SpellPercent.Sum(caster.BattleCost, spell) / 100) * (1 + caster.CastsInARow * (spell.RepeatManaPercent ?? 0) / 100) * (1 + caster.SecondTargetPercent / 100)),
            0, int.MaxValue);
    }

    /// <summary>
    /// The seven spells the game keeps as they were (SP4) round their power down as the old game did. They are those the catalogue doesn't show, there and
    /// here.
    /// </summary>
    static bool RoundsDown(Spell spell) => !spell.InCatalogue;

    /// <summary>
    /// To the nearest whole number, a half to the even one, as the approved values are. A half that the shares' binary form has moved by a hair is
    /// still one.
    /// </summary>
    internal static double Whole(double number) => Math.Round(Exact(number), MidpointRounding.ToEven);

    /// <summary>Down to a whole number; one that only the shares' binary form keeps a hair below it is that one.</summary>
    internal static double Down(double number) => Math.Floor(Exact(number));

    /// <summary>Without the hair a share like 0.2 is off by.</summary>
    internal static double Exact(double number) => Math.Round(number, 9);
}
