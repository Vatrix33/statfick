using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// Where things stand (GM4 step D4; Docs/Game/World.md, "D4"): each rule by itself in a small world (<see cref="ThingWorld"/>), held against a reckoning of its own out of the shapes
/// that world is made of; the same bytes however often and beside whatever they are worked out; and what a mod's change moves. The game's own regions are <see cref="ScatterPackTests"/>'.
/// </summary>
public class ThingPlacerTests
{
    static readonly IReadOnlyDictionary<string, WorldModel> Plain = new Dictionary<string, WorldModel> { ["stone"] = ThingWorld.Model(new() { Room = 1.5 }), ["bush"] = ThingWorld.Model(new() { Room = 2.5 }) };

    static IReadOnlyDictionary<string, WorldModel> One(WorldModel model) => new Dictionary<string, WorldModel> { ["thing"] = model };

    static WorldScatter On(string cover, double density, string thing = "thing") => new() { Feature = thing, Density = new Dictionary<string, double> { [cover] = density } };

    /// <summary>How near the two nearest of these are.</summary>
    static double Nearest(IReadOnlyList<ThingWorld.Thing> things) => things.SelectMany((a, i) => things.Skip(i + 1).Select(b => a.To(b.X, b.Y))).Min();

    // ---------------- How many ----------------

    /// <summary>As many as the density gives of the cover's free cells of 2 by 2 units, and all on that cover: the sand is 220 by 200.</summary>
    [Fact]
    public void TheDensityGivesTheirNumber()
    {
        var (things, told) = ThingWorld.Strewn(One(ThingWorld.Model()), On("sand", 0.05));
        var count = Assert.Single(told);
        Assert.Equal(("thing", "sand"), (count.Thing, count.Cover));
        Assert.InRange(count.Free, 110 * 100 * 0.98, 110 * 100 * 1.02);
        Assert.Equal((int)Math.Floor(count.Free * 0.05 + 0.5), things.Count);
        Assert.Equal((things.Count, things.Count), (count.Asked, count.Placed));
        // (The bake's covers end within a sample or two of the shapes.)
        Assert.All(things, t => Assert.True(t.X is > 456 and < 684 && t.Y is > 396 and < 604, t.ToString()));
        // They are all over it, not in one corner.
        var squares = things.ToLookup(t => ((int)((t.X - 460) / 55), (int)((t.Y - 400) / 50)));
        Assert.All(from x in Enumerable.Range(0, 4) from y in Enumerable.Range(0, 4) select squares[(x, y)].Count(), count => Assert.InRange(count, 34 * 0.6, 34 * 1.4));
    }

    [Fact]
    public void TheGroundWithoutACoverHasADensityOfItsOwn()
    {
        var tables = ThingWorld.With(One(ThingWorld.Model()), east: r => r with { Scatter = [new() { Feature = "thing", Bare = 0.01 }] });
        // The small world's east has grass everywhere.
        Assert.Empty(ThingWorld.Read(ThingWorld.Placer(tables).Place("east"), new(tables), "east"));
        // The new regions have no covers yet: there the bare ground's density counts (ScatterPackTests hold their numbers).
        Assert.All(NewRegionConverter.Ids, id => Assert.All(WorldDataTests.Committed.Regions[id].Scatter, s => Assert.True(s.Bare > 0 && s.Density.Count == 0)));
    }

    // ---------------- How far from everything ----------------

    [Fact]
    public void TheyKeepTheirDistances()
    {
        var rule = On("grass", 0.02) with { Spacing = 9, FromRoads = 14, FromPlaces = 60, FromWater = 6 };
        var (things, told) = ThingWorld.Strewn(One(ThingWorld.Model(new() { Room = 1 })), rule);
        Assert.InRange(things.Count, 1000, 100_000);
        Assert.Equal(told.Single().Asked, things.Count);
        const double Little = 0.02;
        Assert.All(things, t =>
        {
            if (t.X is > -40 and < 790)
                Assert.True(Math.Abs(t.Y - ThingWorld.RoadY) >= 14 - Little, $"{t} on the road");
            if (t.Y is > -250 and < 790)
                Assert.True(Math.Abs(t.X - ThingWorld.RiverX) >= 14 + 3.5 - Little, $"{t} at the river");
            Assert.True(t.To(ThingWorld.Town.X, ThingWorld.Town.Y) >= 60 - Little, $"{t} in the town");
            // (The shore is told to a third of a unit.)
            Assert.True(ThingWorld.ToPond(t.X, t.Y) >= 6 - 2, $"{t} in the pond");
        });
        Assert.InRange(Nearest(things), 9 - Little, 11);
        // And no farther than that: there are some close to each.
        Assert.Contains(things, t => t.X is > 0 and < 780 && Math.Abs(t.Y - ThingWorld.RoadY) < 16);
        Assert.Contains(things, t => t.Y is > 0 and < 780 && Math.Abs(t.X - ThingWorld.RiverX) < 20);
        Assert.Contains(things, t => t.To(ThingWorld.Town.X, ThingWorld.Town.Y) < 64);
        Assert.Contains(things, t => ThingWorld.ToPond(t.X, t.Y) is > 0 and < 11);
    }

