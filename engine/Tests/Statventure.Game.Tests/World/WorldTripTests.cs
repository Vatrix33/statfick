using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The boat's and the caravans' trips (GM4 step C1), held to the ones the old game's map made (<c>world-hero-clock</c>) and paying to its
/// <c>spend</c> (<c>world-caravans</c>).
/// </summary>
public class WorldTripTests
{
    static Continent World => ContinentOracleTests.World;
    static WorldRoutes Routes => WorldRoutesOracleTests.Routes;
    static readonly Lazy<IReadOnlyDictionary<string, WorldPoint>> Places = new(() => WorldRoutesOracleTests.Places(World));

    // The one purse with a part of a coin counts as without it, there as here.
    static Purse PurseOf(JsonElement purse) =>
        new() { Silver = (int)purse.GetProperty("silver").GetDouble(), Gold = purse.GetProperty("gold").GetInt32(), Platinum = purse.GetProperty("platinum").GetInt32() };

    static WorldCarriage? CarriageOf(JsonElement carriage) => carriage.ValueKind != JsonValueKind.Object || !carriage.GetProperty("owned").GetBoolean() ? null
        : new() { On = carriage.GetProperty("active").GetBoolean(), ParkedAt = carriage.GetProperty("parkedAt").GetString() };

    /// <summary>The save a case begins with: the page's new hero with 5 HP and 3 Mana in a settlement, on a journey.</summary>
    static SaveGame Before(JsonElement input)
    {
        var world = new WorldState { Minute = input.GetProperty("clock").GetDouble(), Km = 12.5, Caravans = input.TryGetProperty("caravans", out var open) ? [.. open.EnumerateArray().Select(c => c.GetString()!)] : [] }
            .At(World, Places.Value[input.GetProperty("at").GetString()!]);
        var ahead = new WorldPoint(world.Standing().X + 56, world.Standing().Y);
        return new()
        {
            Hero = new() { Hp = input.GetProperty("hp").GetInt32(), Mana = 3, Purse = input.TryGetProperty("purse", out var purse) ? PurseOf(purse) : new() { Gold = 5 } },
            World = world with { Destination = ahead, Route = [ahead], Carriage = input.TryGetProperty("carriage", out var carriage) ? CarriageOf(carriage) : null },
        };
    }

    /// <summary>
    /// Every trip of the oracle: whether there is one and whether the hero may go, its hours, its picture's length, and the hero and the world after it. The one
    /// difference: the fare is still in the purse while the picture is shown (GM4-28).
    /// </summary>
    [Theory]
    [InlineData("caravan", 4, 11)]
    [InlineData("boat", 7, 2)]
    public void TheTripsAreTheOldOnes(string kind, int made, int none)
    {
        foreach (var (input, output) in WorldOracle.Cases("world-hero-clock", kind))
        {
            var save = Before(input);
            var clock = new WorldClock(World, () => false);
            var go = input.TryGetProperty("go", out var to) ? to.GetString()! : save.World!.Caravans.FirstOrDefault(c => c != input.GetProperty("at").GetString()) ?? "greenwatch";
            var trip = kind == "boat" ? WorldTrip.ByBoat(World, save.World!) : WorldTrip.ByCaravan(World, Routes, save.World!, go);
            if (!output.TryGetProperty("trip", out var old))
            {
                none--;
                // Only looked at there, or the button isn't shown or doesn't work.
                if (!output.GetProperty("works").GetBoolean())
                    Assert.False(trip != null && clock.Board(save, trip), input.ToString());
                continue;
            }
            made--;
            Assert.NotNull(trip);
            Assert.Equal((old.GetProperty("minutes").GetDouble(), old.GetProperty("duration").GetDouble()), (trip.Minutes, trip.Seconds * 1000), new Close());
            Assert.True(clock.Board(save, trip));
            Assert.Equal((output.GetProperty("during").GetProperty("clock").GetDouble(), save.World), (clock.Now(save).Minute, clock.Now(save)));

            var step = clock.Stop(save);
            var after = step.Into(save, SheetContext.Plain);
            var then = output.GetProperty("after");
            Assert.True(step is { SaveDue: true, Arrived: true });
            Assert.Equal(PurseOf(then.GetProperty("purse")), after.Hero.Purse);
            Assert.Equal((then.GetProperty("hp").GetInt32(), then.GetProperty("mana").GetInt32()), (after.Hero.Hp, after.Hero.Mana));
            var region = World.Region(OldWorldConverter.IdOf(then.GetProperty("region").GetString()!));
            var place = new WorldPoint(then.GetProperty("position").GetProperty("x").GetDouble(), then.GetProperty("position").GetProperty("y").GetDouble());
            Assert.Equal(new WorldState
            {
                Minute = then.GetProperty("clock").GetDouble(), Region = region.Id, Position = place, OnContinent = region.ToContinent(place), Km = then.GetProperty("km").GetDouble(),
                Entered = [.. then.GetProperty("entered").EnumerateArray().Select(r => OldWorldConverter.IdOf(r.GetString()!))], Caravans = [.. then.GetProperty("caravans").EnumerateArray().Select(c => c.GetString()!)],
                Carriage = CarriageOf(then.GetProperty("carriage")), BoatTrips = kind == "boat" ? 1 : 0, CaravanTrips = kind == "boat" ? 0 : 1,
            }, after.World);
        }
        Assert.Equal((0, 0), (made, none));
    }

