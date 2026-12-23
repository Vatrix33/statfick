using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Packs;

namespace Statventure.Game.Tests;

/// <summary>Recipes, the boxes and brewing where the port parts from the old Apothecary or her visits don't reach (GM6 step A6; <see cref="OldApothecaryTests"/> has the rest).</summary>
public class AlchemyRulesTests
{
    const string Mint = "ingredient-meadowmint", Berry = "ingredient-redcap-berry", Reed = "ingredient-riverreed", Fang = "ingredient-wolf-fang", Fat = "ingredient-bear-fat";
    const string Health = "consumable-potion-of-lesser-health", Mana = "consumable-potion-of-lesser-mana", Vigor = "consumable-draught-of-vigor", Vial = "consumable-toxic-vial", Ascendance = "consumable-elixir-of-ascendance";
    const string Tripwire = "consumable-tripwire";
    const string Place = "millhaven";

    static readonly ItemRules Items = ItemRulesTests.Rules;
    static readonly AlchemyRules Alchemy = new(Items);
    static readonly TradeRules Trade = new(Items);

    static ActorSheet Hero(double silver, string[] pack, params string[] starred) => new() { Purse = ShopRules.Earn(new(), silver), Gear = new() { Items = pack, Favourites = starred } };
    static ActorGear Pack(params string[] pack) => new() { Items = pack };
    static ShopEntry Of(string id, int count) => new() { Item = id, Quantity = count };
    static Cauldron Boxes(AlchemyRules alchemy, params string[] ids) => ids.Aggregate(Cauldron.Empty, (boxes, id) => alchemy.Put(boxes, id, Pack([.. ids, .. ids]), []).Cauldron);
    static Cauldron Boxes(params string[] ids) => Boxes(Alchemy, ids);

    // ---------- Brewing ----------

    /// <summary>GM6-4: nothing waits on the cauldron, so the next brew can follow at once.</summary>
    [Fact]
    public void ABrewGoesStraightIntoThePack()
    {
        var hero = Hero(5, [Mint, Berry, Tripwire, Reed, Mint, Health, Reed, Berry, Mint], Mint, Berry, Health, Reed);
        var first = Alchemy.Brew(Boxes(Reed, Mint, Berry), hero, []);
        Assert.Equal((null, Health, "The cauldron bubbles: Potion of Lesser Health goes into your pack."), (first.Refusal, first.Product, first.Message));
        // The first copies go, the potion comes to the end; there is another of each, so every star stays.
        Assert.Equal([Tripwire, Mint, Health, Reed, Berry, Mint, Health], first.Hero.GearOrEmpty.Items);
        Assert.Equal([Mint, Berry, Health, Reed], first.Hero.GearOrEmpty.Favourites);
        Assert.Equal((Cauldron.Empty, hero.Purse), (first.Cauldron, first.Hero.Purse));

        // A 18: a star goes with the last copy.
        var filled = Alchemy.Fill(first.Cauldron, Health, first.Hero.GearOrEmpty, []);
        var second = Alchemy.Brew(filled.Cauldron, first.Hero, []);
        Assert.Equal([Tripwire, Health, Mint, Health, Health], second.Hero.GearOrEmpty.Items);
        Assert.Equal([Mint, Health], second.Hero.GearOrEmpty.Favourites);
        Assert.Equal((CauldronRefusal.Lacking, "You lack Redcap Berry, Riverreed for Potion of Lesser Health."), Refused(Alchemy.Fill(second.Cauldron, Health, second.Hero.GearOrEmpty, []), Cauldron.Empty));

        // A poison is brewed the same way.
        var poison = Items.Catalogue.Recipes[Vial].Ingredients;
        Assert.Equal((Vial, "The cauldron bubbles: Toxic Vial goes into your pack."), Alchemy.Brew(Boxes([.. poison]), Hero(0, [.. poison]), [Vial]) is var brew ? (brew.Product, brew.Message) : default);
    }

