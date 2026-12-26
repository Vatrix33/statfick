namespace Statventure.Game.Data.World.Weather;

/// <summary>A place on the continent, in its units.</summary>
public readonly record struct WeatherPoint(double X, double Y);

/// <summary>
/// One kind of weather, field by field as the record <c>world.weather</c> holds it (GM4-12: a mod can add one, so no code names any).
/// </summary>
public sealed record WeatherKind(string Id)
{
    /// <summary>The next lighter step it eases into, or null for the clear sky. Following it gives the kind's chain.</summary>
    public string? EasesTo { get; init; }

    /// <summary>Which of two weathers over one place shows: the higher. A kind always ranks above what it eases to, whatever its number.</summary>
    public int Rank { get; init; }

    /// <summary>The kind's place in the list; between equal ranks the later one shows.</summary>
    public int Order { get; init; }

    /// <summary>Its size, speed and life as a front; null: it doesn't drift.</summary>
    public WeatherFrontForm? Front { get; init; }

    /// <summary>
    /// How long its own, heaviest step stays where a front's middle passes; the lighter steps before and after come on top. The front's
    /// speed and life follow from it. Null: the front has a speed and a life of its own.
    /// </summary>
    public WeatherLasts? Lasts { get; init; }

    /// <summary>What it becomes on high ground (rain is snow above the snow line), the lowest height first.</summary>
    public IReadOnlyList<WeatherHeight> Heights { get; init; } = [];

    /// <summary>What it is over a region whose climate doesn't have it (snow leaving the cold regions is rain); null: it only steps down its chain.</summary>
    public string? Elsewhere { get; init; }

    /// <summary>The factor on travel speed on roads.</summary>
    public double RoadSpeed { get; init; } = 1;

    /// <summary>The factor on travel speed off the roads.</summary>
    public double OffRoadSpeed { get; init; } = 1;
}

/// <summary>
/// The range a front of a kind is drawn from: radius in km, speed in km/h, life in hours. For a kind that <see cref="WeatherKind.Lasts"/>
/// only the radius and <paramref name="SpeedHigh"/> count, the fastest it may go: what would have to go faster is smaller instead.
/// </summary>
public sealed record WeatherFrontForm(double RadiusLow, double RadiusHigh, double? SpeedLow = null, double? SpeedHigh = null, double? LifeLow = null, double? LifeHigh = null);

/// <summary>How long something lasts, in hours: mostly near <paramref name="Usual"/>, seldom near the ends (GM4-56).</summary>
public sealed record WeatherLasts(double Least, double Usual, double Most);

/// <summary>
/// A season (GM4-55, GM4-57). The year is all of them in their order, over and over from the clock's minute 0.
/// <paramref name="SnowLine"/> is added to the height from which every weather becomes another (<see cref="WeatherKind.Heights"/>).
/// </summary>
public sealed record WeatherSeason(string Id, int Days = 30, double SnowLine = 0);

/// <summary>From the height <paramref name="Above"/> (0–1) on, the weather becomes <paramref name="Becomes"/>.</summary>
public sealed record WeatherHeight(double Above, string Becomes);

/// <summary>A wind blowing from <paramref name="From"/> (degrees: 0 north, 90 east, 270 west), a front's own up to <paramref name="Spread"/> degrees either way.</summary>
public sealed record WeatherWind(double From, double Spread);

/// <summary>A region's climate, field by field as the record <c>world.climate</c> holds it.</summary>
public sealed record WeatherClimate
{
    /// <summary>Every weather the region's sky can have, and how many fronts of it are born here in 30 days (0: only as the edge of another, or from a neighbour).</summary>
    public IReadOnlyDictionary<string, double> Fronts { get; init; } = new Dictionary<string, double>();

    /// <summary>By season, the counts that stand in place of <see cref="Fronts"/>; what a season doesn't list keeps the year's.</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> Seasons { get; init; } = new Dictionary<string, IReadOnlyDictionary<string, double>>();

    /// <summary>
    /// How many of a front's steps get in from another region, 0 (none) to 1 (all): at a half, one of four steps comes over two steps
    /// lighter and its outer half breaks up. By the front's heaviest step; a kind that isn't listed gets in whole.
    /// </summary>
    public IReadOnlyDictionary<string, double> LettingIn { get; init; } = new Dictionary<string, double>();

    /// <summary>Weather that stands over the region and doesn't drift.</summary>
    public WeatherStanding? Standing { get; init; }

    /// <summary>What holds whatever the sky brings.</summary>
    public WeatherFixedRule? Rule { get; init; }

    public IReadOnlyList<WeatherSpell> Spells { get; init; } = [];
    public IReadOnlyList<WeatherOrigin> Sources { get; init; } = [];

    /// <summary>The wind its fronts ride; null: the continent's.</summary>
    public WeatherWind? Wind { get; init; }
}

/// <summary>
/// Standing weather: its strength wanders between values drawn every <paramref name="Hours"/> hours, so that each step of one
/// chain holds its share of the time (percent; what they leave of 100 is without it). It is the same in every season, its snow line too.
/// </summary>
public sealed record WeatherStanding(IReadOnlyDictionary<string, double> Shares, double Hours = 8);

/// <summary>
/// A climate's fixed rule: always a step of <paramref name="AtMost"/>'s chain, at least <paramref name="AtLeast"/>,
/// <paramref name="NightSteps"/> steps heavier between the hours <paramref name="NightFrom"/> and <paramref name="NightUntil"/>
/// (unless given, while the map's header says "Night": GM4-24).
/// </summary>
public sealed record WeatherFixedRule(string AtLeast, string AtMost, int NightSteps = 0, double NightFrom = 20, double NightUntil = 5);

