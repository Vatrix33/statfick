using Statventure.Game.Data.Items;
using static Statventure.Game.Data.Actors.JsNumbers;

namespace Statventure.Game.Data.Shops;

/// <summary>What a level's shops lean towards: a rarity, and the two tiers of spells beside it.</summary>
public readonly record struct LevelBand(string Rarity, int LowTier, int HighTier);

/// <summary>
/// The odds the shops' goods are drawn by, and when new ones come (GM6 step A3; Docs/Game/Towns.md; the second half of
/// <c>old-game/scripts/shop-engine.js</c>, its money is <see cref="ShopRules"/>). Held to the old module by the oracle's
/// <c>town-wallet</c>. Forged pieces don't use these odds: theirs are the forge's own.
/// </summary>
public static class StockRules
{
    /// <summary>How long goods last, in minutes of the game's clock: new ones come at 00:00 and 12:00, everywhere at once (GM6-3, GM6-P3; six hours in the old game).</summary>
    public const double WindowMinutes = 720;

    /// <summary>The band of a level (1–100, a higher one counts as 100): common to 15, uncommon to 30, rare to 60, epic to 90, then legendary (<c>levelBand</c>).</summary>
    public static LevelBand Band(double level) => Math.Max(1, Math.Min(100, Math.Floor(OrOne(level)))) switch
    {
        <= 15 => new("common", 1, 2),
        <= 30 => new("uncommon", 3, 4),
        <= 60 => new("rare", 5, 6),
        <= 90 => new("epic", 7, 8),
        _ => new("legendary", 9, 10),
    };

    /// <summary>A rarity's place among the seven, in any case; an unknown one counts as common.</summary>
    public static int Rank(string rarity)
    {
        for (var rank = 0; rank < ItemNames.Rarities.Count; rank++)
            if (string.Equals(ItemNames.Rarities[rank], rarity, StringComparison.OrdinalIgnoreCase))
                return rank;
        return 0;
    }

    /// <summary>A rarity's weight at a level: 60 for the band's own, 18 shared by the steps below it, 4 for the next one up and a quarter of that for each further (<c>rarityWeight</c>).</summary>
    public static double RarityWeight(string rarity, double level)
    {
        var above = Rank(rarity) - Rank(Band(level).Rarity);
        return above == 0 ? 60 : above < 0 ? 18.0 / -above : 4 / Math.Pow(4, above - 1);
    }

    /// <summary>A spell tier's weight at a level: 30 for the band's two, 12 shared by the steps below, 3 for the next one up and a third of that for each further; the tenth is hardly ever sold (<c>tierWeight</c>).</summary>
    public static double TierWeight(int tier, double level)
    {
        var value = Math.Clamp(tier, 1, 10);
        if (value == 10)
            return 0.1;
        var (_, low, high) = Band(level);
        return value < low ? 12.0 / (low - value) : value <= high ? 30 : 3 / Math.Pow(3, value - high - 1);
    }

    /// <summary>
    /// Takes up to <paramref name="count"/> entries, none twice, with two draws each (<c>weightedGroupSample</c>): which group, by
    /// weight however many it still holds, then which of its entries. The groups stand in the order their first entries do;
    /// an emptied one is gone.
    /// </summary>
    public static List<T> Sample<T, TGroup>(IEnumerable<T> entries, int count, Func<T, TGroup> groupOf, Func<TGroup, double> weightOf, Func<double> random)
    {
        var groups = entries.GroupBy(groupOf).Select(group => (Weight: weightOf(group.Key), Entries: group.ToList())).ToList();
        var taken = new List<T>();
        while (taken.Count < count && groups.Count > 0)
        {
            var roll = random() * groups.Sum(group => group.Weight);
            var chosen = 0;
            while (chosen < groups.Count - 1 && (roll -= groups[chosen].Weight) > 0)
                chosen++;
            var from = groups[chosen].Entries;
            var index = Math.Min(from.Count - 1, (int)(random() * from.Count));
            taken.Add(from[index]);
            from.RemoveAt(index);
            if (from.Count == 0)
                groups.RemoveAt(chosen);
        }
        return taken;
    }

    /// <summary>Takes goods by their rarities' weights (<c>itemStock</c>).</summary>
    public static List<T> Goods<T>(IEnumerable<T> goods, int count, double level, Func<double> random) where T : ShopGood =>
        Sample(goods, count, good => good.Rarity, rarity => RarityWeight(rarity, level), random);

    /// <summary>Takes spells by their tiers' weights (<c>spellStock</c>).</summary>
    public static List<ShopSpell> Spells(IEnumerable<ShopSpell> spells, int count, double level, Func<double> random) =>
        Sample(spells, count, spell => spell.Tier, tier => TierWeight(tier, level), random);

    /// <summary>A whole number from <paramref name="low"/> to <paramref name="high"/>, with one draw.</summary>
    public static int Between(int low, int high, Func<double> random) => low + (int)(random() * (high - low + 1));

    /// <summary>The window a minute of the clock lies in, counted from the start of day 1 (<c>refreshWindow</c>). Goods belong to the window they were made in.</summary>
    public static int Window(double minutes, double windowMinutes = WindowMinutes) => (int)Math.Floor(Math.Max(0, OrZero(minutes)) / windowMinutes);

    /// <summary>The minute at which the next new goods come.</summary>
    public static double NextGoodsAt(double minutes, double windowMinutes = WindowMinutes) => (Window(minutes, windowMinutes) + 1) * windowMinutes;

    /// <summary>
    /// Whether the goods of window <paramref name="seen"/> are gone and others have come: what an open shop asks when the clock
    /// moved, to show the new ones and say so (GM6-3), and a purchase before it takes what was shown (GM6-P4). A clock turned back
    /// counts too, as in the old game.
    /// </summary>
    public static bool GoodsChanged(int seen, double minutes, double windowMinutes = WindowMinutes) => Window(minutes, windowMinutes) != seen;

    static double OrOne(double value) => OrZero(value) is var number && number == 0 ? 1 : number;
}
