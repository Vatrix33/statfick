using System.Globalization;
using System.Numerics;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Map;
using Statventure.Platform;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The mouse, the wheel and the marks' clicks on the map's window (GM4 step C2; Docs/Game/World.md, "How it works", "C2"), with the real camera and the
/// real clock behind it. Among them the old checks' "a click that starts travel".
/// </summary>
public class MapMouseTests(MapStageOfAClass made) : IClassFixture<MapStageOfAClass>
{
    MapStage Fresh() => made.Stage.Fresh();

    // A point of the view, in window px: whole ones, since a click and a wheel's turn have no others, as in a browser.
    static Vector2 In(MapStage stage, double x, double y)
    {
        var box = stage.Q("#map-viewport").GetBoundingClientRect();
        return new(MathF.Floor((float)(box.X + x)), MathF.Floor((float)(box.Y + y)));
    }

    // That point from the view's left upper corner.
    static (double X, double Y) View(MapStage stage, Vector2 at)
    {
        var box = stage.Q("#map-viewport").GetBoundingClientRect();
        return (at.X - box.X, at.Y - box.Y);
    }

    static Vector2 Of(MapStage stage, WorldPoint point) => stage.Camera.Look.ToView(point) is var (x, y) ? In(stage, x, y) : default;

    static WorldPoint Place(MapStage stage, string region, string id) =>
        stage.World.Region(region).ToContinent(stage.World.Region(region).Record.Places.First(p => p.Id == id).At);

    MapStage Open(string region = "alder-vale", double x = 420, double y = 490, Func<WorldState, WorldState>? more = null)
    {
        var stage = Fresh().At(region, x: x, y: y, more: more).Open();
        stage.Camera.Settle();
        stage.H.Frame();
        stage.Camera.Asked.Clear();
        return stage;
    }

    static void Down(MapStage stage, Vector2 at, MouseButton button = MouseButton.Left)
    {
        stage.H.Input.PointerMove(at);
        stage.H.Input.PointerDown(at, button);
        stage.H.Frame();
    }

    static void Up(MapStage stage, Vector2 at, MouseButton button = MouseButton.Left)
    {
        stage.H.Input.PointerUp(at, button);
        stage.H.Frame();
    }

    static void Goal(MapStage stage, WorldPoint to, double within = 0.6) =>
        Assert.True(stage.Now.Destination is { } goal && Math.Abs(goal.X - to.X) < within && Math.Abs(goal.Y - to.Y) < within, $"{stage.Now.Destination} isn't {to}");

    // ---------- Clicks ----------

    /// <summary>A click sends the hero to the very point under the pointer, centre + (pixel - middle) / scale, wherever the view is and however near.</summary>
    [Theory]
    [InlineData(1, 900, 300)]
    [InlineData(1, 300, 150)]
    [InlineData(0.6, 560, 330)]
    [InlineData(3, 500, 400)]
    public void AClickSetsOutToThePointUnderIt(double nearer, double x, double y)
    {
        var stage = Open();
        stage.Camera.ZoomAt(nearer, 0, 0);
        stage.Camera.Pan(37, -21);
        stage.H.Frame();
        var look = stage.Camera.Look;
        var at = In(stage, x, y);
        (x, y) = View(stage, at);
        var to = new WorldPoint(look.X + (x - look.Width / 2) / look.Scale, look.Y + (y - look.Height / 2) / look.Scale);
        stage.H.Click(at);
        Assert.Equal([$"set out {to.X:0} {to.Y:0}"], stage.Clock.Asked);
        Goal(stage, to, 1.01 / look.Scale);
        Assert.True(stage.Clock.Travelling);
        Assert.Equal(MapTexts.RouteSet, stage.Says("map-status"));
    }

