using Statventure.Editor.Entries;
using Statventure.Editor.Game;
using Statventure.Editor.Session;
using Statventure.Editor.Shell;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Editor.Checks;
using Statventure.Tests.Editor.Form;
using Statventure.Tests.Storage;
using Statventure.UI.Dom;

namespace Statventure.Tests.Editor.Game;

/// <summary>
/// The world's kinds from the game's data library (GM4 step A5; Docs/Assets.md, "The world's records"), as the items' are
/// (ItemKindTests): the regions with their guides, links, land, climates, weathers, seasons, the map's looks and models (GM4 step C7) and the continent of the game's
/// world.pak are entries of their kinds, named by their ids; a mod's region opens in the generic form, a zone's shapes the union's, its checks at
/// their fields, a wrong region saying what to do; New entry offers the kinds in their folders.
/// </summary>
public class WorldKindTests
{
    const string Region = "world/regions/ember-isles";

    static readonly (string Name, string Display, string Folder, int Count)[] Kinds =
    [
        ("world.region", "Region", "world/regions", 20),
        ("world.link", "Region link", "world/links", 20),
        ("world.guide", "Region guide", "world/guides", 3),
        ("world.land", "Land", "world/land", 1),
        ("world.climate", "Climate", "world/climates", 20),
        ("world.weather", "Weather", "world/weather", 23),
        ("world.season", "Season", "world/seasons", 4),
        ("world.cover", "Ground cover", "world/covers", 58),
        ("world.look", "Map look", "world/looks", 34),
        ("world.model", "Map model", "world/models", 125),
        ("world.placed", "Placed things", "world/placed", 20),
        ("world.tile", "Map tile", "world/tiles", 246),
    ];

    static Type KindType(string name) =>
        GameLibraryLoader.Run.Kinds(GameLibrary.Read(GameTesting.BuiltLibrary)).Types.Find(name) ?? throw new InvalidOperationException("the game's data library has no " + name);

    /// <summary>A small region of a mod's own, far from the others' maps.</summary>
    static object Isles() => RecordSerializer.FromJson(KindType("world.region"), """
        {
          "$types": { "world.region": 1, "world.point": 1, "world.place": 1, "world.zone": 1, "world.shape": 1, "world.ellipse": 1, "world.path": 1, "world.path-piece": 1, "world.path-line": 1 },
          "name": "Ember Isles", "order": 500, "origin": { "x": 3000, "y": 14000 }, "start": { "x": 400, "y": 60 },
          "places": [{ "id": "emberport", "name": "Emberport", "at": { "x": 400, "y": 300 } }],
          "roads": [{ "start": { "x": 400, "y": 0 }, "pieces": [{ "$type": "world.path-line", "to": { "x": 400, "y": 300 } }] }],
          "zones": [
            { "id": "ember-woods", "name": "Ember Woods", "speed": 4, "shapes": [{ "$type": "world.ellipse", "at": { "x": 700, "y": 400 }, "rx": 120, "ry": 80 }] },
            { "id": "warm-sands", "name": "Warm Sands", "carriage": true }
          ]
        }
        """u8.ToArray());

    static (string Game, string Player, string Mod) Scratch(StorageFolder folder)
    {
        var game = GameTesting.MakeGame(folder["game"]);
        var writer = new PackWriter();
        writer.AddRecord(Region, KindType("world.region"), Isles());
        var mod = folder["player/mods/isles.pak"];
        Directory.CreateDirectory(Path.GetDirectoryName(mod)!);
        writer.Write(mod);
        return (game, folder["player"], mod);
    }

