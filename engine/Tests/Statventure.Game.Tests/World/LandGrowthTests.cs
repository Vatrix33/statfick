using System.Text.Json;
using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// Land grown for a region outside the coast (GM4 step B5; Docs/Game/World.md, "How it works", "B5"): what was land stays to the byte, the new land joins a coast near it, a mod's own picture
/// makes the same land, and what needs its water keeps it: the boat's way, the harbours, the piers and the rivers' mouths, each named in the refusal.
/// </summary>
public class LandGrowthTests
{
    static WorldTables Game => WorldDataTests.Committed;
    static WorldLand Old => Game.Land["continent"];

    static WorldRegion Region(double x, double y) => new()
    {
        Name = "Trial Shelf", Order = 500, Origin = new(x, y), Start = new(800, 500), Zones = [new() { Id = "sands", Name = "Sands" }],
        Places = [new() { Id = "trialport", Name = "Trialport", At = new(400, 300) }],
    };

    static WorldTables With(double x, double y, Func<WorldRegion, WorldRegion>? change = null) => BakeWorld.Over((WorldNames.RegionPath("trial-shelf"), change?.Invoke(Region(x, y)) ?? Region(x, y)));

    // Beside the Verdant Reach's northern coast.
    static readonly Lazy<(WorldTables World, LandGrowth.Grown Grown)> NearValue = new(() => With(-4300, -1150) is var world ? (world, LandGrowth.For(world, "trial-shelf", 1)) : default);

    /// <summary>Whether one can walk between two places of the continent over a land's points.</summary>
    static bool Joined(WorldLand land, WorldPoint from, WorldPoint to)
    {
        (int, int) Point(WorldPoint p) => ((int)Math.Round((p.X - land.X0) / land.Step), (int)Math.Round((p.Y - land.Y0) / land.Step));
        var (seen, todo, end) = (new HashSet<(int, int)> { Point(from) }, new Queue<(int, int)>([Point(from)]), Point(to));
        while (todo.TryDequeue(out var at))
        {
            if (at == end)
                return true;
            foreach (var next in new[] { (at.Item1 - 1, at.Item2), (at.Item1 + 1, at.Item2), (at.Item1, at.Item2 - 1), (at.Item1, at.Item2 + 1) })
                if (next.Item1 >= 0 && next.Item2 >= 0 && next.Item1 < land.Columns && next.Item2 < land.Rows && land.At(next.Item1, next.Item2) > 0 && seen.Add(next))
                    todo.Enqueue(next);
        }
        return false;
    }

    [Fact]
    public void EveryPointThatWasLandStaysAsItIs()
    {
        var (world, grown) = NearValue.Value;
        Assert.Equal((Old.X0, Old.Y0, Old.Step, Old.Unit, Old.Columns, Old.Rows), (grown.Land.X0, grown.Land.Y0, grown.Land.Step, grown.Land.Unit, grown.Land.Columns, grown.Land.Rows));
        int raised = 0, land = 0;
        for (var i = 0; i < Old.Cells.Length; i++)
        {
            byte before = Old.Cells[i], now = grown.Land.Cells[i];
            if (before > WorldLand.Shore)
                Assert.Equal((i, before), (i, now));
            Assert.True(now >= before, $"point {i} sank from {before} to {now}");
            if (now == before)
                continue;
            raised++;
            land += now > WorldLand.Shore ? 1 : 0;
            // Only near the region, and within the part that is told.
            var (column, row) = (i % Old.Columns, i / Old.Columns);
            Assert.True(new Continent(world).Region("trial-shelf") is var region && region.Outside(Old.PlaceOf(column, row)) < 60 + 280 + 254);
            Assert.True(column > grown.Left && column < grown.Right && row > grown.Top && row < grown.Bottom);
            if (raised > 4000)
                break;
        }
        Assert.True(raised > 3000 && land > 500, $"{raised} raised, {land} new land");
        // The new land carries the region and goes over into the old: one can walk from it to where a hero starts.
        var trial = new Continent(world).Region("trial-shelf");
        Assert.All(new WorldPoint[] { new(800, 500), new(400, 300), new(200, 800), new(1400, 200) }, p => Assert.True(Value(grown.Land, trial.ToContinent(p)) > 100));
        Assert.True(Joined(grown.Land, trial.ToContinent(new(800, 500)), new(800, 1100)));
        Assert.False(Joined(Old, new(-2700, 480), new(800, 1100)));
    }