    /// <summary>A click on a settlement's ground sends the hero to its middle, but only in a region they have been in: past the border it isn't known yet.</summary>
    [Fact]
    public void AClickInATownGoesToItsMiddle()
    {
        var stage = Open();
        var town = Place(stage, "alder-vale", "millhaven");
        stage.Camera.Pan((town.X - stage.Camera.Look.X) * stage.Camera.Look.Scale, (town.Y - stage.Camera.Look.Y) * stage.Camera.Look.Scale);
        stage.H.Frame();
        // Beside the mark, on the town's ground.
        var beside = new WorldPoint(town.X + 40, town.Y + 5);
        Assert.Null(Mark(stage, Of(stage, beside)));
        Assert.Equal("millhaven", stage.World.GroundAt(beside).Place?.Id);
        stage.H.Click(Of(stage, beside));
        Goal(stage, town);

        stage = Open("alder-vale", 60, 400);
        var strange = Place(stage, "verdant-reach", "greenwatch");
        stage.Camera.Pan((strange.X - stage.Camera.Look.X) * stage.Camera.Look.Scale, (strange.Y - stage.Camera.Look.Y) * stage.Camera.Look.Scale);
        stage.H.Frame();
        stage.H.Click(Of(stage, new(strange.X + 20, strange.Y + 5)));
        Goal(stage, new(strange.X + 20, strange.Y + 5), 1.01 / stage.Camera.Look.Scale);
    }

    // The mark under a point of the window; null: the land.
    static UiElement? Mark(MapStage stage, Vector2 at)
    {
        for (var hit = stage.H.Document.HitTest(at * stage.H.Document.DeviceScale)?.Element; hit is not null; hit = hit.Parent)
            if (hit.HasAttribute("data-map-place") || hit.HasAttribute("data-map-hero"))
                return hit;
        return null;
    }

    /// <summary>Water is refused in the line below the map, and what the hero was about goes on.</summary>
    [Fact]
    public void WaterIsRefused()
    {
        var stage = Open("sunward-coast", 420, 490);
        stage.H.Click(In(stage, 800, 300));
        var goal = stage.Now.Destination;
        Assert.NotNull(goal);
        stage.Camera.WholeMap();
        stage.H.Frame();
        stage.Clock.Asked.Clear();
        stage.H.Click(In(stage, 1200, 100));
        Assert.Equal("No way leads there: mountains or the sea.", stage.Says("map-status"));
        Assert.Empty(stage.Clock.Asked);
        Assert.Equal(goal, stage.Now.Destination);
    }

    /// <summary>A click where the hero is going already takes a paused journey up again, and doesn't plan it anew.</summary>
    [Fact]
    public void TheSameGoalGoesOn()
    {
        var stage = Open();
        var there = In(stage, 900, 300);
        stage.H.Click(there);
        stage.Press("map-pause");
        Assert.False(stage.Clock.Travelling);
        stage.Clock.Asked.Clear();
        stage.H.Click(there);
        Assert.Equal(["go on"], stage.Clock.Asked);
        Assert.True(stage.Clock.Travelling);
        stage.H.Click(there);
        Assert.Equal(["go on"], stage.Clock.Asked);
    }

    /// <summary>The hero's own mark: without a journey it says what to do, on one it pauses it and takes it up again; Enter does the same.</summary>
    [Fact]
    public void TheHerosMarkPausesAndGoesOn()
    {
        var stage = Open();
        var hero = stage.Q("[data-map-hero]");
        stage.H.Click(hero);
        Assert.Equal(MapTexts.NowhereToGo, stage.Says("map-status"));
        Assert.Null(stage.Now.Destination);
        var ring = stage.Q("[data-map-hero] i");
        var still = ring.Style!.BorderTopColor;
        stage.H.Click(In(stage, 1000, 200));
        Assert.True(hero.HasClass("is-travelling"));
        // Its ring is a brighter one on the way.
        Assert.NotEqual(still, ring.Style!.BorderTopColor);
        stage.H.Click(hero);
        Assert.False(stage.Clock.Travelling);
        Assert.False(hero.HasClass("is-travelling"));
        Assert.Equal(still, ring.Style!.BorderTopColor);
        hero.Focus();
        Assert.True(stage.Key("Enter", "Enter"));
        Assert.True(stage.Clock.Travelling);
        Assert.Equal("true", hero.GetAttribute("aria-pressed"));
        Assert.True(stage.Key("Enter", "Enter"));
        Assert.False(stage.Clock.Travelling);
    }

