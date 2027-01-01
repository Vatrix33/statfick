using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// The hero's world in the save (record <c>world.state</c>, GM4 step B3; Docs/Game/World.md, "The save (B3)"; the old
/// <c>worldState</c> without the guild and the encounters, which GM10 and GM11 add): the minute, the place, the journey, the
/// regions and caravans the hero has opened, the carriage and the weather's seed. The season, the date and the weather follow
/// from the minute and the seed and aren't saved. Never changed in place; <see cref="Corrected"/> before it is first used.
/// <para>A later milestone's part is a field of its own, null until something is in it, with a new version
/// (World.md, "How it works", B3, says how): version 2 (GM6) has the kilometres at the last rest.</para>
/// </summary>
[NotAPackKind]
[Help("Where a character is in the world and when: the time, the place, the journey, what they have opened, and the weather's seed.")]
[Record("world.state", 2)]
public sealed record WorldState
{
    /// <summary>The last minute there is (the old bound).</summary>
    public const double LastMinute = 1e9;

    /// <summary>The most points of a way an opened save keeps, the end apart (the old bound).</summary>
    public const int MostPoints = 2048;

    /// <summary>The speeds time can run at (the four buttons under the map's clock).</summary>
    public static IReadOnlyList<double> TimeSpeeds { get; } = [0.5, 1, 1.5, 2];

    /// <summary>The weather's seed: with the minute it gives the same weather at every opening.</summary>
    [Field(1)] [Help("The number this world's weather is worked out from, drawn once when the world is made.")] public ulong Seed { get; init; }

    [Field(2)] [Help("The time, in minutes from the first midnight (480: 08:00 on the first day).")] [Unit("min")] [Limits(0, LastMinute)] public double Minute { get; init; } = 480;

    [Field(3)] [Help("How fast time runs: 0.5, 1, 1.5 or 2.")] public double TimeSpeed { get; init; } = 1;

    [Field(4)] [Help("The id of the region the hero is in.")] public string Region { get; init; } = "";

    /// <summary>Where in the region, in its own units, so a region that moves on the continent takes the hero along.</summary>
    [Field(5)] [Help("Where the hero is, in the region's own units (not set: at its starting point).")] public WorldPoint? Position { get; init; }

    /// <summary>The same place in the continent's units: what is left of it when the region is gone (a mod's, taken out).</summary>
    [Field(6)] [Help("The same place in the continent's units, for when the region is no longer there.")] public WorldPoint? OnContinent { get; init; }

    [Field(7)] [Help("Where the hero's journey goes, in the continent's units (not set: they aren't on one).")] public WorldPoint? Destination { get; init; }

    [Field(8)] [Help("The points still to go to one after the other, in the continent's units; the last is the destination.")] public IReadOnlyList<WorldPoint> Route { get; init; } = [];

    [Field(9)] [Help("The ids of the regions the hero has been in, in the order they came there.")] public IReadOnlyList<string> Entered { get; init; } = [];

    [Field(10)] [Help("The ids of the castle cities whose caravan is open to the hero, in the order they came there.")] public IReadOnlyList<string> Caravans { get; init; } = [];

    [Field(11)] [Help("The hero's horse carriage (not set: they own none).")] public WorldCarriage? Carriage { get; init; }

    [Field(12)] [Help("How far the hero has travelled on foot and by their own carriage.")] [Unit("km")] [Limits(0, double.PositiveInfinity)] public double Km { get; init; }

    [Field(13)] [Help("How many caravan trips the hero has made.")] [Limits(0, double.PositiveInfinity)] public int CaravanTrips { get; init; }

    [Field(14)] [Help("How many boat trips the hero has made.")] [Limits(0, double.PositiveInfinity)] public int BoatTrips { get; init; }

    /// <summary>Of <see cref="Km"/>: what the classes that count the way since the last rest go by (GM8); null: the hero never rested.</summary>
    [Field(15)] [Help("How far the hero had travelled as they last rested or camped (not set: they never did).")] [Unit("km")] [Limits(0, double.PositiveInfinity)] public double? LastRestKm { get; init; }

    public bool Equals(WorldState? other) =>
        other is not null && Seed == other.Seed && Minute.Equals(other.Minute) && TimeSpeed.Equals(other.TimeSpeed) && Region == other.Region && Position == other.Position
            && OnContinent == other.OnContinent && Destination == other.Destination && Route.SequenceEqual(other.Route) && Entered.SequenceEqual(other.Entered)
            && Caravans.SequenceEqual(other.Caravans) && Carriage == other.Carriage && Km.Equals(other.Km) && CaravanTrips == other.CaravanTrips && BoatTrips == other.BoatTrips
            && LastRestKm.Equals(other.LastRestKm);

    public override int GetHashCode() => HashCode.Combine(Seed, Minute, Region, Position, Destination, Route.Count);

