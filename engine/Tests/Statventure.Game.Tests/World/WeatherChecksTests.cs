using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests;

/// <summary>
/// What keeps kinds of weather and climates from being used (GM4 step A3; Docs/Game/World.md, "How it works", A3): each thing
/// wrong by itself, in good data, gives its own words and nothing else, and the rules don't start on it.
/// </summary>
public class WeatherChecksTests
{
    /// <summary>Good kinds: rain that is snow higher up, a gale; and a good climate that uses every part of one.</summary>
    static readonly WeatherKind[] Kinds =
    [
        new() { Id = "clear", Name = "Clear" },
        new() { Id = "clouds", Name = "Clouds", EasesTo = "clear", Front = new(1, 2, 0, 1, 1, 720) },
        new() { Id = "rain", Name = "Rain", EasesTo = "clouds", Freezes = [new(0.1, "snow")], Front = new(1, 1, 1, 1, 1, 1) },
        new() { Id = "snow", Name = "Snow", EasesTo = "clouds", Thaws = "rain", RoadSpeed = 1, OffRoadSpeed = 0.01 },
        new() { Id = "storm", Name = "Storm", EasesTo = "rain", Freezes = [new(0.1, "snow")], Front = new(1, 1, 1, 1, 1, 1) { Edge = 0.01 } },
        new() { Id = "gale", Name = "Gale", EasesTo = "clear", Front = new(1, 1, 1, 1, 1, 1) },
        new() { Id = "fog", Name = "Fog", EasesTo = "clear" },
    ];

    static readonly WeatherClimate Climate = new()
    {
        Kinds = ["clouds", "rain", "storm", "fog", "gale"],
        Fronts = [new("rain", 120) { Against = 1, From = new(0, 0, 1) }, new("gale", 0)],
        Spells = [new("fog") { EveryHours = 720, FromHour = 23.9, SpreadHours = 720, Chance = 0, MinHours = 720, MaxHours = 720, Within = new(0, 0, 1) }],
        Skies = [new("gale", 1) { FromHour = 0, ToHour = 23.9 }],
        Standing = new(1, [new("clouds", 1), new("rain", 0.1)]),
        Rule = new("clouds", "storm") { HeavierFromHour = 0, HeavierToHour = 23.9 },
        Wind = new(0, -1, 0),
        LettingIn = new Dictionary<string, double> { ["snow"] = 0, ["gale"] = 1 },
    };

    static WeatherTestWorld World(WeatherClimate climate) => new([new("here", climate, 0, 0, 1, 1)]);

    static WeatherKind[] With(string id, Func<WeatherKind, WeatherKind> change) => [.. Kinds.Select(kind => kind.Id == id ? change(kind) : kind)];

    static void Wrong(IReadOnlyList<string> expected, IWeatherWorld world, IReadOnlyList<WeatherKind> kinds)
    {
        Assert.Equal(expected, WeatherChecks.Problems(world, kinds));
        var refused = Assert.Throws<ArgumentException>(() => new WeatherRules(world, kinds));
        Assert.Equal(string.Join("\n", expected), refused.Message);
    }