    static double Value(WorldLand land, WorldPoint at) => land.At((int)Math.Round((at.X - land.X0) / land.Step), (int)Math.Round((at.Y - land.Y0) / land.Step));

    /// <summary>The coast is the seed's: the same one gives the same bytes, another one another coast; it is the place on the continent that counts, not what was added before.</summary>
    [Fact]
    public void TheSameSeedGivesTheSameCoast()
    {
        var (world, grown) = NearValue.Value;
        Assert.Equal(grown.Land.Cells, LandGrowth.For(world, "trial-shelf", 1).Land.Cells);
        var other = LandGrowth.For(world, "trial-shelf", 2).Land.Cells;
        Assert.InRange(grown.Land.Cells.Zip(other).Count(c => c.First > WorldLand.Shore != c.Second > WorldLand.Shore), 300, 8000);
        // Another region first, far past the picture's north-western corner: the picture is wider now, and the coast the same.
        var two = BakeWorld.Over((WorldNames.RegionPath("trial-shelf"), Region(-4300, -1150)), (WorldNames.RegionPath("far-shelf"), Region(-11_000, -9_000)));
        var far = LandGrowth.For(two, "far-shelf", 7).Land;
        var both = LandGrowth.For(two.With("continent", far), "trial-shelf", 1).Land;
        Assert.True(both.Columns > Old.Columns && both.Rows > Old.Rows && both.X0 < Old.X0 && both.Y0 < Old.Y0);
        int right = (int)((Old.X0 - both.X0) / 16), down = (int)((Old.Y0 - both.Y0) / 16);
        for (var row = 0; row < Old.Rows; row += 3)
            Assert.True(both.Cells.AsSpan((row + down) * both.Columns + right, Old.Columns).SequenceEqual(grown.Land.Cells.AsSpan(row * Old.Columns, Old.Columns)), $"row {row}");
    }

    /// <summary>A region past the picture's edge widens it by whole steps: every old point lies where it lay, byte for byte, and the rules have the same land and water everywhere else.</summary>
    [Fact]
    public void ThePictureGrowsByWholeSteps()
    {
        var world = With(1000, 13_000);
        var grown = LandGrowth.For(world, "trial-shelf", 5).Land;
        Assert.Equal((Old.X0, Old.Y0, Old.Columns), (grown.X0, grown.Y0, grown.Columns));
        // As far as its sea slopes down: 594 units past the map, whose southern edge is at 14,400.
        Assert.Equal((int)Math.Ceiling((14_400 + 60 + 280 + 254 - Old.Y0) / 16) + 1, grown.Rows);
        Assert.True(grown.Cells.AsSpan(0, Old.Cells.Length).SequenceEqual(Old.Cells));
        Assert.All(Enumerable.Range(0, grown.Columns), c => Assert.Equal((c, 0), (c, grown.Cells[(grown.Rows - 1) * grown.Columns + c])));
        Continent before = new(world), after = new(world.With("continent", grown));
        var region = after.Region("trial-shelf");
        for (var y = -7000; y < 17_000; y += 170)
            for (var x = -8000; x < 13_000; x += 170)
                if (region.Outside(new(x, y)) > 594)
                    Assert.Equal((x, y, before.LandAt(new(x, y)) > 0), (x, y, after.LandAt(new(x, y)) > 0));
        Assert.True(after.LandAt(region.ToContinent(new(800, 500))) > 200);
    }

