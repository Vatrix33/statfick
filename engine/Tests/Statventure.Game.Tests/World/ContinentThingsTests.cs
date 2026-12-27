using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The things as the game reads them (GM4 step D4; Docs/Game/World.md, "D4"): what a view asks for is what stands in it and is to be seen from so far away in the season, by
/// buckets; and the packs' places are taken where they still hold, and worked out again where a mod has changed what they come from.
/// </summary>
public class ContinentThingsTests
{
    static readonly IReadOnlyDictionary<string, WorldModel> Models = new Dictionary<string, WorldModel>
    {
        ["stone"] = ThingWorld.Model(new() { Room = 1.5 }),
        ["tree"] = ThingWorld.Model(new() { Room = 2, Tall = 6, SeenFrom = 0.25, AllFrom = 1 }),
        ["crown"] = ThingWorld.Model(new() { Room = 2, Tall = 8, SeenFrom = 0.1, AllFrom = 0.8, Covers = true }),
        ["flower"] = ThingWorld.Model(new() { Seasons = ["spring", "summer"], SeenFrom = 2, AllFrom = 2 }),
        ["mill"] = ThingWorld.Model(new() { Room = 5, Tall = 9, SeenFrom = 0.5, AllFrom = 3 }),
    };

    static WorldScatter On(string thing, double density) => new() { Feature = thing, Density = new Dictionary<string, double> { ["grass"] = density } };

    static WorldRegion West(WorldRegion r) => r with { Scatter = [On("tree", 0.05) with { Smallest = 0.5, Largest = 1.5 }, On("stone", 0.02), On("flower", 0.05)], Features = [new() { Feature = "mill", At = new(600, 420), Size = 2 }] };

    static WorldRegion East(WorldRegion r) => r with { Scatter = [On("tree", 0.02)] };

    static string Key(ThingRun run, Placement placement) => $"{run.Region.Region.Id} {run.Bucket} {placement.Bits:x}";

