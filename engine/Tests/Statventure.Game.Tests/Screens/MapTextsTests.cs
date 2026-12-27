using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Map;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// What the map's window says is what the old one said (GM4 step B8; the oracle's <c>map-window</c> and, for the trips, A1's <c>world-hero-clock</c>), but for
/// what was changed on purpose, which each test names.
/// </summary>
public class MapTextsTests
{
    static Continent World => ContinentOracleTests.World;

    internal static IEnumerable<(JsonElement Input, JsonElement Output)> Cases(string part, string module = "map-window") =>
        OldGameReference.Load(module).Cases.Where(c => c.Input.GetProperty("part").GetString() == part);

    static string? Text(JsonElement of, string name) => of.GetProperty(name).GetString();

    /// <summary>Each region's header and its numbered destinations: the settlements, the sites and the roads out with the first settlement beyond, each with its key.</summary>
    [Fact]
    public void EveryRegionsHeaderAndDestinationsAreTheOldOnes()
    {
        using var data = new TestWorld();
        var links = WorldTables.Load(data.Data).Links.Values.ToList();
        var (regions, articles) = (0, 0);
        foreach (var (input, output) in Cases("region"))
        {
            var region = World.Region(Text(input, "region")!);
            // The Alder Vale shows its levels now (W23).
            Assert.Equal(region.Id == "alder-vale" ? "THE ALDER VALE · LEVEL 1–15" : Text(output, "line"), MapTexts.Region(region.Record));
            Assert.Equal(Text(output, "title"), MapMarkup.Title(region.Record));

            var offered = MapDestination.Of(World, links, region, null);
            var buttons = Markup.Element($"<div>{MapMarkup.Destinations(offered)}</div>").ElementChildren.ToList();
            var old = output.GetProperty("destinations").EnumerateArray().ToList();
            Assert.Equal(old.Select(b => Text(b, "words")), buttons.Select(b => b.TextContent));
            foreach (var (was, now, to) in old.Zip(buttons, offered))
            {
                var title = Text(was, "title");
                if (to.Road?.Region.Name is { } beyond && beyond.StartsWith("The ", StringComparison.Ordinal))
                {
                    // Its article is a small one now in the middle of the sentence (GM4-134); all else is as it was.
                    var once = $"Along the road into {beyond} to {to.Road.Value.Town.Name}";
                    Assert.StartsWith(once, title);
                    title = $"Along the road into the {beyond[4..]} to {to.Road.Value.Town.Name}" + title![once.Length..];
                    articles++;
                }
                Assert.Equal((Text(was, "key"), Text(was, "aria"), title, Text(was, "exit")),
                    (now.GetAttribute("data-map-hotkey"), now.GetAttribute("aria-keyshortcuts"), now.GetAttribute("title"), now.ClassName));
                Assert.Equal(Text(was, "road"), to.Road is null ? null : $"{World.RegionAt(to.At).Id}:{to.Road.Value.Town.Id}");
                if (to.Road is { } road)
                    Assert.Equal(World.RegionAt(to.At).ToContinent(road.Town.At), to.At);
            }
            regions++;
        }
        Assert.Equal((17, 7), (regions, articles));
    }

    /// <summary>The location's line, the zone and the level's pill at a net of points in every region and at every settlement and site, on foot and with the carriage.</summary>
    [Fact]
    public void WhereTheHeroIsReadsAsItDid()
    {
        var (points, seen) = (0, new HashSet<string>());
        foreach (var (input, output) in Cases("places"))
        {
            var region = World.Region(Text(input, "region")!);
            var bonus = new TravelBonus(Carriage: input.GetProperty("carriage").GetBoolean());
            foreach (var row in output.EnumerateArray())
            {
                if (row[2].ValueKind == JsonValueKind.Null)
                    continue;
                var ground = World.GroundAt(region, new(row[0].GetDouble(), row[1].GetDouble()), bonus);
                var level = row[4].GetString();
                // The Church's own words (its boss's level) are GM13's.
                if (row[3].GetString() is var zone && zone == "Church of Talos")
                    Assert.Equal(("Boss · Lv 44", "Safe"), (level, MapTexts.Level(ground.Zone)));
                else
                    Assert.Equal(level, MapTexts.Level(ground.Zone));
                Assert.Equal((row[2].GetString(), zone), (MapTexts.Location(ground), ground.Zone.Name));
                seen.Add($"{ground.Zone.Kind} {ground.Terrain}");
                points++;
            }
        }
        Assert.True(points > 2500, $"{points} points");
        // Every kind of ground was among them.
        Assert.Superset(new HashSet<string> { "Wild Land", "Wild River", "Road Road", "Town Land", "Town Road", "Closed Land", "Site Land" }, seen);
    }