    static (CauldronRefusal?, string) Refused(CauldronStep step, Cauldron before)
    {
        Assert.Equal(before, step.Cauldron);
        return (step.Refusal, step.Message);
    }

    /// <summary>A 21: a word for each click that does nothing, and nothing is changed.</summary>
    [Fact]
    public void EveryRefusalSaysWhy()
    {
        var pack = Pack(Mint, Berry, Reed, Reed, Tripwire);
        var (two, three) = (Boxes(Mint, Berry), Boxes(Mint, Berry, Reed));
        Assert.Equal((CauldronRefusal.BoxesFull, "All three boxes are full."), Refused(Alchemy.Put(three, Reed, pack, []), three));
        Assert.Equal((CauldronRefusal.NoneLeft, "You have no more Meadowmint."), Refused(Alchemy.Put(two, Mint, pack, []), two));
        Assert.Equal((CauldronRefusal.NoneLeft, "You have no more Wolf Fang."), Refused(Alchemy.Put(two, Fang, pack, []), two));
        Assert.Equal((CauldronRefusal.NotAnIngredient, "Tripwire is no ingredient."), Refused(Alchemy.Put(two, Tripwire, pack, []), two));
        Assert.Equal((CauldronRefusal.BoxEmpty, "Box 3 is empty."), Refused(Alchemy.Take(two, 2), two));
        Assert.Equal((CauldronRefusal.UnknownRecipe, "You don't know that recipe."), Refused(Alchemy.Fill(two, Vigor, Pack(Fang, Fat, Mint), []), two));
        Assert.Equal((CauldronRefusal.UnknownRecipe, "You don't know that recipe."), Refused(Alchemy.Fill(two, "a-recipe-of-a-mod-that-is-gone", pack, ["a-recipe-of-a-mod-that-is-gone"]), two));

        void Brew(CauldronRefusal why, string message, Cauldron boxes, params string[] carried)
        {
            var hero = Hero(0, carried);
            var brew = Alchemy.Brew(boxes, hero, []);
            Assert.Equal((why, message, null), (brew.Refusal, brew.Message, brew.Product));
            Assert.Same(hero, brew.Hero);
            Assert.Same(boxes, brew.Cauldron);
        }

        Brew(CauldronRefusal.BoxesNotFull, "Fill all three boxes first.", two, Mint, Berry, Reed);
        Brew(CauldronRefusal.Gone, "You don't have enough Meadowmint, Riverreed.", three, Berry, Tripwire);
        Brew(CauldronRefusal.Gone, "You don't have enough Meadowmint.", Boxes(Mint, Mint, Reed), Mint, Reed);
        Brew(CauldronRefusal.NoKnownRecipe, "These ingredients don't match a recipe you know. Nothing was used.", Boxes(Mint, Mint, Reed), Mint, Mint, Reed);
    }

    /// <summary>What three ingredients would make is never told to one who doesn't know the recipe (the survey, 4).</summary>
    [Fact]
    public void NobodyFindsARecipeByTrying()
    {
        var hero = Hero(0, [Mint, Mint, Fang, Fat]);
        (string?, CauldronStep, Brewing) Try(string last, params string[] learned)
        {
            var step = Alchemy.Put(Boxes(Fang, Fat), last, hero.GearOrEmpty, learned);
            return (Alchemy.Makes(step.Cauldron, learned), step, Alchemy.Brew(step.Cauldron, hero, learned));
        }

        var (unknown, put, brew) = Try(Mint);
        var (nonsense, _, failed) = Try(Mint, Vial);
        Assert.Equal((null, null, "Meadowmint placed in box 3."), (unknown, nonsense, put.Message));
        Assert.Equal((CauldronRefusal.NoKnownRecipe, failed.Refusal, failed.Message), (brew.Refusal!.Value, brew.Refusal, brew.Message));
        var (known, told, made) = Try(Mint, Vigor);
        Assert.Equal((Vigor, "Meadowmint placed. These make Draught of Vigor.", Vigor), (known, told.Message, made.Product));
    }

