namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// The weather's rules on the world's records (GM4 step A5's; Docs/Assets.md, "The world's records"): each of the rules' inputs from
/// the record that holds it, field by field.
/// </summary>
public static class WeatherRecords
{
    /// <summary>The rules over the game's world.</summary>
    /// <exception cref="ArgumentException">A record names something there isn't.</exception>
    public static WeatherRules Rules(WorldTables world)
    {
        var continent = world.Continent!;
        return new(Kinds(world), continent.Clear, Seasons(world), Regions(world), Wind(continent.Wind), continent.UnitsPerKm, new WeatherWorld(world));
    }

    public static IReadOnlyList<WeatherKind> Kinds(WorldTables world) => [.. world.Weather.Select(kind => Kind(kind.Key, kind.Value))];

    public static IReadOnlyList<WeatherSeason> Seasons(WorldTables world) => [.. world.Seasons.Select(season => new WeatherSeason(season.Key, season.Value.Days, season.Value.SnowLine))];

    /// <summary>The regions in their order, each with its map's rectangle on the continent and its climate.</summary>
    public static IReadOnlyList<WeatherRegion> Regions(WorldTables world)
    {
        var scale = world.Continent!.Scale;
        return
        [
            .. world.Regions.Select(entry =>
            {
                var (id, region) = entry;
                var box = WorldBox.Of(region, scale);
                var climate = region.Climate is not { } name ? null
                    : world.Climates.TryGetValue(name, out var record) ? Climate(record, region, scale) : throw new ArgumentException($"the region \"{id}\" has the climate \"{name}\", which isn't there");
                return new WeatherRegion(id, box.X0, box.Y0, box.X1, box.Y1, climate);
            }),
        ];
    }

    public static WeatherKind Kind(string id, WorldWeather kind) => new(id)
    {
        EasesTo = kind.EasesTo,
        Rank = kind.Rank,
        Order = kind.Order,
        Front = kind.Front is { } front ? new(front.RadiusLow, front.RadiusHigh, front.SpeedLow, front.SpeedHigh, front.LifeLow, front.LifeHigh) : null,
        Lasts = Lasts(kind.Lasts),
        Heights = [.. kind.Heights.Select(height => new WeatherHeight(height.Above, height.Becomes))],
        Elsewhere = kind.Elsewhere,
        RoadSpeed = kind.RoadSpeed,
        OffRoadSpeed = kind.OffRoadSpeed,
    };

    /// <summary>A region's climate; its sources' places lie in the region's units.</summary>
    public static WeatherClimate Climate(WorldClimate climate, WorldRegion region, double scale) => new()
    {
        Fronts = climate.Fronts,
        Seasons = climate.Seasons.ToDictionary(season => season.Key, season => season.Value.Fronts),
        LettingIn = climate.LettingIn,
        Standing = climate.Standing is { } standing ? new(standing.Shares, standing.Hours) : null,
        Rule = climate.Rule is { } rule ? new(rule.AtLeast, rule.AtMost, rule.NightSteps, rule.NightFrom, rule.NightUntil) : null,
        Spells =
        [
            .. climate.Spells.Select(spell => new WeatherSpell(spell.Weather)
            {
                Per30Days = spell.Per30Days,
                Seasons = spell.Seasons,
                Always = spell.Always,
                From = spell.From,
                Lasts = Lasts(spell.Lasts),
                Zones = spell.Zones,
                ClearSkyOnly = spell.ClearSkyOnly,
                SameEverywhere = spell.SameEverywhere,
            }),
        ],
        Sources =
        [
            .. climate.Sources.Select(source => new WeatherOrigin(source.Weather, [.. source.Places.Select(place => new WeatherPlace(On(region, place.At, scale), Wind(place.Wind)))], source.Per30Days)
            {
                Seasons = source.Seasons,
                From = source.From,
                Until = source.Until,
                Wind = Wind(source.Wind),
            }),
        ],
        Wind = Wind(climate.Wind),
    };

    static WeatherPoint On(WorldRegion region, WorldPoint local, double scale) => region.ToContinent(local, scale) is var at ? new(at.X, at.Y) : default;

    static WeatherWind? Wind(WorldWind? wind) => wind is null ? null : new(wind.From, wind.Spread);

    static WeatherLasts? Lasts(WorldLasts? lasts) => lasts is null ? null : new(lasts.Least, lasts.Usual, lasts.Most);
}
