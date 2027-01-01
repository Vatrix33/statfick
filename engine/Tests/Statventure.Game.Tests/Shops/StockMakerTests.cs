using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// What the port's shops do on purpose unlike the old ones (GM6 step A3; Docs/Game/Towns.md: GM6-3, GM6-8, GM6-14, GM6-P5,
/// GM6-P7, GM6-P9, fault 18), and what the old results don't show: a settlement's own offers from both kinds of record, and the
/// stocks as a save holds them.
/// </summary>
public class StockMakerTests
{
    const string Camping = "consumable-camping-supplies";

    static StockMaker Shops => OldTowns.Shops;
    static ShopSettlement Castle => OldTowns.Castle;
    static ShopSettlement Town => OldTowns.Town;

    static SettlementStock Make(StockMaker shops, ShopSettlement place, double level, Func<double> random) => shops.StockUp(new(), place, level, 0, random).Settlements[place.Id];

    static ApothecaryStock MakeApothecary(StockMaker shops, ShopSettlement place, double level, Func<double> random) =>
        shops.StockUpApothecary(new(), place, level, [], 0, random).Apothecaries[place.Id];

    // ---- Camping Supplies (GM6-8, GM6-28) ----

    /// <summary>They take one of the shop's places: seven others in a castle city, four in a town.</summary>
    [Theory]
    [InlineData(true, 7, 3, 6)]
    [InlineData(false, 4, 2, 4)]
    public void EveryGeneralStoreHasCampingSuppliesBesideItsDrawnGoods(bool castle, int drawn, int fewest, int most)
    {
        var counts = new SortedSet<int>();
        for (ulong seed = 0; seed < 60; seed++)
        {
            var goods = Make(Shops, castle ? Castle : Town, 1 + seed * 5 % 100, Draws.From(seed).Next).General;
            Assert.Equal(drawn + 1, goods.Select(good => good.Item).Distinct().Count());
            Assert.Equal(drawn + 1, goods.Count);
            Assert.Equal(Camping, goods[^1].Item);
            Assert.All(goods, good => Assert.InRange(good.Quantity, fewest, most));
            counts.Add(goods[^1].Quantity);
        }
        Assert.Equal(Enumerable.Range(fewest, most - fewest + 1), counts);
    }

    /// <summary>Without them the shop would have one kind more, drawn after the others; their count comes after all of theirs.</summary>
    [Fact]
    public void CampingSuppliesTakeTheLastPlace()
    {
        var without = new StockMaker(ItemRulesTests.Rules, OldTowns.Goods with { General = [.. OldTowns.Goods.General.Where(good => good.Id != Camping)] }, OldTowns.OldSettings);
        foreach (var place in new[] { Castle, Town })
        {
            Draws own = Draws.From(7), others = Draws.From(7);
            SettlementStock stock = Make(Shops, place, 40, own.Next), other = Make(without, place, 40, others.Next);
            Assert.Equal((other.Blacksmith.Count, true, true), (stock.Blacksmith.Count, other.Blacksmith.SequenceEqual(stock.Blacksmith), other.Tailor.SequenceEqual(stock.Tailor)));
            Assert.Equal(other.General.SkipLast(1).Select(good => good.Item), stock.General.SkipLast(1).Select(good => good.Item));
            Assert.Equal(StockRules.Between(place.CastleCity ? 3 : 2, place.CastleCity ? 6 : 4, () => own.Taken[^1]), stock.General[^1].Quantity);
        }
    }

    // ---- Each stock and its window (GM6-3, GM6-P5, fault 18) ----

