using System.Text.Json.Nodes;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The hero's world in the save (GM4 step B3; Docs/Game/World.md, "How it works", B3): the record, a new hero's world, the hero put
/// somewhere, and the silent correction on opening where the old game has no answer to be held to (<see cref="WorldStateOracleTests"/>
/// has the rest): fields left out, regions and ports of a mod that is gone, a region that moved.
/// </summary>
public class WorldStateTests
{
    static Continent World => WorldDataTests.Continent;
    static readonly IReadOnlySet<string> Vampire = new HashSet<string> { "vampire" };

    /// <summary>A world with every field set, a hero on a journey beside Greenwatch.</summary>
    static WorldState Sound => LibraryRecordLayoutTests.Fighting.World!;

    static Continent With(Action<TestWorld> change)
    {
        using var world = new TestWorld();
        change(world);
        return new Continent(WorldTables.Load(world.Data));
    }

    static readonly Lazy<Continent> Isles = new(() => With(WorldModTests.PutOver));

    static IEnumerable<string> Problems(WorldState world) => RecordChecks.Check(world).Select(p => p.ToString());

    [Fact]
    public void TheWorldIsARecordOfItsOwnWithHelpAndNoEntryOfAMod()
    {
        foreach (var (type, name, version) in new[] { (typeof(WorldState), "world.state", 2), (typeof(WorldCarriage), "world.carriage", 1) })
        {
            var shape = RecordShape.Of(type);
            Assert.Equal((name, version, false), (shape.Name, shape.Version, shape.IsPackKind));
            Assert.All(shape.Fields, f => Assert.False(string.IsNullOrEmpty(f.Help)));
        }
        Assert.Equal(["Seed", "Minute", "TimeSpeed", "Region", "Position", "OnContinent", "Destination", "Route", "Entered", "Caravans", "Carriage", "Km", "CaravanTrips", "BoatTrips", "LastRestKm"],
            RecordShape.Of<WorldState>().Fields.Select(f => f.Name));
        // The seed's every bit, in both forms; and lists are compared by what is in them.
        var all = Sound with { Seed = ulong.MaxValue };
        Assert.Equal(all, RecordSerializer.FromJson<WorldState>(RecordSerializer.ToJson(all)));
        Assert.Equal(all, RecordSerializer.FromBinary<WorldState>(RecordSerializer.ToBinary(all)));
        Assert.Equal(all.GetHashCode(), RecordSerializer.FromBinary<WorldState>(RecordSerializer.ToBinary(all)).GetHashCode());
        WorldState[] others =
        [
            all with { Seed = 1 }, all with { Minute = 1 }, all with { TimeSpeed = 1 }, all with { Region = "alder-vale" }, all with { Position = null }, all with { OnContinent = null },
            all with { Destination = null }, all with { Route = [new(1, 2)] }, all with { Entered = [] }, all with { Caravans = [] }, all with { Carriage = null }, all with { Km = 1 },
            all with { CaravanTrips = 9 }, all with { BoatTrips = 9 }, all with { LastRestKm = null }, all with { LastRestKm = 1 },
        ];
        Assert.All(others, other => Assert.NotEqual(all, other));
    }

    /// <summary>Version 1 (GM4's) keeps all of it; the hero never rested (GM6-202).</summary>
    [Fact]
    public void Version1UpgradesWithEverythingKeptAndNoRest()
    {
        var old = LibraryRecordLayoutTests.Travelling.World!;
        Assert.Equal(old, new WorldState.V1
        {
            Seed = old.Seed, Minute = old.Minute, TimeSpeed = old.TimeSpeed, Region = old.Region, Position = old.Position, OnContinent = old.OnContinent, Destination = old.Destination, Route = old.Route,
            Entered = old.Entered, Caravans = old.Caravans, Carriage = old.Carriage, Km = old.Km, CaravanTrips = old.CaravanTrips, BoatTrips = old.BoatTrips,
        }.Upgrade());
        Assert.Null(old.LastRestKm);
        foreach (var form in new[] { ".rec", ".json" })
        {
            Assert.Contains(("world.state", 1), LibraryRecords.Table("save.game", "ser-alrik-travelling", form));
            Assert.Equal(old, ((SaveGame)LibraryRecords.Load("save.game", "ser-alrik-travelling", form)).World);
        }
        // A field it left out had a new hero's value, and has it still.
        Assert.Equal(new WorldState(), RecordSerializer.FromJson<WorldState>("{ \"$types\": { \"world.state\": 1 } }"));
    }

