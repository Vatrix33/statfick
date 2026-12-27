using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Shops;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;
using static Statventure.Game.Tests.SpellLearningTests;

namespace Statventure.Game.Tests;

/// <summary>
/// The Magic Tower's and the Institute's counters (<see cref="MagicShops"/>) and the Institute's shelves (<see cref="InstituteStock"/>, <see cref="StockMaker.StockUpInstitute"/>; GM7
/// step A19): what the port does unlike the old ones, and what their visits (<see cref="OldMagicShopTests"/>) don't show.
/// </summary>
public class MagicShopsTests
{
    const string Bolt = "fire-bolt-fire-damage", Keep = "alderkeep";

    static readonly ItemRules Items = ItemRulesTests.Rules;
    static readonly SpellCatalogue Spells = new(New);
    static readonly StockMaker Shops = new(Items, ShopGoods.Of(Items.Catalogue, Spells));
    static readonly MagicShops Tower = new(Items, Spells, MagicPlace.Tower, Keep), Institute = new(Items, Spells, MagicPlace.Institute);

    static Func<double> NoDraw => () => throw new InvalidOperationException("no draw");

    /// <summary>The Institute's goods at level 45, for the record fixtures too.</summary>
    internal static InstituteStock Stocked => OldTowns.Shops.StockUpInstitute(null, 45, 5000, Draws.From(7).Next);

    static TownState Visited(int level = 45, ulong seed = 3) =>
        new() { Stocks = Shops.StockUp(new(), OldTowns.Castle, level, 0, Draws.From(seed).Next), Institute = Shops.StockUpInstitute(null, level, 0, Draws.From(seed + 1).Next) };

    static GameItem Orders(TownState state, ActorSheet hero) => Items.Get(Institute.Goods(state, hero).Clothing[^1].Item)!;

    static void Refused(MagicPurchase bought, ActorSheet hero, TownState state, PurchaseRefusal why, string message)
    {
        Assert.Equal((why, message), (bought.Refusal!.Value, bought.Message));
        Assert.Same(hero, bought.Hero);
        Assert.Same(state, bought.State);
    }

    // ---------- The Institute's shelves ----------

    /// <summary>Six staffs and wands, six pieces of clothing, Doctor's Orders and twelve spells, at every level; no shop's opened save takes any of it for wrong.</summary>
    [Fact]
    public void WhatTheInstituteHas()
    {
        var made = 0;
        for (var level = 1; level <= 200; level += level < 100 ? 1 : 25)
            for (ulong seed = 0; seed < 3; seed++)
            {
                var stock = Shops.StockUpInstitute(null, level, 0, Draws.From(seed * 1000 + (ulong)level).Next);
                made++;
                Assert.Equal((6, 7, 12), (stock.Casters.Count, stock.Clothing.Count, stock.Spells.Distinct().Count()));
                Assert.All(stock.Casters.Concat(stock.Clothing), entry => Assert.Equal((1, level), (entry.Quantity, (int)Items.Get(entry.Item)!.ForgedSpec!.Level)));
                Assert.All(stock.Casters, entry => Assert.True(TradeRules.IsCaster(Items.Get(entry.Item)!)));
                Assert.All(stock.Clothing.SkipLast(1), entry => Assert.True(Items.Get(entry.Item) is { ShopAvailable: true } piece && TradeRules.IsClothing(piece) && !InstituteStock.IsDoctorsOrders(piece)));
                // The Institute itself makes the main part of each.
                Assert.All(stock.Casters.Concat(stock.Clothing.SkipLast(1)), entry => Assert.Equal("institute-of-magic", Items.Get(entry.Item)!.ForgedSpec!.Parts[0]!.Maker));
                Assert.True(InstituteStock.IsDoctorsOrders(Items.Get(stock.Clothing[^1].Item)!));
                Assert.Same(stock, stock.Corrected(Items));
                Assert.Same(stock, stock.Corrected());
            }
        Assert.Equal(312, made);
    }

    /// <summary>Goods for twelve hours, as every shop's (GM6-3); no draw while they last, whatever became of them and of the hero.</summary>
    [Fact]
    public void TheGoodsStayForTheirWindow()
    {
        var stock = Shops.StockUpInstitute(null, 45, 1500, Draws.From(1).Next);
        Assert.Equal(2, stock.Window);
        Assert.Same(stock, Shops.StockUpInstitute(stock, 90, 1440, NoDraw));
        Assert.Same(stock, Shops.StockUpInstitute(stock, 1, 2159, NoDraw));
        var sold = stock with { Casters = [], Clothing = [.. stock.Clothing.Select(entry => entry with { Quantity = 0 })], Spells = ["a-lost-mods-spell"] };
        Assert.Same(sold, Shops.StockUpInstitute(sold, 45, 2159, NoDraw));
        var next = Shops.StockUpInstitute(sold, 45, 2160, Draws.From(2).Next);
        Assert.Equal((3, 6, 7, 12), (next.Window, next.Casters.Count, next.Clothing.Count, next.Spells.Count));
        // A window before it, which only a changed save has, is another one too.
        Assert.Equal(1, Shops.StockUpInstitute(stock, 45, 800, Draws.From(2).Next).Window);
    }

