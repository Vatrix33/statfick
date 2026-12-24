using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.BattleOldScreenTests;

namespace Statventure.Game.Tests;

/// <summary>
/// What stands over the battle's figures beside the old page (GM5 step C4): step C1's captures with their own fighters and
/// those figures' sizes. Every plate, marker and icon row, the turn list, the banner and the numbers with their texts are
/// where Chromium had them. The figures themselves are masked there.
/// </summary>
public class BattleOldStageTests
{
    const string AverageBox = "-31.5 -110.6 91 114.6";

    /// <summary>A fighter as a capture shows it.</summary>
    sealed record Shown(string Id, string Name, bool Ally, HashSet<string> Classes, float Scale, float Feet, float Width, bool Average);

    static float Px(UiElement element, string name) =>
        float.Parse(Regex.Match(element.GetAttribute("style")!, $@"(?<![-\w]){Regex.Escape(name)}: ([-\d.]+)").Groups[1].Value, CultureInfo.InvariantCulture);

    static Shown Of(UiElement actor) => new(actor.GetAttribute("data-combat-target")!, actor.Descendants().First(e => e.HasClass("battle-actor-name")).TextContent, actor.HasClass("team-ally"),
        [.. actor.ClassName.Split(' ')], Px(actor, "--sprite-scale"), Px(actor, "top") + Px(actor, "--feet-y"), Px(actor, "width"), actor.Descendants().First(e => e.Tag == "svg").GetAttribute("viewBox") == AverageBox);

    /// <summary>A state of the captures and the port's stage with the same fighters on it; the turn list as the capture has it.</summary>
    static (UiDocument Old, Dictionary<UiElement, JsonElement> Boxes, List<Shown> Shown) Staged(BattleScenes s, string name)
    {
        var state = Captures.Value.GetProperty("states").EnumerateArray().Single(state => state.GetProperty("name").GetString() == name);
        var (old, boxes) = OldPage(s.H.Document, state);
        var shown = old.QuerySelector("#battle-field")!.ElementChildren.Select(Of).ToList();
        s.Open(s.Hero());
        Fighter Fights(Shown one) => new(one.Id, one.Name, one.Ally ? BattleSide.Party : BattleSide.Enemies, BattleScenes.Enemy(1, "").Sheet)
        {
            SummonedBy = one.Classes.Contains("is-summoned") ? one.Ally ? "player" : "enemy-1" : null,
            Traits = FighterTraits.None with { Boss = one.Classes.Contains("is-unique"), Sparkling = one.Classes.Contains("is-sparkling") },
        };
        s.Fight(shown.Skip(1).Select(Fights));
        s.Still();
        s.H.Document.AddStylesheet(Captures.Value.GetProperty("freeze").GetString()! + " * { transform: none !important; translate: none !important; }", "freeze");
        // How large each of the old figures was beside a human: from its scale, as the places are made, and by how wide its
        // drawing was, which the old stage sorted its enemies by (the new one's boxes are all alike).
        var stage = s.Q("#battle-stage");
        float height = stage.ClientHeight, back = height * BattlePlaces.GroundBack, front = height * BattlePlaces.GroundFront;
        var sizes = shown.ToDictionary(one => one.Id, one =>
        {
            var count = shown.Count(other => other.Ally == one.Ally);
            var crowd = count > 6 ? .72f : count > 4 ? .8f : count > 2 ? .9f : 1;
            // (Rounded: two of the same size are placed in their order.)
            return MathF.Round(one.Width / BattlePlaces.Figure.Width / (height / BattlePlaces.StageHeight * crowd * (.88f + .12f * (one.Feet - back) / (front - back))), 3);
        });
        s.Screen.Stage.SizeOf = id => sizes[id];
        void Render()
        {
            Fighter? With(string kind) => shown.FirstOrDefault(one => one.Classes.Contains(kind)) is { } one ? s.Battle.Find(one.Id) : null;
            s.Screen.Stage.Render(s.Battle, With("is-targeted"), With("is-current"));
            s.H.Frame();
        }
        Render();
        foreach (var one in shown.Where(one => one.Classes.Contains("is-fallen")))
            s.Battle.Find(one.Id)!.Sheet = s.Battle.Find(one.Id)!.Sheet with { Hp = 0 };
        Render();
        var turns = old.QuerySelector("#battle-turn-list")!.ElementChildren.Select(li => li.Descendants().First(e => e.HasClass("battle-turn-name")).TextContent);
        Markup.SetInnerHtml(s.Q("#battle-turn-list"), string.Concat(turns.Select((who, i) => BattleMarkup.Turn(s.Battle.Fighters.First(f => f.Name == who), i))));
        s.H.Frame();
        return (old, boxes, shown);
    }

