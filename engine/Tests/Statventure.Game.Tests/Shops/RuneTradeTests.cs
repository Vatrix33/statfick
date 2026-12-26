using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// What the runecarvers do otherwise than the old ones, or what no old visit shows (<see cref="RuneTrade"/>, GM7 step A18); the rest is
/// <see cref="OldRuneTests"/>'. A mod's runes are <see cref="ModFaultTests"/>'.
/// </summary>
public class RuneTradeTests
{
    const string Sword = "weapon-forged-longsword-85-hfhel-ablum-hfman-s3", Axe = "weapon-forged-greataxe-20-hfdam-elque-abrei-s1", Plate = "armor-forged-full-plate-85-hmhel-hmvel-hmmoo-s2";
    const string Bare = "weapon-forged-longsword-20-hfdws-rtrei-dwque-s0", Staff = "weapon-forged-staff-20-abhem1-eloak-elblk", Lance = "weapon-masterwork-tidepiercer-85-dwmyt-bbaby-hfegw-s3";
    const string Heft = "rune-heft", Cinder = "rune-cinder", Day = "rune-day";

    static readonly RuneTrade Tower = new(ItemRulesTests.Rules, MagicPlace.Tower), Institute = new(ItemRulesTests.Rules, MagicPlace.Institute);

    static ActorSheet Hero(string[] items, string? primary = null, string? off = null, string? armor = null, double silver = 200000, params string[] favourites) =>
        new() { Purse = ShopRules.Earn(new(), silver), Gear = new() { Items = items, Equipment = new() { PrimaryHand = primary, OffHand = off, Armor = armor }, Favourites = favourites } };

    static double Paid(ActorSheet before, ActorSheet after) => ShopRules.WalletValue(before.Purse) - ShopRules.WalletValue(after.Purse);

    // The pack, the hands with the armour, and the favourites.
    static (string Pack, string Worn, string Starred) Held(ActorSheet hero)
    {
        var gear = hero.GearOrEmpty;
        return (string.Join(" ", gear.Items), $"{gear.Equipment.PrimaryHand}|{gear.Equipment.OffHand}|{gear.Equipment.Armor}", string.Join(" ", gear.Favourites));
    }

    static ActorSheet Done(RuneWork work, RunePiece piece, int runes)
    {
        Assert.True(work.Success, work.Message);
        Assert.Equal((piece, runes), (work.Piece, work.Runes));
        return work.Hero;
    }

    /// <summary>The circle takes the pack's pieces with a slot, filled or not: each worn copy by itself, a two-handed weapon once, the spare ones together (GM6-10, GM6-19).</summary>
    [Fact]
    public void EachWornCopyIsAnEntryOfItsOwn()
    {
        static string Listed(ActorSheet hero) => string.Join("; ", Tower.Pieces(hero).Select(one => $"{one.Id.Split('-')[2]} {one.Slot?.ToString() ?? "spare"} {one.Count}"));
        Assert.Equal("full Armor 1; longsword PrimaryHand 1; longsword OffHand 1; longsword spare 2; greataxe spare 1; tidepiercer spare 1",
            Listed(Hero([Plate + "cinday", Sword, Bare, Axe, Sword, Staff, Heft, Sword, Lance, Sword, "consumable-tripwire", "weapon-forged-nothing"], Sword, Sword, Plate + "cinday")));
        Assert.Equal("greataxe PrimaryHand 1; greataxe spare 1", Listed(Hero([Axe, Axe], Axe, Axe)));
        Assert.Equal("", Listed(Hero([Bare, Staff, Heft])));
        Assert.Equal(Tower.Pieces(Hero([Sword, Sword], null, Sword)), Institute.Pieces(Hero([Sword, Sword], null, Sword)));
    }

