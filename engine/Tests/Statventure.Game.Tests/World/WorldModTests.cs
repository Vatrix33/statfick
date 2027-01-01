using System.Numerics;
using Brutal.StbApi;
using Statventure.Game.Data.World;
using Statventure.Game.Figures;
using Statventure.Game.Mods;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The world grows by files alone (GM4-11 and GM4-12, the user, 2026-12-22): a mod with a region far past today's coast on
/// land of its own, the link that joins it to an old region without that one's file, its climate, a new kind of weather, a
/// fifth season, a ground cover its trees stand on and one of the game's weathers changed, is checked at the game's start and loaded; the same mod with one thing wrong is
/// left out with the words that name the entry, the field and what to do. And so do the map's things and their colours (GM4 step
/// C7): a mod with a tree of its own, a look for it, one in a region, a season with a look and one of the game's looks changed.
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

    static WorldWeather EmberRain => new() { Name = "Ember Rain", Order = 500, Rank = 5, EasesTo = "ashfall", Elsewhere = "light-rain", OffRoadSpeed = 0.9, InBattle = new() { SpellDamage = new Dictionary<string, double> { ["fire"] = 15 } } };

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
            Assert.Equal((21, 21, 24, 21, 5, 59, 2), (world.Regions.Count, world.Links.Count, world.Weather.Count, world.Climates.Count, world.Seasons.Count, world.Covers.Count, world.Land.Count));
            Assert.Equal("Ember Ground", world.Covers[world.Regions["ember-isles"].Scatter[0].Density.Keys.First()].Name);
            Assert.Equal("ember-isles", world.Regions.Keys.Last());
            Assert.Equal(29, world.Regions["ember-isles"].Roads.Single().Points().Count);
            Assert.Equal("bloodstone-coast--ember-isles", world.Links.Keys.Last());
            Assert.Equal(("Ember Rain", "ashfall", "light-rain"), (world.Weather["ember-rain"].Name, world.Weather["ember-rain"].EasesTo, world.Weather["ember-rain"].Elsewhere));
            Assert.Equal("ember-rain", world.Weather.Keys.Last());
            Assert.Equal(15, world.Weather["ember-rain"].InBattle!.SpellDamage["fire"]);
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

    /// <summary>The regions the game added to the old ones are records like any other: a mod gives one a town more, another ground, a road elsewhere and another guide, and takes a guide's words away.</summary>
    [Fact]
    public void AModChangesARegionOfTheThreeNewOnes()
    {
        using var scratch = new ModsScratch();
        WorldRegion tors = WorldDataTests.Committed.Regions["hollow-tors"], city = WorldDataTests.Committed.Regions["low-city"];
        var changed = tors with
        {
            Name = "The Hollow Hills", Levels = new(40, 50), Places = [.. tors.Places, new() { Id = "gullrest", Name = "Gullrest", At = new(420, 300) }],
            Roads = [.. tors.Roads, new() { Start = new(420, 300), Pieces = [new WorldPathPiece.Line { To = new(612, 300) }] }],
            Zones = [.. tors.Zones.Select(z => z with { Speed = 2, Carriage = false, Levels = new(40, 50) })],
        };
        using (var writer = new ScratchFolder())
        {
            void Write(string path, object record)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(writer[$"mod/{path}.json"])!);
                File.WriteAllBytes(writer[$"mod/{path}.json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
            }
            Write(ModInfo.Path, Info);
            Write(WorldNames.RegionPath("hollow-tors"), changed);
            Write($"{WorldNames.GuidesFolder}/hollow-tors", new WorldGuide { Region = "hollow-tors", Settlements = new Dictionary<string, string> { ["gullrest"] = "Two huts and a mast." } });
            // The Low City one marsh where no carriage goes, with nothing strewn, as its rules name its old zones: its guide's ways and words stay as they are, and nobody minds.
            Write(WorldNames.RegionPath("low-city"), city with { Zones = [city.Zones[^1] with { Id = "marsh", Name = "Marsh", Carriage = false }], Scatter = [] });
            var pack = new PackWriter();
            pack.AddFolder(writer["mod"], GameMods.GameKinds, Importers.Find(typeof(RecordTypes).Assembly, typeof(WorldRegion).Assembly));
            pack.Write(scratch["player/mods/hollow-hills.pak"]);
        }
        var mods = new GameMods();
        var (data, _) = scratch.Mount(mods);
        using (data)
        {
            Assert.Equal((ModState.Loaded, null), (Assert.Single(mods.Entries).State, mods.Entries[0].Problem));
            var tables = WorldDataTests.ReadAll(data);
            Assert.Equal((20, 20, 3), (tables.Regions.Count, tables.Links.Count, tables.Guides.Count));
            Assert.Equal("Two huts and a mast.", Assert.Single(tables.Guides["hollow-tors"].Settlements).Value);
            Assert.Equal(2, tables.Guides["low-city"].OpenWays.Count);
            var world = new Continent(tables);
            var region = world.Region("hollow-tors");
            Assert.Equal(("The Hollow Hills", new WorldLevels(40, 50)), (region.Record.Name, world.GroundAt(region, new(300, 600)).Zone.Levels));
            Assert.Equal("gullrest", world.GroundAt(region, new(420, 300)).Place!.Id);
            Assert.NotNull(world.GroundAt(region, new(300, 600)).CarriageRefusal);
            Assert.Null(WorldDataTests.Continent.GroundAt(WorldDataTests.Continent.Region("hollow-tors"), new(300, 600)).CarriageRefusal);
        }
    }

    public static TheoryData<string, string> Wrong() => new()
    {
        { "no-link", "world/regions/ember-isles: \"Emberport\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.places[0])" },
        { "last-zone", "world/regions/ember-isles: the last zone, \"Warm Sands\", has shapes: ground outside every zone's shapes would be in none, so the last takes the rest and has none (at $.zones[1].shapes)" },
        { "link-to-nowhere", "world/links/bloodstone-coast--ember-isles: no region \"ember-isle\" (world/regions/ember-isle) (at $.to.region)" },
        { "over-another", "world/regions/bloodstone-coast: 2 regions' maps lie over each other here (bloodstone-coast, ember-isles): move one, or make it smaller (at $.origin)" },
        { "weather-loop", "world/weather/ember-rain: it never ends: ember-rain, then ember-rain again (at $.easesTo)" },
        { "weather-in-battle", "world/weather/ember-rain: \"cold\" isn't one of the elements: basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood (at $.inBattle.spellDamage[\"cold\"])" },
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
            how switch
            {
                "weather-loop" => EmberRain with { EasesTo = "ember-rain" },
                "weather-in-battle" => EmberRain with { InBattle = new() { SpellDamage = new Dictionary<string, double> { ["cold"] = 15 } } },
                _ => EmberRain,
            },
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

    // ---------------- The map's things and their colours (GM4 step C7) ----------------

    static readonly ModInfo CapsInfo = new() { Name = "Ember Caps", Author = "A Modder", Version = "1.0", Description = "Glowing caps." };

    const string CapModel = "models/map/ember/glowcap", CapsLook = "world/looks/glowcap", JungleLook = "world/looks/jungle-caps", EmbertideLook = "world/looks/embertide";

    static WorldModel Glowcap => new() { Name = "Glowcap", Shapes = [new() { Levels = [CapModel] }] };

    /// <summary>What the cap looks like everywhere: its model's four slots, one glowing.</summary>
    static WorldLook Caps => new()
    {
        Name = "Glowcaps", Tones = new Dictionary<string, WorldLookTone>
        {
            ["main"] = new() { Lit = "#a03040", Shadow = "#601828" }, ["main.trim"] = new() { Lit = "#f0e0d0" }, ["wrap"] = new() { Lit = "#d0c0a0", Shadow = "#907860" },
            ["gem"] = new() { Lit = "#ffd060", Shadow = "#ff9020", Glow = "#ff9020", Strength = 1.5 },
        },
    };

    static WorldLook JungleCaps => new() { Name = "The jungle's glowcaps", Regions = ["verdigris-jungle", "verdant-reach"], Tones = new Dictionary<string, WorldLookTone> { ["main"] = new() { Lit = "#30a060" } } };

    static WorldLook EmbertideColours => new()
    {
        Name = "Embertide", Seasons = ["embertide"], Tones = new Dictionary<string, WorldLookTone> { ["main"] = new() { Lit = "#ff6020" }, ["leaf1"] = new() { Lit = "#e08030", Shadow = "#904020" } },
        Some = [new() { OneIn = 5, Models = ["tree-pine", "tree-glowcap"], Tones = new Dictionary<string, WorldLookTone> { ["wrap"] = new() { Lit = "#ffffff" } } }],
    };

    /// <summary>The mod as its maker has it: a tree made in Blender (a .glb), its record, the looks, the season and a look of the game's changed, packed as the packer packs it.</summary>
    static void MakeCaps(ModsScratch scratch, WorldModel? cap = null, WorldLook? jungle = null, WorldLook? embertide = null, bool model = true, bool season = true)
    {
        var folder = scratch["mod"];
        foreach (var (path, record) in new (string, object?)[]
        {
            (ModInfo.Path, CapsInfo), ("world/models/tree-glowcap", cap ?? Glowcap), (CapsLook, Caps), (JungleLook, jungle ?? JungleCaps), (EmbertideLook, embertide ?? EmbertideColours),
            ("world/seasons/embertide", season ? Embertide : null),
            // The game's own list of where winter brings no snow, without the Sunward Coast (GM4-72: it is data).
            ("world/looks/without-snow", WorldDataTests.Committed.Looks["without-snow"] with { Regions = ["hollow-tors", "gloamfen-marsh", "stormwake-hills"] }),
        })
            if (record is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
                File.WriteAllBytes(Path.Combine(folder, path + ".json"), RecordSerializer.ToJsonUtf8(record.GetType(), record));
            }
        if (model)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, CapModel))!);
            File.Copy(Path.Combine(RaceOracle.Engine, "Tests", "Statventure.Tests", "Data", "Models", "new-style-item.glb"), Path.Combine(folder, CapModel + ".glb"));
        }
        var writer = new PackWriter();
        writer.AddFolder(folder, GameMods.GameKinds, Importers.Find(typeof(RecordTypes).Assembly, typeof(WorldRegion).Assembly));
        writer.Write(scratch["player/mods/ember-caps.pak"]);
    }

    [Fact]
    public void AModAddsATreeItsLooksAndASeason()
    {
        using var scratch = new ModsScratch();
        MakeCaps(scratch);
        var mods = new GameMods();
        var (data, _) = scratch.Mount(mods);
        using (data)
        {
            Assert.Equal([new ModEntry("ember-caps.pak", "Ember Caps", "A Modder", "1.0", "Glowing caps.", ModState.Loaded)], mods.Entries);
            var world = WorldTables.Load(data);
            Assert.Equal((126, 37, 5), (world.Models.Count, world.Looks.Count, world.Seasons.Count));
            // Its one model at every level, all its slots coloured in every region and season.
            var shape = world.Models["tree-glowcap"].Shapes.Single();
            Assert.Equal([CapModel, CapModel], [shape.At(0), shape.At(2)]);
            var model = ModelData.Load(data, shape.At(0));
            Assert.Equal(["gem", "main", "main.trim", "wrap"], model.Materials.Select(m => m.Slot).Order(StringComparer.Ordinal));
            var looks = new WorldLooks(world.Looks);
            foreach (var region in world.Regions.Keys)
                foreach (var season in world.Seasons.Keys)
                    Assert.All(model.Materials, m => Assert.NotNull(MapPalettes.Of(looks.In(region, season).Tones).ToneOf(m)));
            string Main(string region, string season) => looks.In(region, season).Tones["main"].Lit;
            // Its own colour, the jungle's, the season's over both; the jungle follows no season (the game's look), nor does a season of a mod reach where the seasons are listed.
            Assert.Equal(["#a03040", "#ff6020", "#30a060", "#ff6020", "#30a060", "#a03040"],
                [Main("alder-vale", "summer"), Main("alder-vale", "embertide"), Main("verdant-reach", "summer"), Main("verdant-reach", "embertide"), Main("verdigris-jungle", "embertide"), Main("gloamfen-marsh", "embertide")]);
            Assert.Equal(("#e08030", "#8fce55"), (looks.In("alder-vale", "embertide").Tones["leaf1"].Lit, looks.In("alder-vale", "summer").Tones["leaf1"].Lit));
            Assert.Equal(["banner", "crown-broad-deep", "crown-dusk-deep", "crown-jungle-deep", "crown-pine-deep", "tree-glowcap", "tree-pine"], looks.In("alder-vale", "embertide").Some.Keys.Order(StringComparer.Ordinal));
            var gem = MapPalettes.Of(looks.In("alder-vale", "summer").Tones).Slots["gem"];
            var glow = Colors.LinearFromHex("#ff9020");
            Assert.True(Vector3.Distance(new Vector3(glow.X, glow.Y, glow.Z) * 1.5f, gem.Glow!.Value) < 1e-6f);
            // The game's list changed: the Sunward Coast has snow, the others of it none; everything else is as it was.
            Assert.Equal(("#ffffff", "#e8674a"), (looks.In("sunward-coast", "winter").Tones["roof1"].Lit, looks.In("stormwake-hills", "winter").Tones["roof1"].Lit));
            var own = new WorldLooks(WorldDataTests.Committed.Looks);
            Assert.Equal("#4f9fc8", own.In("sunward-coast", "winter").Tones["roof1"].Lit);
            foreach (var region in world.Regions.Keys)
                foreach (var season in new[] { "spring", "summer", "autumn", "winter" })
                    if ((region, season) != ("sunward-coast", "winter"))
                        Assert.Equal(own.In(region, season).Tones, looks.In(region, season).Tones.Where(t => !Caps.Tones.ContainsKey(t.Key)));
        }
    }

    public static TheoryData<string, string> WrongCaps() => new()
    {
        { "no-model", "world/models/tree-glowcap: no model \"models/map/ember/glowcap\" (models/map/ember/glowcap) (at $.shapes[0].levels[0])" },
        { "no-season", "world/looks/embertide: no season \"embertide\" (world/seasons/embertide) (at $.seasons[0])" },
        { "at-odds", "world/looks/forests: 2 looks colour \"court\" in the same regions and seasons (forests, jungle-caps): leave it out of all but one, or let one name fewer regions or seasons (at $.tones[\"court\"])" },
        { "circle", "world/looks/jungle-caps: it leads in a circle: jungle-caps, then jungle-caps again (at $.like)" },
        { "no-colour", "world/looks/embertide: \"ember\" isn't a colour (#rrggbb) (at $.tones[\"main\"].lit)" },
        { "chasm", "world/models/tree-glowcap: it isn't east of the point before it: the line goes from west to east (at $.opening.points[1].at)" },
    };

    [Theory]
    [MemberData(nameof(WrongCaps))]
    public void AModWithSomethingWrongInItsLooksOrModelsIsLeftOut(string how, string problem)
    {
        using var scratch = new ModsScratch();
        MakeCaps(scratch,
            how == "chasm" ? Glowcap with { Opening = new WorldOpening.Chasm { Points = [new() { At = new(4, 0) }, new() { At = new(-4, 0) }] } } : null,
            how switch { "at-odds" => JungleCaps with { Like = "forests" }, "circle" => JungleCaps with { Like = "jungle-caps" }, _ => null },
            how == "no-colour" ? EmbertideColours with { Tones = new Dictionary<string, WorldLookTone> { ["main"] = new() { Lit = "ember" } } } : null,
            model: how != "no-model", season: how != "no-season");
        var mods = new GameMods();
        var (data, _) = scratch.Mount(mods);
        using (data)
            Assert.Equal((125, 34), (WorldTables.Load(data).Models.Count, WorldTables.Load(data).Looks.Count));
        var entry = Assert.Single(mods.Entries);
        Assert.Equal((ModState.LeftOut, problem), (entry.State, entry.Problem));
    }
}
