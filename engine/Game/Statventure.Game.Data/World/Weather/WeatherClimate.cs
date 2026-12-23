namespace Statventure.Game.Data.World.Weather;

/// <summary>
/// A region's climate: which kinds it has, how often its fronts form, its own spells (fog, frost, drought), its nights'
/// skies, weather that stands over it, how much of the neighbours' weather it lets in, a fixed rule and its wind.
/// </summary>
public sealed record WeatherClimate
{
    /// <summary>
    /// The kinds that can be here, besides the clear sky: a front of another kind steps down until one fits, or ends (the
    /// deserts' rain shadow, W5). A kind here needs the step below it here too.
    /// </summary>
    public required IReadOnlyList<string> Kinds { get; init; }

    /// <summary>The fronts that form here.</summary>
    public IReadOnlyList<ClimateFront> Fronts { get; init; } = [];

    /// <summary>The weather of the region's own that doesn't move, the first one over the others where they meet.</summary>
    public IReadOnlyList<ClimateSpell> Spells { get; init; } = [];

    /// <summary>The rare skies of clear nights, the first one over the others on a night that has several.</summary>
    public IReadOnlyList<ClimateSky> Skies { get; init; } = [];

    /// <summary>Weather that stands over the region all the time, its strength wandering; null for none.</summary>
    public ClimateStanding? Standing { get; init; }

    /// <summary>A rule that holds at every hour ("always rain, at least Light Rain …", WX15); null for none.</summary>
    public ClimateRule? Rule { get; init; }

    /// <summary>The wind its fronts are born into.</summary>
    public ClimateWind Wind { get; init; } = new(1, 0, 0.577);

    /// <summary>
    /// How much of other regions' fronts comes in, 0 (none) to 1 (all), by kind; a kind it doesn't name takes the nearest
    /// step below it that is named, else 1. The region's own fronts are never lessened.
    /// </summary>
    public IReadOnlyDictionary<string, double> LettingIn { get; init; } = new Dictionary<string, double>();
}

/// <summary>Fronts of <paramref name="Kind"/> at their middle (a climate names each kind once), <paramref name="PerThirtyDays"/> of them on average (120 at most, one every six hours).</summary>
public sealed record ClimateFront(string Kind, double PerThirtyDays)
{
    /// <summary>Where they are born; null: anywhere in the region.</summary>
    public WeatherPlace? From { get; init; }

    /// <summary>The share of them that runs against the climate's wind, 0 to 1.</summary>
    public double Against { get; init; }
}

/// <summary>A circle on the continent: its middle in continent units, its radius in kilometres.</summary>
public sealed record WeatherPlace(double X, double Y, double Radius);

/// <summary>
/// A region's own weather: every <see cref="EveryHours"/> hours, counted from <see cref="FromHour"/>, it comes with
/// <see cref="Chance"/>, up to <see cref="SpreadHours"/> later, and lasts <see cref="MinHours"/> to <see cref="MaxHours"/>,
/// easing in and out over <see cref="EaseHours"/> of them. A climate names each kind once.
/// </summary>
public sealed record ClimateSpell(string Kind)
{
    /// <summary>How often it is drawn, in hours (24: once a day); 0: it is always there, and the other times don't matter.</summary>
    public double EveryHours { get; init; } = 24;

    /// <summary>The hour of the day the draws are counted from.</summary>
    public double FromHour { get; init; }

    /// <summary>How much later than that hour it may begin.</summary>
    public double SpreadHours { get; init; }

    /// <summary>How likely each draw brings it, 0 to 1.</summary>
    public double Chance { get; init; } = 1;

    /// <summary>The shortest it lasts, its easing included.</summary>
    public double MinHours { get; init; }

    /// <summary>The longest it lasts, its easing included.</summary>
    public double MaxHours { get; init; }

    /// <summary>How long it takes to come in, and to go: half an hour or more, and at most half of the shortest it lasts.</summary>
    public double EaseHours { get; init; } = 1;

    /// <summary>The only place it is found at, out to its edge; null: the whole region.</summary>
    public WeatherPlace? Within { get; init; }

    /// <summary>Whether it lies over the sea too (sea mist); the others are the land's.</summary>
    public bool AtSea { get; init; }

    /// <summary>Whether no front takes its place (the Abyssal Rift's gloom); the others give way to every front.</summary>
    public bool OverFronts { get; init; }
}

/// <summary>
/// A night's sky (Aurora, Blood Moon, Starfall): shown where the night would be clear, on <paramref name="Chance"/> of the
/// nights. The nights are the same for every region, whatever its hours: one with a higher chance has the others' nights
/// and more.
/// </summary>
public sealed record ClimateSky(string Kind, double Chance)
{
    /// <summary>The hour it begins at; before noon it belongs to the night that began the day before.</summary>
    public double FromHour { get; init; } = 20;

    /// <summary>The hour it ends at, an hour or more after it begins.</summary>
    public double ToHour { get; init; } = 5;
}

/// <summary>
/// Weather that stands over a region: a strength drawn every <paramref name="EveryHours"/> hours, moving evenly from one
/// to the next, and the share of the time each step takes, from the lightest up (the shares count against their sum).
/// </summary>
public sealed record ClimateStanding(double EveryHours, IReadOnlyList<StandingStep> Steps);

/// <summary>One step of a standing weather and its share of the time.</summary>
public sealed record StandingStep(string Kind, double Share);

/// <summary>
/// A rule that holds over the region at every hour: never lighter than <paramref name="AtLeast"/>, never past
/// <paramref name="AtMost"/> (which eases to <paramref name="AtLeast"/> or is the same), nothing beside the steps to it, and
/// one step heavier from <see cref="HeavierFromHour"/> to <see cref="HeavierToHour"/> (the same hour twice: never). It holds
/// on high ground too. Only where two regions with rules lie within the blend of each other do the two ease into one another.
/// </summary>
public sealed record ClimateRule(string AtLeast, string AtMost)
{
    /// <summary>The hour from which it is one step heavier.</summary>
    public double HeavierFromHour { get; init; }

    /// <summary>The hour until which it is one step heavier.</summary>
    public double HeavierToHour { get; init; }
}

/// <summary>
/// Where the wind blows to, as a direction (its length doesn't matter), and how far to either side a front may turn off it, against the
/// way it goes along it (0.577: up to 30°). A direction, not an angle: sines may differ between machines.
/// </summary>
public sealed record ClimateWind(double X, double Y, double Sideways);
