using System.Collections;
using System.Reflection;
using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// What a save keeps of the towns (<see cref="TownState"/>, GM6 step A8): written and read again in both forms, a visit gone on with after
/// it, and what is wrong in it corrected.
/// </summary>
public class TownStateTests
{
    static readonly ItemRules Items = ItemRulesTests.Rules;
    static readonly StockMaker Shops = OldTowns.Shops;
    static readonly AlchemyRules Alchemy = new(Items);
    static readonly TradeRules Trade = new(Items);

    /// <summary>Two settlements' goods, recipes bought and every count, each another; for the record fixtures too.</summary>
    internal static TownState Visited => new()
    {
        Stocks = StockMakerTests.Stocked, Recipes = ["consumable-draught-of-vigor", "consumable-antidote"],
        ItemsSold = 41, PotionsBrewed = 12, ItemsReforged = 7, BowsReforged = 3, Institute = MagicShopsTests.Stocked,
    };

    static TownState Binary(TownState state) => RecordSerializer.FromBinary<TownState>(RecordSerializer.ToBinary(state));
    static TownState Json(TownState state) => RecordSerializer.FromJson<TownState>(RecordSerializer.ToJsonUtf8(typeof(TownState), state));

    [Fact]
    public void ASaveGivesItBackAsItWas()
    {
        foreach (var state in new[] { new TownState(), Visited })
            foreach (var read in new[] { Binary(state), Json(state) })
            {
                Assert.Equal(state, read);
                Assert.Equal(state.GetHashCode(), read.GetHashCode());
                Assert.Same(read, read.Corrected(Items));
            }
        Assert.Equal(new ReforgeCounts(7, 3), Visited.Reforged);
        Assert.Equal(Visited, (Visited with { ItemsReforged = 0, BowsReforged = 0 }).With(new ReforgeCounts(7, 3)));
    }

    // ---- No field forgotten ----

    /// <summary>
    /// Every field of the state and of the goods in it, changed alone: the state is another then, a save gives the change back, and
    /// opening the game leaves it. A field added later is found by itself; a kind of value the test doesn't know fails.
    /// </summary>
    [Fact]
    public void NoFieldIsForgotten()
    {
        var fields = new List<string>();
        foreach (var changed in Changed(Visited, "town.state"))
        {
            var (name, state) = (changed.Name, (TownState)changed.Value);
            fields.Add(name);
            Assert.True(state != Visited, $"{name}: a change of it isn't seen");
            Assert.True(Binary(state) == state && Json(state) == state, $"{name}: a save doesn't give it back");
            Assert.True(state.Corrected() == state, $"{name}: lost as the game is opened");
        }
        Assert.Equal(["town.state.Stocks.Settlements: gone", "town.state.Stocks.Settlements: the first.Window", "town.state.Stocks.Settlements: the first.Blacksmith: gone"], fields.Take(3));
        Assert.Equal(37, fields.Count);
    }

    // Each way to change one field of a record: its number, its text, a list's entries or their fields, a dictionary's.
    static IEnumerable<(string Name, object Value)> Changed(object record, string name)
    {
        foreach (var field in record.GetType().GetProperties().Where(field => field.GetCustomAttribute<FieldAttribute>() is not null))
            foreach (var (what, value) in ChangedValue(field.GetValue(record)!, $"{name}.{field.Name}"))
            {
                var copy = record.GetType().GetMethod("<Clone>$")!.Invoke(record, null)!;
                field.SetValue(copy, value);
                yield return (what, copy);
            }
    }

