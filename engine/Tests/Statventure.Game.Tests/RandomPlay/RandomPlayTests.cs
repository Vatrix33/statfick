using System.Diagnostics;
using System.Globalization;
using System.Text;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Screens.Shops;
using Statventure.Tests.Infrastructure;
using Xunit.Abstractions;

namespace Statventure.Game.Tests;

/// <summary>The game's battle and towns played at random (<see cref="RandomPlayer"/>).</summary>
public class RandomPlayTests(ITestOutputHelper output)
{
    /// <summary>A few games of a few steps, always the same ones: nothing the player does breaks a rule.</summary>
    [Theory]
    [InlineData(3, "battle")]
    [InlineData(5, "battle")]
    [InlineData(4, "blacksmith")]
    [InlineData(6, "apothecary")]
    public void AnythingMayBeDone(int seed, string first)
    {
        var game = RandomPlayer.Play(PlaySetup.Of(seed, first), 40);
        Assert.True(game.Fault is null, game.ToString());
        Assert.True(game.Steps.Count > 20, $"only {game.Steps.Count} steps");
    }

    /// <summary>What the rules once took for faults and is none: a sheet changed while a battle that is over still shows, and a UI scale that leaves the smallest window less than 320 px. And a double click on the rewards' button, whose second press levelled the hero up below (GM5-189).</summary>
    [Theory]
    [InlineData("a double click on the rewards")]
    [InlineData("a stat changed after the battle")]
    [InlineData("the smallest window at 358 %")]
    public void NoRuleIsTooStrict(string what)
    {
        const string run = "#combat-actions button[data-action=\"run\"]", attack = "#combat-actions button[data-action=\"attack\"]";
        var (setup, steps) = what switch
        {
            "a double click on the rewards" => (new PlaySetup(3640) { First = "apothecary", Width = 820, Height = 600, Hero = "mighty", Pack = 1, Companions = 7 },
                new PlayStep[] { new("fight"), new("click", "#battle-speed"), new("click", attack), new("twice", "#combat-loot-keep") }),
            "a stat changed after the battle" => (new PlaySetup(3235) { First = "blacksmith", Race = "vampire", Pack = 0, Fight = "test", Enemies = 1 },
                [new("fight"), new("click", run), new("click", "#combat-sheet-button"), new("click", "#stats-grid button.stat-stepper@@10"), new("reopen")]),
            _ => (new(3523) { Width = 820, Height = 600, Hero = "weak", Fight = "test", Companions = 7 }, [new("set", "zoom", 7)]),
        };
        using var world = new PlayWorld(setup);
        var rules = new PlayRules(world);
        foreach (var step in steps)
        {
            rules.Look(step);
            var did = false;
            var log = GameTesting.CaptureLog(() => did = world.Do(step));
            Assert.True(did, step.ToString());
            Assert.Empty(rules.Check(step, did, log, closely: true));
        }
        // It came to what is meant.
        if (what.StartsWith("a double", StringComparison.Ordinal))
            Assert.True(world.Session.Battle is null && world.Session.Current!.Hero is { Level: 60, Experience: 340 }, $"{world.Session.Current?.Hero.Level}, {world.Session.Current?.Hero.Experience}");
        else if (what.StartsWith("a stat", StringComparison.Ordinal))
            Assert.True(world.Session.Battle!.Find("player")!.Sheet.Mana == 96, $"{world.Session.Battle.Find("player")!.Sheet.Mana}");
        else
            Assert.True(world.Document.Zoom > 3.5f, $"{world.Document.Zoom}");
    }

    /// <summary>Each rule notices what it stands for, here done behind the page's back after a step in which nothing is wrong.</summary>
    [Fact]
    public void EveryRuleNoticesWhatItStandsFor()
    {
        static string[] Found(string first, PlayStep step, Action<PlayWorld> wrong)
        {
            using var world = new PlayWorld(new(1) { First = first, Purse = first == "general" ? 0 : 1 });
            var rules = new PlayRules(world);
            // (Left on another's turn, a battle goes on with it as it is opened: nothing to compare.)
            for (var i = 0; step.Act == "reopen" && world.Session.Battle is { Outcome: null, Waiting: null, Current.IsHero: false } && i < 99; i++)
                world.H.Wait(.5);
            rules.Look(step);
            Assert.True(world.Do(step), step.ToString());
            Assert.Empty(rules.Check(step, did: true, [], closely: true));
            var log = GameTesting.CaptureLog(() => wrong(world));
            return [.. rules.Check(step, did: true, log, closely: true).Select(fault => fault.Rule).Distinct()];
        }
        static void Change(PlayWorld world, Func<ActorSheet, ActorSheet> how) => world.Session.Change(save => save with { Hero = how(save.Hero) });
        PlayStep wait = new("wait", "", .1), escape = new("key", "Escape");

        Assert.Contains("quiet", Found("pack", wait, _ => Log.Error("Test", "something is wrong")));
        Assert.Contains("bounds", Found("pack", wait, world => Change(world, hero => hero with { Hp = 99999 })));
        Assert.Contains("alive", Found("battle", wait, world => world.S.Q("#combat-view").Hidden = true));
        Assert.Contains("focus", Found("pack", wait, world => world.S.Q("#stat-strength").Focus()));
        Assert.Contains("escape", Found("apothecary", escape, world => world.H.Ui.Commands.Run(ApothecaryScreen.OpenCommand)));
        Assert.Contains("fits", Found("battle", wait, world =>
        {
            var text = world.S.Q("#combat-view").Append("p", "too-long", "Unbreakable");
            text.SetStyle("width", "20px");
            text.SetStyle("white-space", "nowrap");
        }));
        Assert.Contains("fits", Found("pack", wait, world => world.S.Q(".spell-entry-name > span").SetStyle("max-width", "9px")));
        Assert.Contains("accounts", Found("apothecary", wait, world => Change(world, hero => hero with { Purse = hero.Purse with { Gold = hero.Purse.Gold + 1 } })));
        Assert.Contains("truth", Found("battle", wait, world => world.S.Q("#combat-ap").TextContent = "9 / 9"));
        Assert.Contains("off", Found("general", new("click", "#shop-stock-list button[data-buy-item]"), world => Change(world, hero => hero with { Purse = hero.Purse with { Gold = 7 } })));
        Assert.Contains("end", Found("battle", wait, world => world.Session.LeaveBattle()));
        // (One opened again that isn't as it was left.)
        Assert.Contains("end", Found("battle", new("reopen"), world => world.Session.Battle!.Find("player")!.Sheet = world.Session.Current!.Hero with { Mana = 1 }));
        Assert.Contains("closed", Found("battle", new("end"), world => world.Document.EventLoop.SetTimeout(() => { }, 9)));
    }

