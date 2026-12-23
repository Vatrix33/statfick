using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Items;

/// <summary>
/// The old shop rules the items need now (GM3-P34; old-game/scripts/shop-engine.js 3–39, a pure module): a purse's worth in
/// silver (<c>walletValue</c>), the coins of a worth (<c>walletFromValue</c>), paying (<c>spend</c>, GM6 step A5), what a shop
/// pays for an item (<c>salePrice</c>) and a price in words (<c>formatPrice</c>). Buying and selling are <see cref="Shops.TradeRules"/>'. Held
/// to the oracle's <c>item-helpers</c> cases and, paying, to <c>town-wallet</c>'s. A number argument is the old
/// <c>Number(x) || 0</c> of a number: NaN counts 0.
/// </summary>
public static class ShopRules
{
    /// <summary>Silver to a Gold (<c>SILVER_PER_GOLD</c>).</summary>
    public const double SilverPerGold = 100;

    /// <summary>Silver to a Platinum (<c>SILVER_PER_PLATINUM</c>).</summary>
    public const double SilverPerPlatinum = 10000;

    /// <summary>The old <c>walletValue</c>: each coin floored and held at 0 or more, in silver.</summary>
    public static double WalletValue(double silver, double gold, double platinum) =>
        Whole(silver) + Whole(gold) * SilverPerGold + Whole(platinum) * SilverPerPlatinum;

    /// <summary>The purse's worth in silver (<see cref="WalletValue(double, double, double)"/>).</summary>
    public static double WalletValue(Purse purse) => WalletValue(purse.Silver, purse.Gold, purse.Platinum);

    /// <summary>The old <c>walletFromValue</c>: the worth floored and held at 0 or more, as the most Platinum, then Gold, then Silver.</summary>
    public static (double Silver, double Gold, double Platinum) WalletFromValue(double value)
    {
        var remaining = Whole(value);
        var platinum = Math.Floor(remaining / SilverPerPlatinum);
        remaining -= platinum * SilverPerPlatinum;
        var gold = Math.Floor(remaining / SilverPerGold);
        return (remaining - gold * SilverPerGold, gold, platinum);
    }

    /// <summary>
    /// The old <c>spend</c>: the purse after paying <paramref name="price"/> (floored, held at 0 or more) in Silver, what is left as
    /// the most Platinum, then Gold, then Silver; none when it holds less.
    /// </summary>
    public static Purse? Spend(Purse purse, double price)
    {
        var (worth, cost) = (WalletValue(purse), Whole(price));
        if (worth < cost)
            return null;
        return PurseOf(worth - cost);
    }

    /// <summary>The purse after being paid, changed into the largest coins too (shop.js 304). The pay is held at 0 or more as a price is: being paid never costs.</summary>
    public static Purse Earn(Purse purse, double price) => PurseOf(WalletValue(purse) + Whole(price));

    static Purse PurseOf(double worth)
    {
        var (silver, gold, platinum) = WalletFromValue(worth);
        return new Purse { Silver = JsNumbers.ToInt(silver), Gold = JsNumbers.ToInt(gold), Platinum = JsNumbers.ToInt(platinum) };
    }

    /// <summary>The old <c>salePrice</c>: half the price held at 0 or more, floored.</summary>
    public static double SalePrice(double originalPrice) => Math.Floor(Math.Max(0, JsNumbers.OrZero(originalPrice)) / 2);

    /// <summary>The old <c>formatPrice</c>: "N Platinum · N Gold · N Silver", a coin left out at 0 but Silver when nothing else shows.</summary>
    public static string FormatPrice(double value)
    {
        var (silver, gold, platinum) = WalletFromValue(value);
        var parts = new List<string>();
        if (platinum != 0)
            parts.Add(JsValues.ToJsString(platinum) + " Platinum");
        if (gold != 0)
            parts.Add(JsValues.ToJsString(gold) + " Gold");
        if (silver != 0 || parts.Count == 0)
            parts.Add(JsValues.ToJsString(silver) + " Silver");
        return string.Join(" · ", parts);
    }

    /// <summary>What a choice changes a price by, a saving with a minus: "10 Gold", "−10 Gold · 80 Silver" (GM6-20).</summary>
    public static string FormatChange(double value) => value < 0 ? "−" + FormatPrice(-value) : FormatPrice(value);

    static double Whole(double value) => Math.Max(0, Math.Floor(JsNumbers.OrZero(value)));
}

/// <summary>
/// The old combat rules the items' details need now (GM3-P34; old-game/scripts/combat-engine.js 21 and 52): a crit chance
/// from a Crit Rating and a critical hit's damage multiplier. The rest of the battle's rules are GM5's.
/// </summary>
public static class CritRules
{
    /// <summary>The rating at which the chance is 1 − 1/e (<c>CRIT_CURVE</c>).</summary>
    public const double Curve = 100;

    /// <summary>The old <c>critChanceFromRating</c>: round(100 × (1 − e^(−max(0, rating)/100))), held to 0–99.</summary>
    public static double CritChanceFromRating(double rating) =>
        Math.Min(99, Math.Max(0, JsNumbers.Round(100 * (1 - Math.Exp(-Math.Max(0, JsNumbers.OrZero(rating)) / Curve)))));

    /// <summary>The old <c>criticalMultiplier</c>: 1.25 plus the bonus percentage, held to 1–1.75, on a critical hit; 1 otherwise.</summary>
    public static double CriticalMultiplier(bool critical, double bonusPercent = 0) =>
        critical ? Math.Min(1.75, Math.Max(1, 1.25 + JsNumbers.OrZero(bonusPercent) / 100)) : 1;
}
