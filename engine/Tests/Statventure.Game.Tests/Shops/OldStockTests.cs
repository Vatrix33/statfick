using System.Text.Json;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The shops' goods (<see cref="StockMaker"/>, GM6 step A3) against the old game's, draw by draw: every settlement at three
/// levels, a castle city and a town at every band's ends, forges that repeat a piece (Reference/old-game/town-stock.json), and
/// the same of the Apothecary (town-apothecary.json). Played with the old numbers (<see cref="OldTowns.OldSettings"/>); what
/// the port changed is <see cref="StockMakerTests"/>'.
/// </summary>
public class OldStockTests
{
    static IEnumerable<(JsonElement Input, JsonElement Output)> Cases(string module, string field) => OldGameReference.Load(module).Cases.Where(c => c.Input.TryGetProperty(field, out _));

    static string Name(JsonElement input, string field = "name") => input.GetProperty(field).GetString()!;

    static double Level(JsonElement input) => input.GetProperty("level").GetDouble();

    static ShopSettlement Place(JsonElement input)
    {
        var place = OldTowns.Settlements[input.GetProperty("place")[1].GetString()!];
        Assert.Equal(input.GetProperty("place")[0].GetString(), place.RegionId);
        return place;
    }

    static Draws DrawsOf(JsonElement output) =>
        Draws.Of([.. output.GetProperty("draws").EnumerateArray().SelectMany(step => step[1].EnumerateArray()).Select(draw => draw.GetDouble())]);

    // A shelf as the old results have it: ids, or ids with their counts.
    static string Shelf(JsonElement output, string shelf) => output.TryGetProperty(shelf, out var entries)
        ? string.Join(" ", entries.EnumerateArray().Select(entry => entry.ValueKind == JsonValueKind.Array ? $"{entry[0].GetString()}×{entry[1]}" : entry.GetString()))
        : "";

    static string Counted(IEnumerable<ShopEntry> shelf) => string.Join(" ", shelf.Select(entry => $"{entry.Item}×{entry.Quantity}"));

    static string Single(IEnumerable<ShopEntry> shelf)
    {
        Assert.All(shelf, entry => Assert.Equal(1, entry.Quantity));
        return string.Join(" ", shelf.Select(entry => entry.Item));
    }

    static void Compare(List<string> wrong, string name, string what, string old, string port)
    {
        if (old != port)
            wrong.Add($"{name}, {what}:\n  old  {old}\n  port {port}");
    }

    static void NoneWrong(List<string> wrong) => Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n{string.Join("\n", wrong.Take(12))}");

    [Fact]
    public void ASettlementsGoodsAreTheOldGamesDrawByDraw()
    {
        var wrong = new List<string>();
        int cases = 0, thrownAway = 0, higherSpells = 0;
        foreach (var (input, output) in Cases("town-stock", "name"))
        {
            cases++;
            var (name, place, draws) = (Name(input), Place(input), DrawsOf(output));
            var stock = OldTowns.OldShops.StockUp(new(), place, Level(input), 600, draws.Next).Settlements[place.Id];
            Assert.Equal(1, stock.Window); // 600 minutes in, of six hours each
            Compare(wrong, name, "Blacksmith", Shelf(output, "blacksmith"), Single(stock.Blacksmith));
            Compare(wrong, name, "Tailor", Shelf(output, "tailor"), Single(stock.Tailor));
            Compare(wrong, name, "General Store", Shelf(output, "general"), Counted(stock.General));
            Compare(wrong, name, "Magic Tower", Shelf(output, "tower"), Single(stock.Tower));
            Compare(wrong, name, "spells", Shelf(output, "spells"), string.Join(" ", stock.Spells));
            var steps = output.GetProperty("draws").EnumerateArray().Select(step => step[0].GetString()).ToList();
            Compare(wrong, name, "draws", output.GetProperty("draws").EnumerateArray().Sum(step => step[1].GetArrayLength()).ToString(), draws.Taken.Count.ToString());
            if (steps.Count(step => step is "weapon" or "armour" or "clothing" or "caster" or "masterwork") > stock.Blacksmith.Count + stock.Tailor.Count + stock.Tower.Count)
                thrownAway++;
            if (steps.Count(step => step == "spells") > 1)
                higherSpells++;
        }
        NoneWrong(wrong);
        Assert.Equal(107, cases);
        // The cases reach a piece thrown away and a spell of a higher level.
        Assert.True(thrownAway >= 20 && higherSpells >= 3, $"{thrownAway} with a piece thrown away, {higherSpells} with a higher spell");
    }

