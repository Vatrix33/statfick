using System.Text;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The world's records' checks (GM4 step A5; Docs/Assets.md, "The world's records"): each broken once, over the game's own
/// world as a mod would break it, with the words its maker reads. The world as it is has no problem.
/// </summary>
public class WorldRecordTests
{
    static WorldTables Game => WorldDataTests.Committed;
    static WorldRegion Alder => Game.Regions["alder-vale"];
    static WorldRegion Basin => Game.Regions["mirrormere-basin"];
    static WorldLink FirstLink => Game.Links["alder-vale--stoneveil-foothills"];

    static WorldShape.Ellipse Oval(double x, double y, double rx, double ry) => new() { At = new(x, y), Rx = rx, Ry = ry };

    /// <summary>A small region with content east of the Bloodstone Coast's row, where the continent has no land: what a mod starts from.</summary>
    static WorldRegion NewRegion => new()
    {
        Name = "Test Isles", Order = 210, Origin = new(4000, 9000), Start = new(200, 200), Description = "Isles.",
        Places = [new() { Id = "testport", Name = "Testport", At = new(300, 300) }],
        Roads = [new() { Start = new(200, 200), Pieces = [new WorldPathPiece.Line { To = new(300, 300) }] }],
        Zones = [new() { Id = "shore", Name = "Shore", Shapes = [new WorldShape.Box { Right = 100 }] }, new() { Id = "meadows", Name = "Meadows" }],
    };

    static WorldLasts Hours => new() { Least = 1, Usual = 3, Most = 8 };

    static string[] Problems(object record)
    {
        using var world = new TestWorld();
        return [.. world.Problems(record)];
    }

    static string[] Region(WorldRegion region, string id = "alder-vale")
    {
        using var world = new TestWorld();
        return [.. world.RegionProblems(id, region)];
    }

    [Fact]
    public void TheWorldAsItIsHasNoProblem()
    {
        using var world = new TestWorld();
        Assert.Empty(world.AllProblems());
        Assert.Equal(148 + 34 + 121 + 1 + 6, world.Data.List(WorldNames.Folder).Count); // (the last six step D4's: two covers, four crowns)
    }

    // ---------------- A region alone ----------------

    [Fact]
    public void ARegionHasANameAndItsTitlesPart()
    {
        Assert.Equal(["the name is empty (at $.name)"], Region(Alder with { Name = " " }));
        Assert.Equal(["\"behind\" isn't a part of the title \"The roads ahead\" (at $.titleEmphasis)"], Region(Alder with { TitleEmphasis = "behind" }));
        Assert.Equal(["\"\" isn't a part of the title \"The roads ahead\" (at $.titleEmphasis)"], Region(Alder with { TitleEmphasis = "" }));
        Assert.Empty(Region(Alder with { TitleEmphasis = null }));
    }

    [Fact]
    public void ARiverHasAName()
    {
        Assert.Equal(["the river has no name: the map says \"Crossing …\" there (at $.rivers[0].name)"], Region(Alder with { Rivers = [Alder.Rivers[0] with { Name = "" }] }));
    }