    /// <summary>A mod's picture of its own land, beside the continent's as it was, makes the land the grown picture has: at the points and between them.</summary>
    [Fact]
    public void AModsOwnPictureMakesTheSameLand()
    {
        var (world, grown) = NearValue.Value;
        var own = grown.Own();
        Assert.True(own.Columns < 260 && own.Rows < 200 && (own.X0 - Old.X0) % 16 == 0 && (own.Y0 - Old.Y0) % 16 == 0, $"{own.Columns} × {own.Rows}");
        var mod = BakeWorld.Over((WorldNames.RegionPath("trial-shelf"), Region(-4300, -1150) with { Land = "trial-shelf" }), ("world/land/trial-shelf", own));
        Continent beside = new(mod), whole = new(world.With("continent", grown.Land));
        var random = new System.Random(3);
        var land = 0;
        for (var i = 0; i < 20_000; i++)
        {
            WorldPoint at = i % 4 == 0 ? new(random.Next(-7000, 11_000), random.Next(-6000, 10_900)) : new(own.X0 - 200 + random.NextDouble() * (own.Columns * 16 + 400), own.Y0 - 200 + random.NextDouble() * (own.Rows * 16 + 400));
            // (Counted from another corner, so the last digits can differ.)
            Assert.True(Math.Abs(whole.LandAt(at) - beside.LandAt(at)) < 1e-9 && whole.LandAt(at) > 0 == beside.LandAt(at) > 0, $"{at}: {whole.LandAt(at)}, beside {beside.LandAt(at)}");
            land += whole.LandAt(at) > 0 ? 1 : 0;
        }
        Assert.InRange(land, 5000, 15_000);
        Assert.Empty(RecordChecks.Check(own));
    }

    // ---------------- What keeps its water ----------------

    static string Refusal(WorldTables world, string region = "trial-shelf") => Assert.Throws<InvalidOperationException>(() => LandGrowth.For(world, region, 1)).Message;

    /// <summary>Between Seabridge and Emberhaven the boat sails: land there is refused, with the way and the place named (and the harbour's pier, in the water since step D4); a good way off it isn't, though the water rises as far as the way.</summary>
    [Fact]
    public void ABoatsWayKeepsItsWater()
    {
        var refusal = Refusal(With(5500, 0));
        const string Place = @" at x \d+, y -?\d+ of the continent \(x -?\d+, y -?\d+ of (sunward-coast|cinder-isle)\)";
        Assert.Matches($"^the land for \"trial-shelf\" would cover water that is needed: the boat's way from Seabridge to Emberhaven,{Place}; the harbour of Emberhaven,{Place}; the boat's way from Emberhaven to Seabridge,{Place}; a pier in Cinder Isle,{Place}\\. Move the region, or try another seed$", refusal);
        var aside = LandGrowth.For(With(5500, 2400), "trial-shelf", 1);
        Assert.Empty(aside.LostShores);
    }

    [Fact]
    public void ARiversMouthAndAPierKeepTheirWater()
    {
        using var folder = new ScratchFolder();
        double Shelf(WorldPoint p) => 700 - Math.Max(Math.Abs(p.X - 1120) - 200, Math.Abs(p.Y - 560));
        WorldPath rill = new() { Name = "Rill", Start = new(400, 700), Pieces = [new WorldPathPiece.Line { To = new(400, -150) }] };
        WorldRegion north = new() { Name = "North", Order = 30, Origin = new(100, -720), Width = 500, Height = 400, Start = new(250, 200), Zones = [new() { Id = "sands", Name = "Sands" }] };
        BakeWorld.Small(folder, Shelf, west: r => r with { Rivers = [rill], Features = [new() { Feature = WorldNames.Pier, At = new(200, -80), Size = 3, Turn = 0 }] });
        BakeWorld.Write(folder, WorldNames.RegionPath("north"), north);
        var world = BakeWorld.Load([Packs.Mount.Folder(folder.Root)]);
        Assert.Matches(@"^the land for ""north"" would cover water that is needed: a pier in west, at x 2\d\d, y -1\d\d of the continent \(x \d\d\d, y -\d+ of west\); the mouth of Rill in west, at x 5\d\d, y -[12]\d\d of the continent \(x [34]\d\d, y -[12]\d\d of west\)\. Move the region, or try another seed$", Refusal(world, "north"));
        BakeWorld.Small(folder, Shelf);
        world = BakeWorld.Load([Packs.Mount.Folder(folder.Root)]);
        // Without them it grows, and its coast is the old one's no more where the two meet.
        var grown = LandGrowth.For(world, "north", 1);
        var lost = Assert.Single(grown.LostShores);
        Assert.Matches(@"^\d+ points of the shore near (west|north) are inland now: x -?\d+ to \d+, y -\d+ to -\d+ of the continent$", lost);
        // As many as the points of the old land's edge whose water is all land now.
        var old = world.Land["continent"];
        var (count, left, top) = (0, (int)((old.X0 - grown.Land.X0) / 16), (int)((old.Y0 - grown.Land.Y0) / 16));
        for (var row = 1; row < old.Rows - 1; row++)
            for (var column = 1; column < old.Columns - 1; column++)
                if (old.At(column, row) > 0 && new[] { (1, 0), (-1, 0), (0, 1), (0, -1) } is var round && round.Any(o => old.At(column + o.Item1, row + o.Item2) <= 0) && round.All(o => grown.Land.At(column + left + o.Item1, row + top + o.Item2) > 0))
                    count++;
        Assert.Equal(count, int.Parse(lost.Split(' ')[0]));
        Assert.True(count > 5);
    }