    /// <summary>Why the hero can't go to a point: in the water of every kind and past the maps.</summary>
    [Fact]
    public void WhatCantBeReachedIsRefusedInTheOldWords()
    {
        var said = new Dictionary<string, int>();
        foreach (var (input, output) in Cases("refuse"))
        {
            var carriage = input.GetProperty("carriage").GetBoolean();
            foreach (var row in output.EnumerateArray())
            {
                WorldPoint point = new(row[0].GetDouble(), row[1].GetDouble());
                var old = row[2].GetString()!;
                // Where the three new regions lie there was nothing.
                if (World.RegionAt(point).Id is "hollow-tors" or "starpit-plain" or "low-city")
                    continue;
                var ground = World.GroundAt(point, new(Carriage: carriage));
                if (ground.Passable)
                    Assert.Contains(old, new[] { MapTexts.NoWay(carriage), MapTexts.RouteSet });
                else
                    Assert.Equal(old, MapTexts.NoGround(World, point));
                said[old] = said.GetValueOrDefault(old) + 1;
            }
        }
        Assert.Equal(6, said.Count);
        Assert.True(said["No way leads there: mountains or the sea."] > 500);
    }

    /// <summary>The scale bar at every zoom of the old map: the same up to 50 km, where the old one ended; now it goes on to 500 (GM4-28).</summary>
    [Fact]
    public void TheScaleBarIsTheOldOneAndGoesOnTo500Km()
    {
        var steps = Cases("scale").Single().Output.EnumerateArray().ToList();
        var longer = 0;
        foreach (var step in steps)
        {
            var scale = step[0].GetDouble();
            var (km, px) = MapTexts.ScaleBar(scale, World.Record.UnitsPerKm);
            if (km <= 50)
                Assert.Equal((step[1].GetString(), step[2].GetString()), ($"{km} km", $"{px}px"));
            else
            {
                Assert.Equal("50 km", step[1].GetString());
                longer++;
            }
            Assert.InRange(px, 70, 180);
        }
        Assert.InRange(longer, 1, steps.Count - 5);
        Assert.Equal((200, 78), MapTexts.ScaleBar(0.0292, World.Record.UnitsPerKm));
        Assert.Equal((500, 67), MapTexts.ScaleBar(0.01, World.Record.UnitsPerKm));
        // 70 px is long enough, a little less isn't.
        Assert.Equal((1, 70), MapTexts.ScaleBar(70 / World.Record.UnitsPerKm, World.Record.UnitsPerKm));
        Assert.Equal(2, MapTexts.ScaleBar(69.9 / World.Record.UnitsPerKm, World.Record.UnitsPerKm).Km);
    }

