using System.Globalization;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;
using static Statventure.Game.Screens.Shops.ShopMarkup;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// The Apothecary's words and rows (GM6 step B4; Docs/Game/Towns.md, "How it works"; <c>old-game/scripts/apothecary.js</c> 17–23,
/// 163–195 and 296–305), over the rows and the details every shop has (<see cref="ShopMarkup"/>). A row's entry is an item's id, for
/// a recipe the recipe's own.
/// </summary>
static class ApothecaryMarkup
{
    // ---------- Words ----------

    public const string Title = "Potions and <em>poisons</em>";

    /// <summary>What she always has and how many other kinds, sold-out ones too: how many there are until the next goods.</summary>
    public static string PotionsLine(int others) => "Health and Mana Potions are always in stock." + others switch
    {
        0 => "",
        1 => $" 1 other potion or poison, {Restocked}.",
        _ => $" {others} other potions and poisons, {Restocked}.",
    };

    static string Restocked { get; } = string.Create(CultureInfo.InvariantCulture, $"restocked every {StockRules.WindowMinutes / 60} hours");

    /// <summary>The true number of the region's rarer ingredients (GM6-14).</summary>
    public static string IngredientsLine(int rarer) => rarer == 0 ? "Every common ingredient. This region has no rarer ones of its own."
        : $"Every common ingredient, and {rarer} of this region's rarer ones.";

    /// <summary>How many recipes she really offers (GM6-24): none when the hero has learned hers, or knows all there are.</summary>
    /// <param name="unknown">How many of all the recipes the hero doesn't know.</param>
    /// <param name="all">How many recipes there are.</param>
    public static string RecipesLine(int offered, int unknown, int all) =>
        unknown == 0 ? $"You know all {all} recipes."
        : offered == 0 ? "You have learned every recipe here. New goods bring others."
        : (offered switch { 1 => "One recipe", 2 => "Two recipes", 3 => "Three recipes", _ => $"{offered} recipes" }) + " you don't know yet. A recipe is yours for good once bought.";

    public const string BrewingLine = "Place three ingredients in the boxes and brew. Brewing costs nothing but the ingredients; their order doesn't matter.";

    public const string SellLine = "The apothecary buys potions, poisons and ingredients at half price.";

    /// <summary>In Brewing, where the other menus count down to the next goods.</summary>
    public static string KnownRecipes(int known, int all) => $"Known recipes: {known} of {all}";

    /// <summary>The details while no entry was pointed at yet.</summary>
    public const string NothingPointedAt = "Hover over an entry to see it in full.";

    static string KindOf(GameItem item) => item.Consumable is { } consumable ? ItemRules.ConsumableKind(consumable) : "Ingredient";

    // ---------- Rows ----------

    /// <summary>A potion, a poison or an ingredient on her shelf (<c>itemRow</c>, 163).</summary>
    /// <param name="left">How many there are; none: it never runs out.</param>
    public static string GoodRow(string id, int? left, ShopState state)
    {
        var item = state.Items.GetOrUnavailable(id);
        var soldOut = left <= 0;
        var poor = !state.Rules.CanPay(item, state.Hero, state.Bonuses);
        return Row(id, item.Name, $"{RarityTag(item.Rarity)} {KindOf(item)} · {(left is { } several ? $"×{several} available" : "always in stock")} · ×{state.Hero.GearOrEmpty.Count(id)} owned",
            state.Pack.ShopPrice(item), Button("data-buy-item", id, soldOut ? "Sold out" : poor ? "Cannot afford" : "Buy", soldOut || poor),
            RarityClass(item, state.Pack.Context.Limitless) + (soldOut ? " is-sold-out" : ""));
    }

    /// <summary>A recipe on offer (<c>recipeOfferRow</c>, 173), with the picture of what it makes.</summary>
    public static string OfferRow(string recipe, ShopState state)
    {
        var (product, price) = (ProductOf(recipe, state), state.Alchemy.PriceOf(recipe, state.Bonuses));
        var poor = ShopRules.WalletValue(state.Hero.Purse) < price;
        return Row(recipe, "Recipe: " + product.Name, $"{RarityTag(product.Rarity)} {KindOf(product)} recipe", ShopRules.FormatPrice(price),
            Button("data-learn-recipe", recipe, poor ? "Cannot afford" : "Buy", poor), RarityClass(product, state.Pack.Context.Limitless));
    }

    /// <summary>A recipe the hero knows (<c>knownRecipeRow</c>, 178): its ingredients, each with how many the pack has, and "Use" when they are all there.</summary>
    public static string KnownRow(string recipe, ShopState state)
    {
        var (product, pack) = (ProductOf(recipe, state), state.Hero.GearOrEmpty);
        var ready = state.Alchemy.Lacking(recipe, pack).Count == 0;
        var parts = state.Items.Catalogue.Recipes[recipe].Ingredients
            .Select(id => $"{E(state.Items.GetOrUnavailable(id).Name)} <b class=\"{(pack.Count(id) > 0 ? "recipe-have" : "recipe-missing")}\">×{pack.Count(id)}</b>");
        return Row(recipe, product.Name, $"{RarityTag(product.Rarity)} {string.Join(" · ", parts)}", null, Button("data-use-recipe", recipe, ready ? "Use" : "View"),
            RarityClass(product, state.Pack.Context.Limitless) + (ready ? " is-ready" : ""));
    }

    /// <summary>What a recipe makes.</summary>
    public static GameItem ProductOf(string recipe, ShopState state) => state.Items.GetOrUnavailable(state.Items.Catalogue.Recipes[recipe].Product);

    // ---------- The line above the details (renderDetail, 296–305) ----------

    public static string GoodNote(string id, int? left, ShopState state) => left <= 0 ? "Sold out" : "Price " + state.Pack.ShopPrice(state.Items.GetOrUnavailable(id));

    public static string OfferNote(string recipe, ShopState state) =>
        $"Recipe price {ShopRules.FormatPrice(state.Alchemy.PriceOf(recipe, state.Bonuses))} · teaches you to brew it from " +
        string.Join(", ", state.Items.Catalogue.Recipes[recipe].Ingredients.Select(id => state.Items.GetOrUnavailable(id).Name));

    public static string SellNote(string id, ShopState state) => $"Sells for {state.Pack.SellPrice(state.Items.GetOrUnavailable(id))} each";
}