    [Fact]
    public void GoodsLastUntilNoonOrMidnightWhateverHappensElsewhere()
    {
        var random = Draws.From(3);
        var town = Shops.StockUp(new(), Town, 10, 0, random.Next);
        var both = Shops.StockUpApothecary(Shops.StockUp(town, Castle, 10, 700, random.Next), Town, 10, [], 710, random.Next);
        Assert.Same(town.Settlements[Town.Id], both.Settlements[Town.Id]);
        Assert.Equal((2, 1), (both.Settlements.Count, both.Apothecaries.Count));

        // Bought: the last of something. The shelf keeps its place.
        var left = both.Settlements[Town.Id];
        var bought = both.With(Town.Id, left with { Blacksmith = [left.Blacksmith[0] with { Quantity = 0 }, .. left.Blacksmith.Skip(1)] });
        var before = random.Taken.Count;
        Assert.Same(bought, Shops.StockUp(bought, Town, 60, 719.9, random.Next));
        Assert.Same(bought, Shops.StockUpApothecary(bought, Town, 60, ["consumable-antidote"], 719.9, random.Next));
        Assert.Equal(before, random.Taken.Count);

        // Noon: only what is looked at is made again, and belongs to the new window.
        var noon = Shops.StockUp(bought, Town, 60, 720, random.Next);
        Assert.Equal((0, 1), (bought.Settlements[Town.Id].Window, noon.Settlements[Town.Id].Window));
        Assert.All(noon.Settlements[Town.Id].Blacksmith, piece => Assert.Equal(1, piece.Quantity));
        Assert.Same(bought.Settlements[Castle.Id], noon.Settlements[Castle.Id]);
        Assert.Same(bought.Apothecaries[Town.Id], noon.Apothecaries[Town.Id]);
        Assert.Same(noon, Shops.StockUp(noon, Town, 60, 1439, random.Next));
        var apothecary = Shops.StockUpApothecary(noon, Town, 60, [], 1439, random.Next);
        Assert.Equal(1, apothecary.Apothecaries[Town.Id].Window);
        Assert.Same(noon.Settlements[Town.Id], apothecary.Settlements[Town.Id]);

        // The clock turned back, as Dev Mode can: other goods, as in the old game.
        Assert.Equal(0, Shops.StockUp(noon, Town, 60, 100, random.Next).Settlements[Town.Id].Window);
    }

    [Fact]
    public void ShelvesThatCantBeFilledStayAsTheyAre()
    {
        // Always the same draws: always the same piece, so one lies there and thirty-nine tries later the forge gives up.
        var same = Draws.Always(0.5);
        var stocks = Shops.StockUp(new(), Town, 10, 0, same.Next);
        var stock = stocks.Settlements[Town.Id];
        Assert.Equal((2, 1), (stock.Blacksmith.Count, stock.Tailor.Count));
        var forge = ItemRulesTests.Rules.Forge;
        var one = Draws.Always(0.5);
        forge.Generate(new() { Level = 10, CasterShare = 0 }, one.Next);
        var weapon = one.Taken.Count;
        forge.GenerateArmor(new() { Level = 10 }, one.Next);
        var armour = one.Taken.Count - weapon;
        Assert.Equal((3 * 10 + 10) * weapon + (3 * 10 + 10) * armour + (4 * 10 + 10) * armour + 4 * 2 + 5, same.Taken.Count);

        var before = same.Taken.Count;
        Assert.Same(stocks, Shops.StockUp(stocks, Town, 10, 0, same.Next));
        // Nothing to sell at all is no other.
        var empty = new StockMaker(ItemRulesTests.Rules, new());
        var bare = empty.StockUpApothecary(stocks, Town, 10, [], 0, same.Next);
        Assert.Equal(new ApothecaryStock(), bare.Apothecaries[Town.Id]);
        Assert.Same(bare, empty.StockUpApothecary(bare, Town, 10, [], 0, same.Next));
        Assert.Equal(before, same.Taken.Count);
    }

    /// <summary>Two pieces that differ only in a hidden part have one name, and only one of them is on a shelf.</summary>
    [Fact]
    public void NoTwoPiecesOfAShelfHaveOneName()
    {
        string Id(SettlementStock stock, int at) => stock.Tailor[at].Item;
        for (ulong seed = 0; seed < 150; seed++)
        {
            var stock = Make(Shops, Castle, 1, Draws.From(seed).Next);
            Assert.Equal(6, Enumerable.Range(0, 6).Select(at => ItemRulesTests.Rules.Get(Id(stock, at))!.Name).Distinct().Count());
        }
    }

    // ---- The Magic Tower's spells and the Health and Mana Potions, where the old results hit no edge ----

    [Theory]
    [InlineData(5, "one", 0.5, 0.5, 0.1)] // no higher spell
    [InlineData(5, "two", 0.5, 0.5, 0.099, 0.5, 0.5)] // one time in ten the last is one from ten levels above
    [InlineData(85, "nine", 0.5, 0.5, 0.0, 0.5, 0.5, 0.03)] // of the tenth tier only three times in a hundred of these
    [InlineData(85, "ten", 0.5, 0.5, 0.0, 0.5, 0.5, 0.029)]
    [InlineData(95, "nine", 0.5, 0.5)] // nothing is higher
    public void AHigherSpellIsRareAndATenthTierOneHardlyEver(double level, string expected, params double[] numbers)
    {
        ShopSpell[] spells = level < 10 ? [new("one", 1), new("two", 2), new("three", 3)] : [new("nine", 9), new("ten", 10)];
        var draws = Draws.Of(numbers);
        Assert.Equal([expected], new StockMaker(ItemRulesTests.Rules, new() { Spells = spells }).DrawSpells(1, level, draws.Next).Select(spell => spell.Id));
        Assert.Equal(numbers.Length, draws.Taken.Count);
    }