    // ---------- What lies in the boxes ----------

    /// <summary>A 17: it stays in the pack but counts as used.</summary>
    [Fact]
    public void WhatLiesInABoxIsUsed()
    {
        var hero = Hero(0, [Fang, Mint, Tripwire, Mint, Reed, Health, Mint, Berry, "ingredient-dragon-blood", "ingredient-oakbark"], Reed);
        var boxes = Boxes(Mint, Reed, Mint);
        Assert.Equal([Mint, Reed, Mint], boxes.Filled);
        // By rarity, then name; nothing left of one is still a row.
        Assert.Equal([Of(Mint, 1), Of("ingredient-oakbark", 1), Of(Berry, 1), Of(Reed, 0), Of(Fang, 1), Of("ingredient-dragon-blood", 1)], Alchemy.Loose(boxes, hero.GearOrEmpty));
        Assert.Equal([Of(Fang, 1), Of(Mint, 1), Of(Health, 1), Of(Berry, 1), Of("ingredient-dragon-blood", 1), Of("ingredient-oakbark", 1)], Trade.SellableIn(ShopKind.Apothecary, hero, boxes.Filled));
        Assert.Equal([Of(Mint, 3), Of(Reed, 1)], Trade.SellableIn(ShopKind.Apothecary, hero).Where(entry => entry.Item is Mint or Reed));
        // Its star isn't what keeps it.
        Assert.Equal(Trade.SellableIn(ShopKind.Apothecary, hero, boxes.Filled), Trade.UnstarredIn(ShopKind.Apothecary, hero, boxes.Filled));

        var sale = Trade.Sell(ShopKind.Apothecary, hero, [Of(Mint, 3), Of(Reed, 1)], TradeBonuses.None, boxes.Filled);
        Assert.Equal((1, 20), (sale.Count, sale.Silver));
        Assert.Equal([Fang, Tripwire, Mint, Reed, Health, Mint, Berry, "ingredient-dragon-blood", "ingredient-oakbark"], sale.Hero.GearOrEmpty.Items);
        // What the boxes hold is still there to brew, if it only made something.
        Assert.Equal(CauldronRefusal.NoKnownRecipe, Alchemy.Brew(boxes, sale.Hero, []).Refusal);
        Assert.Equal("Those items cannot be sold here.", Trade.Sell(ShopKind.Apothecary, hero, [Of(Reed, 1)], TradeBonuses.None, boxes.Filled).Message);
        // More in the boxes than in the pack is none, not one fewer.
        Assert.Equal([Of(Mint, 0)], Alchemy.Loose(boxes, Pack(Mint)));
    }

    [Fact]
    public void TheBoxesAreFilledFromTheFirstAndEmptiedOneByOne()
    {
        var pack = Pack(Mint, Berry, Reed, Fang, Fat);
        var boxes = Boxes(Mint, Berry, Reed);
        var taken = Alchemy.Take(boxes, 0);
        Assert.Equal((null, "Meadowmint taken out of box 1."), (taken.Refusal, taken.Message));
        Assert.Equal([null, Berry, Reed], taken.Cauldron.Boxes);
        taken = Alchemy.Take(taken.Cauldron, 2);
        Assert.Equal([Berry], taken.Cauldron.Filled);
        var put = Alchemy.Put(taken.Cauldron, Fang, pack, []);
        Assert.Equal([Fang, Berry, null], put.Cauldron.Boxes);
        Assert.Equal("Wolf Fang placed in box 1.", put.Message);
        // A recipe's button lays its own there, whatever lay there.
        var filled = Alchemy.Fill(put.Cauldron, Vigor, pack, [Vigor]);
        Assert.Equal((null, "The boxes hold the ingredients for Draught of Vigor."), (filled.Refusal, filled.Message));
        Assert.Equal(Items.Catalogue.Recipes[Vigor].Ingredients, filled.Cauldron.Boxes);
        Assert.Equal((Cauldron.Empty, "The boxes are empty.", null), AlchemyRules.Clear() is var clear ? (clear.Cauldron, clear.Message, clear.Refusal) : default);
        Assert.Equal((3, 0), (Cauldron.Empty.Boxes.Count, Cauldron.Empty.Filled.Count));
        Assert.Equal((Boxes(Mint, Berry), Boxes(Mint, Berry).GetHashCode()), (Boxes(Mint, Berry), Boxes(Mint, Berry).GetHashCode()));
        Assert.NotEqual(Boxes(Mint, Berry), Boxes(Berry, Mint));
    }