    /// <summary>A night's rest ends the journey, whichever way it goes, and the kilometres since it are counted from there.</summary>
    [Fact]
    public void ARestEndsTheJourneyAndIsRemembered()
    {
        var rested = Sound.Rested();
        Assert.Equal(Sound with { Destination = null, Route = [], LastRestKm = Sound.Km }, rested);
        Assert.Empty(Problems(rested));
        Assert.Same(rested, rested.Corrected(World));
        Assert.Equal(0, WorldState.New(World, 7).Rested().LastRestKm);
        Assert.Null(WorldState.New(World, 7).LastRestKm);
        // Farther on, and a night again.
        Assert.Equal(500, (rested with { Km = 500 }).Rested().LastRestKm);
    }

    [Fact]
    public void ANewHeroStartsInAlderkeepAtEightOnTheFirstDay()
    {
        Assert.Equal(new WorldState
        {
            Seed = 7, Minute = 480, TimeSpeed = 1, Region = "alder-vale", Position = new(420, 490), OnContinent = new(588, 686), Entered = ["alder-vale"], Caravans = ["alderkeep"],
        }, WorldState.New(World, 7));
        Assert.Empty(Problems(WorldState.New(World, 7)));
        // Where and when is the continent's to say.
        var other = With(w => w.Write(WorldNames.Continent, World.Record with { StartRegion = "sunward-coast", StartMinute = 600 }));
        var hero = WorldState.New(other, 8);
        Assert.Equal((8UL, 600.0, "sunward-coast", new WorldPoint(68, 500), 0), (hero.Seed, hero.Minute, hero.Region, hero.Position, hero.Caravans.Count));
        Assert.Equal(hero, new WorldState { Seed = 8, Minute = double.NaN }.Corrected(other));
    }

    [Fact]
    public void TheHeroPutSomewhereIsInThatRegionAndHasOpenedItsCityOnce()
    {
        var hero = WorldState.New(World, 7) with { Destination = new(1, 2), Route = [new(1, 2)] };
        WorldPoint PointOf(string region, double x, double y) => World.Region(region).ToContinent(new(x, y));
        var road = hero.At(World, PointOf("verdant-reach", 1532, 500));
        Assert.Equal(hero with { Region = "verdant-reach", Position = road.Position, OnContinent = PointOf("verdant-reach", 1532, 500), Entered = ["alder-vale", "verdant-reach"] }, road);
        Assert.True(WorldRoutes.Distance(road.Position!.Value, new(1532, 500)) < 1e-9);
        Assert.Equal(road.OnContinent, road.Standing());
        // Into the castle city, out of it and back: opened once. A town opens nothing.
        var city = road.At(World, PointOf("verdant-reach", 1300, 520));
        Assert.Equal(["alder-vale", "verdant-reach"], city.Entered);
        Assert.Equal(["alderkeep", "greenwatch"], city.Caravans);
        Assert.Equal(["alderkeep", "greenwatch"], city.At(World, PointOf("alder-vale", 420, 490)).At(World, PointOf("verdant-reach", 1300, 520)).Caravans);
        Assert.Equal(["alderkeep", "greenwatch"], city.At(World, PointOf("verdant-reach", 820, 420)).Caravans);
        Assert.Equal(["alder-vale", "verdant-reach"], city.At(World, PointOf("alder-vale", 420, 490)).Entered);
        // Nocturne Keep only for those it lets in, on opening too.
        var keep = PointOf("bloodstone-coast", 1240, 794);
        Assert.Equal(["alderkeep"], hero.At(World, keep).Caravans);
        Assert.Equal(["alderkeep", "nocturne-keep"], hero.At(World, keep, Vampire).Caravans);
        Assert.Equal(["alderkeep"], hero.At(World, keep).Corrected(World).Caravans);
        Assert.Equal(["alderkeep", "nocturne-keep"], hero.At(World, keep).Corrected(World, Vampire).Caravans);
    }