    /// <summary>The elements of <paramref name="part"/> that both have, their boxes within half a pixel and their texts the same; how many.</summary>
    static int Same(BattleScenes s, UiDocument old, Dictionary<UiElement, JsonElement> boxes, string part, Func<string, bool> counts)
    {
        var (there, here) = (Named(old.QuerySelector(part)!), Named(s.Q(part)));
        List<string> problems = [.. there.Keys.Except(here.Keys).Where(counts).Select(key => $"{key}: not there"), .. here.Keys.Except(there.Keys).Where(counts).Select(key => $"{key}: the old page has none")];
        var compared = 0;
        foreach (var key in there.Keys.Intersect(here.Keys).Where(counts))
        {
            if (!there[key].ElementChildren.Any() && there[key].TextContent != here[key].TextContent)
                problems.Add($"{key}: \"{here[key].TextContent}\", the old page \"{there[key].TextContent}\"");
            if (Box(boxes[there[key]]) is not { } want)
                continue;
            compared++;
            var box = here[key].GetBoundingClientRect();
            double[] got = [box.X, box.Y, box.Width, box.Height];
            if (want.Zip(got).Any(pair => Math.Abs(pair.First - pair.Second) > .5))
                problems.Add($"{key}: {Words(got)}, the old page {Words(want)}");
        }
        Assert.True(problems.Count == 0, $"{problems.Count} differences\n" + string.Join("\n", problems.Take(30)));
        return compared;
    }

    static BattleScenes Scenes(string name)
    {
        var state = Captures.Value.GetProperty("states").EnumerateArray().Single(state => state.GetProperty("name").GetString() == name);
        var h = new GameUiHarness(state.GetProperty("width").GetInt32(), state.GetProperty("height").GetInt32());
        return new(h);
    }

