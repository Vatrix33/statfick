using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A season (record <c>world.season</c>, the kind at <c>world/seasons</c>; GM4-55 and GM4-57, the user, 2026-12-22). A year is
/// all the seasons in their order, over and over, and a new hero's first day is the first day of the first one. The season is
/// worked out from the hero's minute alone and nothing of it is saved, so a season a mod adds moves the date in the saves
/// already there. No code names one: the climates say by a season's id what they have in it, and how the land looks in it
/// (GM4-58) comes as a record of its own.
/// </summary>
[Kind("Season", WorldNames.SeasonsFolder)]
[Help("A season of the year. A year is all the seasons in their order, over and over; a new hero starts on the first day of the first. One more season makes the year longer, which moves the date in games already begun.")]
[Record("world.season", 1)]
public sealed record WorldSeason
{
    [Field(1)] [Help("Its name as players see it.")] public required string Name { get; init; }
    [Field(2)] [Help("Where it comes in the year: lower numbers first, the same number by the file's name. The game's are 10, 20, …")] public int Order { get; init; }
    [Field(3)] [Help("How many days it lasts.")] [Limits(1, double.PositiveInfinity)] public int Days { get; init; } = 30;

    /// <summary>What is added to <see cref="WorldWeatherHeight.Above"/> of every weather in this season: the snow line lies higher in summer, and lower (below 0) in winter.</summary>
    [Field(4)] [Help("How much higher up weathers change with the height in this season (rain into snow): added to the height each weather says, from 0 (the lowland) to 1 (the highest ground). Below 0: lower down.")] [Limits(-1, 1)] public double SnowLine { get; init; }

    [Check]
    static void Named(WorldSeason season, CheckContext check) => WorldNames.CheckName(season.Name, check);
}