    // ---------- Recipes ----------

    static ShopStocks Offering(params string[] recipes) => new ShopStocks().With(Place, new ApothecaryStock { Recipes = recipes });

    [Fact]
    public void TheHeroKnowsTheFirstTwoAndWhatWasLearned()
    {
        Assert.Equal([Health, Mana], Alchemy.Known([]));
        // The plainest first, then by name; one that is gone stays in the save and does nothing.
        string[] learned = [Ascendance, "a-recipe-of-a-mod-that-is-gone", Vigor, "consumable-antidote", Vigor];
        Assert.Equal(["consumable-antidote", Vigor, Health, Mana, Ascendance], Alchemy.Known(learned));
        Assert.Equal([Vial], Alchemy.Offered(new() { Recipes = [Vigor, Vial, "a-recipe-of-another-mod", Health] }, learned));
        // The next window's three are drawn without them.
        var everyOther = Items.Catalogue.Recipes.Keys.Where(recipe => recipe is not (Vial or Health)).ToList();
        var stock = OldTowns.Shops.StockUpApothecary(new(), OldTowns.Town, 20, Alchemy.Known(everyOther), 0, Draws.From(1).Next).Apothecaries[Place];
        Assert.Equal([Vial], stock.Recipes);
    }

    [Fact]
    public void ARecipeCostsTenTimesItsPotionAndIsKnownForGood()
    {
        Assert.Equal(3500, Alchemy.PriceOf(Vigor, TradeBonuses.None));
        var (hero, stocks) = (Hero(3700, [Mint]), Offering(Vial, Vigor));
        var lesson = Alchemy.Learn(Place, Vigor, hero, [Ascendance], stocks, TradeBonuses.None);
        Assert.Equal((null, "You learn to brew Draught of Vigor. It is in your recipe list."), (lesson.Refusal, lesson.Message));
        Assert.Equal([Ascendance, Vigor], lesson.Learned);
        Assert.Equal(hero with { Purse = new() { Gold = 2 } }, lesson.Hero);
        Assert.Equal([Vial], Alchemy.Offered(stocks.Apothecaries[Place], lesson.Learned));

        void Refused(RecipeRefusal why, string message, string recipe, ActorSheet hero, ShopStocks stocks, params string[] learned)
        {
            var lesson = Alchemy.Learn(Place, recipe, hero, learned, stocks, TradeBonuses.None);
            Assert.Equal((why, message), (lesson.Refusal, lesson.Message));
            Assert.Same(hero, lesson.Hero);
            Assert.Same(learned, lesson.Learned);
        }

        Refused(RecipeRefusal.TooFewCoins, "You do not have enough coin for that recipe.", Vigor, Hero(3499, []), stocks);
        // A second click on it, before the row is gone.
        Refused(RecipeRefusal.AlreadyKnown, "You know how to brew Draught of Vigor already.", Vigor, hero, stocks, Vigor);
        Refused(RecipeRefusal.AlreadyKnown, "You know how to brew Potion of Lesser Health already.", Health, hero, Offering(Health));
        // GM6-P4: the offers changed under the click.
        Refused(RecipeRefusal.NotThere, "That recipe is no longer on offer.", Vigor, hero, Offering(Vial));
        Refused(RecipeRefusal.NotThere, "That recipe is no longer on offer.", Vigor, hero, new());
        Refused(RecipeRefusal.NotThere, "That recipe is no longer on offer.", "a-recipe-of-a-mod-that-is-gone", hero, Offering("a-recipe-of-a-mod-that-is-gone"));
    }