    [Fact]
    public void AWorldNeverCorrectedStandsNowhere() => Assert.Throws<InvalidOperationException>(() => (Sound with { OnContinent = null }).Standing());

    /// <summary>What is sound stays the very same world, byte for byte in both forms.</summary>
    [Fact]
    public void ASoundWorldIsLeftAsItIs()
    {
        foreach (var world in new[] { Sound, Sound with { Carriage = new() { ParkedAt = "seabridge" } }, WorldState.New(World, 7) })
        {
            Assert.Same(world, world.Corrected(World));
            Assert.Empty(Problems(world));
            byte[] binary = RecordSerializer.ToBinary(world), json = RecordSerializer.ToJsonUtf8(typeof(WorldState), world);
            Assert.Equal(binary, RecordSerializer.ToBinary(RecordSerializer.FromBinary<WorldState>(binary).Corrected(World)));
            Assert.Equal(json, RecordSerializer.ToJsonUtf8(typeof(WorldState), RecordSerializer.FromJson<WorldState>(System.Text.Encoding.UTF8.GetString(json)).Corrected(World)));
        }
        // Wherever a hero is put, opening the save changes nothing: on the grid of the whole land, a point in 400 C.
        var points = 0;
        for (var x = -7000.0; x < 11000; x += 397)
            for (var y = -4000.0; y < 12000; y += 397)
                if (World.GroundAt(new(x, y)).Passable)
                {
                    var hero = Sound.At(World, new(x, y));
                    Assert.Same(hero, hero.Corrected(World));
                    points++;
                }
        Assert.InRange(points, 400, 600);
    }

    /// <summary>Each field left out of the file: a new hero's value, or what follows from the rest.</summary>
    [Fact]
    public void AFieldLeftOutHasANewHerosValue()
    {
        var start = World.Region("verdant-reach").Record.Start;
        var expected = new Dictionary<string, WorldState>
        {
            ["seed"] = Sound with { Seed = 0 },
            ["minute"] = Sound with { Minute = 480 },
            ["timeSpeed"] = Sound with { TimeSpeed = 1 },
            // Without the region the place on the continent says where: the same spot, but for the last digits.
            ["region"] = Sound,
            ["position"] = Sound with { Position = start, OnContinent = World.Region("verdant-reach").ToContinent(start) },
            ["onContinent"] = Sound,
            ["destination"] = Sound with { Destination = null, Route = [] },
            ["route"] = Sound with { Route = [Sound.Destination!.Value] },
            ["entered"] = Sound with { Entered = ["verdant-reach"] },
            ["caravans"] = Sound with { Caravans = ["greenwatch"] },
            ["carriage"] = Sound with { Carriage = null },
            // (Nobody rested farther on than they have come.)
            ["km"] = Sound with { Km = 0, LastRestKm = 0 },
            ["caravanTrips"] = Sound with { CaravanTrips = 0 },
            ["boatTrips"] = Sound with { BoatTrips = 0 },
            ["lastRestKm"] = Sound with { LastRestKm = null },
        };
        var whole = JsonNode.Parse(RecordSerializer.ToJson(Sound))!.AsObject();
        Assert.Equal(whole.Select(f => f.Key).Where(k => k != "$types").Order(), expected.Keys.Order());
        foreach (var (field, world) in expected)
        {
            var without = whole.DeepClone().AsObject();
            without.Remove(field);
            var read = RecordSerializer.FromJson<WorldState>(without.ToJsonString()).Corrected(World);
            if (field == "region")
            {
                Assert.True(WorldRoutes.Distance(read.Position!.Value, world.Position!.Value) < 1e-9);
                read = read with { Position = world.Position, OnContinent = world.OnContinent };
            }
            Assert.Equal((field, world), (field, read));
        }
        Assert.Equal(new WorldState { Region = "alder-vale", Position = new(420, 490), OnContinent = new(588, 686), Entered = ["alder-vale"], Caravans = ["alderkeep"] },
            RecordSerializer.FromJson<WorldState>("{ \"$types\": { \"world.state\": 1 } }").Corrected(World));
    }

