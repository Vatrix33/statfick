using System.Numerics;
using System.Text.Json;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Platform;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.BattleOldScreenTests;

namespace Statventure.Game.Tests;

/// <summary>
/// The stage's log (GM5 step C3): new lines over the stage and all of them in the history, each once its event is shown; the
/// history opened by the pointer and the keyboard, pinned, scrolled; and its places beside the old page's captures (step C1's
/// <c>toasts</c>, <c>log-open</c>, <c>log-pinned</c>). The sentences are <see cref="BattleStoryTests"/>'.
/// </summary>
public class BattleLogTests
{
    /// <summary>The hero's turn against two, the log empty.</summary>
    static BattleScenes Fighting(float width = 1440, float height = 950)
    {
        var s = new BattleScenes(width, height);
        s.Open(s.Hero());
        s.Fight([BattleScenes.Enemy(1, "Bandit"), BattleScenes.Enemy(2, "Archer")]);
        s.Until("player");
        s.H.Move(new(2, 2));
        Log(s).Clear();
        s.H.Frame();
        return s;
    }

    static BattleLog Log(BattleScenes s) => s.Screen.StageLog;

    /// <summary>An event with a line of its own: "You recover 7 AP with Haste."</summary>
    static ActionPointsGained Line(int number) => new("player", number, new(CauseKind.Class, "x", "Haste"));

    static BattleEvent[] Lines(int from, int count) => [.. Enumerable.Range(from, count).Select(Line)];

    /// <summary>These happen and are shown.</summary>
    static void Tell(BattleScenes s, params BattleEvent[] events)
    {
        Log(s).Take(s.Battle, events);
        Log(s).ShowAll();
        s.H.Frame();
    }

    static List<string> Texts(BattleScenes s, string list) => [.. s.Q(list).ElementChildren.Select(line => line.TextContent)];

    static IEnumerable<string> Told(params int[] numbers) => numbers.Select(number => $"You recover {number} AP with Haste.");

    static bool IsOpen(BattleScenes s)
    {
        var open = s.Q("#battle-log").HasClass("is-open");
        Assert.Equal(open ? "true" : "false", s.Q("#battle-log-pin").GetAttribute("aria-expanded"));
        Assert.Equal(open, s.Q("#battle-log-history").ClientHeight > 0);
        return open;
    }

    static float FromEnd(BattleScenes s) => s.H.Document.MaxScroll(s.Q("#battle-log-history")).Y - s.Q("#battle-log-history").ScrollTop;

    // ---------- What comes when ----------

    [Fact]
    public void WhatHappensInABattleIsToldInItsOrder()
    {
        using var s = new BattleScenes();
        s.Open(s.Hero());
        s.Fight([BattleScenes.Enemy(1, "Bandit"), BattleScenes.Enemy(2, "Archer")]);
        s.Until("player");
        s.Press(s.Action("attack"));
        s.Press(s.Action("end"));
        s.Until("player");
        var told = Texts(s, "#battle-log-history");
        Assert.Equal("Combat begins against Bandit, Archer.", told[0]);
        Assert.Equal("Your turn — 5 AP.", told[^1]);
        Assert.Contains(told, line => line.StartsWith("You attack Bandit with ", StringComparison.Ordinal) || line.StartsWith("You miss Bandit with ", StringComparison.Ordinal));
        Assert.Equal(s.Events.Count(one => one is TurnEnded), told.Count(line => line.EndsWith(" their turn.", StringComparison.Ordinal) || line == "You end your turn."));
        Assert.Equal(["log-note", "log-turn"], new[] { 0, told.Count - 1 }.Select(at => s.Q("#battle-log-history").ElementChildren.ElementAt(at).ClassName));

        // Another battle has a log of its own, and so has none.
        s.Session.LeaveBattle();
        s.H.Frame();
        Assert.Empty(Texts(s, "#battle-log-history"));
        s.Fight([BattleScenes.Enemy(1, "Wolf")]);
        Assert.Equal("Combat begins against Wolf.", Texts(s, "#battle-log-history")[0]);
    }