    /// <summary>In a battle, on a trip and with no HP left nothing on the map can be clicked, steered or reached with Tab; looking round still works, but for the trip.</summary>
    [Theory]
    [InlineData("battle")]
    [InlineData("fallen")]
    [InlineData("trip")]
    public void NothingTakesTheHeroAwayWhenTheyAreKept(string why)
    {
        var stage = why == "trip" ? Fresh().At("sunward-coast", "seabridge").Open() : Open();
        if (why == "battle")
            stage.Clock.Stands = true;
        else if (why == "fallen")
            stage.Hero(h => h with { Hp = 0 });
        else
            stage.Press("map-boat");
        stage.Clock.Tell("Nothing yet.");
        stage.Clock.Pass(0);
        stage.H.Frame();
        stage.Clock.Asked.Clear();
        stage.Camera.Asked.Clear();
        var marks = stage.H.Document.QuerySelectorAll("[data-map-place], [data-map-hero]").ToList();
        Assert.True(marks.Count > 3);
        Assert.All(marks, m => Assert.Equal(("true", "-1"), (m.GetAttribute("aria-disabled"), m.GetAttribute("tabindex"))));
        var at = In(stage, 900, 300);
        Down(stage, at);
        stage.H.Wait(0.4);
        Assert.False(stage.Q("#map-viewport").HasClass("is-steering"));
        Up(stage, at);
        if (why != "trip")
        {
            stage.H.Click(marks.First(m => !m.Hidden));
            Assert.Empty(stage.Clock.Asked);
            Assert.Null(stage.Now.Destination);
            stage.H.Input.Wheel(at, new(0, 120));
            Assert.Equal([string.Create(CultureInfo.InvariantCulture, $"zoom 0.8253 900 {View(stage, at).Y:0.#}")], stage.Camera.Asked);
            return;
        }
        stage.H.Input.Wheel(at, new(0, 120));
        Down(stage, at, MouseButton.Right);
        stage.H.Move(at + new Vector2(50, 50));
        Up(stage, at, MouseButton.Right);
        Assert.Empty(stage.Camera.Asked);
    }

    // ---------- Holding ----------

    /// <summary>What the old map asked for in the same times and places of the pointer (the oracle's <c>map-camera</c>, part "mouse"): the click, the steering after 180 ms and every 150, the pointer past the view's edge, and one that hardly moves.</summary>
    [Fact]
    public void HoldingAsksWhenAndWhereTheOldMapDid()
    {
        var cases = MapTextsTests.Cases("mouse", "map-camera").ToList();
        Assert.Equal(5, cases.Count);
        var stage = Fresh();
        foreach (var (input, output) in cases)
        {
            stage.Fresh().At("alder-vale", x: 420, y: 490).Open();
            var view = input.GetProperty("view");
            stage.Q("#map-viewport").SetAttribute("style", $"position: fixed; left: 0; top: 0; flex: none; width: {view[0]}px; height: {view[1]}px");
            stage.H.Frame();
            stage.Camera.Settle();
            stage.H.Frame();
            Assert.Equal((view[0].GetDouble(), view[1].GetDouble()), (stage.Camera.Look.Width, stage.Camera.Look.Height));
            var (now, goal) = (0.0, (WorldPoint?)null);
            var asked = new List<(double At, WorldPoint To)>();
            void Look()
            {
                if (stage.Clock.World!.Destination is { } to && to != goal)
                    asked.Add((now, (goal = to).Value));
            }
            // Ten ms at a time, so every timer runs when it is due.
            void Until(double ms)
            {
                while (now < ms)
                {
                    now += 10;
                    stage.H.Frame(0.01);
                    Look();
                }
            }
            foreach (var e in input.GetProperty("events").EnumerateArray())
            {
                Until(Math.Floor(e[0].GetDouble() / 10) * 10);
                var at = new Vector2(e[2].GetSingle(), e[3].GetSingle());
                switch (e[1].GetString())
                {
                    case "down": stage.H.Input.PointerMove(at); stage.H.Input.PointerDown(at, MouseButton.Left); break;
                    case "move": stage.H.Input.PointerMove(at); break;
                    default: stage.H.Input.PointerUp(at, MouseButton.Left); break;
                }
                Look();
            }
            Until(now + 1000);
            stage.Q("#map-viewport").RemoveAttribute("style");
            var old = output.GetProperty("asked").EnumerateArray().Select(a => (At: a[0].GetDouble(), To: new WorldPoint(a[2][0].GetDouble(), a[2][1].GetDouble()))).ToList();
            var said = $"{input.GetProperty("events")}: {string.Join(" ", asked)}, once {string.Join(" ", old)}";
            Assert.True(old.Count == asked.Count, said);
            Assert.All(old.Zip(asked), both => Assert.True(Math.Abs(both.First.At - both.Second.At) <= 10 && Math.Abs(both.First.To.X - both.Second.To.X) < 0.05 && Math.Abs(both.First.To.Y - both.Second.To.Y) < 0.05, said));
        }
    }