    /// <summary>The caravan's rows and hints, the boat's, and what either says on the way's end.</summary>
    [Fact]
    public void TheTripsReadAsTheyDid()
    {
        var routes = WorldRoutesOracleTests.Routes;
        var (rows, trips) = (0, 0);
        foreach (var (input, output) in Cases("caravan", "world-hero-clock"))
        {
            var at = Text(input, "at")!;
            var open = input.GetProperty("caravans").EnumerateArray().Select(c => c.GetString()!).ToList();
            var offered = routes.Caravans(open, at, null);
            if (output.TryGetProperty("rows", out var old))
            {
                var shown = Markup.Element($"<ul>{MapMarkup.Caravans(offered)}</ul>").ElementChildren.ToList();
                Assert.Equal(old.EnumerateArray().Select(r => (r[0].GetString(), r[1].GetString())),
                    shown.Select(li => (li.ElementChildren.FirstOrDefault(e => e.HasClass("caravan-name"))?.TextContent ?? li.TextContent, li.ElementChildren.FirstOrDefault(e => e.HasClass("caravan-facts"))?.TextContent)));
                rows += shown.Count;
            }
            if (!output.TryGetProperty("after", out var after))
                continue;
            var trip = Trip(at, w => WorldTrip.ByCaravan(World, routes, w with { Caravans = open }, Text(input, "go")!));
            Assert.Equal(Text(after, "message"), MapTexts.TravelledByCaravan(World.Place(at)!.Name, trip));
            trips++;
        }
        foreach (var (input, output) in Cases("boat", "world-hero-clock"))
        {
            var at = Text(input, "at")!;
            var boat = WorldTrip.ByBoat(World, Standing(at));
            Assert.Equal(Text(output, "hint"), MapTexts.Boat(boat));
            if (!output.TryGetProperty("after", out var after))
                continue;
            var message = Text(after, "message")!;
            Assert.Equal(message, MapTexts.Sailed(World.Place(at)!.Name, boat!, waits: message.EndsWith(".", StringComparison.Ordinal) && message.Contains("Your carriage waits", StringComparison.Ordinal)));
            trips++;
        }
        Assert.True(rows > 40 && trips >= 10, $"{rows} rows, {trips} trips");

        static WorldState Standing(string place) => new WorldState().At(World, WorldRoutesOracleTests.Places(World)[place]);
        static WorldTrip Trip(string place, Func<WorldState, WorldTrip?> of) => of(Standing(place)) ?? throw new InvalidOperationException($"no trip from {place}");
    }

    /// <summary>The words that later milestones speak of again, and those that only a moment of a journey shows.</summary>
    [Fact]
    public void TheOtherWords()
    {
        var alderkeep = World.Place("alderkeep")!;
        Assert.Equal("Arrived in Alderkeep.", MapTexts.Arrived(alderkeep));
        Assert.Equal("Destination reached.", MapTexts.Arrived(null));
        Assert.Equal(("Entered the Verdant Reach.", "Entered Stormwake Hills."), (MapTexts.Entered(World.Region("verdant-reach").Record), MapTexts.Entered(World.Region("stormwake-hills").Record)));
        Assert.Equal("Rough ground for a carriage: Deep Mire. The carriage is off; you go on on foot.", MapTexts.CarriageStopped("Rough ground for a carriage: Deep Mire."));
        Assert.Equal("Dusk · Light Rain", MapTexts.Light(18 * 60, "Light Rain"));
        Assert.Equal("Dusk", MapTexts.Light(18 * 60, null));
        var boat = WorldTrip.ByBoat(World, new WorldState().At(World, WorldRoutesOracleTests.Places(World)["seabridge"]))!;
        Assert.Equal("Sailing from Seabridge to Emberhaven… (click or Esc to skip)", MapTexts.Sailing("Seabridge", boat));
        // The carriage's switch, pressed: on, off, and off again where no way leads on with it.
        var pressed = Cases("stand").Where(c => c.Output.TryGetProperty("after", out _)).Select(c => (Now: c.Output.GetProperty("after"), Way: c.Input.TryGetProperty("destination", out _)))
            .Select(c => (Text(c.Now, "status")!, On: c.Now.GetProperty("active").GetBoolean(), c.Way)).Where(c => c.Item1 != "").ToHashSet();
        Assert.Superset(new HashSet<(string, bool, bool)> { (MapTexts.CarriageTaken, true, false), (MapTexts.CarriageLeft, false, false), (MapTexts.CarriageStaysOff, false, true) }, pressed);
        Assert.Equal("Travel and resting are paused until combat ends.", MapTexts.Instructions(stands: true, fallen: true, null, false, 0));
    }