    [Fact]
    public void ALineComesOnceItsEventIsShown()
    {
        using var s = Fighting();
        // The second and the third are equal and still two.
        BattleEvent[] events = [Line(1), Line(2), Line(2), new EffectEnded("player", new("x", "X", new BattleEffect.Stun())), Line(3), Line(4)];
        Log(s).Take(s.Battle, events);
        s.H.Wait(1);
        Assert.Empty(Texts(s, "#battle-log-history"));
        Assert.Empty(Texts(s, "#battle-log-toasts"));
        Log(s).Show([events[1]]);
        // What came before it is shown too, whether anybody said so or not.
        Assert.Equal(Told(1, 2), Texts(s, "#battle-log-history"));
        Log(s).Show([events[1], events[0]]);
        Assert.Equal(Told(1, 2), Texts(s, "#battle-log-history"));
        // One that says nothing still counts.
        Log(s).Show([events[3]]);
        Assert.Equal(Told(1, 2, 2), Texts(s, "#battle-log-history"));
        // Nobody reported these.
        Log(s).Show([]);
        Log(s).Show([Line(4)]);
        Assert.Equal(Told(1, 2, 2), Texts(s, "#battle-log-history"));
        Log(s).Take(s.Battle, [Line(5)]);
        Log(s).ShowAll();
        Assert.Equal(Told(1, 2, 2, 3, 4, 5), Texts(s, "#battle-log-history"));
        Assert.Equal(Told(2, 3, 4, 5), Texts(s, "#battle-log-toasts"));
        // The later of two that are equal, and the last of several.
        events = [Line(6), Line(7), Line(6), Line(8), Line(9)];
        Log(s).Take(s.Battle, events);
        Log(s).Show([events[2]]);
        Assert.Equal(Told(6, 7, 6), Texts(s, "#battle-log-history")[6..]);
        Log(s).Show([events[3], events[4]]);
        Assert.Equal(Told(6, 7, 6, 8, 9), Texts(s, "#battle-log-history")[6..]);
        // Another battle's lines never come.
        Log(s).Take(s.Battle, [Line(10)]);
        Log(s).Clear();
        Log(s).ShowAll();
        Assert.Empty(Texts(s, "#battle-log-history"));
        Assert.Empty(Texts(s, "#battle-log-toasts"));
        Assert.Equal("", s.Text("#battle-announcer"));
    }

    [Fact]
    public void ABlowsLineComesAsItLands()
    {
        using var s = new BattleScenes(played: true);
        s.Open(s.Hero());
        s.Fight([BattleScenes.Enemy(1, "Bandit", vitality: 200)]);
        s.Until("player");
        void Rest()
        {
            for (var i = 0; i < 2000 && !s.Screen.Stage.Idle; i++)
                s.H.Frame();
            Assert.True(s.Screen.Stage.Idle);
        }
        List<string> New(int before) => Texts(s, "#battle-log-history")[before..];
        Rest();
        var known = Texts(s, "#battle-log-history").Count;
        Assert.Equal("Your turn — 5 AP.", Texts(s, "#battle-log-history")[^1]);

        // 18 frames of the dash and 17 of the swing (BattleStageTests): the number and the line come together.
        s.Press(s.Action("attack"));
        Assert.Contains(s.Events, one => one is StrikeLanded);
        s.H.Wait(32 / 60.0);
        Assert.Empty(New(known));
        s.H.Wait(4 / 60.0);
        Assert.StartsWith("You attack Bandit with ", Assert.Single(New(known)), StringComparison.Ordinal);
        Rest();
        Assert.Single(New(known));

        // The turn's end has nothing to be seen: its line comes at once, and the enemy's when its turn is shown.
        known++;
        s.Press(s.Action("end"));
        Assert.Equal("You end your turn.", New(known)[0]);

        // Shown all at once in the middle: every line is there, and once.
        s.Until("player");
        Rest();
        known = Texts(s, "#battle-log-history").Count;
        s.Press(s.Action("attack"));
        s.Press(s.Action("guard"));
        Assert.Empty(New(known));
        s.Screen.Stage.Pace.Fast = true;
        s.H.Frame();
        Assert.Equal(2, New(known).Count);
        Assert.Equal("You use Guard until your next turn.", New(known)[1]);
        s.Screen.Stage.Pace.Fast = false;

        // The page left in the middle: the lines are in the history when the player comes back.
        s.Press(s.Action("end"));
        s.Until("player");
        Rest();
        known = Texts(s, "#battle-log-history").Count;
        s.Press(s.Action("attack"));
        Assert.Empty(New(known));
        s.Press("#combat-sheet-button");
        Assert.Single(New(known));
        s.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        Rest();
        Assert.Single(New(known));
        Assert.Empty(Texts(s, "#battle-log-toasts"));
    }