    static IEnumerable<(string Name, object Value)> ChangedValue(object value, string name)
    {
        switch (value)
        {
            case int number:
                yield return (name, number + 1);
                break;
            case string text:
                yield return (name, text + "-other");
                break;
            case IReadOnlyList<string> ids:
                yield return ($"{name}: one more", ids.Append("another").ToList());
                break;
            case IDictionary entries:
            {
                object With(object? first)
                {
                    var copy = (IDictionary)Activator.CreateInstance(value.GetType())!;
                    foreach (DictionaryEntry entry in entries)
                        if (copy.Count > 0 || first is not null)
                            copy[entry.Key] = copy.Count == 0 ? first : entry.Value;
                        else
                            first = entry.Value; // left out
                    return copy;
                }
                yield return ($"{name}: gone", Activator.CreateInstance(value.GetType())!);
                foreach (var (what, one) in Changed(entries.Values.Cast<object>().First(), $"{name}: the first"))
                    yield return (what, With(one));
                break;
            }
            case IReadOnlyList<ShopEntry> shelf:
                yield return ($"{name}: gone", new List<ShopEntry>());
                foreach (var (what, one) in shelf.Count == 0 ? [] : Changed(shelf[0], $"{name}: the first"))
                    yield return (what, shelf.Skip(1).Prepend((ShopEntry)one).ToList());
                break;
            case not null when value.GetType().GetCustomAttribute<RecordAttribute>() is not null:
                foreach (var one in Changed(value, name))
                    yield return one;
                break;
            default:
                throw new InvalidOperationException($"{name}: how to change a {value?.GetType()} isn't known here");
        }
    }

    // ---- Going on after a save ----

    /// <summary>A party that goes from shop to shop, with its draws; <see cref="Save"/> stands for closing the game and opening it again.</summary>
    sealed class Party(Func<TownState, TownState>? save, ulong seed)
    {
        public ActorSheet Hero = new() { Level = 45, Purse = new() { Platinum = 900 }, Gear = new() };
        public TownState State = new();
        public readonly Draws Draws = Draws.From(seed);
        public readonly List<string> Said = [];

        public void Save() => State = save?.Invoke(State) ?? State;

        public void Visit(ShopSettlement place, double minutes)
        {
            State = State with { Stocks = Shops.StockUp(State.Stocks, place, Hero.Level, minutes, Draws.Next).Current(minutes) };
            Save();
            State = State with { Stocks = Shops.StockUpApothecary(State.Stocks, place, Hero.Level, Alchemy.Known(State.Recipes), minutes, Draws.Next).Current(minutes) };
            Save();
            foreach (var (shop, shelf) in new[] { (ShopKind.Blacksmith, State.Stocks.Settlements[place.Id].Blacksmith), (ShopKind.General, State.Stocks.Settlements[place.Id].General), (ShopKind.Apothecary, State.Stocks.Apothecaries[place.Id].Ingredients) })
                foreach (var good in shelf.Take(4))
                {
                    var bought = Trade.Buy(shop, place.Id, good.Item, Hero, State.Stocks, TradeBonuses.None);
                    (Hero, State) = (bought.Hero, State with { Stocks = bought.Stocks });
                    Said.Add(bought.Message);
                    Save();
                }
            if (Alchemy.Offered(State.Stocks.Apothecaries[place.Id], State.Recipes) is [var recipe, ..])
            {
                var lesson = Alchemy.Learn(place.Id, recipe, Hero, State.Recipes, State.Stocks, TradeBonuses.None);
                (Hero, State) = (lesson.Hero, State with { Recipes = lesson.Learned });
                Said.Add(lesson.Message);
                Save();
            }
            var sale = Trade.Sell(ShopKind.Blacksmith, Hero, Trade.SellableIn(ShopKind.Blacksmith, Hero).Take(1), TradeBonuses.None);
            (Hero, State) = (sale.Hero, State with { ItemsSold = State.ItemsSold + sale.Count });
            Said.Add(sale.Message);
            Save();
        }
    }

