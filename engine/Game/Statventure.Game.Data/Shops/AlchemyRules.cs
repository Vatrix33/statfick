using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>Why the cauldron didn't do what was asked.</summary>
public enum CauldronRefusal
{
    /// <summary>All three boxes hold something already.</summary>
    BoxesFull,
    NotAnIngredient,
    /// <summary>The pack has no copy of it that isn't in a box already.</summary>
    NoneLeft,
    BoxEmpty,
    UnknownRecipe,
    /// <summary>The pack hasn't what the chosen recipe takes.</summary>
    Lacking,
    /// <summary>Brewing takes three ingredients.</summary>
    BoxesNotFull,
    /// <summary>What lies in a box has left the pack since.</summary>
    Gone,
    /// <summary>The three make nothing, or something the hero doesn't know: which of the two is never said.</summary>
    NoKnownRecipe,
}

/// <summary>The boxes after a click (the very same when it was refused), and what the status line says.</summary>
public sealed record CauldronStep(Cauldron Cauldron, string Message, CauldronRefusal? Refusal = null);

/// <summary>
/// A brew: the hero and the boxes after it (the very same when it was refused), what the status line says, and what was brewed, one
/// more of the save's potions brewed (GM6-P10).
/// </summary>
public sealed record Brewing(ActorSheet Hero, Cauldron Cauldron, string Message, string? Product = null, CauldronRefusal? Refusal = null);

/// <summary>Why a recipe wasn't bought.</summary>
public enum RecipeRefusal
{
    /// <summary>The Apothecary doesn't offer it: the goods changed under the click (GM6-P4).</summary>
    NotThere,
    AlreadyKnown,
    TooFewCoins,
}

/// <summary>A recipe bought: the hero and the recipes learned after it (the very same when it was refused), and what the Apothecary says.</summary>
public sealed record Lesson(ActorSheet Hero, IReadOnlyList<string> Learned, string Message, RecipeRefusal? Refusal = null);

/// <summary>
/// Recipes and brewing at the Apothecary's (GM6 step A6; Docs/Game/Towns.md, "How it works"; the old <c>apothecary.js</c> 155–281).
/// Pure as <see cref="TradeRules"/>, which sells her potions and ingredients and buys the hero's. Brewing is the same in every
/// settlement, costs nothing but the ingredients, never fails, takes no time and no draw, and makes one potion at a time
/// (P31). Whether the hero may do it now (in the settlement, no battle, no encounter waiting) is the caller's.
/// <para>
/// A recipe is named by its own id, the hero's by the list of those <b>learned</b>, in the order they were bought: what the save
/// holds (GM6-P10). Those known from the start aren't in it, and one whose mod is gone does nothing there.
/// </para>
/// </summary>
public sealed class AlchemyRules(ItemRules items)
{
    /// <summary>A recipe costs ten times what it makes (P14).</summary>
    const int PriceFactor = 10;

    IReadOnlyDictionary<string, AlchemyRecipe> Recipes => items.Catalogue.Recipes;

    // The catalogue has no recipe without its product.
    ItemConsumable ProductOf(string recipe) => items.Catalogue.Consumables[Recipes[recipe].Product];

    // ---------- Recipes ----------

    bool Knows(string recipe, IReadOnlyCollection<string> learned) => Recipes.TryGetValue(recipe, out var entry) && (entry.KnownFromStart || learned.Contains(recipe));

    /// <summary>The recipes the hero knows, the plainest first, then by name: as the Brewing menu lists them, and what an Apothecary's stock is drawn without (<see cref="StockMaker.StockUpApothecary"/>).</summary>
    public IReadOnlyList<string> Known(IReadOnlyCollection<string> learned) =>
        [.. Recipes.Keys.Where(recipe => Knows(recipe, learned)).OrderBy(recipe => StockRules.Rank(ProductOf(recipe).Rarity)).ThenBy(recipe => ProductOf(recipe).Name, StringComparer.Ordinal)];

    /// <summary>The recipes on offer: those of the stock the hero hasn't learned since.</summary>
    public IReadOnlyList<string> Offered(ApothecaryStock stock, IReadOnlyCollection<string> learned) =>
        [.. stock.Recipes.Where(recipe => Recipes.ContainsKey(recipe) && !Knows(recipe, learned))];

    /// <summary>What a recipe costs the party, in silver: ten times what its potion costs them (GM6-37).</summary>
    public double PriceOf(string recipe, TradeBonuses bonuses) => TradeRules.PriceOf(items.GetOrUnavailable(Recipes[recipe].Product), bonuses) * PriceFactor;

    /// <summary>Buys a recipe the settlement's Apothecary offers: it is the hero's for good. The goods given are those of now, as for <see cref="TradeRules.Buy"/>.</summary>
    public Lesson Learn(string settlement, string recipe, ActorSheet hero, IReadOnlyList<string> learned, ShopStocks stocks, TradeBonuses bonuses)
    {
        if (!Recipes.ContainsKey(recipe) || stocks.Apothecaries.GetValueOrDefault(settlement)?.Recipes.Contains(recipe) != true)
            return Refused(RecipeRefusal.NotThere, "That recipe is no longer on offer.");
        var name = ProductOf(recipe).Name;
        if (Knows(recipe, learned))
            return Refused(RecipeRefusal.AlreadyKnown, $"You know how to brew {name} already.");
        return ShopRules.Spend(hero.Purse, PriceOf(recipe, bonuses)) is { } purse
            ? new(hero with { Purse = purse }, [.. learned, recipe], $"You learn to brew {name}. It is in your recipe list.")
            : Refused(RecipeRefusal.TooFewCoins, "You do not have enough coin for that recipe.");

        Lesson Refused(RecipeRefusal why, string message) => new(hero, learned, message, why);
    }