    [Fact]
    public void ALineIsItsOwnEventsNotAnEqualOnes()
    {
        using var s = Fighting();
        // The Mana a skill costs is in the skill's line; as much again that it takes has a line.
        var surge = new Cause(CauseKind.Class, "x", "Surge");
        BattleEvent[] events = [new SkillUsed("player", null, surge, 2), new ManaLost("player", 20, surge, "player"), new ManaLost("player", 20, surge, "player")];
        Log(s).Take(s.Battle, events);
        Log(s).Show(events[..2]);
        Assert.Equal(["You activate Surge (20 Mana)."], Texts(s, "#battle-log-history"));
        Log(s).Show(events[2..]);
        Assert.Equal(["You activate Surge (20 Mana).", "You lose 20 Mana to Surge."], Texts(s, "#battle-log-history"));
    }

    [Fact]
    public void FourToastsAtMostAndEachFades()
    {
        using var s = Fighting();
        Tell(s, Lines(1, 3));
        s.H.Wait(2);
        Tell(s, Lines(4, 3));
        Assert.Equal(Told(3, 4, 5, 6), Texts(s, "#battle-log-toasts"));
        Assert.All(s.Q("#battle-log-toasts").ElementChildren, toast => Assert.Equal("battle-toast log-note", string.Join(" ", toast.ClassName.Split(' ').Order())));
        s.H.Wait(3);
        Assert.Equal(Told(3, 4, 5, 6), Texts(s, "#battle-log-toasts"));
        // The animation's 5.2 seconds.
        s.H.Wait(0.3);
        Assert.Equal(Told(4, 5, 6), Texts(s, "#battle-log-toasts"));
        s.H.Wait(2);
        Assert.Empty(Texts(s, "#battle-log-toasts"));
        Assert.Equal(Told(1, 2, 3, 4, 5, 6), Texts(s, "#battle-log-history"));
    }

    [Fact]
    public void WithoutAnimationsAToastGoesByTheClock()
    {
        using var s = Fighting();
        s.Still();
        Tell(s, Line(1));
        s.H.Wait(BattleLog.ToastTime / 1000 - 0.2);
        Assert.Equal(Told(1), Texts(s, "#battle-log-toasts"));
        s.H.Wait(0.3);
        Assert.Empty(Texts(s, "#battle-log-toasts"));
    }

    [Fact]
    public void AllThatComesAtOnceIsReadOutInOrder()
    {
        using var s = Fighting();
        var (spoken, seen) = (s.Q("#battle-announcer"), s.Q("#battle-log-toasts"));
        Assert.Equal(("status", "polite", "true"), (spoken.GetAttribute("role"), spoken.GetAttribute("aria-live"), seen.GetAttribute("aria-hidden")));
        Tell(s, Line(1), Line(2));
        Assert.Equal(string.Join(" ", Told(1, 2)), spoken.TextContent);
        // Nothing to say leaves the last word.
        Tell(s, new EffectEnded("player", new("x", "X", new BattleEffect.Stun())));
        Assert.Equal(string.Join(" ", Told(1, 2)), spoken.TextContent);
        Tell(s, Line(3));
        Assert.Equal(Told(3).Single(), spoken.TextContent);
    }