    /// <summary>
    /// A name that begins with "The" has a small one in the middle of a sentence and its own where it stands first or alone (GM4-133). The old game has such
    /// names only for regions, and wrote them with a capital in its two sentences with them; the rule holds there too (GM4-134).
    /// </summary>
    [Fact]
    public void ANameWithAnArticleFitsItsSentence()
    {
        Assert.Equal(("the Lostwater", "River Aster", "Theodora's Rest", "the ninth bell"), (MapTexts.Within("The Lostwater"), MapTexts.Within("River Aster"), MapTexts.Within("Theodora's Rest"), MapTexts.Within("the ninth bell")));
        var land = World.Region("alder-vale");
        ContinentGround On(string river) => World.GroundAt(land.ToContinent(new(420, 490))) with { Place = null, Terrain = ContinentTerrain.River, River = river, Speed = 2 };
        Assert.Equal("Crossing the Lostwater · 2 km/h", MapTexts.Location(On("The Lostwater")));
        Assert.Equal("Crossing River Aster · 2 km/h", MapTexts.Location(On("River Aster")));

        var gate = World.Place("alderkeep")! with { Name = "The Sea Gate" };
        Assert.Equal("The Sea Gate · Castle city", MapTexts.Location(World.GroundAt(land.ToContinent(gate.At)) with { Place = gate }));
        Assert.Equal("Arrived in the Sea Gate.", MapTexts.Arrived(gate));
        Assert.Equal("Your carriage waits at the Sea Gate.", MapTexts.CarriageWaits(gate.Name));
        var boat = WorldTrip.ByBoat(World, new WorldState().At(World, WorldRoutesOracleTests.Places(World)["seabridge"]))! with { Place = gate };
        Assert.Equal("Sail to the Sea Gate · 12.6 hours", MapTexts.Boat(boat));
        Assert.Equal("Sailing from the Swallows to the Sea Gate… (click or Esc to skip)", MapTexts.Sailing("The Swallows", boat));
        Assert.Equal("Sailed from the Swallows to the Sea Gate in 12.6 hours. Your carriage waits at the Swallows.", MapTexts.Sailed("The Swallows", boat, waits: true));
        Assert.StartsWith("By caravan from the Swallows to the Sea Gate…", MapTexts.ByCaravan("The Swallows", boat));
        var road = WorldTrip.ByCaravan(World, WorldRoutesOracleTests.Routes, new WorldState { Caravans = ["alderkeep", "greenwatch"] }.At(World, land.ToContinent(gate.At)), "greenwatch")! with { Place = gate };
        Assert.StartsWith("Travelled by caravan from the Swallows to the Sea Gate: ", MapTexts.TravelledByCaravan("The Swallows", road));
        Assert.Equal("Along the road into the Verdant Reach to the Sea Gate", MapTexts.Road(World.Region("verdant-reach").Record, gate));
        Assert.StartsWith("Verdant Reach · ", MapTexts.Caravan(road.Road!));
    }

    /// <summary>The landscapes' names on the ground are in capitals whatever their region writes (GM4-132); a water's are as they are.</summary>
    [Fact]
    public void ALandscapesNameIsPaintedInCapitals()
    {
        static string Painted(string text, bool water) => MapTexts.Lettering(new() { Text = text, At = default, Water = water });
        Assert.Equal(("SALT MEADOWS", "THE NINTH BELL", "THE MOUNTAIN'S FOOT", "The Lostwater"), (Painted("Salt Meadows", false), Painted("the ninth bell", false), Painted("THE MOUNTAIN'S FOOT", false), Painted("The Lostwater", true)));
        // The old regions' names look as they did.
        Assert.All(World.Regions.SelectMany(r => r.Record.Lettering), l => Assert.Equal(l.Text, MapTexts.Lettering(l)));
    }
}