    /// <summary>
    /// The long run, outside the suite: with <c>STATVENTURE_RANDOM_PLAY</c> = "first seed,games,steps,minutes[,what is looked at first[,mod]]" what was found
    /// is written to the file <c>STATVENTURE_RANDOM_PLAY_OUT</c>, each kind once and as small as it can be made.
    /// </summary>
    [Fact]
    public void PlaysForLong() => Long("STATVENTURE_RANDOM_PLAY", output);

    /// <summary>What the variable asks for, played.</summary>
    internal static void Long(string variable, ITestOutputHelper output)
    {
        if (Environment.GetEnvironmentVariable(variable) is not { Length: > 0 } asked)
            return;
        var parts = asked.Split(',');
        var (from, games, steps, minutes) = (int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture), int.Parse(parts[2], CultureInfo.InvariantCulture), double.Parse(parts[3], CultureInfo.InvariantCulture));
        var (first, modded) = (parts.ElementAtOrDefault(4) is { Length: > 0 } named ? named : null, parts.ElementAtOrDefault(5) == "mod");
        var file = Environment.GetEnvironmentVariable("STATVENTURE_RANDOM_PLAY_OUT")!;
        if (Environment.GetEnvironmentVariable("STATVENTURE_RANDOM_PLAY_PASSED") is { Length: > 0 } passed && File.Exists(passed))
            RandomPlayer.Passed.UnionWith(File.ReadAllLines(passed));
        var clock = Stopwatch.StartNew();
        var (played, done) = (0, 0);
        void Tell(string line) => File.AppendAllText(file, line + "\n", Encoding.UTF8);
        Tell($"# {asked}");
        RandomPlayer.Doing = (seed, at, step) => File.WriteAllText(file + ".now", $"seed {seed}, step {at}: {step}, {clock.Elapsed.TotalSeconds:0} s");
        for (var seed = from; seed < from + games && clock.Elapsed.TotalMinutes < minutes; seed++)
        {
            var game = RandomPlayer.Play(PlaySetup.Of(seed, first, modded), steps);
            (played, done) = (played + 1, done + game.Steps.Count);
            if (game.Fault is not { } fault)
                continue;
            Tell($"\n== seed {seed}, step {game.Steps.Count}: {fault.Kind}");
            Tell(RandomPlayer.Smallest(game, TimeSpan.FromMinutes(Math.Min(1.5, minutes / 4))).ToString());
            RandomPlayer.Passed.Add(fault.Kind);
        }
        Tell($"# played {played} games, {done} steps, {clock.Elapsed.TotalSeconds:0} s");
        Tell("# " + string.Join(", ", RandomPlayer.Took.Select(one => $"{one.Key} {one.Value.Times}: {one.Value.Seconds:0.0} s")));
        Tell("# " + string.Join(", ", PlayRules.Met.Select(one => $"{one.Key} ×{one.Value}")));
        output.WriteLine($"{played} games, {done} steps, {clock.Elapsed.TotalSeconds:0} s");
    }
}

/// <summary>The same with the battle's figures, for <c>STATVENTURE_RANDOM_PLAY_FIGURES</c>.</summary>
[Collection("GPU")]
public class RandomPlayWithFiguresTests(GpuFixture gpu, ITestOutputHelper output)
{
    [Fact]
    public void PlaysForLong()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_RANDOM_PLAY_FIGURES") is not { Length: > 0 })
            return;
        using var data = new LiveViewData(shipped: true);
        RandomPlayer.Drawn = (gpu.Device, data);
        try
        {
            RandomPlayTests.Long("STATVENTURE_RANDOM_PLAY_FIGURES", output);
        }
        finally
        {
            RandomPlayer.Drawn = null;
        }
    }
}