    /// <summary>Two parties with the same draws, one of which closes the game after everything it does: they see the same goods, buy the same and count the same, to the last draw.</summary>
    [Fact]
    public void AGameOpenedAgainGoesOnAsIfItHadNeverBeenClosed()
    {
        // Through 40 hours: in and out of two settlements in one window, and back when others have passed.
        (string Place, double Minutes)[] way = [("millhaven", 480), ("alderkeep", 600), ("millhaven", 719), ("millhaven", 720), ("stonefoot", 1000), ("alderkeep", 1439), ("alderkeep", 2900), ("millhaven", 2901)];
        Party stays = new(null, 7), binary = new(state => Binary(state).Corrected(Items), 7), json = new(state => Json(state).Corrected(Items), 7);
        var sizes = new List<int>();
        foreach (var (place, minutes) in way)
        {
            foreach (var party in new[] { stays, binary, json })
                party.Visit(OldTowns.Settlements[place], minutes);
            sizes.Add(stays.State.Stocks.Settlements.Count);
            foreach (var party in new[] { binary, json })
            {
                Assert.Equal(stays.State, party.State);
                Assert.Equal(stays.Hero, party.Hero);
                Assert.Equal(stays.Said, party.Said);
                Assert.Equal(stays.Draws.Taken.Count, party.Draws.Taken.Count);
            }
        }
        Assert.Equal((8, 8), (stays.State.ItemsSold, stays.State.Recipes.Count));
        Assert.Contains(stays.Said, said => said.EndsWith("is sold out.", StringComparison.Ordinal));
        // The goods of a window that is over are in no save.
        Assert.Equal([1, 2, 2, 1, 2, 3, 1, 2], sizes);
    }

    // ---- The old game's own saves ----

    static IReadOnlyList<ShopEntry> Shelf(JsonElement stock, string shelf) => !stock.TryGetProperty(shelf, out var entries) || entries.ValueKind != JsonValueKind.Array ? []
        : [.. entries.EnumerateArray().Select(entry => new ShopEntry { Item = entry[0].GetString()!, Quantity = (int)Math.Floor(entry[1].GetDouble()) })];

    static IReadOnlyList<string> Ids(JsonElement stock, string name) => stock.TryGetProperty(name, out var ids) ? [.. ids.EnumerateArray().Select(id => id.GetString()!)] : [];

    static ShopStocks Stocks(string place, JsonElement stock, int window = 0) => new ShopStocks()
        .With(place, new SettlementStock { Window = window, Blacksmith = Shelf(stock, "blacksmith"), Tailor = Shelf(stock, "tailor"), General = Shelf(stock, "general"), Tower = Shelf(stock, "tower"), Spells = Ids(stock, "spells") })
        .With(place, new ApothecaryStock { Window = window, Potions = Shelf(stock, "potions"), Ingredients = Shelf(stock, "ingredients"), Recipes = Ids(stock, "recipes") });

    /// <summary>
    /// Fault T 1: the old game lost the Tailor's shelf as it was opened, and so made all goods but the Apothecary's anew. Its visits
    /// that open the game again, from the shelves they began with: here they are the same after it, with no draw.
    /// </summary>
    [Fact]
    public void GoodsLastThroughAnOpenedSave()
    {
        var (opened, anew) = (0, 0);
        foreach (var (input, output) in new[] { "town-trade", "town-anvil", "town-brewing" }.SelectMany(module => OldGameReference.Load(module).Cases))
        {
            var actions = input.TryGetProperty("actions", out var all) ? all.EnumerateArray().ToList() : [];
            var at = actions.FindIndex(action => action.GetProperty("do").GetString() == "load");
            if (at < 0)
                continue;
            opened++;
            var steps = output.GetProperty("steps").EnumerateArray().ToList();
            Assert.Equal(JsonValueKind.Null, steps[at].GetProperty("stock").GetProperty("tailor").ValueKind);
            if (steps[at + 1].TryGetProperty("draws", out _))
                anew++;
            var place = OldTowns.Settlements[input.GetProperty("place")[1].GetString()!];
            var recipes = steps.Take(at).Where(step => step.TryGetProperty("recipes", out _)).Select(step => Ids(step, "recipes")).LastOrDefault() ?? [];
            var state = new TownState { Stocks = Stocks(place.Id, output.GetProperty("start").GetProperty("stock")), Recipes = [.. recipes.Where(recipe => !Items.Catalogue.Recipes[recipe].KnownFromStart)] };
            var read = Json(state).Corrected(Items);
            Assert.Equal(state, read);
            Assert.Same(read.Stocks, Shops.StockUp(read.Stocks, place, 20, 600, () => throw new InvalidOperationException("no draw")));
            Assert.Same(read.Stocks, Shops.StockUpApothecary(read.Stocks, place, 20, [], 600, () => throw new InvalidOperationException("no draw")));
        }
        Assert.Equal((5, 3), (opened, anew));
    }

