using System.Globalization;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.World;

namespace Statventure.Game.Screens.Map;

/// <summary>
/// Everything the map says (GM4 step B8; <c>old-game/scripts/map.js</c>), word for word as the old map said it, with every name, level and
/// refusal from the world's records. Changed on purpose: a region's levels for the Alder Vale too (W23), the light with the weather (GM4-29) and what
/// belongs to later milestones (<see cref="Instructions"/>, <see cref="Arrived"/>).
/// </summary>
static class MapTexts
{
    /// <summary>What the line below the map says until something happens.</summary>
    public const string Roads = "Roads are fastest; rivers, marsh, sand and volcanic slopes slow travel.";

    // ---------- Names ----------

    /// <summary>A name in the middle of a sentence (<see cref="WorldNames.Within"/>).</summary>
    public static string Within(string name) => WorldNames.Within(name);

    /// <summary>A region's name on the ground and in the caravan's list: "Verdant Reach" for "The Verdant Reach".</summary>
    public static string Short(string region) => WorldNames.HasArticle(region) ? region[4..] : region;

    /// <summary>A name painted on the ground: a landscape's in capitals, whatever its region writes (GM4-132); a water's as it is.</summary>
    public static string Lettering(WorldLettering name) => name.Water ? name.Text : name.Text.ToUpperInvariant();

    // ---------- The header ----------

    /// <summary>The line over the title: "STONEVEIL FOOTHILLS · LEVEL 10–20", the name alone for a region without levels.</summary>
    public static string Region(WorldRegion region) => region.Name.ToUpperInvariant() + (region.Levels is { } levels ? $" · LEVEL {Range(levels)}" : "");

    /// <summary>The light and, unless the sky is clear, the weather: "Dusk · Light Rain", "Dusk" (GM4-29).</summary>
    /// <param name="minute">The minute shown.</param>
    /// <param name="weather">The weather's name; null: a clear sky.</param>
    public static string Light(double minute, string? weather)
    {
        var light = WorldTime.LightOf(minute).Time.ToString();
        return weather is null ? light : $"{light} · {weather}";
    }

    // ---------- Where the hero stands ----------

    /// <summary>Where the hero is, and off the settlements how fast they go: "Alderkeep · Castle city", "On the road · 7 km/h", "Great Alderwood · 5 km/h".</summary>
    public static string Location(ContinentGround ground)
    {
        if (ground.Place is { } place)
            return ground.Zone.Kind == ContinentZoneKind.Town ? $"{place.Name} · {Kind(place)}" : place.Access?.Note is { Length: > 0 } note ? $"{place.Name} · {note}" : place.Name;
        var where = ground.Terrain switch
        {
            ContinentTerrain.Road => "On the road",
            ContinentTerrain.River => $"Crossing {Within(ground.River!)}",
            _ => ground.Shape?.PlaceName ?? ground.Zone.Wild?.PlaceName ?? ground.Zone.Wild?.Name ?? ground.Zone.Name,
        };
        return $"{where} · {JsValues.ToJsString(ground.Speed)} km/h";
    }

    /// <summary>What a settlement is: "Castle city", "Town".</summary>
    public static string Kind(WorldPlace place) => place.Kind == WorldNames.CastleCity ? "Castle city" : "Town";

    /// <summary>The levels of a zone's enemies: "Lv 10–15", "Safe" where there are none, "Unrated" where nothing is known.</summary>
    public static string Level(ContinentZone zone) => zone.Safe ? "Safe" : zone.Levels is { } levels ? $"Lv {Range(levels)}" : "Unrated";

    // ---------- The footer ----------

