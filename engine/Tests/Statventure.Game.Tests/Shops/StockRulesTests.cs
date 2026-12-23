using System.Text.Json;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The odds the shops' goods are drawn by (<see cref="StockRules"/>, GM6 step A3) against the old <c>shop-engine.js</c> on every
/// case of the oracle's <c>town-wallet</c> about them (its money: <see cref="ItemHelpersTests"/>, and paying's own step), and
/// when new goods come.
/// </summary>
public class StockRulesTests
{
    static double N(JsonElement value) => value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    static string Texts(IEnumerable<string> ids) => string.Join(" ", ids);

    static string Old(JsonElement input, JsonElement output) => input.GetProperty("rule").GetString() switch
    {
        "levelBand" => $"{output.GetProperty("rarity").GetString()} {output.GetProperty("tiers")[0]} {output.GetProperty("tiers")[1]}",
        "itemStock" or "spellStock" => $"{Texts(output.GetProperty("taken").EnumerateArray().Select(id => id.GetString()!))}, {output.GetProperty("draws").GetArrayLength()} draws",
        _ => N(output).ToString("R"),
    };

    static string? Port(JsonElement input, JsonElement output)
    {
        double A(int index) => N(input.GetProperty("args")[index]);
        var draws = output.ValueKind == JsonValueKind.Object && output.TryGetProperty("draws", out var given) ? Draws.Of([.. given.EnumerateArray().Select(N)]) : null;
        IEnumerable<T> Entries<T>(Func<string, JsonElement, T> make) => input.GetProperty("entries").EnumerateArray().Select(entry => make(entry.GetProperty("id").GetString()!, entry));
        int Count() => input.GetProperty("count").GetInt32();
        double Level() => N(input.GetProperty("level"));
        switch (input.GetProperty("rule").GetString())
        {
            case "levelBand":
                var band = StockRules.Band(A(0));
                return $"{band.Rarity} {band.LowTier} {band.HighTier}";
            case "rarityWeight":
                return StockRules.RarityWeight(input.GetProperty("args")[0].GetString()!, A(1)).ToString("R");
            case "tierWeight":
                return StockRules.TierWeight((int)A(0), A(1)).ToString("R");
            case "refreshWindow":
                return StockRules.Window(A(0), OldTowns.OldSettings.WindowMinutes).ToString();
            case "itemStock":
                var goods = StockRules.Goods(Entries((id, entry) => new ShopGood(id, entry.GetProperty("rarity").GetString()!)), Count(), Level(), draws!.Next);
                return $"{Texts(goods.Select(good => good.Id))}, {draws.Taken.Count} draws";
            case "spellStock":
                var spells = StockRules.Spells(Entries((id, entry) => new ShopSpell(id, entry.GetProperty("tier").GetInt32())), Count(), Level(), draws!.Next);
                return $"{Texts(spells.Select(spell => spell.Id))}, {draws.Taken.Count} draws";
            default:
                return null;
        }
    }

    [Fact]
    public void TheOddsAreTheOldGames()
    {
        var wrong = new List<string>();
        var counts = new Dictionary<string, int>();
        foreach (var (input, output) in OldGameReference.Load("town-wallet").Cases)
        {
            if (Port(input, output) is not { } port)
                continue;
            var rule = input.GetProperty("rule").GetString()!;
            counts[rule] = counts.GetValueOrDefault(rule) + 1;
            if (port != Old(input, output))
                wrong.Add($"{input.GetRawText()}: {Old(input, output)}, port {port}");
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n{string.Join("\n", wrong.Take(20))}");
        Assert.Equal(["itemStock", "levelBand", "rarityWeight", "refreshWindow", "spellStock", "tierWeight"], counts.Keys.Order(StringComparer.Ordinal));
        Assert.True(counts.Values.Sum() >= 440, $"{counts.Values.Sum()} cases");
    }

    [Theory]
    [InlineData(-5, 0, 720)]
    [InlineData(0, 0, 720)]
    [InlineData(719, 0, 720)]
    [InlineData(719.99, 0, 720)]
    [InlineData(720, 1, 1440)] // noon of day 1
    [InlineData(1439, 1, 1440)]
    [InlineData(1440, 2, 2160)] // midnight
    [InlineData(525600, 730, 526320)] // a year on
    public void NewGoodsComeAtMidnightAndAtNoon(double minutes, int window, double next)
    {
        Assert.Equal(window, StockRules.Window(minutes));
        Assert.Equal(next, StockRules.NextGoodsAt(minutes));
        Assert.False(StockRules.GoodsChanged(window, minutes));
        Assert.True(StockRules.GoodsChanged(window, next));
        Assert.False(StockRules.GoodsChanged(window, next - 1));
    }

    /// <summary>The edges no drawn number of the old results hits: a draw exactly between two groups is the first one's, and the highest draw the last one's, though the weights' sum rounds.</summary>
    [Fact]
    public void ADrawOnTheEdgeTakesAGoodThatIsThere()
    {
        // 60 of 64 is common's share at level 1.
        ShopGood[] goods = [new("a", "common"), new("b", "uncommon")];
        Assert.Equal("a", StockRules.Goods(goods, 1, 1, () => 0.9375)[0].Id);
        Assert.Equal("b", StockRules.Goods(goods, 1, 1, () => Math.BitIncrement(0.9375))[0].Id);
        Assert.Equal(8, StockRules.Spells(new[] { 1, 2, 5, 6, 8 }.Select(tier => new ShopSpell($"{tier}", tier)), 1, 1, () => Math.BitDecrement(1.0))[0].Tier);
    }

    [Fact]
    public void ACountIsDrawnFromItsWholeRange()
    {
        Assert.Equal([2, 2, 3, 4, 4], new[] { 0, 0.333, 0.334, 0.667, 0.999 }.Select(draw => StockRules.Between(2, 4, () => draw)));
        Assert.Equal(1, StockRules.Between(1, 1, () => 0.999));
    }
}
