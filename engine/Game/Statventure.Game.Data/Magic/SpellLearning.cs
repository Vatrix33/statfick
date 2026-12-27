using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// Whose spells are meant, and who pays: the hero, or a companion for whom the hero does (GM11 makes them). The spells and their ranks are each
/// one's own (SP13), the money is the party's.
/// </summary>
public sealed record Learner(ActorSheet Hero, ActorSheet? Companion = null)
{
    /// <summary>The sheet the spells stand on.</summary>
    public ActorSheet Sheet => Companion ?? Hero;

    /// <summary>The spell as this one knows it, or none.</summary>
    public KnownSpell? Knows(string id) => Sheet.SpellsOrEmpty.FirstOrDefault(spell => spell.Id == id);

    /// <summary>The same two after a deal: the purse and the spells as they are now; who knows none has no list, as a new hero.</summary>
    internal Learner After(Purse purse, IEnumerable<KnownSpell> spells)
    {
        IReadOnlyList<KnownSpell>? known = [.. spells];
        if (known.Count == 0)
            known = null;
        return Companion is null ? new(Hero with { Purse = purse, Spells = known }) : new(Hero with { Purse = purse }, Companion with { Spells = known });
    }
}

/// <summary>Why a spell wasn't learned, or not unlearned.</summary>
public enum LearningRefusal
{
    /// <summary>It isn't on offer: the game doesn't have it, no tower teaches it (a creature's own), or this one hasn't got it now.</summary>
    NotTaught,
    /// <summary>It calls a creature the game doesn't have yet (GM7-10).</summary>
    NoCreature,
    AlreadyKnown,
    LevelTooLow,
    TooFewCoins,
    /// <summary>Only a spell somebody knows can be unlearned.</summary>
    NotKnown,
}

/// <summary>A spell learned or unlearned, or not: both as they are after it (the very same when it was refused), and what is said.</summary>
public sealed record SpellLesson(Learner Who, string Message, LearningRefusal? Refusal = null);

/// <summary>
/// Learning a spell and unlearning it (GM7 step A17; Docs/Game/Magic.md, "How it works"; the old <c>learnSpell</c>, <c>magic-tower.js</c> 135–146,
/// <c>calculateSpellPurchasePrice</c>, <c>app.js</c> 2428, <c>purchasableSpell</c>, <c>shop.js</c> 159–179, and the spell book's Unlearn). Which spells
/// a place teaches now and what it takes off is <see cref="MagicShops"/>'. Pure, as <see cref="TradeRules"/>: whether anything may be learned
/// now (no battle, no encounter waiting, not on the way) is the caller's.
/// </summary>
public sealed class SpellLearning(SpellCatalogue spells)
{
    /// <summary>So many levels before its own a spell can be learned already: the one a Tower teaches early. It can be cast at once.</summary>
    public const int EarlyLevels = 10;

    /// <summary>The level a tier's spells are learned from: 1, then every ten levels a tier (<c>spellTierMinimumLevel</c>).</summary>
    public static int LevelOf(int tier) => Math.Max(1, (tier - 1) * 10);

    /// <summary>
    /// What a spell costs at a Magic Tower, in silver: its price without what the classes take off, together in percent (the learner's own and the
    /// party's teacher's: GM8 adds them up for each spell), a part of a Silver dropped.
    /// </summary>
    public static double PriceOf(Spell spell, double discountPercent = 0) => Math.Max(0, TradeRules.More(spell.PriceSilver, -discountPercent));

    /// <summary>Why this one can't learn a spell that costs <paramref name="price"/> here, or none.</summary>
    public (LearningRefusal Refusal, string Message)? WhyNot(string id, Learner who, double price)
    {
        if (spells.Spells.GetValueOrDefault(id) is not { InShops: true } spell)
            return NotOnOffer;
        if (!spells.HasCreaturesOf(spell))
            return (LearningRefusal.NoCreature, $"{spell.Name} can't be learned yet: what it calls isn't there.");
        if (who.Knows(id) is not null)
            return (LearningRefusal.AlreadyKnown, $"{spell.Name} is known already.");
        if (LevelOf(spell.Tier) > who.Sheet.Level + EarlyLevels)
            return (LearningRefusal.LevelTooLow, $"{spell.Name} is learned from level {LevelOf(spell.Tier) - EarlyLevels}.");
        if (ShopRules.Spend(who.Hero.Purse, price) is null)
            return (LearningRefusal.TooFewCoins, "You do not have enough coin to learn that spell.");
        return null;
    }

    /// <summary>What a place says of a spell it doesn't teach (now).</summary>
    internal static (LearningRefusal Refusal, string Message) NotOnOffer { get; } = (LearningRefusal.NotTaught, "That spell is no longer on offer.");

    /// <summary>Learns a spell for <paramref name="price"/>: it comes after those known, without ranks. Or changes nothing and says why.</summary>
    public SpellLesson Learn(string id, Learner who, double price) => WhyNot(id, who, price) is { } refused
        ? new(who, refused.Message, refused.Refusal)
        : new(who.After(ShopRules.Spend(who.Hero.Purse, price)!, who.Sheet.SpellsOrEmpty.Append(new() { Id = id })), $"{spells.Spells[id].Name} learned for {ShopRules.FormatPrice(price)}.");

    /// <summary>The question before a spell is unlearned, which is always asked: with ranks it names what comes back. None: there is no such spell to unlearn.</summary>
    public string? QuestionBeforeUnlearning(string id, Learner who) => Find(id, who) is not ({ } known, { } spell) ? null
        : $"Unlearn {spell.Name}? You will need to learn or purchase it again."
            + (known.AllRanks == 0 ? "" : $" {Augmentation.UndoneText(known)}");

    /// <summary>
    /// Unlearns a spell. What learning it cost is gone; its ranks are undone as by a reset, half of what was paid for them comes back (SP13). One whose
    /// mod is gone isn't shown and stays (GM7-P14).
    /// </summary>
    public SpellLesson Unlearn(string id, Learner who)
    {
        if (Find(id, who) is not ({ } known, { } spell))
            return new(who, "That spell isn't known.", LearningRefusal.NotKnown);
        return new(who.After(Augmentation.PurseAfter(who.Hero.Purse, known), who.Sheet.SpellsOrEmpty.Where(one => one.Id != id)),
            $"{spell.Name} unlearned" + (known.AllRanks == 0 ? "" : $". {ShopRules.FormatPrice(known.PaidBack)} paid back for its ranks."));
    }

    (KnownSpell? Known, Spell? Spell) Find(string id, Learner who) => (who.Knows(id), spells.Spells.GetValueOrDefault(id));
}