    [Fact]
    public void HealthPotionsStandBeforeManaPotionsWhateverTheDatasOrder()
    {
        var turned = new StockMaker(ItemRulesTests.Rules, OldTowns.Goods with { ResourcePotions = [.. OldTowns.Goods.ResourcePotions.Reverse()] });
        Assert.Equal(Shops.AlwaysAtApothecary(100), turned.AlwaysAtApothecary(100));
    }

    // ---- The region's ingredients (GM6-14, GM6-P9) ----

    [Fact]
    public void AnApothecarySaysHowManyRarerIngredientsItReallyHas()
    {
        // The Alder Vale has three, a castle city would sell five; a town sells three; a region left out of the table has none.
        Assert.Equal(3, Shops.RarerIngredients(MakeApothecary(Shops, Castle, 20, Draws.From(1).Next)));
        Assert.Equal(3, Shops.RarerIngredients(MakeApothecary(Shops, Town, 20, Draws.From(1).Next)));
        var mirrormere = MakeApothecary(Shops, OldTowns.Settlements["lakespire"], 20, Draws.From(1).Next);
        Assert.Equal((20, 5), (mirrormere.Ingredients.Count, Shops.RarerIngredients(mirrormere)));
        // One that is sold out still counts: its row stays.
        Assert.Equal(5, Shops.RarerIngredients(mirrormere with { Ingredients = [.. mirrormere.Ingredients.Select(entry => entry with { Quantity = 0 })] }));
        var elsewhere = MakeApothecary(Shops, new("deepgarden", "a-new-region", true), 20, Draws.From(1).Next);
        Assert.Equal((15, 0), (elsewhere.Ingredients.Count, Shops.RarerIngredients(elsewhere)));
    }

    [Fact]
    public void TheRegionsIngredientsAreTheTablesAlone()
    {
        var table = new Dictionary<string, IReadOnlyList<string>> { [Town.RegionId] = ["ingredient-dragon-blood", "ingredient-nobody-knows", "ingredient-meadowmint", "ingredient-imp-horn"] };
        var shops = new StockMaker(ItemRulesTests.Rules, OldTowns.Goods with { RegionIngredients = table });
        var stock = MakeApothecary(shops, Town, 20, Draws.From(1).Next);
        // The common one is there already, and an unknown one is nothing.
        Assert.Equal(["ingredient-imp-horn", "ingredient-dragon-blood"], stock.Ingredients.Skip(15).Select(entry => entry.Item));
        Assert.Equal(1, stock.Ingredients.Count(entry => entry.Item == "ingredient-meadowmint"));
    }

    // ---- A settlement's own offers ----