    [Fact]
    public void AViewHasWhatStandsInItAndIsSeen()
    {
        using var folder = new ScratchFolder();
        var tables = ThingWorld.With(Models, r => West(r) with { Scatter = [.. West(r).Scatter, On("crown", 0.01)] }, East, folder);
        var continent = new Continent(tables);
        using var data = new VirtualFileSystem([Mount.Folder(folder.Root)]);
        var things = ContinentThings.Load(data, tables, continent, ThingWorld.Tiles);
        Assert.Equal(["west", "east"], things.Regions.Select(r => r.Region.Id));
        Assert.Equal(["west", "east"], things.WorkedOut);
        var placer = ThingWorld.Placer(tables);
        foreach (var region in things.Regions)
            Assert.True(region.Placements.SequenceEqual(placer.Place(region.Region.Id).ReadPlacements()));
        // Everything there is, by a look at each.
        var all = things.In(-1e6, -1e6, 1e6, 1e6, 100, "summer").SelectMany(run => run.Placements.ToArray().Select(p => (Run: run, Placement: p, At: p.At(run.Bucket)))).ToList();
        Assert.Equal(things.Regions.Sum(r => r.Placements.Length), all.Count);
        Assert.Equal(all.Count, all.Select(a => Key(a.Run, a.Placement)).Distinct().Count());
        Assert.All(all, a => Assert.True(a.At.X >= a.Run.Bucket.Corner.X - 1e-6 && a.At.X < a.Run.Bucket.Corner.X + BucketPlace.Side && a.At.Y >= a.Run.Bucket.Corner.Y - 1e-6 && a.At.Y < a.Run.Bucket.Corner.Y + BucketPlace.Side && a.Placement.Thing == a.Run.Thing && a.Run.Kind.Thing == a.Run.Region.Things[a.Run.Thing].Thing && ReferenceEquals(a.Run.Model, tables.Models[a.Run.Kind.Thing])));

        foreach (var (x0, y0, x1, y1) in new[] { (300.0, 300.0, 700.0, 600.0), (1000.0, 200.0, 1300.0, 240.0), (835.0, 580.0, 836.0, 581.0), (-5000.0, 0.0, -4000.0, 100.0) })
            foreach (var (zoom, season) in new[] { (0.1, "summer"), (0.25, "summer"), (0.5, "summer"), (0.5, "winter"), (1.0, "summer"), (2.0, "summer"), (2.0, "winter") })
            {
                var seen = things.In(x0, y0, x1, y1, zoom, season).SelectMany(run => run.Placements.ToArray().Select(p => (Key: Key(run, p), run.Kind.Thing, At: p.At(run.Bucket)))).ToDictionary(s => s.Key);
                var (missing, wrong) = (0, 0);
                foreach (var (run, placement, at) in all)
                {
                    var stance = run.Model.Stance!;
                    var there = (run.Kind.Thing != "flower" || season == "summer") && (run.Kind.Single ? zoom >= 0.5 : stance.Covers ? stance.SizeAt(zoom, placement.Rank) > 0 : placement.Rank < 256 * (run.Kind.Thing == "stone" || zoom >= stance.AllFrom ? 1 : zoom < stance.SeenFrom ? 0 : zoom / stance.AllFrom * (zoom / stance.AllFrom)));
                    // (What covers the ground is drawn the larger the fewer are left.)
                    var reach = Math.Max(stance.Room, stance.Tall) * run.Kind.Largest * 1.4 * (stance.Covers ? stance.SizeAt(zoom, placement.Rank) : 1);
                    var inside = at.X >= x0 - reach && at.X <= x1 + reach && at.Y >= y0 - reach && at.Y <= y1 + reach;
                    if (inside && there && !seen.ContainsKey(Key(run, placement)))
                        missing++;
                    if (!there && seen.ContainsKey(Key(run, placement)))
                        wrong++;
                }
                Assert.True((missing, wrong) == (0, 0), $"{x0} {y0}, zoom {zoom}, {season}: {missing} of {seen.Count} missing, {wrong} that aren't to be seen");
                // What is given beyond the view is only its buckets' rest.
                Assert.All(seen.Values, s => Assert.True(s.At.X >= x0 - 3 * BucketPlace.Side - 30 && s.At.X <= x1 + 3 * BucketPlace.Side + 30 && s.At.Y >= y0 - 3 * BucketPlace.Side - 30 && s.At.Y <= y1 + 3 * BucketPlace.Side + 30));
            }
        // From afar the number in the window stays about the same: a quarter from twice as far.
        int Trees(double zoom) => things.In(-1e6, -1e6, 1e6, 1e6, zoom, "summer").Where(r => r.Kind.Thing == "tree").Sum(r => r.Count);
        Assert.InRange(Trees(0.5) / (double)Trees(1), 0.24, 0.26);
        Assert.Equal((0, Trees(1)), (Trees(0.24), Trees(3)));
    }