    /// <summary>Whatever a rule says, no thing's room lies over a road, a river, the water's edge or another thing's.</summary>
    [Fact]
    public void AThingsRoomIsItsOwn()
    {
        var models = new Dictionary<string, WorldModel> { ["stone"] = ThingWorld.Model(new() { Room = 2 }), ["bush"] = ThingWorld.Model(new() { Room = 5 }) };
        var (things, _) = ThingWorld.Strewn(models, On("grass", 0.03, "stone") with { Smallest = 0.5, Largest = 2 }, On("grass", 0.01, "bush"));
        double Room(ThingWorld.Thing t) => t.Name == "stone" ? 2 * t.Size : 5;
        Assert.All(things, t =>
        {
            if (t.X is > -40 and < 790)
                Assert.True(Math.Abs(t.Y - ThingWorld.RoadY) >= Room(t) + new WorldGround().RoadWidth / 2 - 0.02, $"{t} on the road");
            if (t.Y is > -250 and < 790)
                Assert.True(Math.Abs(t.X - ThingWorld.RiverX) >= Room(t) + 3.5 - 0.02, $"{t} in the river");
        });
        var squares = things.ToLookup(t => ((int)Math.Floor(t.X / 10), (int)Math.Floor(t.Y / 10)));
        Assert.All(things, a =>
        {
            for (var y = -1; y <= 1; y++)
                for (var x = -1; x <= 1; x++)
                    foreach (var b in squares[((int)Math.Floor(a.X / 10) + x, (int)Math.Floor(a.Y / 10) + y)])
                        Assert.True(a == b || a.To(b.X, b.Y) >= Room(a) + Room(b) - 0.02, $"{a} on {b}");
        });
        Assert.True(things.Count(t => t.Name == "bush") > 1000 && things.Count(t => t.Name == "stone") > 3000);
    }

    /// <summary>
    /// A settlement stands on an oval, and the map leans (GM4-32): a thing before it would hide its first houses, one before a road the road. As much of its height as
    /// shows above its foot stays free behind it.
    /// </summary>
    [Fact]
    public void NothingHidesASettlementOrARoad()
    {
        const double Tall = 20, Hides = Tall * ThingPlacer.Leaning;
        var models = new Dictionary<string, WorldModel> { ["thing"] = ThingWorld.Model(new() { Room = 1, Tall = Tall }), ["low"] = ThingWorld.Model(new() { Room = 1 }), ["town"] = ThingWorld.Model(new() { Room = 40, Behind = 25, Before = 30 }) };
        var (things, _) = ThingWorld.Strewn(models, On("grass", 0.06), On("grass", 0.06, "low"));
        // How far a thing is from the oval's middle, in shares of the oval with the thing's room round it: 1 at its edge.
        double Oval(ThingWorld.Thing t, double hides) => Math.Sqrt(Math.Pow((t.X - ThingWorld.Town.X) / 41, 2) + Math.Pow((t.Y - ThingWorld.Town.Y) / (t.Y > ThingWorld.Town.Y ? 31 + hides : 26), 2));
        foreach (var (name, hides) in new[] { ("thing", Hides), ("low", 0.0) })
        {
            var own = things.Where(t => t.Name == name).ToList();
            Assert.All(own, t => Assert.True(Oval(t, hides) >= 1 - 0.001, $"{t} before the town"));
            // Right up to it, before and behind.
            Assert.Contains(own, t => t.Y > ThingWorld.Town.Y + 20 && Oval(t, hides) < 1.1);
            Assert.Contains(own, t => t.Y < ThingWorld.Town.Y - 15 && Oval(t, hides) < 1.15);
            var south = own.Where(t => t.X is > 0 and < 780 && t.Y > ThingWorld.RoadY).Min(t => t.Y - ThingWorld.RoadY);
            Assert.InRange(south, Math.Max(1, hides) + 1, Math.Max(1, hides) + 4.5);
            Assert.InRange(own.Where(t => t.X is > 0 and < 780 && t.Y < ThingWorld.RoadY).Min(t => ThingWorld.RoadY - t.Y), 1.4, 5);
        }
    }

    // ---------------- On which ground ----------------

    /// <summary>What stands deep in its own ground and what grows at its rim share it: neither where the other is.</summary>
    [Fact]
    public void TheEdgeOfTheGroundIsKeptOrKeptTo()
    {
        var models = new Dictionary<string, WorldModel> { ["crown"] = ThingWorld.Model(), ["tree"] = ThingWorld.Model() };
        var (things, _) = ThingWorld.Strewn(models, On("sand", 0.2, "crown") with { FromEdge = 20 }, On("sand", 0.2, "tree") with { WithinEdge = 20 });
        static double In(ThingWorld.Thing t) => Math.Min(Math.Min(t.X - 460, 680 - t.X), Math.Min(t.Y - 400, 600 - t.Y));
        Assert.All(things, t => Assert.True(t.Name == "crown" ? In(t) > 20 - 4 : In(t) < 20 + 4, t.ToString()));
        Assert.InRange(things.Count(t => t.Name == "crown"), 90 * 80 * 0.2 * 0.95, 90 * 80 * 0.2 * 1.05);
        Assert.InRange(things.Count(t => t.Name == "tree"), (110 * 100 - 90 * 80) * 0.2 * 0.9, (110 * 100 - 90 * 80) * 0.2 * 1.1);
    }