    [Fact]
    public void ARegionThatIsntThereOrLiesOnLandGrowsNothing()
    {
        Assert.StartsWith("there is no region \"nowhere\"", Assert.Throws<ArgumentException>(() => LandGrowth.For(Game, "nowhere", 1)).Message, StringComparison.Ordinal);
        using var folder = new ScratchFolder();
        var world = BakeWorld.Small(folder, _ => 200);
        Assert.Equal("the region \"west\" lies on land already: nothing would change", Refusal(world, "west"));
    }

    // ---------------- What is kept beside the picture ----------------

    /// <summary>The description says where the picture lies and which regions were added with which seeds; the land's importer reads it like any other.</summary>
    [Fact]
    public void TheDescriptionNamesWhatWasAdded()
    {
        var committed = File.ReadAllBytes(Path.Combine(OldWorldConverter.SourceFolder, WorldNames.LandFolder, "continent.land.json"));
        Assert.Empty(LandGrowth.Added(committed));
        Assert.Equal(committed, LandGrowth.Describe(Old, "continent.png", []));
        var described = LandGrowth.Describe(new() { X0 = -7216, Y0 = -6100, Step = 16, Unit = 2, Columns = 2, Rows = 2, Cells = new byte[4] }, "continent.png", [("trial-shelf", 1), ("far-shelf", 12)]);
        Assert.Equal([("trial-shelf", 1), ("far-shelf", 12)], LandGrowth.Added(described));
        using var document = JsonDocument.Parse(described);
        Assert.Equal(["x0", "y0", "step", "unit", "picture", "grown"], document.RootElement.EnumerateObject().Select(p => p.Name));
        var land = WorldLand.FromDescription(described, name => File.ReadAllBytes(Path.Combine(OldWorldConverter.SourceFolder, WorldNames.LandFolder, name)));
        Assert.Equal((-7216.0, Old.Columns), (land.X0, land.Columns));
    }

    // ---------------- Baked ----------------

    /// <summary>
    /// A region added to a small world and baked: where the old coast was, the ground goes over to the new without a step; and every tile
    /// farther off than its land and heights reach has the bytes it had.
    /// </summary>
    [Fact]
    public void AGrownWorldIsBakedWithoutAStepAndChangesOnlyNearby()
    {
        using var folder = new ScratchFolder();
        BakeWorld.Small(folder, p => Math.Min(p.X + 500, Math.Min(2600 - p.X, Math.Min(p.Y + 60, 2200 - p.Y))));
        BakeWorld.Write(folder, WorldNames.RegionPath("north"), new WorldRegion { Name = "North", Order = 30, Origin = new(-300, -860), Width = 600, Height = 600, Start = new(300, 300), Terrain = "north", Zones = [new() { Id = "sands", Name = "Sands" }] });
        var world = BakeWorld.Load([Packs.Mount.Folder(folder.Root)]);
        WorldTerrain ground = BakeWorld.Ground((x, y) => 150 + x / 20), north = BakeWorld.Ground((_, _) => 260);
        var before = BakeWorld.Bake(world.Without("north"), _ => ground);
        var after = BakeWorld.Bake(world.With("continent", LandGrowth.For(world, "north", 1).Land), name => name == "north" ? north : ground);
        Assert.True(after.Places.Count > before.Places.Count);
        var (same, changed) = (0, 0);
        foreach (var place in before.Places)
        {
            var alike = RecordSerializer.ToBinary(typeof(WorldTile), before.Tile(place).Tile).AsSpan().SequenceEqual(RecordSerializer.ToBinary(typeof(WorldTile), after.Tile(place).Tile));
            // (The heights of two regions blend 300 units to each side of a line that wanders by 480.)
            if (place.PointOf(0, 0).Y > 540 + 480 + 300)
                Assert.True(alike, place.Name);
            (same, changed) = (same + (alike ? 1 : 0), changed + (alike ? 0 : 1));
        }
        Assert.True(same >= 5 && changed >= 3, $"{same} the same, {changed} changed");
        // Down through the middle of where they meet, x 120.
        var tiles = new ContinentTiles(after.All().Select(b => KeyValuePair.Create(b.Place, b.Baked.Tile)));
        var heights = Enumerable.Range(-230, 430).Select(row => tiles.HeightOf(0, 43, row)).ToArray();
        Assert.All(heights, h => Assert.InRange(h, 150, 262));
        Assert.True(heights.Zip(heights.Skip(1)).Max(p => Math.Abs(p.First - p.Second)) < 3);
        Assert.True(before.Tile(new(0, -1)).Tile.Samples().HeightAt(43, 200) == 0, "it was sea there");
    }

