using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Data.Magic;

/// <summary>Why a rank wasn't bought, or a spell not reset.</summary>
public enum AugmentRefusal
{
    /// <summary>Only a spell somebody knows, and the game has, can be made stronger.</summary>
    NotKnown,
    /// <summary>The spell doesn't offer that.</summary>
    NotOffered,
    /// <summary>The spell holds its ten.</summary>
    SpellFull,
    /// <summary>What was meant has its five, the duration its three.</summary>
    AttributeFull,
    TooFewCoins,
    /// <summary>There is nothing to undo.</summary>
    NoRanks,
}

/// <summary>What a rank changes, as the texts show it: "84" and "89", "10%" and "12%". The same twice where it adds nothing: "100%" and "100%".</summary>
public sealed record AugmentChange(string Before, string After);

/// <summary>
/// A spot of the circle: one thing the spell offers (<see cref="Spell.AllAugments"/>), its ranks and the most it can have. As long as it can have one more: what
/// that changes for this caster and what it costs here. And why it can't be bought now, or none.
/// </summary>
public sealed record AugmentSpot(string Attribute, int Ranks, int Most, IReadOnlyList<AugmentChange> Changes, double? Price, (AugmentRefusal Refusal, string Message)? WhyNot);

/// <summary>A rank bought or a spell reset, or not: both as they are after it (the very same when it was refused), and what is said.</summary>
public sealed record AugmentWork(Learner Who, string Message, AugmentRefusal? Refusal = null);

/// <summary>
/// The Augmentation Circle at work (GM7 step A17; Docs/Game/Magic.md, "How it works"; Spell-Augmentation.md, 3 to 6): what a known spell offers,
/// what its next rank changes and costs, buying it, and undoing them all. What a rank is worth is <see cref="SpellNumbers"/>'. Pure, as
/// <see cref="RuneTrade"/>, whose places it shares; which spell lies in the circle is the window's.
/// </summary>
public sealed class Augmentation(SpellCatalogue spells, MagicPlace place)
{
    /// <summary>The k-th rank of a spell costs k times this share of its price at the Tower, in percent, whatever it raises (AUG 6, SP27).</summary>
    public const int PriceStep = 10;

    /// <summary>What the Institute takes off a rank's price, in percent (SP12).</summary>
    public const double InstituteDiscount = 25;

    /// <summary>
    /// What is taken off a rank's price, in percent: here come the Church of Talos (10, for Lightning and Wind 40: GM13) and the Spellweaver (20 more,
    /// 50 together at the most: GM8). What the classes take off for learning a spell doesn't count.
    /// </summary>
    double DiscountOf(Spell spell) => place == MagicPlace.Institute ? InstituteDiscount : 0;

    /// <summary>What a spell's <paramref name="rank"/>-th rank costs here, in silver (1 to 10, all it raises counted together), to the nearest, as all the Institute's prices.</summary>
    public double PriceOf(Spell spell, int rank) => JsNumbers.Round((double)spell.PriceSilver * rank * PriceStep * (100 - DiscountOf(spell)) / 10000);

    /// <summary>What the ranks raise, as the texts call it (Spell-Augmentation.md, 5).</summary>
    public static string NameOf(string attribute) => attribute switch
    {
        Spell.AugmentPower => "Power",
        Spell.AugmentPenetration => "Resistance penetration",
        Spell.AugmentStrength => "Effect strength",
        Spell.AugmentDuration => "Effect duration",
        Spell.AugmentChance => "Effect chance",
        Spell.AugmentMana => "Mana cost",
        Spell.AugmentVitality => "Summon Vitality",
        Spell.AugmentMight => "Summon Might",
        Spell.AugmentSpeed => "Summon Speed",
        _ => attribute,
    };