    /// <summary>Letting go ends the steering and is no click; the next click is one. Meanwhile the gauntlet is closed.</summary>
    [Fact]
    public void LettingGoOfTheHeroIsNoClick()
    {
        var stage = Open();
        var view = stage.Q("#map-viewport");
        var at = In(stage, 900, 300);
        Down(stage, at);
        Assert.False(view.HasClass("is-steering"));
        stage.H.Wait(0.25);
        Assert.True(view.HasClass("is-steering"));
        stage.H.Move(at + new Vector2(60, 40));
        stage.H.Wait(0.2);
        Assert.Equal(2, stage.Clock.Asked.Count);
        Assert.All(stage.Clock.Asked, a => Assert.StartsWith("steer ", a));
        // Nothing is looked at between the last look and letting go, and the click there is swallowed.
        stage.H.Input.PointerMove(at + new Vector2(200, 10));
        Up(stage, at + new Vector2(200, 10));
        stage.H.Wait(0.5);
        Assert.Equal(2, stage.Clock.Asked.Count);
        Assert.False(view.HasClass("is-steering"));
        Assert.True(stage.Clock.Travelling);
        stage.H.Click(at);
        Assert.Equal(3, stage.Clock.Asked.Count);
        Assert.StartsWith("set out ", stage.Clock.Asked[^1]);
    }

    /// <summary>The hero follows the pointer over a mark too, and doesn't once the window has lost the focus or the hero is kept.</summary>
    [Fact]
    public void SteeringEndsWithTheFocusAndWhenTheHeroIsKept()
    {
        var stage = Open();
        var at = In(stage, 900, 300);
        Down(stage, at);
        stage.H.Wait(0.25);
        stage.H.Input.WindowBlur();
        stage.H.Move(at + new Vector2(80, 0));
        stage.H.Wait(0.4);
        Assert.Single(stage.Clock.Asked);
        Assert.False(stage.Q("#map-viewport").HasClass("is-steering"));
        Up(stage, at);
        stage.H.Input.WindowFocus();

        stage = Open();
        Down(stage, at);
        stage.H.Wait(0.25);
        stage.Clock.Stands = true;
        stage.H.Move(at + new Vector2(80, 0));
        stage.H.Wait(0.4);
        Assert.Single(stage.Clock.Asked);
        Assert.False(stage.Q("#map-viewport").HasClass("is-steering"));
        Up(stage, at);
    }