    /// <summary>Exactly the chosen copy gets the rune: the one of either hand, or a spare one (W 3); both hands for one two-handed weapon. The new piece stands in the old one's place in the pack.</summary>
    [Fact]
    public void OnlyTheChosenCopyIsFitted()
    {
        const string made = Sword + "cin";
        var hero = Hero([Heft, Sword, Plate, Sword, Cinder, Sword], Sword, Sword, Plate);
        var pieces = Tower.Pieces(hero).Where(one => one.Id == Sword).ToList();
        Assert.Equal([new RunePiece(Sword, EquipmentSlot.PrimaryHand, 1), new(Sword, EquipmentSlot.OffHand, 1), new(Sword, null, 1)], pieces);
        foreach (var (piece, worn) in pieces.Zip([$"{made}|{Sword}|{Plate}", $"{Sword}|{made}|{Plate}", $"{Sword}|{Sword}|{Plate}"]))
        {
            var after = Done(Tower.Fit(hero, piece, [Cinder]), piece with { Id = made }, 1);
            Assert.Equal((string.Join(" ", Heft, made, Plate, Sword, Sword), worn, ""), Held(after));
            Assert.Equal(3000, Paid(hero, after));
        }
        var strong = Hero([Axe, Heft, Axe], Axe, Axe);
        var both = Done(Tower.Fit(strong, new(Axe, EquipmentSlot.PrimaryHand, 1), [Heft]), new(Axe + "hef", EquipmentSlot.PrimaryHand, 1), 1);
        Assert.Equal(($"{Axe}hef {Axe}", $"{Axe}hef|{Axe}hef|", ""), Held(both));
        var spare = Done(Tower.Fit(strong, new(Axe, null, 1), [Heft]), new(Axe + "hef", null, 1), 1);
        Assert.Equal(($"{Axe}hef {Axe}", $"{Axe}|{Axe}|", ""), Held(spare));
    }

    /// <summary>The same as runes are taken out: they come out of the chosen copy alone and go to the pack's end, in the runes' order.</summary>
    [Fact]
    public void OnlyTheChosenCopyGivesItsRunes()
    {
        const string runed = Sword + "cinhef";
        var hero = Hero([runed, Day, runed, runed], runed, runed);
        foreach (var (slot, worn) in new (EquipmentSlot?, string)[] { (EquipmentSlot.PrimaryHand, $"{Sword}|{runed}|"), (EquipmentSlot.OffHand, $"{runed}|{Sword}|"), (null, $"{runed}|{runed}|") })
        {
            var after = Done(Tower.TakeOut(hero, new(runed, slot, 1)), new(Sword, slot, 1), 2);
            Assert.Equal((string.Join(" ", Sword, Day, runed, runed, Cinder, Heft), worn, ""), Held(after));
            Assert.Equal(72000, Paid(hero, after));
        }
    }

    /// <summary>A star goes with the piece it is on (T 12) and leaves a rune with its last copy, without a question (W 11).</summary>
    [Fact]
    public void AStarGoesWithItsPieceAndItsLastRune()
    {
        var hero = Hero([Sword, Sword, Heft, Heft], favourites: [Heft, Sword]);
        var once = Done(Tower.Fit(hero, new(Sword, null, 2), [Heft]), new(Sword + "hef", null, 1), 1);
        Assert.Equal(($"{Sword}hef {Sword} {Heft}", "||", $"{Heft} {Sword} {Sword}hef"), Held(once));
        var twice = Done(Tower.Fit(once, new(Sword, null, 1), [Heft]), new(Sword + "hef", null, 2), 1);
        Assert.Equal(($"{Sword}hef {Sword}hef", "||", Sword + "hef"), Held(twice));
    }