    /// <summary>
    /// The old game's saved shelves that are whole or broken in one way: what is broken is mended here, one entry at a time, where the
    /// old game made all goods anew. What it kept stays as it is.
    /// </summary>
    [Fact]
    public void ABrokenShelfLosesOnlyWhatIsBroken()
    {
        var (mended, kept) = (new List<string>(), new List<string>());
        foreach (var (input, output) in new[] { "town-stock", "town-apothecary" }.SelectMany(module => OldGameReference.Load(module).Cases).Where(one => one.Input.TryGetProperty("kept", out _)))
        {
            var name = input.GetProperty("kept").GetString()!;
            var place = input.GetProperty("place")[1].GetString()!;
            var before = Stocks(place, input.GetProperty("stock"));
            var after = before.Corrected(Items);
            var theyKept = output.GetProperty("kept").GetBoolean() || input.TryGetProperty("later", out _);
            if (ReferenceEquals(before, after))
            {
                if (!theyKept)
                    kept.Add(name);
                continue;
            }
            Assert.False(theyKept, name);
            var (gone, changed) = (Entries(before, place).Except(Entries(after, place)).ToList(), Entries(after, place).Except(Entries(before, place)).ToList());
            mended.Add($"{name}: {Entries(before, place).Count() - Entries(after, place).Count()} gone, {string.Join(", ", gone)}{(changed.Count > 0 ? " -> " : "")}{string.Join(", ", changed)}");
        }
        Assert.Equal(
        [
            "a Health Potion among them: 1 gone, consumable-potion-of-health×1",
            "a potion among the ingredients: 1 gone, consumable-antidote×1",
            "a potion at the General Store: 1 gone, consumable-antidote×1",
            "a recipe nobody knows: 1 gone, consumable-tripwire",
            "a robe at the Blacksmith's: 1 gone, armor-forged-robe-20-olsth-olraw-bblin-s0×1",
            "a staff at the Blacksmith's: 1 gone, weapon-forged-staff-20-eleme1-ctbir-elcyn×1",
            "a sword at the Tailor's: 1 gone, weapon-forged-longsword-20-abdam-hfoak-hfque-s0×1",
            "a trap among them: 1 gone, consumable-tripwire×1",
            "an item nobody knows: 1 gone, consumable-nothing×1",
            "another region's offer: 1 gone, weapon-masterwork-bloody-mary-20-bbmyt-abrei-rtrei-s0×1",
            "less than none: 0 gone, consumable-sentry-trap×-1 -> consumable-sentry-trap×0",
            "less than none: 0 gone, consumable-titans-draught×-1 -> consumable-titans-draught×0",
            "the same piece twice: 1 gone, ",
        ], mended.Order(StringComparer.Ordinal));
        // Whole numbers are all a record holds; a short or an empty shelf stays (GM6-P5); more than a shop would have harms nobody.
        Assert.Equal(["a piece short", "armour in a weapon's place", "half an ingredient", "half an item", "more goods than a castle city has", "more goods than a town has",
            "no Tailor's shelf", "no potions", "no spells", "two of one weapon"], kept.Order(StringComparer.Ordinal));

        static IEnumerable<string> Entries(ShopStocks stocks, string place) =>
            new[] { stocks.Settlements[place].Blacksmith, stocks.Settlements[place].Tailor, stocks.Settlements[place].General, stocks.Settlements[place].Tower, stocks.Apothecaries[place].Potions, stocks.Apothecaries[place].Ingredients }
                .SelectMany(shelf => shelf).Select(entry => $"{entry.Item}×{entry.Quantity}").Concat(stocks.Settlements[place].Spells).Concat(stocks.Apothecaries[place].Recipes);
    }