    /// <summary>What a spell somebody knows offers, in the approved list's order; none for one they don't know. <paramref name="caster"/> is whose spell it is (<see cref="Learner.Sheet"/>).</summary>
    public IReadOnlyList<AugmentSpot> Spots(string id, Learner who, SpellCaster caster)
    {
        if (Find(id, who) is not ({ } known, { } spell))
            return [];
        return [.. Spell.AllAugments.Where(spell.Augments.Contains).Select(attribute => known.AllRanks >= KnownSpell.MostRanks || known.RanksIn(attribute) >= KnownSpell.MostIn(attribute)
            ? new AugmentSpot(attribute, known.RanksIn(attribute), KnownSpell.MostIn(attribute), [], null, WhyNot(id, attribute, who))
            : new(attribute, known.RanksIn(attribute), KnownSpell.MostIn(attribute), Changes(spell, attribute, caster, known), PriceOf(spell, known.AllRanks + 1), WhyNot(id, attribute, who)))];
    }

    // What the next rank changes: the number it raises, or of an effect's those that the spell's text names, where each a rank can change has its place (GM7-49). If the text
    // names none of them, or only such as are at their end, those its parts have. Where a rank adds nothing any more (a chance of 100 %), before and after are the same.
    static IReadOnlyList<AugmentChange> Changes(Spell spell, string attribute, SpellCaster caster, KnownSpell known)
    {
        SpellNumbers With(int ranks) => SpellNumbers.Of(spell, caster, Ranked(known, attribute, ranks));
        var (now, next) = (With(known.RanksIn(attribute)), With(known.RanksIn(attribute) + 1));
        AugmentChange One(Func<SpellNumbers, double> number, string unit = "") => new(Shown(number(now)) + unit, Shown(number(next)) + unit);
        static string Shown(double number) => Effects.JsValues.ToJsString(number);
        return attribute switch
        {
            Spell.AugmentPower => [One(numbers => numbers.Power)],
            Spell.AugmentMana => [One(numbers => numbers.Mana)],
            Spell.AugmentVitality => [One(numbers => numbers.SummonHpPercent, "%")],
            Spell.AugmentMight => [One(numbers => numbers.SummonDamagePercent, "%")],
            Spell.AugmentSpeed => [One(numbers => numbers.SummonSpeedPercent, "%")],
            _ => OfItsEffects(),
        };

        IReadOnlyList<AugmentChange> OfItsEffects()
        {
            var (none, all) = (With(0), With(KnownSpell.MostIn(attribute)));
            // The numbers that this attribute raises at all, each once.
            List<AugmentChange> Raised(Func<Spell, IEnumerable<string?>> numbers) =>
                [.. numbers(none.Spell).Zip(numbers(all.Spell)).Zip(numbers(now.Spell), numbers(next.Spell))
                    .Where(one => one.First.First != one.First.Second && one is { Second: not null, Third: not null }).Select(one => new AugmentChange(one.Second!, one.Third!)).Distinct()];
            var (text, parts) = (Raised(SpellPlaces.InText), Raised(SpellPlaces.InParts));
            // Points that every damage of the spell passes by, a weapon charge's too, which has no number of its own for them.
            if (attribute == Spell.AugmentPenetration && text.Count == 0)
                return [One(numbers => numbers.ChargePenetration)];
            return new[] { text, parts }.Select(found => found.Where(change => change.Before != change.After).ToList()).FirstOrDefault(rising => rising.Count > 0) ?? (text.Count > 0 ? text : parts);
        }
    }

    static KnownSpell Ranked(KnownSpell known, string attribute, int ranks) => known with { Ranks = new Dictionary<string, int>(known.Ranks) { [attribute] = ranks } };

    /// <summary>Why the next rank can't be bought, or none.</summary>
    public (AugmentRefusal Refusal, string Message)? WhyNot(string id, string attribute, Learner who)
    {
        if (Find(id, who) is not ({ } known, { } spell))
            return NotThere;
        if (!spell.Augments.Contains(attribute))
            return (AugmentRefusal.NotOffered, $"{spell.Name} has no {NameOf(attribute)} to raise.");
        if (known.AllRanks >= KnownSpell.MostRanks)
            return (AugmentRefusal.SpellFull, $"This spell holds {KnownSpell.MostRanks} ranks.");
        if (known.RanksIn(attribute) >= KnownSpell.MostIn(attribute))
            return (AugmentRefusal.AttributeFull, $"{NameOf(attribute)} is at its highest rank.");
        var price = PriceOf(spell, known.AllRanks + 1);
        return ShopRules.Spend(who.Hero.Purse, price) is null ? (AugmentRefusal.TooFewCoins, $"This rank costs {ShopRules.FormatPrice(price)}.") : null;
    }