    [Fact]
    public void ARegionOpensInTheFormWithItsChecks()
    {
        using var folder = new StorageFolder();
        var (game, player, mod) = Scratch(folder);
        using var editor = new EditorHarness(GameLookup.Find(game, EditorView.Version).Game!, 1280, 900, 1);
        editor.Session.PlayerFolder = player;
        editor.Session.Open(mod);
        var entry = editor.Session.Entry(Region)!;
        Assert.Equal(("Region", null, "ember-isles"), (entry.KindName, entry.Reason, entry.Name));
        editor.Session.Select(entry);
        editor.Frame();
        Assert.Equal("Ember Isles", editor.Row("$.name").Control("input").Value);
        Assert.Equal("14000", editor.Row("$.origin.y").Control("input", "number").Value);
        Assert.Equal("120", editor.Row("$.zones[0].shapes[0].rx").Control("input", "number").Value);
        Assert.Equal("Warm Sands", editor.Row("$.zones[1].name").Control("input").Value);
        // A settlement's kind is a select of the two.
        Assert.Equal(["town", "castle-city"], editor.Row("$.places[0].kind").Control("select").ElementChildren.Select(o => o.TextContent));
        // A limit, an id, a name and where a thing stands, each at its field as it is typed.
        Assert.Empty(editor.Row("$.width").Problems());
        editor.Enter(editor.Row("$.width").Control("input", "number"), "0");
        Assert.Equal(["must be above 0 (it is 0)"], editor.Row("$.width").Problems());
        editor.Enter(editor.Row("$.width").Control("input", "number"), "1600");
        editor.Enter(editor.Row("$.zones[1].id").Control("input"), "Warm Sands");
        Assert.Equal(["\"Warm Sands\" isn't a zone's id (small letters a–z, digits and '-')"], editor.Row("$.zones[1].id").Problems());
        editor.Enter(editor.Row("$.zones[1].id").Control("input"), "warm-sands");
        Assert.Empty(editor.Row("$.zones[1].id").Problems());
        editor.Enter(editor.Row("$.name").Control("input"), " ");
        Assert.Equal(["the name is empty"], editor.Row("$.name").Problems());
    }

    /// <summary>
    /// What needs the rest of the world is checked with the data as edited, a moment after a change: the settlement no road,
    /// link or boat leads to is said at the region, as is a name that is nothing.
    /// </summary>
    [Fact]
    public void AModsRegionIsCheckedAgainstTheGamesWorldAsItIsEdited()
    {
        using var folder = new StorageFolder();
        var (game, player, mod) = Scratch(folder);
        using var editor = new EditorHarness(GameLookup.Find(game, EditorView.Version).Game!, 1280, 900, 1);
        editor.Session.PlayerFolder = player;
        editor.Session.Open(mod);
        editor.Session.Select(editor.Session.Entry(Region)!);
        editor.Wait(400);
        var shown = editor.Session.At(Region).Shown();
        Assert.Equal("\"Emberport\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.places[0])", shown[0]);
        // And no land's picture is there yet: said of the start, the settlement and the road.
        Assert.StartsWith("the start is where no land's picture reaches (x 400, y 60; x 3560, y 14084 of the continent, and continent's land ends at x ", shown[1], StringComparison.Ordinal);
        Assert.Equal(["(at $.start)", "(at $.places[0].at)", "(at $.roads[0])"], shown[1..].Select(p => p[p.LastIndexOf("(at ", StringComparison.Ordinal)..]));
        // Nonsense in the land's name: the reference at its field.
        editor.Session.Change(editor.Session.At(Region), "land", "nowhere");
        editor.Wait(400);
        Assert.Contains("no land \"nowhere\" (world/land/nowhere) (at $.land)", editor.Session.At(Region).Shown());
    }

    /// <summary>
    /// What a climate has by season is a map in the form like any other, a season's own fronts a map within it, each number at its
    /// weather; a mod's season is one to choose there, and one there isn't is said at its key.
    /// </summary>
    [Fact]
    public void AClimatesSeasonsAreFilledInInTheForm()
    {
        const string climate = "world/climates/ember-isles", season = "world/seasons/embertide";
        using var folder = new StorageFolder();
        var game = GameTesting.MakeGame(folder["game"]);
        var writer = new PackWriter();
        writer.AddRecord(season, KindType("world.season"), RecordSerializer.FromJson(KindType("world.season"), """{ "$types": { "world.season": 1 }, "name": "Embertide", "order": 25, "days": 10 }"""u8.ToArray()));
        writer.AddRecord(climate, KindType("world.climate"), RecordSerializer.FromJson(KindType("world.climate"), """
            {
              "$types": { "world.climate": 1, "world.climate-season": 1, "world.spell": 1, "world.lasts": 1, "world.weather-source": 1, "world.source-place": 1, "world.point": 1 },
              "fronts": { "light-rain": 4, "overcast": 9 },
              "seasons": { "embertide": { "fronts": { "light-rain": 12 } } },
              "spells": [{ "weather": "fog", "per30Days": 4, "seasons": { "embertide": 0 }, "lasts": { "least": 2, "usual": 3, "most": 5 } }],
              "sources": [{ "weather": "fog", "places": [{ "at": { "x": 1500, "y": 200 } }], "from": 20, "until": 6 }]
            }
            """u8.ToArray()));
        var mod = folder["player/mods/isles.pak"];
        Directory.CreateDirectory(Path.GetDirectoryName(mod)!);
        writer.Write(mod);
        using var editor = new EditorHarness(GameLookup.Find(game, EditorView.Version).Game!, 1280, 900, 1);
        editor.Session.PlayerFolder = folder["player"];
        editor.Session.Open(mod);
        Assert.Equal(("Season", null, "embertide"), (editor.Session.Entry(season)!.KindName, editor.Session.Entry(season)!.Reason, editor.Session.Entry(season)!.Name));
        editor.Session.Select(editor.Session.Entry(climate)!);
        editor.Wait(400);
        Assert.Empty(editor.Session.At(climate).Shown());
        Assert.Equal("12", editor.Row("$.seasons[\"embertide\"].fronts[\"light-rain\"]").Control("input", "number").Value);
        Assert.Equal("0", editor.Row("$.spells[0].seasons[\"embertide\"]").Control("input", "number").Value);
        Assert.Equal("3", editor.Row("$.spells[0].lasts.usual").Control("input", "number").Value);
        Assert.Equal("1500", editor.Row("$.sources[0].places[0].at.x").Control("input", "number").Value);
        editor.Enter(editor.Row("$.spells[0].lasts.usual").Control("input", "number"), "7");
        Assert.Equal(["the longest time is below the usual one"], editor.Row("$.spells[0].lasts.most").Problems());
        editor.Enter(editor.Row("$.seasons[\"embertide\"].fronts[\"light-rain\"]").Control("input", "number"), "-1");
        Assert.Equal(["must be 0 or more (it is -1)"], editor.Row("$.seasons[\"embertide\"].fronts[\"light-rain\"]").Problems());
    }