    sealed class Close : IEqualityComparer<(double, double)>
    {
        public bool Equals((double, double) a, (double, double) b) => a.Item1 == b.Item1 && Math.Abs(a.Item2 - b.Item2) < 1e-9;
        public int GetHashCode((double, double) value) => 0;
    }

    [Fact]
    public void PayingIsTheOldSpend()
    {
        var (paid, refused) = (0, 0);
        foreach (var (input, output) in WorldOracle.Cases("world-caravans", "spend"))
        {
            var left = ShopRules.Spend(PurseOf(input.GetProperty("purse")), OldGameReference.Number(input.GetProperty("price")));
            Assert.Equal((input.ToString(), output.ValueKind == JsonValueKind.Null ? null : PurseOf(output)), (input.ToString(), left));
            _ = left == null ? refused++ : paid++;
        }
        Assert.Equal(16, paid + refused);
        Assert.InRange(refused, 3, 13);
    }

    static WorldState In(string place, params string[] caravans) => new WorldState { Caravans = caravans }.At(World, Places.Value[place]);

    /// <summary>A trip begins where the hero stands: in the port, in the castle city, and only to a city that is open and lets them in.</summary>
    [Fact]
    public void ATripBeginsWhereTheHeroStands()
    {
        var boat = WorldTrip.ByBoat(World, In("seabridge"))!;
        Assert.Equal((WorldTripKind.Boat, "seabridge", "cinder-isle", "emberhaven", 756.0, 0.0, 5.0), (boat.Kind, boat.From, boat.Region.Id, boat.Place.Id, boat.Minutes, boat.Fare, boat.Seconds));
        Assert.Null(WorldTrip.ByBoat(World, In("alderkeep")));
        // Beside the port, out of the town.
        var (x, y) = Places.Value["seabridge"];
        Assert.Null(WorldTrip.ByBoat(World, new WorldState().At(World, new(x - 100, y))));

        var road = WorldTrip.ByCaravan(World, Routes, In("alderkeep", "greenwatch"), "greenwatch")!;
        Assert.Equal((WorldTripKind.Caravan, "alderkeep", "verdant-reach", "greenwatch", 342.0, 240.0), (road.Kind, road.From, road.Region.Id, road.Place.Id, road.Minutes, road.Fare));
        Assert.Same(Routes.Caravan("alderkeep", "greenwatch"), road.Road);
        foreach (var (at, open, to) in new (string, string[], string)[] { ("alderkeep", [], "greenwatch"), ("millhaven", ["alderkeep", "greenwatch"], "greenwatch"), ("alderkeep", ["greenwatch"], "alderkeep"), ("alderkeep", ["nocturne-keep"], "nocturne-keep") })
            Assert.Null(WorldTrip.ByCaravan(World, Routes, In(at, open), to));
        IReadOnlySet<string> vampire = new HashSet<string> { "vampire" };
        var keep = WorldTrip.ByCaravan(World, Routes, In("alderkeep", "nocturne-keep"), "nocturne-keep", vampire)!;
        // Its door opens to them at the end too: its caravan isn't closed again.
        Assert.Equal(["alderkeep", "nocturne-keep"], keep.Made(World, In("alderkeep"), vampire).Caravans);
        Assert.Equal(["alderkeep"], keep.Made(World, In("alderkeep")).Caravans);
        Assert.Equal(8, WorldTrip.ByCaravan(World, Routes, In("nocturne-keep", "nocturne-keep", "ravenwatch"), "ravenwatch", vampire)?.Seconds ?? 8, 4.0);
    }

    /// <summary>The carriage stays where it can't go along, and is there when the hero comes back to it.</summary>
    [Fact]
    public void TheCarriageWaitsAtThePort()
    {
        WorldTrip there = WorldTrip.ByBoat(World, In("seabridge"))!, back = WorldTrip.ByBoat(World, In("emberhaven"))!;
        foreach (var (trip, before, after) in new (WorldTrip, WorldCarriage?, WorldCarriage?)[]
        {
            (there, null, null), (there, new(), new() { ParkedAt = "seabridge" }), (there, new() { On = true }, new() { ParkedAt = "seabridge" }),
            (back, null, null), (back, new() { ParkedAt = "seabridge" }, new()), (back, new() { ParkedAt = "westport" }, new() { ParkedAt = "westport" }),
            // One that waits at another port isn't brought along (the old game's jumped to this one; it has no second port).
            (there, new() { ParkedAt = "westport" }, new() { ParkedAt = "westport" }),
        })
            Assert.Equal(after, trip.Made(World, In(trip.From) with { Carriage = before }).Carriage);
        // By caravan it comes along.
        var road = WorldTrip.ByCaravan(World, Routes, In("alderkeep", "greenwatch"), "greenwatch")!;
        Assert.Equal(new() { On = true }, road.Made(World, In("alderkeep") with { Carriage = new() { On = true } }).Carriage);
    }
}