    /// <summary>In a zone's rules only its zone counts; but the zones' shapes are ruled and round, so what is strewn wanders over their edge.</summary>
    [Fact]
    public void AZonesThingsEndRaggedlyAtItsEdge()
    {
        var (things, _) = ThingWorld.Strewn(One(ThingWorld.Model()), On("grass", 0.2) with { Zones = ["round"] });
        const double Radius = ThingWorld.RoundRadius;
        Assert.InRange(things.Count, Math.PI * Radius * Radius / 4 * 0.2 * 0.85, Math.PI * Radius * Radius / 4 * 0.2 * 1.15);
        // How far out it goes in each of 36 directions.
        var ends = things.GroupBy(t => (int)Math.Floor(Math.Atan2(t.Y - ThingWorld.RoundY, t.X - ThingWorld.RoundX) / Math.PI * 18)).Select(g => g.Max(t => t.To(ThingWorld.RoundX, ThingWorld.RoundY))).ToList();
        Assert.Equal(36, ends.Count);
        Assert.InRange(ends.Max(), Radius + 5, Radius + 24 * 1.5);
        Assert.InRange(ends.Min(), Radius - 24 * 1.5, Radius - 5);
        // The other zone has the rest, and neither both.
        var (rest, _) = ThingWorld.Strewn(One(ThingWorld.Model()), On("grass", 0.2) with { Zones = ["field"] });
        Assert.DoesNotContain(rest, t => t.To(ThingWorld.RoundX, ThingWorld.RoundY) < Radius - 24 * 1.5);
        var (all, _) = ThingWorld.Strewn(One(ThingWorld.Model()), On("grass", 0.2));
        Assert.InRange(all.Count, things.Count + rest.Count - 1, things.Count + rest.Count + 1);
    }

    /// <summary>How far a place is inside the sand, less than 0 outside.</summary>
    static double InSand(ThingWorld.Thing t)
    {
        double x = Math.Min(t.X - 460, 680 - t.X), y = Math.Min(t.Y - 400, 600 - t.Y);
        return x < 0 && y < 0 ? -Math.Sqrt(x * x + y * y) : Math.Min(x, y);
    }

    /// <summary>
    /// A wood's edge isn't a line: over so many units on both sides its trees get fewer and fewer. And where two kinds do so from both sides, each takes the places the other
    /// leaves: together they stand as thick as elsewhere.
    /// </summary>
    [Fact]
    public void WhatStraysThinsOutOverItsEdge()
    {
        const double Density = 0.2, Strays = 20;
        static WorldScatter Of(string thing, string on, string off) => new() { Feature = thing, Density = new Dictionary<string, double> { [on] = Density, [off] = 0 }, Strays = Strays };
        // (They need no room here, so that the one never stands in the other's way.)
        var models = new Dictionary<string, WorldModel> { ["pine"] = ThingWorld.Model(new() { Room = 0 }), ["oak"] = ThingWorld.Model(new() { Room = 0 }) };
        var (things, _) = ThingWorld.Strewn(models, Of("pine", "sand", "grass"), Of("oak", "grass", "sand"));
        // By strips of 5 units along the sand's sides, from 25 outside to 25 inside; how many there would be at the full density.
        double Area(double from) => (220 - 2 * from) * (200 - 2 * from) - (220 - 2 * (from + 5)) * (200 - 2 * (from + 5));
        double Share(string name, double from) => things.Count(t => t.Name == name && Inside(t) >= from && Inside(t) < from + 5) / (Area(from) / 4 * Density);
        static double Inside(ThingWorld.Thing t) => Math.Min(Math.Min(t.X - 460, 680 - t.X), Math.Min(t.Y - 400, 600 - t.Y));
        var strips = Enumerable.Range(0, 10).Select(i => -25 + i * 5.0).ToList();
        List<double> pine = [.. strips.Select(s => Share("pine", s))], oak = [.. strips.Select(s => Share("oak", s))];
        var told = $"{string.Join(" ", pine.Select(p => $"{p:0.00}"))}; {string.Join(" ", oak.Select(p => $"{p:0.00}"))}";
        Assert.True(pine[0] < 0.04 && pine[^1] + pine[^2] > 1.75 && oak[0] + oak[1] > 1.75 && oak[^1] < 0.04, told);
        Assert.True(pine[3] is > 0.04 and < 0.25 && pine[4] is > 0.2 and < 0.48 && pine[5] is > 0.5 and < 0.75 && pine[6] is > 0.72 and < 0.96, told);
        Assert.All(pine.Zip(oak), s => Assert.InRange(s.First + s.Second, 0.8, 1.2));
        // Without it the sand's edge is the wood's.
        var (kept, _) = ThingWorld.Strewn(models, Of("pine", "sand", "grass") with { Strays = 0 });
        Assert.True(kept.Min(InSand) > -4);
    }