    /// <summary>What is out of range, or no number: the rest of the world stays.</summary>
    [Fact]
    public void WhatIsOutOfRangeIsHeldAndTheRestStays()
    {
        void Is(WorldState expected, WorldState broken) => Assert.Equal(expected, broken.Corrected(World));
        Is(Sound with { CaravanTrips = 0, BoatTrips = 0 }, Sound with { CaravanTrips = -1, BoatTrips = int.MinValue });
        Is(Sound with { Km = 0, LastRestKm = 0 }, Sound with { Km = double.PositiveInfinity });
        Is(Sound with { LastRestKm = null }, Sound with { LastRestKm = double.NaN });
        Is(Sound with { LastRestKm = null }, Sound with { LastRestKm = double.PositiveInfinity });
        Is(Sound with { LastRestKm = 0 }, Sound with { LastRestKm = -5 });
        Is(Sound with { LastRestKm = Sound.Km }, Sound with { LastRestKm = Sound.Km + 1 });
        Is(Sound with { Minute = 480 }, Sound with { Minute = double.NegativeInfinity });
        Is(Sound with { TimeSpeed = 1 }, Sound with { TimeSpeed = double.NaN });
        Is(Sound with { Destination = null, Route = [] }, Sound with { Destination = new(double.NaN, 5) });
        // A place that is no number: the region's start in that direction.
        var start = World.Region("verdant-reach").Record.Start;
        var half = (Sound with { Position = new(1300, double.PositiveInfinity) }).Corrected(World);
        Assert.Equal(new WorldPoint(1300, start.Y), half.Position);
        // A place on the continent that doesn't fit the region's is worked out again; one that is nowhere, in a region that isn't there: a new hero's.
        Is(Sound, Sound with { OnContinent = new(double.NaN, double.NaN) });
        Is(Sound, Sound with { OnContinent = new(0, 0) });
        var nowhere = (Sound with { Region = "no-such-region", Position = null, OnContinent = new(0, double.NaN) }).Corrected(World);
        Assert.Equal(("alder-vale", new WorldPoint(420, 490)), (nowhere.Region, nowhere.Position));
        // (The new hero's place is the continent's to say, not the first region's.)
        var other = With(w => w.Write(WorldNames.Continent, World.Record with { StartRegion = "sunward-coast" }));
        Assert.Equal("sunward-coast", (Sound with { Region = "no-such-region", OnContinent = new(0, double.NaN) }).Corrected(other).Region);
        // Past the region's map and its reach: held there, each way by its own size, before the ground is looked for.
        WorldState In(double x, double y) => (Sound with { Region = "alder-vale", Position = new(x, y) }).Corrected(World);
        double reach = World.Record.Reach;
        foreach (var (far, held, wide) in new (WorldPoint, WorldPoint, WorldPoint)[] { (new(420, 9000), new(420, 1000 + reach), new(420, 1600 + reach)), (new(9000, 490), new(1600 + reach, 490), new(1000 + reach, 490)) })
        {
            Assert.Equal(In(held.X, held.Y), In(far.X, far.Y));
            Assert.NotEqual(World.NearestGround(World.Region("alder-vale").ToContinent(wide)), In(far.X, far.Y).OnContinent);
        }
        // A way has at most 2,048 points of the saved ones, and always its end.
        IReadOnlyList<WorldPoint> Way(int points) => [.. Enumerable.Range(0, points - 1).Select(i => new WorldPoint(i, 5)), Sound.Destination!.Value];
        foreach (var points in new[] { 2, 2047, 2048 })
            Assert.Equal(Way(points), (Sound with { Route = Way(points) }).Corrected(World).Route);
        foreach (var points in new[] { 2049, 5000 })
            Assert.Equal([.. Way(6000).Take(2048), Sound.Destination!.Value], (Sound with { Route = Way(points) }).Corrected(World).Route);
        // The carriage waits only at a town with a boat.
        Assert.Null(World.Place("millhaven")!.Boat);
        foreach (var parked in new[] { "millhaven", "alderkeep", "no-such-port", "" })
            Is(Sound with { Carriage = new() }, Sound with { Carriage = new() { ParkedAt = parked } });
        // Farther off than any number is worth: still somewhere on firm ground.
        foreach (var far in new WorldPoint[] { new(1e300, -1e300), new(double.MaxValue, double.MaxValue), new(-1e9, 0) })
        {
            var hero = (Sound with { Region = "no-such-region", OnContinent = far }).Corrected(World);
            Assert.True(World.GroundAt(hero.Standing()).Passable);
            Assert.Equal(World.Region(hero.Region).Record.Start, hero.Position);
        }
    }