    [Fact]
    public void AnApothecarysGoodsAreTheOldGamesDrawByDraw()
    {
        var wrong = new List<string>();
        var cases = 0;
        foreach (var (input, output) in Cases("town-apothecary", "name"))
        {
            cases++;
            var (name, place, draws) = (Name(input), Place(input), DrawsOf(output));
            string[] known = [.. OldGameReference.Load("town-data").Cases.First(c => c.Input.TryGetProperty("list", out var list) && list.GetString() == "starting recipes").Output.EnumerateArray().Select(id => id.GetString()!),
                .. input.TryGetProperty("recipes", out var recipes) ? recipes.EnumerateArray().Select(id => id.GetString()!) : []];
            var stock = OldTowns.OldShops.StockUpApothecary(new(), place, Level(input), known, 600, draws.Next).Apothecaries[place.Id];
            Assert.Equal(1, stock.Window);
            Compare(wrong, name, "potions", Shelf(output, "potions"), Counted(stock.Potions));
            Compare(wrong, name, "ingredients", Shelf(output, "ingredients"), Counted(stock.Ingredients));
            Compare(wrong, name, "recipes", Shelf(output, "recipes"), string.Join(" ", stock.Recipes));
            Compare(wrong, name, "draws", output.GetProperty("draws").EnumerateArray().Sum(step => step[1].GetArrayLength()).ToString(), draws.Taken.Count.ToString());
        }
        NoneWrong(wrong);
        Assert.Equal(109, cases);
    }

    [Fact]
    public void TheHealthAndManaPotionsFollowTheLevel()
    {
        var wrong = new List<string>();
        foreach (var (input, output) in Cases("town-apothecary", "always"))
            Compare(wrong, input.GetRawText(), "always there", string.Join(" ", output.EnumerateArray()), string.Join(" ", OldTowns.OldShops.AlwaysAtApothecary(input.GetProperty("always").GetDouble())));
        NoneWrong(wrong);
        Assert.Equal(10, OldTowns.Shops.AlwaysAtApothecary(100).Count);
    }

    /// <summary>The stand-in's table is the old game's once a battle was fought, in its order; the short list from before (A 15) never counts.</summary>
    [Fact]
    public void ARegionsIngredientsDontWaitForABattle()
    {
        var table = ShopGoods.Of(ItemRulesTests.Rules.Catalogue, SpellCatalogue.None).RegionIngredients;
        var known = OldTowns.Goods.RegionIngredients;
        Assert.Equal(18, known.Count);
        foreach (var (region, ingredients) in known)
            Assert.Equal((region, string.Join(" ", ingredients)), (region, string.Join(" ", table.GetValueOrDefault(region) ?? [])));
        Assert.Equal(known.Where(region => region.Value.Count > 0).Select(region => region.Key).Order(), table.Keys.Order());
        var early = Cases("town-apothecary", "beforeAnyBattle").ToList();
        Assert.Equal(18, early.Count);
        // Every charted region has more than its forage, so no Apothecary could have been stocked right before the first battle.
        Assert.Equal(17, early.Count(c => c.Output.GetArrayLength() < known[c.Input.GetProperty("region").GetString()!].Count));
    }

    /// <summary>
    /// Saved goods looked at again, with the old game's own answer. The port keeps them whenever it did, and lets them go when
    /// their window is over; the old game also threw them away for what was on the shelves, all shops' together, which the
    /// port never does (GM6-P5, fault 18).
    /// </summary>
    [Fact]
    public void SavedGoodsStayUntilTheirWindowIsOver()
    {
        var keptOnlyByThePort = new List<string>();
        foreach (var (module, apothecary) in new[] { ("town-stock", false), ("town-apothecary", true) })
            foreach (var (input, output) in Cases(module, "kept"))
            {
                var (name, place) = (Name(input, "kept"), Place(input));
                var saved = input.GetProperty("stock");
                IReadOnlyList<ShopEntry> Entries(string shelf) => !saved.TryGetProperty(shelf, out var entries) || entries.ValueKind != JsonValueKind.Array ? []
                    : [.. entries.EnumerateArray().Select(entry => new ShopEntry { Item = entry[0].GetString()!, Quantity = (int)entry[1].GetDouble() })];
                IReadOnlyList<string> Ids(string shelf) => [.. saved.GetProperty(shelf).EnumerateArray().Select(id => id.GetString()!)];
                var stocks = apothecary
                    ? new ShopStocks().With(place.Id, new ApothecaryStock { Window = 1, Potions = Entries("potions"), Ingredients = Entries("ingredients"), Recipes = Ids("recipes") })
                    : new ShopStocks().With(place.Id, new SettlementStock { Window = 1, Blacksmith = Entries("blacksmith"), Tailor = Entries("tailor"), General = Entries("general"), Tower = Entries("tower"), Spells = Ids("spells") });
                var minutes = 600 + (input.TryGetProperty("later", out var later) ? later.GetDouble() : 0);
                var draws = Draws.From(1);
                var now = apothecary
                    ? OldTowns.OldShops.StockUpApothecary(stocks, place, Level(input), [], minutes, draws.Next)
                    : OldTowns.OldShops.StockUp(stocks, place, Level(input), minutes, draws.Next);
                var kept = ReferenceEquals(stocks, now);
                Assert.Equal(kept, draws.Taken.Count == 0);
                Assert.True(kept == minutes < 720, $"{module}, {name}: {(kept ? "kept" : "made anew")}");
                if (output.GetProperty("kept").GetBoolean())
                    Assert.True(kept, $"{module}, {name}: the old game kept them");
                else if (kept)
                    keptOnlyByThePort.Add(name);
            }
        Assert.Equal(23, keptOnlyByThePort.Count);
        Assert.Contains("a piece short", keptOnlyByThePort);
        Assert.Contains("no potions", keptOnlyByThePort);
    }
}
