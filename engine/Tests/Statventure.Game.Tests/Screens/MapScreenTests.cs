using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Map;
using Statventure.Game.Session;
using Statventure.Game.Settings;
using Statventure.Platform;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The map's window at work (GM4 step B8; Docs/Game/World.md, "How it works", "B8"): opening and closing, the keys, the caravan's list, a trip, and that it
/// writes only what is different. The old game's own checks of it are among them ("The map's own checks").
/// </summary>
public class MapScreenTests(MapStageOfAClass made) : IClassFixture<MapStageOfAClass>
{
    MapStage Fresh() => made.Stage.Fresh();

    static readonly WorldPoint Millhaven = new(1554, 315);

    static WorldState To(MapStage stage, WorldState world, WorldPoint to) =>
        world with { Destination = to, Route = stage.Clock.Routes.Plan(world.Standing(), to)!.Points };

    MapStage Travelling()
    {
        var stage = Fresh();
        stage.At("alder-vale", "alderkeep", more: w => To(stage, w, new(3000, 4000))).Open();
        stage.Clock.GoOn();
        return stage;
    }

    MapStage Castle(params string[] others) => Fresh().At("alder-vale", "alderkeep", more: w => w with { Caravans = [.. w.Caravans, .. others] }).Open();

    static readonly string[] Cities = ["crownspire", "greenwatch", "westport", "stormhold", "mirewatch", "canopyhold", "lakespire", "miragehold", "ravenwatch"];

    // ---------- Opening and closing ----------

    /// <summary>A new character's map (the old <c>runMapChecks</c>): a window of its own at 08:00 in Alderkeep, the focus on its ×.</summary>
    [Fact]
    public void ItOpensAsAWindowOnTheHerosTown()
    {
        var stage = Fresh();
        stage.H.Sounds.Clear();
        stage.Open();
        Assert.True(stage.Map.IsOpen);
        Assert.True(stage.H.Document.Body.HasClass("modal-open"));
        Assert.Equal(["ui-open"], stage.H.Sounds);
        Assert.Equal("dialog", stage.Q(".map-dialog").GetAttribute("role"));
        Assert.Equal(("Spring 1", "08:00", "Daylight"), (stage.Says("map-day"), stage.Says("map-clock"), stage.Says("map-light-label")));
        Assert.Equal(("Alderkeep · Castle city", "Town", "Safe"), (stage.Says("map-location"), stage.Says("map-zone"), stage.Says("map-zone-level")));
        Assert.Equal(("THE ALDER VALE · LEVEL 1–15", "The roads ahead"), (stage.Says("map-region-eyebrow"), stage.Says("map-title")));
        Assert.Equal(MapTexts.Roads, stage.Says("map-status"));
        Assert.Equal(stage.Q(".map-header .modal-close"), stage.H.Document.FocusedElement);
        Assert.Null(stage.H.Document.QuerySelector("#map-select-character"));
        Assert.Equal(["open surface#map-land", "show 480"], stage.View.Told);
        // Opened again while it is open: nothing.
        stage.Open();
        Assert.Equal(2, stage.View.Told.Count);
    }

    [Theory]
    [InlineData(".map-header .modal-close")]
    [InlineData(".modal-backdrop")]
    [InlineData("Escape")]
    [InlineData("m")]
    [InlineData("M")]
    public void ItCloses(string how)
    {
        var stage = Fresh();
        stage.Open();
        if (how == ".modal-backdrop")
            stage.H.Click(new Vector2(5, 5));
        else if (how.StartsWith('.'))
            stage.H.Click(stage.Q("#map-modal " + how));
        else
            Assert.True(stage.Key(how, how == "Escape" ? how : "KeyM"));
        Assert.False(stage.Map.IsOpen);
        Assert.False(stage.H.Document.Body.HasClass("modal-open"));
        Assert.Equal("close", stage.View.Told[^1]);
        // What it showed is shown again when it opens again.
        stage.Open();
        Assert.Equal(["close", "open surface#map-land", "show 480"], stage.View.Told[^3..]);
    }

    /// <summary>A journey pauses when the map closes, and closing goes before the picture of a trip: it is made (GM4-28).</summary>
    [Fact]
    public void ClosingPausesAJourneyAndMakesATrip()
    {
        var stage = Travelling();
        stage.Clock.Pass(0.1);
        Assert.True(stage.Clock.Travelling);
        stage.Key("m", "KeyM");
        Assert.False(stage.Clock.Travelling);
        Assert.NotNull(stage.Now.Destination);

        Fresh().At("sunward-coast", "seabridge").Open().Press("map-boat");
        stage.Clock.Pass(1);
        Assert.Equal("sunward-coast", stage.Now.Region);
        stage.H.Click(stage.Q(".map-header .modal-close"));
        Assert.False(stage.Map.IsOpen);
        Assert.Equal("cinder-isle", stage.Now.Region);
    }

    /// <summary>Another window over the map (the old check: the settings) leaves it open when it closes, and takes its keys while it is there.</summary>
    [Fact]
    public void AnotherWindowOverItKeepsItOpen()
    {
        var stage = Fresh();
        stage.Open();
        var over = stage.H.Layer("over");
        stage.H.Ui.Windows.Open(over);
        foreach (var (key, code) in new[] { ("m", "KeyM"), ("0", "Digit0"), ("ArrowLeft", "ArrowLeft"), (" ", "Space"), ("1", "Digit1") })
            stage.Key(key, code);
        Assert.True(stage.Map.IsOpen);
        Assert.Empty(stage.Clock.Asked);
        Assert.Equal(["follow"], stage.Camera.Asked);
        stage.Key("Escape", "Escape");
        Assert.False(stage.H.Ui.Windows.IsOpen(over));
        Assert.True(stage.Map.IsOpen);
        Assert.True(stage.H.Document.Body.HasClass("modal-open"));
    }

    /// <summary>Without a character there is no map; it closes with the character, and the next one's says nothing of the last one's.</summary>
    [Fact]
    public void ItIsTheOpenCharacters()
    {
        using var stage = new MapStage();
        stage.Open();
        stage.Clock.Tell("Entered somewhere.");
        Assert.Equal("Entered somewhere.", stage.Says("map-status"));
        stage.S.Session.Leave();
        stage.H.Frame();
        Assert.False(stage.Map.IsOpen);
        Assert.False(stage.H.Ui.Commands.IsEnabled(MapScreen.OpenCommand));
        stage.S.Session.New("Mira");
        Assert.True(stage.H.Ui.Commands.IsEnabled(MapScreen.OpenCommand));
        stage.Open();
        Assert.Equal(MapTexts.Roads, stage.Says("map-status"));
    }

