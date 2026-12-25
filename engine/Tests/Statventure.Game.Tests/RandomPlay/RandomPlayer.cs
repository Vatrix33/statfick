using System.Diagnostics;
using Statventure.Game.Settings;
using Statventure.Graphics;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>A game played at random: what it began with, what was done, and the first thing that didn't hold.</summary>
sealed record PlayedGame(PlaySetup Setup, IReadOnlyList<PlayStep> Steps, PlayFault? Fault)
{
    public override string ToString() => $"{Fault}\n  {Setup}\n  [\n    {string.Join(",\n    ", Steps)}\n  ]";
}

/// <summary>
/// The player who does anything mouse and keyboard can do, from a seed: whatever can be pressed on the topmost window or the page, the
/// keys, the wheel, the settings, the window's size, waiting or not. <see cref="PlayRules"/> looks on; what it finds is played again
/// with steps left out, for as long as it comes back (<see cref="Smallest"/>).
/// </summary>
static class RandomPlayer
{
    /// <summary>Kinds of faults that are known and passed over (a long run would only find the first again).</summary>
    public static HashSet<string> Passed { get; } = [];

    /// <summary>The GPU and the data the battle's figures are played with; none: the page alone.</summary>
    public static (GpuDevice Device, LiveViewData Data)? Drawn { get; set; }

    /// <summary>Told each step before it is done: where a game stands that doesn't come to an end.</summary>
    public static Action<int, int, PlayStep>? Doing { get; set; }

    /// <summary>How often each kind of step was done, and how long all of them took, seconds; "checks" the looking on.</summary>
    public static SortedDictionary<string, (int Times, double Seconds)> Took { get; } = [];

    static void Add(string kind, Stopwatch clock)
    {
        var (times, seconds) = Took.GetValueOrDefault(kind);
        Took[kind] = (times + 1, seconds + clock.Elapsed.TotalSeconds);
        clock.Restart();
    }

    // What the windows are there for.
    static readonly string[] Wanted = ["data-action", "data-combat-ability", "data-buy-item", "data-sell-item", "data-shop-tab", "data-reforge-slot", "data-reforge-piece", "data-reforge-part", "data-use-recipe", "data-cauldron-add",
        "data-cauldron-pack", "data-cauldron-brew"];

    static readonly string[] Making = ["[data-reforge-choose]", "[data-cauldron-brew]", "#reforge-button", "[data-reforge-part]", "[data-reforge-piece]", "[data-reforge-slot]", "[data-use-recipe]", "#shop-reforge-mode:not(.is-active)",
        "#apothecary-brewing-mode:not(.is-active)"];

    // The race's seal leads to the carousel, which this world hasn't; the picker's files and the save's import would leave the game.
    static readonly string[] NotPressed = ["race-select-button"];

    /// <summary>Plays <paramref name="steps"/> steps from a setup's seed; stops at the first fault.</summary>
    public static PlayedGame Play(PlaySetup setup, int steps)
    {
        var random = new System.Random(setup.Seed * 7919 + 13);
        var done = new List<PlayStep>();
        PlayFault? fault = null;
        PlayWorld? world = null;
        PlayRules? rules = null;
        try
        {
            fault = Guarded(() =>
            {
                world = new PlayWorld(setup, Drawn);
                rules = new PlayRules(world);
                return true;
            }, new PlayStep("open"), () => rules, closely: true);
            for (var i = 0; i <= steps && fault is null; i++)
            {
                var step = i < steps ? Next(random, world!) : new("end");
                var did = false;
                var closely = random.Next(6) == 0;
                Doing?.Invoke(setup.Seed, i, step);
                rules!.Look(step);
                fault = Guarded(() => did = world!.Do(step), step, () => rules, closely);
                if (did || fault is not null)
                    done.Add(step);
            }
        }
        finally
        {
            world?.Dispose();
        }
        return new(setup, done, fault);
    }

    // Does it with the log listened to, and has it checked.
    static PlayFault? Guarded(Func<bool> act, PlayStep step, Func<PlayRules?> rules, bool closely)
    {
        try
        {
            var clock = Stopwatch.StartNew();
            var did = false;
            var log = GameTesting.CaptureLog(() => did = act());
            Add(step.Act, clock);
            if (step.Act == "open")
                return log.FirstOrDefault(line => line.StartsWith("Error", StringComparison.Ordinal)) is { } red ? new("quiet", red.Split('\n')[0]) : null;
            PlayFault? found = null;
            GameTesting.CaptureLog(() => found = rules()!.Check(step, did, log, closely).FirstOrDefault(fault => !Passed.Contains(fault.Kind)));
            Add(closely ? "looking closely" : "looking", clock);
            return found;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return new("quiet", $"{e.GetType().Name}: {e.Message.Split('\n')[0]} ~ {e.StackTrace}");
        }
    }