    [Fact]
    public void TheZonesTakeTheWholeRegion()
    {
        Assert.Equal(["the region has no zones: it needs at least one, without shapes, for all its ground (at $.zones)"], Region(Alder with { Zones = [] }));
        var zones = Alder.Zones;
        Assert.Equal(["the last zone, \"Forest\", has shapes: ground outside every zone's shapes would be in none, so the last takes the rest and has none (at $.zones[2].shapes)"],
            Region(Alder with { Zones = [.. zones.Take(3)] }));
        Assert.Equal(["\"Plains\" has no shapes and isn't the last zone: it takes everything, so the zones after it are never met (at $.zones[0].shapes)"],
            Region(Alder with { Zones = [zones[3] with { Id = "first" }, .. zones] }));
        Assert.Equal(["the region has another zone \"plains\" (at $.zones[3].id)"], Region(Alder with { Zones = [zones[0], zones[1] with { Id = "plains" }, zones[2], zones[3]] }));
        Assert.Equal(["\"River\" lies on the region's rivers, and it has none (at $.zones[0].shapes)"], Region(Alder with { Rivers = [] }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Deep Forest")]
    [InlineData("tief_wald")]
    [InlineData("wäldchen")]
    public void IdsAreSmallLettersDigitsAndHyphens(string id)
    {
        Assert.Contains($"\"{id}\" isn't a zone's id (small letters a–z, digits and '-') (at $.id)", Problems(Alder.Zones[1] with { Id = id }));
        Assert.Contains($"\"{id}\" isn't a settlement's id (small letters a–z, digits and '-') (at $.id)", Problems(Alder.Places[0] with { Id = id }));
        Assert.Contains($"\"{id}\" isn't a site's id (small letters a–z, digits and '-') (at $.id)", Problems(Basin.Sites[0] with { Id = id }));
        Assert.Contains($"\"{id}\" isn't a road's id (small letters a–z, digits and '-') (at $.id)", Problems(FirstLink.From with { Id = id }));
        Assert.Contains($"\"{id}\" isn't a zone's id (small letters a–z, digits and '-') (at $.zone)", Problems(Game.Regions["bloodstone-coast"].Places[0].Access! with { Zone = id }));
        Assert.Empty(Problems(Alder.Zones[1] with { Id = "deep-wood-2" }));
    }

    [Fact]
    public void WhatHasANameIsNamed()
    {
        const string empty = "the name is empty (at $.name)";
        Assert.Equal([empty], Problems(Alder.Zones[1] with { Name = "" }));
        Assert.Equal([empty], Problems(Alder.Places[0] with { Name = "" }));
        Assert.Equal([empty], Problems(Basin.Sites[0] with { Name = "" }));
        Assert.Equal([empty], Problems(FirstLink.From with { Name = "" }));
        Assert.Equal([empty], Problems(Game.Weather["fog"] with { Name = "" }));
        var access = Game.Regions["bloodstone-coast"].Places[0].Access!;
        Assert.Equal([empty], Problems(access with { Name = "" }));
        Assert.Equal(["the class it lets in isn't named (at $.class)"], Problems(access with { Class = "" }));
        Assert.Equal(["the lettering is empty (at $.text)"], Problems(Alder.Lettering[0] with { Text = "" }));
    }

    [Fact]
    public void ShapesHoldSomething()
    {
        Assert.Equal(["must be above 0 (it is 0) (at $.rx)"], Problems(Oval(1, 1, 0, 5)));
        Assert.Equal(["must be above 0 (it is -1) (at $.ry)"], Problems(Oval(1, 1, 5, -1)));
        Assert.Equal(["the eastern edge isn't east of the western one (at $.right)"], Problems(new WorldShape.Box { Left = 5, Right = 5 }));
        Assert.Equal(["the southern edge isn't south of the northern one (at $.bottom)"], Problems(new WorldShape.Box { Top = 9, Bottom = 5 }));
        Assert.Equal(["the southern edge isn't south of the northern one (at $.bottom)"], Problems(new WorldShape.Box { Top = 5, Bottom = 5 }));
        Assert.Equal(["a box with no edge holds everything: a zone that takes the rest of its region has no shapes"], Problems(new WorldShape.Box()));
        Assert.Empty(Problems(new WorldShape.Box { Left = 5 }));
        Assert.Equal(["the highest level (4) is below the lowest (5) (at $.maximum)"], Problems(new WorldLevels(5, 4)));
        Assert.Equal(["must be 1 or more (it is 0) (at $.minimum)"], Problems(new WorldLevels(0, 4)));
    }

    /// <summary>A shape's edges belong to it; an edge not set is open past the region's border; the river's is where one runs.</summary>
    [Fact]
    public void AShapeHoldsItsEdges()
    {
        var oval = Oval(100, 100, 50, 20);
        Assert.Equal([true, true, false, true, false], new WorldPoint[] { new(100, 100), new(150, 100), new(150.01, 100), new(100, 120), new(100, 120.01) }.Select(p => oval.Holds(p, false)));
        var box = new WorldShape.Box { Left = 10, Bottom = 20 };
        Assert.Equal([true, true, false, true, false], new WorldPoint[] { new(10, 20), new(5000, -5000), new(9.99, 20), new(10, 0), new(10, 20.01) }.Select(p => box.Holds(p, false)));
        box = new WorldShape.Box { Top = 5, Right = 30 };
        Assert.Equal([true, true, false, true, false], new WorldPoint[] { new(30, 5), new(-5000, 5000), new(30.01, 5), new(30, 9), new(30, 4.99) }.Select(p => box.Holds(p, false)));
        Assert.Equal([true, false], new[] { true, false }.Select(river => new WorldShape.River().Holds(new(0, 0), river)));
        Assert.False(oval.Holds(new(0, 0), true));
    }

    [Fact]
    public void PathsGoSomewhere()
    {
        Assert.Equal(["the path has no pieces: it needs at least one (at $.pieces)"], Problems(new WorldPath { Start = new(1, 1), Pieces = [] }));
        Assert.Equal(["the piece has no points: it needs at least one (at $.points)"], Problems(new WorldPathPiece.Through { Points = [] }));
        Assert.Equal(["must be 1 or more and at most 1000 (it is 0) (at $.steps)"], Problems(new WorldPathPiece.Line { To = new(1, 1), Steps = 0 }));
        Assert.Equal(["must be 1 or more and at most 1000 (it is 1001) (at $.steps)"], Problems(new WorldPathPiece.Quadratic { Control = new(1, 1), To = new(1, 1), Steps = 1001 }));
        Assert.Equal(["must be 1 or more and at most 1000 (it is -1) (at $.steps)"], Problems(new WorldPathPiece.Cubic { First = new(1, 1), Second = new(1, 1), To = new(1, 1), Steps = -1 }));
    }

    /// <summary>A path's points: its start, each piece's steps from the end of the one before, the joints once.</summary>
    [Fact]
    public void APathsPointsAreItsPiecesOneAfterTheOther()
    {
        var path = new WorldPath
        {
            Start = new(0, 0),
            Pieces =
            [
                new WorldPathPiece.Line { To = new(4, 8), Steps = 2 }, new WorldPathPiece.Quadratic { Control = new(6, 8), To = new(8, 8), Steps = 2 },
                new WorldPathPiece.Cubic { First = new(8, 8), Second = new(8, 0), To = new(8, 0), Steps = 2 }, new WorldPathPiece.Through { Points = [new(9, 0), new(9, 1)] },
            ],
        };
        Assert.Equal([new(0, 0), new(2, 4), new(4, 8), new(6, 8), new(8, 8), new(8, 4), new(8, 0), new(9, 0), new(9, 1)], path.Points());
        Assert.Equal((12, 28, 42), (new WorldPathPiece.Line { To = default }.Steps, new WorldPathPiece.Quadratic { Control = default, To = default }.Steps, new WorldPathPiece.Cubic { First = default, Second = default, To = default }.Steps));
    }

    // ---------------- On ground ----------------

    [Fact]
    public void WhatStandsStandsOnTheRegionsMap()
    {
        Assert.Equal(["the start is off the region's map (x 1700, y 490; the map is 1600 × 1000) (at $.start)"], Region(Alder with { Start = new(1700, 490) }));
        Assert.Equal(["\"Millhaven\" is off the region's map (x 1110, y -1; the map is 1600 × 1000) (at $.places[1].at)"],
            Region(Alder with { Places = [Alder.Places[0], Alder.Places[1] with { At = new(1110, -1) }, .. Alder.Places.Skip(2)] }));
        Assert.Equal(["\"Church of Talos\" is off the region's map (x 380, y 1000.5; the map is 1600 × 1000) (at $.sites[0].at)"],
            Region(Game.Regions["stormwake-hills"] with { Sites = [Game.Regions["stormwake-hills"].Sites[0] with { At = new(380, 1000.5) }] }, "stormwake-hills"));
        Assert.Contains("the start is nowhere (x NaN, y 490) (at $.start)", Region(Alder with { Start = new(double.NaN, 490) }));
        // A road may run past the map (into the ground between regions), and the edge is on it.
        Assert.Empty(Region(Alder with { Start = new(0, 0) }));
    }

    [Fact]
    public void NothingStandsInALakeButOnItsIslandsAndBridges()
    {
        Assert.Equal(["the start is in a lake (x 740, y 600), on no island and no bridge (at $.start)"], Region(Basin with { Start = new(740, 600) }, "mirrormere-basin"));
        // The Institute stands on the island; without the island in the lake.
        var bare = Basin with { Lakes = [Basin.Lakes[0] with { Islands = [] }] };
        Assert.Contains("\"Institute of Magic\" is in a lake (x 740, y 420), on no island and no bridge (at $.sites[0].at)", Region(bare, "mirrormere-basin"));
        // Its road without its bridge.
        var roads = Basin.Roads.Select(r => r with { Bridge = 0 }).ToList();
        Assert.Contains(Region(Basin with { Roads = roads }, "mirrormere-basin"), p => p.StartsWith("the road runs into a lake (x ", StringComparison.Ordinal) && p.EndsWith("): give it a bridge (at $.roads[1])", StringComparison.Ordinal));
        // On the bridge.
        Assert.Empty(Region(Basin with { Start = new(1100, 424) }, "mirrormere-basin"));
        Assert.Equal(["the start is in a lake (x 1100, y 440), on no island and no bridge (at $.start)"], Region(Basin with { Start = new(1100, 440) }, "mirrormere-basin"));
    }

    [Fact]
    public void NothingStandsWhereNoLandsPictureReaches()
    {
        var far = Alder with { Origin = new(50000, 0), Places = [], Roads = [], Rivers = [], Zones = [Alder.Zones[3]], Retreat = "verdant-reach" };
        Assert.Equal(["the start is where no land's picture reaches (x 420, y 490; x 50588, y 686 of the continent, and continent's land ends at x -7200 to 11184, y -6100 to 10988): " +
            "move the region, or give it land of its own (at $.start)"], Region(far, "far"));
        // With land of its own.
        using var world = new TestWorld();
        world.Write(WorldNames.LandFolder + "/far", new WorldLand { X0 = 50000, Y0 = 0, Step = 1000, Columns = 3, Rows = 3, Unit = 2, Cells = [.. Enumerable.Repeat((byte)200, 9)] });
        Assert.Empty(world.RegionProblems("far", far with { Land = "far" }));
    }

    // ---------------- Across the world ----------------

    [Fact]
    public void NoTwoRegionsLieOverEachOther()
    {
        using var world = new TestWorld();
        var twin = NewRegion with { Origin = new(1000, 0), Width = 500, Height = 300, Places = [], Roads = [], Retreat = "alder-vale" };
        const string over = "2 regions' maps lie over each other here (alder-vale, twin): move one, or make it smaller (at $.origin)";
        Assert.Equal([over], world.RegionProblems("twin", twin));
        Assert.Equal([over], world.Problems(Alder));
        Assert.Empty(world.Problems(Game.Regions["high-stoneveil"]));
        // Side by side they share an edge and no ground.
        Assert.Empty(world.RegionProblems("twin", twin with { Origin = new(2240, 0), Width = 100, Start = new(50, 200) }));
    }

    [Fact]
    public void NoTwoPlacesOfTheWorldShareAnId()
    {
        Assert.Equal(["2 settlements or sites have the id \"alderkeep\" (alder-vale, verdant-reach): saves name them by it, so each needs its own (at $.places[1].id)"],
            Region(Game.Regions["verdant-reach"] with { Places = [Game.Regions["verdant-reach"].Places[0], Game.Regions["verdant-reach"].Places[1] with { Id = "alderkeep" }] }, "verdant-reach"));
        Assert.Equal(["2 settlements or sites have the id \"alderkeep\" (alder-vale, mirrormere-basin): saves name them by it, so each needs its own (at $.sites[0].id)"],
            Region(Basin with { Sites = [Basin.Sites[0] with { Id = "alderkeep" }] }, "mirrormere-basin"));
        // Alone, within the region.
        Assert.Equal(["2 settlements or sites have the id \"alderkeep\": saves name them by it, so each needs its own (at $.places[0].id)", "2 settlements or sites have the id \"alderkeep\": saves name them by it, so each needs its own (at $.places[1].id)"],
            RecordChecks.Check(Alder with { Places = [Alder.Places[0], Alder.Places[1] with { Id = "alderkeep" }] }).Select(p => p.ToString()));
    }

    [Fact]
    public void ABoatHasItsHarbour()
    {
        var coast = Game.Regions["sunward-coast"];
        var at = Enumerable.Range(0, coast.Places.Count).Single(i => coast.Places[i].Boat is not null);
        WorldRegion With(WorldBoat boat) => coast with { Places = [.. coast.Places.Select((p, i) => i == at ? p with { Boat = boat } : p)] };
        Assert.Equal([$"cinder-isle has no settlement \"seabridge\" (at $.places[{at}].boat.place)"], Region(With(new() { Region = "cinder-isle", Place = "seabridge", Minutes = 756 }), "sunward-coast"));
        Assert.Equal([$"no region \"atlantis\" (world/regions/atlantis) (at $.places[{at}].boat.region)"], Region(With(new() { Region = "atlantis", Place = "seabridge", Minutes = 756 }), "sunward-coast"));
        Assert.Equal([$"must be above 0 (it is 0) (at $.places[{at}].boat.minutes)"], Region(With(new() { Region = "cinder-isle", Place = "emberhaven", Minutes = 0 }), "sunward-coast"));
    }

    [Fact]
    public void ABeatenHeroFindsASettlement()
    {
        var summit = Game.Regions["stoneveil-summit"];
        Assert.Equal(["no settlement here takes everyone in, so the region needs a retreat: the region a beaten hero is brought to (at $.retreat)"], Region(summit with { Retreat = null }, "stoneveil-summit"));
        // A place only one class may enter takes in no other.
        Assert.Equal(["no settlement here takes everyone in, so the region needs a retreat: the region a beaten hero is brought to (at $.retreat)"],
            Region(Game.Regions["bloodstone-coast"] with { Retreat = null }, "bloodstone-coast"));
        using var world = new TestWorld();
        world.Write(WorldNames.RegionPath("bloodstone-coast"), Game.Regions["bloodstone-coast"] with { Retreat = "stoneveil-summit" });
        Assert.Equal(["the retreats lead round without a settlement: bloodstone-coast, then stoneveil-summit, then bloodstone-coast again (at $.retreat)"],
            world.RegionProblems("stoneveil-summit", summit with { Retreat = "bloodstone-coast" }));
        Assert.Equal(["no region \"nowhere\" (world/regions/nowhere) (at $.retreat)"], Region(summit with { Retreat = "nowhere" }, "stoneveil-summit"));
    }

    [Fact]
    public void AnUnchartedRegionHoldsNothing()
    {
        Assert.Equal(["the region is uncharted and has settlements, sites or roads: the map would show none of them (at $.uncharted)"],
            Region(Game.Regions["verdigris-jungle"] with { Uncharted = true }, "verdigris-jungle"));
        // Any one of the three is content.
        // The Low City as the old game had it: a name and a retreat. (The converter takes what is strewn from the file, and that stands in today's zones.)
        var empty = OldWorldConverter.World.Regions["low-city"] with { Scatter = [], Features = [] };
        Assert.Empty(Region(empty, "low-city"));
        Assert.All(new[] { empty with { Places = [NewRegion.Places[0]] }, empty with { Sites = [Basin.Sites[0]] }, empty with { Roads = [Alder.Roads[0]] } },
            region => Assert.Contains(Region(region, "low-city"), p => p.StartsWith("the region is uncharted and has settlements, sites or roads", StringComparison.Ordinal)));
    }

    /// <summary>A region across the sea: its settlement is lost without a boat (or a link over land), found with one.</summary>
    [Fact]
    public void EverySettlementCanBeReached()
    {
        using var world = new TestWorld();
        var isles = NewRegion;
        Assert.Equal(["\"Testport\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.places[0])"],
            world.RegionProblems("test-isles", isles));
        // By boat from Seabridge.
        var coast = Game.Regions["sunward-coast"];
        world.Write(WorldNames.RegionPath("sunward-coast"), coast with { Places = [.. coast.Places.Select(p => p.Boat is null ? p : p with { Boat = new() { Region = "test-isles", Place = "testport", Minutes = 60 } })] });
        Assert.Empty(world.Problems(isles));
        // The boat to Cinder Isle was that one: its settlement and its site are lost now.
        Assert.Equal(["\"Emberhaven\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.places[0])",
            "\"Hearth Home\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.sites[0])"], world.Problems(Game.Regions["cinder-isle"]));
        // A second boat goes on there from the first one's landing.
        var onward = coast.Places.Single(p => p.Boat is not null).Boat!;
        world.Write(WorldNames.RegionPath("test-isles"), isles with { Places = [isles.Places[0] with { Boat = onward }] });
        Assert.Empty(world.Problems(Game.Regions["cinder-isle"]));
    }

    /// <summary>The same region joined by a link: its road's ground carries over the sea, so its settlement is reached on foot.</summary>
    [Fact]
    public void ALinkCarriesOverTheSea()
    {
        using var world = new TestWorld();
        world.Write(WorldNames.RegionPath("test-isles"), NewRegion);
        Assert.StartsWith("\"Testport\" can't be reached", Assert.Single(world.Problems(NewRegion)));
        var link = new WorldLink
        {
            From = new() { Region = "bloodstone-coast", Id = "far-road", Name = "Road to the Test Isles", At = new(1240, 794) }, To = new() { Region = "test-isles", Id = "far-road", Name = "Road back", At = new(200, 200) },
        };
        world.Write(WorldNames.LinksFolder + "/bloodstone-coast--test-isles", link);
        Assert.Empty(world.Problems(link));
        Assert.Empty(world.Problems(NewRegion));
    }

    /// <summary>
    /// A region north-west of the continent's picture, on land of its own: the search takes the other land in, in every
    /// direction. A land out of all measure far off is its own check's to report; the search is left out, not broken by it.
    /// </summary>
    [Fact]
    public void ALandOfItsOwnIsSearchedToo()
    {
        using var world = new TestWorld();
        // 100 × 80 points of 20 units from x -12000, y -9000 (the continent's picture starts at x -7200, y -6100): dry but for a channel
        // four points wide at x -11000.
        byte[] Cells(bool channel) => [.. Enumerable.Range(0, 80 * 100).Select(i => channel && i % 100 is >= 50 and < 54 ? (byte)0 : (byte)200)];
        WorldLand Land(bool channel, double x0 = -12000) => new() { X0 = x0, Y0 = -9000, Step = 20, Columns = 100, Rows = 80, Unit = 2, Cells = Cells(channel) };
        var north = NewRegion with { Origin = new(-12000, -9000), Land = "north", Start = new(900, 200), Places = [NewRegion.Places[0] with { At = new(100, 900) }], Roads = [] };
        var link = new WorldLink
        {
            From = new() { Region = "alder-vale", Id = "far-road", Name = "Road north", At = Game.Links["alder-vale--stoneveil-foothills"].From.At }, To = new() { Region = "test-isles", Id = "far-road", Name = "Road south", At = new(1000, 200) },
        };
        world.Write(WorldNames.LinksFolder + "/alder-vale--test-isles", link);
        // The link ends east of the channel, the settlement is west of it.
        world.Write(WorldNames.LandFolder + "/north", Land(channel: true));
        Assert.Equal(["\"Testport\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.places[0])"], world.RegionProblems("test-isles", north));
        world.Write(WorldNames.LandFolder + "/north", Land(channel: false));
        Assert.Empty(world.RegionProblems("test-isles", north));
        // A thousand million units west: no answer, no exception, and the land's own problem.
        var far = Land(channel: false, x0: -1e9);
        world.Write(WorldNames.LandFolder + "/north", far);
        Assert.Empty(world.RegionProblems("test-isles", north).Where(p => !p.Contains("no land's picture reaches", StringComparison.Ordinal)));
        Assert.Contains("units from the nearest region (test-isles)", Assert.Single(world.Problems(far)));
    }

    /// <summary>A lake cuts a region in two; the bridge of a road over it joins it again.</summary>
    [Fact]
    public void OnlyABridgeCrossesALake()
    {
        using var world = new TestWorld();
        // Without its bridge the Institute's island is out of reach (and its road in the water).
        var problems = world.RegionProblems("mirrormere-basin", Basin with { Roads = [.. Basin.Roads.Where(r => r.Bridge == 0)] });
        Assert.Equal(["\"Institute of Magic\" can't be reached from where a new hero starts, neither on foot nor by boat: it needs a road, a link to another region or a boat (at $.sites[0])"], problems);
        // The road alone, without its bridge, keeps no ground in the lake either.
        Assert.Contains(problems[0], world.RegionProblems("mirrormere-basin", Basin with { Roads = [.. Basin.Roads.Select(r => r with { Bridge = 0 })] }));
    }

    /// <summary>
    /// An entry of another kind in one of the world's folders: the game names it and stops, the checks pass over it (its own
    /// problem is reported where it is). An entry in a folder further down isn't the world's.
    /// </summary>
    [Fact]
    public void TheWorldsFoldersHoldTheirOwnKind()
    {
        using var world = new TestWorld();
        world.Write(WorldNames.WeatherFolder + "/storms/squall", Game.Weather["gale"] with { Name = "Squall" });
        Assert.Equal(Game.Weather.Keys, WorldTables.Load(world.Data).Weather.Keys);
        world.Write(WorldNames.WeatherFolder + "/odd", Game.Climates["stormwake-hills"]);
        Assert.Equal(Game.Weather.Keys, WorldTables.Read(world.Data).Weather.Keys);
        Assert.Contains("world/weather/odd", Assert.Throws<DataFileException>(() => WorldTables.Load(world.Data).Weather).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReferencesOfARegionExist()
    {
        Assert.Equal(["no theme \"alder\" (audio/themes/alder) (at $.theme)"], Region(Alder with { Theme = "alder" }));
        Assert.Equal(["no theme \"combat@alder\" (audio/themes/combat.alder) (at $.battleTheme)"], Region(Alder with { BattleTheme = "combat@alder" }));
        Assert.Equal(["no climate \"alder\" (world/climates/alder) (at $.climate)"], Region(Alder with { Climate = "alder" }));
        Assert.Equal(["no land \"alder\" (world/land/alder) (at $.land)"], Region(Alder with { Land = "alder" }));
    }

    [Fact]
    public void AClimatesSpellsLieOverZonesTheRegionHas()
    {
        using var world = new TestWorld();
        world.Write(WorldNames.ClimatesFolder + "/alder-vale", new WorldClimate { Spells = [new() { Weather = "fog", Lasts = Hours, Zones = ["river", "bog"] }] });
        Assert.Equal(["the climate \"alder-vale\" has weather over a zone \"bog\", which the region doesn't have (at $.climate)"], world.Problems(Alder));
    }

    // ---------------- Links ----------------

    [Fact]
    public void ALinkJoinsTwoRegionsOnGround()
    {
        Assert.Equal(["both ends are in alder-vale: a link joins two regions (at $.to.region)"], Problems(FirstLink with { To = FirstLink.From with { Id = "other-road" } }));
        Assert.Equal(["no region \"atlantis\" (world/regions/atlantis) (at $.to.region)"], Problems(FirstLink with { To = FirstLink.To with { Region = "atlantis" } }));
        Assert.Equal(["the road's end in alder-vale is off the region's map (x 1120, y -20; the map is 1600 × 1000) (at $.from.at)"], Problems(FirstLink with { From = FirstLink.From with { At = new(1120, -20) } }));
        var lake = Game.Links["stormwake-hills--mirrormere-basin"];
        Assert.Equal(["the road's end in mirrormere-basin is in a lake (x 740, y 600), on no island and no bridge (at $.to.at)"], Problems(lake with { To = lake.To with { At = new(740, 600) } }));
    }

    [Fact]
    public void NoTwoRoadsOutOfARegionShareAnId()
    {
        using var world = new TestWorld();
        var second = FirstLink with { From = FirstLink.From with { At = new(100, 100) }, To = new() { Region = "sunward-coast", Id = "far-road", Name = "Road", At = new(800, 900) } };
        world.Write(WorldNames.LinksFolder + "/alder-vale--sunward-coast", second);
        Assert.Equal(["2 roads out of alder-vale have the id \"north-road\" (alder-vale--stoneveil-foothills, alder-vale--sunward-coast): each needs its own (at $.from.id)"], world.Problems(second));
    }

    /// <summary>The map numbers a region's settlements, sites and roads out for the keys 1 to 9: a tenth would have none.</summary>
    [Fact]
    public void EveryDestinationHasAKey()
    {
        // Alder Vale: 4 settlements and 3 roads out.
        static WorldRegion With(int places) => Alder with { Places = [.. Alder.Places, .. Enumerable.Range(1, places - Alder.Places.Count).Select(i => Alder.Places[0] with { Id = $"hamlet-{i}", Name = "Hamlet" })] };
        using var world = new TestWorld();
        Assert.Empty(world.RegionProblems("alder-vale", With(6)));
        Assert.Empty(world.Problems(FirstLink));
        Assert.Empty(world.RegionProblems("alder-vale", With(7)));
        Assert.Equal(["alder-vale has 10 destinations (7 settlements and sites, 3 roads out), at most 9: the map numbers them for the keys 1 to 9 (at $.from.region)"], world.Problems(FirstLink));
        Assert.Empty(world.RegionProblems("alder-vale", With(9)));
        Assert.Equal(["10 settlements and sites, at most 9: the map numbers a region's destinations for the keys 1 to 9 (at $.places)"], world.RegionProblems("alder-vale", With(10)));
        Assert.Empty(world.Problems(FirstLink));
        // A site counts as a settlement does, and so does one road more.
        Assert.Single(world.RegionProblems("alder-vale", With(9) with { Sites = [Basin.Sites[0] with { Id = "tower", At = Alder.Places[0].At }] }));
        Assert.Empty(world.RegionProblems("alder-vale", With(6)));
        var fourth = FirstLink with { From = FirstLink.From with { Id = "far-road", At = new(100, 100) }, To = new() { Region = "sunward-coast", Id = "far-road", Name = "Road", At = new(800, 900) } };
        world.Write(WorldNames.LinksFolder + "/alder-vale--sunward-coast", fourth);
        Assert.Equal(["alder-vale has 10 destinations (6 settlements and sites, 4 roads out), at most 9: the map numbers them for the keys 1 to 9 (at $.from.region)"], world.Problems(fourth));
    }

    // ---------------- The land and the continent ----------------

    [Fact]
    public void LandHasItsPointsAndLiesNearARegion()
    {
        var land = new WorldLand { X0 = 20000, Y0 = 0, Step = 100, Columns = 2, Rows = 2, Unit = 2, Cells = [127, 127, 127, 128] };
        Assert.Equal(["3 points for 2 × 2 (at $.cells)"], Problems(new WorldLand { X0 = 0, Y0 = 0, Step = 1, Columns = 2, Rows = 2, Unit = 2, Cells = [1, 2, 3] }));
        // Its one point of land is 9,960 units east and 390 north of Cinder Isle's map.
        Assert.Equal(["there is land 9968 units from the nearest region (cinder-isle), at x 20100, y 100 of the continent: a region's ground reaches 840 units past its map, so land must lie nearer to one (at $.cells)"], Problems(land));
        Assert.Empty(Problems(new WorldLand { X0 = 20000, Y0 = 0, Step = 100, Columns = 2, Rows = 2, Unit = 2, Cells = [127, 127, 127, 127] }));
    }

    [Fact]
    public void ALandsDescriptionSaysWhatIsMissing()
    {
        string Import(string description, byte[]? picture = null)
        {
            using var folder = new ScratchFolder();
            Directory.CreateDirectory(folder["world/land"]);
            File.WriteAllText(folder["world/land/isle.land.json"], description);
            if (picture is not null)
                File.WriteAllBytes(folder["world/land/isle.png"], picture);
            var writer = new PackWriter();
            return Record.Exception(() => { writer.AddFolder(folder.Root, Mods.GameMods.GameKinds, Importers.Find(typeof(RecordTypes).Assembly, typeof(WorldRegion).Assembly)); })?.Message ?? "";
        }
        const string good = "{ \"x0\": 0, \"y0\": 0, \"step\": 16, \"unit\": 2, \"picture\": \"isle.png\" }";
        Assert.Contains("the description isn't a JSON object", Import("[]"));
        Assert.Contains("the description has no number \"step\"", Import(good.Replace("\"step\"", "\"steps\"")));
        Assert.Contains("the description has no string \"picture\"", Import(good.Replace("\"isle.png\"", "3")));
        Assert.Contains("isle.png", Import(good));
        Assert.Contains("the picture isle.png isn't an image stb_image reads", Import(good, Encoding.UTF8.GetBytes("no picture")));
        var picture = File.ReadAllBytes(OldWorldConverter.LandPicture);
        Assert.Contains("must be above 0 (it is 0) (at $.step)", Import(good.Replace("16", "0"), picture));
        Assert.Equal("", Import(good, picture));
    }

    [Fact]
    public void ANewHeroStartsInARegionWithContent()
    {
        var continent = Game.Continent!;
        using (var world = new TestWorld())
        {
            world.Write(WorldNames.RegionPath("low-city"), OldWorldConverter.World.Regions["low-city"]);
            Assert.Equal(["low-city is uncharted: a new hero needs a region with content to start in (at $.startRegion)"], world.Problems(continent with { StartRegion = "low-city" }));
        }
        Assert.Equal(["no region \"nowhere\" (world/regions/nowhere) (at $.startRegion)"], Problems(continent with { StartRegion = "nowhere" }));
        Assert.Equal(["no land \"nowhere\" (world/land/nowhere) (at $.land)"], Problems(continent with { Land = "nowhere" }));
        Assert.Equal(["must be above 0 (it is 0) (at $.scale)"], Problems(continent with { Scale = 0 }));
        Assert.Equal(["no theme \"nothing\" (audio/themes/nothing) (at $.fallbackTheme)"], Problems(continent with { FallbackTheme = "nothing" }));
    }

    // ---------------- Weathers and climates ----------------

    [Fact]
    public void AWeatherEasesToAnEnd()
    {
        using var world = new TestWorld();
        world.Write(WorldNames.WeatherFolder + "/overcast", Game.Weather["overcast"] with { EasesTo = "thunderstorm" });
        const string loop = "it never ends: heavy-rain, then light-rain, then overcast, then thunderstorm, then torrential-rain, then heavy-rain again (at $.easesTo)";
        Assert.Equal([loop], world.Problems(Game.Weather["torrential-rain"]));
        Assert.Equal(["no weather \"mist\" (world/weather/mist) (at $.easesTo)"], Problems(Game.Weather["fog"] with { EasesTo = "mist" }));
        Assert.Empty(Problems(Game.Weather["thunderstorm"]));
    }

    /// <summary>What a weather is over a region that doesn't have it: one there is, and never back to one met on the way, by the same field or by easing.</summary>
    [Fact]
    public void AWeatherIsSomethingElsewhere()
    {
        using var world = new TestWorld();
        WorldWeather snow = Game.Weather["snowfall"] with { Elsewhere = null }, blizzard = Game.Weather["blizzard"] with { Elsewhere = null }, rain = Game.Weather["heavy-rain"];
        Assert.Equal(["no weather \"slush\" (world/weather/slush) (at $.elsewhere)"], Problems(snow with { Elsewhere = "slush" }));
        void Write(string id, WorldWeather weather) => world.Write(WorldNames.WeatherFolder + "/" + id, weather);
        // Snow is rain where it is warm, on down the rain's steps: fine.
        Write("snowfall", snow with { Elsewhere = "light-rain" });
        Write("blizzard", blizzard with { Elsewhere = "heavy-rain" });
        Assert.Empty(world.Problems(snow with { Elsewhere = "light-rain" }));
        Assert.Empty(world.Problems(blizzard with { Elsewhere = "heavy-rain" }));
        // And rain a blizzard where it is cold: round and round.
        Write("heavy-rain", rain with { Elsewhere = "blizzard" });
        Assert.Equal(["it leads in a circle: heavy-rain, then blizzard, then heavy-rain again (at $.elsewhere)"], world.Problems(blizzard with { Elsewhere = "heavy-rain" }));
        Assert.Equal(["it leads in a circle: blizzard, then heavy-rain, then blizzard again (at $.elsewhere)"], world.Problems(rain with { Elsewhere = "blizzard" }));
        // By easing on the way too: a blizzard is a snowfall, which is heavy rain elsewhere.
        Write("blizzard", blizzard);
        Write("snowfall", snow with { Elsewhere = "heavy-rain" });
        Assert.Equal(["it leads in a circle: blizzard, then snowfall, then heavy-rain, then blizzard again (at $.elsewhere)"], world.Problems(rain with { Elsewhere = "blizzard" }));
        // Itself.
        Write("fog", Game.Weather["fog"] with { Elsewhere = "fog" });
        Assert.Equal(["it leads in a circle: fog, then fog again (at $.elsewhere)"], world.Problems(Game.Weather["fog"] with { Elsewhere = "fog" }));
    }

    /// <summary>Many weathers that are and ease into the same next one are gone through once each, not once for each way there is.</summary>
    [Fact(Timeout = 60000)]
    public async Task ManyWaysToOneWeatherAreGoneThroughOnce()
    {
        using var world = new TestWorld();
        for (var i = 0; i < 60; i++)
            world.Write($"{WorldNames.WeatherFolder}/step-{i:00}", new WorldWeather { Name = "Step", Elsewhere = i < 59 ? $"step-{i + 1:00}" : null, EasesTo = i < 59 ? $"step-{i + 1:00}" : null });
        Assert.Empty(await Task.Run(() => world.Problems(new WorldWeather { Name = "First", Elsewhere = "step-00" })));
    }

    /// <summary>Which weather is the clear sky is the continent's to say, not the code's: the end of all easing, which a climate needn't list.</summary>
    [Fact]
    public void TheClearSkyIsTheContinents()
    {
        Assert.Equal(["no weather \"nothing\" (world/weather/nothing) (at $.clear)"], Problems(Game.Continent! with { Clear = "nothing" }));
        using var world = new TestWorld();
        var gale = Game.Weather["gale"] with { EasesTo = "bright" };
        world.Write(WorldNames.WeatherFolder + "/bright", new WorldWeather { Name = "Bright" });
        world.Write(WorldNames.WeatherFolder + "/gale", gale);
        var climate = new WorldClimate { Fronts = new Dictionary<string, double> { ["gale"] = 3 } };
        Assert.Equal(["\"gale\" eases into \"bright\", which the climate doesn't have: list \"bright\" too (0 if none are born here) (at $.fronts[\"gale\"])"], world.Problems(climate));
        Assert.Equal("clear", WorldTables.Load(world.Data).EasesInto("bright"));
        world.Write(WorldNames.Continent, Game.Continent! with { Clear = "bright" });
        Assert.Empty(world.Problems(climate));
        var tables = WorldTables.Load(world.Data);
        Assert.Equal(("bright", "bright", null, null), (tables.EasesInto("gale"), tables.EasesInto("clear"), tables.EasesInto("bright"), tables.EasesInto("drizzle")));
        // The clear sky can't ease into another: that one would come back to it.
        world.Write(WorldNames.WeatherFolder + "/bright", new WorldWeather { Name = "Bright", EasesTo = "gale" });
        world.Write(WorldNames.WeatherFolder + "/gale", Game.Weather["gale"]);
        Assert.Equal(["it never ends: gale, then bright, then gale again (at $.easesTo)"], world.Problems(new WorldWeather { Name = "Bright", EasesTo = "gale" }));
    }

    /// <summary>What stays open for the weather's rules (GM4 step A3): a front that stands still, a spell of days, a spell or standing weather no front brings.</summary>
    [Fact]
    public void WhatTheRulesNeedOpenIsOpen()
    {
        Assert.Empty(Problems(Game.Weather["heavy-ash"] with { Front = new() { RadiusLow = 20, RadiusHigh = 30, SpeedLow = 0, SpeedHigh = 0, LifeLow = 10, LifeHigh = 72 } }));
        Assert.Empty(Problems(new WorldClimate
        {
            Fronts = new Dictionary<string, double> { ["overcast"] = 3 }, Standing = new() { Shares = new Dictionary<string, double> { ["marsh-miasma"] = 1 } },
            Spells = [new() { Weather = "drought", Per30Days = 1, Lasts = new() { Least = 72, Usual = 100, Most = 240 } }],
        }));
    }

    [Fact]
    public void AWeathersNumbersAreInOrder()
    {
        var fog = Game.Weather["fog"] with { Front = null, Lasts = null };
        Assert.Equal(["the heights go from the lowest up: this one isn't above the one before it (at $.heights[1].above)"],
            Problems(fog with { Heights = [new() { Above = 0.5, Becomes = "snowfall" }, new() { Above = 0.5, Becomes = "blizzard" }] }));
        Assert.Equal(["no weather \"slush\" (world/weather/slush) (at $.heights[0].becomes)"], Problems(fog with { Heights = [new() { Above = 0.5, Becomes = "slush" }] }));
        var front = new WorldFront { RadiusLow = 40, RadiusHigh = 80, SpeedLow = 5, SpeedHigh = 9, LifeLow = 10, LifeHigh = 30 };
        Assert.Empty(Problems(fog with { Front = front }));
        Assert.Equal(["the most radius is below the least (at $.front.radiusHigh)"], Problems(fog with { Front = front with { RadiusHigh = 39 } }));
        Assert.Equal(["the most speed is below the least (at $.front.speedHigh)"], Problems(fog with { Front = front with { SpeedHigh = 4 } }));
        Assert.Equal(["the most life is below the least (at $.front.lifeHigh)"], Problems(fog with { Front = front with { LifeHigh = 9 } }));
        Assert.Equal(["must be above 0 and at most 10 (it is 0) (at $.roadSpeed)"], Problems(fog with { RoadSpeed = 0 }));
        Assert.Equal(["must be above 0 and at most 10 (it is 11) (at $.offRoadSpeed)"], Problems(fog with { OffRoadSpeed = 11 }));
    }

    /// <summary>How long a weather stays, and a front told by that or by its own speed and life: one of the two and whole.</summary>
    [Fact]
    public void AFrontIsToldByItsWeathersLengthOrByItsSpeedAndLife()
    {
        var fog = Game.Weather["fog"] with { Front = null, Lasts = null };
        WorldFront size = new() { RadiusLow = 40, RadiusHigh = 80 }, own = size with { SpeedLow = 5, SpeedHigh = 9, LifeLow = 10, LifeHigh = 30 };
        Assert.Empty(Problems(fog with { Front = own }));
        Assert.Empty(Problems(fog with { Front = size with { SpeedHigh = 40 }, Lasts = Hours }));
        // A length alone, for a weather that is no front itself.
        Assert.Empty(Problems(fog with { Lasts = Hours }));
        const string neither = "neither how long the weather lasts nor the front's speed and life is set: set the weather's \"lasts\", or the front's least and greatest speed and its shortest and longest life (at $.front)";
        Assert.Equal([neither], Problems(fog with { Front = size }));
        Assert.Equal([neither], Problems(fog with { Front = size with { SpeedHigh = 40 } }));
        static string Missing(string what, string field) => $"the front has no {what}: without the weather's \"lasts\" it needs its speed and its life whole (at $.front.{field})";
        Assert.Equal([Missing("least speed", "speedLow")], Problems(fog with { Front = own with { SpeedLow = null } }));
        Assert.Equal([Missing("greatest speed", "speedHigh")], Problems(fog with { Front = own with { SpeedHigh = null } }));
        Assert.Equal([Missing("shortest life", "lifeLow")], Problems(fog with { Front = own with { LifeLow = null } }));
        Assert.Equal([Missing("least speed", "speedLow"), Missing("longest life", "lifeHigh")], Problems(fog with { Front = own with { SpeedLow = null, LifeHigh = null } }));
        static string Both(string what, string field) => $"the weather says how long it lasts, which decides the front's speed and life: leave the {what} out, or the weather's \"lasts\" (at $.front.{field})";
        Assert.Equal([Both("least speed", "speedLow"), Both("shortest life", "lifeLow"), Both("longest life", "lifeHigh")], Problems(fog with { Front = own, Lasts = Hours }));
        const string fastest = "the weather says how long it lasts, so the front needs the fastest it may go, above 0 (at $.front.speedHigh)";
        Assert.Equal([fastest], Problems(fog with { Front = size, Lasts = Hours }));
        Assert.Equal([fastest], Problems(fog with { Front = size with { SpeedHigh = 0 }, Lasts = Hours }));

        Assert.Empty(Problems(fog with { Lasts = new() { Least = 2, Usual = 2, Most = 2 } }));
        Assert.Equal(["the usual time is below the shortest (at $.lasts.usual)"], Problems(fog with { Lasts = Hours with { Usual = 0.5 } }));
        Assert.Equal(["the longest time is below the usual one (at $.lasts.most)"], Problems(fog with { Lasts = Hours with { Most = 2 } }));
        Assert.Equal(["must be above 0 (it is 0) (at $.lasts.least)"], Problems(fog with { Lasts = Hours with { Least = 0 } }));
    }

    /// <summary>A spell says how long it lasts, unless it never ends.</summary>
    [Fact]
    public void ASpellEndsOrIsAlwaysThere()
    {
        string[] Of(WorldSpell spell) => Problems(new WorldClimate { Spells = [spell] });
        var fog = new WorldSpell { Weather = "fog", Per30Days = 4 };
        Assert.Empty(Of(fog with { Lasts = Hours }));
        Assert.Empty(Of(fog with { Always = true }));
        Assert.Equal(["how long it lasts isn't set: set it, or that it is always there (at $.spells[0].lasts)"], Of(fog));
        Assert.Equal(["the longest time is below the usual one (at $.spells[0].lasts.most)"], Of(fog with { Lasts = Hours with { Most = 2 } }));
    }

    // ---------------- The seasons ----------------

    [Fact]
    public void ASeasonHasANameAndADay()
    {
        var spring = Game.Seasons["spring"];
        Assert.Equal(["the name is empty (at $.name)"], Problems(spring with { Name = " " }));
        Assert.Empty(Problems(spring with { Days = 1, SnowLine = -1 }));
        Assert.Empty(Problems(spring with { SnowLine = 1 }));
        Assert.Equal(["must be -1 or more and at most 1 (it is -1.01) (at $.snowLine)"], Problems(spring with { SnowLine = -1.01 }));
        Assert.Equal(["must be -1 or more and at most 1 (it is 1.01) (at $.snowLine)"], Problems(spring with { SnowLine = 1.01 }));
        Assert.Equal(["must be 1 or more (it is 0) (at $.days)"], Problems(spring with { Days = 0 }));
        Assert.Equal(30, new WorldSeason { Name = "Every" }.Days);
    }

    /// <summary>The year is the seasons in their order, whatever their names (the same number by the file's name).</summary>
    [Fact]
    public void TheYearsSeasonsAreInTheirOrder()
    {
        using var world = new TestWorld();
        world.Write(WorldNames.SeasonsFolder + "/rains", new WorldSeason { Name = "The Rains", Order = 20, Days = 12 });
        world.Write(WorldNames.SeasonsFolder + "/a-thaw", new WorldSeason { Name = "Thaw", Order = 45 });
        world.Write(WorldNames.SeasonsFolder + "/odd", Game.Climates["stormwake-hills"]);
        Assert.Equal(["spring", "rains", "summer", "autumn", "winter", "a-thaw"], WorldTables.Read(world.Data).Seasons.Keys);
        Assert.Contains("world/seasons/odd", Assert.Throws<DataFileException>(() => WorldTables.Load(world.Data).Seasons).Message, StringComparison.Ordinal);
    }

    /// <summary>What a climate says of a season is of one there is, and its fronts are the climate's own: those it has all year, 0 in a season or not.</summary>
    [Fact]
    public void AClimatesSeasonsAreTheWorldsAndTheirFrontsItsOwn()
    {
        static WorldClimate Of(string season, params (string Weather, double Fronts)[] own) => new()
        {
            Fronts = new Dictionary<string, double> { ["light-rain"] = 4, ["overcast"] = 9 },
            Seasons = new Dictionary<string, WorldClimateSeason> { [season] = new() { Fronts = own.ToDictionary(o => o.Weather, o => o.Fronts) } },
        };
        Assert.Empty(Problems(Of("winter", ("light-rain", 0), ("overcast", 20))));
        Assert.Empty(Problems(Of("winter")));
        Assert.Equal(["no season \"monsoon\" (world/seasons/monsoon) (at $.seasons[\"monsoon\"])"], Problems(Of("monsoon", ("light-rain", 9))));
        Assert.Equal(["\"snowfall\" isn't among the climate's own fronts: list it there too (0 if none are born here in the other seasons) (at $.seasons[\"winter\"].fronts[\"snowfall\"])"], Problems(Of("winter", ("snowfall", 5))));
        Assert.Equal(["must be 0 or more (it is -1) (at $.seasons[\"winter\"].fronts[\"overcast\"])"], Problems(Of("winter", ("overcast", -1))));
        Assert.Contains("no weather \"slush\" (world/weather/slush) (at $.seasons[\"winter\"].fronts[\"slush\"])", Problems(Of("winter", ("slush", 1))));
        // A step a weather eases through is there all year when the climate's own fronts have it, 0 in the season or not.
        Assert.Empty(Problems(new WorldClimate
        {
            Fronts = new Dictionary<string, double> { ["heavy-rain"] = 0, ["light-rain"] = 0, ["overcast"] = 0 },
            Seasons = new Dictionary<string, WorldClimateSeason> { ["summer"] = new() { Fronts = new Dictionary<string, double> { ["heavy-rain"] = 6, ["light-rain"] = 0 } } },
        }));

        WorldSpell Fog(string season, double times) => new() { Weather = "fog", Lasts = Hours, Seasons = new Dictionary<string, double> { [season] = times } };
        Assert.Empty(Problems(new WorldClimate { Spells = [Fog("autumn", 0)] }));
        Assert.Equal(["no season \"fall\" (world/seasons/fall) (at $.spells[0].seasons[\"fall\"])"], Problems(new WorldClimate { Spells = [Fog("fall", 8)] }));
        Assert.Equal(["must be 0 or more (it is -2) (at $.spells[0].seasons[\"autumn\"])"], Problems(new WorldClimate { Spells = [Fog("autumn", -2)] }));
    }

    /// <summary>Fronts of a source are born at one of its places, in some hours of the day or in all, in a season more or fewer: a coast's fog from the evening to the morning.</summary>
    [Fact]
    public void ASourceHasPlacesAndHours()
    {
        string[] Of(WorldWeatherSource source) => Problems(new WorldClimate { Sources = [source] });
        var coast = new WorldWeatherSource
        {
            Weather = "fog", Places = [new() { At = new(1500, 200), Wind = new() { From = 90, Spread = 20 } }, new() { At = new(1700, 800) }], Per30Days = 6,
            Seasons = new Dictionary<string, double> { ["autumn"] = 12, ["summer"] = 0 }, From = 20, Until = 6,
        };
        Assert.Empty(Of(coast));
        Assert.Empty(Of(coast with { From = null, Until = null }));
        Assert.Empty(Of(coast with { From = 4, Until = 10 }));
        Assert.Equal(["there is no place: fronts need at least one to be born at (at $.sources[0].places)"], Of(coast with { Places = [] }));
        Assert.Equal(["only one of the two hours is set: set both, or neither for any time of the day (at $.sources[0].from)"], Of(coast with { From = null }));
        Assert.Equal(["only one of the two hours is set: set both, or neither for any time of the day (at $.sources[0].until)"], Of(coast with { Until = null }));
        const string same = "the two are the same hour of the day: set neither for any time (at $.sources[0].until)";
        Assert.Equal([same], Of(coast with { Until = 20 }));
        Assert.Equal([same], Of(coast with { From = 24, Until = 0 }));
        Assert.Equal(["must be 0 or more and at most 24 (it is 25) (at $.sources[0].until)"], Of(coast with { Until = 25 }));
        Assert.Equal(["no season \"fall\" (world/seasons/fall) (at $.sources[0].seasons[\"fall\"])"], Of(coast with { Seasons = new Dictionary<string, double> { ["fall"] = 1 } }));
        Assert.Equal(["must be 0 or more (it is -1) (at $.sources[0].seasons[\"winter\"])"], Of(coast with { Seasons = new Dictionary<string, double> { ["winter"] = -1 } }));
    }

    [Fact]
    public void AClimateHasTheStepsAWeatherEasesThrough()
    {
        static WorldClimate Of(params string[] sky) => new() { Fronts = sky.ToDictionary(s => s, _ => 1.0) };
        Assert.Equal(["\"heavy-rain\" eases into \"light-rain\", which the climate doesn't have: list \"light-rain\" too (0 if none are born here) (at $.fronts[\"heavy-rain\"])"], Problems(Of("heavy-rain", "overcast")));
        Assert.Empty(Problems(Of("heavy-rain", "light-rain", "overcast", "fog")));
        Assert.Equal(["no weather \"drizzle\" (world/weather/drizzle) (at $.fronts[\"drizzle\"])"], Problems(Of("drizzle")));
        Assert.Equal(["must be 0 or more (it is -1) (at $.fronts[\"fog\"])"], Problems(new WorldClimate { Fronts = new Dictionary<string, double> { ["fog"] = -1 } }));
        Assert.Equal(["must be 0 or more and at most 1 (it is 2) (at $.lettingIn[\"fog\"])"], Problems(new WorldClimate { LettingIn = new Dictionary<string, double> { ["fog"] = 2 } }));
        Assert.Equal(["no weather \"drizzle\" (world/weather/drizzle) (at $.lettingIn[\"drizzle\"])"], Problems(new WorldClimate { LettingIn = new Dictionary<string, double> { ["drizzle"] = 1 } }));
        Assert.Equal(["no weather \"drizzle\" (world/weather/drizzle) (at $.standing.shares[\"drizzle\"])"], Problems(new WorldClimate { Standing = new() { Shares = new Dictionary<string, double> { ["drizzle"] = 1 } } }));
        Assert.Equal(["no weather \"drizzle\" (world/weather/drizzle) (at $.sources[0].weather)"], Problems(new WorldClimate { Sources = [new() { Weather = "drizzle", Places = [new() { At = new(1, 1) }] }] }));
    }

    [Fact]
    public void AClimatesRuleIsOneWeathersSteps()
    {
        var rule = Game.Climates["stormwake-hills"].Rule!;
        Assert.Equal(["\"light-rain\" never eases into \"thunderstorm\": the least and the most have to be steps of one weather (at $.rule.atLeast)"],
            Problems(new WorldClimate { Rule = rule with { AtLeast = "thunderstorm", AtMost = "light-rain" } }));
        Assert.Equal(["\"thunderstorm\" never eases into \"fog\": the least and the most have to be steps of one weather (at $.rule.atLeast)"], Problems(new WorldClimate { Rule = rule with { AtLeast = "fog" } }));
        Assert.Empty(Problems(new WorldClimate { Rule = rule with { AtLeast = "thunderstorm" } }));
    }

    // ---------------- The ground's looks ----------------

    [Fact]
    public void AGroundsColoursAreColoursWithANameEach()
    {
        WorldRegion With(params WorldTone[] tones) => Alder with { Ground = new() { Tones = tones } };
        Assert.Empty(Region(With(new() { Name = "grass", Colour = "#7a9a52" }, new() { Name = "road", Colour = "#c8b48a" })));
        Assert.Equal(["the region has another colour \"grass\" (at $.ground.tones[1].name)"], Region(With(new() { Name = "grass", Colour = "#7a9a52" }, new() { Name = "grass", Colour = "#c8b48a" })));
        Assert.Equal(["\"green\" isn't a colour (#rrggbb) (at $.ground.tones[0].colour)"], Region(With(new WorldTone { Name = "grass", Colour = "green" })));
        Assert.Equal(["the colour's name is empty (at $.ground.tones[0].name)"], Region(With(new WorldTone { Name = "", Colour = "#7a9a52" })));
        Assert.Equal(["\"mist\" isn't a colour (#rrggbb) (at $.banks[0].colour)"], Region(Alder with { Banks = [new() { At = new(1, 1), Radius = 5, Colour = "mist" }] }));
    }

    [Fact]
    public void APatternUsesTheRegionsColours()
    {
        WorldRegion With(params WorldPattern[] patterns) => Alder with { Ground = new() { Tones = [new() { Name = "crops.1", Colour = "#c4b06a" }], Patterns = patterns } };
        Assert.Empty(Region(With(new() { Kind = "crops", Tones = ["crops.1"] }, new() { Kind = "cracks" })));
        Assert.Equal(["the region has no colour \"crops.2\" (at $.ground.patterns[1].tones[1])"], Region(With(new() { Kind = "cracks" }, new() { Kind = "crops", Tones = ["crops.1", "crops.2"] })));
    }

    [Fact]
    public void WhatIsStrewnLiesOnCoversThatAre()
    {
        Assert.Empty(Region(Alder with { Scatter = [new() { Feature = "bones", Density = new Dictionary<string, double> { ["grass"] = 1, ["mesa"] = 0 } }] }));
        Assert.Equal(["no ground cover \"meadow\" (world/covers/meadow) (at $.scatter[0].density[\"meadow\"])"], Region(Alder with { Scatter = [new() { Feature = "bones", Density = new Dictionary<string, double> { ["meadow"] = 0.5 } }] }));
        Assert.Equal(["must be 0 or more and at most 1 (it is 1.5) (at $.scatter[0].density[\"grass\"])"], Region(Alder with { Scatter = [new() { Feature = "bones", Density = new Dictionary<string, double> { ["grass"] = 1.5 } }] }));
    }

    [Fact]
    public void ACoverHasANameAndNamedPatterns()
    {
        Assert.Empty(Problems(Game.Covers["lava"]));
        Assert.Equal(["the name is empty (at $.name)"], Problems(Game.Covers["lava"] with { Name = " " }));
        Assert.Equal(["\"Lava Crust\" isn't a pattern's kind (small letters a–z, digits and '-') (at $.patterns[1])"], Problems(Game.Covers["lava"] with { Patterns = ["cracks", "Lava Crust"] }));
        Assert.Equal(["must be 0 or more and at most 1 (it is 2) (at $.glow)"], Problems(Game.Covers["lava"] with { Glow = 2 }));
    }

    // ---------------- A region's guide ----------------

    /// <summary>A guide says what is meant, so nothing on the ground is held against it; its ids, its words and the region it is about are.</summary>
    [Fact]
    public void AGuideNamesARegionAndHasWords()
    {
        var guide = Game.Guides["hollow-tors"];
        Assert.Empty(Problems(guide));
        Assert.Empty(Problems(new WorldGuide { Region = "alder-vale" }));
        Assert.Equal(["no region \"nowhere\" (world/regions/nowhere) (at $.region)"], Problems(guide with { Region = "nowhere" }));
        Assert.Equal(["\"Skywell\" isn't a settlement's id (small letters a–z, digits and '-') (at $.settlements)", "\"skywell\" has no words (at $.settlements)"],
            Problems(guide with { Settlements = new Dictionary<string, string> { ["Skywell"] = "A town.", ["skywell"] = " " } }));
        Assert.Equal(["\"sea caves\" isn't a zone's id (small letters a–z, digits and '-') (at $.ground)", "\"sea-caves\" has no words (at $.ground)"],
            Problems(guide with { Ground = new Dictionary<string, string> { ["sea caves"] = "Caves.", ["sea-caves"] = "" } }));
        Assert.Equal(["the path has no pieces: it needs at least one (at $.openWays[0].pieces)"], Problems(guide with { OpenWays = [new() { Start = new(1, 1), Pieces = [] }] }));
        var head = guide.FreePlaces[0];
        Assert.Equal(["\"Featherfall Head\" isn't a free place's id (small letters a–z, digits and '-') (at $.freePlaces[0].id)"], Problems(guide with { FreePlaces = [head with { Id = "Featherfall Head" }] }));
        Assert.Equal(["the name is empty (at $.freePlaces[0].name)"], Problems(guide with { FreePlaces = [head with { Name = "" }] }));
        Assert.Equal(["must be above 0 (it is 0) (at $.freePlaces[0].radius)"], Problems(guide with { FreePlaces = [head with { Radius = 0 }] }));
        Assert.Equal(["must be 0 or more (it is -1) (at $.freePlaces[0].clearOfRoads)"], Problems(guide with { FreePlaces = [head with { ClearOfRoads = -1 }] }));
        Assert.Equal(["must be 0 or more (it is -1) (at $.freePlaces[0].clearOfPlaces)"], Problems(guide with { FreePlaces = [head with { ClearOfPlaces = -1 }] }));
    }

    // ---------------- The frozen layouts' fixtures ----------------

    /// <summary>A region with every field set, each shape, piece and part in it at least once.</summary>
    static WorldRegion Full => new()
    {
        Name = "Every Field", Order = 7, Uncharted = false, Origin = new(-120.5, 64), Width = 1200, Height = 900, Title = "All of it", TitleEmphasis = "of", Description = "Every field of a region.",
        Levels = new(3, 9), Start = new(100, 200), Retreat = "alder-vale", Speed = 4, NearTown = 90, RoadReach = 13, RiverReach = 25, CarriageBarred = "No carriage comes here.",
        Climb = new() { South = 0.25, North = 0.75 }, WaterName = "Mere", WaterRefusal = "Too deep.",
        Lakes = [new() { At = new(600, 400), Rx = 100, Ry = 80, Islands = [new() { At = new(600, 400), Rx = 20, Ry = 10 }] }],
        Places =
        [
            new() { Id = "keep", Name = "Keep", Kind = WorldNames.CastleCity, At = new(300, 300), Radius = 40, Model = "keep",
                Access = new() { Class = "vampire", Zone = "citadel", Name = "Citadel", Levels = new(8, 9), Note = "Hostile" }, Boat = new() { Region = "cinder-isle", Place = "emberhaven", Minutes = 90 } },
        ],
        Sites = [new() { Id = "chapel", Name = "Chapel", Kind = "church", At = new(600, 400), Radius = 38, Model = "chapel" }],
        Roads =
        [
            new()
            {
                Name = "Old Road", Start = new(0, 0), Bridge = 12,
                Pieces =
                [
                    new WorldPathPiece.Line { To = new(10, 0), Steps = 3 }, new WorldPathPiece.Quadratic { Control = new(20, 5), To = new(30, 0), Steps = 4 },
                    new WorldPathPiece.Cubic { First = new(35, 0), Second = new(40, 5), To = new(45, 5), Steps = 5 }, new WorldPathPiece.Through { Points = [new(50, 5), new(300, 300)] },
                ],
            },
        ],
        Rivers = [new() { Name = "Rill", Start = new(0, 500), Pieces = [new WorldPathPiece.Line { To = new(1200, 500) }] }],
        Zones =
        [
            new() { Id = "wood", Name = "Wood", Shapes = [new WorldShape.Ellipse { At = new(5, 6), Rx = 7, Ry = 8, PlaceName = "Copse" }, new WorldShape.Box { Left = 1, Top = 2, Right = 3, Bottom = 4, PlaceName = "Corner" }, new WorldShape.River { PlaceName = "Ford" }], Speed = 3, Land = "forest" },
            new() { Id = "field", Name = "Field", Carriage = true, Levels = new(3, 5), NearTown = new() { Levels = new(1, 2) }, PlaceName = "Green field" },
        ],
        NameAt = new(610, 440), Lettering = [new() { Text = "RILL", At = new(500, 500), Angle = 12, Water = true }], Theme = "alder-vale", BattleTheme = "combat@alder-vale", Climate = "alder-vale",
        Land = "continent", Terrain = "every-field",
        Ground = new()
        {
            Tones = [new() { Name = "grass", Colour = "#7a9a52" }], Patterns = [new() { Kind = "crops", Tones = ["grass"], Numbers = new Dictionary<string, double> { ["size"] = 11 } }],
            Relief = 1.2, ContourStep = 150, ContourMajor = 4, RoadWidth = 3, RiverWidth = 8,
        },
        Scatter =
        [
            new()
            {
                Feature = "stone-wall", Density = new Dictionary<string, double> { ["forest"] = 0.5 }, Spacing = 9, Smallest = 0.8, Largest = 1.3, FromRoads = 14, FromPlaces = 40, FromWater = 3, FromEdge = 2.5, WithinEdge = 8, Bare = 0.25,
                Zones = ["wood"], Pieces = 3, Strays = 16, Ragged = 5, WithinWater = 6, Round = ["banner"], WithinRound = 40,
            },
        ],
        Features = [new() { Feature = "pier", At = new(700, 200), Size = 1.1, Turn = 45, Pieces = 4 }], Banks = [new() { At = new(200, 700), Radius = 160, Colour = "#969fa0", Strength = 0.18 }],
    };

    /// <summary>A weather with every field of version 1 set.</summary>
    static WorldWeather Weather => new()
    {
        Name = "Every Field", Order = 7, Rank = 3, EasesTo = "overcast", Elsewhere = "snowfall", Front = new() { RadiusLow = 40, RadiusHigh = 90, SpeedLow = 8, SpeedHigh = 16, LifeLow = 24, LifeHigh = 60 }, Lasts = new() { Least = 0.5, Usual = 1, Most = 3 },
        RoadSpeed = 0.95, OffRoadSpeed = 0.8, Heights = [new() { Above = 0.6, Becomes = "snowfall" }], Look = "rain", Sound = "rain",
    };

    static WorldWeather InBattle => Weather with { InBattle = new() { SpellDamage = new Dictionary<string, double> { ["ice"] = 25, ["fire"] = -15.5 }, EverySpellDamage = 5, Effects = [new StatPercent { Target = "speed", Amount = -10 }] } };

    /// <summary>A weather from before GM5-202 (a mod's file or pack) keeps everything and changes nothing in a battle.</summary>
    [Fact]
    public void AWeatherOfVersion1KeepsEverythingAndChangesNothingInABattle()
    {
        foreach (var form in new[] { ".rec", ".json" })
        {
            Assert.Contains(("world.weather", 1), LibraryRecords.Table("world.weather", "every-field", form));
            var read = (WorldWeather)LibraryRecords.Load("world.weather", "every-field", form);
            Assert.Null(read.InBattle);
            Assert.Equal(RecordSerializer.ToJson(Weather), RecordSerializer.ToJson(read));
            Assert.Contains(("world.weather", 2), LibraryRecords.Table("world.weather", "every-field-in-battle", form));
            Assert.Equal(RecordSerializer.ToJson(InBattle), RecordSerializer.ToJson((WorldWeather)LibraryRecords.Load("world.weather", "every-field-in-battle", form)));
        }
        // What it left out is as it was.
        var least = (WorldWeather)RecordSerializer.FromJson(typeof(WorldWeather), """{ "$types": { "world.weather": 1 }, "name": "Least" }"""u8.ToArray());
        Assert.Equal(RecordSerializer.ToJson(new WorldWeather { Name = "Least" }), RecordSerializer.ToJson(least));
    }

    /// <summary>A fixture of each kind with everything set (Docs/Assets.md, "Guarding layouts"): the layouts are frozen from GM4 step A5 on.</summary>
    [Fact]
    public void EachKindHasAFixtureWithEveryFieldSet()
    {
        LibraryRecords.Ensure("every-field-strewn", Full); // ("every-field" has step A5's scatter and features, version 1 of each)
        LibraryRecords.Ensure("every-field", new WorldLink
        {
            Order = 7, From = new() { Region = "alder-vale", Id = "east-road", Name = "East Road", At = new(1580, 500), Arrival = new(1532, 500) }, To = new() { Region = "sunward-coast", Id = "west-road", Name = "West Road", At = new(20, 500) },
        });
        LibraryRecords.Ensure("every-field", new WorldLand { X0 = -32, Y0 = 16, Step = 16, Columns = 3, Rows = 2, Unit = 2, Cells = [0, 100, 127, 128, 200, 254] });
        LibraryRecords.Ensure("every-field", Game.Continent! with { Wind = new() { From = 270, Spread = 40 } });
        LibraryRecords.Ensure("every-field", Weather); // (version 1)
        // GM5 step A7's: what it does in a battle (world.weather 2).
        LibraryRecords.Ensure("every-field-in-battle", InBattle);
        LibraryRecords.Ensure("every-field", new WorldCover { Name = "Every Field", Patterns = ["cracks", "ripples"], Glow = 0.5, Water = true });
        // (A few samples only: the layout is held here, not a tile's checks.)
        LibraryRecords.Ensure("every-field", new WorldTile { Grounds = [new() { Region = "alder-vale", Cover = "grass", Tone = "grass.1" }, new() { Region = "gloamfen-marsh" }], Lowest = -12, Heights = [0, 1, 2, 250, 0, 0, 1, 255], Cells = [0, 0, 1, 1], Shore = [32, 0, 255, 3], Second = [0, 1, 1, 1], Share = [255, 200, 56, 0], Third = [0, 1, 2, 2], ThirdShare = [0, 9, 1, 0] });
        LibraryRecords.Ensure("every-field", new WorldTiling { HeightBlend = 300, Shore = 40, Bank = 30, Fall = 25, RiverDepth = 8, UnderWater = 12, BareHeight = 60, DryRound = 50, DryRoad = 6 });
        LibraryRecords.Ensure("every-field", new WorldGuide
        {
            Region = "alder-vale", Settlements = new Dictionary<string, string> { ["alderkeep"] = "Every field in words.", ["millhaven"] = "And a second." }, Ground = new Dictionary<string, string> { ["farmland"] = "Its ground." },
            OpenWays = [new() { Start = new(1, 2), Pieces = [new WorldPathPiece.Line { To = new(3, 4), Steps = 1 }] }],
            FreePlaces = [new() { Id = "head", Name = "Head", At = new(-5, 6.5), Radius = 60, ClearOfRoads = 300, ClearOfPlaces = 400 }],
        });
        LibraryRecords.Ensure("every-field", new WorldSeason { Name = "Every Field", Order = 7, Days = 12, SnowLine = -0.25 });
        LibraryRecords.Ensure("every-field", new WorldClimate
        {
            Fronts = new Dictionary<string, double> { ["light-rain"] = 4, ["overcast"] = 9 }, Seasons = new Dictionary<string, WorldClimateSeason> { ["winter"] = new() { Fronts = new Dictionary<string, double> { ["overcast"] = 12, ["light-rain"] = 0 } } },
            LettingIn = new Dictionary<string, double> { ["snowfall"] = 0.2 },
            Standing = new() { Shares = new Dictionary<string, double> { ["light-rain"] = 2, ["heavy-rain"] = 1 }, Hours = 6 }, Rule = new() { AtLeast = "light-rain", AtMost = "thunderstorm", NightSteps = 1, NightFrom = 19, NightUntil = 4 },
            Spells = [new() { Weather = "fog", Per30Days = 8, Seasons = new Dictionary<string, double> { ["autumn"] = 14, ["summer"] = 0 }, Always = true, From = 4, Lasts = new() { Least = 2, Usual = 3, Most = 5 }, Zones = ["river"], ClearSkyOnly = true, SameEverywhere = true }],
            Sources =
            [
                new()
                {
                    Weather = "fog", Places = [new() { At = new(1030, 455), Wind = new() { From = 100, Spread = 5 } }, new() { At = new(1100, 700) }], Per30Days = 5, Seasons = new Dictionary<string, double> { ["winter"] = 9 }, From = 20, Until = 6,
                    Wind = new() { From = 200 },
                },
            ],
            Wind = new() { From = 250, Spread = 15 },
        });
        // GM4 step C7's: the map's looks and models, a model for each kind of opening.
        LibraryRecords.Ensure("every-field", new WorldLook
        {
            Name = "Every Field", Regions = ["alder-vale", "duskpine-forest"], Seasons = ["winter"], Like = "lowlands", Follows = ["winter", "spring"],
            Tones = new Dictionary<string, WorldLookTone> { ["roof1"] = new() { Lit = "#ab4636", Shadow = "#6f2a33" }, ["lamp"] = new() { Lit = "#ffe9a0", Shadow = "#ffc860", Glow = "#ffb84a", Strength = 1.5 } },
            Some = [new() { OneIn = 7, Models = ["tree-broad"], Tones = new Dictionary<string, WorldLookTone> { ["leaf1"] = new() { Lit = "#f6c3d0" } } }],
        });
        LibraryRecords.Ensure("every-field-round", new WorldModel
        {
            Name = "Every Field", Shapes = [new() { Levels = ["models/map/landmarks/sink-water-near", "models/map/landmarks/sink-water-far"] }, new() { Levels = ["models/map/landmarks/crater-old-near"] }],
            Opening = new WorldOpening.Round { Radius = 20.5, Squash = 0.875 }, Tile = new() { Across = 30, Down = 24 },
        });
        LibraryRecords.Ensure("every-field-chasm", new WorldModel
        {
            Name = "Every Field", Shapes = [new() { Levels = ["models/map/landmarks/rift-near"] }],
            Opening = new WorldOpening.Chasm { Points = [new() { At = new(-10, 1), North = 2, South = 1.5 }, new() { At = new(0, -1), North = 6, South = 5 }, new() { At = new(12, 0), North = 1, South = 0.5 }], Every = [1, 2] },
        });
        // GM4 step D4's: how a thing stands (world.model 2), a settlement's room, and where a region's things are.
        LibraryRecords.Ensure("every-field-standing", new WorldModel
        {
            Name = "Every Field", Shapes = [new() { Levels = ["models/map/landmarks/rift-near"] }],
            Stance = new() { Room = 3.5, TurnWest = 90, TurnEast = 15, Even = 8, Seasons = ["spring", "summer"], SeenFrom = 0.25, AllFrom = 0.9, Shadow = false, Lies = true, Tall = 4.5, Behind = 21.5, Before = 24, Covers = true },
        });
        LibraryRecords.Ensure("every-field", new WorldPlaced
        {
            From = "0123456789abcdef", Things = [new() { Thing = "tree-broad", Smallest = 0.7, Largest = 1.3 }, new() { Thing = "windmill", Smallest = 1.1, Largest = 1.1, Single = true }],
            Buckets = [255, 255, 255, 255, 2, 0, 0, 0, 1, 0, 0, 0], Places = [1, 2, 3, 0, 5, 6, 7, 8],
        });
        // Every field of the region's fixture differs from its default, so a field left out of a form shows.
        var defaults = new WorldRegion { Name = "", Origin = default, Start = default };
        Assert.All(typeof(WorldRegion).GetProperties().Where(p => p.Name is not ("EqualityContract" or nameof(WorldRegion.Uncharted))), p => Assert.NotEqual(p.GetValue(defaults), p.GetValue(Full)));
    }

    /// <summary>
    /// The layouts can grow without a new version of what holds them (Docs/Assets.md, "The world's records"): in the world's
    /// layouts no field's default is a record's own values, so what a later step decides goes into a type of its own.
    /// </summary>
    [Fact]
    public void NoWorldLayoutHoldsAnotherRecordsValues()
    {
        var world = LibraryRecords.Types.Where(t => t.Key.StartsWith("world.", StringComparison.Ordinal)).ToList();
        // The world's 59, the bake's three (step B5) the save's two (step B3), a region's guide with its free place (step C8), whose own fields begin as nothing too, and step D4's three.
        Assert.Equal(49 + 10 + 3 + 2 + 2 + 3, world.Count);
        Assert.All(world, t => Assert.DoesNotContain("= {\"", RecordSerializer.LayoutText(t.Value), StringComparison.Ordinal));
    }
}