    /// <summary>
    /// What the player can do now. The old text also named resting at 0 HP ("Rest here if you are in a settlement.") and quest markers ("Click the map, a
    /// settlement, or a quest marker to travel."): they come back with GM6 and GM11, which bring what they speak of.
    /// </summary>
    /// <param name="stands">Whether a battle keeps the hero.</param>
    /// <param name="fallen">Whether they have no HP left.</param>
    /// <param name="journey">The way still to go; null: they are on no journey.</param>
    /// <param name="travelling">Whether they are going, not pausing.</param>
    /// <param name="minute">The minute now.</param>
    public static string Instructions(bool stands, bool fallen, WorldRoute? journey, bool travelling, double minute)
    {
        if (stands)
            return "Travel and resting are paused until combat ends.";
        if (fallen)
            return "You cannot travel at 0 HP.";
        if (journey is null)
            return "Click the map or a settlement to travel. Hold the left mouse button and move the cursor to steer.";
        var minutes = Math.Ceiling(journey.Minutes);
        return string.Create(CultureInfo.InvariantCulture,
            $"{(travelling ? "Travelling" : "Travel paused")} · Fastest route · {JsValues.ToFixed1(journey.Km)} km remaining · {Math.Floor(minutes / 60)}h {minutes % 60}m · Arrive {WorldTime.ClockOf(minute + minutes)}. Click to reroute, or hold the left mouse button to steer.");
    }

    /// <summary>The button that pauses the journey and takes it up again.</summary>
    public static string Pause(bool journey, bool travelling) => journey && !travelling ? "Resume travel" : "Pause travel";

    /// <summary>A road out of the region: "Along the road into the Verdant Reach to Greenwatch" (GM4-134; the old game wrote "into The Verdant Reach").</summary>
    public static string Road(WorldRegion region, WorldPlace town) => $"Along the road into {Within(region.Name)} to {Within(town.Name)}";

    // ---------- The boat ----------

    /// <summary>What the boat's button is for: "Sail to Emberhaven · 12.6 hours".</summary>
    public static string Boat(WorldTrip? boat) => boat is null ? "Reach a port to travel by boat" : $"Sail to {Within(boat.Place.Name)} · {JsValues.ToJsString(boat.Minutes / 60)} hours";

    public static string Sailing(string from, WorldTrip boat) => $"Sailing from {Within(from)} to {Within(boat.Place.Name)}…{Skip}";

    /// <param name="from">The port left.</param>
    /// <param name="boat">The trip made.</param>
    /// <param name="waits">Whether the hero's carriage stays behind at that port.</param>
    public static string Sailed(string from, WorldTrip boat, bool waits) =>
        $"Sailed from {Within(from)} to {Within(boat.Place.Name)} in {JsValues.ToJsString(boat.Minutes / 60)} hours.{(waits ? $" {CarriageWaits(from)}" : "")}";

    const string Skip = " (click or Esc to skip)";

    // ---------- The caravan ----------

    public const string CaravanFromCastles = "Caravans leave from castle cities";
    public const string CaravanNeedsAnother = "Visit another castle city to open a caravan route";
    public const string CaravanOpen = "Travel by caravan to another castle city you have visited";
    public const string CaravanNowhere = "No other caravan route is open yet.";
    public const string CaravanHint = "Point at a destination to see its road. The fare is paid when you set out.";
    public const string CaravanTooDear = "Not enough money for the fare";
    public const string CaravanUnpaid = "You cannot pay the fare.";

    /// <summary>A destination's facts: "Stormwake Hills · 232 km of road · 11.1 hours · 4 Gold · 64 Silver".</summary>
    public static string Caravan(WorldCaravanTrip trip)
    {
        var hours = trip.Minutes / 60;
        var takes = hours >= 24 ? $"{JsValues.ToFixed1(hours / 24)} days" : $"{JsValues.ToFixed1(hours)} hours";
        return $"{Short(trip.Region.Record.Name)} · {Km(trip.Km)} km of road · {takes} · {ShopRules.FormatPrice(trip.Fare)}";
    }

    public static string ByCaravan(string from, WorldTrip trip) => $"By caravan from {Within(from)} to {Within(trip.Place.Name)}…{Skip}";

