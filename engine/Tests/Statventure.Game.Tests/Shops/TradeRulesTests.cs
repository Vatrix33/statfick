using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>Buying and selling where the port parts from the old game or its visits don't reach (GM6 step A4; <see cref="OldTradeTests"/> has the rest).</summary>
public class TradeRulesTests
{
    const string Sword = "weapon-forged-longsword-20-abdam-hfoak-hfque-s0";
    const string Staff = "weapon-forged-staff-20-eleme1-ctbir-elcyn";
    const string Robe = "armor-forged-robe-20-olsth-olraw-bblin-s0";
    const string Plate = "armor-forged-full-plate-20-hmdws-hmraw-hmraw-s0";
    const string Supplies = "consumable-camping-supplies";
    const string Tripwire = "consumable-tripwire";
    const string Crystal = "key-item-blood-crystal";
    const string Ring = "artifact-brawlers-knuckle-ring-artifact";
    const string BloodyMary = "weapon-masterwork-bloody-mary-20-bbmyt-rtmyt-rtpin-s0";
    const string Place = "millhaven";

    static readonly ItemRules Items = ItemRulesTests.Rules;
    static readonly TradeRules Trade = new(Items);

    static GameItem Item(string id) => Items.Get(id)!;
    static ShopEntry Of(string id, int count = 1) => new() { Item = id, Quantity = count };

    static ActorSheet Hero(double silver, string[] pack, ActorEquipment? worn = null, params string[] starred) =>
        new() { Purse = ShopRules.Earn(new(), silver), Gear = new() { Items = pack, Equipment = worn ?? new(), Favourites = starred } };

    static ShopStocks Shelf(params ShopEntry[] general) => new ShopStocks().With(Place, new SettlementStock { General = general, Blacksmith = [Of(BloodyMary)], Window = 1 });

    [Fact]
    public void AShopNeverPaysMoreThanThePieceCostsTheHero()
    {
        // Each at the cheapest place that sells its kind, with what the hero saves.
        foreach (var (id, factor) in new[] { (Sword, 0.9), (Plate, 0.9), (Staff, 0.85), (Robe, 0.85), (Tripwire, 1), (Ring, 1) })
        {
            var price = Item(id).PriceSilver;
            Assert.Equal(Math.Floor(price / 2), TradeRules.SalePriceOf(Item(id), TradeBonuses.None));
            Assert.Equal(Math.Floor(Math.Floor(Math.Floor(price / 2) * 1.2) * 1.15), TradeRules.SalePriceOf(Item(id), new(20, 15)));
            Assert.Equal(JsNumbers.Round(price * factor), TradeRules.SalePriceOf(Item(id), new(20, 200)));
            Assert.Equal(Math.Floor(JsNumbers.Round(price * factor) * 0.75), TradeRules.SalePriceOf(Item(id), new(20, 200, 25)));
        }
        // Each bonus is rounded down by itself: 125, 128 (128.75), 147 (147.2); together it would be 148.
        Assert.Equal(147, TradeRules.SalePriceOf(Item(Tripwire), new(3, 15)));
    }

    /// <summary>GM6-30: no place sells a masterwork for coins, so nothing but its full price limits what a shop pays for it.</summary>
    [Fact]
    public void AMasterworkSellsForUpToItsFullPrice()
    {
        var price = Item(BloodyMary).PriceSilver;
        Assert.Equal((price, price), (TradeRules.CheapestPriceOf(Item(BloodyMary), TradeBonuses.None), TradeRules.SalePriceOf(Item(BloodyMary), new(0, 100))));
        Assert.Equal(price, TradeRules.SalePriceOf(Item(BloodyMary), new(20, 200)));
        // The hero's own discount counts for it as for everything.
        Assert.Equal(Math.Floor(price * 0.75), TradeRules.SalePriceOf(Item(BloodyMary), new(20, 200, 25)));
    }