    /// <summary>
    /// Two closed woods go over into each other in groups of a few crowns: on the edge itself each has about half of the ground, though the one that is strewn first would take
    /// nearly all of it where every cell went by its own chance, and that would be a line again.
    /// </summary>
    [Fact]
    public void TwoClosedWoodsGoOverIntoEachOtherInGroups()
    {
        static WorldScatter Of(string thing, string on, string off, double spacing) => new() { Feature = thing, Density = new Dictionary<string, double> { [on] = 1, [off] = 0 }, Spacing = spacing, Strays = 60 };
        var models = new Dictionary<string, WorldModel> { ["old"] = ThingWorld.Model(new() { Room = 2.5 }), ["young"] = ThingWorld.Model(new() { Room = 1.5 }) };
        var (things, _) = ThingWorld.Strewn(models, Of("old", "sand", "grass", 5.9), Of("young", "grass", "sand", 4.2));
        static double Inside(ThingWorld.Thing t) => Math.Min(Math.Min(t.X - 460, 680 - t.X), Math.Min(t.Y - 400, 600 - t.Y));
        // The old wood's share of the ground by strips of 10 units, each crown for the ground it takes, from 50 outside to 50 inside.
        var shares = Enumerable.Range(0, 10).Select(i => -50 + i * 10.0).Select(from =>
        {
            var strip = things.Where(t => Inside(t) >= from && Inside(t) < from + 10).ToList();
            var (old, young) = (strip.Count(t => t.Name == "old") * 5.9 * 5.9, strip.Count(t => t.Name == "young") * 4.2 * 4.2);
            return old / (old + young);
        }).ToList();
        var told = string.Join(" ", shares.Select(s => $"{s:0.00}"));
        Assert.True(shares[0] < 0.08 && shares[^1] > 0.92 && shares[4] is > 0.25 and < 0.6 && shares[5] is > 0.4 and < 0.75, told);
        // Groups: most of the old crowns out there have another of their kind beside them.
        var olds = things.Where(t => t.Name == "old").ToList();
        var far = olds.Where(t => Inside(t) is > -35 and < -10).ToList();
        Assert.True(far.Count > 20 && far.Count(t => olds.Any(o => o != t && o.To(t.X, t.Y) < 9)) > far.Count * 0.6, $"{far.Count}");
    }

    /// <summary>Beside a road, the water, a town and the edge of its ground a ragged wood ends now nearer, now farther, by up to so much more than it has to.</summary>
    [Fact]
    public void ARaggedEdgeIsNeverARulers()
    {
        var rule = On("grass", 0.5) with { FromRoads = 8, FromPlaces = 40, FromWater = 5 };
        var model = One(ThingWorld.Model(new() { Room = 0 }));
        // How near they come to the road in each stretch of 20 units, and round the town and the pond in each of 24 directions.
        (List<double> Road, List<double> Town, List<double> Pond) Ends(WorldScatter of)
        {
            var (things, _) = ThingWorld.Strewn(model, of);
            List<double> By(IEnumerable<ThingWorld.Thing> near, Func<ThingWorld.Thing, int> part, Func<ThingWorld.Thing, double> far) => [.. near.GroupBy(part).Select(g => g.Min(far))];
            static int Way(double x, double y) => (int)Math.Floor(Math.Atan2(y, x) / Math.PI * 12);
            return (By(things.Where(t => t.X is > 120 and < 640), t => (int)(t.X / 20), t => Math.Abs(t.Y - ThingWorld.RoadY)),
                By(things, t => Way(t.X - ThingWorld.Town.X, t.Y - ThingWorld.Town.Y), t => t.To(ThingWorld.Town.X, ThingWorld.Town.Y)),
                By(things.Where(t => t.Y > 410), t => Way(t.X - 300, t.Y - 490), t => ThingWorld.ToPond(t.X, t.Y)));
        }
        var (road, town, pond) = Ends(rule);
        Assert.True(road.Max() < 8 + 4 && town.Max() < 40 + 5 && pond.Max() < 5 + 6, $"{road.Max()}, {town.Max()}, {pond.Max()}");
        (road, town, pond) = Ends(rule with { Ragged = 14 });
        foreach (var (ends, least) in new[] { (road, 8.0), (town, 40.0), (pond, 5.0) })
        {
            Assert.InRange(ends.Min(), least - 3, least + 7);
            Assert.InRange(ends.Max(), least + 5, least + 14 + 5);
        }
        // And along the sand's west and east side.
        (double Least, double Most) Sides(double ragged)
        {
            var (things, _) = ThingWorld.Strewn(model, On("sand", 0.5) with { FromEdge = 5, Ragged = ragged });
            var ends = things.Where(t => t.Y is > 430 and < 570).GroupBy(t => ((int)(t.Y / 20), t.X < 570)).Select(g => g.Min(t => Math.Min(t.X - 460, 680 - t.X))).ToList();
            return (ends.Min(), ends.Max());
        }
        Assert.InRange(Sides(0).Most, 5 - 3, 5 + 4);
        Assert.InRange(Sides(14).Least, 5 - 3, 5 + 7);
        Assert.InRange(Sides(14).Most, 5 + 5, 5 + 14 + 5);
    }

    [Fact]
    public void ABoatLiesAtTheWatersEdge()
    {
        var (things, _) = ThingWorld.Strewn(One(ThingWorld.Model(new() { Room = 2 })), On("grass", 0.05) with { WithinWater = 8 });
        // (Not at the river: that is a line on the ground, and what is before the region's coast is another matter.)
        var near = things.Where(t => t.X is > 200 and < 400 && t.Y is > 400 and < 580).ToList();
        Assert.True(near.Count > 20, $"{near.Count}");
        Assert.All(near, t => Assert.InRange(ThingWorld.ToPond(t.X, t.Y), 0.1, 8 + 2));
        Assert.DoesNotContain(things, t => t.X is > 0 and < 600 && t.Y is > 0 and < 400);
    }

