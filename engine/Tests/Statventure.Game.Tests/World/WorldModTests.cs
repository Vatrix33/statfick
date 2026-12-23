using Brutal.StbApi;
using Statventure.Game.Data.World;
using Statventure.Game.Mods;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The world grows by files alone (GM4-11 and GM4-12, the user, 2026-12-22): a mod with a region far past today's coast on
/// land of its own, the link that joins it to an old region without that one's file, its climate, a new kind of weather, a
/// fifth season, a ground cover its trees stand on and one of the game's weathers changed, is checked at the game's start and loaded; the same mod with one thing wrong is
/// left out with the words that name the entry, the field and what to do.
/// </summary>
public class WorldModTests
{
    static readonly ModInfo Info = new() { Name = "The Ember Isles", Author = "A Modder", Version = "1.0", Description = "Isles in the south." };

    internal static WorldRegion Isles => new()
    {
        Name = "Ember Isles", Order = 500, Origin = new(3000, 14000), Width = 800, Height = 600, Title = "Where embers fall", TitleEmphasis = "embers",
        Description = "A chain of warm isles.", Levels = new(20, 30), Start = new(400, 60), Climate = "ember-isles", Land = "ember-isles", Theme = "cinder-isle",
        Places = [new() { Id = "emberport", Name = "Emberport", At = new(400, 300) }],
        Roads = [new() { Start = new(400, -20), Pieces = [new WorldPathPiece.Quadratic { Control = new(380, 150), To = new(400, 300) }] }],
        Zones =
        [
            new() { Id = "ember-woods", Name = "Ember Woods", Shapes = [new WorldShape.Ellipse { At = new(600, 400), Rx = 120, Ry = 80 }], Speed = 4, Levels = new(24, 30) },
            new() { Id = "warm-sands", Name = "Warm Sands", Carriage = true, Levels = new(20, 25) },
        ],
        Lettering = [new() { Text = "EMBER WOODS", At = new(600, 400) }], Scatter = [new() { Feature = "tree-ember", Density = new Dictionary<string, double> { ["ember-ground"] = 0.2, ["ash"] = 0.1 } }],
    };

    static WorldLink Causeway => new()
    {
        Order = 500,
        From = new() { Region = "bloodstone-coast", Id = "causeway", Name = "Causeway to the Ember Isles", At = new(900, 830) },
        To = new() { Region = "ember-isles", Id = "causeway", Name = "Causeway to the Bloodstone Coast", At = new(400, 20) },
    };

    static WorldWeather EmberRain => new() { Name = "Ember Rain", Order = 500, Rank = 5, EasesTo = "ashfall", Elsewhere = "light-rain", OffRoadSpeed = 0.9 };

    static WorldClimate Climate => new()
    {
        Fronts = new Dictionary<string, double> { ["ember-rain"] = 6, ["ashfall"] = 2, ["fog"] = 0 },
        Seasons = new Dictionary<string, WorldClimateSeason> { ["embertide"] = new() { Fronts = new Dictionary<string, double> { ["ember-rain"] = 15 } }, ["winter"] = new() { Fronts = new Dictionary<string, double> { ["ember-rain"] = 0 } } },
        Spells = [new() { Weather = "fog", Per30Days = 4, Seasons = new Dictionary<string, double> { ["embertide"] = 0 }, From = 4, Lasts = new() { Least = 2, Usual = 3, Most = 5 }, Zones = ["ember-woods"] }],
    };

    /// <summary>A fifth season, between the summer and the autumn.</summary>
    static WorldSeason Embertide => new() { Name = "Embertide", Order = 25, Days = 10, SnowLine = 0.9 };

    const int Columns = 80, Rows = 60;

    /// <summary>The isles' land: one round island.</summary>
    static byte[] Cells()
    {
        var cells = new byte[Columns * Rows];
        for (var row = 0; row < Rows; row++)
            for (var column = 0; column < Columns; column++)
                cells[row * Columns + column] = (byte)Math.Clamp(127 + 60 - Math.Sqrt(Math.Pow(column - 33, 2) + Math.Pow(row - 26, 2)) * 3, 0, 254);
        return cells;
    }