    /// <summary>What a weather does in a battle stands in the weather's own form (GM5-202), and what is wrong with it is said at its field there.</summary>
    [Fact]
    public void WhatAWeatherDoesInABattleIsFilledInInItsForm()
    {
        const string weather = "world/weather/ember-rain";
        using var folder = new StorageFolder();
        var game = GameTesting.MakeGame(folder["game"]);
        var writer = new PackWriter();
        writer.AddRecord(weather, KindType("world.weather"), RecordSerializer.FromJson(KindType("world.weather"), """
            {
              "$types": { "world.weather": 2, "battle.weather": 1, "effect": 5, "effect.stat-percent": 1 },
              "name": "Ember Rain", "order": 75,
              "inBattle": { "spellDamage": { "fire": 15 }, "everySpellDamage": 5, "effects": [{ "$type": "effect.stat-percent", "target": "accuracy", "amount": -5 }] }
            }
            """u8.ToArray()));
        var mod = folder["player/mods/isles.pak"];
        Directory.CreateDirectory(Path.GetDirectoryName(mod)!);
        writer.Write(mod);
        using var editor = new EditorHarness(GameLookup.Find(game, EditorView.Version).Game!, 1280, 900, 1);
        editor.Session.PlayerFolder = folder["player"];
        editor.Session.Open(mod);
        editor.Session.Select(editor.Session.Entry(weather)!);
        editor.Wait(400);
        Assert.Empty(editor.Session.At(weather).Shown());
        Assert.Equal(("15", "5", "-5"), (Number("$.inBattle.spellDamage[\"fire\"]").Value, Number("$.inBattle.everySpellDamage").Value, Number("$.inBattle.effects[0].amount").Value));
        editor.Enter(Number("$.inBattle.spellDamage[\"fire\"]"), "-120");
        Assert.Equal(["a spell's damage changes by -100 % or more, not -120"], editor.Row("$.inBattle.spellDamage[\"fire\"]").Problems());

        UiElement Number(string path) => editor.Row(path).Control("input", "number");
    }

    /// <summary>The game's world (its world.pak) is its entries, each of its kind and named by its id, and New entry offers the kinds in their folders.</summary>
    [Fact]
    public void TheGamesWorldIsItsEntries()
    {
        using var folder = new StorageFolder();
        var (game, player, mod) = Scratch(folder);
        using var session = new EditorSession(GameLookup.Find(game, EditorView.Version).Game!) { PlayerFolder = player };
        session.Open(mod);
        var world = session.Entries.Where(e => e.Path.StartsWith("world/", StringComparison.Ordinal)).ToList();
        Assert.Equal([Region], world.Where(e => e.Source != EntrySource.Game).Select(e => e.Path));
        foreach (var (name, display, kindFolder, count) in Kinds)
        {
            var entries = world.Where(e => e.Source == EntrySource.Game && e.Path.StartsWith(kindFolder + "/", StringComparison.Ordinal)).ToList();
            Assert.Equal(count, entries.Count);
            Assert.All(entries, e => Assert.Equal((display, null, e.Path[(kindFolder.Length + 1)..]), (e.KindName, e.Reason, e.Name)));
            Assert.Contains(session.NewKinds(), k => (k.Name, k.DisplayName, k.Folder) == (name, display, kindFolder));
        }
        var continent = world.Single(e => e.Path == "world/continent");
        Assert.Equal(("Continent", null), (continent.KindName, continent.Reason));
        var tiling = world.Single(e => e.Path == "world/tiling");
        Assert.Equal(("Map tiling", null), (tiling.KindName, tiling.Reason));
        Assert.Equal(1 + Kinds.Sum(k => k.Count) + 2, world.Count);
    }