    /// <summary>What is let go before it steers is let go for good, however it ends: a click, a window that loses the focus, the button up outside the window, where the page hears nothing of it.</summary>
    [Theory]
    [InlineData("click")]
    [InlineData("blur")]
    [InlineData("outside")]
    public void WhatIsLetGoEarlyNeverSteers(string how)
    {
        var stage = Open();
        var at = In(stage, 900, 300);
        Down(stage, at);
        if (how == "click")
            Up(stage, at);
        else if (how == "blur")
        {
            stage.H.Input.WindowBlur();
            stage.H.Input.WindowFocus();
        }
        else
        {
            stage.H.Move(new(-40, 300));
            Up(stage, new(-40, 300));
        }
        var asked = stage.Clock.Asked.Count;
        Assert.Equal(how == "click" ? 1 : 0, asked);
        if (how != "outside")
        {
            stage.H.Wait(0.4);
            Assert.False(stage.Q("#map-viewport").HasClass("is-steering"));
        }
        stage.H.Move(at + new Vector2(80, 40));
        stage.H.Wait(0.4);
        Assert.False(stage.Q("#map-viewport").HasClass("is-steering"));
        Assert.Equal(asked, stage.Clock.Asked.Count);
    }

    /// <summary>A trip that begins while the view is dragged takes it out of the player's hand, and doesn't give it back.</summary>
    [Fact]
    public void ATripTakesTheViewOutOfTheHand()
    {
        var stage = Fresh().At("sunward-coast", "seabridge").Open();
        var at = In(stage, 700, 300);
        Down(stage, at, MouseButton.Right);
        stage.H.Move(at + new Vector2(30, 0));
        Assert.Equal("pan -30 0", stage.Camera.Asked[^1]);
        stage.Q("#map-boat").Click();
        stage.H.Frame();
        Assert.NotNull(stage.Clock.Trip);
        Assert.False(stage.Q("#map-viewport").HasClass("is-panning"));
        var asked = stage.Camera.Asked.Count;
        stage.H.Move(at + new Vector2(90, 20));
        Up(stage, at + new Vector2(90, 20), MouseButton.Right);
        Assert.Equal(asked, stage.Camera.Asked.Count);
    }

    // ---------- Dragging and the wheel ----------

    /// <summary>The right and the middle button drag the land with the pointer; the hero stays where they are, and the view stays put when they move.</summary>
    [Theory]
    [InlineData(MouseButton.Right)]
    [InlineData(MouseButton.Middle)]
    public void DraggingMovesTheLandWithThePointer(MouseButton button)
    {
        var stage = Open();
        var from = In(stage, 700, 300);
        var (x, y) = View(stage, from);
        var under = stage.Camera.Look.ToLand(x, y);
        Down(stage, from, button);
        Assert.True(stage.Q("#map-viewport").HasClass("is-panning"));
        stage.H.Move(from + new Vector2(-120, 40));
        stage.H.Move(from + new Vector2(150, 90));
        Assert.Equal((x + 150, y + 90), stage.Camera.Look.ToView(under), (a, b) => Math.Abs(a.Item1 - b.Item1) < 0.001 && Math.Abs(a.Item2 - b.Item2) < 0.001);
        Assert.Equal(["pan 120 -40", "pan -270 -50"], stage.Camera.Asked);
        // Past the window's edge it goes on.
        stage.H.Move(new(-40, 300));
        Up(stage, new(-40, 300), button);
        Assert.False(stage.Q("#map-viewport").HasClass("is-panning"));
        var asked = stage.Camera.Asked.Count;
        Assert.Equal(3, asked);
        stage.H.Move(from);
        Assert.Equal(asked, stage.Camera.Asked.Count);
        Assert.Empty(stage.Clock.Asked);
        Assert.Equal("false", stage.Q("#map-follow").GetAttribute("aria-pressed"));
    }

    /// <summary>A wheel's turn zooms round the pointer by exp(-0.0016 a px), and with Shift or sideways it moves the view; on the caravan's list it scrolls the list.</summary>
    [Fact]
    public void TheWheelZoomsRoundThePointer()
    {
        var stage = Open();
        stage.Camera.Pan(1, 0);
        var at = In(stage, 300, 120);
        var (x, y) = View(stage, at);
        var under = stage.Camera.Look.ToLand(x, y);
        var scale = stage.Camera.Look.Scale;
        stage.H.Input.Wheel(at, new(0, 120));
        Assert.Equal(scale * Math.Exp(-0.0016 * 120), stage.Camera.Look.Scale, 1e-9);
        Assert.Equal((x, y), stage.Camera.Look.ToView(under), (a, b) => Math.Abs(a.Item1 - b.Item1) < 0.001 && Math.Abs(a.Item2 - b.Item2) < 0.001);
        stage.Camera.Asked.Clear();
        stage.H.Input.Wheel(at, new(0, 60), KeyModifiers.Shift);
        stage.H.Input.Wheel(at, new(-60, 20));
        Assert.Equal(["pan 60 0", "pan -60 0"], stage.Camera.Asked);
        Assert.Empty(stage.Clock.Asked);
    }