    /// <summary>GM6-31: the old game's doubles took 15 % of 100 for a hair less than 15 and paid 114.</summary>
    [Fact]
    public void APercentLosesNoSilver()
    {
        Assert.Equal(115, TradeRules.SalePriceOf(Item("consumable-sentry-trap"), new(0, 15)));
        Assert.Equal(230, TradeRules.SalePriceOf(Item("consumable-potion-of-lesser-mana"), new(0, 15)));
        for (var percent = 0; percent <= 100; percent++)
            for (var silver = 0; silver <= 3000; silver += 7)
            {
                Assert.Equal(silver * (100 + percent) / 100, TradeRules.More(silver, percent));
                Assert.Equal(silver * (100 - percent) / 100, TradeRules.More(silver, -percent));
            }
    }

    [Fact]
    public void ThePartysBestTreasureSeekerCounts()
    {
        static ActorSheet Wearing(string? first, string? second = null) => new() { Gear = new() { Equipment = new() { Artifact1 = first, Artifact2 = second } } };
        const string Low = "artifact-treasure-seeker-artifact-lv1", High = "artifact-treasure-seeker-artifact";
        Assert.Equal(new(5, 0, 10), Trade.BonusesOf([Wearing(Ring)], 5, 10));
        Assert.Equal(15, Trade.BonusesOf([Wearing(Low)]).TreasurePercent);
        Assert.Equal(100, Trade.BonusesOf([Wearing(Low), Wearing(Ring, High), Wearing(Low)]).TreasurePercent);
        // One in the pack does nothing; nobody's bonus lowers a sale, no discount goes past the price.
        Assert.Equal(new(0, 0, 100), Trade.BonusesOf([new() { Gear = new() { Items = [High] } }], -5, 120));
    }

    [Fact]
    public void EachShopTakesItsOwnTrade()
    {
        var takenBy = new Dictionary<string, ShopKind?>
        {
            [Sword] = ShopKind.Blacksmith, [Staff] = ShopKind.Blacksmith, [Plate] = ShopKind.Blacksmith, [Robe] = ShopKind.Tailor,
            [Supplies] = ShopKind.General, [Tripwire] = ShopKind.General, [Ring] = ShopKind.General,
            ["consumable-antidote"] = ShopKind.Apothecary, ["consumable-toxic-vial"] = ShopKind.Apothecary, ["ingredient-meadowmint"] = ShopKind.Apothecary,
            [Crystal] = null, ["rune-muscle"] = null, ["consumable-of-a-mod-that-is-gone"] = null,
        };
        var hero = Hero(0, [.. takenBy.Keys]);
        foreach (var shop in Enum.GetValues<ShopKind>())
            Assert.Equal(takenBy.Where(entry => entry.Value == shop).Select(entry => Of(entry.Key)), Trade.SellableIn(shop, hero));
    }

    [Fact]
    public void OnlyWhatIsThereIsSold()
    {
        var hero = Hero(99, [Tripwire, Sword, Supplies, Tripwire, Tripwire, Sword], new() { PrimaryHand = Sword }, Tripwire, Supplies);
        var sale = Trade.Sell(ShopKind.General, hero, [Of(Tripwire), Of(Tripwire, 7), Of(Sword), Of(Supplies, -2)], TradeBonuses.None);
        // Three tripwires at 1 Gold 25, the purse changed into the largest coins; the star goes with the last, another's stays.
        Assert.Equal((3, 375, "Sold 3 items for 3 Gold · 75 Silver."), (sale.Count, sale.Silver, sale.Message));
        Assert.Equal(new Purse { Silver = 74, Gold = 4 }, sale.Hero.Purse);
        Assert.Equal([Sword, Supplies, Sword], sale.Hero.GearOrEmpty.Items);
        Assert.Equal([Supplies], sale.Hero.GearOrEmpty.Favourites);
        // The first copies go, the star stays while one is left; the one worn is no copy to sell.
        Assert.Equal([Sword, Supplies, Tripwire, Sword], Trade.Sell(ShopKind.General, hero, [Of(Tripwire, 2)], TradeBonuses.None).Hero.GearOrEmpty.Items);
        Assert.Equal([Tripwire, Supplies], Trade.Sell(ShopKind.General, hero, [Of(Tripwire, 2)], TradeBonuses.None).Hero.GearOrEmpty.Favourites);
        Assert.Equal([Of(Sword)], Trade.SellableIn(ShopKind.Blacksmith, hero));
        Assert.Equal([], Trade.SellableIn(ShopKind.Blacksmith, Hero(0, [Sword], new() { PrimaryHand = Sword })));
        Assert.Equal([], Trade.UnstarredIn(ShopKind.General, hero));
        Assert.Same(hero, Trade.Sell(ShopKind.General, hero, [Of(Supplies, 0)], TradeBonuses.None).Hero);
    }