    public static TheoryData<string, string> WrongKinds => new()
    {
        { "no id", "a kind of weather has no id" },
        { "twice", "two kinds of weather are called \"fog\"" },
        { "two clear skies", "exactly one kind eases to nothing, the clear sky; here clear, fog do" },
        { "eases to an unknown", "fog: it eases to \"mist\", which isn't a kind of weather" },
        { "thaws to an unknown", "snow: it thaws to \"mist\", which isn't a kind of weather" },
        { "freezes to an unknown", "rain: it freezes to \"mist\", which isn't a kind of weather" },
        { "the clear sky freezes", "clear: the clear sky neither freezes nor thaws" },
        { "the clear sky thaws", "clear: the clear sky neither freezes nor thaws" },
        { "the clear sky moves", "clear: the clear sky has no fronts" },
        { "no ring", "fog: its ring must be 0.1 to 10" },
        { "an endless ring", "fog: its ring must be 0.1 to 10" },
        { "stops on roads", "fog: its speed on roads must be above 0 and at most 1" },
        { "faster off the roads", "fog: its speed off the roads must be above 0 and at most 1" },
        { "freezes at no height", "rain: a height it freezes from must be a number" },
        { "freezes twice at a height", "rain: it freezes twice from the same height" },
        { "no radius", "gale: its fronts' radius must be 1 to 10000 kilometres" },
        { "too wide", "gale: its fronts' radius must be 1 to 10000 kilometres" },
        { "speeds upside down", "gale: its fronts' speed must be 0 to 1000 kilometres an hour, the least first" },
        { "runs backwards", "gale: its fronts' speed must be 0 to 1000 kilometres an hour" },
        { "lives too long", "gale: its fronts' life must be 1 to 720 hours" },
        { "lives no time", "gale: its fronts' life must be 1 to 720 hours" },
        { "all edge", "gale: its fronts' edge must be above 0 and below 1" },
        { "no edge", "gale: its fronts' edge must be above 0 and below 1" },
        { "thaws past a step", "snow: it thaws to fog, which eases to clear and not to clouds as it does itself" },
        { "thaws to the clear sky", "snow: it thaws to clear, which eases to nothing and not to clouds as it does itself" },
        { "freezes past a step", "storm: from the height 0.1 it is storm, but rain, which it eases to, is snow there, not the step below storm" },
        { "freezes past a step higher up", "storm: from the height 0.5 it is gale, but rain, which it eases to, is snow there, not the step below gale" },
    };

    [Theory]
    [MemberData(nameof(WrongKinds))]
    public void AKindThatCantBeUsedSaysWhy(string what, string says)
        => Wrong([says], World(new() { Kinds = [] }), what switch
        {
            "no id" => [.. Kinds, new() { Id = "", Name = "Nothing", EasesTo = "clear" }],
            "twice" => [.. Kinds, new() { Id = "fog", Name = "Fog", EasesTo = "clear" }],
            "two clear skies" => With("fog", kind => kind with { EasesTo = null }),
            "eases to an unknown" => With("fog", kind => kind with { EasesTo = "mist" }),
            "thaws to an unknown" => With("snow", kind => kind with { Thaws = "mist" }),
            "freezes to an unknown" => With("rain", kind => kind with { Freezes = [new(0.1, "mist")] }),
            "the clear sky freezes" => With("clear", kind => kind with { Freezes = [new(0.1, "fog")] }),
            "the clear sky thaws" => With("clear", kind => kind with { Thaws = "fog" }),
            "the clear sky moves" => With("clear", kind => kind with { Front = new(1, 1, 1, 1, 1, 1) }),
            "no ring" => With("fog", kind => kind with { Ring = 0.09 }),
            "an endless ring" => With("fog", kind => kind with { Ring = 10.1 }),
            "stops on roads" => With("fog", kind => kind with { RoadSpeed = 0 }),
            "faster off the roads" => With("fog", kind => kind with { OffRoadSpeed = 1.1 }),
            "freezes at no height" => With("rain", kind => kind with { Freezes = [new(double.NaN, "snow")] }),
            "freezes twice at a height" => With("rain", kind => kind with { Freezes = [new(0.1, "snow"), new(0.1, "clouds")] }),
            "no radius" => With("gale", kind => kind with { Front = new(0.9, 1, 1, 1, 1, 1) }),
            "too wide" => With("gale", kind => kind with { Front = new(1, 10_001, 1, 1, 1, 1) }),
            "speeds upside down" => With("gale", kind => kind with { Front = new(1, 1, 2, 1, 1, 1) }),
            "runs backwards" => With("gale", kind => kind with { Front = new(1, 1, -1, 1, 1, 1) }),
            "lives too long" => With("gale", kind => kind with { Front = new(1, 1, 1, 1, 1, 721) }),
            "lives no time" => With("gale", kind => kind with { Front = new(1, 1, 1, 1, 0.9, 1) }),
            "all edge" => With("gale", kind => kind with { Front = new(1, 1, 1, 1, 1, 1) { Edge = 1 } }),
            "no edge" => With("gale", kind => kind with { Front = new(1, 1, 1, 1, 1, 1) { Edge = 0 } }),
            "thaws past a step" => With("snow", kind => kind with { Thaws = "fog" }),
            "thaws to the clear sky" => With("snow", kind => kind with { Thaws = "clear" }),
            "freezes past a step" => With("storm", kind => kind with { Freezes = [] }),
            "freezes past a step higher up" => With("storm", kind => kind with { Freezes = [new(0.1, "snow"), new(0.5, "gale")] }),
            _ => throw new ArgumentException(what),
        });

