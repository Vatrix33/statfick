using System.Globalization;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.UI.Dom;
using Statventure.UI.Style;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>The battlefield as it plays what happened (GM5 step C4): bars, numbers, falls, newcomers and banners follow the beats, and the battle waits for nobody.</summary>
public class BattleStageTests
{
    static BattleScenes Opened(bool played = true)
    {
        var s = new BattleScenes(played: played);
        s.Open(s.Hero(strength: 60));
        return s;
    }

    static readonly Cause Something = new(CauseKind.Item, "x", "X");

    static BattleStage Stage(BattleScenes s) => s.Screen.Stage;

    static double Bar(BattleScenes s, string id, string bar = "hp") =>
        double.Parse(Regex.Match(s.Q($"#battle-field [data-combat-target=\"{id}\"] .battle-bar.{bar} > span").GetStyle("transform")!, @"scalex\((.*)\)").Groups[1].Value, CultureInfo.InvariantCulture);

    static double Share(BattleScenes s, string id) => s.Battle.Find(id)!.Sheet.Hp / s.Battle.Find(id)!.MaxHp!.Value;

    static List<UiElement> Floats(BattleScenes s) => [.. s.Q("#battle-fx").ElementChildren];

    static string Signs(BattleScenes s) => string.Join(", ", Floats(s).Select(f => $"{f.TextContent} {f.ClassName}"));

    static bool There(BattleScenes s, string id) => s.H.Document.QuerySelector($"#battle-field [data-combat-target=\"{id}\"]") is not null;

    static double Px(UiElement element, string property) => double.Parse(element.GetStyle(property)!.Replace("px", "", StringComparison.Ordinal), CultureInfo.InvariantCulture);

    /// <summary>What was reported by hand is played: as if the rules had said so.</summary>
    static void Report(BattleScenes s, params BattleEvent[] events)
    {
        Stage(s).Report(s.Battle, events);
        Stage(s).Render(s.Battle, null, s.Battle.Current);
    }

    static void Rest(BattleScenes s)
    {
        for (var i = 0; i < 2000 && !Stage(s).Idle; i++)
            s.H.Frame();
        Assert.True(Stage(s).Idle);
    }