    /// <summary>The mod's entries put over the game's world, as the rules read them (<see cref="ContinentTests"/>).</summary>
    internal static void PutOver(TestWorld world)
    {
        world.Write("world/regions/ember-isles", Isles);
        world.Write("world/links/bloodstone-coast--ember-isles", Causeway);
        world.Write("world/weather/ember-rain", EmberRain);
        world.Write("world/climates/ember-isles", Climate);
        world.Write("world/seasons/embertide", Embertide);
        world.Write("world/land/ember-isles", new WorldLand { X0 = 2900, Y0 = 13900, Step = 20, Unit = 4, Columns = Columns, Rows = Rows, Cells = Cells() });
    }

    /// <summary>The mod's folder as its maker has it (the entries' JSON forms, the land's description and grey picture), packed as the packer packs it into the player's mods.</summary>
    static void MakeMod(ModsScratch scratch, WorldRegion region, WorldLink? link, WorldWeather weather, WorldClimate climate)
    {
        var folder = scratch["mod"];
        void Write(string path, object record)
        {
            var file = Path.Combine(folder, path + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, RecordSerializer.ToJsonUtf8(record.GetType(), record));
        }
        Write(ModInfo.Path, Info);
        Write("world/regions/ember-isles", region);
        if (link is not null)
            Write("world/links/bloodstone-coast--ember-isles", link);
        Write("world/weather/ember-rain", weather);
        Write("world/climates/ember-isles", climate);
        Write("world/seasons/embertide", Embertide);
        Write("world/covers/ember-ground", new WorldCover { Name = "Ember Ground", Patterns = ["cracks"], Glow = 0.2 });
        // One of the game's own weathers changed.
        Write("world/weather/fog", WorldDataTests.Committed.Weather["fog"] with { Name = "Sea Fog", RoadSpeed = 0.8 });
        Directory.CreateDirectory(Path.Combine(folder, "world/land"));
        File.WriteAllText(Path.Combine(folder, "world/land/ember-isles.land.json"), "{ \"x0\": 2900, \"y0\": 13900, \"step\": 20, \"unit\": 4, \"picture\": \"isles.png\" }");
        Stb.WritePng(Path.Combine(folder, "world/land/isles.png"), Columns, Rows, 1, Cells());
        var writer = new PackWriter();
        writer.AddFolder(folder, GameMods.GameKinds, Importers.Find(typeof(RecordTypes).Assembly, typeof(WorldRegion).Assembly));
        writer.Write(scratch["player/mods/ember-isles.pak"]);
    }

    [Fact]
    public void AModAddsARegionALinkAClimateAWeatherAndASeason()
    {
        using var scratch = new ModsScratch();
        MakeMod(scratch, Isles, Causeway, EmberRain, Climate);
        var mods = new GameMods();
        var (data, log) = scratch.Mount(mods);
        using (data)
        {
            Assert.Equal([new ModEntry("ember-isles.pak", "The Ember Isles", "A Modder", "1.0", "Isles in the south.", ModState.Loaded)], mods.Entries);
            var world = WorldTables.Load(data);
            Assert.Equal((21, 16, 24, 21, 5, 57, 2), (world.Regions.Count, world.Links.Count, world.Weather.Count, world.Climates.Count, world.Seasons.Count, world.Covers.Count, world.Land.Count));
            Assert.Equal("Ember Ground", world.Covers[world.Regions["ember-isles"].Scatter[0].Density.Keys.First()].Name);
            Assert.Equal("ember-isles", world.Regions.Keys.Last());
            Assert.Equal(29, world.Regions["ember-isles"].Roads.Single().Points().Count);
            Assert.Equal("bloodstone-coast--ember-isles", world.Links.Keys.Last());
            Assert.Equal(("Ember Rain", "ashfall", "light-rain"), (world.Weather["ember-rain"].Name, world.Weather["ember-rain"].EasesTo, world.Weather["ember-rain"].Elsewhere));
            Assert.Equal("ember-rain", world.Weather.Keys.Last());
            // The changed one in its place in the order.
            Assert.Equal(("Sea Fog", 0.8, 6), (world.Weather["fog"].Name, world.Weather["fog"].RoadSpeed, world.Weather.Keys.ToList().IndexOf("fog")));
            Assert.Equal((80, 60, 20.0), (world.Land["ember-isles"].Columns, world.Land["ember-isles"].Rows, world.Land["ember-isles"].Step));
            // The fifth season has its place in the year, which is its days longer; the mod's climate has its own numbers in it, and the game's climates,
            // which don't know it, are what they were: the year's numbers hold there.
            Assert.Equal(["spring", "summer", "embertide", "autumn", "winter"], world.Seasons.Keys);
            Assert.Equal(130, world.Seasons.Values.Sum(s => s.Days));
            var climate = world.Climates["ember-isles"];
            Assert.Equal((15.0, 0.0), (climate.Seasons["embertide"].Fronts["ember-rain"], climate.Spells[0].Seasons["embertide"]));
            foreach (var (id, own) in WorldDataTests.Committed.Climates)
                Assert.Equal(RecordSerializer.ToJson(own), RecordSerializer.ToJson(world.Climates[id]));
            // The game's own are as they were.
            Assert.Equal(RecordSerializer.ToJson(WorldDataTests.Committed.Regions["bloodstone-coast"]), RecordSerializer.ToJson(world.Regions["bloodstone-coast"]));
        }
        Assert.Contains("Info [Mods] ember-isles.pak: loaded (The Ember Isles 1.0 by A Modder)", log);
    }