    [Fact]
    public void WhatHappensWhileThePageIsHiddenIsInTheHistoryAlone()
    {
        using var s = Fighting();
        s.Press("#battle-log-pin");
        Tell(s, Lines(1, 40));
        Log(s).Take(s.Battle, [Line(41)]);
        s.Press("#combat-sheet-button");
        Assert.Equal(41, Texts(s, "#battle-log-history").Count);
        // Nobody waits for a show that isn't seen.
        Log(s).Take(s.Battle, Lines(42, 20));
        Assert.Equal(61, Texts(s, "#battle-log-history").Count);
        Assert.Empty(Texts(s, "#battle-log-toasts"));
        Assert.Equal("", s.Text("#battle-announcer"));
        s.Press("#combat-view-toggle");
        s.H.Frame();
        Assert.Empty(Texts(s, "#battle-log-toasts"));
        // Pinned it is still open, and at its end.
        Assert.True(IsOpen(s));
        Assert.Equal(0, FromEnd(s), 0.5);
        Assert.True(s.H.Document.MaxScroll(s.Q("#battle-log-history")).Y > 100);
    }

    // ---------- The history ----------

    [Fact]
    public void TheHistoryHoldsTwoHundredLinesAndStaysWhereItIsRead()
    {
        using var s = Fighting();
        Tell(s, Lines(1, 150));
        Assert.Equal(Told(147, 148, 149, 150), Texts(s, "#battle-log-toasts"));
        s.H.Move(s.H.Middle(s.Q("#battle-log-pin")));
        s.H.Frame();
        var history = s.Q("#battle-log-history");
        Assert.Equal(0, FromEnd(s), 0.5);
        // At the end it stays there, through the lines that go.
        Tell(s, Lines(151, 60));
        Assert.Equal(Told([.. Enumerable.Range(11, 200)]), Texts(s, "#battle-log-history"));
        Assert.Equal(0, FromEnd(s), 0.5);
        // Further up it stays with the line that is read there.
        s.H.Document.ScrollTo(history, new(0, 1200), ScrollMode.Instant);
        s.H.Frame();
        var read = history.ElementChildren.First(line => line.GetBoundingClientRect().Y > history.GetBoundingClientRect().Y);
        var at = read.GetBoundingClientRect().Y;
        Tell(s, Lines(211, 5));
        Assert.Equal(Told([.. Enumerable.Range(16, 200)]), Texts(s, "#battle-log-history"));
        Assert.Equal(at, read.GetBoundingClientRect().Y, 0.5);
        // A smaller window shows less of it, from the same line on.
        var top = history.ScrollTop;
        s.H.Document.SetViewport(1440, 500);
        s.H.Frame();
        Assert.True(IsOpen(s));
        Assert.Equal(top, history.ScrollTop, 0.5);
        s.H.Document.SetViewport(1440, 950);
        s.H.Frame();
        // More at once than it holds.
        Tell(s, Lines(1000, 300));
        Assert.Equal(Told([.. Enumerable.Range(1100, 200)]), Texts(s, "#battle-log-history"));
        // Nearly at the end is at the end.
        s.H.Document.ScrollTo(history, s.H.Document.MaxScroll(history) - new System.Numerics.Vector2(0, 20), ScrollMode.Instant);
        s.H.Frame();
        Tell(s, Line(1));
        Assert.Equal(0, FromEnd(s), 0.5);
    }

    [Fact]
    public void AFullHistoryCostsNoFrameAnything()
    {
        using var s = Fighting();
        s.Press("#battle-log-pin");
        // The stage's own marks move without end otherwise.
        s.Still();
        Tell(s, Lines(1, 400));
        s.H.Wait(12);
        Assert.True(IsOpen(s));
        s.H.Document.Painted();
        for (var i = 0; i < 5; i++)
        {
            s.H.Frame();
            Assert.False(s.H.Document.IsDirty);
        }
    }

