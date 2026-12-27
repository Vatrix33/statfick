using System.Diagnostics;
using Statventure.Game.Data.World.Weather;

namespace Statventure.Tools.ClimateFit;

/// <summary>
/// The shares of time every climate is to have (shares.json; Docs/Game/World.md, "Climates").
/// </summary>
/// <param name="Seasons">The seasons' ids, in the order of the shares' numbers.</param>
/// <param name="Together">Weathers of which one gets into a region as well as the others.</param>
public sealed record ClimateTable(string[] Seasons, string[][] Together, Dictionary<string, ClimateRow> Regions);

/// <summary>One region's.</summary>
/// <param name="Like">The place on earth its weather is taken from.</param>
/// <param name="Mountain">The height says whether its rain falls as snow: only fronts of rain are born, for both.</param>
/// <param name="At">Places on its land, in its own units, where the shares hold: more than 30 km from another region if it has such.</param>
/// <param name="Shares">For each weather, percent of all time by season. The clear sky's is what the others leave.</param>
/// <param name="Aims">
/// What the fit aims at in place of a share, always inside the tolerance (GM4-P25), where only so another share comes into it: a night has
/// room for the Aurora or for Frost, and a sandstorm comes and goes through Gale. The shares stay what counts.
/// </param>
/// <param name="Closed">Weathers of which none get in from another region: at their end the neighbours' sandstorms are only Gale.</param>
public sealed record ClimateRow(string Like, bool Mountain, double[][] At, Dictionary<string, double[]> Shares, Dictionary<string, double[]>? Aims = null, string[]? Closed = null);

/// <summary>The world the climates are fitted in.</summary>
/// <param name="Places">For each region, the table's places on the continent.</param>
public sealed record FitWorld(IReadOnlyList<WeatherKind> Kinds, string Clear, IReadOnlyList<WeatherSeason> Seasons, IReadOnlyList<WeatherRegion> Regions, WeatherWind? Wind,
    double UnitsPerKm, IWeatherWorld World, IReadOnlyList<WeatherPoint[]> Places)
{
    public WeatherRules Rules(IReadOnlyList<WeatherRegion> regions) => new(Kinds, Clear, Seasons, regions, Wind, UnitsPerKm, World);
}

/// <summary>
/// Finds how many fronts, spells and clouds of a source every region needs for the table's shares, by simulating all regions at once and
/// correcting, since fronts drift into the neighbours. What a climate is made of stays as its record has it; of several things that
/// bring one weather (fog that drifts from the shore, fog that stands) each keeps its part of the number. Only numbers change: those,
/// and how much a region lets in, where the neighbours' fronts alone bring more than its share.
/// </summary>
public sealed class Fit
{
    /// <summary>The most of anything in 30 days, of what begins at an hour of the day, and how often over the whole time could be filled with what lasts for days.</summary>
    const double Most = 300, MostNights = 30, MostOver = 8;

    /// <summary>With less of a mountain's land below the snow line than this, no heavy rain is born for it.</summary>
    const double LeastBelow = 0.3;

    readonly FitWorld _world;
    readonly ClimateTable _table;
    readonly Dictionary<string, int> _kinds;
    readonly int[] _group;
    readonly double[][,] _want;
    readonly Dictionary<(int Region, string Weather), Number> _numbers = [];
    readonly double[,] _let;
    readonly bool[,] _closed;

    /// <summary>How much of a weather is born in a region by season, all that brings it together.</summary>
    sealed record Number(double[] BySeason, double Weight, double Most);