    /// <summary>On the border, where two regions are as near, the last digit doesn't take a hero into the other region.</summary>
    [Fact]
    public void AHeroOnTheBorderStaysInTheRegionTheyWereIn()
    {
        var (alder, verdant) = (World.Region("alder-vale"), World.Region("verdant-reach"));
        var border = new WorldPoint((verdant.X1 + alder.X0) / 2, 700);
        Assert.True(World.GroundAt(border).Passable);
        Assert.Equal(0, World.DistanceTo(alder, verdant, border), 12);
        foreach (var region in new[] { alder, verdant })
        {
            var hero = (Sound with { Region = region.Id, Position = region.ToLocal(border) }).Corrected(World);
            Assert.Equal((region.Id, region.ToLocal(border)), (hero.Region, hero.Position));
        }
        // A step over it they are.
        var over = (Sound with { Region = "alder-vale", Position = alder.ToLocal(new(border.X - 1, 700)) }).Corrected(World);
        Assert.Equal("verdant-reach", over.Region);
        Assert.True(WorldRoutes.Distance(new(border.X - 1, 700), over.Standing()) < 1e-9);
    }

    [Fact]
    public void TheNearestGroundIsThePointItselfOrTheFirstOnTheRings()
    {
        Assert.Equal(new WorldPoint(588, 686), World.NearestGround(new(588, 686)));
        // Out at sea with none within 1,200 C.
        Assert.False(World.GroundAt(new(-9000, -9000)).Passable);
        Assert.Null(World.NearestGround(new(-9000, -9000)));
        // The rings end at 1,200 C: straight west of the land's westernmost point there is ground from 1,195 off, none from 1,215.
        WorldPoint West(double x0, double x1, double y0, double y1, double step)
        {
            for (var x = x0; x < x1; x += step)
                for (var y = y0; y < y1; y += step)
                    if (World.GroundAt(new(x, y)).Passable)
                        return new(x, y);
            throw new InvalidOperationException("no ground");
        }
        var coarse = West(-20_000, 0, -10_000, 20_000, 20);
        var west = West(coarse.X - 20, coarse.X + 1, coarse.Y - 60, coarse.Y + 60, 0.5);
        Assert.Equal(1200, WorldRoutes.Distance(new(west.X - 1195, west.Y), World.NearestGround(new(west.X - 1195, west.Y))!.Value), 6);
        Assert.Null(World.NearestGround(new(west.X - 1215, west.Y)));
        // From a point in the water the ground found is about as near as there is any: none is nearer by more than a ring and the gap between two of its points.
        var asked = 0;
        foreach (var x in Enumerable.Range(0, 40).Select(i => 2300.0 + i * 13))
        {
            var sea = new WorldPoint(x, 760);
            if (World.GroundAt(sea).Passable)
                continue;
            asked++;
            var found = WorldRoutes.Distance(sea, World.NearestGround(sea)!.Value);
            for (var radius = 1.0; radius < found - 15; radius++)
                for (var k = 0; k < 360; k++)
                    Assert.False(World.GroundAt(new(x + Math.Cos(k * Math.PI / 180) * radius, 760 + Math.Sin(k * Math.PI / 180) * radius)).Passable, $"ground {radius} from {sea}, found {found} away");
        }
        Assert.InRange(asked, 5, 40);
    }

    // ---------- another world than the one the save was written in ----------

