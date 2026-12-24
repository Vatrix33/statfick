namespace Statventure.Game.Data.World;

/// <summary>What a trip is made by.</summary>
public enum WorldTripKind : byte { Boat, Caravan }

/// <summary>
/// A trip by boat or caravan the hero can take from where they stand (GM4 step C1; the old <c>travelByBoat</c> and <c>travelByCaravan</c>).
/// Its picture takes a few seconds; the fare, the hours and the place change together at its end (GM4-28), so there is nothing between
/// "not left" and "there" that a save could hold.
/// </summary>
public sealed record WorldTrip
{
    WorldTrip() { }

    public required WorldTripKind Kind { get; init; }

    /// <summary>The id of the settlement it leaves.</summary>
    public required string From { get; init; }

    /// <summary>The region and the settlement it goes to.</summary>
    public required ContinentRegion Region { get; init; }

    /// <inheritdoc cref="Region"/>
    public required WorldPlace Place { get; init; }

    /// <summary>How long it takes.</summary>
    public required double Minutes { get; init; }

    /// <summary>What it costs, in silver; a boat nothing.</summary>
    public double Fare { get; init; }

    /// <summary>The caravan's trip with its way and km; null for a boat.</summary>
    public WorldCaravanTrip? Road { get; init; }

    /// <summary>How long its picture takes, in real seconds: 5 for a boat, 4 to 8 for a caravan, by its km (W14).</summary>
    public double Seconds => Road is { } road ? 4 + 4 * Math.Clamp((road.Km - 110) / (1550 - 110), 0, 1) : 5;

    /// <summary>The boat's trip from the port the hero stands in; null where none sails.</summary>
    public static WorldTrip? ByBoat(Continent continent, WorldState world, IReadOnlySet<string>? classes = null)
    {
        if (TownAt(continent, world, classes) is not { Boat: { } boat } port || continent.Find(boat.Region) is not { } region || region.Record.Places.FirstOrDefault(p => p.Id == boat.Place) is not { } place)
            return null;
        return new() { Kind = WorldTripKind.Boat, From = port.Id, Region = region, Place = place, Minutes = boat.Minutes };
    }

    /// <summary>The caravan's trip from the castle city the hero stands in to another one, by its id; null where it doesn't go (<see cref="WorldRoutes.Caravans"/>).</summary>
    public static WorldTrip? ByCaravan(Continent continent, WorldRoutes routes, WorldState world, string to, IReadOnlySet<string>? classes = null) =>
        TownAt(continent, world, classes) is { } city && routes.Caravans(world.Caravans, city.Id, classes).FirstOrDefault(t => t.To == to) is { } road
            ? new() { Kind = WorldTripKind.Caravan, From = city.Id, Region = road.Region, Place = road.Place, Minutes = road.Minutes, Fare = road.Fare, Road = road } : null;

    /// <summary>
    /// The world once the trip is made: later by its minutes, the hero in the settlement and on no journey any more, one more trip counted, no km.
    /// The carriage waits at the port when the boat goes where it can't drive, and is with the hero again when they sail back to it.
    /// </summary>
    public WorldState Made(Continent continent, WorldState world, IReadOnlySet<string>? classes = null)
    {
        var there = (world with { Minute = Math.Min(WorldState.LastMinute, world.Minute + Minutes), Destination = null, Route = [] }).At(continent, Region.ToContinent(Place.At), classes);
        return Kind == WorldTripKind.Caravan ? there with { CaravanTrips = there.CaravanTrips + 1 }
            : there with { BoatTrips = there.BoatTrips + 1, Carriage = there.Carriage is { } carriage ? Waiting(carriage) : null };
    }

    // One that waits at another port stays there.
    WorldCarriage Waiting(WorldCarriage carriage) => Region.Record.CarriageBarred != null ? new() { ParkedAt = carriage.ParkedAt ?? From }
        : carriage.ParkedAt == Place.Id ? new() : carriage;

    static WorldPlace? TownAt(Continent continent, WorldState world, IReadOnlySet<string>? classes) =>
        continent.GroundAt(world.Standing(), default, classes) is { Zone.Kind: ContinentZoneKind.Town } ground ? ground.Place : null;
}