    /// <summary>What lies about others lies near one of them, thickest beside it; neither the rules' order matters nor that these banners need less room, and a single thing counts like the strewn ones.</summary>
    [Fact]
    public void WeaponsLieAboutTheBanners()
    {
        var models = new Dictionary<string, WorldModel> { ["banner"] = ThingWorld.Model(new() { Room = 0.4 }), ["cart"] = ThingWorld.Model(new() { Room = 1 }), ["weapon"] = ThingWorld.Model(new() { Room = 0.5 }), ["stone"] = Plain["stone"] };
        var (things, told) = ThingWorld.Strewn(models, r => r with { Features = [new() { Feature = "cart", At = new(600, 290) }] },
            On("grass", 0.2, "weapon") with { Round = ["banner", "cart"], WithinRound = 30 }, On("grass", 0.0002, "banner") with { Spacing = 80 }, On("grass", 0.001, "stone"));
        var round = things.Where(t => t.Name is "banner" or "cart").ToList();
        Assert.True(round.Count(t => t.Name == "banner") > 15 && round.Count(t => t.Name == "cart") == 1);
        var weapons = things.Where(t => t.Name == "weapon").Select(t => round.Min(b => t.To(b.X, b.Y))).ToList();
        Assert.True(weapons.Count > 500 && weapons.Max() < 30 + 2, $"{weapons.Count} within {weapons.Max()}");
        // Fewer the farther off: as many on each square of the ground within a third of the way as three times those of the outer half.
        double Thick(double from, double to) => weapons.Count(w => w >= from && w < to) / (to * to - from * from);
        Assert.InRange(Thick(3, 10) / Thick(18, 30), 2.5, 7);
        Assert.InRange(things.Count(t => t.Name == "weapon" && t.To(600, 290) < 30), 20, 80);
        Assert.Equal(told.Single(t => t.Thing == "weapon").Asked, weapons.Count);
        // With nothing to lie about there is none.
        Assert.Empty(ThingWorld.Strewn(models, On("grass", 0.2, "weapon") with { Round = ["banner"], WithinRound = 30 }).Things);
    }

    [Fact]
    public void AFlatThingLiesOnEvenGround()
    {
        // A metre a unit in the south: 8 m within 4 units each way.
        var (things, _) = ThingWorld.Strewn(new Dictionary<string, WorldModel> { ["flat"] = ThingWorld.Model(new() { Room = 4, Even = 4 }), ["any"] = ThingWorld.Model(new() { Room = 4 }) }, On("grass", 0.01, "flat"), On("grass", 0.01, "any"));
        Assert.All(things.Where(t => t.Name == "flat" && t.X < 640 && t.Y < 760), t => Assert.True(t.Y < ThingWorld.SlopeFrom + 4, t.ToString()));
        Assert.True(things.Count(t => t.Name == "any" && t.X < 640 && t.Y > ThingWorld.SlopeFrom + 10 && t.Y < 760) > 200);
        Assert.True(things.Count(t => t.Name == "flat") > 500);
    }

    /// <summary>Where a single thing's ground is open (a chasm, a sinkhole) nothing is strewn, however it is turned; beside it things stand.</summary>
    [Fact]
    public void NothingIsStrewnOverAnOpening()
    {
        var chasm = new WorldOpening.Chasm { Points = [new() { At = new(-40, 0), North = 8, South = 8 }, new() { At = new(40, 0), North = 8, South = 8 }] };
        var models = new Dictionary<string, WorldModel> { ["thing"] = ThingWorld.Model(new() { Room = 1 }), ["chasm"] = ThingWorld.Model(opening: chasm) };
        var (things, _) = ThingWorld.Strewn(models, r => r with { Features = [new() { Feature = "chasm", At = new(600, 290), Turn = 45 }] }, On("grass", 0.2));
        var (cos, sin) = (Math.Cos(Math.PI / 4), Math.Sin(Math.PI / 4));
        // Along and across the turned chasm.
        var near = things.Where(t => t.Name == "thing").Select(t => (Along: (t.X - 600) * cos + (t.Y - 290) * sin, Across: (t.Y - 290) * cos - (t.X - 600) * sin)).ToList();
        Assert.DoesNotContain(near, p => Math.Abs(p.Along) < 40 && Math.Abs(p.Across) < 8.9);
        Assert.Contains(near, p => Math.Abs(p.Along) < 40 && Math.Abs(p.Across) < 11);
    }

    // ---------------- How they stand ----------------

    [Fact]
    public void TheyAreTurnedAndSizedAsTheyMayBe()
    {
        var (things, _) = ThingWorld.Strewn(One(ThingWorld.Model(new() { TurnWest = 90, TurnEast = 15 })), On("grass", 0.05) with { Smallest = 0.6, Largest = 1.4 });
        Assert.All(things, t => Assert.True(t.Turn is >= -15 and <= 90 && t.Size is >= 0.6 - 1e-9 and <= 1.4 + 1e-9, t.ToString()));
        Assert.True(things.Min(t => t.Turn) < -13 && things.Max(t => t.Turn) > 88 && things.Min(t => t.Size) < 0.61 && things.Max(t => t.Size) > 1.39);
        Assert.InRange(things.Average(t => t.Size), 0.98, 1.02);
        Assert.InRange(things.Average(t => t.Turn), 36, 39);
        var (round, _) = ThingWorld.Strewn(One(ThingWorld.Model()), On("grass", 0.05));
        Assert.Equal(256, round.Select(t => t.Turn).Distinct().Count());
        // Every shape and the one in seven are spread as evenly.
        Assert.Equal(256, round.Select(t => t.Tone).Distinct().Count());
    }

