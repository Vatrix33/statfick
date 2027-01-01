// Plays many whole battles by the game's rules and prints what each weather, status and reaction is worth
// (Docs/Game/Combat.md, "The balance study"); see the header of Tools/Scripts/battle-study.sh, which runs it, for the arguments.
using System.Diagnostics;
using Statventure.Tools.BattleStudy;

static T? Fail<T>(string message)
{
    Console.Error.WriteLine(message);
    Environment.Exit(1);
    return default;
}

string? assets = null, cases = null, changes = null;
var (seeds, threads, asked) = (10, Environment.ProcessorCount, new List<string>());
for (var i = 0; i < args.Length; i++)
{
    string Value() => ++i < args.Length ? args[i] : Fail<string>($"{args[i - 1]} takes a value")!;
    int Count() => int.TryParse(Value(), out var number) && number > 0 ? number : Fail<int>($"{args[i - 1]} takes a number of 1 or more");
    switch (args[i])
    {
        case "--assets": assets = Value(); break;
        case "--cases": cases = Value(); break;
        case "--with": changes = Value(); break;
        case "--seeds": seeds = Count(); break;
        case "--threads": threads = Count(); break;
        case var word when word.StartsWith('-'): return Fail<int>($"unknown argument {word}");
        case var word: asked.Add(word); break;
    }
}
if (assets is null || cases is null)
    return Fail<int>("run it with Tools/Scripts/battle-study.sh");
string[] tables = [.. Study.Tables.Keys.Where(asked.Contains)];
string[] only = [.. asked.Except(tables)];
if (tables.Length == 0)
    tables = [.. Study.Tables.Keys];

var (game, proposed) = (StudyRules.Load(assets), changes is null ? null : StudyRules.Load(assets, changes));
var known = (proposed is null ? [game] : new[] { game, proposed }).SelectMany(rules => rules.Weathers.Select(weather => weather.Id).Concat(rules.Rules.Elements.Statuses.Keys).Concat(rules.Rules.Elements.Reactions.Keys)).ToHashSet();
if (only.FirstOrDefault(word => !known.Contains(word)) is { } unknown)
    return Fail<int>($"neither a table ({string.Join(", ", Study.Tables.Keys)}) nor a weather, status or reaction: {unknown}");

var clock = Stopwatch.StartNew();
var candidates = StudyCase.Read(File.ReadAllText(cases)).ToLookup(one => one.Set);
var (played, cut, longest) = (0L, 0, 0);
var options = new ParallelOptions { MaxDegreeOfParallelism = threads };

// Every case with every seed, in that order, whatever thread plays it.
Outcome[] PlayAll(IReadOnlyList<StudyCase> list, Setting setting, int times)
{
    var outcomes = new Outcome[list.Count * times];
    Parallel.For(0, outcomes.Length, options, i => outcomes[i] = Fight.Play(list[i / times], setting, i % times + 1));
    played += outcomes.Length;
    cut += outcomes.Count(one => !one.Ended);
    longest = Math.Max(longest, outcomes.Max(one => one.Actions));
    Console.Error.Write($"\r{played} fights, {clock.Elapsed.TotalSeconds:0} s ");
    return outcomes;
}

// The fights that can go either way, chosen once a run by the game as it is.
var even = new Dictionary<string, IReadOnlyList<StudyCase>>();
IReadOnlyList<StudyCase> EvenOf(string set)
{
    if (even.TryGetValue(set, out var chosen))
        return chosen;
    StudyCase[] all = [.. candidates[set]];
    var tries = PlayAll(all, new(game.Rules, null, new Spell(Spell.Plain)), EvenFights.Tries);
    return even[set] = EvenFights.Of([.. all.Select((one, i) => (one, (IReadOnlyList<Outcome>)tries[(i * EvenFights.Tries)..((i + 1) * EvenFights.Tries)]))], most: 3);
}

Study Of(StudyRules rules)
{
    var done = new Dictionary<(string Set, string Key), Outcome[]>();
    return new(rules, (key, set, setting) => done.TryGetValue((set, key), out var before) ? before : done[(set, key)] = PlayAll(EvenOf(set), setting, seeds));
}

var (now, changed) = (Of(game), proposed is null ? null : Of(proposed));
foreach (var table in tables)
{
    var rows = now.RowsOf(table, only).ToList();
    var after = changed?.RowsOf(table, only).ToList() ?? [];
    if (rows.Count + after.Count == 0)
        continue;
    Console.WriteLine($"\n| {string.Join(" | ", Study.Tables[table])} |\n|{string.Concat(Study.Tables[table].Select((_, i) => i == 0 ? "---|" : "---:|"))}");
    void Print(string name, Row row) => Console.WriteLine($"| {name} | {string.Join(" | ", row.Cells)} |");
    foreach (var row in rows)
    {
        Print(row.Name, row);
        if (after.Find(one => one.Name == row.Name) is { } other)
            Print($"{row.Name}, changed", other);
    }
    foreach (var row in after.Where(one => rows.All(other => other.Name != one.Name)))
        Print($"{row.Name}, new", row);
}
if (played == 0)
    return 0;
Console.Error.WriteLine();
Console.WriteLine($"\n{string.Join(", ", even.Select(set => $"{set.Value.Count} even fights ({set.Key})"))}, each played {seeds} ×. In points of 100, for the party; ± one standard error.");
Console.WriteLine($"{played} fights in {clock.Elapsed.TotalSeconds:0} s; the longest took {longest} actions, {cut} were cut off at {Fight.Longest}; a choice of the AI took {1000.0 * Fight.Thinking.Ticks / Stopwatch.Frequency / Fight.Thinking.Count:0.0} ms.");
return 0;