    [Fact]
    public void OverTheCaravansListTheMouseIsTheLists()
    {
        var stage = Fresh();
        stage.At("alder-vale", "alderkeep", more: w => w with { Caravans = ["alderkeep", "crownspire", "greenwatch", "westport", "stormhold", "mirewatch", "canopyhold", "lakespire", "miragehold", "ravenwatch"] }).Open();
        stage.Press("map-caravan");
        stage.H.Wait(0.1);
        stage.Camera.Asked.Clear();
        var list = stage.Q("#map-caravan-list");
        var at = stage.H.Middle(list);
        for (var turn = 0; turn < 3; turn++)
            stage.H.Input.Wheel(at, new(0, 120));
        stage.H.Wait(0.5);
        Assert.True(list.ScrollTop > 0, "the list didn't scroll");
        Down(stage, at, MouseButton.Right);
        stage.H.Move(at + new Vector2(0, 30));
        Up(stage, at, MouseButton.Right);
        Assert.DoesNotContain(stage.Camera.Asked, a => a.StartsWith("pan") || a.StartsWith("zoom"));
        // Beside the list a click only closes it (map.js 1326), and the view goes back to the hero.
        stage.Clock.Asked.Clear();
        stage.H.Click(In(stage, 1100, 300));
        Assert.True(stage.Q("#map-caravan-panel").Hidden);
        Assert.Empty(stage.Clock.Asked);
        Assert.Equal("follow", stage.Camera.Asked[^1]);
        stage.H.Click(In(stage, 1100, 300));
        Assert.Single(stage.Clock.Asked);
    }

    /// <summary>A road pointed at in the list is framed beside it (GM4-130): the list covers none of it.</summary>
    [Fact]
    public void ARoadPointedAtLiesBesideTheList()
    {
        var stage = Fresh();
        string[] cities = ["crownspire", "greenwatch", "westport", "stormhold", "mirewatch", "canopyhold", "lakespire", "miragehold", "ravenwatch"];
        stage.At("alder-vale", "alderkeep", more: w => w with { Caravans = ["alderkeep", .. cities] }).Open();
        stage.Press("map-caravan");
        stage.H.Frame();
        var covered = stage.Q("#map-caravan-panel").GetBoundingClientRect().Right - stage.Q("#map-viewport").GetBoundingClientRect().Left;
        Assert.True(covered > 300);
        foreach (var city in cities)
        {
            stage.Q($"[data-caravan-go={city}]").Focus();
            stage.H.Frame();
            Assert.Equal(covered, stage.Camera.Covered, 0.01);
            var look = stage.Camera.Look;
            Assert.All(stage.Camera.Framed, p => Assert.True(look.ToView(p) is var (x, y) && x > covered && x < look.Width && y > 0 && y < look.Height, $"{city}: {look.ToView(p)}"));
        }
        stage.Press("map-caravan-close");
        Assert.True(stage.Camera.Following);
    }