    // ---- What is corrected ----

    /// <summary>Whatever a shop anywhere can have is left alone, at every level.</summary>
    [Fact]
    public void NoGoodsThatWereMadeAreCorrected()
    {
        var draws = Draws.From(11);
        foreach (var place in OldTowns.Settlements.Values)
            foreach (var level in new[] { 1, 20, 45, 80, 100, 200 })
            {
                var stocks = Shops.StockUpApothecary(Shops.StockUp(new(), place, level, 0, draws.Next), place, level, [], 0, draws.Next);
                Assert.Same(stocks, stocks.Corrected(Items));
                Assert.Same(stocks, stocks.Corrected());
            }
    }

    [Fact]
    public void WhatIsWrongInTheCountsAndRecipesIsPutRight()
    {
        var wrong = new TownState { Recipes = ["", "consumable-antidote", "a-mods-recipe", "consumable-antidote"], ItemsSold = -1, PotionsBrewed = -2, ItemsReforged = 2, BowsReforged = 5 };
        // A recipe whose mod is gone stays; there can't be more bows than reforges.
        Assert.Equal(new TownState { Recipes = ["consumable-antidote", "a-mods-recipe"], ItemsReforged = 2, BowsReforged = 2 }, wrong.Corrected(Items));
        Assert.Equal(new TownState(), new TownState { ItemsReforged = -4, BowsReforged = -4 }.Corrected());
        Assert.Equal(new TownState { ItemsReforged = 4 }, new TownState { ItemsReforged = 4, BowsReforged = -1 }.Corrected());
        // And the goods with them, by the data.
        ShopStocks goods = new ShopStocks().With("millhaven", new SettlementStock { General = [new() { Item = "a-mods-trap", Quantity = -1 }] });
        Assert.Equal(goods.Corrected(Items), new TownState { Stocks = goods }.Corrected(Items).Stocks);
        Assert.Empty(new TownState { Stocks = goods }.Corrected(Items).Stocks.Settlements["millhaven"].General);
        Assert.Equal(0, new TownState { Stocks = goods }.Corrected().Stocks.Settlements["millhaven"].General[0].Quantity);
    }

    [Fact]
    public void AShelfHoldsOnlyWhatCanLieOnIt()
    {
        static ShopEntry Good(string id, int quantity = 1) => new() { Item = id, Quantity = quantity };
        var made = Shops.StockUp(new(), OldTowns.Settlements["ravenwatch"], 45, 0, Draws.From(5).Next);
        var mary = made.Settlements["ravenwatch"].Blacksmith[0];
        Assert.Equal("ravenwatch", Items.Get(mary.Item)!.ShopOffer?.SettlementId);
        // Bloody Mary is Ravenwatch's alone: no saved shelf brings it to another settlement, nor to another shop.
        Assert.Same(made, made.Corrected(Items));
        Assert.Empty(new ShopStocks().With("millhaven", new SettlementStock { Blacksmith = [mary] }).Corrected(Items).Settlements["millhaven"].Blacksmith);
        Assert.Equal(new SettlementStock(), new ShopStocks().With("ravenwatch", new SettlementStock { Tailor = [mary], General = [mary], Tower = [mary] }).Corrected(Items).Settlements["ravenwatch"]);

        // Without the data only what is wrong by itself: an empty id, the second of two, less than none.
        var broken = new ShopStocks().With("nowhere", new SettlementStock { General = [Good(""), Good("consumable-tripwire", -3), Good("a-mods-trap", 2), Good("consumable-tripwire", 4)], Spells = ["ember", "", "ember", "frost"] });
        var alone = broken.Corrected().Settlements["nowhere"];
        Assert.Equal([Good("consumable-tripwire", 0), Good("a-mods-trap", 2)], alone.General);
        Assert.Equal(["ember", "frost"], alone.Spells);
        // With it the mod's goods go too; its settlement stays, and its spells (GM7 knows them).
        var known = broken.Corrected(Items).Settlements["nowhere"];
        Assert.Equal([Good("consumable-tripwire", 0)], known.General);
        Assert.Equal(["ember", "frost"], known.Spells);
        // A tower has staffs and wands alone.
        Assert.Equal([Good(ShopWindow.Forged("staff", 1))], new ShopStocks().With("nowhere", new SettlementStock { Tower = [Good(ShopWindow.Dagger), Good(ShopWindow.Forged("staff", 1))] }).Corrected(Items).Settlements["nowhere"].Tower);
        // An artifact is the General Store's to buy, not to have.
        Assert.Empty(new ShopStocks().With("nowhere", new SettlementStock { General = [Good(ShopWindow.Crown)] }).Corrected(Items).Settlements["nowhere"].General);

        var herbs = new ShopStocks().With("nowhere", new ApothecaryStock { Recipes = ["consumable-antidote", "a-mods-recipe", "consumable-antidote", ""] });
        Assert.Equal(["consumable-antidote", "a-mods-recipe"], herbs.Corrected().Apothecaries["nowhere"].Recipes);
        Assert.Equal(["consumable-antidote"], herbs.Corrected(Items).Apothecaries["nowhere"].Recipes);
    }