    /// <summary>Every field of the world's kinds has the help the form shows, and what names another entry offers that kind's entries.</summary>
    [Fact]
    public void EveryFieldIsExplainedAndNamesItsKind()
    {
        var types = GameLibraryLoader.Run.Kinds(GameLibrary.Read(GameTesting.BuiltLibrary)).Types;
        var world = types.ByName.Where(t => t.Key.StartsWith("world.", StringComparison.Ordinal)).Select(t => RecordShape.Of(t.Value)).ToList();
        Assert.Equal(49 + 10 + 3 + 2 + 2 + 3, world.Count);
        foreach (var shape in world)
            foreach (var field in shape.Fields)
                Assert.False(string.IsNullOrEmpty(field.Help), $"{shape.Name}.{field.Name} has no help");
        string? Reference(string kind, string field) => RecordShape.Of(types.Find(kind)!).Field(field)!.References.SingleOrDefault()?.Folder;
        Assert.Equal("world/regions", Reference("world.region", "retreat"));
        Assert.Equal("world/climates", Reference("world.region", "climate"));
        Assert.Equal("world/land", Reference("world.region", "land"));
        Assert.Equal("audio/themes", Reference("world.region", "theme"));
        Assert.Equal("audio/themes", Reference("world.region", "battleTheme"));
        Assert.Equal("world/models", Reference("world.scatter", "feature"));
        Assert.Equal("world/models", Reference("world.scatter", "round"));
        Assert.Equal("world/models", Reference("world.feature", "feature"));
        Assert.Equal("world/models", Reference("world.placed-thing", "thing"));
        Assert.Equal("world/seasons", Reference("world.stance", "seasons"));
        Assert.Equal("world/regions", Reference("world.boat", "region"));
        Assert.Equal("world/regions", Reference("world.link-end", "region"));
        Assert.Equal("world/regions", Reference("world.guide", "region"));
        Assert.Equal("world/land", Reference("world.continent", "land"));
        Assert.Equal("world/regions", Reference("world.continent", "startRegion"));
        Assert.Equal("world/weather", Reference("world.continent", "clear"));
        Assert.Equal("world/weather", Reference("world.weather", "easesTo"));
        Assert.Equal("world/weather", Reference("world.weather", "elsewhere"));
        Assert.Equal("world/weather", Reference("world.weather-height", "becomes"));
        Assert.Equal("world/weather", Reference("world.climate", "fronts"));
        Assert.Equal("world/weather", Reference("world.climate", "lettingIn"));
        Assert.Equal("world/weather", Reference("world.standing", "shares"));
        Assert.Equal("world/weather", Reference("world.climate-rule", "atLeast"));
        Assert.Equal("world/weather", Reference("world.spell", "weather"));
        Assert.Equal("world/weather", Reference("world.weather-source", "weather"));
        Assert.Equal("world/weather", Reference("world.climate-season", "fronts"));
        Assert.Equal("world/seasons", Reference("world.climate", "seasons"));
        Assert.Equal("world/seasons", Reference("world.spell", "seasons"));
        Assert.Equal("world/covers", Reference("world.scatter", "density"));
        Assert.Equal("world/seasons", Reference("world.weather-source", "seasons"));
        Assert.Equal("world/regions", Reference("world.look", "regions"));
        Assert.Equal("world/seasons", Reference("world.look", "seasons"));
        Assert.Equal("world/seasons", Reference("world.look", "follows"));
        Assert.Equal("world/looks", Reference("world.look", "like"));
        Assert.Equal("world/models", Reference("world.look-some", "models"));
        Assert.Equal("models", Reference("world.model-shape", "levels"));
        Assert.Equal("world/regions", Reference("world.tile-ground", "region"));
        Assert.Equal("world/covers", Reference("world.tile-ground", "cover"));
    }
}