    /// <summary>Plays the steps written down; the first fault, looked for closely after every step (or only of <paramref name="kind"/>).</summary>
    public static (PlayFault? Fault, int Steps) Again(PlaySetup setup, IReadOnlyList<PlayStep> steps, string? kind = null)
    {
        PlayWorld? world = null;
        PlayRules? rules = null;
        try
        {
            if (Guarded(() =>
                {
                    world = new PlayWorld(setup, Drawn);
                    rules = new PlayRules(world);
                    return true;
                }, new("open"), () => rules, closely: false) is { } early && (kind is null || early.Kind == kind))
                return (early, 0);
            for (var i = 0; i < steps.Count; i++)
            {
                rules!.Look(steps[i]);
                var fault = Guarded(() => world!.Do(steps[i]), steps[i], () => rules, closely: kind is null || kind.StartsWith("fits", StringComparison.Ordinal));
                if (fault is not null && (kind is null || fault.Kind == kind))
                    return (fault, i + 1);
            }
            return (null, steps.Count);
        }
        finally
        {
            world?.Dispose();
        }
    }

    /// <summary>The same fault with as few steps, and as plain a beginning, as it still comes with.</summary>
    public static PlayedGame Smallest(PlayedGame game, TimeSpan atMost)
    {
        var clock = Stopwatch.StartNew();
        var (setup, steps, kind) = (game.Setup, game.Steps.ToList(), game.Fault!.Kind);
        var fault = game.Fault;
        bool Comes(PlaySetup how, List<PlayStep> what)
        {
            var (found, count) = Again(how, what, kind);
            if (found is null)
                return false;
            (setup, steps, fault) = (how, what[..count], found);
            return true;
        }
        if (!Comes(setup, steps))
            return game;
        // (The last step is the one it comes with.)
        for (var size = Math.Max(1, steps.Count / 2); clock.Elapsed < atMost;)
        {
            var cut = false;
            for (var at = 0; at < steps.Count - 1 && clock.Elapsed < atMost;)
            {
                var without = steps.ToList();
                without.RemoveRange(at, Math.Min(size, steps.Count - 1 - at));
                if (Comes(setup, without))
                    cut = true;
                else
                    at += size;
            }
            if (!cut && size == 1)
                break;
            size = Math.Max(1, cut ? Math.Min(size, Math.Max(1, steps.Count / 2)) : size / 2);
        }
        foreach (var plainer in new Func<PlaySetup, PlaySetup>[]
        {
            s => s with { Width = 1440, Height = 950 }, s => s with { Scale = 1 }, s => s with { Zoom = 0 }, s => s with { Theme = GameTheme.Dark }, s => s with { LongNames = false }, s => s with { Race = "human" },
            s => s with { Companions = 0 }, s => s with { Enemies = 1 }, s => s with { Fight = "band" }, s => s with { Hero = "captures" }, s => s with { Pack = 0 }, s => s with { Pack = 6 }, s => s with { Purse = 1 },
            s => s with { Animated = true }, s => s with { Fast = false }, s => s with { Slow = false }, s => s with { ReducedMotion = false }, s => s with { Place = "" }, s => s with { Carriage = false }, s => s with { Dev = true },
        })
            if (clock.Elapsed < atMost && plainer(setup) is var other && other != setup)
                Comes(other, steps);
        return new(setup, steps, fault);
    }

    // ---------- What to do next ----------

    static T Pick<T>(System.Random random, params T[] of) => of[random.Next(of.Length)];

    static readonly string[] Keys = ["Tab", "Tab", "Tab", "Shift+Tab", "Enter", "Enter", " ", " ", "Escape", "Escape", "ArrowDown", "ArrowUp", "ArrowLeft", "ArrowRight", "Home", "End", "PageDown", "Delete", "a", "1", "F2", "F10"];