    /// <summary>A masterwork's fixed rune is no one's to take out: it costs nothing, stays, and keeps a second of its kind away (W 13).</summary>
    [Fact]
    public void AFixedRuneStays()
    {
        var hero = Hero([Lance + "hef", Lance, Cinder, Day, Heft]);
        Assert.Equal((36000, 0), (Tower.RemovalPrice(Lance + "hef"), Tower.RemovalPrice(Lance)));
        Assert.Equal("Remove 1 rune from the Rending Tidepiercer for 3 Platinum · 60 Gold? The rune returns to your pack.", Tower.QuestionBeforeTakingOut(Lance + "hef"));
        var after = Done(Tower.TakeOut(hero, new(Lance + "hef", null, 1)), new(Lance, null, 2), 1);
        Assert.Equal(string.Join(" ", Lance, Lance, Cinder, Day, Heft, Heft), Held(after).Pack);
        Assert.Equal(["humidity"], ItemRulesTests.Rules.Forge.FixedRunes(ItemRulesTests.Rules.Get(Lance)!.ForgedSpec!));
        var nothing = Tower.TakeOut(after, new(Lance, null, 2));
        Assert.Equal((after, new RunePiece(Lance, null, 2), 0, "", false), (nothing.Hero, nothing.Piece, nothing.Runes, nothing.Message, nothing.Success));
        Assert.Equal("Those runes no longer fit.", Tower.Fit(after, new(Lance, null, 2), [Cinder]).Message);
        Assert.Equal([new RuneChoice(Cinder, 1, 3000, "A rune of this kind is already slotted"), new(Day, 1, 4500, "A rune of this kind is already slotted"), new(Heft, 1, 3000, "")],
            Tower.Choices(hero, Lance, []));
    }

    /// <summary>
    /// Every rune the hero has is listed, one that can't go in with the reason (W 13), beside those placed already, which count as used: here
    /// and for whoever would sell them (W 12).
    /// </summary>
    [Fact]
    public void PlacedRunesAreInUse()
    {
        var hero = Hero([Sword, Heft, Cinder, Day, Heft, "consumable-tripwire", "rune-nothing", "rune-precision"]);
        Assert.Equal([new(Cinder, 1, 3000, ""), new(Day, 1, 4500, ""), new(Heft, 2, 3000, ""), new RuneChoice("rune-precision", 1, 3000, "")], Tower.Choices(hero, Sword, []));
        Assert.Equal([new(Day, 1, 4500, "A rune of this kind is already slotted"), new(Heft, 1, 3000, "A rune of this kind is already slotted"), new RuneChoice("rune-precision", 1, 3000, "")],
            Tower.Choices(hero, Sword, [Heft, Cinder]));
        Assert.All(Tower.Choices(hero, Sword, [Heft, Cinder, "rune-muscle"]), one => Assert.Equal("No empty rune slot", one.Reason));
        Assert.Equal([], Tower.Choices(hero, "weapon-forged-nothing", []));

        static string Listed(IReadOnlyList<ShopEntry> entries) => string.Join(" ", entries.Select(one => $"{one.Item} {one.Quantity}"));
        Assert.Equal("rune-heft 2 rune-cinder 1 rune-day 1 rune-precision 1", Listed(Tower.Sellable(hero)));
        Assert.Equal("rune-heft 1 rune-day 1 rune-precision 1", Listed(Tower.Sellable(hero, [Heft, Cinder])));
        // "Sell all non-favorites" counts, asks about and sells no other.
        var starred = hero with { Gear = hero.GearOrEmpty with { Favourites = ["rune-precision"] } };
        Assert.Equal("rune-heft 2 rune-cinder 1 rune-day 1", Listed(Tower.Unstarred(starred)));
        var rest = Tower.Unstarred(starred, [Heft, Cinder]);
        Assert.Equal("rune-heft 1 rune-day 1", Listed(rest));
        Assert.Equal("Sell all 2 non-favorited runes for 1 Platinum · 50 Gold? Favorites are kept.", Tower.QuestionBefore(starred, rest, SaleScope.Unstarred, TradeBonuses.None));
        Assert.Equal("Sold 2 runes for 1 Platinum · 50 Gold.", Tower.Sell(starred, rest, TradeBonuses.None, [Heft, Cinder]).Message);
        var refused = Tower.Sell(hero, [new() { Item = Cinder, Quantity = 1 }], TradeBonuses.None, [Cinder]);
        Assert.Same(hero, refused.Hero);
        Assert.Equal((0, "Those runes cannot be sold."), (refused.Count, refused.Message));
        var sold = Tower.Sell(hero, [new() { Item = Heft, Quantity = 2 }, new() { Item = Day, Quantity = 1 }, new() { Item = Sword, Quantity = 1 }], TradeBonuses.None, [Heft]);
        Assert.Equal((2, 6000 + 9000, "Sold 2 runes for 1 Platinum · 50 Gold."), (sold.Count, sold.Silver, sold.Message));
        Assert.Equal(string.Join(" ", Sword, Cinder, Heft, "consumable-tripwire", "rune-nothing", "rune-precision"), Held(sold.Hero).Pack);
    }