    /// <summary>A wall is laid piece by piece, each next one a piece farther along its turned length, up to the most the rule says.</summary>
    [Fact]
    public void ARowsPiecesFollowOneAnother()
    {
        var (things, _) = ThingWorld.Strewn(One(ThingWorld.Model(new() { Room = 3, Shadow = false }, across: 8)), On("grass", 0.001) with { Pieces = 3, Spacing = 60, Smallest = 0.5, Largest = 1 });
        var rows = new List<int>();
        var left = things.ToHashSet();
        while (left.Count > 0)
        {
            // From its first piece, before which there is none.
            bool Follows(ThingWorld.Thing a, ThingWorld.Thing b) => a.Turn == b.Turn && a.Size == b.Size && b.To(a.X + Math.Cos(a.Turn * Math.PI / 180) * 8 * a.Size, a.Y + Math.Sin(a.Turn * Math.PI / 180) * 8 * a.Size) < 0.05;
            var piece = left.First(b => !left.Any(a => a != b && Follows(a, b)));
            var row = 1;
            left.Remove(piece);
            while (left.FirstOrDefault(b => Follows(piece, b)) is { } next)
            {
                (piece, row) = (next, row + 1);
                left.Remove(next);
            }
            rows.Add(row);
        }
        Assert.Equal([1, 2, 3], rows.Distinct().Order());
        Assert.InRange(rows.Average(), 1.5, 2.1);
    }

    [Fact]
    public void ASingleThingStandsWhereItIsSetDown()
    {
        WorldFeature mill = new() { Feature = "mill", At = new(600, 290), Size = 1.25, Turn = 90 }, pier = new() { Feature = "pier", At = new(300, 560), Turn = -90, Pieces = 3 };
        var models = new Dictionary<string, WorldModel> { ["mill"] = ThingWorld.Model(new() { Room = 10 }), ["pier"] = ThingWorld.Model(across: 4), ["thing"] = ThingWorld.Model(new() { Room = 1 }) };
        var (things, _) = ThingWorld.Strewn(models, r => r with { Features = [mill, pier] }, On("grass", 0.2));
        var single = things.Where(t => t.Single).ToList();
        Assert.Equal(4, single.Count);
        Assert.All(single, t => Assert.Equal(0, t.Rank));
        var standing = single.Single(t => t.Name == "mill");
        Assert.True(standing.To(600, 290) < 0.01 && standing is { Size: 1.25, Turn: 90 });
        Assert.All(single.Where(t => t.Name == "pier").OrderByDescending(t => t.Y).Select((t, i) => (t, i)), p => Assert.True(p.t.To(300, 560 - 4 * p.i) < 0.01, p.ToString()));
        // Its room, as large as it stands there, stays free.
        var nearest = things.Where(t => !t.Single).Min(t => t.To(600, 290));
        Assert.InRange(nearest, 10 * 1.25 + 1 - 0.02, 10 * 1.25 + 4);
    }

    /// <summary>From afar the first of them are seen, which are strewn evenly and not where the chance crowds them: a sixteenth, an eighth, a quarter, half, all.</summary>
    [Fact]
    public void TheFirstRanksStandFarApart()
    {
        var (things, _) = ThingWorld.Strewn(One(ThingWorld.Model()), On("sand", 0.1));
        Assert.InRange(things.Count, 1050, 1150);
        for (var rank = 0; rank < 256; rank++)
            Assert.InRange(things.Count(t => t.Rank == rank), things.Count / 256, things.Count / 256 + 1);
        double Apart(int below) => Nearest([.. things.Where(t => t.Rank < below)]);
        // (Were they even they would stand so far apart.)
        double Even(int below) => Math.Sqrt(220 * 200 / (things.Count * below / 256.0));
        Assert.True(Apart(16) > 0.55 * Even(16) && Apart(32) > 0.55 * Even(32) && Apart(64) > 0.55 * Even(64) && Apart(128) > 0.55 * Even(128) && Apart(256) < 0.3 * Even(256), $"{Apart(16)} of {Even(16)}, {Apart(64)} of {Even(64)}, {Apart(256)} of {Even(256)}");
    }

    // ---------------- Whose a place is ----------------

