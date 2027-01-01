using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// What the ranks bought for a spell at the Augmentation Circle are worth (GM7 step A7; SP10, SP14; Spell-Augmentation.md, 5): each of the nine
/// raises something by the same step every time. Power, Mana and a summon's three are factors for <see cref="SpellNumbers"/>; penetration, chance,
/// turns and strength are raised in the spell's parts, so that whoever reads a part, or shows a number of it, has the raised one. What each kind of
/// part calls its strength is SpellRanks.Strength.cs'.
/// <para>
/// Ranks count only for what the spell offers (<see cref="Spell.Augments"/>). A mod, or a new version of the game, may have changed what it offers:
/// ranks in anything else are taken off as the character opens (GM7-45; A17's, which knows what they cost), and until then they do nothing.
/// </para>
/// </summary>
readonly partial struct SpellRanks(Spell spell, KnownSpell? known)
{
    /// <summary>What a rank adds, in percent of it: to the power, a chance, an amount and what a summon has; and what it takes off the Mana.</summary>
    const double PowerStep = 6, ChanceStep = 20, StrengthStep = 10, SummonStep = 10, ManaStep = 5;

    /// <summary>The points of resistance a rank passes by.</summary>
    const double PenetrationStep = 10;

    int In(string augment) => known is not null && spell.Augments.Contains(augment) ? known.RanksIn(augment) : 0;

    public double PowerFactor => 1 + PowerStep * In(Spell.AugmentPower) / 100;

    public double ManaFactor => 1 - ManaStep * In(Spell.AugmentMana) / 100;

    public double Penetration => PenetrationStep * In(Spell.AugmentPenetration);

    public double VitalityPercent => SummonStep * In(Spell.AugmentVitality);

    public double MightPercent => SummonStep * In(Spell.AugmentMight);

    public double SpeedPercent => SummonStep * In(Spell.AugmentSpeed);

    /// <summary>The spell with its parts raised, and with the chance of a sudden death that goes by the caster's Luck worked out.</summary>
    public Spell Raised(SpellCaster caster)
    {
        var ranks = this;
        IReadOnlyList<SpellPart> All(IReadOnlyList<SpellPart> parts, SpellPart? holder, bool bearer) => [.. parts.Select(part => One(part, holder, bearer))];
        SpellPart One(SpellPart part, SpellPart? holder, bool bearer)
        {
            var own = part.IsForTheCastersSide(holder, bearer, caster.Statuses);
            return Holding(ranks.Raised(part, holder, own, caster), inside => All(inside, part, own));
        }
        return spell with
        {
            Parts = All(spell.Parts, null, true),
            Seasons = spell.Seasons is { } seasons ? [.. seasons.Select(season => season with { Parts = All(season.Parts, null, true) })] : null,
        };
    }

    SpellPart Raised(SpellPart part, SpellPart? holder, bool own, SpellCaster caster)
    {
        var chance = ChanceStep * In(Spell.AugmentChance);
        if (part.Chance is { } likely)
            part = part with { Chance = Math.Min(100, More(likely, chance)) };
        if (part is SpellPart.Defeat { PerThousand: { } sudden } fall)
            part = fall with { PerThousand = Sudden(sudden, fall.LuckPercent, caster.Attributes.Luck, chance), LuckPercent = null };
        if (part is SpellPart.Damage hit && Penetration is > 0 and var penetration)
            part = hit with { Penetration = Math.Min(100, (hit.Penetration ?? 0) + penetration) };
        if (In(Spell.AugmentDuration) is > 0 and var turns)
            part = Longer(part, turns);
        return In(Spell.AugmentStrength) is > 0 and var strength ? Stronger(part, holder, own, StrengthStep * strength, caster.Statuses) : part;
    }

    /// <summary>So many percent of a number more (whole numbers first: 7.7, not 7.700000000000001).</summary>
    static double More(double number, double percent) => number * (100 + percent) / 100;

    // A chance in 1000. What Luck adds to it makes it a whole number, as [X] is, which the text calls it (Sudden Heart Attack).
    static double Sudden(double perThousand, double? luckPercent, double luck, double percent) =>
        Math.Min(1000, luckPercent is { } share ? SpellNumbers.Whole(More(perThousand + luck * share / 100, percent)) : More(perThousand, percent));

    /// <summary>
    /// A part that lasts for some turns lasts longer; one that says none ends with what it is inside of, or with its status. A lost turn is
    /// never longer ("not stuns"), nor is the respite after it; nor what a spell adds to the turns of a status that is there already.
    /// </summary>
    static SpellPart Longer(SpellPart part, int turns) => part switch
    {
        SpellPart.Barrier e => e with { Turns = e.Turns + turns },
        SpellPart.PutStatus e => e with { Turns = e.Turns + turns },
        SpellPart.Lasting e => e with { Turns = e.Turns + turns },
        SpellPart.Trigger e => e with { Turns = e.Turns + turns },
        SpellPart.Charge e => e with { Turns = e.Turns + turns },
        SpellPart.NextSpell e => e with { Turns = e.Turns + turns },
        SpellPart.SpellGuard e => e with { Turns = e.Turns + turns },
        SpellPart.HitGuard e => e with { Turns = e.Turns + turns },
        SpellPart.DebuffGuard e => e with { Turns = e.Turns + turns },
        SpellPart.DeathGuard e => e with { Turns = e.Turns + turns },
        SpellPart.Images e => e with { Turns = e.Turns + turns },
        SpellPart.DrawSpells e => e with { Turns = e.Turns + turns },
        SpellPart.Link e => e with { Turns = e.Turns + turns },
        SpellPart.RiseAgain e => e with { Turns = e.Turns + turns },
        SpellPart.SpellField e => e with { Turns = e.Turns + turns },
        SpellPart.Weather e => e with { Turns = e.Turns + turns },
        SpellPart.Dominate e => e with { Turns = e.Turns + turns },
        SpellPart.ShadowClone e => e with { Turns = e.Turns + turns },
        SpellPart.Shape e => e with { Turns = e.Turns + turns },
        _ => part,
    };

    // A part with each list of parts it holds as it is made of them.
    static SpellPart Holding(SpellPart part, Func<IReadOnlyList<SpellPart>, IReadOnlyList<SpellPart>> made) => part switch
    {
        SpellPart.Barrier { While: { } inside } e => e with { While = made(inside) },
        SpellPart.PutStatus { While: { } inside } e => e with { While = made(inside) },
        SpellPart.Hold { While: { } inside } e => e with { While = made(inside) },
        SpellPart.Summon { While: { } inside } e => e with { While = made(inside) },
        SpellPart.Shape { While: { } inside } e => e with { While = made(inside) },
        SpellPart.SpellField e => e with { While = made(e.While) },
        SpellPart.Charge { Then: { } inside } e => e with { Then = made(inside) },
        SpellPart.Trigger e => e with { Then = made(e.Then) },
        _ => part,
    };
}