    public static TheoryData<string, string> Wrong() => new()
    {
        { "no-link", "world/regions/ember-isles: \"Emberport\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.places[0])" },
        { "last-zone", "world/regions/ember-isles: the last zone, \"Warm Sands\", has shapes: ground outside every zone's shapes would be in none, so the last takes the rest and has none (at $.zones[1].shapes)" },
        { "link-to-nowhere", "world/links/bloodstone-coast--ember-isles: no region \"ember-isle\" (world/regions/ember-isle) (at $.to.region)" },
        { "over-another", "world/regions/bloodstone-coast: 2 regions' maps lie over each other here (bloodstone-coast, ember-isles): move one, or make it smaller (at $.origin)" },
        { "weather-loop", "world/weather/ember-rain: it never ends: ember-rain, then ember-rain again (at $.easesTo)" },
        { "missing-step", "world/climates/ember-isles: \"ember-rain\" eases into \"ashfall\", which the climate doesn't have: list \"ashfall\" too (0 if none are born here) (at $.fronts[\"ember-rain\"])" },
        { "no-such-season", "world/climates/ember-isles: no season \"ember-tide\" (world/seasons/ember-tide) (at $.seasons[\"ember-tide\"])" },
        { "no-such-cover", "world/regions/ember-isles: no ground cover \"ember-grund\" (world/covers/ember-grund) (at $.scatter[0].density[\"ember-grund\"])" },
        { "season-alone", "world/climates/ember-isles: \"sandstorm\" isn't among the climate's own fronts: list it there too (0 if none are born here in the other seasons) (at $.seasons[\"embertide\"].fronts[\"sandstorm\"])" },
    };

    [Theory]
    [MemberData(nameof(Wrong))]
    public void AModWithSomethingWrongInItsWorldIsLeftOutWithTheEntryAndTheField(string how, string problem)
    {
        using var scratch = new ModsScratch();
        MakeMod(scratch,
            how switch
            {
                "last-zone" => Isles with { Zones = [Isles.Zones[0], Isles.Zones[1] with { Shapes = [new WorldShape.Box { Left = 10 }] }] },
                "over-another" => Isles with { Origin = new(300, 10000), Width = 3000, Height = 3000 },
                "no-such-cover" => Isles with { Scatter = [new() { Feature = "tree-ember", Density = new Dictionary<string, double> { ["ember-grund"] = 0.2 } }] },
                _ => Isles,
            },
            how switch { "no-link" => null, "link-to-nowhere" => Causeway with { To = Causeway.To with { Region = "ember-isle" } }, _ => Causeway },
            how == "weather-loop" ? EmberRain with { EasesTo = "ember-rain" } : EmberRain,
            how switch
            {
                "missing-step" => Climate with { Fronts = new Dictionary<string, double> { ["ember-rain"] = 6 } },
                "weather-loop" => new(),
                "no-such-season" => Climate with { Seasons = new Dictionary<string, WorldClimateSeason> { ["ember-tide"] = new() } },
                "season-alone" => Climate with { Seasons = new Dictionary<string, WorldClimateSeason> { ["embertide"] = new() { Fronts = new Dictionary<string, double> { ["sandstorm"] = 3 } } } },
                _ => Climate,
            });
        var mods = new GameMods();
        var (data, _) = scratch.Mount(mods);
        using (data)
            Assert.Equal(20, WorldTables.Load(data).Regions.Count);
        var entry = Assert.Single(mods.Entries);
        Assert.Equal((ModState.LeftOut, problem), (entry.State, entry.Problem));
    }
}