    [Theory]
    [InlineData("turn", 50)]
    [InlineData("small-window", 50)]
    [InlineData("party", 80)]
    [InlineData("target", 60)]
    [InlineData("companion-turn", 80)]
    [InlineData("statuses", 80)]
    [InlineData("boss", 60)]
    [InlineData("field", 100)]
    [InlineData("fallen", 60)]
    [InlineData("crowd", 50)]
    public void PlatesAndTurnsAreWhereTheOldPageHadThem(string name, int atLeast)
    {
        using var s = Scenes(name);
        using var h = s.H;
        var (old, boxes, shown) = Staged(s, name);
        bool Counts(string key)
        {
            // The figure is the 3D stage's; the icons are step C2's.
            if (new[] { ".battle-actor-body", ".battle-actor-shadow", ".battle-status ", ".battle-initials", ".sprite-svg" }.Any(key.Contains) || key.EndsWith(".battle-status", StringComparison.Ordinal) || Regex.IsMatch(key, @"\.battle-status:\d+$"))
                return false;
            if (shown.FirstOrDefault(one => key.Contains($"[{one.Id}]", StringComparison.Ordinal)) is not { } whose)
                return true;
            // An enemy that fell is gone (GM5-55).
            if (!whose.Ally && whose.Classes.Contains("is-fallen"))
                return false;
            // In a crowd the plates are the bars alone (GM5-87; the old ones lay over each other): where they are is looked at below.
            if (s.Actor(whose.Id).HasClass("is-crowded") && key.Contains(".battle-actor-plate", StringComparison.Ordinal))
                return false;
            // The old drawings were not all as wide and as high beside their size: what hangs at their box's top hung elsewhere.
            return whose.Average || key.Contains(".battle-actor-plate", StringComparison.Ordinal);
        }
        var compared = Same(s, old, boxes, "#battle-field", Counts) + Same(s, old, boxes, "#battle-turn-list", Counts);
        Assert.True(compared >= atLeast, $"only {compared} elements compared");
        var crowded = shown.Where(one => s.H.Document.QuerySelector($"#battle-field [data-combat-target=\"{one.Id}\"]")?.HasClass("is-crowded") == true).ToList();
        Assert.Equal(name == "crowd" ? shown.Count(one => !one.Ally) : 0, crowded.Count);
        foreach (var one in crowded)
        {
            // (Without the shift to its middle: it hangs from its fighter's feet as the old one.)
            var want = Box(boxes[Named(old.QuerySelector("#battle-field")!).First(e => e.Key.EndsWith($"[{one.Id}] .battle-actor-plate", StringComparison.Ordinal)).Value])!;
            var got = s.Actor(one.Id).Descendants().Single(e => e.HasClass("battle-actor-plate")).GetBoundingClientRect();
            Assert.Equal((want[0], want[1]), (got.X, got.Y), (a, b) => Math.Abs(a.Item1 - b.Item1) < .5 && Math.Abs(a.Item2 - b.Item2) < .5);
        }
    }

    [Fact]
    public void TheBannerIsTheOldOne()
    {
        using var s = Scenes("banner");
        using var h = s.H;
        var (old, boxes, _) = Staged(s, "banner");
        s.Screen.Stage.Pace.Still = false;
        s.Screen.Stage.Report(s.Battle, [new TurnBegan("player", 5)]);
        s.H.Frame();
        s.H.Frame();
        Assert.Equal(1, Same(s, old, boxes, "#battle-banner", _ => true));
        Assert.Equal(old.QuerySelector("#battle-banner")!.ClassName, s.Q("#battle-banner").ClassName);
    }

    [Fact]
    public void NumbersAreTheOldOnes()
    {
        using var s = Scenes("numbers");
        using var h = s.H;
        var (old, boxes, _) = Staged(s, "numbers");
        Cause cause = new(CauseKind.Item, "x", "X");
        s.Screen.Stage.Report(s.Battle, [new ItemUsed("player", null, cause, 3), new HpRestored("player", 111, cause, null)]);
        s.Screen.Stage.Report(s.Battle, [new AttackBegan("player", "enemy-2", 1), new StrikeLanded("player", "enemy-2", new("Sword", "melee", 1, null), false, true), new HpLost("enemy-2", 74, 0, null, cause, "player")]);
        s.H.Frame();
        var before = old.QuerySelector("#battle-fx")!.ElementChildren.Where(e => e.HasClass("battle-float")).ToList();
        var now = s.Q("#battle-fx").ElementChildren.ToList();
        Assert.Equal(before.Select(e => (e.TextContent, e.ClassName)), now.Select(e => (e.TextContent, e.ClassName)));
        foreach (var (there, here) in before.Zip(now))
        {
            var (want, got) = (Box(boxes[there])!, here.GetBoundingClientRect());
            Assert.Equal(want[2], got.Width, .5);
            Assert.Equal(want[3], got.Height, .5);
            // Drawn up to 13 px to either side of the head: two throws differ by 26 at most.
            Assert.Equal(want[0], got.X, 26.0);
        }
        // Over the hero, whose drawing was the average man's, at the old height.
        Assert.Equal(Box(boxes[before[0]])![1], now[0].GetBoundingClientRect().Y, .5);
    }
}