    /// <summary>The view goes after the hero by itself, frame by frame and by the time each took, until it is there; then nothing is due any more.</summary>
    [Fact]
    public void TheViewGoesAfterTheHero()
    {
        var stage = Open();
        var from = stage.Camera.Look;
        var region = stage.World.Region("alder-vale");
        void Hero(double x) => stage.S.Session.Change(save => save with { World = save.World!.At(stage.World, region.ToContinent(new(x, 490))) });
        double Left() => (stage.Now.Standing().X - stage.Camera.Look.X) / (stage.Now.Standing().X - from.X);
        Hero(520);
        Assert.Equal(1, Left(), 1e-9);
        // The first frame counts as a sixtieth of a second, the others as long as they took.
        stage.H.Frame(1 / 30.0);
        Assert.Equal(0.82, Left(), 1e-6);
        stage.H.Frame(1 / 30.0);
        Assert.Equal(Math.Pow(0.82, 3), Left(), 1e-4);
        stage.H.Frame(0.1);
        Assert.Equal(Math.Pow(0.82, 9), Left(), 1e-4);
        stage.H.Wait(1);
        Assert.Equal((stage.Now.Standing().X, stage.Now.Standing().Y, false), (stage.Camera.Look.X, stage.Camera.Look.Y, stage.Camera.Moving));
        // The time it stood there doesn't count for the next way.
        from = stage.Camera.Look;
        Hero(420);
        stage.H.Frame(1 / 30.0);
        Assert.Equal(0.82, Left(), 1e-6);
    }

    // ---------- The gauntlets ----------

    /// <summary>The three gauntlets (GM4-42): open over the land, pointing with the fingertip over what can be clicked (GM4-131), closed while something is held; the plain cursor over the list.</summary>
    [Fact]
    public void TheGauntletSaysWhatAClickWouldDo()
    {
        var stage = Open("alder-vale", 420, 490);
        UiCursorImage? Now() => stage.H.Input.CursorImage;
        var land = In(stage, 1000, 350);
        Assert.Null(Mark(stage, land));
        stage.H.Move(land);
        Assert.Equal(("ui/cursors/open-48.png", new Vector2(24, 24)), (Now()?.Url, Now()?.Hotspot ?? default));
        Down(stage, land, MouseButton.Right);
        stage.H.Move(land + new Vector2(5, 5));
        Assert.Equal(("ui/cursors/grab-48.png", new Vector2(24, 24)), (Now()?.Url, Now()?.Hotspot ?? default));
        Up(stage, land, MouseButton.Right);
        stage.H.Move(stage.Middle("[data-map-hero]"));
        Assert.Equal(("ui/cursors/point-48.png", new Vector2(12, 8)), (Now()?.Url, Now()?.Hotspot ?? default));
        Assert.Equal("pointer", stage.H.Input.Cursor);
        // The hero steered: closed over a mark too.
        Down(stage, stage.Middle("[data-map-hero]"));
        stage.H.Wait(0.25);
        Assert.Equal("ui/cursors/grab-48.png", Now()?.Url);
        Up(stage, stage.Middle("[data-map-hero]"));
        // By the window's edge, where the large picture would reach over it, the small one, with its own fingertip.
        var look = stage.Camera.Look;
        stage.Camera.Pan(look.ToView(stage.Clock.World!.Standing()).X - look.Width + 6, 0);
        stage.H.Frame();
        stage.H.Move(Of(stage, stage.Clock.World.Standing()));
        Assert.Equal(("ui/cursors/point-32.png", new Vector2(8, 5)), (Now()?.Url, Now()?.Hotspot ?? default));
        stage.Camera.Pan(look.Width / 2, 0);
        stage.H.Frame();
        // The hero is kept: nothing to click, so the open one.
        stage.Clock.Stands = true;
        stage.Clock.Pass(0);
        stage.H.Move(stage.Middle("[data-map-hero]") + new Vector2(1, 0));
        Assert.Equal("ui/cursors/open-48.png", Now()?.Url);
        // The picture's tip is where it clicks: there is something under the hotspot and nothing above it.
        foreach (var (size, x, y) in new[] { (48, 12, 8), (32, 8, 5) })
        {
            var picture = Statventure.Imaging.ImageFile.Load(Path.Combine(RaceOracle.Engine, "Assets", "UI", "cursors", $"point-{size}.png"));
            int Alpha(int px, int py) => picture.Pixels[(py * size + px) * 4 + 3];
            Assert.True(Alpha(x, y) > 200, $"nothing at {x}, {y} of {size}");
            Assert.All(Enumerable.Range(0, y - 4), above => Assert.True(Alpha(x, above) < 40, $"the finger goes on above {x}, {y} of {size}"));
        }
    }
}