    /// <summary>At a border the two grounds blend over some way, and there the woods of both stand among one another: no line, no bare strip, nothing of one on the other's.</summary>
    [Fact]
    public void TwoWoodsThinOutIntoEachOther()
    {
        var models = Plain;
        var tables = ThingWorld.With(models, r => r with { Scatter = [On("grass", 0.1, "stone")] }, r => r with { Scatter = [On("grass", 0.1, "bush")] });
        var (placer, continent) = (ThingWorld.Placer(tables), new Continent(tables));
        // Both in the west's units.
        List<ThingWorld.Thing> west = ThingWorld.Read(placer.Place("west"), continent, "west"), east = [.. ThingWorld.Read(placer.Place("east"), continent, "east").Select(t => t with { X = t.X + 800 })];
        // How much of the ground is the west's, at a sample of the tiles.
        double Wests(int column, int row)
        {
            var (grounds, mix) = ThingWorld.MixAt(column, row);
            double Of(int ground, int share) => grounds[ground].Region == "west" ? share : 0;
            return (Of(mix.First, mix.Share) + (mix.Second != mix.First ? Of(mix.Second, mix.SecondShare) : 0) + (mix.Third != mix.First && mix.Third != mix.Second ? Of(mix.Third, mix.ThirdShare) : 0)) / GroundMix.Whole;
        }
        // By tenths of that: the ground there is, and what stands on it.
        var (ground, stone, bush) = (new int[11], new int[11], new int[11]);
        for (var row = -100; row < 450; row++)
            for (var column = 200; column < 450; column++)
                if (Math.Abs(row * 2 - ThingWorld.RoadY) > 10 && !ThingWorld.IsSand(column * 2 - 4, row * 2) && !ThingWorld.IsSand(column * 2 + 4, row * 2))
                    ground[(int)(Wests(column, row) * 10)]++;
        foreach (var t in west.Concat(east).Where(t => t.X is >= 399 and < 899 && t.Y is >= -201 and < 899 && Math.Abs(t.Y - ThingWorld.RoadY) > 10))
            (t.Name == "stone" ? stone : bush)[(int)(Wests((int)Math.Floor(t.X / 2 + 0.5), (int)Math.Floor(t.Y / 2 + 0.5)) * 10)]++;
        Assert.True(ground.All(g => g > 500), string.Join(", ", ground));
        Assert.Equal((0, 0), (bush[10], stone[0] / 20));
        var most = (stone[10] + bush[0]) / (double)(ground[10] + ground[0]);
        for (var tenth = 1; tenth < 10; tenth++)
        {
            // (The patches are 7 samples across, so there are not many of each tenth.) As many of the west's as its share, and all together nearly as thick as elsewhere: only over the patches' edges nothing's room reaches.
            Assert.InRange(stone[tenth] / (double)(stone[tenth] + bush[tenth]), tenth / 10.0 + 0.05 - 0.2, tenth / 10.0 + 0.05 + 0.2);
            Assert.InRange((stone[tenth] + bush[tenth]) / (double)ground[tenth] / most, 0.6, 1.1);
        }
        var stones = west.ToLookup(t => ((int)Math.Floor(t.X / 5), (int)Math.Floor(t.Y / 5)));
        Assert.All(east.Where(t => t.X < 950), b =>
        {
            for (var y = -1; y <= 1; y++)
                for (var x = -1; x <= 1; x++)
                    Assert.All(stones[((int)Math.Floor(b.X / 5) + x, (int)Math.Floor(b.Y / 5) + y)], a => Assert.True(a.To(b.X, b.Y) >= 4 - 0.02, $"{a} on {b}"));
        });
    }

    // ---------------- Again and again ----------------

    static readonly WorldScatter[] Many =
    [
        On("grass", 0.05, "stone") with { Smallest = 0.5, Largest = 1.5 }, On("sand", 0.1, "stone"), On("grass", 0.4, "bush") with { Spacing = 7, FromRoads = 9 }, On("grass", 0.01, "stone") with { Zones = ["round"] },
    ];