    [Fact]
    public void ASettlementsOwnOffersComeFromBothKindsOfRecord()
    {
        var ravenwatch = OldTowns.Settlements["ravenwatch"];
        var offer = Assert.Single(ShopOffers.In(ItemRulesTests.Rules, ravenwatch));
        Assert.Equal(new ShopOffer("bloody-mary", true, new("duskpine-forest", "ravenwatch", "key-item-blood-crystal", 5)), offer);
        Assert.Empty(ShopOffers.In(ItemRulesTests.Rules, ravenwatch with { RegionId = "alder-vale" }));
        Assert.Empty(ShopOffers.In(ItemRulesTests.Rules, ravenwatch with { Id = "alderkeep" }));

        // No artifact of the game has an offer; a mod's can: a plain one, and a masterwork one, which is made at the hero's level.
        using var scratch = new ScratchFolder();
        var assets = Path.Combine(RaceOracle.Engine, "Assets", "Data");
        const string folder = "data/items/artifacts";
        Directory.CreateDirectory(scratch["overlay/" + folder]);
        void Offer(string id)
        {
            var artifact = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, folder, id + ".json")))!.AsObject();
            artifact["$types"]!["item.shop-offer"] = 1;
            artifact["shopOffer"] = new JsonObject { ["regionId"] = Town.RegionId, ["settlementId"] = Town.Id, ["costItemId"] = "key-item-blood-crystal", ["costQuantity"] = 2 };
            File.WriteAllText(Path.Combine(scratch["overlay/" + folder], id + ".json"), artifact.ToJsonString());
        }
        var artifacts = ItemRulesTests.Rules.Catalogue.Artifacts;
        var (plain, levelled) = (artifacts.First(artifact => !artifact.Value.Levelled).Key, artifacts.First(artifact => artifact.Value.Levelled).Key);
        Offer(plain);
        Offer(levelled);
        using var data = new VirtualFileSystem([Mount.Folder(assets), Mount.Folder(scratch["overlay"])]);
        var rules = ItemRules.Load(data);
        Assert.Equal([(plain, false, 2.0), (levelled, false, 2.0)], ShopOffers.In(rules, Town).Select(o => (o.Id, o.Masterwork, o.Terms.CostQuantity)).OrderBy(o => o.Id == levelled));

        // They take places of the armour, before everything else.
        var stock = Make(new StockMaker(rules, OldTowns.Goods), Town, 33, Draws.From(5).Next);
        Assert.Equal(6, stock.Blacksmith.Count);
        Assert.Equal([plain, levelled + "-lv33"], stock.Blacksmith.Take(2).Select(entry => entry.Item).OrderBy(id => id != plain));
        Assert.Equal((3, 1), (stock.Blacksmith.Count(entry => entry.Item.StartsWith("weapon-", StringComparison.Ordinal)), stock.Blacksmith.Count(entry => entry.Item.StartsWith("armor-", StringComparison.Ordinal))));
        Assert.All(stock.Blacksmith, entry => Assert.NotNull(rules.Get(entry.Item)));
    }

    // ---- From the items' records (step A2's) ----

    [Fact]
    public void TheItemsRecordsGiveTheOldGamesLists()
    {
        var goods = ShopGoods.Of(ItemRulesTests.Rules.Catalogue, SpellDataTests.Committed());
        Assert.Equal(OldTowns.Goods.General, goods.General);
        Assert.Equal(OldTowns.Goods.Potions, goods.Potions);
        Assert.Equal(OldTowns.Goods.ResourcePotions, goods.ResourcePotions);
        Assert.Equal(OldTowns.Goods.Ingredients, goods.Ingredients);
        Assert.Equal(OldTowns.Goods.Recipes, goods.Recipes);
        Assert.Equal((9, 52, 10, 56, 62), (goods.General.Count, goods.Potions.Count, goods.ResourcePotions.Count, goods.Ingredients.Count, goods.Recipes.Count));
        // The spells are the new ones (GM7-P17), each as the game has it: until their parts are made there is none (GM7 steps A5 and A6). The seven kept ones are creatures' own.
        Assert.Equal(SpellDataTests.Committed().Spells.Where(spell => spell.Value.InShops && SpellDataTests.Committed().HasCreaturesOf(spell.Value)).Select(spell => new ShopSpell(spell.Key, spell.Value.Tier)), goods.Spells);
        Assert.DoesNotContain(goods.Spells, spell => OldSpells.Kept.Contains(spell.Id));
    }

    // ---- In a save ----

    /// <summary>Two settlements' goods, for the record fixtures too.</summary>
    internal static ShopStocks Stocked
    {
        get
        {
            var random = Draws.From(2026);
            var stocks = Shops.StockUp(new(), Castle, 45, 5000, random.Next);
            return Shops.StockUpApothecary(Shops.StockUp(stocks, Town, 45, 5100, random.Next), Town, 45, [], 5100, random.Next);
        }
    }

    [Fact]
    public void StocksComeBackFromASaveAsTheyWere()
    {
        var stocks = Stocked;
        foreach (var read in new[] { RecordSerializer.FromBinary<ShopStocks>(RecordSerializer.ToBinary(stocks)), RecordSerializer.FromJson<ShopStocks>(RecordSerializer.ToJsonUtf8(typeof(ShopStocks), stocks)) })
        {
            Assert.Equal(stocks, read);
            Assert.Equal(stocks.GetHashCode(), read.GetHashCode());
            Assert.Same(read, Shops.StockUp(read, Town, 45, 5100, () => throw new InvalidOperationException("no draw")));
        }
        // Equal is every shelf, count and window.
        var town = stocks.Settlements[Town.Id];
        var herbs = stocks.Apothecaries[Town.Id];
        Assert.All(new[]
        {
            town with { Window = 0 }, town with { Blacksmith = [] }, town with { Tailor = [.. town.Tailor.Reverse()] }, town with { General = [town.General[0] with { Quantity = 0 }, .. town.General.Skip(1)] },
            town with { Tower = town.Tailor }, town with { Spells = ["ember"] },
        }, changed => Assert.NotEqual(stocks, stocks.With(Town.Id, changed)));
        Assert.All(new[] { herbs with { Window = 0 }, herbs with { Potions = [] }, herbs with { Ingredients = [] }, herbs with { Recipes = [] } },
            changed => Assert.NotEqual(stocks, stocks.With(Town.Id, changed)));
        Assert.NotEqual(stocks, stocks with { Apothecaries = new Dictionary<string, ApothecaryStock>() });
    }
}