    /// <summary>The ingredients of a recipe the pack has too few of, each once: with none missing its button is "Use".</summary>
    public IReadOnlyList<string> Lacking(string recipe, ActorGear pack) => TooFew(Recipes[recipe].Ingredients, pack);

    static List<string> TooFew(IReadOnlyList<string> needed, ActorGear pack) =>
        [.. needed.Distinct().Where(id => pack.Count(id) < needed.Count(other => other == id))];

    // ---------- The boxes ----------

    /// <summary>The pack's ingredients, the plainest first, then by name, each with its copies that aren't in a box (0 when all are).</summary>
    public IReadOnlyList<ShopEntry> Loose(Cauldron cauldron, ActorGear pack) =>
        [.. pack.Items.Distinct().Where(items.Catalogue.Ingredients.ContainsKey)
            .OrderBy(id => StockRules.Rank(items.Catalogue.Ingredients[id].Rarity)).ThenBy(NameOf, StringComparer.Ordinal)
            .Select(id => new ShopEntry { Item = id, Quantity = Math.Max(0, pack.Count(id) - cauldron.Count(id)) })];

    /// <summary>The recipe the boxes hold, in whatever order; none for one the hero doesn't know, as for three that make nothing, so that nobody finds a recipe by trying.</summary>
    public string? Makes(Cauldron cauldron, IReadOnlyCollection<string> learned) =>
        items.Catalogue.RecipeOf(cauldron.Filled) is { } recipe && Knows(recipe, learned) ? recipe : null;

    /// <summary>Lays one copy of an ingredient into the first empty box.</summary>
    public CauldronStep Put(Cauldron cauldron, string id, ActorGear pack, IReadOnlyCollection<string> learned)
    {
        var box = cauldron.Boxes.ToList().IndexOf(null);
        if (box < 0)
            return new(cauldron, "All three boxes are full.", CauldronRefusal.BoxesFull);
        if (!items.Catalogue.Ingredients.ContainsKey(id))
            return new(cauldron, $"{NameOf(id)} is no ingredient.", CauldronRefusal.NotAnIngredient);
        if (pack.Count(id) <= cauldron.Count(id))
            return new(cauldron, $"You have no more {NameOf(id)}.", CauldronRefusal.NoneLeft);
        var after = cauldron.With(box, id);
        return new(after, Makes(after, learned) is { } recipe ? $"{NameOf(id)} placed. These make {ProductOf(recipe).Name}." : $"{NameOf(id)} placed in box {box + 1}.");
    }

    /// <summary>Takes out what lies in a box (0 to 2).</summary>
    public CauldronStep Take(Cauldron cauldron, int box) => cauldron.Boxes[box] is { } id
        ? new(cauldron.With(box, null), $"{NameOf(id)} taken out of box {box + 1}.")
        : new(cauldron, $"Box {box + 1} is empty.", CauldronRefusal.BoxEmpty);

    /// <summary>Empties all three boxes.</summary>
    public static CauldronStep Clear() => new(Cauldron.Empty, "The boxes are empty.");

    /// <summary>Lays a known recipe's ingredients into the boxes, whatever lay there.</summary>
    public CauldronStep Fill(Cauldron cauldron, string recipe, ActorGear pack, IReadOnlyCollection<string> learned)
    {
        if (!Knows(recipe, learned))
            return new(cauldron, "You don't know that recipe.", CauldronRefusal.UnknownRecipe);
        var name = ProductOf(recipe).Name;
        return Lacking(recipe, pack) is { Count: > 0 } lacking
            ? new(cauldron, $"You lack {NamesOf(lacking)} for {name}.", CauldronRefusal.Lacking)
            : new(Cauldron.Of(Recipes[recipe].Ingredients), $"The boxes hold the ingredients for {name}.");
    }

    /// <summary>
    /// Brews what lies in the boxes: the first copies leave the pack, a favourite's star with the last one (fault A 18), and the
    /// potion or poison goes straight to the pack's end (GM6-4: in the old game it waited on the cauldron, and was lost with the
    /// window or the game).
    /// </summary>
    public Brewing Brew(Cauldron cauldron, ActorSheet hero, IReadOnlyCollection<string> learned)
    {
        var (gear, filled) = (hero.GearOrEmpty, cauldron.Filled);
        if (filled.Count < AlchemyRecipe.Boxes)
            return Refused(CauldronRefusal.BoxesNotFull, "Fill all three boxes first.");
        if (TooFew(filled, gear) is { Count: > 0 } gone)
            return Refused(CauldronRefusal.Gone, $"You don't have enough {NamesOf(gone)}.");
        if (Makes(cauldron, learned) is not { } recipe)
            return Refused(CauldronRefusal.NoKnownRecipe, "These ingredients don't match a recipe you know. Nothing was used.");
        var product = Recipes[recipe].Product;
        return new(hero with { Gear = filled.Aggregate(gear, (left, id) => left.Without(id)).With(product) }, Cauldron.Empty,
            $"The cauldron bubbles: {ProductOf(recipe).Name} goes into your pack.", product);

        Brewing Refused(CauldronRefusal why, string message) => new(hero, cauldron, message, Refusal: why);
    }

    string NameOf(string id) => items.GetOrUnavailable(id).Name;

    string NamesOf(IEnumerable<string> ids) => string.Join(", ", ids.Select(NameOf));
}
