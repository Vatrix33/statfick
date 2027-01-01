using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// What the shops' rules need to know of a settlement: its id and region, whether it is a castle city (else a town), and
/// whether Vampiric pieces are sold there (Nocturne Keep: the old <c>requiresClass: "vampire"</c>). GM4's settlements give it.
/// </summary>
public sealed record ShopSettlement(string Id, string RegionId, bool CastleCity, bool Vampiric = false);

/// <summary>Something a shop can stock, by its id and rarity; a recipe's rarity is its product's.</summary>
public record ShopGood(string Id, string Rarity);

/// <summary>A potion or poison the Apothecary draws.</summary>
public sealed record ShopPotion(string Id, string Rarity, bool Poison) : ShopGood(Id, Rarity);

/// <summary>A Health or Mana Potion.</summary>
public sealed record ShopResourcePotion(string Id, string Rarity, bool Mana) : ShopGood(Id, Rarity);

/// <summary>An ingredient; its name orders the shelf.</summary>
public sealed record ShopIngredient(string Id, string Rarity, string Name) : ShopGood(Id, Rarity);

/// <summary>A spell a Magic Tower and the Institute can teach.</summary>
public sealed record ShopSpell(string Id, int Tier);

/// <summary>
/// Everything stock is drawn from besides the forge's pieces, handed in (GM6-P1): each list in the order of its data, which is
/// the order the draws pick by. A list left empty leaves its shelf empty.
/// </summary>
public sealed record ShopGoods
{
    /// <summary>What a General Store can have: traps and Camping Supplies.</summary>
    public IReadOnlyList<ShopGood> General { get; init; } = [];

    /// <summary>The potions and poisons an Apothecary draws from: all but the Health and Mana Potions.</summary>
    public IReadOnlyList<ShopPotion> Potions { get; init; } = [];

    /// <summary>The Health and Mana Potions, always there.</summary>
    public IReadOnlyList<ShopResourcePotion> ResourcePotions { get; init; } = [];

    /// <summary>Every ingredient.</summary>
    public IReadOnlyList<ShopIngredient> Ingredients { get; init; } = [];

    /// <summary>The ingredients found in each region, by its id (GM6-P9), the common ones among them or not. A region left out has none of its own.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> RegionIngredients { get; init; } = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>Every recipe, by its own id, with its product's rarity.</summary>
    public IReadOnlyList<ShopGood> Recipes { get; init; } = [];

    /// <summary>Every spell that is for sale (the old game's 388 in the tests that hold the draws to it: GM7-P17).</summary>
    public IReadOnlyList<ShopSpell> Spells { get; init; } = [];

    /// <summary>
    /// The lists as the items' and the spells' records have them, a mod's among them. The regions' ingredients aren't in those records yet:
    /// <see cref="IngredientSources"/> stands in (GM6-P9). A spell that calls a creature the game doesn't have isn't on offer (GM7-10).
    /// </summary>
    public static ShopGoods Of(ItemCatalogue items, SpellCatalogue spells) => new()
    {
        General = [.. items.GeneralGoods.Select(good => new ShopGood(good.Key, good.Value.Rarity))],
        Potions = [.. items.AlchemyGoods.Select(potion => new ShopPotion(potion.Key, potion.Value.Rarity, potion.Value.Use == ItemConsumable.Poison))],
        ResourcePotions = [.. items.Consumables.Where(potion => potion.Value.Resource != ItemConsumable.NoResource)
            .Select(potion => new ShopResourcePotion(potion.Key, potion.Value.Rarity, potion.Value.Resource == ItemConsumable.Mana))],
        Ingredients = [.. items.Ingredients.Select(ingredient => new ShopIngredient(ingredient.Key, ingredient.Value.Rarity, ingredient.Value.Name))],
        RegionIngredients = IngredientSources.ByRegion,
        Recipes = [.. items.Recipes.Select(recipe => new ShopGood(recipe.Key, items.Consumables[recipe.Value.Product].Rarity))],
        Spells = [.. spells.Spells.Where(spell => spell.Value.InShops && spells.HasCreaturesOf(spell.Value)).Select(spell => new ShopSpell(spell.Key, spell.Value.Tier))],
    };
}

/// <summary>What the port changed of the old shops' stock (GM6-3, GM6-8): the tests set the old numbers to hold all the rest to the old game.</summary>
public sealed record StockSettings
{
    /// <summary>How long goods last, in minutes (<see cref="StockRules.WindowMinutes"/>).</summary>
    public double WindowMinutes { get; init; } = StockRules.WindowMinutes;

    /// <summary>What every General Store has besides what it draws, by id: the Camping Supplies (GM6-8, GM6-P7).</summary>
    public IReadOnlyList<string> AlwaysInGeneralStores { get; init; } = [RestRules.CampingSupplies];
}
