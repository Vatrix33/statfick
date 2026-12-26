using System.Text;
using System.Text.Json;
using Statventure.Core;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Races;
using Statventure.Game.Mods;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The races' data (GM2-P4; Docs/Game/Hero.md, "How it works", step 1): the converter's output from the old game's
/// <c>objects/races.json</c> is exactly the committed JSON forms in <c>Assets/Data/data/races/</c> (written with
/// <c>STATVENTURE_RACE_DATA=write</c>), <c>Assets/Packs/data.pak</c> is exactly what the packer makes of
/// <c>Assets/Data</c> (<c>Tools/Scripts/make-data-pack.sh</c>), and the game, mounting its packs as it does, has the 28
/// races in the old game's order, each passing its checks.
/// </summary>
public class RaceDataTests
{
    /// <summary>Set to <c>write</c>: the converter's output is written into <c>Assets/Data/data/races/</c> (the folder emptied first).</summary>
    public const string WriteVariable = "STATVENTURE_RACE_DATA";

    static string DataFolder => Path.Combine(RaceOracle.Engine, "Assets", "Data");
    static string RacesFolder => Path.Combine(DataFolder, "data", "races");
    static string DataPak => Path.Combine(TestPaths.Packs, "data.pak");

    /// <summary>The old game's race order (races.json's), the nine playable first in it but the Merfolk last.</summary>
    static readonly string[] OldOrder =
    [
        "human", "elf", "dark-elf", "dwarf", "hobbit", "lizardman", "half-beast", "goliath", "goblin", "impid", "wolf", "bear",
        "griffon", "orc", "demon", "devil", "elemental", "giant", "dragon", "troll", "siren", "harpy", "satyr", "lamia", "undead",
        "treant", "dryad", "merfolk",
    ];

    /// <summary>
    /// The races as the game holds them: races.json converted, each with the swatches, the colour rows' titles and the size
    /// in the hand its committed file has, and what its bare hands strike like (the old game has none of them: the maker's colours and their rows' titles,
    /// GM2-P49, are given by the steps that make each race's parts, GM2 step 9, in the race's file itself, GM2 step 6; the
    /// size in the hand by GM3 step 11, Q82), so writing the races again keeps them.
    /// </summary>
    internal static IReadOnlyList<RaceEntry> Converted =>
        [.. RaceOracle.FileRaces.Select(r => File.Exists(Path.Combine(RacesFolder, r.Id + ".json"))
            ? r with { Race = Kept(r.Race, RecordSerializer.FromJson<Race>(File.ReadAllBytes(Path.Combine(RacesFolder, r.Id + ".json")))) }
            : r)];

    static Race Kept(Race converted, Race file) => converted with
    {
        Swatches = file.Swatches,
        ColourTitles = file.ColourTitles,
        ItemSize = file.ItemSize,
        // What a race's bare hands look and sound like (GM5-174), in its effect.
        Passive = converted.Passive with
        {
            Effects = [.. converted.Passive.Effects.Select(effect => effect is UnarmedName name ? name with { Strikes = file.Passive.Effects.OfType<UnarmedName>().Single().Strikes } : effect),
                // One without a name, whose hands the old game has nothing of (GM5-175).
                .. file.Passive.Effects.OfType<UnarmedName>().Where(name => name.Name.Length == 0)],
        },
    };

    /// <summary>
    /// Whose bare hands are more than fists (GM5-174): of the 28 races the Half-Beast's and the Lizardman's, which strike as claws; the
    /// Lizardman's are called "Unarmed" all the same (GM5-175). The beasts among the others have their claws and horns from their enemy (<c>FighterTraits.NaturalWeapon</c>), a Beast from its class.
    /// </summary>
    [Fact]
    public void OfTheRacesTheHalfBeastAndTheLizardmanStrikeWithClaws()
    {
        var strikes = Directory.EnumerateFiles(RacesFolder, "*.json").Select(file => (Id: Path.GetFileNameWithoutExtension(file), Totals: RaceTotals.Of(RecordSerializer.FromJson<Race>(File.ReadAllBytes(file)), 1, 0)))
            .Select(race => (race.Id, race.Totals.UnarmedStrikes, race.Totals.UnarmedName)).OrderBy(race => race.Id, StringComparer.Ordinal).ToList();
        Assert.Equal(28, strikes.Count);
        Assert.Equal([("half-beast", UnarmedName.Claws, "Claws"), ("lizardman", UnarmedName.Claws, null)], strikes.Where(race => race.UnarmedStrikes is not null));
    }

