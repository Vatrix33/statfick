using System.Diagnostics;
using System.Text.Json;
using Statventure.Game.Data.World;
using Statventure.Game.Data.World.Weather;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tools.ClimateFit;

// Tools/Scripts/make-climates.sh: the climates' numbers for the shares of time in shares.json.
//   ClimateFit <engine folder> [--check] [--rounds <n>] [--days <n>]
var engine = args[0];
int Number(string name, int or) => Array.IndexOf(args, name) is > 0 and var i ? int.Parse(args[i + 1]) : or;
var table = JsonSerializer.Deserialize<ClimateTable>(File.ReadAllText(Path.Combine(engine, "Tools/ClimateFit/shares.json")), JsonSerializerOptions.Web)!;

using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(engine, "Assets/World"))]);
var world = WorldTables.Load(data);
var scale = world.Continent!.Scale;
var fitted = new FitWorld(WeatherRecords.Kinds(world), world.Continent.Clear, WeatherRecords.Seasons(world), WeatherRecords.Regions(world),
    world.Continent.Wind is { } wind ? new(wind.From, wind.Spread) : null, world.Continent.UnitsPerKm, new WeatherWorld(world),
    [.. world.Regions.Select(region => table.Regions.TryGetValue(region.Key, out var row) ? row.At.Select(at => region.Value.ToContinent(new(at[0], at[1]), scale)).Select(at => new WeatherPoint(at.X, at.Y)).ToArray() : [])]);
var regions = fitted.Regions;
if (!args.Contains("--check"))
{
    var watch = Stopwatch.StartNew();
    var fit = new Fit(fitted, table);
    fit.Run(Number("--rounds", 30), Number("--days", 4800), Console.WriteLine);
    regions = fit.Regions();
    foreach (var region in regions.Where(region => table.Regions.ContainsKey(region.Id)))
    {
        var name = world.Regions[region.Id].Climate!;
        File.WriteAllBytes(Path.Combine(engine, "Assets/World", WorldNames.ClimatesFolder, name + ".json"), RecordSerializer.ToJsonUtf8(typeof(WorldClimate), With(world.Climates[name], region.Climate!)));
    }
    Console.WriteLine($"{table.Regions.Count} climates written in {watch.Elapsed.TotalSeconds:0} s");
}
Compare();

// the record with the numbers found; the rest of it stays
static WorldClimate With(WorldClimate record, WeatherClimate found) => record with
{
    Fronts = found.Fronts,
    Seasons = found.Seasons.ToDictionary(season => season.Key, season => new WorldClimateSeason { Fronts = season.Value }),
    LettingIn = found.LettingIn,
    Spells = [.. record.Spells.Select((spell, i) => spell with { Per30Days = found.Spells[i].Per30Days, Seasons = found.Spells[i].Seasons })],
    Sources = [.. record.Sources.Select((source, i) => source with { Per30Days = found.Sources[i].Per30Days, Seasons = found.Sources[i].Seasons })],
};

// what comes out beside the table, over 40 years: a line a region and weather, the seasons in their order
void Compare()
{
    var have = Fit.Shares(fitted, regions, 4800, 7, false);
    for (var r = 0; r < regions.Count; r++)
    {
        if (!table.Regions.TryGetValue(regions[r].Id, out var row))
            continue;
        Console.WriteLine($"{regions[r].Id}, like {row.Like}");
        for (var k = 0; k < fitted.Kinds.Count; k++)
        {
            var shares = Enumerable.Range(0, table.Seasons.Length).Select(q => have[q][r, k]).ToArray();
            row.Shares.TryGetValue(fitted.Kinds[k].Id, out var wanted);
            if (wanted is not null || shares.Max() >= 0.05)
                Console.WriteLine($"  {fitted.Kinds[k].Id,-16} {string.Join("  ", shares.Select(share => $"{share,5:0.0}"))}   for {(wanted is null ? "-" : string.Join("  ", wanted.Select(share => $"{share,5:0.0}")))}");
        }
    }
}
