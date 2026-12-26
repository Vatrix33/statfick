using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The committed scatter.pak (GM4 step D4; Docs/Assets.md, "Where things stand"): every region's things, each just what the rules give now; as many as the old map had, but for what is named
/// here; and none of the half a million on a road, in a settlement, in the wrong ground or turned otherwise than it may be. (What the placer itself does is held in a small world:
/// <see cref="ThingPlacerTests"/>.)
/// </summary>
public class ScatterPackTests
{
    static string Pak => Path.Combine(TestPaths.Packs, "scatter.pak");

    static WorldTables Game => WorldDataTests.Committed;

    static Continent World => WorldDataTests.Continent;

    static readonly Lazy<ContinentTiles> TilesValue = new(() =>
    {
        using var data = new VirtualFileSystem([.. Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)]);
        return ContinentTiles.Load(data, World, Game.Tiling!);
    });

    internal static ContinentTiles Tiles => TilesValue.Value;

    static readonly Lazy<IReadOnlyDictionary<string, WorldPlaced>> PlacedValue = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Pack(Pak)]);
        return data.List(WorldNames.PlacedFolder).ToDictionary(p => p[(WorldNames.PlacedFolder.Length + 1)..], p => data.Load<WorldPlaced>(p));
    });

    static IReadOnlyDictionary<string, WorldPlaced> Placed => PlacedValue.Value;

    [Fact]
    public void ItHasEveryRegionsThings()
    {
        using (var pack = PackFile.Open(Pak))
        {
            Assert.Empty(pack.Verify());
            Assert.All(pack.Entries, e => Assert.True(e.IsRecord && e.Path.StartsWith(WorldNames.PlacedFolder + "/", StringComparison.Ordinal), e.Path));
            Assert.Equal(Placed.Count, pack.Entries.Count);
        }
        Assert.Equal(Game.Regions.Keys.Order(StringComparer.Ordinal), Placed.Keys.Order(StringComparer.Ordinal));
        Assert.InRange(new FileInfo(Pak).Length, 1_000_000, 6_000_000);
        using var data = new VirtualFileSystem([.. Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)]);
        Assert.All(Placed, p => Assert.Equal((p.Key, ""), (p.Key, string.Join("; ", RecordChecks.Check(p.Value, data)))));
    }

    /// <summary>What the rules give now, and what each of them found room for.</summary>
    static readonly Lazy<IReadOnlyDictionary<string, (byte[] Bytes, IReadOnlyList<PlacedCount> Told)>> NowValue = new(() =>
    {
        var placer = new ThingPlacer(Game, World, Tiles);
        return Placed.Keys.AsParallel().WithDegreeOfParallelism(4).Select(region =>
        {
            var told = new List<PlacedCount>();
            return (region, Bytes: ThingWorld.Bytes(placer.Place(region, told.Add)), told);
        }).ToDictionary(r => r.region, r => (r.Bytes, (IReadOnlyList<PlacedCount>)r.told));
    });

    /// <summary>
    /// Every region's things are, byte for byte, what the rules give now, several worked out at a time; and every rule finds room for as many as its density asks for, but for those named: the
    /// trees in and round a closed wood have to share it with its crowns, not every weapon round a banner or cart finds a place in a bone pit, and Cinder Isle's lake of fire is a thing of its own, with nothing on it.
    /// </summary>
    [Fact]
    public void ItsPlacesAreWhatTheRulesGiveNow()
    {
        var wrong = Placed.Where(p => !NowValue.Value[p.Key].Bytes.AsSpan().SequenceEqual(ThingWorld.Bytes(p.Value))).Select(p => p.Key).Order(StringComparer.Ordinal).ToList();
        Assert.True(wrong.Count == 0, $"{string.Join(", ", wrong)}: run Tools/Scripts/make-scatter-pack.sh");
        var told = NowValue.Value.SelectMany(r => r.Value.Told.Select(c => (Region: r.Key, Count: c))).ToList();
        var few = told.Where(t => t.Count.Placed < t.Count.Asked && !t.Count.Thing.StartsWith("crown-", StringComparison.Ordinal)).Select(t => $"{t.Region} {t.Count.Thing} on {t.Count.Cover}: {t.Count.Placed} of {t.Count.Asked}");
        Assert.True(Few.SequenceEqual(few.Order(StringComparer.Ordinal), StringComparer.Ordinal), string.Join("\n", few.Order(StringComparer.Ordinal)));
        // The crowns close: as many as would stand on every 4.2 by 4.2 units (the deepest wood's larger ones 5.9 by 5.9), as near as chance lets them: about 0.7
        // of that on wide ground, a little more in small woods, whose rims' crowns have some of their room outside.
        Assert.All(told.Where(t => t.Count.Thing.StartsWith("crown-", StringComparison.Ordinal) && t.Count is { Free: > 20_000, Asked: > 0 }), t =>
            Assert.InRange(t.Count.Placed * Math.Pow(t.Count.Thing.EndsWith("-deep", StringComparison.Ordinal) ? 5.9 : 4.2, 2) / (t.Count.Free * 4), 0.5, 0.75));
    }

    static readonly string[] Few =
    [
        "ancient-battlefield weapon on bone-pit: 271 of 275",
        "cinder-isle crater-small on lava-lake: 0 of 2",
        "cinder-isle rock on lava-lake: 0 of 81",
        "cinder-isle shard on lava-lake: 0 of 12",
        "duskpine-forest tree-dead on hollow: 2570 of 2760",
        "duskpine-forest tree-dusk on forest: 23488 of 24632",
        "duskpine-forest tree-dusk on woodland: 1247 of 1552",
        "high-stoneveil tree-pine on pine-forest: 4574 of 5222",
        "stoneveil-foothills tree-pine on pine-forest: 8267 of 9899",
        "verdigris-jungle tree-jungle on high-jungle: 4227 of 4954",
        "verdigris-jungle tree-jungle on jungle: 23403 of 26200",
        "verdigris-jungle tree-jungle on woodland: 8990 of 10103",
    ];

    // ---------------- Against the old map ----------------

    const string Land = "there is more or less of its ground: the borders wander, the shores and roads are the new land's",
        Closed = "its woods are closed, crown by crown, with single trees between and round them (GM4-35)", Pieces = "a wall is a row of pieces", Sea = "all the sea round the isle is its ground", Fire = "the lake of fire is a thing of its own (GM4-69)",
        Fighting = "they lie where the fighting was, in the trenches and round the banners and carts (GM4-136)";

    /// <summary>What there is more or fewer of than on the old map by over 2 % (or what chance makes of few), and why; everything else is as many.</summary>
    static readonly (string Region, string Thing, int Was, int Now, string Why)[] Changed =
    [
        ("alder-vale", "tuft", 12562, 11378, Land),
        ("alder-vale", "tree-broad", 8224, 10208, Closed),
        ("alder-vale", "flowers", 6392, 5794, Land),
        ("stoneveil-foothills", "tree-pine", 42524, 20981, Closed),
        ("stoneveil-foothills", "tuft", 15505, 15027, Land),
        ("stoneveil-foothills", "flowers", 7780, 7516, Land),
        ("stoneveil-foothills", "tree-broad", 5020, 4082, Closed),
        ("stoneveil-foothills", "rock", 90, 0, Land),
        ("high-stoneveil", "tree-pine", 23973, 10323, Closed),
        ("high-stoneveil", "snowdrift", 5859, 4954, Land),
        ("high-stoneveil", "tuft", 4266, 4549, Land),
        ("high-stoneveil", "flowers", 2201, 2344, Land),
        ("high-stoneveil", "rock", 1293, 1518, Land),
        ("high-stoneveil", "crevasse", 67, 58, Land),
        ("stoneveil-summit", "rock", 1548, 1633, Land),
        ("verdant-reach", "tree-broad", 24784, 32296, Closed),
        ("verdant-reach", "tree-pine", 11638, 13635, Closed),
        ("verdant-reach", "tuft", 7508, 6996, Land),
        ("verdant-reach", "flowers", 3773, 3515, Land),
        ("sunward-coast", "tree-broad", 923, 972, Land),
        ("cinder-isle", "rock", 2421, 2340, Fire),
        ("cinder-isle", "wreck", 7, 12, Sea),
        ("stormwake-hills", "tuft", 17682, 16556, Land),
        ("stormwake-hills", "flowers", 9119, 8539, Land),
        ("stormwake-hills", "tree-pine", 5967, 4641, Closed),
        ("stormwake-hills", "reeds", 1573, 1725, Land),
        ("stormwake-hills", "tree-broad", 1037, 449, Closed),
        ("stormwake-hills", "stone-wall", 204, 354, Pieces),
        ("gloamfen-marsh", "tuft", 22417, 20113, Land),
        ("gloamfen-marsh", "reeds", 6417, 6189, Land),
        ("gloamfen-marsh", "tree-dead", 3549, 3240, Land),
        ("gloamfen-marsh", "tree-scrub", 925, 836, Land),
        ("gloamfen-marsh", "rock", 774, 725, Land),
        ("verdigris-jungle", "tree-jungle", 18177, 40985, Closed),
        ("verdigris-jungle", "tuft", 17442, 16457, Land),
        ("verdigris-jungle", "reeds", 666, 623, Land),
        ("mirrormere-basin", "tuft", 10326, 9893, Land),
        ("mirrormere-basin", "flowers", 3355, 3264, Land),
        ("saffron-expanse", "crystal", 1116, 1002, Land),
        ("crimson-divide", "shard", 2544, 2315, Land),
        ("ancient-battlefield", "weapon", 11906, 4096, Fighting),
        ("duskpine-forest", "tuft", 11637, 3527, Closed),
        ("duskpine-forest", "tree-dead", 3858, 6369, Closed),
        ("duskpine-forest", "tree-frost", 3804, 5464, Closed),
        ("duskpine-forest", "tree-dusk", 3226, 25838, Closed),
    ];

    [Fact]
    public void ThereAreAsManyAsOnTheOldMap()
    {
        var changed = new List<(string, string, int, int)>();
        foreach (var (region, old) in OldGround.Regions)
        {
            var placed = Placed[region];
            var counts = placed.ReadPlacements().Where(p => !placed.Things[p.Thing].Single).CountBy(p => placed.Things[p.Thing].Thing).ToDictionary();
            foreach (var group in Strewn(region, old).GroupBy(o => o.Name))
            {
                var (was, now) = (group.Sum(o => o.Old.GetProperty("count").GetInt32()), counts.GetValueOrDefault(group.Key));
                if (Math.Abs(now - was) > Math.Max(0.02 * was, Math.Sqrt(was)))
                    changed.Add((region, group.Key, was, now));
            }
        }
        Assert.True(Changed.Select(c => (c.Region, c.Thing, c.Was, c.Now)).SequenceEqual(changed), string.Join("\n", changed));
    }

    static IEnumerable<(string Name, System.Text.Json.JsonElement Old)> Strewn(string region, System.Text.Json.JsonElement old) =>
        old.GetProperty("scatter").EnumerateArray().Select(o => (Old: o, Feature: o.GetProperty("feature").GetString()!)).Where(o => !OldThings.IsLeftOut(o.Feature, region)).Select(o => (OldThings.NameOf(o.Feature, region), o.Old));

    /// <summary>
    /// On every cover each thing is asked for as thick as it stood on the old map: so many more or fewer as there is more or less of the cover, and no other (what finds no room is in
    /// <see cref="Few"/>). But for the closed woods, whose old trees and what stood between them are gone.
    /// </summary>
    [Fact]
    public void EachStandsAsThickAsOnTheOldMap()
    {
        var (wrong, compared) = (new List<string>(), 0);
        foreach (var (region, old) in OldGround.Regions)
        {
            var (closed, told) = (OldThings.Woods.GetValueOrDefault(region, ([], [])).Closed, NowValue.Value[region].Told);
            foreach (var ((name, was), rule) in Strewn(region, old).Select((o, i) => (o, i)))
            {
                var all = was.GetProperty("count").GetDouble() / was.GetProperty("on").EnumerateArray().Sum(o => o.GetProperty("count").GetDouble());
                foreach (var on in was.GetProperty("on").EnumerateArray())
                {
                    var (cover, count, cells) = (on.GetProperty("cover").GetString()!, on.GetProperty("count").GetDouble() * all, on.GetProperty("cells").GetInt32());
                    var (free, now) = (told.Where(t => t.Rule == rule && t.Cover == cover).Sum(t => t.Free), told.Where(t => t.Rule == rule && t.Cover == cover).Sum(t => t.Asked));
                    if (OldThings.IsInClosedWood(region, name, cover) || OldThings.IsLaidOtherwise(region, name) || closed.Contains(cover) && !told.Any(t => t.Rule == rule && t.Cover == cover))
                        continue;
                    // (The old map drew lots for each cell, so of few things it had more or fewer by chance.)
                    var expected = count / cells * free;
                    compared++;
                    if (Math.Abs(now - expected) > Math.Max(0.02 * expected, 3 * Math.Sqrt(expected) + 1))
                        wrong.Add($"{region} {name} on {cover}: {now}, not {expected:0}");
                }
            }
        }
        Assert.True(compared > 150, $"{compared}");
        Assert.True(wrong.Count == 0, string.Join("; ", wrong));
    }

    // ---------------- Where they stand ----------------

    /// <summary>One thing on the continent, its room and its height as they are at its size, in the continent's units.</summary>
    sealed record Standing(string Region, string Thing, double X, double Y, double Room, double Tall, double Size, double Turn, bool Single);

    static readonly Lazy<IReadOnlyList<Standing>> AllValue = new(() =>
    {
        var all = new List<Standing>();
        foreach (var (region, placed) in Placed)
        {
            var placements = placed.ReadPlacements();
            foreach (var (bucket, first, end) in placed.ReadBuckets())
                for (var i = first; i < end; i++)
                {
                    var thing = placed.Things[placements[i].Thing];
                    var (at, size, stance) = (placements[i].At(bucket), placements[i].SizeOf(thing), Game.Models[thing.Thing].Stance ?? WorldStance.Plain);
                    all.Add(new(region, thing.Thing, at.X, at.Y, stance.Room * size * 1.4, stance.Tall * size * 1.4, size, placements[i].Turn, thing.Single));
                }
        }
        return all;
    });

    /// <summary>Things by squares of 64 units, to look only at what is near.</summary>
    static ILookup<(int, int), T> Squares<T>(IEnumerable<T> things, Func<T, (double X0, double Y0, double X1, double Y1)> bounds) =>
        things.SelectMany(t =>
        {
            var (x0, y0, x1, y1) = bounds(t);
            return from y in Enumerable.Range((int)Math.Floor(y0 / 64), (int)Math.Floor(y1 / 64) - (int)Math.Floor(y0 / 64) + 1)
                   from x in Enumerable.Range((int)Math.Floor(x0 / 64), (int)Math.Floor(x1 / 64) - (int)Math.Floor(x0 / 64) + 1)
                   select ((x, y), t);
        }).ToLookup(p => p.Item1, p => p.t);

    static (int, int) Square(double x, double y) => ((int)Math.Floor(x / 64), (int)Math.Floor(y / 64));

    sealed record Way(WorldPoint A, WorldPoint B, double Half, bool Road)
    {
        public double From(double x, double y)
        {
            double dx = B.X - A.X, dy = B.Y - A.Y, length = dx * dx + dy * dy, t = length > 0 ? Math.Clamp(((x - A.X) * dx + (y - A.Y) * dy) / length, 0, 1) : 0;
            return Math.Sqrt(Math.Pow(x - A.X - dx * t, 2) + Math.Pow(y - A.Y - dy * t, 2)) - Half;
        }
    }

    static IEnumerable<Way> Ways => World.Regions.SelectMany(r => r.Roads.Select(p => (Points: p, Width: (r.Record.Ground ?? new()).RoadWidth, Road: true)).Concat(r.Record.Rivers.Select(p => (Points: p.Points(), Width: (r.Record.Ground ?? new()).RiverWidth, Road: false)))
        .SelectMany(w => w.Points.Zip(w.Points.Skip(1), (a, b) => new Way(r.ToContinent(a), r.ToContinent(b), w.Width * 0.7, w.Road))));

    /// <summary>
    /// None of what is strewn lies on a road or in a river, hides a road with its height, lies in a settlement's oval or hides that, stands in another's room, on another region's ground, on water
    /// (but what is strewn there), or is turned farther than it may be.
    /// </summary>
    [Fact]
    public void NothingStandsWhereItMayNot()
    {
        var all = AllValue.Value;
        Assert.InRange(all.Count, 400_000, 700_000);
        var strewn = all.Where(s => !s.Single).ToList();
        const double Far = 30, Little = 0.02;
        var ways = Squares(Ways, w => (Math.Min(w.A.X, w.B.X) - Far, Math.Min(w.A.Y, w.B.Y) - Far, Math.Max(w.A.X, w.B.X) + Far, Math.Max(w.A.Y, w.B.Y) + Far));
        var places = Squares(World.Regions.SelectMany(r => r.Record.Places.Select(p => (p.At, Name: p.Model ?? p.Kind)).Concat(r.Record.Sites.Select(s => (s.At, Name: s.Model ?? s.Kind))).Select(p => (At: r.ToContinent(p.At), Stance: Game.ModelIn(r.Id, p.Name)?.Stance ?? WorldStance.Plain))),
            p => (p.At.X - 128, p.At.Y - 128, p.At.X + 128, p.At.Y + 128));
        var squares = Squares(all, s => (s.X, s.Y, s.X, s.Y));
        var most = all.Where(s => !Game.Models[s.Thing].Stance!.Lies && s.Room < 20).Max(s => s.Room);
        var (number, samples) = (Tiles.Places.Select((p, i) => (p, i)).ToDictionary(p => p.p, p => p.i), Enumerable.Range(0, Tiles.Places.Count).Select(Tiles.SamplesOf).ToArray());
        // What a region strews on water (the Mirrormere's boats, the marsh's sunken ruins, the wrecks off Cinder Isle), and what on land.
        HashSet<(string, string)> On(bool water) => [.. Game.Regions.SelectMany(r => r.Value.Scatter.Where(rule => !water && rule.Bare > 0 || rule.Density.Any(d => d.Value > 0 && Game.Covers[d.Key].Water == water)).Select(rule => (r.Key, rule.Feature)))];
        var (wet, dry) = (On(true), On(false));
        var problems = strewn.AsParallel().SelectMany(s =>
        {
            var wrong = new List<string>();
            var stance = Game.Models[s.Thing].Stance!;
            foreach (var way in ways[Square(s.X, s.Y)])
            {
                if (way.From(s.X, s.Y) < s.Room - Little)
                    wrong.Add(way.Road ? "on a road" : "in a river");
                if (way.Road && s.Tall > 0 && Enumerable.Range(1, 40).Select(i => s.Tall * 0.85 * i / 40).Any(up => way.From(s.X, s.Y - up) < -0.75))
                    wrong.Add("before a road");
            }
            foreach (var (at, place) in places[Square(s.X, s.Y)])
            {
                double across = place.Room * 1.4 + s.Room, down = s.Y > at.Y ? (place.Before ?? place.Room) * 1.4 + s.Room + 0.85 * s.Tall : (place.Behind ?? place.Room) * 1.4 + s.Room;
                if (Math.Pow((s.X - at.X) / across, 2) + Math.Pow((s.Y - at.Y) / down, 2) < 0.999)
                    wrong.Add("in a settlement");
            }
            var (column, row) = ((int)Math.Floor(s.X / WorldTile.Step + 0.5), (int)Math.Floor(s.Y / WorldTile.Step + 0.5));
            var tile = new TilePlace((int)Math.Floor(column / (double)WorldTile.Size), (int)Math.Floor(row / (double)WorldTile.Size));
            if (!number.TryGetValue(tile, out var i))
                wrong.Add("off the ground");
            else
            {
                var sample = (row - tile.Row * WorldTile.Size) * WorldTile.Size + column - tile.Column * WorldTile.Size;
                var (grounds, _, shore, mixes) = samples[i];
                var mix = mixes[sample];
                if (new[] { mix.First, mix.Second, mix.Third }.All(g => grounds[g].Region != s.Region))
                    wrong.Add("on another region's ground");
                if (!(shore[sample] <= 0 ? wet : dry).Contains((s.Region, s.Thing)))
                    wrong.Add(shore[sample] <= 0 ? "in the water" : "on land");
            }
            if (!stance.Allows(s.Turn))
                wrong.Add($"turned {s.Turn}°");
            for (var y = -1; y <= 1; y++)
                for (var x = -1; x <= 1; x++)
                    foreach (var other in squares[Square(s.X + x * 64, s.Y + y * 64)])
                        if (!ReferenceEquals(other, s) && other.Room + s.Room is var room && (Math.Abs(other.X - s.X) < room && Math.Abs(other.Y - s.Y) < room) && Math.Pow(other.X - s.X, 2) + Math.Pow(other.Y - s.Y, 2) < (room - Little) * (room - Little))
                            wrong.Add($"in the room of {other.Thing}");
            return wrong.Select(w => $"{s.Region}: {s.Thing} at {s.X:0.0}, {s.Y:0.0} {w}");
        }).ToList();
        Assert.True(problems.Count == 0, $"{problems.Count}: {string.Join("; ", problems.Order(StringComparer.Ordinal).Take(20))}");
    }

    /// <summary>
    /// The user's choices of 2026-12-25: the Battlefield's weapons lie in the trenches and round the banners and carts only (GM4-136, "Where the fighting was"), and the deepest wood's
    /// crowns are larger and stand wider than the others in all four regions that have one (GM4-137, "Darker and larger"). And a strewn boat lies on the beach at the water, never inland.
    /// </summary>
    [Fact]
    public void TheWeaponsTheDeepWoodsAndTheBoatsAreAsChosen()
    {
        var field = AllValue.Value.Where(s => s.Region == "ancient-battlefield").ToList();
        var about = Squares(field.Where(s => s.Thing is "banner" or "cart"), s => (s.X - 64, s.Y - 64, s.X + 64, s.Y + 64));
        var (number, samples) = (Tiles.Places.Select((p, i) => (p, i)).ToDictionary(p => p.p, p => p.i), Enumerable.Range(0, Tiles.Places.Count).Select(Tiles.SamplesOf).ToArray());
        (IReadOnlyList<WorldTileGround> Grounds, GroundMix Mix, double Shore) At(double x, double y)
        {
            var (column, row) = ((int)Math.Floor(x / WorldTile.Step + 0.5), (int)Math.Floor(y / WorldTile.Step + 0.5));
            var tile = new TilePlace((int)Math.Floor(column / (double)WorldTile.Size), (int)Math.Floor(row / (double)WorldTile.Size));
            var (grounds, _, shore, mixes) = samples[number[tile]];
            var sample = (row - tile.Row * WorldTile.Size) * WorldTile.Size + column - tile.Column * WorldTile.Size;
            return (grounds, mixes[sample], WorldTile.ShoreOf(shore[sample]));
        }
        var weapons = field.Where(s => s.Thing == "weapon").ToList();
        var round = weapons.Count(w => about[Square(w.X, w.Y)].Any(b => Math.Pow(b.X - w.X, 2) + Math.Pow(b.Y - w.Y, 2) < Math.Pow(40 * 1.4 + 4, 2)));
        Assert.InRange(round, 3000, weapons.Count - 500);
        Assert.All(weapons, w =>
        {
            var (grounds, mix, _) = At(w.X, w.Y);
            Assert.True(new[] { mix.First, mix.Second, mix.Third }.Any(g => grounds[g] is { Region: "ancient-battlefield", Cover: "trenches" }) || about[Square(w.X, w.Y)].Any(b => Math.Pow(b.X - w.X, 2) + Math.Pow(b.Y - w.Y, 2) < Math.Pow(40 * 1.4 + 4, 2)), w.ToString());
        });
        foreach (var region in new[] { "alder-vale", "duskpine-forest", "verdant-reach", "verdigris-jungle" })
        {
            var crowns = Game.Regions[region].Scatter.Where(s => s.Feature.StartsWith("crown-", StringComparison.Ordinal)).ToDictionary(s => s.Feature.EndsWith("-deep", StringComparison.Ordinal));
            Assert.Equal((0.9, 1.1, 4.2, 1.3, 1.55, 5.9), (crowns[false].Smallest, crowns[false].Largest, crowns[false].Spacing, crowns[true].Smallest, crowns[true].Largest, crowns[true].Spacing));
            Assert.Equal(crowns[true].Density.Where(d => d.Value == 1).Select(d => d.Key), [region == "verdigris-jungle" ? "old-jungle" : "old-forest"]);
        }
        var boats = AllValue.Value.Where(s => s is { Region: "sunward-coast", Thing: "boat", Single: false }).ToList();
        Assert.InRange(boats.Count, 10, 25);
        Assert.All(boats, b => Assert.InRange(At(b.X, b.Y).Shore, 0, 6 * 1.4 + 2));
    }

    /// <summary>
    /// GM4-138 (the user, 2026-12-25): the sea gets a bay that reaches Seabridge. Until step D2 digs it, its two piers and four boats, and nothing else, stand on the sand. D2 removes this list: with the
    /// bay there the test fails until it is gone.
    /// </summary>
    static readonly string[] AwaitingTheBay =
    [
        "sunward-coast: boat at 1326, 678", "sunward-coast: boat at 1334, 700", "sunward-coast: boat at 1342, 678", "sunward-coast: boat at 1350, 700", "sunward-coast: pier at 1286, 684", "sunward-coast: pier at 1288, 700",
    ];

    /// <summary>The single things stand where they belong: boats and all but a pier's first pieces on water, a bridge on its road over a river, the rest on dry ground beside the roads and settlements.</summary>
    [Fact]
    public void TheSingleThingsStandOnTheirGround()
    {
        var number = Tiles.Places.Select((p, i) => (p, i)).ToDictionary(p => p.p, p => p.i);
        double Shore(double x, double y)
        {
            var (column, row) = ((int)Math.Floor(x / WorldTile.Step + 0.5), (int)Math.Floor(y / WorldTile.Step + 0.5));
            var tile = new TilePlace((int)Math.Floor(column / (double)WorldTile.Size), (int)Math.Floor(row / (double)WorldTile.Size));
            return number.TryGetValue(tile, out var i) ? WorldTile.ShoreOf(Tiles.SamplesOf(i).Shore[(row - tile.Row * WorldTile.Size) * WorldTile.Size + column - tile.Column * WorldTile.Size]) : ContinentTiles.SeaShore;
        }
        var ways = Ways.ToList();
        var wrong = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var region in World.Regions)
            foreach (var feature in region.Record.Features)
            {
                void Holds(bool right, string name, string how)
                {
                    if (!right)
                        wrong.Add(name, how);
                }
                var at = region.ToContinent(feature.At);
                var name = $"{region.Id}: {feature.Feature} at {feature.At.X}, {feature.At.Y}";
                var (road, river) = (ways.Where(w => w.Road).Min(w => w.From(at.X, at.Y)), ways.Where(w => !w.Road).Min(w => w.From(at.X, at.Y)));
                switch (feature.Feature)
                {
                    case "pier":
                        var turn = feature.Turn * Math.PI / 180;
                        var pieces = Enumerable.Range(0, feature.Pieces).Select(i => Shore(at.X + Math.Cos(turn) * 5.6 * i, at.Y + Math.Sin(turn) * 5.6 * i)).ToList();
                        Holds(pieces[0] > -3 && pieces.Skip(2).All(s => s <= 0), name, string.Join(", ", pieces.Select(s => $"{s:0.0}")));
                        break;
                    case "boat":
                        Holds(Shore(at.X, at.Y) < 0, name, $"{Shore(at.X, at.Y):0.0} from the shore");
                        break;
                    case "bridge":
                        Holds(road < 0 && river < 0, name, $"{road:0.0} from a road, {river:0.0} from a river");
                        break;
                    case "causeway" or "sea-gate" or "sea-arch" or "drowned-quarter" or "sinkhole-water" or "sinkhole-gulp" or "lake-of-fire" or "first-pit" or "crater-old" or "claim":
                        break;
                    default:
                        var room = (Game.Models[feature.Feature].Stance ?? WorldStance.Plain).Room * feature.Size * 1.4;
                        Holds(Shore(at.X, at.Y) > 0 && road > 0 && river > 0, name, $"{Shore(at.X, at.Y):0.0} from the shore, {road:0.0} from a road, {river:0.0} from a river, {room:0.0} wide");
                        break;
                }
            }
        var others = wrong.Where(w => !AwaitingTheBay.Contains(w.Key)).Select(w => $"{w.Key} stands on wrong ground, {w.Value}");
        var done = AwaitingTheBay.Where(name => !wrong.ContainsKey(name)).Select(name => $"{name} needs no exception any more: take it out of {nameof(AwaitingTheBay)}");
        Assert.True(!others.Any() && !done.Any(), string.Join("; ", others.Concat(done)));
    }
}