    /// <summary>A rune never brings more than it would cost the same party (GM6-5), whatever its bonuses: nobody gets rich by buying and selling one.</summary>
    [Fact]
    public void ARuneNeverBringsMoreThanItCosts()
    {
        var held = 0;
        foreach (var bonuses in new TradeBonuses[] { new(), new(20), new(0, 15), new(20, 35), new(20, 35, 20), new(0, 0, 60), new(300, 300), new(0, 0, 100) })
            foreach (var rune in Tower.ForSale)
            {
                var item = ItemRulesTests.Rules.Get(rune)!;
                var hero = Hero([Sword]);
                var bought = Tower.Buy(rune, hero, bonuses);
                var cost = Paid(hero, bought.Hero);
                Assert.Equal((null, TradeRules.PriceOf(item, bonuses)), (bought.Refusal, cost));
                Assert.Equal($"{item.Name} bought for {ShopRules.FormatPrice(cost)}. It waits in your pack until it is fitted.", bought.Message);
                Assert.Equal($"{Sword} {rune}", Held(bought.Hero).Pack);
                var sold = Tower.Sell(bought.Hero, Tower.Sellable(bought.Hero), bonuses);
                Assert.Equal((1, TradeRules.SalePriceOf(item, bonuses)), (sold.Count, sold.Silver));
                Assert.InRange(sold.Silver, 0, cost);
                held += sold.Silver == cost ? 1 : 0;
            }
        Assert.Equal(24, Tower.ForSale.Count);
        // Where the bonuses would pay more than the price, they pay the price: the last four.
        Assert.Equal(4 * 24, held);
    }

    /// <summary>When a sale is asked about is every shop's rule (GM6-7, GM6-27), and so are a favourite's words (GM7-26); one rune is called one (W 26).</summary>
    [Fact]
    public void QuestionsBeforeASale()
    {
        var hero = Hero([Heft, Day, Heft, Cinder], favourites: [Heft]);
        string? Asked(SaleScope scope, params (string Rune, int Count)[] wanted) =>
            Tower.QuestionBefore(hero, [.. wanted.Select(one => new ShopEntry { Item = one.Rune, Quantity = one.Count })], scope, TradeBonuses.None);
        Assert.Null(Asked(SaleScope.One, (Day, 1)));
        Assert.Null(Asked(SaleScope.Unstarred));
        Assert.Equal("This item is favorited. Sell Rune of Heft for 60 Gold?", Asked(SaleScope.One, (Heft, 1)));
        Assert.Equal("This item is favorited. Sell all 2 copies of Rune of Heft for 1 Platinum · 20 Gold?", Asked(SaleScope.Row, (Heft, 2)));
        Assert.Equal("Sell Rune of Day for 90 Gold?", Asked(SaleScope.Row, (Day, 1)));
        Assert.Equal("Sell all 2 non-favorited runes for 1 Platinum · 50 Gold? Favorites are kept.", Asked(SaleScope.Unstarred, (Day, 1), (Cinder, 1)));
        Assert.Equal("Sell 1 non-favorited rune for 60 Gold? Favorites are kept.", Asked(SaleScope.Unstarred, (Cinder, 1)));
        Assert.Equal([Day, Cinder], Tower.Unstarred(hero).Select(one => one.Item));
    }