    /// <summary>What no shop sells lies on no shelf, though the shops would buy it: the masterworks nobody offers (clothes, wands and staffs among them) and an Outlaw's work.</summary>
    [Fact]
    public void WhatIsOnlyFoundLiesOnNoShelf()
    {
        var (forge, draws) = (Items.Forge, Draws.From(21));
        List<ForgeSpec> found = [.. forge.Tables.Masterworks.Where(one => one.Value.ShopOffer is null).Select(one => forge.GenerateMasterwork(one.Key, 45, draws.Next)!),
            .. Enumerable.Range(0, 400).Select(_ => forge.Generate(new() { Level = 30, Source = "loot" }, draws.Next)).Where(spec => spec.Parts[0]!.Maker == "outlaw").Take(5)];
        var pieces = found.Select(spec => Items.Get(forge.Encode(spec))!).ToList();
        Assert.Equal((true, true, true), (pieces.Any(piece => piece.Type == "clothing"), pieces.Any(piece => piece.Type is "magic-wand" or "spell-staff"), pieces.Any(piece => piece.ForgedSpec!.Masterwork is null)));
        IReadOnlyList<ShopEntry> shelf = [.. pieces.Select(piece => new ShopEntry { Item = piece.Id, Quantity = 1 })];
        var stocks = new ShopStocks().With("nowhere", new SettlementStock { Blacksmith = shelf, Tailor = shelf, Tower = shelf });
        Assert.Same(stocks, stocks.Corrected());
        Assert.Equal(new SettlementStock(), stocks.Corrected(Items).Settlements["nowhere"]);
    }

    [Fact]
    public void OnlyTheGoodsOfThisWindowAreCurrent()
    {
        var (old, now) = (new SettlementStock { Window = 6, Spells = ["old"] }, new SettlementStock { Window = 7, Spells = ["now"] });
        var stocks = new ShopStocks().With("a", old).With("b", now).With("a", new ApothecaryStock { Window = 7 }).With("b", new ApothecaryStock { Window = 6 });
        var current = stocks.Current(7 * 720);
        Assert.Equal(["b"], current.Settlements.Keys);
        Assert.Equal(["a"], current.Apothecaries.Keys);
        Assert.Same(current, current.Current(8 * 720 - 0.1));
        Assert.Equal(new ShopStocks(), current.Current(8 * 720));
        // Another length of the window, and only an Apothecary's that is over.
        Assert.Same(current, current.Current(7 * 360, 360));
        Assert.Equal(["a"], current.With("c", new ApothecaryStock { Window = 6 }).Current(7 * 720).Apothecaries.Keys);
        Assert.Equal(["b"], current.With("c", old).Current(7 * 720).Settlements.Keys);
        // A clock turned back: they are of a time to come, and gone too.
        Assert.Equal(new ShopStocks(), current.Current(6 * 720));
    }
}