    /// <summary>The packs' places are taken while they hold; a mod's region is worked out from its own rules, and an entry that doesn't read stops nothing.</summary>
    [Fact]
    public void ThePacksPlacesAreTakenWhereTheyHold()
    {
        using var folder = new ScratchFolder();
        var tables = ThingWorld.With(Models, West, East, folder);
        var placer = ThingWorld.Placer(tables);
        foreach (var region in new[] { "west", "east" })
            BakeWorld.Write(folder, WorldNames.PlacedPath(region), placer.Place(region));
        // (Marked: a place less than worked out, to see which are taken.)
        var west = placer.Place("west");
        var (short_, buckets) = (new WorldPlaced { From = west.From, Things = west.Things, Buckets = west.Buckets[..12], Places = west.Places[..(8 * west.ReadBuckets()[0].End)] }, west.ReadBuckets()[0].End);
        BakeWorld.Write(folder, WorldNames.PlacedPath("west"), short_);
        ContinentThings Load(WorldTables tables)
        {
            using var data = new VirtualFileSystem([Mount.Folder(folder.Root)]);
            return ContinentThings.Load(data, tables, new(tables), ThingWorld.Tiles);
        }
        var things = Load(tables);
        Assert.Empty(things.WorkedOut);
        Assert.Equal(buckets, things.Regions[0].Placements.Length);
        // A mod strews the west otherwise: that region alone is worked out anew.
        var modded = ThingWorld.With(Models, r => West(r) with { Scatter = [On("stone", 0.03)] }, East);
        things = Load(modded);
        Assert.Equal(["west"], things.WorkedOut);
        Assert.True(things.Regions[0].Placements.SequenceEqual(ThingWorld.Placer(modded).Place("west").ReadPlacements()));
        Assert.True(things.Regions[1].Placements.SequenceEqual(placer.Place("east").ReadPlacements()));
        // One that isn't a record at all.
        File.WriteAllText(folder[WorldNames.PlacedPath("west") + ".json"], "{ \"$types\": { \"world.placed\": 1 }, \"from\": 3 }");
        things = Load(tables);
        Assert.Equal(["west"], things.WorkedOut);
        Assert.True(things.Regions[0].Placements.SequenceEqual(west.ReadPlacements()));
    }

    /// <summary>
    /// A closed wood stays closed from afar: as its crowns get fewer, those that are left grow, so that all together cover as much as all of them do near; none jumps up, and the
    /// first ones are never small.
    /// </summary>
    [Fact]
    public void AClosedWoodStaysClosedFromAfar()
    {
        var crown = new WorldStance { SeenFrom = 0.25, AllFrom = 0.9, Covers = true };
        var tree = crown with { Covers = false };
        double Cover(WorldStance stance, double zoom) => Enumerable.Range(0, 256).Sum(rank => Math.Pow(stance.SizeAt(zoom, rank), 2)) / 256;
        foreach (var zoom in new[] { 0.25, 0.3, 0.4, 0.55, 0.7, 0.8, 0.89, 0.9, 1, 3.55 })
        {
            Assert.InRange(Cover(crown, zoom), 0.9, 1.1);
            Assert.InRange(Cover(tree, zoom), tree.ShareAt(zoom) - 0.004, tree.ShareAt(zoom) + 0.004);
            Assert.InRange(crown.SizeAt(zoom, 0), 1, 0.9 / 0.25 + 0.001);
            // Those that are asked for are those that have a size.
            foreach (var stance in new[] { crown, tree })
                Assert.All(Enumerable.Range(0, 256), rank => Assert.Equal(rank < stance.RanksAt(zoom), stance.SizeAt(zoom, rank) > 0));
        }
        Assert.Equal((0, 0, 0.0), (crown.RanksAt(0.249), tree.RanksAt(0.249), crown.SizeAt(0.249, 0)));
        Assert.Equal((256, 1.0, 1.0), (crown.RanksAt(0.9), crown.SizeAt(0.9, 0), crown.SizeAt(0.9, 255)));
        // Drawing nearer by a hundredth hardly any changes by more than a third of its size: at most the last six of 256, when all but them are already seen.
        for (var zoom = 0.25; zoom < 1; zoom *= 1.01)
        {
            var changes = Enumerable.Range(0, 256).Select(rank => crown.SizeAt(zoom * 1.01, rank) - crown.SizeAt(zoom, rank)).ToList();
            Assert.True(changes.Min() > -0.05 && changes.Count(c => c > 0.36) <= 6, $"at {zoom:0.000}: {changes.Min():0.00}, {string.Join(" ", changes.Where(c => c > 0.36))}");
        }
        // The reader gives as many, and looks for them as far beyond the view as they are large there.
        var models = new Dictionary<string, WorldModel> { ["crown"] = ThingWorld.Model(crown with { Room = 6, Tall = 4 }) };
        using var folder = new ScratchFolder();
        var tables = ThingWorld.With(models, r => r with { Scatter = [On("crown", 0.02)] }, into: folder);
        using var data = new VirtualFileSystem([Mount.Folder(folder.Root)]);
        var things = ContinentThings.Load(data, tables, new(tables), ThingWorld.Tiles);
        var whole = things.In(-1e6, -1e6, 1e6, 1e6, 0.45, "summer").SelectMany(run => run.Placements.ToArray().Select(p => (Key: Key(run, p), At: p.At(run.Bucket), Size: crown.SizeAt(0.45, p.Rank)))).ToList();
        Assert.InRange(whole.Count / (double)things.Regions.Sum(r => r.Placements.Length), 0.25 * 1.2 - 0.01, 0.25 * 1.2 + 0.01);
        var view = things.In(300, 300, 700, 600, 0.45, "summer").SelectMany(run => run.Placements.ToArray().Select(p => Key(run, p))).ToHashSet();
        Assert.All(whole.Where(w => w.At.X + 6 * 1.4 * w.Size > 300 && w.At.X - 6 * 1.4 * w.Size < 700 && w.At.Y + 6 * 1.4 * w.Size > 300 && w.At.Y - 6 * 1.4 * w.Size < 600), w => Assert.Contains(w.Key, view));
    }