    [Fact]
    public void ItAsksBeforeAFavouriteAndBeforeSomethingRareGoesWithOthers()
    {
        var rare = Items.Catalogue.Artifacts.First(artifact => artifact.Value.Rarity == "rare").Key;
        var hero = Hero(0, [Tripwire, Tripwire, Ring, rare, Supplies], null, Supplies);
        string? Ask(SaleScope scope, params ShopEntry[] wanted) => Trade.QuestionBefore(ShopKind.General, hero, wanted, scope, TradeBonuses.None);
        // Common and uncommon things go at once, one or many; a rare one alone as well.
        Assert.Equal((null, null, null, null), (Ask(SaleScope.One, Of(Tripwire)), Ask(SaleScope.Row, Of(Tripwire, 2)), Ask(SaleScope.Unstarred, Of(Tripwire, 2), Of(Ring)), Ask(SaleScope.One, Of(rare))));
        var (name, price) = (Item(rare).Name, Math.Floor(Item(rare).PriceSilver / 2));
        Assert.Equal($"Sell all 1 unequipped copies of {name} for {ShopRules.FormatPrice(price)}? Equipped copies will be kept.", Ask(SaleScope.Row, Of(rare)));
        Assert.Equal($"Sell all 3 non-favorited items to the General Store for {ShopRules.FormatPrice(price + 250)}? Favorites, equipped copies, and items this shop cannot buy will be kept.",
            Ask(SaleScope.Unstarred, Of(Tripwire, 2), Of(rare)));
        Assert.Equal("This item is favorited. Sell Camping Supplies for 40 Silver?", Ask(SaleScope.One, Of(Supplies)));
        Assert.StartsWith("This item is favorited. Sell all 1 unequipped copies of Camping Supplies for 40 Silver?", Ask(SaleScope.Row, Of(Supplies)));
        Assert.Null(Ask(SaleScope.Unstarred));
    }

    [Fact]
    public void ARefusedPurchaseSaysWhyAndChangesNothing()
    {
        var (hero, stocks) = (Hero(249, [Crystal, Crystal, Crystal, Crystal]), Shelf(Of(Tripwire, 2), Of(Supplies, 0)));
        void Refused(PurchaseRefusal why, string message, ShopKind shop, string id, string place = Place)
        {
            var purchase = Trade.Buy(shop, place, id, hero, stocks, TradeBonuses.None);
            Assert.Equal((why, message), (purchase.Refusal, purchase.Message));
            Assert.Same(hero, purchase.Hero);
            Assert.Same(stocks, purchase.Stocks);
        }

        Refused(PurchaseRefusal.TooFewCoins, "You do not have enough coin for that purchase.", ShopKind.General, Tripwire);
        Refused(PurchaseRefusal.SoldOut, "Camping Supplies is sold out.", ShopKind.General, Supplies);
        Refused(PurchaseRefusal.TooFewItems, "This purchase requires 5 × Blood Crystal.", ShopKind.Blacksmith, BloodyMary);
        Refused(PurchaseRefusal.NotThere, "Tripwire is no longer on the shelf.", ShopKind.Tailor, Tripwire);
        Refused(PurchaseRefusal.NotThere, "Tripwire is no longer on the shelf.", ShopKind.General, Tripwire, "alderkeep");
        // A mod's offer may ask for what can be worn: the worn one doesn't pay.
        hero = Hero(0, [Crystal, Crystal, Crystal, Crystal, Crystal], new() { Artifact1 = Crystal });
        Refused(PurchaseRefusal.TooFewItems, "This purchase requires 5 × Blood Crystal.", ShopKind.Blacksmith, BloodyMary);
        // A good whose mod is gone.
        stocks = Shelf(Of("consumable-of-a-mod-that-is-gone"));
        Assert.Equal(PurchaseRefusal.NotThere, Trade.Buy(ShopKind.General, Place, "consumable-of-a-mod-that-is-gone", hero, stocks, TradeBonuses.None).Refusal);
    }