    /// <summary>A forge that can't make Doctor's Orders, which only a mod's data does, costs that piece alone.</summary>
    [Fact]
    public void WithoutDoctorsOrdersTheRestIsThere()
    {
        using var mod = new ScratchFolder();
        Directory.CreateDirectory(mod[ForgeNames.MasterworksFolder]);
        File.WriteAllText(mod[$"{ForgeNames.MasterworksFolder}/{InstituteStock.DoctorsOrders}.json"], RecordSerializer.ToJson(Items.Forge.Tables.Masterworks[InstituteStock.DoctorsOrders] with { Shapes = ["robe-body"] }));
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(mod.Root)]);
        var stock = new StockMaker(ItemRules.Load(data), OldTowns.Goods).StockUpInstitute(null, 45, 0, Draws.From(4).Next);
        Assert.Equal((6, 6, 12), (stock.Casters.Count, stock.Clothing.Count, stock.Spells.Count));
    }

    [Fact]
    public void ASavedShelfKeepsWhatCanLieOnIt()
    {
        static ShopEntry Good(string id, int quantity = 1) => new() { Item = id, Quantity = quantity };
        var stock = Stocked;
        ShopEntry staff = stock.Casters[0], robe = stock.Clothing[0], orders = stock.Clothing[^1];
        var sword = Good(Items.Forge.Encode(Items.Forge.Generate(new() { Level = 45, CasterShare = 0 }, Draws.From(1).Next)));
        var mary = Good("weapon-masterwork-bloody-mary-20-bbmyt-abrei-rtrei-s0");
        Assert.NotNull(Items.Get(mary.Item));
        ShopEntry[] mixed = [Good(""), staff, robe, orders, sword, mary, Good("consumable-tripwire"), Good("a-mods-staff"), staff with { Quantity = 3 }];
        var corrected = new InstituteStock { Window = 6, Casters = mixed, Clothing = [.. mixed, robe with { Item = stock.Clothing[1].Item, Quantity = -2 }], Spells = [Bolt, "", "a-mods-spell", Bolt] }.Corrected(Items);
        Assert.Equal(new InstituteStock { Window = 6, Casters = [staff], Clothing = [robe, orders, Good(stock.Clothing[1].Item, 0)], Spells = [Bolt, "a-mods-spell"] }, corrected);
        // Without the data only what is wrong by itself goes.
        corrected = new InstituteStock { Casters = mixed }.Corrected();
        Assert.Equal(mixed[1..^1], corrected.Casters);
    }

    [Fact]
    public void ASaveGivesTheShelvesBack()
    {
        var stock = Stocked;
        foreach (var read in new[] { RecordSerializer.FromBinary<InstituteStock>(RecordSerializer.ToBinary(stock)), RecordSerializer.FromJson<InstituteStock>(RecordSerializer.ToJsonUtf8(typeof(InstituteStock), stock)) })
        {
            Assert.Equal((stock, stock.GetHashCode()), (read, read.GetHashCode()));
            Assert.Same(read, Shops.StockUpInstitute(read, 45, 5039, NoDraw));
        }
        Assert.All(new[] { stock with { Window = 0 }, stock with { Casters = [] }, stock with { Clothing = [.. stock.Clothing.Reverse()] }, stock with { Spells = [.. stock.Spells.Skip(1)] } }, other => Assert.NotEqual(stock, other));
    }

    // ---------- Doctor's Orders ----------

    /// <summary>
    /// It has the buyer's level when it is bought (R11), with the parts and slots it was made with, and is shown so before; the old one had the level the hero had as the shelves
    /// were filled. Its price is always 30 Platinum.
    /// </summary>
    [Fact]
    public void DoctorsOrdersIsForgedAtTheBuyersLevel()
    {
        var state = Visited(20);
        var made = Items.Get(state.Institute!.Clothing[^1].Item)!;
        Assert.Equal(20, made.ForgedSpec!.Level);
        foreach (var level in new[] { 1, 20, 21, 60, 100 })
        {
            var hero = Hero(level, 300_000);
            var shown = Orders(state, hero);
            Assert.Equal(made.Id.Replace("-20-", $"-{level}-", StringComparison.Ordinal), shown.Id);
            Assert.Equal((level, made.ForgedSpec.Slots), ((int)shown.ForgedSpec!.Level, shown.ForgedSpec.Slots));
            Assert.Equal(300_000, Institute.PriceOf(shown, TradeBonuses.None));
            var bought = Institute.Buy(shown.Id, hero, state, TradeBonuses.None);
            Assert.Equal((null, $"{shown.Name} purchased for 30 Platinum."), (bought.Refusal, bought.Message));
            Assert.Equal(Hero(level, 0) with { Gear = new() { Items = [shown.Id] } }, bought.Hero);
            // The one on the shelf is sold, and nothing else.
            Assert.Equal(state with { Institute = state.Institute with { Clothing = [.. state.Institute.Clothing.SkipLast(1), state.Institute.Clothing[^1] with { Quantity = 0 }] } }, bought.State);
            Refused(Institute.Buy(shown.Id, bought.Hero, bought.State, TradeBonuses.None), bought.Hero, bought.State, PurchaseRefusal.SoldOut, $"{shown.Name} is sold out.");
            // A Silver short.
            hero = Hero(level, 299_999);
            Refused(Institute.Buy(shown.Id, hero, state, TradeBonuses.None), hero, state, PurchaseRefusal.TooFewCoins, "You do not have enough coin for that purchase.");
            // A click on it as it was shown a level ago means it as well.
            Assert.Equal([shown.Id], Institute.Buy(made.Id, Hero(level, 300_000), state, TradeBonuses.None).Hero.GearOrEmpty.Items);
        }
        // Other clothing keeps the level it was made at.
        Assert.Equal(state.Institute.Clothing.SkipLast(1), Institute.Goods(state, Hero(60, 0)).Clothing.SkipLast(1));
    }

    // ---------- Prices ----------

    /// <summary>A Tower takes the full price, the Institute 15 % less for staffs, wands and clothing, to the nearest Silver, and never less for Doctor's Orders.</summary>
    [Fact]
    public void WhatPiecesCost()
    {
        var pieces = Enumerable.Range(1, 40).SelectMany(seed => Visited(seed * 2 + 1, (ulong)seed) is var state ? state.Institute!.Casters.Concat(state.Institute.Clothing.SkipLast(1)) : []).Select(entry => Items.Get(entry.Item)!).ToList();
        Assert.Equal(480, pieces.Count);
        foreach (var piece in pieces)
        {
            Assert.Equal((double)piece.PriceSilver, Tower.PriceOf(piece, TradeBonuses.None));
            Assert.Equal((double)Math.Round((decimal)piece.PriceSilver * 0.85m, MidpointRounding.AwayFromZero), Institute.PriceOf(piece, TradeBonuses.None));
            // Nobody buys it for more than it costs there (GM6-5).
            Assert.True(TradeRules.SalePriceOf(piece, new(100, 100)) <= Institute.PriceOf(piece, TradeBonuses.None));
        }
        // What a party's classes take off (GM8) comes off all of them.
        var orders = Orders(Visited(), Hero(45, 0));
        Assert.Equal((270_000, Math.Floor(Institute.PriceOf(pieces[0], TradeBonuses.None) * 0.9)), (Institute.PriceOf(orders, new(DiscountPercent: 10)), Institute.PriceOf(pieces[0], new(DiscountPercent: 10))));
    }

    // ---------- Buying ----------

    [Fact]
    public void WhatIsBoughtLeavesItsShelfAlone()
    {
        var state = Visited() with { Recipes = ["consumable-antidote"], ItemsSold = 3 };
        state = state with { Stocks = Shops.StockUp(state.Stocks, OldTowns.Settlements["lakespire"], 45, 0, Draws.From(9).Next) };
        var hero = Hero(45, 10_000_000) with { Gear = new() { Items = ["rune-heft"] } };
        ShopEntry staff = state.Stocks.Settlements[Keep].Tower[2], robe = state.Institute!.Clothing[1];
        var price = Tower.PriceOf(Items.Get(staff.Item)!, TradeBonuses.None);
        var bought = Tower.Buy(staff.Item, hero, state, TradeBonuses.None);
        Assert.Equal((null, $"{Items.Get(staff.Item)!.Name} purchased for {ShopRules.FormatPrice(price)}."), (bought.Refusal, bought.Message));
        Assert.Equal(hero with { Purse = Coins(10_000_000 - price), Gear = new() { Items = ["rune-heft", staff.Item] } }, bought.Hero);
        var keep = state.Stocks.Settlements[Keep];
        Assert.Equal(state with { Stocks = state.Stocks.With(Keep, keep with { Tower = [.. keep.Tower.Select((entry, at) => at == 2 ? entry with { Quantity = 0 } : entry)] }) }, bought.State);
        Refused(Tower.Buy(staff.Item, bought.Hero, bought.State, TradeBonuses.None), bought.Hero, bought.State, PurchaseRefusal.SoldOut, $"{Items.Get(staff.Item)!.Name} is sold out.");

        var clothed = Institute.Buy(robe.Item, hero, state, TradeBonuses.None);
        Assert.Equal(state with { Institute = state.Institute with { Clothing = [.. state.Institute.Clothing.Select((entry, at) => at == 1 ? entry with { Quantity = 0 } : entry)] } }, clothed.State);
        Assert.Equal(10_000_000 - Institute.PriceOf(Items.Get(robe.Item)!, TradeBonuses.None), ShopRules.WalletValue(clothed.Hero.Purse));
        // Of two that are left one goes.
        var two = state with { Institute = state.Institute with { Casters = [state.Institute.Casters[0] with { Quantity = 2 }] } };
        Assert.Equal(1, Institute.Buy(two.Institute!.Casters[0].Item, hero, two, TradeBonuses.None).State.Institute!.Casters[0].Quantity);
    }

    /// <summary>A place sells what lies on its own shelves and teaches what is taught there; one that nobody looked into has nothing.</summary>
    [Fact]
    public void NothingElseIsSoldThere()
    {
        var state = Visited();
        var hero = Hero(45, 10_000_000);
        string staff = state.Stocks.Settlements[Keep].Tower[0].Item, robe = state.Institute!.Clothing[0].Item, sword = state.Stocks.Settlements[Keep].Blacksmith[0].Item;
        foreach (var (shop, id) in new[] { (Tower, robe), (Tower, sword), (Institute, staff), (Institute, sword), (new MagicShops(Items, Spells, MagicPlace.Tower, "lakespire"), staff) })
            Refused(shop.Buy(id, hero, state, TradeBonuses.None), hero, state, PurchaseRefusal.NotThere, $"{Items.Get(id)!.Name} is no longer on the shelf.");
        Refused(Institute.Buy("nothing", hero, state, TradeBonuses.None), hero, state, PurchaseRefusal.NotThere, $"{Items.GetOrUnavailable("nothing").Name} is no longer on the shelf.");
        // A piece whose mod is gone isn't sold, even where a save still has it.
        var gone = state with { Institute = state.Institute with { Casters = [new() { Item = "a-mods-staff", Quantity = 1 }] } };
        Assert.Equal(PurchaseRefusal.NotThere, Institute.Buy("a-mods-staff", hero, gone, TradeBonuses.None).Refusal);
        foreach (var shop in new[] { Tower, Institute })
        {
            Assert.Equal((0, 0, 0), (shop.Goods(new(), hero).Casters.Count, shop.Goods(new(), hero).Clothing.Count, shop.Goods(new(), hero).Spells.Count));
            Assert.Equal(PurchaseRefusal.NotThere, shop.Buy(staff, hero, new(), TradeBonuses.None).Refusal);
        }
        Assert.Empty(Tower.Goods(state, hero).Clothing);
    }

    // ---------- Learning there ----------

    [Fact]
    public void OnlyWhatIsTaughtThereIsLearned()
    {
        var state = Visited();
        var who = new Learner(Hero(45, 10_000_000));
        string atTower = state.Stocks.Settlements[Keep].Spells.Except(state.Institute!.Spells).First(), atInstitute = state.Institute.Spells.Except(state.Stocks.Settlements[Keep].Spells).First();
        foreach (var (shop, id) in new[] { (Tower, atInstitute), (Institute, atTower), (Tower, "nothing") })
        {
            var lesson = shop.Learn(id, who, state);
            Assert.Equal((LearningRefusal.NotTaught, "That spell is no longer on offer."), (lesson.Refusal!.Value, lesson.Message));
            Assert.Same(who, lesson.Who);
        }
        var price = New[atInstitute].PriceSilver;
        var learned = Institute.Learn(atInstitute, who, state, 30);
        Assert.Equal((null, 10_000_000 - Math.Round(Math.Floor(price * 0.7m) * 0.8m, MidpointRounding.AwayFromZero)), (learned.Refusal, (decimal)Worth(learned.Who)));
        // It is taught there still, but not to who knows it.
        Assert.Contains(atInstitute, Institute.Goods(state, learned.Who.Hero).Spells);
        Assert.Equal(LearningRefusal.AlreadyKnown, Institute.WhyNotLearn(atInstitute, learned.Who, state)!.Value.Refusal);
        // A spell whose mod is gone isn't shown, nor taught, while a save still has it.
        var lost = state with { Institute = state.Institute with { Spells = ["a-mods-spell", atInstitute] } };
        Assert.Equal([atInstitute], Institute.Goods(lost, who.Hero).Spells);
        Assert.Equal(LearningRefusal.NotTaught, Institute.Learn("a-mods-spell", who, lost).Refusal);
    }

    // ---------- The money ----------

    /// <summary>Whatever somebody does at both places with whatever purse, each price is paid to the Silver, and there is never less than nothing nor more than a purse holds.</summary>
    [Fact]
    public void TheMoneyIsNeverBelowNothingNorAboveTheMost()
    {
        var done = new SortedDictionary<string, int>();
        for (ulong seed = 0; seed < 60; seed++)
        {
            var draws = Draws.From(seed + 5000);
            int Any(int count) => (int)(draws.Next() * count);
            var level = 1 + Any(100);
            var state = Visited(level, seed * 2);
            // From next to nothing to more than all of it costs, and one that is full.
            var purse = seed % 10 == 9 ? new Purse { Platinum = int.MaxValue, Gold = 99, Silver = 99 } : Coins(Math.Floor(Math.Pow(10, 1 + draws.Next() * 6)));
            var who = new Learner(Hero(level, 0) with { Purse = purse });
            for (var turn = 0; turn < 80; turn++)
            {
                var (shop, circle) = draws.Next() < 0.5 ? (Tower, new Augmentation(Spells, MagicPlace.Tower)) : (Institute, new Augmentation(Spells, MagicPlace.Institute));
                var goods = shop.Goods(state, who.Hero);
                var before = Worth(who);
                string? known = who.Hero.SpellsOrEmpty is { Count: > 0 } spells ? spells[Any(spells.Count)].Id : null;
                var (kind, refused, change) = ("", false, 0.0);
                switch (Any(known is null ? 2 : 6))
                {
                    case 0:
                        var pieces = goods.Casters.Concat(goods.Clothing).ToList();
                        var id = pieces[Any(pieces.Count)].Item;
                        var bought = shop.Buy(id, who.Hero, state, TradeBonuses.None);
                        (kind, refused, change) = ("buy", bought.Refusal is not null, -shop.PriceOf(Items.Get(id)!, TradeBonuses.None));
                        (who, state) = (who with { Hero = bought.Hero }, bought.State);
                        break;
                    case 1:
                        id = goods.Spells[Any(goods.Spells.Count)];
                        var lesson = shop.Learn(id, who, state);
                        (kind, refused, change, who) = ("learn", lesson.Refusal is not null, -shop.PriceOf(New[id]), lesson.Who);
                        break;
                    case 2:
                        change = known is null ? 0 : who.Knows(known)!.PaidBack;
                        lesson = new SpellLearning(Spells).Unlearn(known!, who);
                        (kind, refused, who) = ("unlearn", lesson.Refusal is not null, lesson.Who);
                        break;
                    case 3:
                        change = who.Knows(known!)!.PaidBack;
                        var work = circle.Reset(known!, who);
                        (kind, refused, who) = ("reset", work.Refusal is not null, work.Who);
                        break;
                    default:
                        var spot = circle.Spots(known!, who, new() { Attributes = new(9, 9, 9, 9, 9, 9, 9, 9) })[Any(New[known!].Augments.Count)];
                        work = circle.Raise(known!, spot.Attribute, who);
                        (kind, refused, change, who) = ("raise", work.Refusal is not null, -(spot.Price ?? 0), work.Who);
                        break;
                }
                done[$"{kind}{(refused ? " refused" : "")}"] = done.GetValueOrDefault($"{kind}{(refused ? " refused" : "")}") + 1;
                var after = who.Hero.Purse;
                Assert.True(after is { Platinum: >= 0, Gold: >= 0, Silver: >= 0 });
                if (before + change <= ShopRules.WalletValue(new() { Platinum = int.MaxValue }))
                    Assert.Equal(before + (refused ? 0 : change), Worth(who));
                Assert.True(refused || before + change >= 0);
                Assert.All(who.Hero.SpellsOrEmpty, spell => Assert.Same(spell, spell.Corrected()));
            }
        }
        var told = string.Join(", ", done.Select(one => $"{one.Key} {one.Value}"));
        // All of it happened, the rarest (a rank refused) about twenty times; how often to a click goes by what the spells offer.
        Assert.True(done.Count == 9 && done.Values.Min() >= 10, told);
    }
}