    /// <summary>The same bytes in every run, alone or beside others.</summary>
    [Fact]
    public void TheSameRulesGiveTheSameBytes()
    {
        var tables = ThingWorld.With(Plain, r => r with { Scatter = Many }, r => r with { Scatter = Many[..1] });
        var once = ThingWorld.Bytes(ThingWorld.Placer(tables).Place("west"));
        Assert.True(once.Length > 100_000);
        var placer = ThingWorld.Placer(ThingWorld.With(Plain, r => r with { Scatter = Many }, r => r with { Scatter = Many[..1] }));
        var together = Enumerable.Range(0, 8).AsParallel().WithDegreeOfParallelism(8).Select(i => (West: i % 2 == 0, Bytes: ThingWorld.Bytes(placer.Place(i % 2 == 0 ? "west" : "east")))).ToList();
        Assert.All(together.Where(t => t.West), t => Assert.True(t.Bytes.AsSpan().SequenceEqual(once)));
        Assert.Single(together.Where(t => !t.West).Select(t => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(t.Bytes))).Distinct());
        // Two rules for one thing on one ground don't lay theirs over each other.
        var (things, _) = ThingWorld.Strewn(One(ThingWorld.Model()), On("sand", 0.02), On("sand", 0.02));
        Assert.Equal(things.Count, things.Select(t => (t.X, t.Y)).Distinct().Count());
    }

    /// <summary>A mod that changes a region moves that region's things alone; what moves nothing leaves the mark, by which the game knows whether the packs' places still hold.</summary>
    [Fact]
    public void AChangeMovesOnlyWhatItIsAbout()
    {
        WorldRegion West(WorldRegion r) => r with { Scatter = Many };
        WorldRegion East(WorldRegion r) => r with { Scatter = Many[..1] };
        var before = ThingWorld.Placer(ThingWorld.With(Plain, West, East));
        (string West, string East) marks = (before.MarkOf("west"), before.MarkOf("east"));
        Assert.Matches("^[0-9a-f]{32}$", marks.West);
        Assert.NotEqual(marks.West, marks.East);
        Assert.Equal(marks.West, before.Place("west").From);
        (string, string) Marks(Func<WorldRegion, WorldRegion>? west = null, Func<WorldRegion, WorldRegion>? east = null, IReadOnlyDictionary<string, WorldModel>? models = null)
        {
            var placer = ThingWorld.Placer(ThingWorld.With(models ?? Plain, r => west?.Invoke(West(r)) ?? West(r), r => east?.Invoke(East(r)) ?? East(r)));
            return (placer.MarkOf("west"), placer.MarkOf("east"));
        }
        // A rule of the east's.
        var changed = ThingWorld.Placer(ThingWorld.With(Plain, West, r => r with { Scatter = [Many[0] with { Spacing = 5 }] }));
        Assert.Equal(marks.West, changed.MarkOf("west"));
        Assert.NotEqual(marks.East, changed.MarkOf("east"));
        Assert.True(ThingWorld.Bytes(changed.Place("west")).AsSpan().SequenceEqual(ThingWorld.Bytes(before.Place("west"))));
        Assert.False(changed.Place("east").Places.AsSpan().SequenceEqual(before.Place("east").Places));
        // Names, levels and colours move nothing.
        Assert.Equal(marks, Marks(r => r with { Name = "Elsewhere", Levels = new(3, 9), Ground = r.Ground! with { Tones = [] } }));
        // Each of what the places come from does.
        Assert.NotEqual(marks.West, Marks(r => r with { Features = [new() { Feature = "stone", At = new(300, 300) }] }).Item1);
        Assert.NotEqual(marks.West, Marks(r => r with { Roads = [] }).Item1);
        Assert.NotEqual(marks.West, Marks(r => r with { Roads = [r.Roads[0] with { Start = new(-40, 400) }] }).Item1);
        Assert.NotEqual(marks.West, Marks(r => r with { Places = [r.Places[0] with { At = new(420, 180) }] }).Item1);
        Assert.NotEqual(marks.West, Marks(r => r with { Zones = [r.Zones[0] with { Shapes = [new WorldShape.Ellipse { At = new(600, 600), Rx = 60, Ry = 70 }] }, r.Zones[1]] }).Item1);
        var wider = new Dictionary<string, WorldModel>(Plain) { ["bush"] = ThingWorld.Model(new() { Room = 3 }) };
        var (west, east) = Marks(models: wider);
        Assert.NotEqual(marks.West, west);
        Assert.Equal(marks.East, east);
        // And the ground: here all that is the west's alone lies a metre higher.
        var tables = ThingWorld.With(Plain, West, East);
        static WorldTile Higher(WorldTile t) => new() { Grounds = t.Grounds, Lowest = t.Lowest + 1, Heights = t.Heights, Cells = t.Cells, Shore = t.Shore, Second = t.Second, Share = t.Share, Third = t.Third, ThirdShare = t.ThirdShare };
        var higher = new ThingPlacer(tables, new(tables), new([.. ThingWorld.Baked.Select(b => KeyValuePair.Create(b.Key, b.Value.Grounds.All(g => g.Region == "west") ? Higher(b.Value) : b.Value))]));
        Assert.NotEqual(marks.West, higher.MarkOf("west"));
        Assert.Equal(marks.East, higher.MarkOf("east"));
    }

    [Fact]
    public void ARegionHasUpTo256KindsOfThings()
    {
        WorldFeature[] Sizes(int count) => [.. Enumerable.Range(0, count).Select(i => new WorldFeature { Feature = "stone", At = new(200 + i, 300), Size = 1 + i / 100.0 })];
        WorldPlaced With(int count)
        {
            var tables = ThingWorld.With(Plain, r => r with { Features = Sizes(count) });
            return ThingWorld.Placer(tables).Place("west");
        }
        Assert.Equal(256, With(256).Things.Count);
        Assert.Equal("west has more than 256 things of different kinds and sizes: give some of its features the same size", Assert.Throws<InvalidDataException>(() => With(257)).Message);
    }

    // ---------------- A placement ----------------

    [Fact]
    public void APlacementKeepsWhatItIsGiven()
    {
        var bucket = new BucketPlace(-3, 5);
        var placement = Placement.Of(-3 * 4096 + 1024, 5 * 4096 + 3072, 200, 51, 224, 130, 77);
        Assert.Equal((200, 130, 77, -45.0), (placement.Thing, placement.Rank, placement.Tone, placement.Turn));
        Assert.Equal(new WorldPoint(-2.75 * BucketPlace.Side, 5.75 * BucketPlace.Side), placement.At(bucket));
        Assert.Equal(bucket, BucketPlace.At(placement.At(bucket)));
        Assert.Equal(1.2, placement.SizeOf(new() { Thing = "x", Smallest = 1, Largest = 2 }), 9);
        Assert.Equal(45, Placement.Of(0, 0, 0, 0, 32, 0, 0).Turn);
        // A shape by the number, and one in so many whichever its shape.
        var all = Enumerable.Range(0, 256).Select(tone => Placement.Of(0, 0, 0, 0, 0, 0, (byte)tone)).ToList();
        foreach (var shapes in new[] { 1, 2, 3, 4 })
            Assert.All(all.GroupBy(p => p.ShapeOf(shapes)), g => Assert.InRange(g.Count(), 256 / shapes, 256 / shapes + 1));
        Assert.All(all.GroupBy(p => p.ShapeOf(3)), g => Assert.InRange(g.Count(p => p.IsOneOf(7)), 10, 15));
        Assert.InRange(all.Count(p => p.IsOneOf(7)), 35, 38);
        Assert.Equal(256, all.Count(p => p.IsOneOf(1)));
    }
}
