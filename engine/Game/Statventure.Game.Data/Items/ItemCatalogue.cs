using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// The catalogue's items from the game's data (GM3 step 8; the consumables, ingredients and recipes GM6 step A2): each kind's
/// entries directly in its folder whose names its name rule reads (<see cref="ArtifactNameRule"/>, <see cref="KeyItemNameRule"/>,
/// <see cref="ConsumableNameRule"/>, <see cref="IngredientNameRule"/>: an entry named otherwise is passed over, as the old
/// loader refused an id without its start), by id, in the old files' order (<c>order</c>, the same number by id).
/// <see cref="Load"/> is the game's (an entry there of another kind is the data's <see cref="DataFileException"/>, as for the
/// races and the forge); <see cref="Read"/> the checks' and the screens' (it passes over an entry that doesn't read, so one bad
/// entry keeps only itself out, GM6-P6). The records are the files' as written; <see cref="ArtifactLoading.Load"/> gives an
/// artifact as the old loader gave it.
/// </summary>
public sealed class ItemCatalogue
{
    readonly Dictionary<string, string> _byIngredients = new(StringComparer.Ordinal);

    ItemCatalogue(VirtualFileSystem data, bool strict)
    {
        Artifacts = Entries<ItemArtifact>(data, ItemNames.ArtifactsFolder, ArtifactNameRule.Instance, strict, a => a.Order);
        KeyItems = Entries<ItemKeyItem>(data, ItemNames.KeyItemsFolder, KeyItemNameRule.Instance, strict, k => k.Order);
        Consumables = Entries<ItemConsumable>(data, ItemNames.ConsumablesFolder, ConsumableNameRule.Instance, strict, c => c.Order);
        Ingredients = Entries<ItemIngredient>(data, ItemNames.IngredientsFolder, IngredientNameRule.Instance, strict, i => i.Order);
        Recipes = Brewable(data, AllRecipes(data, strict), strict);
    }

    /// <summary>The artifacts by id, in their order.</summary>
    public IReadOnlyDictionary<string, ItemArtifact> Artifacts { get; }

    /// <summary>The key items by id, in their order.</summary>
    public IReadOnlyDictionary<string, ItemKeyItem> KeyItems { get; }

    /// <summary>The consumables by id, in their order.</summary>
    public IReadOnlyDictionary<string, ItemConsumable> Consumables { get; }

    /// <summary>The ingredients by id, in their order.</summary>
    public IReadOnlyDictionary<string, ItemIngredient> Ingredients { get; }

    /// <summary>
    /// The recipes by id, in their order: those that can be brewed. One whose product or ingredients the catalogue hasn't, and one
    /// that takes the same three ingredients as another, is left out by <see cref="Read"/> and the data's
    /// <see cref="DataFileException"/> for <see cref="Load"/>. The mod check refuses both; two mods can still each be right alone.
    /// Of two recipes with the same three the one stays whose entry was there first, the game's before any mod's (GM6-38),
    /// then the one an earlier mod gives, then the one before in their order.
    /// </summary>
    public IReadOnlyDictionary<string, AlchemyRecipe> Recipes { get; }

    /// <summary>The id of the recipe that these three ingredients make, in any order (the old <c>matchRecipe</c>, alchemy-engine.js 44–48), or none.</summary>
    public string? RecipeOf(IEnumerable<string> ingredients) => _byIngredients.GetValueOrDefault(Three(ingredients));

    /// <summary>The ingredients of a rarity, in their order (the Apothecary has every common one).</summary>
    public IEnumerable<KeyValuePair<string, ItemIngredient>> IngredientsOf(string rarity) => Ingredients.Where(entry => entry.Value.Rarity == rarity);

    /// <summary>
    /// What a General Store can sell, in the catalogue's order (the old <c>purchasableItem</c> without weapons and armour, shop.js
    /// 153–157): the camping supplies and the traps; potions and poisons are the Apothecary's alone.
    /// </summary>
    public IEnumerable<KeyValuePair<string, ItemConsumable>> GeneralGoods =>
        Consumables.Where(entry => entry.Value.Use is not (ItemConsumable.Potion or ItemConsumable.Poison));

