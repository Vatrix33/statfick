using System.Text.Json;

namespace Statventure.Game.Tests;

/// <summary>
/// The forge's tables as the old game holds them (GM3 step 3; Docs/Game/Arms.md, "How it works", step 3): the oracle
/// module <c>forge-tables</c>'s committed results (<c>Reference/old-game/forge-tables.json</c>, made by
/// <c>Tools/Scripts/make-old-game-references.sh forge-tables</c> from <c>forge-engine.js</c> in Node), one case a table:
/// each table by its old name, <c>ARMOR_RUNE_EFFECTS</c> as the old <c>armorTotals</c> measured it, the exported
/// constants and the id lists.
/// </summary>
static class ForgeOracle
{
    public const string Module = "forge-tables";

    static readonly Lazy<IReadOnlyDictionary<string, JsonElement>> Tables = new(() =>
    {
        var tables = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var (input, output) in OldGameReference.Load(Module).Cases)
        {
            if (input.TryGetProperty("table", out var table))
                tables.Add(table.GetString()!, output);
            else
                foreach (var entry in output.EnumerateObject())
                    tables.Add(entry.Name, entry.Value);
        }
        return tables;
    });

    /// <summary>The old table (or constant, or id list) <paramref name="name"/>: <c>MAKERS</c>, <c>RUNE_IDS</c>, <c>ARMOR_RUNE_RESIST</c> …</summary>
    public static JsonElement Table(string name) =>
        Tables.Value.TryGetValue(name, out var table) ? table : throw new KeyNotFoundException($"the forge-tables results have no {name}");

    /// <summary>A table's entries, in the old order, by id.</summary>
    public static IReadOnlyList<(string Id, JsonElement Value)> Entries(string table) =>
        [.. Table(table).EnumerateObject().Select(p => (p.Name, p.Value))];

    /// <summary>A table's ids, in the old order.</summary>
    public static IReadOnlyList<string> Ids(string table) => [.. Table(table).EnumerateObject().Select(p => p.Name)];

    /// <summary>An id list (<c>RUNE_IDS</c> …), in the old order.</summary>
    public static IReadOnlyList<string> List(string name) => [.. Table(name).EnumerateArray().Select(e => e.GetString()!)];

    /// <summary>The old game's sources the results were made from, with their SHA-256.</summary>
    public static IReadOnlyDictionary<string, string> Sources => OldGameReference.Load(Module).Sources;
}