    public Fit(FitWorld world, ClimateTable table)
    {
        _world = world;
        _table = table;
        _kinds = Enumerable.Range(0, world.Kinds.Count).ToDictionary(k => world.Kinds[k].Id);
        if (!table.Seasons.SequenceEqual(world.Seasons.Select(season => season.Id)))
            throw new ArgumentException("the table's seasons aren't the world's");
        _group = [.. Enumerable.Range(0, world.Kinds.Count)];
        foreach (var group in table.Together)
            foreach (var id in group)
                _group[Kind(id)] = Kind(group[0]);
        _want = [.. table.Seasons.Select(_ => new double[world.Regions.Count, world.Kinds.Count])];
        _let = new double[world.Regions.Count, world.Kinds.Count];
        _closed = new bool[world.Regions.Count, world.Kinds.Count];
        for (var r = 0; r < world.Regions.Count; r++)
        {
            var climate = world.Regions[r].Climate ?? new();
            for (var k = 0; k < world.Kinds.Count; k++)
                _let[r, k] = climate.LettingIn.GetValueOrDefault(world.Kinds[_group[k]].Id, 1);
            if (!table.Regions.TryGetValue(world.Regions[r].Id, out var row))
                continue;
            foreach (var (id, shares) in row.Shares.Concat(row.Aims ?? []))
                for (var q = 0; q < shares.Length; q++)
                    _want[q][r, Kind(id)] = shares[q];
            foreach (var id in row.Closed ?? [])
            {
                _closed[r, _group[Kind(id)]] = true;
                _let[r, _group[Kind(id)]] = 0;
            }
            foreach (var id in row.Shares.Keys.Where(id => id != world.Clear))
                _numbers[(r, id)] = Now(climate, id, [.. table.Seasons.Select((_, q) => Wanted(r, Kind(id), q))]);
        }
    }

    bool Parted(int r, int k) => _world.Kinds[k].Heights.Count > 0 && _table.Regions[_world.Regions[r].Id].Mountain;

    /// <summary>The snow a mountain's lightest rain is higher up; for everything else the weather itself.</summary>
    int Above(int r, int k) => Parted(r, k) && _world.Kinds[Kind(_world.Kinds[k].EasesTo!)].Heights.Count == 0 ? Kind(_world.Kinds[k].Heights[0].Becomes) : k;

    /// <summary>
    /// The share a weather's own fronts are to bring in a season. On a mountain the lightest rain's bring its snow as well, so it is their
    /// sum, and the heavier ones only count for the land below the snow line.
    /// </summary>
    double Wanted(int r, int k, int season)
    {
        var want = _want[season][r, k];
        if (Above(r, k) is var above && above != k)
            return want + _want[season][r, above];
        if (!Parted(r, k))
            return want;
        var below = Below(r, k, season);
        return below < LeastBelow ? 0 : want * below;
    }

    int Kind(string id) => _kinds.TryGetValue(id, out var kind) ? kind : throw new ArgumentException($"the table's \"{id}\" is no weather");

    /// <summary>What the record has of a weather, and where it has nothing yet, a first guess.</summary>
    Number Now(WeatherClimate climate, string id, double[] shares)
    {
        var spells = climate.Spells.Where(spell => spell.Weather == id && !spell.Always).ToList();
        var sources = climate.Sources.Where(source => source.Weather == id).ToList();
        var weight = climate.Fronts.GetValueOrDefault(id) + spells.Sum(spell => spell.Per30Days) + sources.Sum(source => source.Per30Days);
        var most = spells.Any(spell => spell.From is not null) && sources.Count == 0 ? MostNights : spells.Count > 0 && sources.Count == 0 ? Math.Min(Most, MostOver * 720 / spells.Max(spell => spell.Lasts!.Usual)) : Most;
        var numbers = _table.Seasons.Select((season, q) => shares[q] == 0 ? 0 :
            (climate.Seasons.TryGetValue(season, out var fronts) && fronts.TryGetValue(id, out var own) ? own : climate.Fronts.GetValueOrDefault(id))
            + spells.Sum(spell => spell.Seasons.GetValueOrDefault(season, spell.Per30Days)) + sources.Sum(source => source.Seasons.GetValueOrDefault(season, source.Per30Days)));
        return new([.. numbers.Select((number, q) => shares[q] == 0 || number > 0 ? number : Math.Max(Least(shares[q]), shares[q] / 4))], weight, most);
    }

    static double Least(double share) => 0.005 + 0.01 * share;

    /// <summary>The regions with the numbers as they stand.</summary>
    public WeatherRegion[] Regions() => [.. _world.Regions.Select((region, r) => _table.Regions.ContainsKey(region.Id) ? region with { Climate = Climate(r, region.Climate!) } : region)];