    // ---------------- The entry ----------------

    static string[] Problems(WorldPlaced placed)
    {
        using var world = new TestWorld();
        return [.. world.Problems(placed)];
    }

    [Fact]
    public void AnEntryThatDoesntFitTogetherIsNamed()
    {
        static byte[] Bucket(int column, int row, int count) => [.. BitConverter.GetBytes(column), .. BitConverter.GetBytes(row), .. BitConverter.GetBytes(count)];
        static WorldPlaced Of(byte[] buckets, params ulong[] places) => new() { From = "x", Things = [new() { Thing = "tree-broad", Smallest = 1, Largest = 1 }], Buckets = buckets, Places = [.. places.SelectMany(BitConverter.GetBytes)] };
        Assert.Empty(Problems(Of([])));
        Assert.Empty(Problems(Of([.. Bucket(5, -1, 1), .. Bucket(-3, 0, 2), .. Bucket(-2, 0, 1)], 1, 2, 3, 4)));
        Assert.Equal(["its squares are empty or out of order: they aren't what the tool wrote (at $.buckets)"], Problems(Of([.. Bucket(-3, 0, 2), .. Bucket(5, -1, 1)], 1, 2, 3)));
        Assert.Equal(["its squares are empty or out of order: they aren't what the tool wrote (at $.buckets)"], Problems(Of([.. Bucket(0, 0, 0), .. Bucket(5, 1, 1)], 1)));
        Assert.Equal(["it has 3 places, and its squares count 2 (at $.places)"], Problems(Of(Bucket(0, 0, 2), 1, 2, 3)));
        Assert.Equal(["a place names a thing past the 1 there are (at $.things)"], Problems(Of(Bucket(0, 0, 2), 1, 1UL << 24)));
        Assert.Equal(["its bytes end in the middle of a place: they aren't what the tool wrote (at $.places)"], Problems(new() { From = "x", Things = [], Buckets = Bucket(0, 0, 1), Places = [1, 2, 3] }));
        Assert.Equal(["its bytes end in the middle of a place: they aren't what the tool wrote (at $.buckets)"], Problems(new() { From = "x", Things = [], Buckets = [1], Places = [1, 2, 3, 4, 5, 6, 7, 8] }));
        Assert.Equal(["no map model \"tree-brod\" (world/models/tree-brod) (at $.things[0].thing)"], Problems(new() { From = "x", Things = [new() { Thing = "tree-brod", Smallest = 1, Largest = 1 }], Buckets = [], Places = [] }));
        Assert.Equal(["must be above 0 (it is 0) (at $.things[0].smallest)"], Problems(new() { From = "x", Things = [new() { Thing = "tree-broad", Smallest = 0, Largest = 1 }], Buckets = [], Places = [] }));
    }