    [Fact]
    public void ThePointerOpensItAndThePinKeepsItOpen()
    {
        using var s = Fighting();
        Tell(s, Lines(1, 3));
        var pin = s.Q("#battle-log-pin");
        Assert.False(IsOpen(s));
        s.H.Move(s.H.Middle(pin));
        Assert.True(IsOpen(s));
        // Over its lines too, where the stage was.
        s.H.Move(s.H.Middle(s.Q("#battle-log-history")));
        Assert.True(IsOpen(s));
        s.H.Move(new(2, 2));
        Assert.False(IsOpen(s));

        s.H.Click(pin);
        Assert.True(s.Q("#battle-log").HasClass("is-pinned"));
        s.H.Move(new(2, 2));
        Assert.True(IsOpen(s));
        Tell(s, Line(4));
        Assert.Equal(Told(1, 2, 3, 4), Texts(s, "#battle-log-history"));
        // Unpinned it closes at once, and the focus the click left on the pin doesn't hold it.
        s.H.Click(pin);
        Assert.False(s.Q("#battle-log").HasClass("is-pinned"));
        Assert.False(IsOpen(s));
        s.H.Move(new(2, 2));
        s.H.Move(s.H.Middle(pin));
        Assert.True(IsOpen(s));
        s.H.Move(new(2, 2));
        Assert.Same(pin, s.H.Document.FocusedElement);
        Assert.False(IsOpen(s));
    }

    /// <summary>A battle just begun has a line or two, which is lower than the closed log is: open, it still lies under the pointer that opened it.</summary>
    [Fact]
    public void WhereverThePointerRestsOnItItStaysOpen()
    {
        using var s = Fighting();
        s.H.Move(new(2, 2));
        var closed = s.Q("#battle-log").GetBoundingClientRect();
        for (var y = closed.Y + 1; y < closed.Bottom; y += 7)
        {
            s.H.Move(new Vector2(closed.X + closed.Width / 2, y) * s.H.Document.PageZoom);
            for (var frame = 0; frame < 6; frame++)
            {
                Assert.True(s.Q("#battle-log").HasClass("is-open"), $"{y - closed.Y} px down, frame {frame}");
                s.H.Frame();
            }
            s.H.Move(new(2, 2));
        }
    }

    [Fact]
    public void TheKeyboardOpensPinsScrollsAndClosesIt()
    {
        using var s = Fighting();
        Tell(s, Lines(1, 60));
        var (pin, history) = (s.Q("#battle-log-pin"), s.Q("#battle-log-history"));
        s.H.Document.FocusedElement?.Blur();
        void Tab(UiElement to)
        {
            for (var i = 0; i < 80 && s.H.Document.FocusedElement != to; i++)
                s.H.Key("Tab", "Tab");
            Assert.Same(to, s.H.Document.FocusedElement);
        }
        Tab(pin);
        s.H.Frame();
        Assert.True(IsOpen(s));
        // The pointer that leaves it doesn't close it under the keyboard.
        s.H.Move(s.H.Middle(pin));
        s.H.Move(new(2, 2));
        Assert.True(IsOpen(s));
        // The lines are the next stop, in the order they are read out: the oldest first.
        s.H.Key("Tab", "Tab");
        Assert.Same(history, s.H.Document.FocusedElement);
        Assert.Equal("Battle log history", history.GetAttribute("aria-label"));
        Assert.True(IsOpen(s));
        Assert.Equal(0, FromEnd(s), 0.5);
        s.H.Key("Home", "Home");
        s.H.Wait(1);
        Assert.Equal(0, history.ScrollTop, 0.5);
        s.H.Key("ArrowDown", "ArrowDown");
        s.H.Wait(1);
        Assert.InRange(history.ScrollTop, 10, 100);
        s.H.Key("PageDown", "PageDown");
        s.H.Wait(1);
        Assert.InRange(history.ScrollTop, 200, 500);
        s.H.Key("End", "End");
        s.H.Wait(1);
        Assert.Equal(0, FromEnd(s), 0.5);
        s.H.Move(s.H.Middle(pin));
        s.H.Move(new(2, 2));
        Assert.True(IsOpen(s));
        // Further on it closes; back at the pin, Enter keeps it open and closes it again.
        s.H.Key("Tab", "Tab");
        Assert.False(IsOpen(s));
        s.H.Key("Tab", "Tab", KeyModifiers.Shift);
        s.H.Key("Tab", "Tab", KeyModifiers.Shift);
        Tab(pin);
        s.H.Key("Enter", "Enter");
        Tab(s.Action("attack"));
        Assert.True(IsOpen(s));
        pin.Focus();
        s.H.Key("Enter", "Enter");
        Assert.False(IsOpen(s));
    }