    /// <summary>The world before a region and after its land differs in nothing else: every other table is the very one.</summary>
    [Fact]
    public void AWorldWithoutARegionOrWithOtherLandKeepsTheRest()
    {
        var other = new WorldLand { X0 = 0, Y0 = 0, Step = 1, Columns = 2, Rows = 2, Unit = 2, Cells = [1, 2, 3, 4] };
        foreach (var world in new[] { Game.Without("low-city"), Game.With("continent", other) })
            Assert.All(typeof(WorldTables).GetProperties().Where(p => p.Name is not (nameof(WorldTables.Regions) or nameof(WorldTables.Links) or nameof(WorldTables.Land))), p => Assert.Same(p.GetValue(Game), p.GetValue(world)));
        Assert.Equal((19, 18), (Game.Without("low-city").Regions.Count, Game.Without("low-city").Links.Count));
        Assert.Same(other, Game.With("continent", other).Land["continent"]);
    }

    // ---------------- The boat's way ----------------

    /// <summary>The old boat's way: straight where that stays on water, else the first bend that does; the straight line where none does.</summary>
    [Fact]
    public void ABoatGoesRoundWhatIsInItsWay()
    {
        var world = new Continent(Game);
        WorldPoint from = world.Region("sunward-coast") is var coast ? coast.ToContinent(coast.Record.Places.Single(p => p.Boat is not null).At) : default, to = world.Region("cinder-isle") is var isle ? isle.ToContinent(isle.Record.Places.Single(p => p.Boat is not null).At) : default;
        var way = SeaWay.Between(world, from, to);
        Assert.Equal((from, to), (way.At(0), way.At(1)));
        Assert.All(Enumerable.Range(6, 89), i => Assert.True(world.LandAt(way.At(i / 100.0)) < 0));
        using var folder = new ScratchFolder();
        double Isles(WorldPoint p, params WorldPoint[] at) => at.Max(o => 100 - Math.Sqrt(Math.Pow(o.X - p.X, 2) + Math.Pow(o.Y - p.Y, 2)));
        Continent Small(params WorldPoint[] isles) => new(BakeWorld.Small(folder, p => Isles(p, isles), west: Bare, east: Bare));
        static WorldRegion Bare(WorldRegion r) => r with { Uncharted = true };
        WorldPoint a = new(-1000, 400), b = new(1000, 400);
        Assert.Equal(0, SeaWay.Between(Small(new WorldPoint(0, 1000)), a, b).Bend);
        var round = SeaWay.Between(Small(new WorldPoint(0, 420)), a, b);
        // A quarter and an eighth of the length off, to the south first.
        Assert.Equal((0.12, new WorldPoint(0, 640), new WorldPoint(-500, 580)), (round.Bend, round.At(0.5), round.At(0.25)));
        Assert.Equal(-0.12, SeaWay.Between(Small(new(0, 420), new(0, 640)), a, b).Bend);
        Assert.Equal(0, SeaWay.Between(Small([.. Enumerable.Range(0, 20).Select(i => new WorldPoint(0, -700 + i * 110))]), a, b).Bend);
    }
}
