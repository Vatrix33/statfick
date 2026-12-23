using System.Text.Json;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// The pure helpers the item rules need (GM3 step 12, GM3-P34): <see cref="ShopRules"/>' purse worth, coins, sale price and
/// price in words, and <see cref="CritRules"/>' crit chance and crit multiplier, against the old <c>shop-engine.js</c> and
/// <c>combat-engine.js</c> on every case of the <c>item-helpers</c> oracle module.
/// </summary>
public class ItemHelpersTests
{
    static double N(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    static double N(JsonElement value) => value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    [Fact]
    public void TheHelpersAreTheOldGamesOnEveryCase()
    {
        var cases = OldGameReference.Load("item-helpers").Cases;
        Assert.True(cases.Count > 1000);
        var helpers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (input, output) in cases)
        {
            var helper = input.GetProperty("helper").GetString()!;
            helpers.Add(helper);
            var what = input.GetRawText();
            switch (helper)
            {
                case "walletValue":
                    var wallet = input.GetProperty("wallet");
                    Assert.Equal((what, output.GetDouble()), (what, ShopRules.WalletValue(N(wallet, "silver"), N(wallet, "gold"), N(wallet, "platinum"))));
                    break;
                case "walletFromValue":
                    var (silver, gold, platinum) = ShopRules.WalletFromValue(N(input.GetProperty("value")));
                    Assert.Equal((what, N(output, "silver"), N(output, "gold"), N(output, "platinum")), (what, silver, gold, platinum));
                    break;
                case "salePrice":
                    Assert.Equal((what, output.GetDouble()), (what, ShopRules.SalePrice(N(input.GetProperty("value")))));
                    break;
                case "formatPrice":
                    Assert.Equal((what, output.GetString()), (what, ShopRules.FormatPrice(N(input.GetProperty("value")))));
                    break;
                case "critChanceFromRating":
                    Assert.Equal((what, output.GetDouble()), (what, CritRules.CritChanceFromRating(N(input.GetProperty("rating")))));
                    break;
                case "criticalMultiplier":
                    Assert.Equal((what, output.GetDouble()), (what, CritRules.CriticalMultiplier(input.GetProperty("critical").GetBoolean(), N(input.GetProperty("bonus")))));
                    break;
                default:
                    Assert.Fail("a helper the test doesn't know: " + helper);
                    break;
            }
        }
        Assert.Equal(["critChanceFromRating", "criticalMultiplier", "formatPrice", "salePrice", "walletFromValue", "walletValue"], helpers.Order(StringComparer.Ordinal));
    }

    /// <summary>Paying (GM6 step A5): the old <c>spend</c> on <c>town-wallet</c>'s cases.</summary>
    [Fact]
    public void PayingIsTheOldShops()
    {
        var paid = 0;
        var cases = OldGameReference.Load("town-wallet").Cases.Where(one => one.Input.GetProperty("rule").GetString() == "spend").ToList();
        foreach (var (input, output) in cases)
        {
            static Data.Actors.Purse Purse(JsonElement coins) => new() { Silver = (int)N(coins, "silver"), Gold = (int)N(coins, "gold"), Platinum = (int)N(coins, "platinum") };
            var args = input.GetProperty("args");
            var left = ShopRules.Spend(Purse(args[0]), N(args[1]));
            Assert.Equal((input.GetRawText(), output.ValueKind == JsonValueKind.Null ? null : Purse(output)), (input.GetRawText(), left));
            paid += left is null ? 0 : 1;
        }
        Assert.True(cases.Count >= 50 && paid >= 40 && paid < cases.Count, $"{cases.Count} cases, {paid} paid");
    }

    [Fact]
    public void ASavingIsWrittenWithAMinus() =>
        Assert.Equal(["−10 Gold · 80 Silver", "0 Silver", "1 Platinum · 5 Silver"], new[] { -1080.0, 0, 10005 }.Select(ShopRules.FormatChange));

    [Fact]
    public void ThePursesWorthCountsEachCoin()
    {
        Assert.Equal(2 * 10000 + 1205 * 100 + 99, ShopRules.WalletValue(new Data.Actors.Purse { Silver = 99, Gold = 1205, Platinum = 2 }));
        Assert.Equal("5 Gold", ShopRules.FormatPrice(ShopRules.WalletValue(new Data.Actors.Purse { Gold = 5 })));
    }
}