    /// <summary>A new hero's world: the continent's first minute (08:00 on day 1) at the start of its first region, in Alderkeep.</summary>
    public static WorldState New(Continent continent, ulong seed)
    {
        var start = continent.Region(continent.Record.StartRegion);
        return new WorldState { Seed = seed, Minute = continent.Record.StartMinute }.In(continent, start, start.Record.Start, null);
    }

    /// <summary>Where the hero stands, in the continent's units.</summary>
    /// <exception cref="InvalidOperationException">The world was never <see cref="Corrected"/>.</exception>
    public WorldPoint Standing() => OnContinent ?? throw new InvalidOperationException("a saved world is corrected before it is used");

    /// <summary>
    /// The hero put at a point of the continent (the old <c>placeAt</c>): the region follows from it and counts as entered, and the caravan
    /// of a castle city that lets them in is open from then on. The journey stays as it is.
    /// </summary>
    /// <param name="continent">The continent.</param>
    /// <param name="point">The point, in the continent's units.</param>
    /// <param name="classes">The ids of the hero's classes, for the settlements that let in only one; null: none.</param>
    public WorldState At(Continent continent, WorldPoint point, IReadOnlySet<string>? classes = null)
    {
        var region = continent.RegionAt(point);
        return In(continent, region, region.ToLocal(point), classes);
    }

    WorldState In(Continent continent, ContinentRegion region, WorldPoint local, IReadOnlySet<string>? classes)
    {
        var ground = continent.GroundAt(region, local, default, classes);
        return this with
        {
            Region = region.Id, Position = local, OnContinent = region.ToContinent(local), Entered = With(Entered, region.Id),
            Caravans = ground is { Zone.Kind: ContinentZoneKind.Town, Place: { Kind: WorldNames.CastleCity } city } ? With(Caravans, city.Id) : Caravans,
        };
    }

    /// <summary>
    /// After a night at an inn or a camp: no journey any more, and the kilometres at the last rest are those of now (the old <c>rest</c> and
    /// <c>camp</c>, <c>map.js</c> 984–986 and 1026–1028). The hours are the clock's.
    /// </summary>
    public WorldState Rested() => this with { Destination = null, Route = [], LastRestKm = Km };

    static IReadOnlyList<string> With(IReadOnlyList<string> ids, string id) => ids.Contains(id) ? ids : [.. ids, id];

    /// <summary>
    /// The world as the game opens it, silently, as the old game's <c>normalize</c> did (the user's Q45 of GM2): what is out of range
    /// held or set to a new hero's, what names a region, a city or a port that isn't there (a mod's, taken out) left out, and
    /// a hero no longer on firm ground (another coast) put on the nearest. The same world when there is nothing to correct.
    /// The way of a journey is only tidied: whether it can still be walked is <see cref="Resumed"/>'s.
    /// </summary>
    public WorldState Corrected(Continent continent, IReadOnlySet<string>? classes = null)
    {
        WorldPoint? destination = Destination is { IsFinite: true } end ? end : null;
        var km = double.IsFinite(Km) ? Math.Max(0, Km) : 0;
        var corrected = (this with
        {
            Minute = double.IsFinite(Minute) ? Math.Clamp(Minute, 0, LastMinute) : continent.Record.StartMinute,
            TimeSpeed = TimeSpeeds.Contains(TimeSpeed) ? TimeSpeed : 1,
            Entered = [.. Entered.Where(id => continent.Find(id) != null).Distinct()],
            Caravans = [.. Caravans.Where(id => continent.Place(id)?.Kind == WorldNames.CastleCity).Distinct()],
            Carriage = Carriage?.Corrected(continent),
            Km = km,
            // Nobody rested farther on than they have come.
            LastRestKm = LastRestKm is { } rested && double.IsFinite(rested) ? Math.Clamp(rested, 0, km) : null,
            CaravanTrips = Math.Max(0, CaravanTrips),
            BoatTrips = Math.Max(0, BoatTrips),
            Destination = destination,
            Route = destination is { } to ? WayTo(to) : [],
        }).OnGround(continent, classes);
        return corrected == this ? this : corrected;
    }

    // The way's points that are points, up to the destination.
    List<WorldPoint> WayTo(WorldPoint destination)
    {
        List<WorldPoint> way = [.. Route.Where(p => p.IsFinite).Take(MostPoints)];
        if (way.Count == 0 || WorldRoutes.Distance(way[^1], destination) > WorldRoutes.Same)
            way.Add(destination);
        return way;
    }

    WorldState OnGround(Continent continent, IReadOnlySet<string>? classes)
    {
        var region = continent.Find(Region);
        var first = continent.Region(continent.Record.StartRegion);
        WorldPoint local = default, point;
        if (region == null && OnContinent is { IsFinite: true } left)
            point = left;
        else
        {
            region ??= first;
            var record = region.Record;
            double reach = continent.Record.Reach;
            double Held(double? value, double start, double size) => Math.Clamp(value is { } v && double.IsFinite(v) ? v : start, -reach, size + reach);
            local = new(Held(Position?.X, record.Start.X, record.Width), Held(Position?.Y, record.Start.Y, record.Height));
            point = region.ToContinent(local);
        }
        if (continent.NearestGround(point) is { } ground)
            // On the border the last digit of the sum doesn't move the hero over it.
            return ground == point && region != null && continent.DistanceTo(region, continent.RegionAt(point), point) < 1e-9 ? In(continent, region, local, classes) : At(continent, ground, classes);
        var home = region ?? continent.RegionAt(point);
        if (!continent.GroundAt(home.ToContinent(home.Record.Start)).Passable)
            home = first;
        return In(continent, home, home.Record.Start, classes);
    }

