using System.Text.Json;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The old towns as the shops' rules take them (GM6 step A3): the settlements and the lists stock is drawn from, out of the
/// oracle's results (<c>town-data</c>; a region's own ingredients from <c>town-apothecary</c>, the spells from
/// <c>town-stock</c>), until the records and the settlements come.
/// </summary>
static class OldTowns
{
    static readonly Lazy<Dictionary<string, ShopSettlement>> LazySettlements = new(() => List("settlements").EnumerateArray().Select(place => new ShopSettlement(
            place.GetProperty("id").GetString()!, place.GetProperty("region").GetString()!, place.GetProperty("kind").GetString() == "Castle city",
            place.TryGetProperty("requiresClass", out var needed) && needed.GetString() == "vampire"))
        .ToDictionary(place => place.Id));

    static readonly Lazy<ShopGoods> LazyGoods = new(ReadGoods);

    /// <summary>The 27 settlements by id.</summary>
    public static IReadOnlyDictionary<string, ShopSettlement> Settlements => LazySettlements.Value;

    public static ShopSettlement Castle => Settlements["alderkeep"];
    public static ShopSettlement Town => Settlements["millhaven"];

    /// <summary>The old game's goods, each list in its own order.</summary>
    public static ShopGoods Goods => LazyGoods.Value;

    /// <summary>The old shops' own numbers: goods for six hours, Camping Supplies drawn like the rest.</summary>
    public static StockSettings OldSettings { get; } = new() { WindowMinutes = 360, AlwaysInGeneralStores = [] };

    /// <summary>The shops as they are in the port.</summary>
    public static StockMaker Shops { get; } = new(ItemRulesTests.Rules, Goods);

    /// <summary>The shops as the old game had them.</summary>
    public static StockMaker OldShops { get; } = new(ItemRulesTests.Rules, Goods, OldSettings);

    static JsonElement List(string name) =>
        OldGameReference.Load("town-data").Cases.First(c => c.Input.TryGetProperty("list", out var list) && list.GetString() == name).Output;

    static ShopGoods ReadGoods()
    {
        var items = OldGameReference.Load("town-data").Cases.Where(c => c.Input.TryGetProperty("item", out _) && !c.Input.TryGetProperty("alchemist", out _))
            .ToDictionary(c => c.Input.GetProperty("item").GetString()!, c => c.Output);
        IEnumerable<string> Ids(string list) => List(list).EnumerateArray().Select(id => id.GetString()!);
        string Rarity(string id) => items[id].GetProperty("rarity").GetString()!;
        return new()
        {
            General = [.. Ids("General Store").Select(id => new ShopGood(id, Rarity(id)))],
            Potions = [.. Ids("Apothecary's potions").Select(id => new ShopPotion(id, Rarity(id), items[id].TryGetProperty("poison", out var poison) && poison.GetBoolean()))],
            // As the data has them, not as the shop sorts them.
            ResourcePotions = [.. items.Where(item => item.Value.TryGetProperty("potionResource", out _))
                .Select(item => new ShopResourcePotion(item.Key, Rarity(item.Key), item.Value.GetProperty("potionResource").GetString() == "mana"))],
            Ingredients = [.. items.Where(item => item.Value.GetProperty("category").GetString() == "ingredient")
                .Select(item => new ShopIngredient(item.Key, Rarity(item.Key), item.Value.GetProperty("name").GetString()!))],
            RegionIngredients = OldGameReference.Load("town-apothecary").Cases
                .Where(c => c.Input.TryGetProperty("region", out _) && !c.Input.TryGetProperty("beforeAnyBattle", out _))
                .ToDictionary(c => c.Input.GetProperty("region").GetString()!, c => (IReadOnlyList<string>)[.. c.Output.EnumerateArray().Select(id => id.GetString()!)]),
            Recipes = [.. OldGameReference.Load("town-data").Cases.Where(c => c.Input.TryGetProperty("recipe", out _))
                .Select(c => new ShopGood(c.Input.GetProperty("recipe").GetString()!, c.Output.GetProperty("rarity").GetString()!))],
            Spells = [.. OldGameReference.Load("town-stock").Cases.Single(c => c.Input.TryGetProperty("list", out _)).Output.EnumerateArray()
                .Select(spell => new ShopSpell(spell[0].GetString()!, spell[1].GetInt32()))],
        };
    }
}

/// <summary>Draws a test gives and counts: a list that ends, or a seeded source that doesn't.</summary>
sealed class Draws
{
    readonly Func<double> _next;

    /// <summary>The draws taken so far.</summary>
    public List<double> Taken { get; } = [];

    Draws(Func<double> next) => _next = next;

    public double Next()
    {
        var value = _next();
        Taken.Add(value);
        return value;
    }

    /// <summary>These, and no more: one draw too many is a failure.</summary>
    public static Draws Of(IReadOnlyList<double> values)
    {
        var at = 0;
        return new(() => at < values.Count ? values[at++] : throw new InvalidOperationException($"more than the {values.Count} draws there are"));
    }

    /// <summary>As many as asked for, from a seed.</summary>
    public static Draws From(ulong seed) => new(() => Data.SplitMix64.NextDouble(ref seed));

    /// <summary>The same number every time.</summary>
    public static Draws Always(double value) => new(() => value);
}
