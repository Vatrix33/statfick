using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Mods;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// A mod somebody made badly, from a seed: a third of the game's items, recipes, statuses and reactions are put in the place of the
/// game's own, damaged. What the game can't take is left out (a line in its log says so); with the rest the screens must do.
/// </summary>
static class DamagedMod
{
    /// <summary>The ways to damage one: records that can't be read, so that what a save carries isn't there; texts far too long; numbers at and past their limits.</summary>
    public static readonly string[] Kinds = ["missing", "long", "numbers"];

    static readonly string[] Folders = ["items/consumables", "items/ingredients", "items/artifacts", "alchemy/recipes", "battle/statuses", "battle/reactions", "spells"];

    /// <summary>Writes it to <paramref name="file"/>.</summary>
    public static void Write(string file, string kind, int seed)
    {
        var random = new System.Random(seed * 17 + 3);
        var source = Path.Combine(TestPaths.Packs, "..", "Data", "data");
        var mod = new PackWriter();
        foreach (var record in Folders.SelectMany(folder => Directory.GetFiles(Path.Combine(source, folder), "*.json").Order(StringComparer.Ordinal)))
        {
            if (random.Next(3) > 0)
                continue;
            // One of another kind in its place is as good as none: what a save has of it isn't there any more.
            var other = kind == "missing" && random.Next(2) == 0;
            var json = JsonNode.Parse(File.ReadAllText(other ? Path.Combine(source, "races", "bear.json") : record))!;
            if (!other)
                Damage(json, kind, random);
            using var folder = new ScratchFolder();
            var one = folder["one.json"];
            File.WriteAllText(one, json.ToJsonString());
            var path = Path.GetRelativePath(source, record).Replace('\\', '/');
            try
            {
                foreach (var entry in PackWriter.ImportFile(one, "data/" + path, types: GameMods.GameKinds))
                    mod.AddRecordBinary(entry.Path, entry.Content);
            }
            catch (Exception e) when (e is InvalidDataException or Statventure.Records.RecordFormatException)
            {
                // Not even a packer takes it.
            }
        }
        mod.Write(file);
    }

    static void Damage(JsonNode node, string kind, System.Random random)
    {
        if (node is JsonArray list)
            foreach (var one in list)
                if (one is JsonObject or JsonArray)
                    Damage(one, kind, random);
        if (node is not JsonObject record)
            return;
        foreach (var (name, value) in record.ToList())
        {
            if (name is "$types" or "$type" or "order" || value is null)
                continue;
            if (value is not JsonValue plain)
                Damage(value, kind, random);
            else if (kind == "missing" && name is "rarity" or "element" or "product")
                record[name] = "nowhere";
            else if (kind == "long" && name is "name" or "description")
                record[name] = $"{plain} {(random.Next(2) == 0 ? new string('W', 90) : "of the Thrice-Burnt and Four Times Forgotten Kings of the Lower Valley, whom nobody mourned")} {(name == "name" ? "" : string.Concat(Enumerable.Repeat("and so on for ever ", 60)))}".TrimEnd();
            else if (kind == "numbers" && plain.GetValueKind() == JsonValueKind.Number && random.Next(2) == 0)
                record[name] = new[] { 0, 1, -1, 999, 1_000_000, 2_000_000_000 }[random.Next(6)];
        }
    }
}