    WeatherClimate Climate(int r, WeatherClimate climate)
    {
        var bySeason = _table.Seasons.ToDictionary(season => season, _ => new Dictionary<string, double>());
        foreach (var id in climate.Fronts.Keys)
            if (climate.Fronts[id] > 0 && _numbers.TryGetValue((r, id), out var number) && !Even(number))
                for (var q = 0; q < _table.Seasons.Length; q++)
                    bySeason[_table.Seasons[q]][id] = Rounded(number.BySeason[q] * climate.Fronts[id] / number.Weight);
        return climate with
        {
            Fronts = climate.Fronts.ToDictionary(front => front.Key, front => Year(front.Key, front.Value)),
            Seasons = bySeason.Where(season => season.Value.Count > 0).ToDictionary(season => season.Key, IReadOnlyDictionary<string, double> (season) => season.Value),
            Spells = [.. climate.Spells.Select(spell => spell.Always ? spell : spell with { Per30Days = Year(spell.Weather, spell.Per30Days), Seasons = Own(spell.Weather, spell.Per30Days, spell.Seasons) })],
            Sources = [.. climate.Sources.Select(source => source with { Per30Days = Year(source.Weather, source.Per30Days), Seasons = Own(source.Weather, source.Per30Days, source.Seasons) })],
            LettingIn = Enumerable.Range(0, _world.Kinds.Count).Where(k => k != Kind(_world.Clear) && _let[r, _group[k]] < 0.995)
                .ToDictionary(k => _world.Kinds[k].Id, k => Math.Round(_let[r, _group[k]], 2)),
        };

        double Year(string id, double now) => now > 0 && _numbers.TryGetValue((r, id), out var number)
            ? Rounded(number.BySeason.Select((count, q) => count * _world.Seasons[q].Days).Sum() / _world.Seasons.Sum(season => season.Days) * now / number.Weight) : now;

        IReadOnlyDictionary<string, double> Own(string id, double now, IReadOnlyDictionary<string, double> seasons) => now > 0 && _numbers.TryGetValue((r, id), out var number)
            ? Even(number) ? new Dictionary<string, double>() : _table.Seasons.Select((season, q) => (season, Rounded(number.BySeason[q] * now / number.Weight))).ToDictionary() : seasons;
    }

    static bool Even(Number number) => number.BySeason.All(count => count == number.BySeason[0]);

    /// <summary>To three figures: more say nothing.</summary>
    static double Rounded(double number)
    {
        if (number <= 0)
            return 0;
        var digits = 2 - (int)Math.Floor(Math.Log10(number));
        return Math.Round(number, Math.Clamp(digits, 0, 6));
    }

    /// <param name="rounds">How often all is simulated and corrected.</param>
    /// <param name="days">How long each time; the last quarter of the rounds four times as long, with smaller corrections.</param>
    public void Run(int rounds, int days, Action<string> say)
    {
        var watch = Stopwatch.StartNew();
        for (var round = 0; round < rounds; round++)
        {
            var last = round >= rounds * 3 / 4;
            var late = round >= rounds / 2;
            var have = Shares(_world, Regions(), last ? days * 4 : days, 1000 + (ulong)round, true);
            var (worst, where) = (0.0, "");
            for (var r = 0; r < _world.Regions.Count; r++)
                if (_table.Regions.TryGetValue(_world.Regions[r].Id, out var row))
                    foreach (var id in row.Shares.Keys.Where(id => id != _world.Clear))
                        Correct(r, id, have, last ? 0.18 : late ? 0.35 : 0.6, last ? 0.005 : late ? 0.02 : 0.05, ref worst, ref where);
            if (round % 5 == 4 || round == rounds - 1)
                say($"round {round + 1} of {rounds}: the farthest off is {where}, {watch.Elapsed.TotalSeconds:0} s");
        }
    }