    /// <summary>What a region strews and how a thing stands is checked for a mod: the names, the zones, the pieces, the turns.</summary>
    [Fact]
    public void ARulesMistakesAreNamed()
    {
        var alder = WorldDataTests.Committed.Regions["alder-vale"];
        string[] Region(WorldRegion region)
        {
            using var world = new TestWorld();
            return [.. world.RegionProblems("alder-vale", region)];
        }
        string[] Rule(WorldScatter rule) => Region(alder with { Scatter = [rule] });
        string[] Single(WorldFeature feature) => Region(alder with { Features = [feature] });
        var grass = new Dictionary<string, double> { ["grass"] = 0.1 };
        Assert.Empty(Rule(new() { Feature = "stone-wall", Density = grass, Zones = ["forest"], Pieces = 3 }));
        Assert.Equal(["no map model \"tree-brod\" (world/models/tree-brod) (at $.scatter[0].feature)"], Rule(new() { Feature = "tree-brod", Density = grass }));
        Assert.Equal(["no map model \"wind-mill\" (world/models/wind-mill) (at $.features[0].feature)"], Single(new() { Feature = "wind-mill", At = new(500, 500) }));
        Assert.Equal(["the region has no zone \"forests\" (at $.scatter[0].zones[0])"], Rule(new() { Feature = "bones", Density = grass, Zones = ["forests"] }));
        Assert.Equal(["the largest (0.5) is smaller than the smallest (1) (at $.scatter[0].largest)"], Rule(new() { Feature = "bones", Density = grass, Largest = 0.5 }));
        Assert.Empty(Rule(new() { Feature = "weapon", Density = grass, Round = ["banner"], WithinRound = 40 }));
        Assert.Equal(["no map model \"baner\" (world/models/baner) (at $.scatter[0].round[0])"], Rule(new() { Feature = "weapon", Density = grass, Round = ["baner"], WithinRound = 40 }));
        Assert.Equal(["it lies about other things, but it doesn't say how far round them (at $.scatter[0].withinRound)"], Rule(new() { Feature = "weapon", Density = grass, Round = ["banner"] }));
        Assert.Equal(["it says how far round other things it lies, but not round which (at $.scatter[0].withinRound)"], Rule(new() { Feature = "weapon", Density = grass, WithinRound = 40 }));
        Assert.Equal(["\"bones\" isn't laid piece by piece: its model doesn't say how far apart its copies are (tile) (at $.scatter[0].pieces)"], Rule(new() { Feature = "bones", Density = grass, Pieces = 2 }));
        Assert.Equal(["\"windmill\" isn't laid piece by piece: its model doesn't say how far apart its copies are (tile) (at $.features[0].pieces)"], Single(new() { Feature = "windmill", At = new(500, 500), Pieces = 2 }));
        Assert.Equal(["\"grave\" may be turned 180° clockwise and 10° the other way at most: farther round its face would lie in shadow (at $.features[0].turn)"], Single(new() { Feature = "grave", At = new(500, 500), Turn = -40 }));
        Assert.Empty(Single(new() { Feature = "grave", At = new(500, 500), Turn = 170 }));
        string[] Stance(WorldStance stance)
        {
            using var world = new TestWorld();
            return [.. world.Problems(WorldDataTests.Committed.Models["grave"] with { Stance = stance })];
        }
        Assert.Empty(Stance(new() { SeenFrom = 0.5, AllFrom = 0.5 }));
        Assert.Equal(["all of them can't be seen from farther off (0.2) than the first (0.5) (at $.stance.allFrom)"], Stance(new() { SeenFrom = 0.5, AllFrom = 0.2 }));
        Assert.Equal(["no season \"fall\" (world/seasons/fall) (at $.stance.seasons[0])"], Stance(new() { Seasons = ["fall"] }));
    }
}