    /// <summary>A region that is elsewhere on the continent now takes the hero along: the place is kept in the region's own units.</summary>
    [Fact]
    public void ARegionThatMovesTakesTheHeroAlong()
    {
        var bloodstone = World.Region("bloodstone-coast").Record;
        var moved = With(w => w.Write("world/regions/bloodstone-coast", bloodstone with { Origin = new(bloodstone.Origin.X + 90, bloodstone.Origin.Y - 60) }));
        var hero = Sound.At(World, World.Region("bloodstone-coast").ToContinent(new(1000, 600)));
        var opened = hero.Corrected(moved);
        Assert.Equal(hero with { OnContinent = new(hero.OnContinent!.Value.X + 90, hero.OnContinent.Value.Y - 60) },
            opened with { OnContinent = new(Math.Round(opened.OnContinent!.Value.X, 9), Math.Round(opened.OnContinent.Value.Y, 9)) });
        Assert.Equal(moved.Region("bloodstone-coast").ToContinent(hero.Position!.Value), opened.Standing());
    }

    /// <summary>A mod with a region, a castle city, a town and a port is taken out: the save opens, and what the mod brought is gone from it.</summary>
    [Fact]
    public void AModsRegionTakenOutLeavesTheHeroOnTheNearestKnownGround()
    {
        var modded = Isles.Value;
        // On the causeway, a little off the Bloodstone Coast, in the mod's region.
        var (from, to) = (modded.Region("bloodstone-coast").ToContinent(new(900, 830)), modded.Region("ember-isles").ToContinent(new(400, 20)));
        WorldPoint On(double share) => new(from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share);
        var near = Enumerable.Range(1, 99).Select(i => On(i / 100.0)).First(p => modded.RegionAt(p).Id == "ember-isles");
        var saved = Sound with { Entered = ["alder-vale", "ember-isles"], Caravans = ["emberport", "alderkeep"], Carriage = new() { ParkedAt = "emberport" } };
        var far = saved.At(modded, modded.Region("ember-isles").ToContinent(new(400, 300)));
        Assert.Equal(("ember-isles", new WorldPoint(400, 300)), (far.Region, far.Position));
        // Too far out for any ground: the start of the region whose map is nearest.
        Assert.Null(World.NearestGround(far.Standing()));
        var home = World.RegionAt(far.Standing());
        var opened = far.Corrected(World);
        Assert.Equal((home.Id, home.Record.Start), (opened.Region, opened.Position));
        Assert.Equal(["alder-vale", home.Id], opened.Entered);
        Assert.Equal(["alderkeep"], opened.Caravans);
        // The carriage is back with the hero, not lost with its port.
        Assert.Equal(new WorldCarriage(), opened.Carriage);
        // The rest of the save is as it was.
        Assert.Equal(Sound, opened with { Region = Sound.Region, Position = Sound.Position, OnContinent = Sound.OnContinent, Entered = Sound.Entered, Caravans = Sound.Caravans, Carriage = Sound.Carriage });
        // Nearer to the shore: the nearest ground there is, not a region's start.
        var off = new WorldPoint(near.X, near.Y);
        for (var share = 0.0; World.NearestGround(off) is null; share += 0.01)
            off = new(near.X + (from.X - near.X) * share, near.Y + (from.Y - near.Y) * share);
        Assert.False(World.GroundAt(off).Passable);
        var ashore = (saved with { Region = "ember-isles", Position = new(1, 1), OnContinent = off }).Corrected(World);
        Assert.True(WorldRoutes.Distance(World.NearestGround(off)!.Value, ashore.Standing()) < 1e-9);
        Assert.Equal("bloodstone-coast", ashore.Region);
        Assert.True(World.GroundAt(ashore.Standing()).Passable);
        // On ground that is still there the hero doesn't move, whatever region it is now.
        var kept = (saved with { Region = "ember-isles", Position = new(1, 1), OnContinent = new(588, 686) }).Corrected(World);
        Assert.Equal(("alder-vale", new WorldPoint(588, 686)), (kept.Region, kept.OnContinent));
    }