    [Fact]
    public void StepsMustEndAtTheClearSky()
    {
        Wrong(["clouds: it never eases to the clear sky, its steps run in a circle", "rain: it never eases to the clear sky, its steps run in a circle",
            "snow: it never eases to the clear sky, its steps run in a circle", "storm: it never eases to the clear sky, its steps run in a circle"],
            World(Climate), With("clouds", kind => kind with { EasesTo = "storm" }));
        Wrong(["exactly one kind eases to nothing, the clear sky; here none does"], World(Climate), With("clear", kind => kind with { EasesTo = "fog" }));
    }

    public static TheoryData<string, string> WrongClimates => new()
    {
        { "has an unknown", "one of its kinds \"mist\" isn't a kind of weather" },
        { "has the clear sky", "one of its kinds is clear, the clear sky, which is there by itself" },
        { "has a kind twice", "it has fog twice" },
        { "lacks a step", "it has rain but not clouds, the step rain eases to" },
        { "fronts of an unknown", "a front's kind \"mist\" isn't a kind of weather" },
        { "fronts it doesn't have", "a front's kind is snow, which isn't among the kinds it has" },
        { "fronts that don't move", "it forms fronts of fog, which doesn't move" },
        { "too many fronts", "its fronts of gale in 30 days must be 0 to 120" },
        { "fewer than no fronts", "its fronts of gale in 30 days must be 0 to 120" },
        { "fronts twice", "it forms fronts of gale twice" },
        { "all and more against the wind", "the share of its gale against the wind must be 0 to 1" },
        { "born nowhere", "where its gale is born must be a circle with a radius of 0.1 to 10000 kilometres" },
        { "a spell it doesn't have", "a spell's kind is snow, which isn't among the kinds it has" },
        { "a spell twice", "it has spells of fog twice" },
        { "a spell nowhere", "where its fog is found must be a circle with a radius of 0.1 to 10000 kilometres" },
        { "a spell too often", "its fog is drawn every 1 to 720 hours, or 0 for always" },
        { "a spell past its hour", "the hour its fog counts from must be from 0 to before 24" },
        { "a spell's chance", "the chance of its fog must be 0 to 1" },
        { "a spell too late", "its fog begins 0 to 720 hours late" },
        { "a spell too long", "how long its fog lasts must be 1 to 720 hours" },
        { "a spell at once", "its fog must take half an hour or more to come, and as long to go, within the shortest it lasts" },
        { "a spell that never comes", "its fog must take half an hour or more to come, and as long to go, within the shortest it lasts" },
        { "a sky it doesn't have", "a sky's kind is snow, which isn't among the kinds it has" },
        { "a sky twice", "it has skies of gale twice" },
        { "a sky's chance", "the chance of its gale must be 0 to 1" },
        { "a sky from no hour", "the hour its gale begins must be from 0 to before 24" },
        { "a sky to no hour", "the hour its gale ends must be from 0 to before 24" },
        { "a sky of no hours", "its gale must last an hour or more: it takes half of one to come and half to go" },
        { "a sky over too soon", "its gale must last an hour or more: it takes half of one to come and half to go" },
        { "stands too seldom", "its standing weather is drawn every 1 to 720 hours" },
        { "stands on nothing", "its standing weather has no step" },
        { "stands no time", "the share of its standing rain must be 0.001 to 1000" },
        { "stands on a kind it doesn't have", "a step of its standing weather is snow, which isn't among the kinds it has" },
        { "stands past a step", "its standing weather goes from clouds to storm, which eases to rain" },
        { "a rule it doesn't have", "the most its rule allows is snow, which isn't among the kinds it has" },
        { "a rule on an unknown", "the least its rule allows \"mist\" isn't a kind of weather" },
        { "a rule upside down", "its rule goes from storm to clouds, which never eases to storm" },
        { "a rule from no hour", "the hour its rule grows heavier must be from 0 to before 24" },
        { "a rule to no hour", "the hour its rule grows lighter must be from 0 to before 24" },
        { "lets in an unknown", "a kind it lets in \"mist\" isn't a kind of weather" },
        { "lets in too much", "how much gale it lets in must be 0 to 1" },
        { "wind to nowhere", "its wind's direction must be two numbers of at most 1000, one of them at least 0.001 from 0" },
        { "wind from nowhere", "its wind's direction must be two numbers of at most 1000, one of them at least 0.001 from 0" },
        { "wind without a side", "its wind's direction must be two numbers of at most 1000, one of them at least 0.001 from 0" },
        { "wind turning back", "how far its wind turns aside must be 0 to 10" },
    };