    static PlayStep Next(System.Random random, PlayWorld world)
    {
        var dice = random.Next(1000);
        var top = world.H.Ui.Windows.Top;
        // Every other player means to win: one who only tries things out flees before long.
        var fights = world.Setup.Seed % 2 == 0;
        if (fights && top is null && world.Battles.Showing && random.Next(3) == 0)
            return new("click", "#combat-actions button[data-action=\"attack\"]");
        // A reforge and a brew take presses in their order: every third player goes for them, the furthest there is first.
        if (world.Setup.Seed % 3 == 0 && top is { Id: "shop-modal" or "apothecary-modal" } && random.Next(2) == 0)
            foreach (var next in Making)
                if (top.Descendants().Where(one => one.Matches(next) && PlayWorld.Laid(one) && one.GetAttribute("aria-disabled") != "true").ToList() is { Count: > 0 } on && random.Next(3) > 0 && world.Name(on[random.Next(on.Count)]) is { } made)
                    return new("click", made);
        if (dice < 560)
        {
            // Something that can be pressed: of the topmost window, or the page.
            var scope = top ?? world.Document.Body;
            var there = scope.Descendants().Where(one => one.Tag is "button" or "input" or "select" or "summary" or "a" or "option" || one.HasAttribute("tabindex"))
                .Where(one => PlayWorld.Laid(one) && one.Style is { IsInert: false } && !NotPressed.Contains(one.Id) && !(fights && one.GetAttribute("data-action") == "run" && dice % 9 > 0) && (top is not null || !one.Ancestors().Any(up => up.HasClass("modal-layer")))).ToList();
            // What closes the window is one of many, so that something else is done in it; what it is there for comes more often.
            var wanted = there.Where(one => Wanted.Any(one.HasAttribute) || one.HasClass("item-use-button") || one.Id is "reforge-button" or "combat-item-button" || one.Ancestors().Any(up => up.HasClass("reforge-option"))).ToList();
            var from = wanted.Count > 0 && random.Next(3) == 0 ? wanted : there;
            if (from.Count > 0 && world.Name(from[random.Next(from.Count)]) is { } name)
                return random.Next(13) switch
                {
                    0 => new("twice", name),
                    1 => new("click-key", $"{name}&&{Pick(random, "Enter", "Escape", " ", "Tab")}"),
                    2 => new("hover", name),
                    3 => new("focus", name),
                    // Pressed, and let go somewhere else; or with the other button.
                    5 => random.Next(2) == 0 ? new("drag", name, random.NextDouble(), random.NextDouble()) : new("right", name),
                    4 when world.Find(name) is { Tag: "input" } => new("value", $"{name}&&{Pick(random, "0", "1", "7", "50", "51", "-3", "", "1e9", "999999999", "abc", "2.5")}"),
                    4 when world.Find(name) is { Tag: "select" } select => new("value", $"{name}&&{random.Next(Math.Max(1, select.Descendants().Count(one => one.Tag == "option")))}"),
                    _ => new("click", name),
                };
        }
        if (dice < 760)
            return random.Next(8) == 0 ? new("keys", $"{Pick(random, Keys)}&&{Pick(random, Keys)}") : new(random.Next(10) == 0 ? "hold" : "key", Pick(random, Keys));
        if (dice < 860)
            return new("wait", X: Pick(random, .05, .2, .5, 1, 1, 2, 4, 12));
        if (dice < 880)
            return new("point", X: random.NextDouble(), Y: random.NextDouble());
        if (dice < 900)
            return new("wheel", Pick(random, "up", "down", "down"), random.NextDouble(), random.NextDouble());
        if (dice < 908)
            return new("set", Pick(random, "pace", "speed", "speed", "animations", "theme", "dev"));
        if (dice < 914)
            return new("set", "zoom", Pick(random, 0, 0, .5, 1, -1, -2, 2));
        if (dice < 924)
        {
            var (width, height) = Pick(random, (820, 600), (820, 600), (1440, 950), (1000, 640), (900, 1200), (2560, 1440));
            return new("size", X: width, Y: height);
        }
        if (dice < 928)
            return Pick(random, new PlayStep("still"), new("leave"), new("away"), new("minimize", X: 3));
        if (dice < 945)
            return new("clock", X: Pick(random, 1, 30, 300, 720, 1440, 10000));
        if (dice < 951)
            return new("place", Pick(random, "", "alderkeep", "millhaven", "ravenwatch"));
        if (dice < 965)
            return new("fight");
        if (dice < 968)
            return new("type", Pick(random, "7", "12", "abc", "-1"));
        if (dice < 970)
            return new("reopen");
        if (Drawn is not null && random.Next(20) == 0)
            return new("draw");
        if (dice < 973)
            return new("drag", "#battle-stage", random.NextDouble(), random.NextDouble());
        // (Nothing on a window opens these: a key or a button of the page does.)
        if (top is not null)
            return new("key", "Escape");
        return new("run", Pick(random, "open-battle", "open-battle", "open-battle-setup", "open-inventory", "open-inventory primaryHand", "open-inventory", "open-item-catalogue", "open-shop blacksmith", "open-shop tailor", "open-shop general",
            "open-apothecary", "open-apothecary", "open-settings", "open-menu", "open-sheet"));
    }
}