    void Correct(int r, string id, double[][,] have, double strength, double step, ref double worst, ref string where)
    {
        var k = Kind(id);
        var number = _numbers[(r, id)];
        var seasons = Enumerable.Range(0, _table.Seasons.Length).ToArray();
        if (number.Weight == 0)
        {
            // only the neighbours bring it: the year's share by how much of it gets in
            double brought = seasons.Average(q => have[q][r, k]), wanted = seasons.Average(q => _want[q][r, k]);
            _let[r, _group[k]] = Math.Clamp(_let[r, _group[k]] + (brought > wanted * 1.1 ? -step : brought < wanted * 0.9 ? step * 0.75 : 0), 0, 1);
            return;
        }
        var above = Above(r, k);
        double Have(int q) => have[q][r, k] + (above != k ? have[q][r, above] : 0);
        double Want(int q) => Wanted(r, k, q);
        foreach (var q in seasons)
        {
            var want = Want(q);
            if (want == 0)
                continue;
            var now = Math.Max(Have(q), want / 30);
            if (Math.Abs(now - want) > worst)
                (worst, where) = (Math.Abs(now - want), $"{_world.Regions[r].Id}, {_table.Seasons[q]}, {id}: {now:0.0} % for {want:0.0}");
            number.BySeason[q] = Math.Clamp(number.BySeason[q] * Math.Pow(want / now, strength), Least(want), number.Most);
        }
        // still more than its share though hardly any are born here: less of the neighbours' gets in
        if (_closed[r, _group[k]])
            return;
        if (seasons.Any(q => Have(q) > 1.2 * Want(q) + 0.1 && number.BySeason[q] <= Least(Want(q)) * 1.5))
            _let[r, _group[k]] = Math.Max(0, _let[r, _group[k]] - step);
        else if (seasons.All(q => Want(q) == 0 || number.BySeason[q] > Least(Want(q)) * 3))
            _let[r, _group[k]] = Math.Min(1, _let[r, _group[k]] + step / 2);
    }

    /// <summary>The part of a mountain's places where a rain stays rain in a season.</summary>
    double Below(int r, int k, int season) =>
        _world.Places[r].Count(place => _world.World.HeightAt(r, place) < _world.Kinds[k].Heights[0].Above + _world.Seasons[season].SnowLine) / (double)_world.Places[r].Length;

    /// <summary>
    /// The shares of time in percent: by season, then region and weather, over the regions' places.
    /// </summary>
    /// <param name="own">Only the days that have the season's own numbers, a day's grace for what was born before.</param>
    public static double[][,] Shares(FitWorld world, IReadOnlyList<WeatherRegion> regions, int days, ulong seed, bool own)
    {
        const int block = 10;
        const double every = 160, day = 1440;
        var kinds = Enumerable.Range(0, world.Kinds.Count).ToDictionary(k => world.Kinds[k].Id);
        double[][,] New() => [.. world.Seasons.Select(_ => new double[regions.Count, world.Kinds.Count])];
        var sum = New();
        var gate = new object();
        Parallel.For(0, days / block, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(6, Environment.ProcessorCount - 2)) }, () => (Counts: New(), Rules: world.Rules(regions)), (number, _, mine) =>
        {
            for (double minute = number * block * day + 80; minute < (number + 1) * block * day; minute += every)
            {
                var mix = mine.Rules.Year.MixAt(minute);
                if (own && (mix.Part > 0 || mine.Rules.Year.MixAt(minute - day).Part > 0))
                    continue;
                for (var r = 0; r < regions.Count; r++)
                    foreach (var place in world.Places[r])
                        mine.Counts[mix.Season][r, kinds[mine.Rules.WeatherAt(seed, place, minute).Kind.Id]]++;
            }
            return mine;
        }, mine =>
        {
            lock (gate)
                for (var q = 0; q < sum.Length; q++)
                    for (var r = 0; r < regions.Count; r++)
                        for (var k = 0; k < world.Kinds.Count; k++)
                            sum[q][r, k] += mine.Counts[q][r, k];
        });
        foreach (var season in sum)
            for (var r = 0; r < regions.Count; r++)
            {
                var all = Enumerable.Range(0, world.Kinds.Count).Sum(k => season[r, k]);
                for (var k = 0; k < world.Kinds.Count; k++)
                    season[r, k] *= 100 / Math.Max(1, all);
            }
        return sum;
    }
}
