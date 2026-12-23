using System.Text.Json;
using System.Text.Json.Nodes;

namespace Statventure.Game.Tests;

/// <summary>
/// The oracle's town data as the item tests read it (GM6 step A2; <c>town-data.json</c>, Tools/OldGameOracle/modules/town-data.cjs):
/// the old game's consumables, ingredients and recipes as it had loaded them, each item with its details' texts and a consumable
/// with its effects in words.
/// </summary>
static class AlchemyOracle
{
    static IReadOnlyList<(JsonElement Input, JsonElement Output)> Cases => OldGameReference.Load("town-data").Cases;

    static IEnumerable<JsonElement> Items(string prefix) => Cases
        .Where(c => c.Input.TryGetProperty("item", out var id) && id.GetString()!.StartsWith(prefix, StringComparison.Ordinal) && !c.Input.TryGetProperty("alchemist", out _))
        .Select(c => c.Output);

    /// <summary>The 71 consumables as the old game showed them: their entry, <c>inWords</c> and <c>details</c>.</summary>
    public static IReadOnlyList<JsonElement> ShownConsumables { get; } = [.. Items("consumable-")];

    /// <summary>The 56 ingredients as the old game showed them: their entry and <c>details</c>.</summary>
    public static IReadOnlyList<JsonElement> ShownIngredients { get; } = [.. Items("ingredient-")];

    /// <summary>The ingredients' entries alone.</summary>
    public static IReadOnlyList<JsonElement> Ingredients { get; } = [.. ShownIngredients.Select(shown => Without(shown, "details"))];

    /// <summary>The 62 recipes, each with its product's name, rarity and price.</summary>
    public static IReadOnlyList<JsonElement> Recipes { get; } = [.. Cases.Where(c => c.Input.TryGetProperty("recipe", out _)).Select(c => c.Output)];

    /// <summary>One of the old lists' ids: "starting recipes", "General Store", "Apothecary's potions" …</summary>
    public static IReadOnlyList<string> List(string name) =>
        [.. Cases.Single(c => c.Input.TryGetProperty("list", out var list) && list.GetString() == name).Output.EnumerateArray()
            .Select(e => e.ValueKind == JsonValueKind.String ? e.GetString()! : e.GetProperty("id").GetString()!)];

    /// <summary>The recipes known from the start.</summary>
    public static IReadOnlyList<string> StartingRecipes { get; } = List("starting recipes");

    public static string[] Details(JsonElement shown) => [.. shown.GetProperty("details").EnumerateArray().Select(e => e.GetString()!)];

    static JsonElement Without(JsonElement value, string key)
    {
        var copy = JsonNode.Parse(value.GetRawText())!.AsObject();
        copy.Remove(key);
        return JsonDocument.Parse(copy.ToJsonString()).RootElement.Clone();
    }
}