/// <summary>Weather of the region's own that comes and goes in its place: fog, frost, a drought, the night's sky.</summary>
public sealed record WeatherSpell(string Weather)
{
    /// <summary>How many begin in 30 days: with an hour at most one a day.</summary>
    public double Per30Days { get; init; }

    /// <summary>By season, the count that stands in place of <see cref="Per30Days"/> (0: none begins).</summary>
    public IReadOnlyDictionary<string, double> Seasons { get; init; } = new Dictionary<string, double>();

    /// <summary>It never ends.</summary>
    public bool Always { get; init; }

    /// <summary>The hour of the day it begins; null: any time.</summary>
    public double? From { get; init; }

    /// <summary>How long one lasts; only one that is <see cref="Always"/> there does without.</summary>
    public WeatherLasts? Lasts { get; init; }

    /// <summary>The zones it lies over; none: the whole region, its water too.</summary>
    public IReadOnlyList<string> Zones { get; init; } = [];

    /// <summary>It is only seen where the sky would be clear.</summary>
    public bool ClearSkyOnly { get; init; }

    /// <summary>It comes on the same days in every region that has it so (a region with fewer has some of the others' days).</summary>
    public bool SameEverywhere { get; init; }
}

/// <summary>What sends out weather from places of its own (the volcano's ash, fog off a coast): each cloud is born at one of them, drawn anew, and spreads as it gathers.</summary>
public sealed record WeatherOrigin(string Weather, IReadOnlyList<WeatherPlace> Places, double Per30Days)
{
    /// <summary>By season, the count that stands in place of <see cref="Per30Days"/>.</summary>
    public IReadOnlyDictionary<string, double> Seasons { get; init; } = new Dictionary<string, double>();

    /// <summary>The hours of the day its clouds are born between, past midnight if need be; null: at any time.</summary>
    public double? From { get; init; }

    public double? Until { get; init; }

    /// <summary>The wind its clouds ride; null: the region's.</summary>
    public WeatherWind? Wind { get; init; }
}

/// <summary>One of the places a source sends its clouds from, with a wind of its own if it needs one (inland, off a coast).</summary>
public sealed record WeatherPlace(WeatherPoint At, WeatherWind? Wind = null);

/// <summary>A region as the weather needs it: its id, its rectangle in the continent's units (fronts are born for it there) and its climate (none: always clear).</summary>
public sealed record WeatherRegion(string Id, double X0, double Y0, double X1, double Y1, WeatherClimate? Climate);

/// <summary>What the weather asks the world. Regions go by their place in the list the rules were made with. Has to be safe to ask from several threads.</summary>
public interface IWeatherWorld
{
    /// <summary>The region a place belongs to, on land and at sea.</summary>
    int RegionAt(WeatherPoint place);

    /// <summary>
    /// How far a place that belongs to <paramref name="home"/> is from what belongs to another region, in km. It changes without a jump
    /// and goes to 0 towards the two regions' border: that is what keeps the blend over the border whole.
    /// </summary>
    double DistanceTo(int region, int home, WeatherPoint place);

    /// <summary>The height a region gives a place, 0–1: what the snow line is measured with. The place can lie a little outside the region.</summary>
    double HeightAt(int region, WeatherPoint place);

    /// <summary>
    /// How many kilometres a place lies inside a zone of a region, negative outside it, without a jump anywhere: its water and what other
    /// zones take of it are outside. A place outside the region counts as the nearest one in it.
    /// </summary>
    double InsideZone(int region, string zone, WeatherPoint place);
}

/// <summary>Weather laid over a place for a time (Control Weather, GM7): within <paramref name="Radius"/> km, from one minute up to another. The clear sky's kind clears it.</summary>
public readonly record struct WeatherOverride(WeatherPoint Middle, double Radius, WeatherKind Kind, double FromMinute, double UntilMinute);

/// <summary>Where an answer comes from.</summary>
public enum WeatherCause
{
    /// <summary>Nothing is over the place.</summary>
    None,
    Front,
    Standing,
    Spell,

    /// <summary>The climate's fixed rule raised it to its lightest.</summary>
    Rule,
    Override,
}

/// <summary>
/// The weather at a place and minute. <paramref name="Intensity"/> says how far into its step it is: just above 0 where it takes over
/// from the step it eases into, 1 from the step's middle on; 0 under a clear sky.
/// </summary>
public readonly record struct WeatherAnswer(WeatherKind Kind, double Intensity, WeatherCause Cause);

/// <summary>A front at a minute, in the continent's units (its velocity a minute).</summary>
/// <param name="Kind">The heaviest it holds.</param>
/// <param name="Region">The region it was born for.</param>
/// <param name="Radius">How far its lightest step reaches.</param>
/// <param name="Strength">0–1: rising over the first fifth of its life, held, then falling to nothing.</param>
/// <param name="Steps">How many steps its chain has.</param>
/// <param name="Born">The minute it was born, and <paramref name="Life"/> how many it lives.</param>
public readonly record struct WeatherFront(WeatherKind Kind, WeatherRegion Region, WeatherPoint Middle, double Radius, double Strength, int Steps,
    double VelocityX, double VelocityY, double Born, double Life)
{
    /// <summary>How far from its middle the front is at least the step <paramref name="step"/> of its chain (1 the lightest), before the ground and the climates change it; 0 when it holds none of it now.</summary>
    public double Reach(int step)
    {
        var out2 = WeatherRules.OutAt(step - 0.5, Steps, Strength);
        return out2 > 0 ? Radius * Math.Sqrt(out2) : 0;
    }
}