    static readonly (AugmentRefusal Refusal, string Message) NotThere = (AugmentRefusal.NotKnown, "That spell isn't known.");

    /// <summary>Buys the next rank of what is meant, and pays for it at once. Or changes nothing and says why.</summary>
    public AugmentWork Raise(string id, string attribute, Learner who)
    {
        if (WhyNot(id, attribute, who) is { } refused)
            return new(who, refused.Message, refused.Refusal);
        var (known, spell) = (who.Knows(id)!, spells.Spells[id]);
        var price = PriceOf(spell, known.AllRanks + 1);
        var raised = Ranked(known, attribute, known.RanksIn(attribute) + 1) with { PaidSilver = known.PaidSilver + (long)price };
        return new(With(who, ShopRules.Spend(who.Hero.Purse, price)!, raised),
            $"{spell.Name}: {NameOf(attribute)} raised to rank {raised.RanksIn(attribute)} for {ShopRules.FormatPrice(price)}.");
    }

    /// <summary>
    /// The question before a rank that would change nothing: one in the chance of an effect that always comes already can be bought, but not unasked (GM7-72). None: the next rank
    /// does something, or can't be bought at all.
    /// </summary>
    public string? QuestionBeforeRaise(string id, string attribute, Learner who, SpellCaster caster) =>
        attribute == Spell.AugmentChance && WhyNot(id, attribute, who) is null && Find(id, who) is ({ } known, { } spell)
            && Changes(spell, attribute, caster, known) is { Count: > 0 } changes && changes.All(change => change.Before == change.After && change.Before is "100%" or "1000")
            ? $"{NameOf(attribute)} is at 100% already: this rank changes nothing. Buy it for {ShopRules.FormatPrice(PriceOf(spell, known.AllRanks + 1))} all the same?" : null;

    /// <summary>The question before a spell is reset, which is always asked and names what comes back; none where there is nothing to undo.</summary>
    public string? QuestionBeforeReset(string id, Learner who) =>
        Find(id, who) is ({ AllRanks: > 0 } known, { } spell) ? $"Reset {spell.Name}? {UndoneText(known)}" : null;

    /// <summary>Undoes all ranks of a spell: half of what was paid for them comes back (SP13), whatever each one's discount was.</summary>
    public AugmentWork Reset(string id, Learner who)
    {
        if (Find(id, who) is not ({ } known, { } spell))
            return new(who, NotThere.Message, NotThere.Refusal);
        if (known.AllRanks == 0)
            return new(who, $"{spell.Name} has no ranks.", AugmentRefusal.NoRanks);
        return new(With(who, PurseAfter(who.Hero.Purse, known), known with { Ranks = new Dictionary<string, int>(), PaidSilver = 0 }), $"{spell.Name} reset. {ShopRules.FormatPrice(known.PaidBack)} paid back for its ranks.");
    }

    /// <summary>What a question says of a spell's ranks before they go.</summary>
    internal static string UndoneText(KnownSpell known) => known.AllRanks == 1
        ? $"Its rank is undone, and half of what it cost comes back: {ShopRules.FormatPrice(known.PaidBack)}."
        : $"Its {known.AllRanks} ranks are undone, and half of what they cost comes back: {ShopRules.FormatPrice(known.PaidBack)}.";

    /// <summary>The purse once a spell's ranks are undone; the very same when nothing comes back.</summary>
    internal static Purse PurseAfter(Purse purse, KnownSpell known) => known.PaidBack > 0 ? ShopRules.Earn(purse, known.PaidBack) : purse;

    // The spell keeps its place among those known.
    static Learner With(Learner who, Purse purse, KnownSpell spell) => who.After(purse, who.Sheet.SpellsOrEmpty.Select(one => one.Id == spell.Id ? spell : one));

    (KnownSpell? Known, Spell? Spell) Find(string id, Learner who) => (who.Knows(id), spells.Spells.GetValueOrDefault(id));
}