    /// <summary>
    /// What the Apothecary's changing shelf is drawn from, in the catalogue's order (the old <c>alchemyPool</c>, apothecary.js
    /// 134): the poisons and the potions that aren't one of the ten Health and Mana Potions, which she always has.
    /// </summary>
    public IEnumerable<KeyValuePair<string, ItemConsumable>> AlchemyGoods => Consumables.Where(entry => entry.Value.IsAlchemy);

    /// <summary>The items in <paramref name="data"/>; an entry in their folders that isn't of its folder's kind is the data's <see cref="DataFileException"/>.</summary>
    public static ItemCatalogue Load(VirtualFileSystem data) => new(data, strict: true);

    /// <summary>The items in <paramref name="data"/> as the checks read them: an entry that doesn't read as its folder's kind passed over.</summary>
    public static ItemCatalogue Read(VirtualFileSystem data) => new(data, strict: false);

    /// <summary>Three ingredients whatever their order (the old <c>[...ids].sort().join("|")</c>).</summary>
    internal static string Three(IEnumerable<string> ingredients) => string.Join('|', ingredients.Order(StringComparer.Ordinal));

    /// <summary>Every recipe that reads, whether it can be brewed or not, in their order (the recipes' own check).</summary>
    internal static IReadOnlyDictionary<string, AlchemyRecipe> ReadRecipes(VirtualFileSystem data) => AllRecipes(data, strict: false);

    static IReadOnlyDictionary<string, AlchemyRecipe> AllRecipes(VirtualFileSystem data, bool strict) =>
        Entries<AlchemyRecipe>(data, ItemNames.RecipesFolder, NameRule.Plain, strict, r => r.Order);

    IReadOnlyDictionary<string, AlchemyRecipe> Brewable(VirtualFileSystem data, IReadOnlyDictionary<string, AlchemyRecipe> recipes, bool strict)
    {
        var leftOut = new HashSet<string>(StringComparer.Ordinal);
        var byAge = recipes.Select(entry => (entry.Key, entry.Value, Layers: data.LayersOf(ItemNames.RecipePath(entry.Key))));
        foreach (var (id, recipe, _) in byAge.OrderBy(entry => entry.Layers[0]).ThenBy(entry => entry.Layers[^1]))
        {
            var problem = !Consumables.ContainsKey(recipe.Product) ? $"no consumable \"{recipe.Product}\" to brew"
                : recipe.Ingredients.FirstOrDefault(ingredient => !Ingredients.ContainsKey(ingredient)) is { } unknown ? $"no ingredient \"{unknown}\""
                : recipe.Ingredients.Count != AlchemyRecipe.Boxes ? $"{recipe.Ingredients.Count} ingredients: a recipe takes {AlchemyRecipe.Boxes}"
                : !_byIngredients.TryAdd(Three(recipe.Ingredients), id) ? "another recipe before it takes the same three ingredients"
                : null;
            if (problem is null)
                continue;
            if (strict)
                throw data.Problem(ItemNames.RecipePath(id), problem);
            leftOut.Add(id);
        }
        return new OrderedDictionary<string, AlchemyRecipe>(recipes.Where(entry => !leftOut.Contains(entry.Key)), StringComparer.Ordinal);
    }

    /// <summary>
    /// The entries of a kind in its folder by name, lowest <paramref name="order"/> first, the same number by name; one that doesn't
    /// read is the data's <see cref="DataFileException"/> when <paramref name="strict"/>, else passed over.
    /// </summary>
    internal static IReadOnlyDictionary<string, T> Entries<T>(VirtualFileSystem data, string folder, NameRule rule, bool strict, Func<T, int> order) where T : class
    {
        var entries = new List<(string Name, T Value)>();
        foreach (var path in data.List(folder))
        {
            if (rule.NameOf(folder, path) is not { } name)
                continue;
            if (strict)
                entries.Add((name, data.Load<T>(path)));
            else if (Entry<T>(data, path) is { } value)
                entries.Add((name, value));
        }
        var ordered = new OrderedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var (name, value) in entries.OrderBy(e => order(e.Value)).ThenBy(e => e.Name, StringComparer.Ordinal))
            ordered.Add(name, value);
        return ordered;
    }

    static T? Entry<T>(VirtualFileSystem data, string path) where T : class
    {
        try
        {
            return data.IsRecord(path) ? data.Load<T>(path) : null;
        }
        catch (DataFileException)
        {
            return null;
        }
    }
}