    [Fact]
    public void ABlowIsSeenWhenItLandsAndTheBattleIsLongPastIt()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit", vitality: 80), Enemy(2, "Archer")]);
        s.Until("player");
        Rest(s);
        s.Q("#battle-fx").ElementChildren.ToList().ForEach(f => f.Remove());
        Assert.Equal(1, Bar(s, "enemy-1"));
        s.Press(s.Action("attack"));
        var lost = s.Events.OfType<HpLost>().Last();
        Assert.True(Share(s, "enemy-1") < 1);
        Assert.Equal((1, "", false), (Bar(s, "enemy-1"), Signs(s), Stage(s).Idle));
        // 18 frames of the dash, 17 of the swing; the press took one or two.
        s.H.Wait(32 / 60.0);
        Assert.Equal((1, ""), (Bar(s, "enemy-1"), Signs(s)));
        s.H.Wait(4 / 60.0);
        Assert.Equal(Share(s, "enemy-1"), Bar(s, "enemy-1"), 4);
        Assert.Equal($"{lost.Amount} battle-float float-damage", Signs(s));
        // The target was chosen and written meanwhile, without the bars.
        Rest(s);
        s.Press(s.Action("attack"));
        var before = Bar(s, "enemy-1");
        s.Press(s.Actor("enemy-2"));
        Assert.True(s.Actor("enemy-2").HasClass("is-targeted"));
        Assert.Equal(before, Bar(s, "enemy-1"));
        Assert.True(Share(s, "enemy-1") < before);
    }

    [Fact]
    public void TheBarsSayWhatWasSeenSoFar()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        Rest(s);
        var (hp, mana) = (s.Battle.Find("player")!.MaxHp!.Value / 100, s.Battle.Find("player")!.MaxMana!.Value / 100);
        TurnBegan beat = new("enemy-1", 5);
        Report(s, beat, new HpLost("player", 66 * hp, 0, null, Something, "enemy-1"), new ManaLost("player", 50 * mana, Something, null), beat, new HpLost("player", 5 * hp, 0, null, Something, "enemy-1"),
            beat, new HpRestored("player", 21 * hp, Something, null), new ManaRestored("player", 25 * mana, Something), beat, beat);
        void Shows(double health, double magic, bool low)
        {
            Assert.Equal((health, magic, low), (Math.Round(Bar(s, "player"), 3), Math.Round(Bar(s, "player", "mp"), 3), s.Q("#battle-field [data-combat-target=\"player\"] .battle-bar.hp").HasClass("is-low")));
            s.H.Wait(BeatTimes.Turn);
        }
        s.H.Frame();
        Shows(.34, .5, false);
        Shows(.29, .5, true);
        Shows(.5, .75, false);
        // The battle knows of none of it.
        Rest(s);
        Shows(1, 1, false);
    }

    [Fact]
    public void NumbersFloatOverTheHeadAndAreGoneAfterwards()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        Rest(s);
        s.H.Wait(3);
        Assert.Empty(Floats(s));
        List<double> asides = [];
        for (var i = 0; i < 12; i++)
        {
            Report(s, new HpRestored("player", 5, Something, null), new StrikeMissed("player", "enemy-1", new("Sword", "melee", 1, null), false));
            Rest(s);
            foreach (var (sign, id) in Floats(s).TakeLast(2).Zip(["player", "enemy-1"]))
            {
                var actor = s.Actor(id);
                var scale = Px(actor, "width") / 91;
                // The drawn human's head, .22 beside its feet and 6 under the box's top; the enemies look left.
                asides.Add(Px(sign, "left") - Px(actor, "left") - (id == "player" ? 31.72 : 91 - 31.72) * scale);
                Assert.Equal(Px(actor, "top") + 6 * scale - 6, Px(sign, "top"), .01);
            }
        }
        // Up to 13 px to a side, and not all the same.
        Assert.All(asides, aside => Assert.InRange(aside, -13.01, 13.01));
        Assert.True(asides.Max() > 5 && asides.Min() < -5);
        s.H.Wait(BeatTimes.Number + .1);
        Assert.Empty(Floats(s));
    }

    [Fact]
    public void ACriticalBlowIsTheFirstLossOfItsFoe()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        Rest(s);
        s.H.Wait(3);
        Weapon sword = new("Sword", "melee", 1, null);
        Report(s, new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", sword, false, true), new HpLost("player", 1, 0, null, Something, "enemy-1"),
            new HpLost("enemy-1", 2, 0, null, Something, "player"), new HpLost("enemy-1", 3, 0, "fire", Something, "player"), new ManaRestored("enemy-1", 4, Something), new ManaRestored("player", 5, Something));
        Rest(s);
        Assert.Equal("1 battle-float float-damage, 2 battle-float float-crit, 3 battle-float float-damage, +5 MP battle-float float-mana", Signs(s));
    }

    [Fact]
    public void AFallenEnemyLiesThereAWhileAndIsGone()
    {
        // GM5-55.
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit"), Enemy(2, "Archer", vitality: 200)]);
        s.Until("player");
        Rest(s);
        var left = s.Actor("enemy-2").GetStyle("left");
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 0 };
        Report(s, new HpLost("enemy-1", 500, 0, null, Something, "player"), new Fell("enemy-1", "player"), new Fell("ally-1", "enemy-2"));
        Assert.False(s.Actor("enemy-1").HasClass("is-fallen"));
        s.H.Frame();
        Assert.True(s.Actor("enemy-1").HasClass("is-fallen") && s.Actor("enemy-1").HasAttribute("disabled"));
        // Down after 34 frames, .9 s there, .6 s fading; the battle goes on meanwhile.
        Rest(s);
        s.H.Wait(34 / 60.0 + .9 + .6 - .16 - .05);
        Assert.True(There(s, "enemy-1"));
        s.H.Wait(.1);
        Assert.False(There(s, "enemy-1"));
        // The other keeps its place, and a hero stays where they fell (here the battle knows better, once all was shown).
        Assert.Equal(left, s.Actor("enemy-2").GetStyle("left"));
        Assert.False(s.Actor("ally-1").HasClass("is-fallen"));
        s.Battle.Find("ally-1")!.Sheet = s.Battle.Find("ally-1")!.Sheet with { Hp = 0 };
        // Also while more is still to be shown.
        Report(s, [new Fell("ally-1", "enemy-2"), .. Enumerable.Repeat(new TurnBegan("enemy-2", 5), 30)]);
        s.H.Wait(3);
        Assert.False(Stage(s).Idle);
        Assert.True(s.Actor("ally-1").HasClass("is-fallen"));
        Rest(s);
        Assert.True(s.Actor("ally-1").HasClass("is-fallen"));
        Assert.Equal(0, Bar(s, "ally-1"));
        // Raised.
        s.Battle.Find("ally-1")!.Sheet = s.Battle.Find("ally-1")!.Sheet with { Hp = 100 };
        Report(s, new RoseAgain("ally-1", 100, Something));
        s.H.Frame();
        Assert.False(s.Actor("ally-1").HasClass("is-fallen"));
        Assert.Equal(Share(s, "ally-1"), Bar(s, "ally-1"), 4);
        Assert.Contains("Risen", Signs(s));
    }

    [Fact]
    public void ThePageLeftAndComeBackToGoesOnAsBefore()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit"), Enemy(2, "Archer", vitality: 200)]);
        s.Until("player");
        Rest(s);
        Report(s, new HpRestored("player", 5, Something, null));
        s.H.Frame();
        Assert.NotEmpty(Floats(s));
        s.Press("#combat-sheet-button");
        // What floated is gone with the page.
        Assert.Empty(Floats(s));
        s.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        Rest(s);
        // The clock runs once, as before: not once more for each time the page was opened.
        TurnBegan beat = new("enemy-1", 5);
        Report(s, [.. Enumerable.Repeat(beat, 5)]);
        s.H.Wait(5 * BeatTimes.Turn - .1);
        Assert.False(Stage(s).Idle);
        s.H.Wait(.15);
        Assert.True(Stage(s).Idle);
        // Slow: whoever fell lies and fades half as long again.
        Stage(s).Pace.Slow = true;
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 0 };
        Report(s, new Fell("enemy-1", "player"));
        s.H.Wait(1.5 * (34 / 60.0 + .9 + .6) - .1);
        Assert.True(There(s, "enemy-1"));
        s.H.Wait(.2);
        Assert.False(There(s, "enemy-1"));
    }

    [Fact]
    public void ANarrowStageHasTheTurnListOfFaces()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        (string, bool, bool) List() => (s.Q("#battle-stage").GetStyle("--turn-width")!, s.Q("#battle-stage").HasClass("is-compact"), s.Q(".battle-turn-name").GetBoundingClientRect().Width > 0);
        Assert.Equal(("150px", false, true), List());
        s.H.Document.SetViewport(760, 600);
        s.H.Frame();
        s.H.Frame();
        Assert.True(s.Q("#battle-stage").ClientWidth < BattlePlaces.CompactBelow);
        Assert.Equal(("58px", true, false), List());
    }

    /// <summary>GM5-87: where the plates of a side would lie over each other, only whoever is pointed at, chosen or has the turn shows its name, and nothing moves for it.</summary>
    [Fact]
    public void InACrowdOnlyWhoeverIsPointedAtChosenOrHasTheTurnIsNamed()
    {
        using var s = Opened();
        s.H.Document.SetViewport(1280, 720);
        s.Fight([s.Mira(), .. Enumerable.Range(1, 13).Select(i => Enemy(i, $"Highway Bandit {i}"))]);
        s.Until("player");
        Rest(s);
        s.H.Move(default);
        var foes = Enumerable.Range(1, 13).Select(i => $"enemy-{i}").ToList();
        UiElement Name(string id) => s.Actor(id).Descendants().Single(e => e.HasClass("battle-actor-name"));
        UiElement Bars(string id) => s.Actor(id).Descendants().Single(e => e.HasClass("battle-actor-plate"));
        List<string> Named(params string[] others) => [.. foes.Concat(others).Where(id => Name(id).Style!.Visibility == Visibility.Visible)];
        void Has(Fighter? target, Fighter? current)
        {
            Stage(s).Render(s.Battle, target, current);
            s.H.Frame();
        }
        List<(float, float, float, float)> Boxes() => [.. foes.SelectMany(id => new[] { s.Actor(id) }.Concat(s.Actor(id).Descendants()))
            .Select(e => e.GetBoundingClientRect()).Select(box => (box.X, box.Y, box.Width, box.Height))];

        Has(null, null);
        // (Everybody has gone to their place in the smaller window.)
        s.H.Wait(1);
        Assert.Equal(["player", "ally-1"], Named("player", "ally-1"));
        var still = Boxes();
        // The bars stay, each within its own room.
        var bars = foes.Select(id => (Row: foes.IndexOf(id) % 2, Box: Bars(id).GetBoundingClientRect())).ToList();
        Assert.All(bars, one => Assert.InRange(one.Box.Width, 50, 74));
        foreach (var row in bars.GroupBy(one => one.Row))
            Assert.All(row.OrderBy(one => one.Box.X).Zip(row.OrderBy(one => one.Box.X).Skip(1)), pair => Assert.True(pair.First.Box.X + pair.First.Box.Width < pair.Second.Box.X));
        Assert.All(foes, id => Assert.Equal(Visibility.Visible, s.Actor(id).Descendants().Single(e => e.HasClass("battle-bar")).Style!.Visibility));

        Has(s.Battle.Find("enemy-4"), s.Battle.Find("enemy-9"));
        Assert.Equal(["enemy-4", "enemy-9"], Named());
        s.H.Move(s.H.Middle(s.Actor("enemy-6")));
        Assert.Equal(["enemy-4", "enemy-6", "enemy-9"], Named());
        // The whole name, over whatever stands there.
        var (name, plate) = (Name("enemy-6").GetBoundingClientRect(), Bars("enemy-6").GetBoundingClientRect());
        Assert.True(name.X < plate.X && name.X + name.Width > plate.X + plate.Width && name.Y == plate.Y && name.Height > plate.Height + 10);
        s.H.Move(default);
        Has(null, null);
        for (var i = 0; i < 80 && s.H.Document.FocusedElement != s.Actor("enemy-12"); i++)
            s.H.Key("Tab", "Tab");
        Assert.Equal(["enemy-12"], Named());
        Assert.Equal(still, Boxes());

        // One fewer has room: every name, as ever. (The fallen keep their places: nobody's name comes back in the middle of a fight.)
        using var fewer = Opened();
        fewer.H.Document.SetViewport(1280, 720);
        fewer.Fight(Enumerable.Range(1, 12).Select(i => Enemy(i, $"Highway Bandit {i}")));
        fewer.Until("player");
        fewer.H.Frame();
        Assert.All(fewer.Q("#battle-field").Descendants().Where(e => e.HasClass("battle-actor-name")), e => Assert.Equal(Visibility.Visible, e.Style!.Visibility));
        Assert.DoesNotContain(fewer.Q("#battle-field").Descendants(), e => e.HasClass("is-crowded") || e.GetStyle("--plate-room") is { Length: > 0 });
    }

    [Fact]
    public void ACrowdIsOneAsTheWindowHasRoomForIt()
    {
        using var s = Opened();
        s.Fight(Enumerable.Range(1, 14).Select(i => Enemy(i, $"Bandit {i}")));
        s.Until("player");
        s.H.Frame();
        bool Crowded() => s.Actor("enemy-1").HasClass("is-crowded");
        Assert.False(Crowded());
        s.H.Document.SetViewport(1100, 700);
        s.H.Frame();
        s.H.Frame();
        Assert.True(Crowded());
        s.H.Document.SetViewport(1440, 960);
        s.H.Frame();
        s.H.Frame();
        Assert.Equal((false, ""), (Crowded(), s.Actor("enemy-1").GetStyle("--plate-room") ?? ""));
    }

    [Fact]
    public void ASummonComesWithItsBeatAndItsPlaceClosesOnceItIsGone()
    {
        using var s = Opened();
        var wolf = new Fighter("summon-1", "Grey Wolf", BattleSide.Party, Enemy(9, "").Sheet) { SummonedBy = "player" };
        s.Fight([wolf, Enemy(1, "Bandit")]);
        s.Until("player");
        Rest(s);
        // As it was called: the others stand aside at once, it is seen when its beat comes.
        var beside = s.Actor("player").GetStyle("left");
        Stage(s).Clear();
        Report(s, new Meditated("player", 1), new Summoned("summon-1", "player", Something));
        Assert.True(s.Actor("summon-1").HasClass("is-spawning") && !s.Actor("player").HasClass("is-spawning"));
        s.H.Wait(.6);
        Assert.True(s.Actor("summon-1").HasClass("is-spawning"));
        s.H.Wait(.15);
        Assert.False(s.Actor("summon-1").HasClass("is-spawning"));
        // It goes home.
        Rest(s);
        wolf.Sheet = wolf.Sheet with { Hp = 0 };
        Report(s, new WentHome("summon-1"));
        s.H.Wait(.5);
        Assert.True(There(s, "summon-1") && !s.Actor("summon-1").HasClass("is-fallen"));
        Assert.Equal(beside, s.Actor("player").GetStyle("left"));
        s.H.Wait(.2);
        Assert.False(There(s, "summon-1"));
        var alone = BattlePlaces.Of(BattleSide.Party, [1], s.Q("#battle-stage").ClientWidth, s.Q("#battle-stage").ClientHeight)[0];
        Assert.Equal(alone.Left, Px(s.Actor("player"), "left"), .01);
    }

    [Fact]
    public void EnemiesWaitUntilTheirLastActionWasSeen()
    {
        using var s = Opened();
        var first = false;
        s.Screen.Happened += (_, events) => first = events.Any(e => e is TurnBegan);
        // Far quicker than the hero: many of its turns come one after another, each of a few actions as it chooses them.
        s.Fight([Enemy(1, "Bandit", speed: 400)]);
        s.Theirs();
        Assert.True(first);
        var before = s.Events.Count;
        Rest(s);
        Assert.Equal(before, s.Events.Count);
        // How long the bandit waits, after the stage came to rest, before its turn's first action and before another.
        void Waits(double opening, double next)
        {
            for (var seen = new HashSet<bool>(); seen.Count < 2;)
            {
                Rest(s);
                Assert.False(s.Battle.Current!.IsHero);
                var (events, frames, opens) = (s.Events.Count, 0, first);
                for (; s.Events.Count == events && frames < 600; frames++)
                    s.H.Frame();
                Assert.Equal(opens ? opening : next, frames / 60.0, .06);
                seen.Add(opens);
            }
        }
        Waits(.42, .26);
        Stage(s).Pace.Slow = true;
        Waits(1.1, .75);
        // The page closed in the middle of a blow: as without animations, and nobody waits for the stage.
        for (var i = 0; i < 2000 && Stage(s).Show.Beat?.Kind != BeatKind.Attack; i++)
            s.H.Frame();
        Assert.False(Stage(s).Idle);
        s.Press("#combat-sheet-button");
        Assert.True(Stage(s).Idle);
        Waits(2.4, 1.8);
        Stage(s).Pace.Slow = false;
        // (The wait that has begun is still the slow one.)
        for (var events = s.Events.Count; s.Events.Count == events;)
            s.H.Frame();
        Waits(.65, .65);
        Assert.Empty(Floats(s));
        Assert.True(Stage(s).Idle);
        // Back: the battle as it is.
        s.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        Assert.Equal(Share(s, "player"), Bar(s, "player"), 4);
    }

    [Fact]
    public void SpeedingUpInTheMiddleShowsTheRestAtOnce()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit", vitality: 80)]);
        s.Until("player");
        Rest(s);
        s.H.Wait(3);
        s.Press(s.Action("attack"));
        s.Press(s.Action("guard"));
        s.H.Wait(.1);
        Assert.Equal((false, ""), (Stage(s).Idle, Signs(s)));
        Stage(s).Pace.Fast = true;
        s.H.Frame();
        Assert.True(Stage(s).Idle);
        Assert.Matches(@"^\d+ battle-float float-damage$", Signs(s));
        Assert.Equal(Share(s, "enemy-1"), Bar(s, "enemy-1"), 4);
        Assert.False(s.Q("#battle-banner").HasClass("is-showing"));
        // Nobody takes time any more.
        var turns = s.Events.OfType<TurnBegan>().Count();
        s.Press(s.Action("end"));
        for (var i = 0; i < 40 && s.Battle.Current!.Id != "player"; i++)
            s.H.Frame();
        Assert.Equal("player", s.Battle.Current!.Id);
        Assert.False(s.Q("#battle-banner").HasClass("is-showing"));
        // Without its animation a number is taken away all the same.
        s.Still();
        s.H.Wait(2.7);
        Assert.Empty(Floats(s));
    }

    [Fact]
    public void AFallThatNobodySeesLeavesNobodyLyingThere()
    {
        using var s = Opened(played: false);
        s.Fight([Enemy(1, "Bandit"), Enemy(2, "Archer")]);
        s.Until("player");
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 0 };
        Report(s, new HpLost("enemy-1", 500, 0, null, Something, "player"), new Fell("enemy-1", "player"));
        s.H.Frame();
        Assert.False(There(s, "enemy-1"));
        Assert.Equal("500 battle-float float-damage", Signs(s).Split(", ").Last());
        // Or the page closed while it lay there.
        Stage(s).Pace.Still = false;
        s.Battle.Find("enemy-2")!.Sheet = s.Battle.Find("enemy-2")!.Sheet with { Hp = 0 };
        Report(s, new Fell("enemy-2", "player"));
        s.H.Wait(.5);
        Assert.True(There(s, "enemy-2"));
        s.Press("#combat-sheet-button");
        Assert.False(There(s, "enemy-2"));
    }

    [Fact]
    public void BannersTellAHerosTurnAndTheEnd()
    {
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit")]);
        UiElement Banner() => s.Q("#battle-banner");
        Report(s, new TurnBegan("ally-1", 5));
        Rest(s);
        Assert.Equal(("Mira Fenwick's turn", "battle-banner is-showing is-ally"), (Banner().TextContent, Banner().ClassName));
        s.H.Wait(1.2);
        Assert.True(Banner().HasClass("is-showing"));
        s.H.Wait(.2);
        Assert.Equal("battle-banner", Banner().ClassName);
        Report(s, new TurnBegan("player", 5));
        Rest(s);
        Assert.Equal("Your turn", Banner().TextContent);
        // An enemy's has none; the one before goes on.
        s.H.Wait(1);
        Report(s, new TurnBegan("enemy-1", 5));
        Rest(s);
        Assert.Equal("Your turn", Banner().TextContent);
        // The next one's time is its own; the battle's end stands no longer than a turn (GM5-91).
        foreach (var (outcome, says, look) in new[] { (BattleOutcome.Defeat, "Defeat", "is-defeat"), (BattleOutcome.Victory, "Victory", "is-victory") })
        {
            Report(s, new BattleEnded(outcome, 0, 0));
            s.H.Frame();
            Assert.Equal((says, $"battle-banner is-showing {look}"), (Banner().TextContent, Banner().ClassName));
            // It fades within that time, as a turn's: the sheet's time is the stage's.
            Assert.Equal([1.4f], Banner().Style!.AnimationDuration);
            s.H.Wait(1.2);
            Assert.True(Banner().HasClass("is-showing"));
            s.H.Wait(.2);
            Assert.False(Banner().HasClass("is-showing"));
        }
        Report(s, new BattleEnded(BattleOutcome.Escaped, 0, 0));
        s.H.Frame();
        Assert.Equal(("Escaped", "battle-banner is-showing"), (Banner().TextContent, Banner().ClassName));
        Report(s, new BattleEnded(BattleOutcome.Victory, 0, 0));
        Rest(s);
        Assert.Equal(("Victory", "battle-banner is-showing is-victory"), (Banner().TextContent, Banner().ClassName));
        // Leaving the page ends it.
        s.Press("#combat-sheet-button");
        Assert.Equal("battle-banner", Banner().ClassName);
    }

    [Fact]
    public void TheRewardsComeOnceTheLastFallWasSeen()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit", vitality: 1)], draw: 0.01);
        s.Until("player");
        Rest(s);
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 1 };
        s.Press(s.Action("attack"));
        Assert.Equal(BattleOutcome.Victory, s.Battle.Outcome);
        Assert.Empty(s.H.Ui.Windows.Layers);
        // The blow (35 frames and .3 s), and 1.2 s for the end.
        s.H.Wait(35 / 60.0 + .3 + 1.2 - .08);
        Assert.Empty(s.H.Ui.Windows.Layers);
        Assert.Equal("Victory", s.Text("#battle-banner"));
        // A window opened and closed meanwhile brings it no sooner.
        var layer = s.H.Layer("something");
        s.H.Ui.Windows.Open(layer);
        s.H.Ui.Windows.Close(layer);
        Assert.Empty(s.H.Ui.Windows.Layers);
        s.H.Wait(.12);
        Assert.Equal(["combat-loot-modal"], s.H.Ui.Windows.Layers.Select(open => open.Id));
    }

    [Fact]
    public void WhoeverWantsNoMotionSeesTheBattleAsItIs()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit", vitality: 80)]);
        s.Until("player");
        Rest(s);
        Assert.False(s.Q("#battle-stage").HasClass("is-instant"));
        s.H.Document.Styles.SetEnvironment(s.H.Document.Styles.Environment with { ReducedMotion = true });
        s.Press(s.Action("attack"));
        Assert.True(Stage(s).Idle);
        Assert.True(s.Q("#battle-stage").HasClass("is-instant"));
        Assert.Equal(Share(s, "enemy-1"), Bar(s, "enemy-1"), 4);
        Assert.Equal(.65, Stage(s).Pace.Pause(true, Stage(s).Plays) / 1000);
    }

    [Fact]
    public void AnotherBattleBringsOtherFighters()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        s.Press(s.Action("attack"));
        var first = s.Actor("enemy-1");
        s.Session.LeaveBattle();
        Assert.Empty(s.Q("#battle-field").ElementChildren);
        Assert.True(Stage(s).Idle);
        s.Fight([Enemy(1, "Archer")]);
        Assert.NotSame(first, s.Actor("enemy-1"));
        Assert.Equal("Archer", s.Text("#battle-field [data-combat-target=\"enemy-1\"] .battle-actor-name"));
    }
}