    /// <summary>The order two mods are mounted in doesn't show in a save opened with both.</summary>
    [Fact]
    public void TheModsOrderDoesntShow()
    {
        using TestWorld one = new(), two = new();
        WorldModTests.PutOver(one);
        // A second mod with the same order number for its region, a castle city there and a boat.
        var isles = one.Data.Load<WorldRegion>("world/regions/ember-isles");
        var land = one.Data.Load<WorldLand>("world/land/ember-isles");
        two.Write("world/land/frost-isles", new WorldLand { X0 = land.X0 - 4000, Y0 = land.Y0, Step = land.Step, Unit = land.Unit, Columns = land.Columns, Rows = land.Rows, Cells = land.Cells });
        two.Write("world/regions/frost-isles", isles with
        {
            Name = "Frost Isles", Origin = new(isles.Origin.X - 4000, isles.Origin.Y), Land = "frost-isles",
            Places = [new() { Id = "frostport", Name = "Frostport", At = new(400, 300), Kind = WorldNames.CastleCity, Boat = new() { Region = "sunward-coast", Place = "seabridge", Minutes = 60 } }],
        });
        Continent Of(params TestWorld[] mods)
        {
            using var data = new VirtualFileSystem([Mount.Pack(Path.Combine(TestPaths.Packs, "audio.pak")), Mount.Pack(Path.Combine(TestPaths.Packs, "world.pak")), .. mods.Select(m => Mount.Folder(m.Root))]);
            return new Continent(WorldTables.Load(data));
        }
        Continent first = Of(one, two), second = Of(two, one);
        Assert.Equal(first.Regions.Select(r => r.Id), second.Regions.Select(r => r.Id));
        var hero = (Sound with { Carriage = new() { ParkedAt = "frostport" } }).At(first, first.Region("ember-isles").ToContinent(new(400, 300))).At(first, first.Region("frost-isles").ToContinent(new(400, 300)));
        Assert.Equal(["alder-vale", "verdant-reach", "ember-isles", "frost-isles"], hero.Entered);
        Assert.Equal(["alderkeep", "greenwatch", "frostport"], hero.Caravans);
        Assert.Same(hero, hero.Corrected(first));
        Assert.Same(hero, hero.Corrected(second));
        // In the water between the isles too.
        var wet = hero with { Region = "frost-isles", Position = new(1200, 300) };
        Assert.False(first.GroundAt(first.Region("frost-isles").ToContinent(new(1200, 300))).Passable);
        Assert.Equal(wet.Corrected(first), wet.Corrected(second));
    }

    /// <summary>A region whose own start is no firm ground (one without content, put into the sea) doesn't keep a hero in the water.</summary>
    [Fact]
    public void ARegionWithoutGroundSendsTheHeroToTheStart()
    {
        var sea = With(w => w.Write("world/regions/far-sea", WorldModTests.Isles with { Name = "Far Sea", Origin = new(-20000, -20000), Uncharted = true, Land = null, Climate = null, Levels = null, Places = [], Roads = [], Lettering = [] }));
        var region = sea.Region("far-sea");
        Assert.False(sea.GroundAt(region.ToContinent(region.Record.Start)).Passable);
        foreach (var hero in new[] { Sound with { Region = "far-sea", Position = null }, Sound with { Region = "gone", OnContinent = region.ToContinent(new(100, 100)) } })
        {
            var opened = hero.Corrected(sea);
            Assert.Equal(("alder-vale", new WorldPoint(420, 490)), (opened.Region, opened.Position));
        }
    }

    // ---------- the journey ----------