    /// <summary>The Institute of Magic sells no runes and buys none; it fits and takes out for four fifths of the Tower's price, in its lists too (R9, W 7).</summary>
    [Fact]
    public void TheInstituteOnlyFitsAndTakesOut()
    {
        var hero = Hero([Sword, Heft, Day]);
        Assert.Empty(Institute.ForSale);
        Assert.Empty(Institute.Sellable(hero));
        Assert.Empty(Institute.Unstarred(hero));
        var bought = Institute.Buy(Cinder, hero, TradeBonuses.None);
        Assert.Equal((PurchaseRefusal.NotThere, "Rune of Cinder is no longer on the shelf."), (bought.Refusal, bought.Message));
        Assert.Same(hero, bought.Hero);
        Assert.Same(hero, Institute.Sell(hero, [new() { Item = Heft, Quantity = 1 }], TradeBonuses.None).Hero);
        Assert.Equal([new(Day, 1, 3600, ""), new RuneChoice(Heft, 1, 2400, "")], Institute.Choices(hero, Sword, []));
        var fitted = Done(Institute.Fit(hero, new(Sword, null, 1), [Heft, Day]), new(Sword + "dayhef", null, 1), 2);
        Assert.Equal((6000, 6000), (Institute.FitPrice([Heft, Day]), Paid(hero, fitted)));
        var bare = Done(Institute.TakeOut(fitted, new(Sword + "dayhef", null, 1)), new(Sword, null, 1), 2);
        Assert.Equal((72000, 72000), (Institute.RemovalPrice(Sword + "dayhef"), Paid(fitted, bare)));
        Assert.Equal(90000, Tower.RemovalPrice(Sword + "dayhef"));
    }

    /// <summary>Whatever can't be done changes nothing at all, and says why.</summary>
    [Fact]
    public void WhatCantBeDoneChangesNothing()
    {
        var hero = Hero([Sword, Sword + "hef", Heft, Heft, Cinder, Bare], silver: 2999);
        var (piece, runed) = (new RunePiece(Sword, null, 1), new RunePiece(Sword + "hef", null, 1));
        void Refused(string why, RunePiece? left, RuneWork work)
        {
            Assert.Same(hero, work.Hero);
            Assert.Equal((left, 0, why, false), (work.Piece, work.Runes, work.Message, work.Success));
        }
        Refused("Fitting costs 30 Gold.", piece, Tower.Fit(hero, piece, [Cinder]));
        Refused("Removing this rune costs 3 Platinum · 60 Gold.", runed, Tower.TakeOut(hero, runed));
        Refused("", piece, Tower.Fit(hero, piece, []));
        Refused("", piece, Tower.TakeOut(hero, piece));
        // That they don't fit is said before the price, as in the old game.
        foreach (var runes in new string[][] { [Day], [Heft, Heft], [Heft, Cinder, Day] })
            Refused("Those runes no longer fit.", piece, Tower.Fit(hero, piece, runes));
        // Rich enough: it is the runes, or the piece.
        hero = hero with { Purse = new() { Platinum = 9 } };
        foreach (var runes in new string[][] { [Day], [Heft, Heft], [Cinder, Day], ["rune-nothing"], ["heft"] })
            Refused("Those runes no longer fit.", piece, Tower.Fit(hero, piece, runes));
        Refused("Those runes no longer fit.", runed, Tower.Fit(hero, runed, [Heft]));
        foreach (var gone in new RunePiece[] { new(Sword, EquipmentSlot.PrimaryHand, 1), new(Plate, null, 1), new(Bare, null, 1), new("weapon-forged-nothing", null, 1) })
        {
            Refused("That piece is no longer there.", null, Tower.Fit(hero, gone, [Cinder]));
            Refused("That piece is no longer there.", null, Tower.TakeOut(hero, gone));
        }
        hero = hero with { Purse = new() { Gold = 119 } };
        var bought = Tower.Buy(Heft, hero, TradeBonuses.None);
        Assert.Same(hero, bought.Hero);
        Assert.Equal((PurchaseRefusal.TooFewCoins, "Rune of Heft costs 1 Platinum · 20 Gold."), (bought.Refusal, bought.Message));
        Assert.Equal(PurchaseRefusal.NotThere, Tower.Buy("rune-nothing", hero, TradeBonuses.None).Refusal);
        // What isn't sold here has no price to be too poor for.
        Assert.Equal(PurchaseRefusal.NotThere, Institute.Buy(Heft, hero, TradeBonuses.None).Refusal);
    }
}