    [Theory]
    [MemberData(nameof(WrongClimates))]
    public void AClimateThatCantBeUsedSaysWhy(string what, string says)
    {
        var (gale, fog, sky, rule) = (new ClimateFront("gale", 1), Climate.Spells[0], Climate.Skies[0], Climate.Rule!);
        Wrong([$"here: {says}"], World(what switch
        {
            "has an unknown" => Climate with { Kinds = [.. Climate.Kinds, "mist"] },
            "has the clear sky" => Climate with { Kinds = [.. Climate.Kinds, "clear"] },
            "has a kind twice" => Climate with { Kinds = [.. Climate.Kinds, "fog"] },
            "lacks a step" => new() { Kinds = ["rain"] },
            "fronts of an unknown" => Climate with { Fronts = [new("mist", 1)] },
            "fronts it doesn't have" => Climate with { Fronts = [new("snow", 1)] },
            "fronts that don't move" => Climate with { Fronts = [new("fog", 1)] },
            "too many fronts" => Climate with { Fronts = [gale with { PerThirtyDays = 120.1 }] },
            "fewer than no fronts" => Climate with { Fronts = [gale with { PerThirtyDays = -1 }] },
            "fronts twice" => Climate with { Fronts = [gale, gale] },
            "all and more against the wind" => Climate with { Fronts = [gale with { Against = 1.1 }] },
            "born nowhere" => Climate with { Fronts = [gale with { From = new(0, 0, 0) }] },
            "a spell it doesn't have" => Climate with { Spells = [fog with { Kind = "snow" }] },
            "a spell twice" => Climate with { Spells = [fog, fog] },
            "a spell nowhere" => Climate with { Spells = [new("fog") { EveryHours = 0, Within = new(double.NaN, 0, 1) }] },
            "a spell too often" => Climate with { Spells = [fog with { EveryHours = 0.5 }] },
            "a spell past its hour" => Climate with { Spells = [fog with { FromHour = 24 }] },
            "a spell's chance" => Climate with { Spells = [fog with { Chance = -0.1 }] },
            "a spell too late" => Climate with { Spells = [fog with { SpreadHours = 721 }] },
            "a spell too long" => Climate with { Spells = [fog with { MaxHours = 721 }] },
            "a spell at once" => Climate with { Spells = [fog with { EaseHours = 0.49 }] },
            "a spell that never comes" => Climate with { Spells = [fog with { MinHours = 4, EaseHours = 2.1 }] },
            "a sky it doesn't have" => Climate with { Skies = [sky with { Kind = "snow" }] },
            "a sky twice" => Climate with { Skies = [sky, sky] },
            "a sky's chance" => Climate with { Skies = [sky with { Chance = 1.1 }] },
            "a sky from no hour" => Climate with { Skies = [sky with { FromHour = -1 }] },
            "a sky to no hour" => Climate with { Skies = [sky with { ToHour = 24 }] },
            "a sky of no hours" => Climate with { Skies = [sky with { FromHour = 20, ToHour = 20 }] },
            "a sky over too soon" => Climate with { Skies = [sky with { FromHour = 23.5, ToHour = 0.4 }] },
            "stands too seldom" => Climate with { Standing = Climate.Standing! with { EveryHours = 721 } },
            "stands on nothing" => Climate with { Standing = new(8, []) },
            "stands no time" => Climate with { Standing = new(8, [new("clouds", 1), new("rain", 0)]) },
            "stands on a kind it doesn't have" => Climate with { Standing = new(8, [new("snow", 1)]) },
            "stands past a step" => Climate with { Standing = new(8, [new("clouds", 1), new("storm", 1)]) },
            "a rule it doesn't have" => Climate with { Rule = rule with { AtMost = "snow" } },
            "a rule on an unknown" => Climate with { Rule = rule with { AtLeast = "mist" } },
            "a rule upside down" => Climate with { Rule = rule with { AtLeast = "storm", AtMost = "clouds" } },
            "a rule from no hour" => Climate with { Rule = rule with { HeavierFromHour = double.NaN } },
            "a rule to no hour" => Climate with { Rule = rule with { HeavierToHour = 25 } },
            "lets in an unknown" => Climate with { LettingIn = new Dictionary<string, double> { ["mist"] = 1 } },
            "lets in too much" => Climate with { LettingIn = new Dictionary<string, double> { ["gale"] = 2 } },
            "wind to nowhere" => Climate with { Wind = new(0, 0, 1) },
            "wind from nowhere" => Climate with { Wind = new(0, 1001, 1) },
            "wind without a side" => Climate with { Wind = new(1, double.NaN, 1) },
            "wind turning back" => Climate with { Wind = new(1, 0, -0.1) },
            _ => throw new ArgumentException(what),
        }), Kinds);
    }