    /// <summary>As the game has it until GM4's steps D1 and D2: the window shows the world, its view can be moved, and it offers nothing that wouldn't work.</summary>
    [Fact]
    public void WhatDoesntWorkYetIsntOffered()
    {
        using var stage = new MapStage(still: true);
        stage.At("alder-vale", "alderkeep", more: w => w with { Caravans = [.. w.Caravans, "greenwatch"], Carriage = new(), Destination = Millhaven, Route = [Millhaven] }).Open();
        var before = stage.S.Session.Current;
        Assert.Equal("Alderkeep · Castle city", stage.Says("map-location"));
        Assert.StartsWith("Travel paused · Fastest route · 77.6 km remaining", stage.Says("map-instructions"));
        var works = stage.Q("#map-modal").Descendants().Where(e => e.Tag == "button" && !e.IsDisabled && e.GetClientRects().Count > 0).Select(b => b.GetAttribute("aria-label") ?? b.Id).ToList();
        Assert.Equal(["Close regional map", "Close regional map", "Zoom out", "map-fit", "map-follow", "Zoom in"], works);
        foreach (var (key, code) in new[] { (" ", "Space"), ("x", "KeyX"), ("k", "KeyK"), ("n", "KeyN"), ("0", "Digit0"), ("y", "KeyY"), ("+", "Equal"), ("2", "Digit2"), ("ArrowUp", "ArrowUp") })
            stage.Key(key, code);
        // Neither does a click on the map, on a settlement or on the hero.
        Assert.All(stage.H.Document.QuerySelectorAll(".map-place, .map-hero"), mark => Assert.Equal(("true", "-1"), (mark.GetAttribute("aria-disabled"), mark.GetAttribute("tabindex"))));
        stage.H.Click(stage.Middle("#map-viewport"));
        stage.H.Click(stage.Middle("[data-map-hero]"));
        stage.Key("!", "Digit1", KeyModifiers.Shift);
        Assert.True(stage.Map.IsOpen);
        Assert.Same(before, stage.S.Session.Current);
    }

    // ---------- The keys ----------

    /// <summary>Every button of the window has a key: named in its corner, for a screen reader and in its tooltip (the old <c>data-map-hotkey</c> check).</summary>
    [Fact]
    public void EveryButtonNamesItsKey()
    {
        var stage = Castle("greenwatch");
        var keys = new HashSet<string>();
        foreach (var button in stage.Q("#map-modal").Descendants().Where(e => e.Tag == "button" && !e.HasClass("modal-backdrop") && !e.IsDescendantOf(stage.Q("#map-caravan-panel"))))
        {
            var key = button.GetAttribute("data-map-hotkey");
            Assert.False(string.IsNullOrEmpty(key), button.TextContent);
            Assert.True(keys.Add(key), $"{key} twice");
            Assert.False(string.IsNullOrEmpty(button.GetAttribute("aria-keyshortcuts")));
            Assert.Contains("Shortcut: ", button.GetAttribute("title"));
        }
        // The 13 of the table, the ×'s M, and the four settlements and three roads of the Alder Vale (the third, to the Starpit Plain, since step C8).
        Assert.Equal(13 + 1 + 7, keys.Count);
    }

    /// <summary>Each key presses its button, in small letters or capitals.</summary>
    [Theory]
    [InlineData("k", "KeyK", "")]
    [InlineData("n", "KeyN", "carriage")]
    [InlineData("N", "KeyN", "carriage")]
    [InlineData("+", "BracketRight", "in")]
    [InlineData("=", "Equal", "in")]
    [InlineData("-", "Slash", "out")]
    [InlineData("0", "Digit0", "whole")]
    [InlineData("y", "KeyY", "follow")]
    [InlineData("Y", "KeyY", "follow")]
    [InlineData("x", "KeyX", "clear")]
    [InlineData(" ", "Space", "go on")]
    [InlineData("2", "Digit2", "set out 1554 315")]
    [InlineData("2", "Numpad2", "set out 1554 315")]
    public void EveryKeyPressesItsButton(string key, string code, string asked)
    {
        var stage = Fresh();
        stage.At("alder-vale", "alderkeep", more: w => To(stage, w, new(3000, 4000)) with { Caravans = ["alderkeep", "greenwatch"], Carriage = new() }).Open();
        stage.Camera.Asked.Clear();
        // Not with Ctrl, Alt or Meta, not held down, not in a field.
        stage.Q("#map-viewport").Focus();
        foreach (var with in new[] { KeyModifiers.Control, KeyModifiers.Alt, KeyModifiers.Super })
            stage.Key(key, code, with);
        stage.H.Settings.ZoomLevel = 0;
        stage.H.Input.KeyDown(key, code, repeat: true);
        var field = stage.Q(".map-footer").Append("input");
        stage.H.Frame();
        field.Focus();
        Assert.False(stage.Key(key, code));
        field.Remove();
        Assert.Empty(stage.Clock.Asked.Concat(stage.Camera.Asked));
        Assert.True(stage.Q("#map-caravan-panel").Hidden);

        Assert.True(stage.Key(key, code));
        Assert.Equal(asked == "" ? [] : [asked], stage.Clock.Asked.Concat(stage.Camera.Asked));
        Assert.Equal(key == "k", !stage.Q("#map-caravan-panel").Hidden);
    }