    /// <summary>
    /// The journey as the map takes it up when a save is opened (the old <c>restoreRoute</c>): the saved way while every line of it can still be
    /// walked, over whatever regions it goes; else the fastest there is now; and where no way leads there any more, none.
    /// </summary>
    /// <param name="routes">The planner.</param>
    /// <param name="bonus">What helps the hero along; whether the carriage is driven is taken from this world.</param>
    /// <param name="classes">The ids of the hero's classes; null: none.</param>
    public WorldState Resumed(WorldRoutes routes, TravelBonus bonus = default, IReadOnlySet<string>? classes = null)
    {
        if (Destination is not { } end)
            return this;
        var traveller = new WorldTraveller(bonus with { Carriage = Carriage is { On: true } }, classes, Entered.ToHashSet());
        if (routes.Along(Standing(), Route, traveller) != null)
            return this;
        return routes.Plan(Standing(), end, traveller) is { } way ? this with { Route = [.. way.Points] } : this with { Destination = null, Route = [] };
    }

    /// <summary>Version 1 (GM4 step B3): the world without the kilometres at the last rest.</summary>
    [Record("world.state", 1)]
    public sealed record V1
    {
        [Field(1)] public ulong Seed { get; init; }
        [Field(2)] public double Minute { get; init; } = 480;
        [Field(3)] public double TimeSpeed { get; init; } = 1;
        [Field(4)] public string Region { get; init; } = "";
        [Field(5)] public WorldPoint? Position { get; init; }
        [Field(6)] public WorldPoint? OnContinent { get; init; }
        [Field(7)] public WorldPoint? Destination { get; init; }
        [Field(8)] public IReadOnlyList<WorldPoint> Route { get; init; } = [];
        [Field(9)] public IReadOnlyList<string> Entered { get; init; } = [];
        [Field(10)] public IReadOnlyList<string> Caravans { get; init; } = [];
        [Field(11)] public WorldCarriage? Carriage { get; init; }
        [Field(12)] public double Km { get; init; }
        [Field(13)] public int CaravanTrips { get; init; }
        [Field(14)] public int BoatTrips { get; init; }

        /// <summary>Every field kept; no rest yet (nobody could take one before).</summary>
        public WorldState Upgrade() => new()
        {
            Seed = Seed, Minute = Minute, TimeSpeed = TimeSpeed, Region = Region, Position = Position, OnContinent = OnContinent, Destination = Destination, Route = Route,
            Entered = Entered, Caravans = Caravans, Carriage = Carriage, Km = Km, CaravanTrips = CaravanTrips, BoatTrips = BoatTrips,
        };
    }

    /// <summary>What a rule of the game can't have made: caught when a change is saved (an opened save is corrected first).</summary>
    [Check]
    static void Sound(WorldState world, CheckContext check)
    {
        if (!TimeSpeeds.Contains(world.TimeSpeed))
            check.Report(RecordPath.Root.Field(nameof(TimeSpeed)), FormattableString.Invariant($"time can't run at {world.TimeSpeed}: 0.5, 1, 1.5 or 2"));
        if (world.Destination is null ? world.Route.Count > 0 : world.Route.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Route)), world.Destination is null ? "a way without a destination" : "a destination without a way");
    }
}

/// <summary>The hero's horse carriage (record <c>world.carriage</c>): whether they drive it, and where it waits while they are on an island (the old <c>carriage</c>, there with <c>owned</c>).</summary>
[NotAPackKind]
[Help("A horse carriage somebody owns.")]
[Record("world.carriage", 1)]
public sealed record WorldCarriage
{
    [Field(1)] [Help("Whether it is driven.")] public bool On { get; init; }
    [Field(2)] [Help("The id of the port it waits at (not set: it is with its owner).")] public string? ParkedAt { get; init; }

    /// <summary>Never driven while it waits; back with its owner when the port it waited at isn't there any more.</summary>
    internal WorldCarriage Corrected(Continent continent) => string.IsNullOrEmpty(ParkedAt) ? this with { ParkedAt = null }
        : new() { ParkedAt = continent.Place(ParkedAt) is { Boat: not null } port ? port.Id : null };

    [Check]
    static void WaitsOrDrives(WorldCarriage carriage, CheckContext check)
    {
        if (carriage.On && carriage.ParkedAt != null)
            check.Report(RecordPath.Root.Field(nameof(On)), $"the carriage can't be driven while it waits at {carriage.ParkedAt}");
    }
}
