using Statventure.Game.Data.World;
using Statventure.Game.Settings;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The map's fixtures (GM4 step B8; Docs/Game/World.md, "States to draw and check"): the window over Ser Alrik's sheet in each state, in both themes. A fixture's
/// <c>surface</c> is masked whole, and nearly everything over the map lies on it; so here the land is a plain box of its one colour in the surface's place,
/// and frame, compass, scale bar and list are compared too. Two fixtures keep the true surface.
/// </summary>
sealed class MapScreenFixtures : IGameScreenFixtures
{
    const int Width = 1440, Height = 960;

    static readonly string[] Cities = ["crownspire", "greenwatch", "westport", "stormhold", "mirewatch", "canopyhold", "lakespire", "miragehold", "ravenwatch"];

    /// <summary>The states: a name, what puts the window into it, and its size.</summary>
    public static IReadOnlyList<(string Name, Action<MapStage> Setup, int Width, int Height)> Scenes { get; } =
    [
        ("town", s => s.Open(), Width, Height),
        ("travelling", s => Journey(s, 18.4 * 60).GoOn(), Width, Height),
        ("paused", s => Journey(s, 5.5 * 60), Width, Height),
        ("caravans", s => Castle(s, Cities).Key("k", "KeyK"), Width, Height),
        ("caravans-none", s => Castle(s, "nocturne-keep").Key("k", "KeyK"), Width, Height),
        ("caravans-poor", s => Castle(s.Hero(h => h with { Purse = new() { Gold = 4, Silver = 60 } }), Cities).Key("k", "KeyK"), Width, Height),
        ("port", s => s.At("sunward-coast", "seabridge", minute: (120 + 30 + 11) * 1440 + 22.25 * 60).Open(), Width, Height),
        ("trip", s =>
        {
            s.At("sunward-coast", "seabridge", minute: 600, more: w => w with { Carriage = new() }).Open().Key("v", "KeyV");
            s.Clock.Tell(Screens.Map.MapTexts.Sailing("Seabridge", s.Clock.Trip!));
            s.Clock.Pass(2);
        }, Width, Height),
        ("carriage-on", s => s.At("alder-vale", x: 940, y: 540, more: w => w with { Carriage = new() { On = true } }).Open(), Width, Height),
        ("carriage-off", s => s.At("alder-vale", "millhaven", more: w => w with { Carriage = new() }).Open(), Width, Height),
        ("carriage-refused", s => s.At("gloamfen-marsh", x: 800, y: 600, more: w => w with { Carriage = new() }).Open(), Width, Height),
        ("fallen", s => s.Hero(h => h with { Hp = 0 }).At("alder-vale", "alderkeep", more: w => w with { Caravans = ["alderkeep", "greenwatch"] }).Open(), Width, Height),
        ("keep", s => s.At("bloodstone-coast", "nocturne-keep", minute: 60).Open(), Width, Height),
        ("small", s => s.At("stoneveil-foothills", "southwatch", more: w => w with { Carriage = new(), Caravans = ["alderkeep"] }).Open(), 820, 600),
        ("small-caravans", s => Castle(s, Cities).Key("k", "KeyK"), 820, 600),
        ("narrow", s => Journey(s, 600).GoOn(), 640, Height),
        ("narrow-caravans", s => Castle(s, "greenwatch").Key("k", "KeyK"), 640, Height),
        // The names and marks at other zooms (GM4 step C2): the nearest, a mark in focus, between, and the whole continent with and without a city in focus.
        ("near", s => Zoomed(s, c => { for (var i = 0; i < 9; i++) c.ZoomIn(); }), Width, Height),
        ("focus", s => Focused(Zoomed(s, _ => { }), "alderkeep"), Width, Height),
        ("far", s => Zoomed(s, c => { c.WholeMap(); c.ZoomIn(); c.ZoomIn(); }), Width, Height),
        ("whole", s => Zoomed(s, c => c.WholeMap()), Width, Height),
        ("whole-focus", s => Focused(Zoomed(s, c => c.WholeMap()), "nocturne-keep"), Width, Height),
        ("whole-small", s => Zoomed(s, c => c.WholeMap()), 820, 600),
        ("no-emblem", s =>
        {
            s.Open();
            var alderkeep = s.World.Region("alder-vale").ToContinent(s.World.Place("alderkeep")!.At);
            new Screens.Map.MapOverlay(s.Q("#map-marks"), s.H.Document).Show(s.World, ["alder-vale"], s.Camera.Look, new(alderkeep, null, false, null, false));
        }, Width, Height),
    ];

    // On the way to Millhaven, every region entered, at another zoom.
    static MapStage Zoomed(MapStage stage, Action<TestCamera> zoom)
    {
        var to = stage.World.Region("alder-vale").ToContinent(stage.World.Place("millhaven")!.At);
        stage.At("alder-vale", x: 300, y: 540, more: w => w with
        {
            Destination = to, Route = stage.Clock.Routes.Plan(w.Standing(), to)!.Points, Entered = [.. stage.World.Regions.Select(r => r.Id)],
        }).Open();
        stage.Camera.Settle();
        zoom(stage.Camera);
        stage.H.Frame();
        return stage;
    }

    static void Focused(MapStage stage, string place)
    {
        stage.Key("Tab", "Tab");
        stage.Q($"[data-map-place={place}]").Focus();
        stage.H.Frame();
    }

    static MapStage Castle(MapStage stage, params string[] others) =>
        stage.At("alder-vale", "alderkeep", more: w => w with { Caravans = ["alderkeep", .. others] }).Open();

    // On the road in the west of the Alder Vale, on the way to Millhaven, under a light rain.
    static ClockTravel Journey(MapStage stage, double minute)
    {
        stage.Map.Weather = (_, _) => "Light Rain";
        var to = stage.World.Region("alder-vale").ToContinent(stage.World.Place("millhaven")!.At);
        stage.At("alder-vale", x: 300, y: 540, minute: minute, more: w => w with { Destination = to, Route = stage.Clock.Routes.Plan(w.Standing(), to)!.Points }).Open();
        stage.Clock.Tell(Screens.Map.MapTexts.RouteSet);
        return stage.Clock;
    }

    public IEnumerable<GameScreenFixture> Fixtures
    {
        get
        {
            foreach (var theme in new[] { GameTheme.Dark, GameTheme.Light })
            {
                var end = theme.ToString().ToLowerInvariant();
                foreach (var (name, setup, width, height) in Scenes)
                    yield return new($"map-{name}-{end}", width, height, theme, h => Flat(h, setup), [SheetScreenFixtures.SealMask], World: true);
                // As the game has it until its clock and its camera run.
                yield return new($"map-as-it-is-{end}", Width, Height, theme, h => new MapStage(h, still: true).Open(), [SheetScreenFixtures.SealMask], World: true);
            }
        }
    }

    static void Flat(GameUiHarness harness, Action<MapStage> setup)
    {
        var stage = new MapStage(harness);
        setup(stage);
        harness.Move(new(-5, -5));
        var land = harness.Q("#map-land");
        var box = Markup.Element("<div id=\"map-land\"></div>");
        land.Parent!.InsertBefore(box, land);
        land.Remove();
        harness.Frame();
    }
}