    [Fact]
    public void WhatAPieceCostsTheHeroIsSaidAndPaid()
    {
        // The shops' windows ask before a click (step B2): the price in words, and whether the purse or the pack has it.
        TradeBonuses tenth = new(0, 0, 10);
        Assert.Equal(("2 Gold · 50 Silver", "2 Gold · 25 Silver"), (Trade.PriceLabelOf(Item(Tripwire), TradeBonuses.None), Trade.PriceLabelOf(Item(Tripwire), tenth)));
        Assert.Equal("5 × Blood Crystal", Trade.PriceLabelOf(Item(BloodyMary), tenth));
        Assert.Equal((false, true, false, true), (Trade.CanPay(Item(Tripwire), Hero(249, []), TradeBonuses.None), Trade.CanPay(Item(Tripwire), Hero(250, []), TradeBonuses.None),
            Trade.CanPay(Item(Tripwire), Hero(224, []), tenth), Trade.CanPay(Item(Tripwire), Hero(225, []), tenth)));
        string[] five = [Crystal, Crystal, Crystal, Crystal, Crystal];
        Assert.Equal((false, true, false), (Trade.CanPay(Item(BloodyMary), Hero(1e9, five[1..]), tenth), Trade.CanPay(Item(BloodyMary), Hero(0, five), tenth),
            Trade.CanPay(Item(BloodyMary), Hero(0, five, new() { Artifact1 = Crystal }), tenth)));
        // A forged piece's availability names the price it is given, with its place; one that no shop sells for coins has none.
        Assert.Equal("1 Gold", Items.ForgedAvailability(Item(Sword), price: "1 Gold"));
        Assert.Equal(ShopRules.FormatPrice(Item(Sword).PriceSilver), Items.ForgedAvailability(Item(Sword)));
        Assert.Equal("3 × Something · Ravenwatch blacksmith", Items.ForgedAvailability(Item(BloodyMary), (_, _) => "Ravenwatch", "3 × Something"));
        Assert.DoesNotContain("1 Gold", Items.ForgedAvailability(Item("weapon-masterwork-noble-hero-40-rtmyt-abrei-bbsth-s1"), price: "1 Gold"), StringComparison.Ordinal);
    }

    [Fact]
    public void APurchaseTakesOneOffItsShelfAlone()
    {
        var (hero, stocks) = (Hero(250, [Sword]), Shelf(Of(Supplies, 3), Of(Tripwire, 2)).With("alderkeep", new SettlementStock { General = [Of(Tripwire, 5)] }));
        var purchase = Trade.Buy(ShopKind.General, Place, Tripwire, hero, stocks, new(0, 0, 10));
        Assert.Equal((null, "Tripwire purchased for 2 Gold · 25 Silver."), (purchase.Refusal, purchase.Message));
        Assert.Equal((new Purse { Silver = 25 }, 2), (purchase.Hero.Purse, purchase.Hero.GearOrEmpty.Items.Count));
        Assert.Equal([Sword, Tripwire], purchase.Hero.GearOrEmpty.Items);
        Assert.Equal(Shelf(Of(Supplies, 3), Of(Tripwire)).With("alderkeep", stocks.Settlements["alderkeep"]), purchase.Stocks);
        // Five crystals of six for Bloody Mary, no coin; the star stays with the sixth.
        hero = Hero(1, [Crystal, Sword, Crystal, Crystal, Crystal, Crystal, Crystal], null, Crystal);
        purchase = Trade.Buy(ShopKind.Blacksmith, Place, BloodyMary, hero, stocks, TradeBonuses.None);
        Assert.Equal([Sword, Crystal, BloodyMary], purchase.Hero.GearOrEmpty.Items);
        Assert.Equal([Crystal], purchase.Hero.GearOrEmpty.Favourites);
        Assert.Equal((new Purse { Silver = 1 }, 0), (purchase.Hero.Purse, purchase.Stocks.Settlements[Place].Blacksmith[0].Quantity));
    }
}