    /// <summary>
    /// The playable races' sizes in the hand (the user's Q82 of GM3, 2026-12-12): the builders' race sizes (GM2-P38, the
    /// bodies' <c>size</c>, which Q59's and Q63's sheets scaled the items by): the human, the Half-Beast, the lizardman and
    /// the Merfolk 1, the elves 1.04, the dwarf 0.871, the hobbit 0.773, the Goliath 1.162; every other race's a human's.
    /// </summary>
    [Fact]
    public void ThePlayableRacesSizesInTheHandAreTheBuilders()
    {
        var sizes = new Dictionary<string, double>
        {
            ["human"] = 1, ["half-beast"] = 1, ["lizardman"] = 1, ["merfolk"] = 1, ["elf"] = 1.04, ["dark-elf"] = 1.04,
            ["dwarf"] = 0.871, ["hobbit"] = 0.773, ["goliath"] = 1.162,
        };
        foreach (var file in Directory.EnumerateFiles(RacesFolder, "*.json"))
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var race = RecordSerializer.FromJson<Race>(File.ReadAllBytes(file));
            Assert.True(race.ItemSize == (sizes.TryGetValue(id, out var size) ? size : 1), $"{id}: size in the hand {race.ItemSize}");
            Assert.Equal(race.Playable, sizes.ContainsKey(id));
        }
    }

    /// <summary>
    /// The colour rows' titles of the game's races (GM2-P49; the titles approved with each race's colour sheet,
    /// `races_data.py`'s `titles`), in the slots' order: the hobbit's cloth "Waistcoat" and buckles "Buttons" (9c); the
    /// lizardman's belly "Belly", cloth "Loincloth", trim "Flap and bands", crest "Crest" and the Merfolk's trim "Sash",
    /// crest "Fins", marking "Marks and scales" (9d); the Half-Beast's fur "Fur (ears and tail)", tips "Fur tips" (9e); every
    /// other race names none and its file has no key for them (a race
    /// file is as it was but for its version).
    /// </summary>
    [Fact]
    public void OnlyARaceThatNamesARowItsOwnWayHasColourTitles()
    {
        var titled = new Dictionary<string, KeyValuePair<string, string>[]>
        {
            ["hobbit"] = [new("cloth", "Waistcoat"), new("buckle", "Buttons")],
            ["lizardman"] = [new("skin.belly", "Belly"), new("cloth", "Loincloth"), new("cloth.trim", "Flap and bands"), new("crest", "Crest")],
            ["merfolk"] = [new("cloth.trim", "Sash"), new("crest", "Fins"), new("marking", "Marks and scales")],
            ["half-beast"] = [new("fur", "Fur (ears and tail)"), new("fur.tip", "Fur tips")],
        };
        var files = Directory.GetFiles(RacesFolder, "*.json");
        Assert.Equal(28, files.Length);
        foreach (var file in files)
        {
            var id = Path.GetFileNameWithoutExtension(file);
            var text = File.ReadAllText(file);
            var race = RecordSerializer.FromJson<Race>(text);
            if (titled.TryGetValue(id, out var titles))
                Assert.Equal(titles, race.ColourTitles!.ToArray());
            else
            {
                Assert.Null(race.ColourTitles);
                Assert.DoesNotContain("colourTitles", text);
            }
        }
    }

    [Fact]
    public void TheCommittedRacesAreRacesJsonConverted()
    {
        var forms = OldRaceFile.Forms(Converted);
        if (Environment.GetEnvironmentVariable(WriteVariable) == "write")
        {
            if (Directory.Exists(RacesFolder))
                Directory.Delete(RacesFolder, recursive: true);
            Directory.CreateDirectory(RacesFolder);
            foreach (var (id, bytes) in forms)
                File.WriteAllBytes(Path.Combine(RacesFolder, id + ".json"), bytes);
        }
        // (Assets/Data's other folder, data/looks, is LookDataTests'.)
        var committed = Directory.Exists(RacesFolder)
            ? Directory.GetFiles(RacesFolder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(DataFolder, f).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList()
            : [];
        Assert.Equal(forms.Keys.Select(id => $"data/races/{id}.json").Order(StringComparer.Ordinal), committed);
        foreach (var (id, bytes) in forms)
            Assert.True(bytes.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(RacesFolder, id + ".json"))),
                $"Assets/Data/data/races/{id}.json isn't the converter's output from races.json: run the game's tests with {WriteVariable}=write, then Tools/Scripts/make-data-pack.sh");
    }

    [Fact]
    public void TheConvertedRacesAreTheOldGamesInItsOrder()
    {
        Assert.Equal(OldOrder, RaceOracle.FileRaces.Select(r => r.Id));
        Assert.Equal(Enumerable.Range(1, 28).Select(i => i * 10), RaceOracle.FileRaces.Select(r => r.Race.Order));
        Assert.Equal(["human", "elf", "dark-elf", "dwarf", "hobbit", "lizardman", "half-beast", "goliath", "merfolk"],
            RaceOracle.FileRaces.Where(r => r.Race.Playable).Select(r => r.Id));
    }

    /// <summary>The 28 races as the old game normalized them (the oracle's <c>raceCatalog</c>), field by field.</summary>
    [Fact]
    public void EachRaceIsTheOldGamesNormalizedRace()
    {
        var old = RaceOracle.Rules.GetProperty("races").EnumerateArray().ToList();
        Assert.Equal(28, old.Count);
        foreach (var (raw, (id, race)) in old.Zip(RaceOracle.FileRaces))
            Assert.Equal(NormalizedForm(raw), NormalizedForm(id, race));
    }

    /// <summary><c>raceAccent</c> of each race and of an id it doesn't know, as the oracle measured it.</summary>
    [Fact]
    public void EachRacesAccentIsRaceAccent()
    {
        foreach (var accent in RaceOracle.Rules.GetProperty("accents").EnumerateObject())
            Assert.Equal((accent.Name, accent.Value.GetString()), (accent.Name, OldRaceFile.AccentOf(accent.Name)));
        Assert.Equal(OldOrder.Select(id => OldRaceFile.AccentOf(id)), RaceOracle.FileRaces.Select(r => r.Race.Accent));
    }

    [Fact]
    public void TheResultsAreOfTheOldGameAsItIs()
    {
        foreach (var results in new[] { RaceOracle.Fold, RaceOracle.Rules })
            foreach (var (path, then, now) in RaceOracle.Sources(results))
                Assert.True(then == now, $"old-game/{path} changed since the race references were made: run Tools/Scripts/make-old-game-references.sh race-fold race-rules");
    }

    [Fact]
    public void DataPakIsWhatThePackerMakesOfAssetsData()
    {
        using var folder = new ScratchFolder();
        var writer = new PackWriter();
        writer.AddFolder(DataFolder, GameMods.GameKinds, Importers.Find(typeof(RecordTypes).Assembly, typeof(Race).Assembly));
        writer.Write(folder["data.pak"]);
        Assert.True(File.ReadAllBytes(folder["data.pak"]).AsSpan().SequenceEqual(File.ReadAllBytes(DataPak)),
            "Assets/Packs/data.pak isn't what the packer makes of Assets/Data: run Tools/Scripts/make-data-pack.sh");
        using var pack = PackFile.Open(DataPak);
        Assert.Empty(pack.Verify());
        Assert.Equal(OldOrder.Select(RaceCatalogue.PathOf).Order(StringComparer.Ordinal), pack.Entries.Select(e => e.Path).Where(p => p.StartsWith(RaceCatalogue.Folder + "/", StringComparison.Ordinal)));
        // Besides the races only the maker's records (LookDataTests), the game's style (GameStyleTests, GM2 step 5), the
        // forge's tables (ForgeDataTests, GM3 step 3), the artifacts and key items (ItemDataTests, GM3 step 8), the
        // consumables, ingredients and recipes (ItemDataTests, GM6 step A2), the elements' statuses and reactions
        // (BattleElementsFilesTests, GM5 step A6), the battle's looks (StageEffectRecordTests, GM5 step D1), the spells (SpellDataTests, GM7 step A3) and the tails'
        // spring presets (GM3 step 5; the flails' since step 18, the fit woman's bust since its batch 2a, Q193), and since
        // batch 2a the mod check's game side (Q196, GameCheckResultsTests).
        Assert.All(pack.Entries, e => Assert.True(e.Path.StartsWith(RaceCatalogue.Folder + "/", StringComparison.Ordinal) || e.Path.StartsWith("data/looks/", StringComparison.Ordinal)
            || e.Path == "render/styles/game" || e.Path.StartsWith(Statventure.Game.Data.Forge.ForgeNames.Folder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Items.ItemNames.ArtifactsFolder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Items.ItemNames.KeyItemsFolder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Items.ItemNames.ConsumablesFolder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Items.ItemNames.IngredientsFolder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Items.ItemNames.RecipesFolder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Battles.BattleStatus.Folder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Battles.StageEffect.Folder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Battles.StageDrawing.Folder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Battles.BattleReaction.Folder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith(Statventure.Game.Data.Magic.Spell.Folder + "/", StringComparison.Ordinal)
            || e.Path.StartsWith("data/springs/", StringComparison.Ordinal) || e.Path == Statventure.Packs.GameCheckResults.Path, e.Path));
        Assert.All(pack.Entries, e => Assert.True(e.IsRecord, e.Path));
    }

    /// <summary>The game's packs mounted as the game mounts them (<c>packs/</c> beside it): the 28 races load, in the old order, each passing its checks.</summary>
    [Fact]
    public void TheGameHasThe28RacesFromDataPak()
    {
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["game/packs"]);
        foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
            File.Copy(pack, Path.Combine(folder["game/packs"], Path.GetFileName(pack)));
        using var data = new VirtualFileSystem(Application.DataMounts(new ApplicationOptions(), folder["game"], _ => null));
        Assert.Equal(folder["game/packs/data.pak"], data.Origin(RaceCatalogue.PathOf("human")));
        var races = RaceCatalogue.Load(data);
        Assert.Equal(OldOrder, races.Select(r => r.Id));
        foreach (var (id, race) in races)
        {
            Assert.Empty(RecordChecks.Check(race, data));
            Assert.Equal(Converted.Single(r => r.Id == id).Race, race, RaceComparer.Instance);
        }
    }

    /// <summary>
    /// The catalogue's order (Q43): by <see cref="Race.Order"/>, the same number by id (ordinal), whatever the paths' order;
    /// only the entries directly in <c>data/races</c>; an entry there that isn't a race the data's own refusal.
    /// </summary>
    [Fact]
    public void TheCatalogueIsInTheRacesOrderThenByTheirIds()
    {
        using var folder = new ScratchFolder();
        void Write(string path, object record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[path])!);
            File.WriteAllText(folder[path], RecordSerializer.ToJson(record.GetType(), record));
        }
        Write("data/races/a.json", TestRaces.Good("A") with { Order = 30 });
        Write("data/races/b.json", TestRaces.Good("B") with { Order = 10 });
        Write("data/races/c-2.json", TestRaces.Good("C2") with { Order = 20 });
        Write("data/races/c-10.json", TestRaces.Good("C10") with { Order = 20 });
        Write("data/races/d.json", TestRaces.Good("D") with { Order = -5 });
        Write("data/races/deeper/e.json", TestRaces.Good("E") with { Order = 0 });
        Write("data/other.json", TestRaces.Good("F") with { Order = 0 });
        using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
        {
            Assert.Equal(["d", "b", "c-10", "c-2", "a"], RaceCatalogue.Load(data).Select(r => r.Id));
            Assert.Equal(["D", "B", "C10", "C2", "A"], RaceCatalogue.Load(data).Select(r => r.Race.Name));
        }
        Write("data/races/z.json", new Data.Saves.SaveGame { Name = "Ser Alrik" });
        using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            Assert.Contains("not race", Assert.Throws<DataFileException>(() => RaceCatalogue.Load(data)).Message);
    }

    // ---------- The form a race is compared in with the old game's normalized race ----------

    /// <summary>The old game's normalized race (<c>normalizeRaceDefinition</c>'s result) as text, its keys in a fixed order.</summary>
    internal static string NormalizedForm(JsonElement race)
    {
        var passive = race.GetProperty("passive");
        return Form(race.GetProperty("id").GetString()!, race.GetProperty("name").GetString()!, race.GetProperty("playable").GetBoolean(),
            race.GetProperty("icon").ValueKind == JsonValueKind.Null ? null : race.GetProperty("icon").GetString(),
            AttributeKeys.All.Select(k => race.GetProperty("statModifiers").GetProperty(k).GetDouble()),
            passive.GetProperty("id").GetString()!, passive.GetProperty("name").GetString()!, passive.GetProperty("condition").GetString()!,
            passive.GetProperty("description").GetString()!, passive.GetProperty("effects").EnumerateArray().Select(OldEffect));
    }

    /// <summary>The port's race in the same form: the emblem as the old seal's path, the effects in the old file's form.</summary>
    internal static string NormalizedForm(string id, Race race) =>
        Form(id, race.Name, race.Playable, race.Emblem is null ? null : $"objects/race-{race.Emblem}.svg", AttributeKeys.All.Select(k => race.StatModifiers.Values[k]),
            race.Passive.Id, race.Passive.Name, race.Passive.Condition, race.Passive.Description, race.Passive.Effects.Select(PortEffect));

    static string Form(string id, string name, bool playable, string? icon, IEnumerable<double> modifiers, string passiveId, string passiveName,
        string condition, string description, IEnumerable<string> effects) =>
        JsonSerializer.Serialize(new object?[] { id, name, playable, icon, modifiers.ToArray(), passiveId, passiveName, condition, description, effects.ToArray() });

    /// <summary>
    /// An old effect object as text: its type and each field of the port's subtype, the members the object has (null as
    /// not given) and the subtype's defaults for the rest.
    /// </summary>
    internal static string OldEffect(JsonElement effect)
    {
        var type = effect.GetProperty("type").GetString()!;
        var fields = Fields(Activator.CreateInstance(Effect.Types[type])!);
        foreach (var member in effect.EnumerateObject().Where(m => m.Name != "type" && m.Value.ValueKind != JsonValueKind.Null))
            fields[member.Name] = Canon(member.Value);
        return type + "{" + string.Join(",", fields.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}={f.Value}")) + "}";
    }

    /// <summary>A port effect in the same form.</summary>
    internal static string PortEffect(Effect effect) =>
        effect.Type + "{" + string.Join(",", Fields(effect).OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}={f.Value}")) + "}";

    /// <summary>An effect's fields by JSON name, each value in <see cref="Canon"/>'s form.</summary>
    static Dictionary<string, string> Fields(object effect) =>
        JsonDocument.Parse(RecordSerializer.ToJson(typeof(Effect), effect)).RootElement.EnumerateObject()
            .Where(m => !m.Name.StartsWith('$')).ToDictionary(m => m.Name, m => Canon(m.Value));

    /// <summary>A JSON value as text that doesn't depend on how it was written (escapes, number forms).</summary>
    static string Canon(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => JsonSerializer.Serialize(value.GetString()),
        JsonValueKind.Number => value.GetDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture),
        JsonValueKind.Array => "[" + string.Join(",", value.EnumerateArray().Select(Canon)) + "]",
        _ => value.GetRawText(),
    };
}

/// <summary>Two races equal by their JSON forms (records holding lists compare the lists by reference).</summary>
sealed class RaceComparer : IEqualityComparer<Race>
{
    public static RaceComparer Instance { get; } = new();

    public bool Equals(Race? a, Race? b) => a is null ? b is null : b is not null && RecordSerializer.ToJson(a) == RecordSerializer.ToJson(b);

    public int GetHashCode(Race race) => RecordSerializer.ToJson(race).GetHashCode(StringComparison.Ordinal);
}