    [Fact]
    public void AWorldThatCantBeUsedSaysWhy()
    {
        var region = new WeatherRegion("here", Climate, 0, 0, 1, 1);
        Wrong(["two regions are called \"here\""], new WeatherTestWorld([region, region with { Left = -5 }]), Kinds);
        foreach (var empty in new[] { region with { Right = 0 }, region with { Bottom = -1 }, region with { Left = double.NegativeInfinity }, region with { Top = double.NaN } })
            Wrong(["here: its rectangle is empty"], new WeatherTestWorld([empty]), Kinds);
        foreach (var units in new[] { 0, -1, double.NaN, double.PositiveInfinity })
            Wrong(["the units in a kilometre must be a number above 0"], new WeatherTestWorld([region]) { UnitsPerKilometre = units }, Kinds);
        // Every problem at once, each region's named.
        Wrong(["here: its wind's direction must be two numbers of at most 1000, one of them at least 0.001 from 0", "there: it has fog twice"], new WeatherTestWorld([
            region with { Climate = Climate with { Wind = new(0, 0, 0) } }, region with { Id = "there", Climate = Climate with { Kinds = [.. Climate.Kinds, "fog"] } }]), Kinds);
    }

    [Fact]
    public void EveryUnknownKindIsNamed()
        => Assert.Equal(["here: a step of its standing weather \"mist\" isn't a kind of weather", "here: a step of its standing weather \"murk\" isn't a kind of weather",
            "here: the least its rule allows \"mist\" isn't a kind of weather", "here: the most its rule allows \"murk\" isn't a kind of weather"],
            WeatherChecks.Problems(World(Climate with { Rule = new("mist", "murk"), Standing = new(8, [new("mist", 1), new("murk", 1)]) }), Kinds));

    [Fact]
    public void GoodDataAndItsOutermostNumbersPass()
    {
        Assert.Empty(WeatherChecks.Problems(World(Climate), Kinds));
        Assert.Empty(WeatherChecks.Problems(TestWeather.World, TestWeather.Kinds));
        Assert.Empty(WeatherChecks.Problems(World(Climate with
        {
            Spells = [Climate.Spells[0] with { EveryHours = 1, MinHours = 1, MaxHours = 1, EaseHours = 0.5, Within = new(0, 0, 0.1) }], Skies = [new("gale", 0) { FromHour = 23.5, ToHour = 0.5 }],
            Standing = new(720, [new("clouds", 0.001), new("rain", 1000)]), Wind = new(-0.001, 0, 10),
        }), With("fog", kind => kind with { Ring = 0.1 })));
        Assert.Empty(WeatherChecks.Problems(World(Climate with { Wind = new(0, -1000, 0) }), With("gale", kind => kind with { Ring = 10, Front = new(1, 10_000, 0, 1000, 1, 720) })));
        // A spell that is always there needs none of its times.
        Assert.Empty(WeatherChecks.Problems(World(Climate with { Spells = [new("fog") { EveryHours = 0, FromHour = 99, EaseHours = -1 }] }), Kinds));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void TheBlendIsANumberOfKilometres(double blend)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new WeatherRules(TestWeather.World, TestWeather.Kinds, blend));
}