    /// <summary>The speeds by the key's place: Shift with the first four digits, whatever a German, a French or an American keyboard types there (the old check).</summary>
    [Theory]
    [InlineData("!", "Digit1", 0.5)]
    [InlineData("\"", "Digit2", 1)]
    [InlineData("§", "Digit3", 1.5)]
    [InlineData("$", "Digit4", 2)]
    [InlineData("1", "Digit1", 0.5)]
    [InlineData("4", "Digit4", 2)]
    [InlineData("@", "Digit2", 1)]
    [InlineData("#", "Digit3", 1.5)]
    [InlineData("3", "Numpad3", 1.5)]
    public void ShiftAndADigitChangeTheSpeedOnAnyKeyboard(string key, string code, double speed)
    {
        var stage = Fresh();
        var other = speed == 2 ? 1 : 2;
        stage.At("alder-vale", "alderkeep", more: w => w with { TimeSpeed = other }).Open();
        Assert.False(stage.Key(key, code, KeyModifiers.Shift | KeyModifiers.Control));
        Assert.Equal(other, stage.Now.TimeSpeed);
        Assert.True(stage.Key(key, code, KeyModifiers.Shift));
        Assert.Equal(speed, stage.Now.TimeSpeed);
        Assert.Equal([speed], stage.Q("#map-modal").Descendants().Where(e => e.HasAttribute("data-map-speed") && e.GetAttribute("aria-pressed") == "true").Select(e => double.Parse(e.GetAttribute("data-map-speed")!, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void ShiftAndTheFifthDigitIsNoSpeed()
    {
        var stage = Fresh();
        stage.Open();
        Assert.False(stage.Key("%", "Digit5", KeyModifiers.Shift));
        Assert.Empty(stage.Clock.Asked);
    }

    /// <summary>A button that is off or not there isn't pressed by its key either.</summary>
    [Fact]
    public void AKeyGoesRoundNoButtonThatIsOff()
    {
        var stage = Fresh();
        stage.At("alder-vale", "millhaven").Open();
        stage.Camera.ZoomAt(100, 0, 0);
        stage.Camera.Asked.Clear();
        foreach (var (key, code) in new[] { ("x", "KeyX"), ("k", "KeyK"), ("n", "KeyN"), ("v", "KeyV"), ("+", "Equal"), ("8", "Digit8") })
            Assert.False(stage.Key(key, code), key);
        Assert.Empty(stage.Clock.Asked.Concat(stage.Camera.Asked));
    }

    /// <summary>M opens the map as the sheet's Map button does, and not at all while that button is off (until GM4 step D1) or while another window is open.</summary>
    [Fact]
    public void MDoesWhatTheSheetsButtonDoes()
    {
        using var stage = new MapStage();
        Assert.True(stage.Q("#map-open-button").IsDisabled);
        Assert.False(stage.Key("m", "KeyM"));
        Assert.False(stage.Map.IsOpen);

        var button = stage.Q("#map-open-button");
        button.RemoveAttribute("disabled");
        button.AddEventListener("click", _ => stage.H.Ui.Commands.Run(MapScreen.OpenCommand));
        stage.H.Frame();
        var over = stage.H.Layer("over");
        stage.H.Ui.Windows.Open(over);
        stage.Key("m", "KeyM");
        Assert.False(stage.Map.IsOpen);
        stage.H.Ui.Windows.Close(over);
        stage.H.Input.KeyDown("m", "KeyM", repeat: true);
        Assert.False(stage.Map.IsOpen);
        Assert.True(stage.Key("m", "KeyM"));
        Assert.True(stage.Map.IsOpen);
        stage.H.Input.KeyDown("m", "KeyM", repeat: true);
        Assert.True(stage.Map.IsOpen);
        Assert.False(stage.Key("m", "KeyM", KeyModifiers.Control));
        Assert.True(stage.Map.IsOpen);
        Assert.True(stage.Key("m", "KeyM"));
        Assert.False(stage.Map.IsOpen);
    }

    /// <summary>Space right after opening, with nowhere to go, pressed the × that has the focus and closed the old map (GM4-28). Now it never presses what has the focus.</summary>
    [Fact]
    public void SpaceOnlyPausesAndGoesOn()
    {
        var stage = Castle("greenwatch");
        Assert.Equal("Close regional map", stage.H.Document.FocusedElement!.GetAttribute("aria-label"));
        Assert.True(stage.Key(" ", "Space"));
        // Held down: the key's repeats don't either.
        stage.H.Input.KeyDown(" ", "Space");
        stage.H.Input.KeyDown(" ", "Space", repeat: true);
        stage.H.Input.KeyUp(" ", "Space");
        Assert.True(stage.Map.IsOpen);
        Assert.Empty(stage.Clock.Asked);
        stage.Press("map-caravan");
        stage.Q("[data-caravan-go]").Focus();
        stage.Key(" ", "Space");
        Assert.Empty(stage.Clock.Asked);
        // Enter presses it.
        stage.Key("Enter", "Enter");
        Assert.Equal(["board Caravan greenwatch"], stage.Clock.Asked);
    }

    [Fact]
    public void SpacePausesAJourneyAndTakesItUpAgain()
    {
        var stage = Travelling();
        stage.Clock.Asked.Clear();
        Assert.Equal("Pause travel", stage.Says("map-pause"));
        stage.Key(" ", "Space");
        Assert.Equal(("Resume travel", false), (stage.Says("map-pause"), stage.Clock.Travelling));
        Assert.StartsWith("Travel paused · ", stage.Says("map-instructions"));
        stage.Key(" ", "Space");
        Assert.Equal(("Pause travel", true), (stage.Says("map-pause"), stage.Clock.Travelling));
        Assert.StartsWith("Travelling · ", stage.Says("map-instructions"));
        Assert.Equal(["stop", "go on"], stage.Clock.Asked);
        // The button says and does the same.
        stage.Press("map-pause").Press("map-pause");
        Assert.Equal(["stop", "go on", "stop", "go on"], stage.Clock.Asked);
        stage.Press("map-cancel");
        Assert.Null(stage.Now.Destination);
        Assert.True(stage.Q("#map-pause").IsDisabled && stage.Q("#map-cancel").IsDisabled);
    }

    /// <summary>The arrow keys move the view wherever the focus is (in the old map only while the view itself had it, GM4-28), and go on while they are held.</summary>
    [Fact]
    public void TheArrowsAlwaysMoveTheView()
    {
        var stage = Castle("greenwatch");
        stage.Camera.Asked.Clear();
        Assert.Equal("true", stage.Q("#map-follow").GetAttribute("aria-pressed"));
        foreach (var key in new[] { "ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown" })
            Assert.True(stage.Key(key, key));
        stage.H.Input.KeyDown("ArrowUp", "ArrowUp", repeat: true);
        Assert.Equal(["pan -90 0", "pan 90 0", "pan 0 -90", "pan 0 90", "pan 0 -90"], stage.Camera.Asked);
        Assert.Equal("false", stage.Q("#map-follow").GetAttribute("aria-pressed"));
        foreach (var with in new[] { KeyModifiers.Control, KeyModifiers.Alt, KeyModifiers.Super })
            Assert.False(stage.Key("ArrowUp", "ArrowUp", with));
        Assert.Equal(5, stage.Camera.Asked.Count);
    }

    // ---------- The caravan's list ----------

    /// <summary>The list: nearest first, the road shown of the one pointed at or with the focus, and a trip taken from it.</summary>
    [Fact]
    public void TheCaravansListShowsAndSends()
    {
        var stage = Castle("ravenwatch", "greenwatch", "crownspire");
        stage.Press("map-caravan");
        Assert.False(stage.Q("#map-caravan-panel").Hidden);
        Assert.Equal(("Alderkeep", MapTexts.CaravanHint), (stage.Says("map-caravan-from"), stage.Says("map-caravan-status")));
        Assert.Equal("map-caravan-close", stage.H.Document.FocusedElement!.Id);
        var rows = stage.Q("#map-caravan-list").ElementChildren.ToList();
        Assert.Equal(3, rows.Count);
        var km = rows.Select(r => stage.Clock.Routes.Caravan("alderkeep", r.GetAttribute("data-to"))!.Km).ToList();
        Assert.Equal(km.Order(), km);

        stage.H.Move(stage.H.Middle(rows[1].ElementChildren.First()));
        string Road() => stage.View.Told.Last(t => t.StartsWith("point ", StringComparison.Ordinal));
        Assert.Equal($"point {rows[1].GetAttribute("data-to")}", Road());
        Assert.StartsWith("frame ", stage.Camera.Asked[^1]);
        Assert.EndsWith(" 500", stage.Camera.Asked[^1]);
        Assert.Equal([false, true, false], rows.Select(r => r.HasClass("is-previewed")));
        var told = stage.View.Told.Count;
        stage.H.Move(stage.H.Middle(rows[1].ElementChildren.First()) + new Vector2(3, 0));
        stage.H.Move(stage.H.Middle(rows[1].ElementChildren.ElementAt(1)));
        Assert.Equal(told, stage.View.Told.Count);
        rows[2].Descendants().First(e => e.Tag == "button").Focus();
        Assert.Equal([false, false, true], rows.Select(r => r.HasClass("is-previewed")));

        // The × gives the focus back, and no road is shown any more.
        stage.Press("map-caravan-close");
        Assert.True(stage.Q("#map-caravan-panel").Hidden);
        Assert.Equal("map-caravan", stage.H.Document.FocusedElement!.Id);
        Assert.Equal(("point ", "follow"), (Road(), stage.Camera.Asked[^1]));

        stage.Press("map-caravan");
        stage.H.Click(stage.Q("[data-caravan-go=\"greenwatch\"]"));
        Assert.Equal(["board Caravan greenwatch"], stage.Clock.Asked);
        Assert.True(stage.Q("#map-caravan-panel").Hidden);
        Assert.Equal("greenwatch", stage.Clock.Trip!.Place.Id);
    }

    /// <summary>Without the fare a row's button is off and says why; the purse filled, it works.</summary>
    [Fact]
    public void TheCaravansFareMustBeThere()
    {
        var stage = Castle(Cities);
        stage.Hero(hero => hero with { Purse = new() { Silver = 1 } }).Press("map-caravan");
        var buttons = stage.Q("#map-caravan-list").Descendants().Where(e => e.Tag == "button").ToList();
        Assert.Equal(9, buttons.Count);
        Assert.All(buttons, b => Assert.Equal((true, MapTexts.CaravanTooDear), (b.IsDisabled, b.GetAttribute("title"))));
        // Money for the nearest, to the last coin.
        var trips = stage.Clock.Routes.Caravans(stage.Now.Caravans, "alderkeep");
        stage.Hero(hero => hero with { Purse = new() { Silver = (int)trips[0].Fare } });
        Assert.Equal(trips.Select(t => t.Fare > trips[0].Fare), buttons.Select(b => b.IsDisabled));
        Assert.Null(buttons[0].GetAttribute("title"));
    }

    /// <summary>A click on the map closes the list and nothing else; one inside the list doesn't.</summary>
    [Fact]
    public void AClickOnTheMapClosesTheList()
    {
        var stage = Castle("greenwatch");
        stage.Press("map-caravan");
        stage.Press("map-caravan-title").Press("map-status");
        Assert.False(stage.Q("#map-caravan-panel").Hidden);
        stage.H.Click(stage.Middle("#map-viewport"));
        Assert.True(stage.Q("#map-caravan-panel").Hidden);
        Assert.Empty(stage.Clock.Asked);
    }

    /// <summary>The list goes when what it offers does: the hero sets out, or falls.</summary>
    [Fact]
    public void TheListGoesWithTheCaravan()
    {
        var stage = Castle("greenwatch");
        stage.Press("map-caravan");
        stage.Key("2", "Digit2");
        Assert.True(stage.Clock.Travelling);
        Assert.True(stage.Q("#map-caravan-panel").Hidden);
        stage.Clock.Stop();
        stage.At("alder-vale", "alderkeep", more: w => w with { Caravans = ["alderkeep", "greenwatch"] }).Press("map-caravan");
        Assert.False(stage.Q("#map-caravan-panel").Hidden);
        stage.Hero(hero => hero with { Hp = 0 });
        Assert.True(stage.Q("#map-caravan-panel").Hidden && stage.Q("#map-caravan").Hidden);
        Assert.All(stage.Q("#map-destinations").ElementChildren, b => Assert.True(b.IsDisabled));
        // The focus stays on what isn't the region's when that changes.
        stage.Q("#map-follow").Focus();
        stage.At("verdant-reach", "greenwatch");
        Assert.Equal("map-follow", stage.H.Document.FocusedElement!.Id);
    }

    // In a window of this height, with the list open; the shared stage gets its size back.
    static void In(MapStage stage, int width, int height, Action checks)
    {
        void Size(int w, int h)
        {
            stage.H.Document.SetViewport(w, h);
            stage.H.Frame();
        }
        Size(width, height);
        try
        {
            checks();
        }
        finally
        {
            Size(1440, 960);
        }
    }

    /// <summary>Up to 820 px of height the list takes the window's whole height, over the header and the buttons; above that it lies in the map (GM4-100).</summary>
    [Theory]
    [InlineData(820, 600, true)]
    [InlineData(640, 700, true)]
    [InlineData(1440, 820, true)]
    [InlineData(1440, 821, false)]
    [InlineData(640, 960, false)]
    public void InALowWindowTheListTakesTheWholeHeight(int width, int height, bool whole)
    {
        var stage = Castle(Cities);
        In(stage, width, height, () =>
        {
            stage.Key("k", "KeyK");
            var (list, map, window) = (stage.Q("#map-caravan-panel").GetBoundingClientRect(), stage.Q("#map-viewport").GetBoundingClientRect(), stage.Q(".map-dialog").GetBoundingClientRect());
            Assert.True(window.ContainsRect(list));
            Assert.Equal(!whole, map.ContainsRect(list));
            Assert.Equal(whole ? (36, height - 36) : (map.Top + 30, map.Bottom - 30), (list.Top, list.Bottom));
            // Several cities have room, even in the smallest window.
            var row = stage.Q("#map-caravan-list").ElementChildren.First().GetBoundingClientRect().Height;
            Assert.InRange(stage.Q("#map-caravan-list").GetBoundingClientRect().Height, (whole ? 4.5 : 2.5) * row, 1000);
            // The line under it stays inside it, below the cities.
            var says = stage.Q("#map-caravan-status").GetBoundingClientRect();
            Assert.True(list.ContainsRect(says) && says.Top >= stage.Q("#map-caravan-list").GetBoundingClientRect().Bottom);
        });
    }

    /// <summary>
    /// What a list over the buttons covers can't be pressed: not by a click, not by its key, not by Enter after Tab, which goes round in the list. A button that
    /// shows still works. Escape closes the list first, then the map.
    /// </summary>
    [Fact]
    public void ACoveredButtonIsntPressed()
    {
        var stage = Castle("greenwatch", "crownspire");
        stage.At("alder-vale", "alderkeep", more: w => w with { Caravans = ["alderkeep", "greenwatch", "crownspire"], Destination = Millhaven, Route = [Millhaven] });
        In(stage, 820, 600, () =>
        {
            stage.Key("k", "KeyK");
            var panel = stage.Q("#map-caravan-panel");
            string Focus() => stage.H.Document.FocusedElement is { } f ? f.IsDescendantOf(panel) ? f.GetAttribute("data-caravan-go") ?? f.Id : "outside" : "nothing";
            stage.Camera.Asked.Clear();
            foreach (var covered in new[] { stage.Q("#map-cancel"), stage.Q("#map-pause"), stage.Q("#map-destinations").ElementChildren.ElementAt(1) })
            {
                Assert.False(covered.IsDisabled);
                stage.H.Click(covered);
                Assert.False(panel.Hidden);
            }
            foreach (var (key, code) in new[] { ("x", "KeyX"), (" ", "Space"), ("2", "Digit2") })
                stage.Key(key, code);
            Assert.Empty(stage.Clock.Asked);
            Assert.False(panel.Hidden);

            stage.Q("#map-caravan-close").Focus();
            string[] round = ["greenwatch", "crownspire", "map-caravan-close", "greenwatch"];
            foreach (var next in round)
            {
                // Only the way back from the last to the first is the window's own.
                Assert.Equal(next == "map-caravan-close", stage.Key("Tab", "Tab"));
                Assert.Equal(next, Focus());
            }
            foreach (var before in round.Reverse().Skip(1))
            {
                stage.Key("Tab", "Tab", KeyModifiers.Shift);
                Assert.Equal(before, Focus());
            }

            // What shows works, by a click and by its key, and Tab goes back into the list from it.
            stage.Camera.Asked.Clear();
            stage.Press("map-zoom-in").Key("0", "Digit0");
            Assert.Equal(["in", "whole"], stage.Camera.Asked);
            Assert.Equal("outside", Focus());
            stage.Key("Tab", "Tab");
            Assert.Equal("map-caravan-close", Focus());
            stage.Press("map-zoom-in").Key("Tab", "Tab", KeyModifiers.Shift);
            Assert.Equal("crownspire", Focus());
            foreach (var with in new[] { KeyModifiers.Control, KeyModifiers.Alt, KeyModifiers.Super })
                Assert.False(stage.Key("Tab", "Tab", with));

            stage.Key("Escape", "Escape");
            Assert.True(stage.Map.IsOpen && panel.Hidden);
            Assert.Equal("map-caravan", stage.H.Document.FocusedElement!.Id);
            stage.Key("x", "KeyX");
            Assert.Equal(["clear"], stage.Clock.Asked);
            stage.Key("k", "KeyK");
            stage.Press("map-caravan-close");
            Assert.True(stage.Map.IsOpen && panel.Hidden);
            stage.Key("Escape", "Escape");
            Assert.False(stage.Map.IsOpen);
        });
    }

    /// <summary>Wherever Tab leads in the map's window, both ways round, is to be seen: a city far down a long list too. Neither the map nor the window round it is ever pushed aside for it, not by a mark at the view's edge either.</summary>
    [Theory]
    [InlineData(820, 600, true)]
    [InlineData(820, 600, false)]
    [InlineData(1440, 960, true)]
    [InlineData(1440, 960, false)]
    public void TheFocusIsAlwaysSeen(int width, int height, bool list)
    {
        var stage = Castle(Cities);
        In(stage, width, height, () =>
        {
            if (list)
                stage.Key("k", "KeyK");
            var (rows, map, marks, window) = (stage.Q("#map-caravan-list"), stage.Q("#map-viewport"), stage.Q(".map-marks"), stage.Q(".map-dialog"));
            var covers = list && height <= 820;
            // A mark whose middle is just inside the map's lower right corner: there a box that can scroll would go for the rest of it.
            var edge = map.Descendants().First(e => e.HasAttribute("data-map-place") && e.GetAttribute("tabindex") == "0");
            var (middle, view) = (edge.GetBoundingClientRect().Center, map.GetBoundingClientRect());
            stage.Camera.Pan(middle.X - view.Right + 3, middle.Y - view.Bottom + 3);
            stage.H.Frame();
            foreach (var back in new[] { KeyModifiers.None, KeyModifiers.Shift })
            {
                var reached = new HashSet<UiElement>();
                for (var i = 0; i < 60; i++)
                {
                    stage.Key("Tab", "Tab", back);
                    stage.H.Frame();
                    var focused = stage.H.Document.FocusedElement!;
                    reached.Add(focused);
                    var (at, around) = (focused.GetBoundingClientRect(), focused.IsDescendantOf(rows) ? rows : window);
                    // (A box scrolls by whole pixels; a mark is there as long as its middle is.)
                    Assert.True(focused.IsDescendantOf(marks) ? view.Contains(at.Center) : around.GetBoundingClientRect().Inflate(.5f).ContainsRect(at), $"{focused.Id} {focused.TextContent.Trim()}: {at} in {around.GetBoundingClientRect()}");
                    Assert.All(map.Ancestors().Prepend(map).Prepend(marks), box => Assert.Equal((0, 0), (box.ScrollLeft, box.ScrollTop)));
                }
                Assert.Equal(list ? Cities.Length : 0, reached.Count(e => e.IsDescendantOf(rows)));
                Assert.Equal(!covers, reached.Any(e => e.Id == "map-pause" || e.Id == "map-fit"));
                Assert.Equal(!covers, reached.Contains(edge));
            }
        });
    }

    /// <summary>In a higher window the list is only over the map, and all is as in the old game: Tab goes on into the window, the keys work. Made lower, it takes the focus.</summary>
    [Fact]
    public void OverTheMapTheListKeepsNothing()
    {
        var stage = Castle("greenwatch");
        stage.Press("map-caravan");
        stage.Q("[data-caravan-go=\"greenwatch\"]").Focus();
        stage.Key("Tab", "Tab");
        Assert.False(stage.H.Document.FocusedElement!.IsDescendantOf(stage.Q("#map-caravan-panel")));
        var button = stage.Q("#map-destinations").ElementChildren.First();
        button.Focus();
        In(stage, 1440, 900, () => Assert.Equal(button, stage.H.Document.FocusedElement));
        In(stage, 1440, 700, () =>
        {
            Assert.Equal("map-caravan-close", stage.H.Document.FocusedElement!.Id);
            // Once in the list it stays where it is there.
            stage.Key("Tab", "Tab");
            stage.H.Document.SetViewport(1440, 680);
            stage.H.Frame();
            Assert.Equal("greenwatch", stage.H.Document.FocusedElement!.GetAttribute("data-caravan-go"));
        });
        stage.Key("2", "Digit2");
        Assert.Equal(["set out 1554 315"], stage.Clock.Asked);
        // Another window over the map keeps the focus, whatever happens to the size.
        stage.Clock.Stop();
        stage.At("alder-vale", "alderkeep", more: w => w with { Caravans = ["alderkeep", "greenwatch"] });
        stage.Key("k", "KeyK");
        var over = stage.H.Layer("over");
        stage.H.Ui.Windows.Open(over);
        var one = stage.Q("#over .one");
        one.Focus();
        In(stage, 1440, 700, () =>
        {
            Assert.Equal(one, stage.H.Document.FocusedElement);
            stage.Key("Tab", "Tab");
            Assert.True(stage.H.Document.FocusedElement!.IsDescendantOf(over));
        });
        stage.H.Ui.Windows.Close(over);
        stage.Key("Escape", "Escape");
        // Without the list a low window takes no focus.
        button = stage.Q("#map-follow");
        button.Focus();
        In(stage, 820, 600, () =>
        {
            Assert.Equal(button, stage.H.Document.FocusedElement);
            Assert.DoesNotContain(GameTesting.CaptureLog(() => stage.Key("Tab", "Tab")), line => line.StartsWith("Error", StringComparison.Ordinal));
            Assert.Equal("map-zoom-in", stage.H.Document.FocusedElement!.Id);
        });
    }

    // ---------- A trip ----------

    /// <summary>While a trip's picture is shown only skipping it and closing the map work (GM4-28), and the clock runs on with it.</summary>
    [Fact]
    public void ATripCanOnlyBeSkipped()
    {
        var stage = Fresh();
        stage.At("sunward-coast", "seabridge", minute: 600, more: w => w with { Carriage = new() }).Open();
        Assert.Equal("Sail to Emberhaven · 12.6 hours · Shortcut: V", stage.Q("#map-boat").GetAttribute("title"));
        stage.Camera.Asked.Clear();
        stage.Press("map-boat");
        Assert.NotNull(stage.Clock.Trip);
        Assert.Equal(["frame 2 700"], stage.Camera.Asked);
        stage.Camera.Asked.Clear();
        stage.Clock.Pass(2.5);
        Assert.Equal("16:18", stage.Says("map-clock"));
        Assert.Equal(0.5, stage.View.Sight!.Value.Shown);
        var works = stage.Q("#map-modal").Descendants().Where(e => e.Tag == "button" && !e.IsDisabled && e.GetClientRects().Count > 0).Select(b => b.GetAttribute("aria-label")).ToList();
        Assert.Equal(["Close regional map", "Close regional map"], works);
        // They are still there, so nothing jumps.
        Assert.False(stage.Q("#map-boat").Hidden || stage.Q("#map-carriage").Hidden);
        foreach (var (key, code) in new[] { ("v", "KeyV"), ("0", "Digit0"), ("ArrowUp", "ArrowUp"), (" ", "Space"), ("1", "Digit1") })
            stage.Key(key, code);
        stage.H.Click(stage.Q("#map-zoom-in"));
        Assert.Empty(stage.Camera.Asked);
        Assert.Equal("sunward-coast", stage.Now.Region);
        // Escape skips it and the map stays open.
        stage.Key("Escape", "Escape");
        Assert.True(stage.Map.IsOpen);
        Assert.Equal(("cinder-isle", "Emberhaven · Town", "CINDER ISLE"), (stage.Now.Region, stage.Says("map-location"), stage.Says("map-region-eyebrow").Split(" · ")[0]));
        Assert.Equal(["board Boat emberhaven", "stop"], stage.Clock.Asked);
        Assert.Equal(["settle"], stage.Camera.Asked);
    }

    /// <summary>A click anywhere in the window skips a trip, but not the one that began it, nor one in the same moment.</summary>
    [Fact]
    public void AClickSkipsATrip()
    {
        var stage = Fresh();
        stage.At("sunward-coast", "seabridge").Open().Press("map-boat");
        stage.Clock.Pass(0.1);
        stage.Press("map-status");
        Assert.NotNull(stage.Clock.Trip);
        stage.Clock.Pass(0.05);
        stage.Press("map-status");
        Assert.Null(stage.Clock.Trip);
        Assert.Equal("cinder-isle", stage.Now.Region);
    }

    /// <summary>Escape: first the trip, then the list, then the map.</summary>
    [Fact]
    public void EscapeEndsOneThingAtATime()
    {
        var stage = Castle("greenwatch");
        stage.Press("map-caravan");
        stage.Key("Escape", "Escape");
        Assert.True(stage.Map.IsOpen && stage.Q("#map-caravan-panel").Hidden);
        Assert.Equal("map-caravan", stage.H.Document.FocusedElement!.Id);
        stage.Key("Escape", "Escape");
        Assert.False(stage.Map.IsOpen);
    }

    // ---------- Only what is different is written ----------

    /// <summary>
    /// The game saves every few seconds while the map is open, and many times a second something may be different. A save that changes nothing the map shows writes
    /// nothing in it; an open list keeps its rows, its scrolling and its focus; a minute more writes the clock and nothing else.
    /// </summary>
    [Fact]
    public void OnlyWhatIsDifferentIsWritten()
    {
        var stage = Castle(Cities);
        // Nine rows need more than this.
        stage.Q("#map-caravan-panel").SetAttribute("style", "height: 200px; bottom: auto");
        stage.Press("map-caravan");
        var list = stage.Q("#map-caravan-list");
        var rows = list.ElementChildren.ToList();
        var focused = rows[7].Descendants().First(e => e.Tag == "button");
        focused.Focus();
        list.ScrollTop = 120;
        stage.H.Frame();
        var (scrolled, writes, told) = (list.ScrollTop, stage.Map.Writes, stage.View.Told.Count);
        Assert.InRange(scrolled, 60, 400);

        for (var i = 1; i <= 50; i++)
        {
            // Nothing at all, and what passing hours give the hero.
            stage.S.Session.Change(save => save with { Hero = save.Hero with { Hp = save.Hero.Hp + i % 2 } });
            stage.H.Frame();
        }
        Assert.Equal((writes, told), (stage.Map.Writes, stage.View.Told.Count));

        for (var minute = 481; minute <= 490; minute++)
            stage.S.Session.Change(save => save with { World = save.World! with { Minute = minute } });
        stage.H.Frame();
        Assert.Equal("08:10", stage.Says("map-clock"));
        Assert.Equal((writes + 10, told + 10), (stage.Map.Writes, stage.View.Told.Count));

        Assert.Equal(rows, list.ElementChildren);
        Assert.Equal((scrolled, focused), (list.ScrollTop, stage.H.Document.FocusedElement!));
        Assert.True(rows[7].HasClass("is-previewed"));
        stage.Q("#map-caravan-panel").RemoveAttribute("style");
    }

    /// <summary>A closed map isn't written at all.</summary>
    [Fact]
    public void AClosedMapIsLeftAlone()
    {
        var stage = Castle("greenwatch");
        stage.Key("m", "KeyM");
        var writes = stage.Map.Writes;
        stage.At("verdant-reach", "greenwatch", minute: 900);
        Assert.Equal(writes, stage.Map.Writes);
        stage.Open();
        Assert.Equal(("Greenwatch · Castle city", "15:00"), (stage.Says("map-location"), stage.Says("map-clock")));
    }

    // ---------- A journey ----------

    /// <summary>On a journey the lines go with the hero, over a region's border too; the focus on a destination of the region left goes to the map.</summary>
    [Fact]
    public void TheWindowGoesWithTheHero()
    {
        var stage = Fresh();
        stage.At("alder-vale", x: 90, y: 560).Open();
        var here = stage.Says("map-location");
        stage.Clock.SetOut(stage.World.Region("verdant-reach").ToContinent(stage.World.Place("greenwatch")!.At));
        var first = stage.Q("#map-destinations").ElementChildren.First();
        first.Focus();
        var km = double.MaxValue;
        for (var i = 0; stage.Clock.Travelling && i < 4000; i++)
        {
            stage.Clock.Pass(0.2);
            if (!stage.Clock.Travelling)
                break;
            var left = double.Parse(stage.Says("map-instructions").Split(" · ")[2].Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(left <= km);
            km = left;
        }
        Assert.NotEqual(here, stage.Says("map-location"));
        Assert.Equal(("Greenwatch · Castle city", "THE VERDANT REACH · LEVEL 5–20", "Beneath the elder boughs"), (stage.Says("map-location"), stage.Says("map-region-eyebrow"), stage.Says("map-title")));
        Assert.Equal("map-viewport", stage.H.Document.FocusedElement!.Id);
        Assert.Equal("Greenwatch", stage.Q("#map-destinations").ElementChildren.First().TextContent);
        Assert.True(stage.Q("#map-pause").IsDisabled);
    }

    /// <summary>A road out is offered to who is let in where it leads: the Bloodstone Coast's only settlement is the Vampires'. Each opening looks again.</summary>
    [Fact]
    public void TheRoadsGoWhereTheHeroIsLetIn()
    {
        var stage = Fresh();
        string[] Offered() => [.. stage.Q("#map-destinations").ElementChildren.Select(b => b.GetAttribute("title")!.Split(" · ")[0])];
        const string Coast = "Along the road into Bloodstone Coast to Nocturne Keep";
        stage.At("crimson-divide", x: 800, y: 500).Open();
        var others = Offered();
        Assert.DoesNotContain(Coast, others);
        stage.Key("m", "KeyM");
        stage.Clock.Classes = new HashSet<string> { "vampire" };
        stage.Open();
        Assert.Equal([.. others, Coast], Offered().OrderBy(o => o == Coast));
    }

    /// <summary>The date from the second year on, the light's word, and the weather unless the sky is clear (GM4-29, GM4-63).</summary>
    [Fact]
    public void TheHeaderNamesTheDateTheLightAndTheWeather()
    {
        var stage = Fresh();
        stage.Map.Weather = (world, minute) => world.Region == "stormwake-hills" ? $"Rain at {minute}" : null;
        stage.At("alder-vale", "alderkeep", minute: 11 * 1440 + 18.5 * 60).Open();
        Assert.Equal(("Spring 12", "18:30", "Dusk"), (stage.Says("map-day"), stage.Says("map-clock"), stage.Says("map-light-label")));
        stage.At("alder-vale", "alderkeep", minute: (120 + 41) * 1440 - 1);
        Assert.Equal(("Summer 11, Year 2", "23:59", "Night"), (stage.Says("map-day"), stage.Says("map-clock"), stage.Says("map-light-label")));
        stage.At("alder-vale", "alderkeep", minute: (120 + 41) * 1440 + 480);
        Assert.Equal(("Summer 12, Year 2", "08:00", "Daylight"), (stage.Says("map-day"), stage.Says("map-clock"), stage.Says("map-light-label")));
        stage.At("alder-vale", "alderkeep", minute: 120 * 1440 - 1);
        Assert.Equal("Winter 30", stage.Says("map-day"));
        stage.At("stormwake-hills", "stormhold", minute: 120);
        Assert.Equal("Night · Rain at 120", stage.Says("map-light-label"));
    }

    /// <summary>The carriage's switch shows that it is on, in the colours of the pressed "Follow" on a ground of its own (GM4-101); in the old map it looked the same.</summary>
    [Theory]
    [InlineData(GameTheme.Dark)]
    [InlineData(GameTheme.Light)]
    public void TheCarriagesSwitchShowsThatItIsOn(GameTheme theme)
    {
        var stage = Fresh();
        stage.H.Settings.Theme = theme;
        stage.At("alder-vale", "millhaven", more: w => w with { Carriage = new() }).Open();
        (object Border, object Ink, object Ground) Look(string id)
        {
            stage.H.Wait(0.3);
            var style = stage.Q("#" + id).Style!;
            return (style.BorderTopColor, style.Color, (style.BackgroundColor, style.Backgrounds.Length));
        }
        var (off, zoom, follow) = (Look("map-carriage"), Look("map-fit"), Look("map-follow"));
        Assert.Equal(zoom, off);
        Assert.Equal("false", stage.Q("#map-carriage").GetAttribute("aria-pressed"));
        stage.Key("n", "KeyN");
        Assert.Equal("true", stage.Q("#map-carriage").GetAttribute("aria-pressed"));
        var on = Look("map-carriage");
        Assert.Equal((follow.Border, follow.Ink), (on.Border, on.Ink));
        Assert.NotEqual(off.Border, on.Border);
        Assert.NotEqual(off.Ink, on.Ink);
        Assert.NotEqual(off.Ground, on.Ground);
        stage.Key("n", "KeyN");
        Assert.Equal(off, Look("map-carriage"));
        // On ground it can't drive on it can be left, not taken.
        stage.At("gloamfen-marsh", x: 800, y: 600, more: w => w with { Carriage = new() { On = true } });
        Assert.False(stage.Q("#map-carriage").IsDisabled);
        stage.Key("n", "KeyN");
        Assert.True(stage.Q("#map-carriage").IsDisabled);
        stage.H.Settings.Theme = GameTheme.Dark;
    }

    /// <summary>The scale bar and the camera's buttons follow the camera.</summary>
    [Fact]
    public void TheCamerasButtonsAndBarFollowIt()
    {
        var stage = Fresh();
        stage.Open();
        Assert.Equal(("5 km", "--bar: 79px"), (stage.Q("#map-scale-bar").TextContent, stage.Q("#map-scale-bar").GetAttribute("style")));
        stage.Camera.WholeMap();
        Assert.Equal(("200 km", "--bar: 87px"), (stage.Q("#map-scale-bar").TextContent, stage.Q("#map-scale-bar").GetAttribute("style")));
        Assert.True(stage.Q("#map-zoom-out").IsDisabled && !stage.Q("#map-zoom-in").IsDisabled);
        stage.Press("map-fit");
        Assert.Equal(("whole", "false"), (stage.Camera.Asked[^1], stage.Q("#map-follow").GetAttribute("aria-pressed")));
        stage.Press("map-follow").Press("map-zoom-in");
        Assert.Equal(["follow", "in"], stage.Camera.Asked[^2..]);
        Assert.Equal("true", stage.Q("#map-follow").GetAttribute("aria-pressed"));
    }

    /// <summary>
    /// The frame lies round the view, 18 px wide with 31 px corners (GM4-40), and what is over the land inside it: the compass with its N at the needle's tip,
    /// the scale bar, the caravan's list with its light × (GM4-61). The comparison with Chromium lets differences this small through.
    /// </summary>
    [Fact]
    public void TheFrameLiesRoundTheView()
    {
        var stage = Castle(Cities);
        stage.Key("k", "KeyK");
        RectF Box(string selector) => stage.Q(selector).GetBoundingClientRect();
        var view = Box("#map-viewport");
        var frame = stage.Q(".map-frame").ElementChildren.Select(e => e.GetBoundingClientRect()).ToList();
        Assert.Equal(
            [
                new(view.X, view.Y, view.Width, 18), new(view.X, view.Bottom - 18, view.Width, 18), new(view.X, view.Y, 18, view.Height), new(view.Right - 18, view.Y, 18, view.Height),
                new(view.X, view.Y, 31, 31), new(view.Right - 31, view.Y, 31, 31), new(view.X, view.Bottom - 31, 31, 31), new(view.Right - 31, view.Bottom - 31, 31, 31),
            ], frame);
        var inside = view.Inflate(-18);
        foreach (var over in new[] { ".map-compass", "#map-scale-bar", "#map-caravan-panel" })
            Assert.True(inside.ContainsRect(Box(over)), over);
        var (n, rose) = (Box(".map-compass span"), Box(".map-compass svg"));
        // The needle's tip is 23 of the drawing's 140 units from its top.
        Assert.Equal(rose.Center.X, n.Center.X, 0.1);
        Assert.Equal(rose.Top + rose.Height * 23 / 140, n.Bottom, 0.6);
        Assert.Equal(stage.Q(".map-compass span").Style!.Color, stage.Q("#map-caravan-close").Style!.Color);
    }

    /// <summary>In a battle nothing can be done here (GM5 gives <see cref="IMapTravel.Stands"/>).</summary>
    [Fact]
    public void InABattleNothingIsOffered()
    {
        var stage = Castle("greenwatch");
        stage.Clock.Stands = true;
        stage.S.Session.Change(save => save);
        Assert.Equal("Travel and resting are paused until combat ends.", stage.Says("map-instructions"));
        Assert.True(stage.Q("#map-caravan").Hidden && stage.Q("#map-speed-double").IsDisabled && stage.Q("#map-destinations").ElementChildren.All(b => b.IsDisabled));
        Assert.False(stage.Q("#map-zoom-in").IsDisabled);
    }
}