    public static string TravelledByCaravan(string from, WorldTrip trip) =>
        $"Travelled by caravan from {Within(from)} to {Within(trip.Place.Name)}: {Km(trip.Road!.Km)} km in {JsValues.ToFixed1(trip.Minutes / 60)} hours for {ShopRules.FormatPrice(trip.Fare)}.";

    // ---------- The carriage ----------

    public const string CarriageUnowned = "Buy a horse carriage at a General Store";
    public const string CarriageIsOn = "Carriage on: twice as fast on roads, half again as fast on open land. Click to go on foot.";
    public const string CarriageIsOff = "Ride the carriage: twice as fast on roads, half again as fast on open land.";
    public const string CarriageTaken = "You ride the carriage.";
    public const string CarriageLeft = "The carriage is off; you go on foot.";
    public const string CarriageStaysOff = "No way a carriage can drive leads to your marker. The carriage stays off.";

    /// <param name="port">The name of the port it waits at.</param>
    public static string CarriageWaits(string port) => $"Your carriage waits at {Within(port)}.";

    /// <summary>The carriage switched itself off on ground it can't drive on.</summary>
    /// <param name="refusal">Why it can't (<see cref="ContinentGround.CarriageRefusal"/>).</param>
    public static string CarriageStopped(string refusal) => $"{refusal} The carriage is off; you go on on foot.";

    // ---------- The journey ----------

    public const string RouteSet = "Fastest route set. Click another point, or hold the left mouse button to steer.";
    public const string NowhereToGo = "Click anywhere on the map to begin travelling.";
    public const string Reached = "Destination reached.";

    /// <summary>"Arrived in Millhaven." The old text went on with "You can rest here.", which comes back with GM6's resting (GM4-P2).</summary>
    public static string Arrived(WorldPlace? place) => place is null ? Reached : $"Arrived in {Within(place.Name)}.";

    /// <summary>"Entered the Verdant Reach." (GM4-134; the old game wrote "Entered The Verdant Reach.").</summary>
    public static string Entered(WorldRegion region) => $"Entered {Within(region.Name)}.";

    /// <summary>Why one can't walk to a point in the water: on a region's map its sea or its lake, past every map the end of the land.</summary>
    public static string NoGround(Continent continent, WorldPoint point)
    {
        var region = continent.RegionAt(point);
        return region.Outside(point) > 0 ? "No way leads there: mountains or the sea." : region.Record.WaterRefusal ?? "The open sea is impassable on foot. Use a port to sail.";
    }

    /// <summary>Why no way leads to a point on land.</summary>
    /// <param name="carriage">Whether the hero drives the carriage.</param>
    public static string NoWay(bool carriage) =>
        carriage ? "No way a carriage can drive leads there. Switch the carriage off to walk." : "No road or path leads there from here. Use a port to sail.";

    // ---------- The scale bar ----------

    static readonly int[] Lengths = [1, 2, 5, 10, 20, 25, 50, 100, 200, 250, 500];

    /// <summary>The bar at a scale: the first length of 70 px or more, up to 500 km (the old one ended at 50, GM4-28).</summary>
    /// <param name="scale">The px a unit of the continent takes.</param>
    /// <param name="unitsPerKm">The continent's units in a km.</param>
    public static (int Km, int Px) ScaleBar(double scale, double unitsPerKm)
    {
        var km = Lengths.FirstOrDefault(length => length * unitsPerKm * scale >= 70, Lengths[^1]);
        return (km, (int)Math.Round(km * unitsPerKm * scale, MidpointRounding.AwayFromZero));
    }

    static string Range(WorldLevels levels) => string.Create(CultureInfo.InvariantCulture, $"{levels.Minimum}–{levels.Maximum}");
    static string Km(double km) => JsValues.ToJsString(Math.Round(km, MidpointRounding.AwayFromZero));
}
