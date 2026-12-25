using System.Diagnostics;
using System.Globalization;
using System.Text;
using Xunit.Abstractions;

namespace Statventure.Game.Tests;

/// <summary>The game's battle and towns played at random (<see cref="RandomPlayer"/>).</summary>
public class RandomPlayTests(ITestOutputHelper output)
{
    /// <summary>
    /// The long run, outside the suite: with <c>STATVENTURE_RANDOM_PLAY</c> = "first seed,games,steps,minutes[,what is looked at first]" what was found
    /// is written to the file <c>STATVENTURE_RANDOM_PLAY_OUT</c>, each kind once and as small as it can be made.
    /// </summary>
    [Fact]
    public void PlaysForLong()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_RANDOM_PLAY") is not { Length: > 0 } asked)
            return;
        var parts = asked.Split(',');
        var (from, games, steps, minutes) = (int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture), int.Parse(parts[2], CultureInfo.InvariantCulture), double.Parse(parts[3], CultureInfo.InvariantCulture));
        var first = parts.ElementAtOrDefault(4);
        var file = Environment.GetEnvironmentVariable("STATVENTURE_RANDOM_PLAY_OUT")!;
        if (Environment.GetEnvironmentVariable("STATVENTURE_RANDOM_PLAY_PASSED") is { Length: > 0 } passed && File.Exists(passed))
            RandomPlayer.Passed.UnionWith(File.ReadAllLines(passed));
        var clock = Stopwatch.StartNew();
        var (played, done) = (0, 0);
        void Tell(string line) => File.AppendAllText(file, line + "\n", Encoding.UTF8);
        Tell($"# {asked}");
        for (var seed = from; seed < from + games && clock.Elapsed.TotalMinutes < minutes; seed++)
        {
            var game = RandomPlayer.Play(PlaySetup.Of(seed, first), steps);
            (played, done) = (played + 1, done + game.Steps.Count);
            if (game.Fault is not { } fault)
                continue;
            Tell($"\n== seed {seed}, step {game.Steps.Count}: {fault.Kind}");
            Tell(RandomPlayer.Smallest(game, TimeSpan.FromMinutes(Math.Min(1.5, minutes / 4))).ToString());
            RandomPlayer.Passed.Add(fault.Kind);
        }
        Tell($"# played {played} games, {done} steps, {clock.Elapsed.TotalSeconds:0} s");
        Tell("# " + string.Join(", ", RandomPlayer.Took.Select(one => $"{one.Key} {one.Value.Times}: {one.Value.Seconds:0.0} s")));
        output.WriteLine($"{played} games, {done} steps, {clock.Elapsed.TotalSeconds:0} s");
    }
}