    /// <summary>The way is walked as the hero travels now: with the carriage if they drive it, by their classes and what helps them along, over the regions they have entered.</summary>
    [Fact]
    public void AJourneyIsTakenUpAsTheHeroTravels()
    {
        var (routes, places) = (WorldRoutesTests.Routes, WorldRoutesOracleTests.Places(World));
        static IReadOnlySet<string> Entered(params string[] regions) => regions.ToHashSet();
        // Through the Great Alderwood, where no carriage drives (the oracle's journey): only the carriage they drive counts, not what is asked with.
        var hero = WorldState.New(World, 7) with { Destination = new(1100, 300), Route = [new(511, 298.2), new(1100, 300)] };
        var parked = hero with { Carriage = new() };
        var driving = hero with { Carriage = new() { On = true } };
        Assert.Same(hero, hero.Resumed(routes, new(Carriage: true)));
        Assert.Same(parked, parked.Resumed(routes, new(Carriage: true)));
        Assert.Equal(driving with { Route = [.. routes.Plan(hero.Standing(), new(1100, 300), new(new(Carriage: true), Entered: Entered("alder-vale")))!.Points] }, driving.Resumed(routes));
        Assert.NotEqual(hero.Route, driving.Resumed(routes).Route);
        // By carriage into Nocturne Keep, which only a Vampire may enter: no way for the others, and the journey ends.
        var way = routes.Plan(places["amberpost"], places["nocturne-keep"], new(new(Carriage: true), Vampire))!;
        var vampire = Sound.At(World, places["amberpost"]) with { Destination = places["nocturne-keep"], Route = [.. way.Points], Carriage = new() { On = true } };
        Assert.Same(vampire, vampire.Resumed(routes, classes: Vampire));
        var ended = vampire.Resumed(routes);
        Assert.Equal(vampire with { Destination = null, Route = [] }, ended);
        Assert.Same(ended, ended.Resumed(routes));
        // A way that can't be walked any more: the fastest for what helps them along and the regions they have entered.
        var spire = places["lakespire"];
        var stranger = WorldState.New(World, 7) with { Destination = spire, Route = [new(588, -7000), spire] };
        var known = stranger with { Entered = ["alder-vale", "starpit-plain", "stormwake-hills"] };
        var east = WorldState.New(World, 7) with { Destination = new(1540, 728), Route = [new(588, -7000), new(1540, 728)] };
        var swimmer = new TravelBonus(River: 30);
        foreach (var (world, bonus) in new[] { (stranger, default), (known, default), (east, default), (east, swimmer) })
            Assert.Equal(routes.Plan(world.Standing(), world.Destination!.Value, new(bonus, Entered: Entered([.. world.Entered])))!.Points, world.Resumed(routes, bonus).Route);
        Assert.NotEqual(stranger.Resumed(routes).Route, known.Resumed(routes).Route);
        Assert.NotEqual(east.Resumed(routes).Route, east.Resumed(routes, swimmer).Route);
    }

    [Fact]
    public void WhatNoRuleCanMakeIsRefusedWhenItIsSaved()
    {
        Assert.Empty(Problems(Sound));
        Assert.Equal(["time can't run at 3: 0.5, 1, 1.5 or 2 (at $.timeSpeed)"], Problems(Sound with { TimeSpeed = 3 }));
        Assert.Equal(["a way without a destination (at $.route)"], Problems(Sound with { Destination = null }));
        Assert.Equal(["a destination without a way (at $.route)"], Problems(Sound with { Route = [] }));
        Assert.Equal(["the carriage can't be driven while it waits at seabridge (at $.carriage.on)"], Problems(Sound with { Carriage = new() { On = true, ParkedAt = "seabridge" } }));
        Assert.Empty(Problems(Sound with { Carriage = new() { ParkedAt = "seabridge" } }));
        foreach (var broken in new[] { Sound with { Minute = -1 }, Sound with { Minute = 1e9 + 1 }, Sound with { Km = -1 }, Sound with { CaravanTrips = -1 }, Sound with { BoatTrips = -1 } })
            Assert.Single(Problems(broken));
    }

    /// <summary>The save's own correction hands the world on when it is given the continent, and leaves none as none: its seed is the opener's to draw.</summary>
    [Fact]
    public void TheSavesCorrectionCorrectsTheWorldWithTheContinent()
    {
        var broken = new SaveGame { Name = "Ser Alrik", World = Sound with { Minute = -5 } };
        Assert.Equal(broken with { World = Sound with { Minute = 0 } }, broken.Corrected(continent: World));
        Assert.Equal(broken, broken.Corrected());
        Assert.Null(new SaveGame { Name = "Ser Alrik" }.Corrected(continent: World).World);
    }
}