/// <summary>The window with the hero somewhere, beside the old one's in the same state (the oracle's <c>map-window</c>, part "stand"): every button and line.</summary>
public class MapWindowOracleTests(MapStageOfAClass made) : IClassFixture<MapStageOfAClass>
{
    static readonly string[] LaterWords = [" Rest here if you are in a settlement.", ", or a quest marker"];

    [Fact]
    public void EveryButtonAndLineIsTheOldOnes()
    {
        var stage = made.Stage.Fresh().Open();
        var cases = 0;
        foreach (var (input, output) in MapTextsTests.Cases("stand"))
        {
            WorldPoint Point(JsonElement p) => new(p.GetProperty("x").GetDouble(), p.GetProperty("y").GetDouble());
            var carriage = input.TryGetProperty("carriage", out var c) && c.ValueKind == JsonValueKind.Object
                ? new WorldCarriage { On = c.GetProperty("active").GetBoolean(), ParkedAt = c.GetProperty("parkedAt").GetString() } : null;
            var at = Point(output.GetProperty("position"));
            stage.Hero(hero => hero with { Hp = input.GetProperty("sheet").GetProperty("hp").GetInt32() });
            stage.At(input.GetProperty("region").GetString()!, null, at.X, at.Y, input.GetProperty("clock").GetDouble(), world => world with
            {
                Carriage = carriage, Caravans = [.. world.Caravans.Union(input.GetProperty("caravans").EnumerateArray().Select(id => id.GetString()!))],
                TimeSpeed = input.TryGetProperty("timeSpeed", out var speed) ? speed.GetDouble() : 1,
                Destination = input.TryGetProperty("destination", out var to) ? Point(to) : null, Route = [.. output.GetProperty("route").EnumerateArray().Select(Point)],
            });
            var travelling = input.TryGetProperty("travelling", out var goes) && goes.GetBoolean();
            if (travelling)
                stage.Key(" ", "Space");
            var which = input.ToString();

            Assert.Equal(output.GetProperty("clock").GetString(), stage.Says("map-clock"));
            // The rain of Stormwake and its thunder were always there; the weather comes with its own rules.
            Assert.Equal(output.GetProperty("light").GetString(), stage.Says("map-light-label"));
            var says = output.GetProperty("instructions").GetString()!;
            // Resting and quest markers are later milestones'.
            Assert.Equal(says.Replace(LaterWords[0], "").Replace("Click the map, a settlement, or a quest marker to", "Click the map or a settlement to"), stage.Says("map-instructions"));
            foreach (var old in output.GetProperty("buttons").EnumerateObject())
            {
                var button = stage.Q("#" + old.Name);
                string? Old(string name) => old.Value.GetProperty(name).GetString();
                bool Is(string name) => old.Value.GetProperty(name).GetBoolean();
                var hidden = Is("hidden");
                Assert.True(hidden == button.Hidden, $"{old.Name} is {(button.Hidden ? "hidden" : "there")}: {which}");
                Assert.True(hidden || Is("disabled") == button.IsDisabled, $"{old.Name} is {(button.IsDisabled ? "off" : "on")}: {which}");
                Assert.Equal((Old("key"), Old("aria"), Old("label")), (button.GetAttribute("data-map-hotkey"), button.GetAttribute("aria-keyshortcuts"), button.GetAttribute("aria-label")));
                // The old button said "Fit region" and showed the whole continent (GM4-28).
                Assert.Equal(old.Name == "map-fit" ? "Whole map" : Old("words"), button.TextContent);
                // A hidden carriage's button kept what it said last.
                if (old.Name != "map-carriage" || !hidden)
                    Assert.Equal((old.Name == "map-fit" ? "Whole map · Shortcut: 0" : Old("title"), Old("pressed")), (button.GetAttribute("title"), button.GetAttribute("aria-pressed")));
            }
            if (travelling)
                stage.Key(" ", "Space");
            cases++;
        }
        Assert.True(cases > 40, $"{cases}");
    }
}
