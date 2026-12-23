namespace Statventure.Game.Data.World.Weather;

/// <summary>What the weather needs to know of the world. The continent answers it (step B1, B10); the rules' tests a small made-up one.</summary>
public interface IWeatherWorld
{
    /// <summary>Continent units in a kilometre.</summary>
    double UnitsPerKilometre { get; }

    /// <summary>The regions in the continent's order: a point belongs to the nearest rectangle, the first of equals (<c>ContinentRules.regionAt</c>).</summary>
    IReadOnlyList<WeatherRegion> Regions { get; }

    /// <summary>How high a point lies, in the measure of the snow line (GM4-P12: the region's height field, not the painted height).</summary>
    double HeightAt(double x, double y);

    /// <summary>Whether a point is land.</summary>
    bool LandAt(double x, double y);
}

/// <summary>A region as the weather sees it: its id, its climate and its rectangle in continent units.</summary>
public sealed record WeatherRegion(string Id, WeatherClimate Climate, double Left, double Top, double Right, double Bottom);

/// <summary>
/// Weather set by someone (GM7's Control Weather on the map, WX10): <paramref name="Kind"/> within
/// <paramref name="Place"/> from one minute until another, whatever the climate, the ground or a fixed rule says.
/// </summary>
public sealed record WeatherOverride(string Kind, WeatherPlace Place, double FromMinute, double ToMinute);

/// <summary>Where a place's weather comes from.</summary>
public enum WeatherSource
{
    /// <summary>Nothing: the clear sky.</summary>
    None,

    /// <summary>The night's sky.</summary>
    Sky,

    /// <summary>The region's own spell.</summary>
    Spell,

    /// <summary>The region's standing weather, or its fixed rule.</summary>
    Standing,

    /// <summary>A front passing over.</summary>
    Front,

    /// <summary>Weather someone set.</summary>
    Override,
}

/// <summary>
/// The weather at a place and minute: its kind, how strong it is (0 as it begins or is about to ease to the step below, 1
/// from the middle of its step up; 0 for the clear sky) and where it comes from.
/// </summary>
public readonly record struct WeatherNow(WeatherKind Kind, double Intensity, WeatherSource Source);

/// <summary>A front as it stands at a minute, for the map: before the ground and the climates change what falls from it.</summary>
public sealed record WeatherFront
{
    /// <summary>A number of its own, the same for as long as it lives.</summary>
    public required ulong Id { get; init; }

    /// <summary>The kind at its middle at full strength.</summary>
    public required WeatherKind Kind { get; init; }

    /// <summary>The region it formed in.</summary>
    public required string Region { get; init; }

    /// <summary>Its middle, in continent units.</summary>
    public required double X { get; init; }

    /// <inheritdoc cref="X"/>
    public required double Y { get; init; }

    /// <summary>Its radius now, in continent units.</summary>
    public required double Radius { get; init; }

    /// <summary>Its strength, 0 to 1: it gathers over the first fifth of its life, holds, and dies away over the last two fifths.</summary>
    public required double Strength { get; init; }

    /// <summary>How it moves, in continent units a minute.</summary>
    public required double VelocityX { get; init; }

    /// <inheritdoc cref="VelocityX"/>
    public required double VelocityY { get; init; }

    /// <summary>The minute it was born.</summary>
    public required double Born { get; init; }

    /// <summary>The minutes it lives.</summary>
    public required double Life { get; init; }

    /// <summary>Its steps now, from the outermost in, each with the radius it reaches out to; a step its strength doesn't reach isn't there.</summary>
    public required IReadOnlyList<WeatherRing> Rings { get; init; }
}

/// <summary>A step of a front and how far out it reaches, in continent units.</summary>
public readonly record struct WeatherRing(WeatherKind Kind, double Radius);