    // ---------- Beside the old page ----------

    /// <summary>The old log's own lines in the port's log: every element of it where Chromium had it, the history at its end.</summary>
    [Theory]
    [InlineData("toasts", 4)]
    [InlineData("log-open", 40)]
    [InlineData("log-pinned", 40)]
    [InlineData("small-window", 7)]
    public void TheLogStandsWhereTheOldPageHadIt(string name, int atLeast)
    {
        var state = Captures.Value.GetProperty("states").EnumerateArray().Single(state => state.GetProperty("name").GetString() == name);
        using var s = Fighting(state.GetProperty("width").GetInt32(), state.GetProperty("height").GetInt32());
        var (old, boxes) = OldPage(s.H.Document, state);
        var (there, here) = (old.QuerySelector("#battle-log")!, s.Q("#battle-log"));
        // Between the fighters and the turn list, for the keyboard and what is read out.
        static string? After(UiElement log) => log.Parent!.ElementChildren.SkipWhile(element => element != log).ElementAt(1).ClassName.Split(' ')[0];
        Assert.Equal(("battle-turns", "battle-turns"), (After(there), After(here)));
        // The capture left out what didn't show: of the two lists one.
        var (shown, hidden) = old.QuerySelector("#battle-log-history") is null ? ("#battle-log-toasts", "#battle-log-history") : ("#battle-log-history", "#battle-log-toasts");
        Assert.Null(old.QuerySelector(hidden));
        Markup.SetInnerHtml(s.Q(shown), string.Concat(old.QuerySelector(shown)!.ElementChildren.Select(line => $"""<li class="{line.ClassName}">{line.TextContent.Replace("&", "&amp;", StringComparison.Ordinal)}</li>""")));
        s.H.Document.AddStylesheet(Captures.Value.GetProperty("freeze").GetString()! + " * { transform: none !important; translate: none !important; }", "freeze");
        s.H.Frame();
        if (name == "log-open")
            s.H.Move(s.H.Middle(s.Q("#battle-log-pin")));
        if (name == "log-pinned")
            s.H.Click(s.Q("#battle-log-pin"));
        s.H.Frame();

        static HashSet<string> Classes(UiElement element) => [.. element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries)];
        Assert.Equal(old.QuerySelector("#battle-announcer")!.OuterTag(), s.Q("#battle-announcer").OuterTag());
        var (problems, compared) = (new List<string>(), 0);
        Assert.Equal(0, s.Q(hidden).ClientHeight);
        UiElement[] before = [there, .. there.Descendants()], now = [here, .. here.Descendants().Except([s.Q(hidden)])];
        Assert.Equal(before.Length, now.Length);
        foreach (var (one, other) in before.Zip(now))
        {
            if (one.OuterTag() != other.OuterTag() || !Classes(one).SetEquals(Classes(other)))
                problems.Add($"{other.OuterTag()} {other.ClassName}, the old page {one.OuterTag()} {one.ClassName}");
            if (Box(boxes[one]) is not { } want)
                continue;
            compared++;
            var box = other.GetBoundingClientRect();
            double[] got = [box.X, box.Y, box.Width, box.Height];
            if (want.Zip(got).Any(pair => Math.Abs(pair.First - pair.Second) > 0.05))
                problems.Add($"{other.TextContent}: {Words(got)}, the old page {Words(want)}");
        }
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(20)));
        Assert.True(compared >= atLeast, $"only {compared} elements compared");
    }
}

file static class Tags
{
    /// <summary>An element's tag, id and what a screen reader is told of it.</summary>
    public static string OuterTag(this UiElement element) => $"<{element.Tag} #{element.Id}" + string.Concat(new[] { "type", "role", "tabindex", "title", "aria-label", "aria-live", "aria-hidden", "aria-controls", "aria-expanded" }.Select(name => $" {name}={element.GetAttribute(name)}")) + ">";
}