    /// <summary>GM6-37: a recipe costs ten times what the potion costs this hero, so a shop discount counts for both.</summary>
    [Fact]
    public void AShopDiscountCountsForRecipesToo()
    {
        var bonuses = new TradeBonuses(DiscountPercent: 10);
        Assert.Equal((315, 3150), (TradeRules.PriceOf(Items.Get(Vigor)!, bonuses), Alchemy.PriceOf(Vigor, bonuses)));
        // The potion's price is rounded down first: 350 less 7 % is 325.5.
        Assert.Equal(3250, Alchemy.PriceOf(Vigor, new(DiscountPercent: 7)));
        var lesson = Alchemy.Learn(Place, Vigor, Hero(3150, []), [], Offering(Vigor), bonuses);
        Assert.Equal((null, new Purse()), (lesson.Refusal, lesson.Hero.Purse));
        Assert.Equal(RecipeRefusal.TooFewCoins, Alchemy.Learn(Place, Vigor, Hero(3149, []), [], Offering(Vigor), bonuses).Refusal);
    }

    /// <summary>A mod's recipe has a name of its own, and can take two of one ingredient, which none of the game's does.</summary>
    [Fact]
    public void AModsRecipeMayTakeTwoOfOneAndHaveAnotherName()
    {
        using var scratch = new ScratchFolder();
        var assets = Path.Combine(RaceOracle.Engine, "Assets", "Data");
        const string folder = "data/alchemy/recipes";
        Directory.CreateDirectory(scratch["overlay/" + folder]);
        var recipe = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, folder, Vigor + ".json")))!.AsObject();
        recipe["ingredients"] = new JsonArray(Reed, Fang, Reed);
        File.WriteAllText(Path.Combine(scratch["overlay/" + folder], "a-cheaper-vigor.json"), recipe.ToJsonString());
        // A price that isn't whole (the record check reports it) is rounded before it is taken tenfold.
        const string potions = "data/items/consumables";
        Directory.CreateDirectory(scratch["overlay/" + potions]);
        var vial = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, potions, Vial + ".json")))!.AsObject();
        vial["priceSilver"] = 300.4;
        File.WriteAllText(Path.Combine(scratch["overlay/" + potions], Vial + ".json"), vial.ToJsonString());
        using var data = new VirtualFileSystem([Mount.Folder(assets), Mount.Folder(scratch["overlay"])]);
        var alchemy = new AlchemyRules(ItemRules.Load(data));
        const string Cheaper = "a-cheaper-vigor";

        Assert.Equal(3000, alchemy.PriceOf(Vial, TradeBonuses.None));
        Assert.Equal((3500, 3), (alchemy.PriceOf(Cheaper, TradeBonuses.None), alchemy.Known([Cheaper]).Count));
        Assert.Equal([Reed], alchemy.Lacking(Cheaper, Pack(Reed, Fang)));
        Assert.Equal([Reed, Fang], alchemy.Lacking(Cheaper, Pack(Reed)));
        Assert.Empty(alchemy.Lacking(Cheaper, Pack(Reed, Fang, Reed)));
        var hero = Hero(0, [Reed, Fang, Reed, Reed]);
        var boxes = alchemy.Fill(Cauldron.Empty, Cheaper, hero.GearOrEmpty, [Cheaper]).Cauldron;
        Assert.Equal((2, Cheaper, Of(Reed, 1)), (boxes.Count(Reed), alchemy.Makes(boxes, [Cheaper]), alchemy.Loose(boxes, hero.GearOrEmpty)[0]));
        // Known by its own name, not by what it makes.
        Assert.Null(alchemy.Makes(boxes, [Vigor]));
        var brew = alchemy.Brew(boxes, hero, [Cheaper]);
        Assert.Equal(Vigor, brew.Product);
        Assert.Equal([Reed, Vigor], brew.Hero.GearOrEmpty.Items);
    }

    // ---------- Her counter ----------

    [Fact]
    public void HealthAndManaPotionsNeverRunOut()
    {
        var always = OldTowns.Shops.AlwaysAtApothecary(20);
        var stocks = new ShopStocks().With(Place, new ApothecaryStock { Window = 3, Potions = [Of(Vigor, 1), Of(Vial, 2)], Ingredients = [Of(Mint, 10), Of(Vigor, 4)], Recipes = [Vial] }).With("willowford", new ApothecaryStock { Potions = [Of(Vigor, 5)] });
        Purchase Buy(string id, double silver, string place = Place) => Trade.Buy(ShopKind.Apothecary, place, id, Hero(silver, [Mint]), stocks, TradeBonuses.None, always);

        var bought = Buy(Health, 460);
        Assert.Equal((null, "Potion of Lesser Health purchased for 4 Gold · 50 Silver."), (bought.Refusal, bought.Message));
        Assert.Same(stocks, bought.Stocks);
        Assert.Equal((new Purse { Silver = 10 }, Mint + " " + Health), (bought.Hero.Purse, string.Join(" ", bought.Hero.GearOrEmpty.Items)));
        // Where nobody has looked at the shelves yet too, but only those of the hero's level.
        Assert.Null(Buy(Mana, 400, "alderkeep").Refusal);
        Assert.Equal((PurchaseRefusal.NotThere, "Potion of Greater Health is no longer on the shelf."), Buy("consumable-potion-of-greater-health", 90000) is var greater ? (greater.Refusal, greater.Message) : default);
        Assert.Equal((PurchaseRefusal.TooFewCoins, "You do not have enough coin for Potion of Lesser Health."), Buy(Health, 449) is var poor ? (poor.Refusal, poor.Message) : default);
        // The discount is the hero's everywhere.
        Assert.Equal("Potion of Lesser Health purchased for 4 Gold · 5 Silver.", Trade.Buy(ShopKind.Apothecary, Place, Health, Hero(405, []), stocks, new(0, 0, 10), always).Message);
        Assert.Equal(PurchaseRefusal.NotThere, Trade.Buy(ShopKind.Apothecary, Place, "consumable-of-a-mod-that-is-gone", Hero(405, []), stocks, TradeBonuses.None, ["consumable-of-a-mod-that-is-gone"]).Refusal);

        // Should one be drawn as well (a mod's), it is bought from the endless ones.
        var both = stocks.With(Place, new ApothecaryStock { Potions = [Of(Health, 1)] });
        Assert.Same(both, Trade.Buy(ShopKind.Apothecary, Place, Health, Hero(450, []), both, TradeBonuses.None, always).Stocks);

        // What is drawn gets fewer, on its own shelf in its own settlement.
        var last = Buy(Vigor, 350);
        Assert.Equal(stocks.With(Place, stocks.Apothecaries[Place] with { Potions = [Of(Vigor, 0), Of(Vial, 2)] }), last.Stocks);
        Assert.Equal((PurchaseRefusal.SoldOut, "Draught of Vigor is sold out."), Trade.Buy(ShopKind.Apothecary, Place, Vigor, Hero(350, []), last.Stocks, TradeBonuses.None, always) is var gone ? (gone.Refusal, gone.Message) : default);
        Assert.Equal(stocks.With(Place, stocks.Apothecaries[Place] with { Ingredients = [Of(Mint, 9), Of(Vigor, 4)] }), Buy(Mint, 40).Stocks);
        // Her shelves aren't the General Store's.
        Assert.Equal(PurchaseRefusal.NotThere, Trade.Buy(ShopKind.General, Place, Vigor, Hero(350, []), stocks, TradeBonuses.None).Refusal);
    }
}
