using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Map;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>The stage of these tests, and a second window whose marks they draw themselves: another continent, a view of any size.</summary>
public sealed class MapOverlayStages : IDisposable
{
    internal MapStage Stage { get; } = new();
    readonly Lazy<MapStage> _bare = new(() => new MapStage().Open());
    internal MapStage Bare => _bare.Value;

    public void Dispose()
    {
        Stage.Dispose();
        if (_bare.IsValueCreated)
            _bare.Value.Dispose();
    }
}

/// <summary>
/// The names and marks over the land (GM4 step C2; Docs/Game/World.md, "How it works", "C2"): beside the old map's at every zoom (the oracle's
/// <c>map-camera</c>, part "marks"), where the names stand far out, and what holds of the marks while the clock runs.
/// </summary>
public partial class MapOverlayTests(MapOverlayStages made) : IClassFixture<MapOverlayStages>
{
    // All twenty regions, the three new ones with them (step C8).
    static Continent Everywhere => WorldDataTests.Continent;

    MapStage Open(string region = "alder-vale", string? place = "alderkeep", Func<WorldState, WorldState>? more = null)
    {
        var stage = made.Stage.Fresh().At(region, place, 420, 490, more: more).Open();
        stage.Camera.Settle();
        stage.H.Frame();
        return stage;
    }

    static WorldState All(MapStage stage, WorldState world) => world with { Entered = [.. stage.World.Regions.Select(r => r.Id)] };

    // Marks of its own for a test, on a page where another's were.
    static MapOverlay Overlay(MapStage stage)
    {
        var layer = stage.Q("#map-marks");
        layer.RemoveClass("is-far");
        layer.RemoveClass("is-quiet");
        return new(layer, stage.H.Document);
    }

    static List<UiElement> Marks(MapStage stage, string selector) => [.. stage.H.Document.QuerySelectorAll(selector)];

    // Whether an element is drawn: neither it nor what it lies in is hidden, and its letters are to be seen.
    static bool Drawn(UiElement element) => element.GetClientRects().Count > 0 && element.Style!.Visibility == Statventure.UI.Style.Visibility.Visible;

    static double Letter(UiElement element) => element.Style!.FontSize / element.Document!.Zoom;

    // ---------- Beside the old map's ----------

    /// <summary>
    /// Which names there are, how large they and the marks are and where they stand, after every step of the zoom in four windows. On purpose otherwise: far out
    /// a castle city's name waits until it is pointed at (GM4-128) and is larger (GM4-61), and the hero's mark doesn't get as small (GM4-129).
    /// </summary>
    [Fact]
    public void AtEveryZoomTheNamesAndMarksAreTheOldOnes()
    {
        var stage = made.Bare;
        var world = ContinentOracleTests.World;
        var overlay = Overlay(stage);
        var steps = 0;
        foreach (var (input, output) in MapTextsTests.Cases("marks", "map-camera"))
        {
            var camera = new MapCamera(world.Regions);
            camera.Resize(input.GetProperty("view")[0].GetDouble(), input.GetProperty("view")[1].GetDouble());
            var hero = world.Region("alder-vale").ToContinent(new(420, 490));
            camera.Stand(hero);
            camera.Settle();
            List<string> entered = input.TryGetProperty("entered", out _) ? [.. world.Regions.Where(r => !r.Record.Uncharted).Select(r => r.Id)] : ["alder-vale"];
            var mouse = new MapInput(camera, _ => false);
            foreach (var (i, old) in output.EnumerateArray().Index())
            {
                if (i > 0)
                {
                    var step = input.GetProperty("do")[i - 1];
                    switch (step[0].GetString())
                    {
                        case "in": camera.ZoomIn(); break;
                        case "out": camera.ZoomOut(); break;
                        case "whole": camera.WholeMap(); break;
                        case "wheel": mouse.Wheel(step[1].GetDouble(), step[2].GetDouble(), false, step[4].GetDouble(), step[5].GetDouble()); break;
                        case "drag": camera.Pan(-step[1].GetDouble(), -step[2].GetDouble()); break;
                    }
                }
                var look = camera.Look;
                // Where the names change, a rounding decides.
                if (Math.Abs(look.Scale / look.Region - 0.9) < 1e-9)
                    continue;
                overlay.Show(world, entered, look, new(hero, null, false, "human", false));
                stage.H.Document.UpdateLayout();
                var said = $"{input.GetProperty("view")}, step {i}, scale {look.Scale / look.Region:0.###} of a region";
                var layer = stage.Q("#map-marks");
                var (far, quiet) = (layer.HasClass("is-far"), layer.HasClass("is-quiet"));

                // Which kinds there are. What is out of view isn't there at all, so a kind is looked for in the styles alone.
                var shown = old.GetProperty("shown");
                bool Is(string name) => shown.GetProperty(name).GetBoolean();
                Assert.True((Is("regions"), Is("towns"), Is("sites"), Is("kinds"), Is("land"), Is("rivers")) == (far, !far, !far && entered.Count > 1, !far, !far, !far), $"{said}: {shown}");
                Assert.True(Is("cities") && Is("hero"));
                foreach (var (selector, there) in new[] { (".map-region", far), (".map-lettering", !far), (".map-place.is-town", !far), (".map-place.is-site", !far), (".map-place.is-castle-city small", !far) })
                    Assert.True(there || Marks(stage, "#map-marks " + selector).TrueForAll(m => !Drawn(m)), $"{said}: {selector}");
                Assert.True(!quiet || far && look.Scale < 3.4 * look.Whole, said);

                // How large they are.
                var sizes = old.GetProperty("sizes");
                double Old(string name) => sizes.GetProperty(name).GetDouble();
                var pin = double.Parse(Pin().Match(stage.Q("#map-marks").GetAttribute("style")!).Groups[1].Value, CultureInfo.InvariantCulture);
                Assert.All(new[] { Old("place"), Old("land"), Old("region"), Old("hero") }, size => Assert.True(Math.Abs(size - pin) < 2e-4, $"{said}: {size}, here {pin}"));
                Assert.Equal(51.2 * Math.Max(0.6, pin), stage.Q(".map-hero").OffsetWidth, 0.51);
                Assert.Equal(!far, Drawn(stage.Q(".map-hero b")));

                // Where they are: on the nearest device px, and the old camera is only known to a hundredth of a unit.
                var box = layer.GetBoundingClientRect();
                foreach (var at in old.GetProperty("at").EnumerateObject())
                {
                    var (x, y) = (at.Value[0].GetDouble(), at.Value[1].GetDouble());
                    var mark = at.Name == "hero" ? stage.Q(".map-hero") : Marks(stage, ".map-lettering").Find(m => m.TextContent == at.Name) ?? stage.Q($"[data-map-place={at.Name}]");
                    if (!Drawn(mark))
                    {
                        Assert.True(at.Name != "hero" && (far || x < 0 || y < 0 || x > look.Width || y > look.Height), $"{said}: {at.Name} isn't there");
                        continue;
                    }
                    var here = mark.GetBoundingClientRect();
                    var middle = new Vector2(here.X + here.Width / 2 - box.X, here.Y - box.Y + (mark.HasClass("map-lettering") ? 0.762f * (float)Letter(mark) : here.Height / 2));
                    Assert.True(Math.Abs(middle.X - x) < 1.05 && Math.Abs(middle.Y - y) < 1.05, $"{said}: {at.Name} at {middle}, once {x} {y}");
                }
                steps++;
            }
        }
        Assert.True(steps > 130, $"{steps} steps");
    }

    [GeneratedRegex(@"--pin: ([\d.]+)")]
    private static partial Regex Pin();

    // ---------- Far out ----------

    /// <summary>A name's letters as they are seen: a little lower than its lines.</summary>
    static MapBox Letters(UiElement name)
    {
        var lines = (name.HasClass("map-region") ? name.ElementChildren : [name]).Select(e => e.GetBoundingClientRect()).ToList();
        var above = name.HasClass("map-region") ? 0.075 * Letter(name) : 0;
        return new(lines.Min(r => r.Left), lines.Min(r => r.Top) + above, lines.Max(r => r.Right), lines.Max(r => r.Bottom) - above);
    }

    sealed record Seen(bool Quiet, IReadOnlyList<(string Name, MapBox Box)> Regions, IReadOnlyList<(string Name, MapBox Box)> Cities, IReadOnlyList<MapBox> Models, IReadOnlyList<string> Missing);

    // The names of a continent at a zoom, whatever part of it the window shows.
    static Seen LookAt(MapStage stage, MapOverlay overlay, Continent world, MapLook look, params string[] entered)
    {
        look = look with { Width = 100000, Height = 100000 };
        var known = world.Regions.Where(r => entered.Length == 0 || entered.Contains(r.Id)).ToList();
        overlay.Show(world, [.. known.Select(r => r.Id)], look, new(null, null, false, null, false));
        stage.H.Document.UpdateLayout();
        var box = stage.Q("#map-marks").GetBoundingClientRect();
        var city = MapOverlay.ModelWidth(WorldNames.CastleCity, look, world.Record.Scale);
        var regions = Marks(stage, ".map-region");
        return new(stage.Q("#map-marks").HasClass("is-quiet"),
            [.. regions.Where(Drawn).Select(r => (r.TextContent, Letters(r)))],
            [.. Marks(stage, ".map-place.is-castle-city b").Where(Drawn).Select(c => (c.TextContent, Letters(c)))],
            [.. known.SelectMany(r => r.Record.Places.Where(p => p.Kind == WorldNames.CastleCity).Select(p => look.ToView(r.ToContinent(p.At)))).Select(p => new MapBox(p.X + box.X - city / 2, p.Y + box.Y - city / 2, p.X + box.X + city / 2, p.Y + box.Y + 0.44 * city))],
            [.. regions.Where(r => !Drawn(r)).Select(r => r.TextContent)]);
    }

    // Everything is put on whole px, so two boxes that touch can share one.
    static bool Over(MapBox a, MapBox b) => Math.Min(a.X1, b.X1) - Math.Max(a.X0, b.X0) > 1.05 && Math.Min(a.Y1, b.Y1) - Math.Max(a.Y0, b.Y0) > 1.05;

    /// <summary>
    /// The names of all twenty regions from the whole continent to the zoom where the land's own names take over, in windows of seven sizes: none lies on
    /// another; over the whole continent only the regions have one (GM4-128); from some step on, never before the first, every castle city has its own too, and
    /// at every nearer zoom as well. From a view 550 px high on, the size of the first window, no name lies on a city's model, and none is missing anywhere but in a
    /// view under 310 px, over the whole continent.
    /// </summary>
    [Theory]
    [InlineData(1390, 552.3, 1)]
    [InlineData(1398, 690.3, 1)]
    [InlineData(2200, 1300, 1)]
    [InlineData(1230, 392, 1)]
    [InlineData(1230, 360, 2)]
    [InlineData(1230, 312.3, 2)]
    [InlineData(950, 292.3, 2)]
    public void FarOutNoNameLiesOnAnother(double width, double height, int named)
    {
        var stage = made.Bare;
        var overlay = Overlay(stage);
        var world = Everywhere;
        var camera = new MapCamera(world.Regions);
        camera.Resize(width, height);
        camera.WholeMap();
        var charted = world.Regions.Count(r => !r.Record.Uncharted);
        Assert.Equal(20, charted);
        var looks = 0;
        for (var (part, look) = (0, camera.Look); look.Scale < 0.9 * look.Region; camera.ZoomAt(Math.Pow(1.5, 1 / 3.0), 0, 0), look = camera.Look, part++)
        {
            var seen = LookAt(stage, overlay, world, look);
            var said = $"{width} x {height}, {part} thirds of a step nearer than the whole continent";
            Assert.True(seen.Quiet == part < 3 * named, $"{said}: {(seen.Quiet ? "only the regions have" : "the cities have")} names");
            Assert.Equal(seen.Quiet ? 0 : 14, seen.Cities.Count);
            Assert.True(seen.Missing.Count == 0 || part < 3 && height < 310, $"{said}: {string.Join(", ", seen.Missing)} missing");
            Assert.True(seen.Regions.Count + seen.Missing.Count == charted, said);
            var names = seen.Regions.Concat(seen.Cities).ToList();
            foreach (var (i, a) in names.Index())
                Assert.All(names.Take(i), b => Assert.False(Over(a.Box, b.Box), $"{said}: {a.Name} lies on {b.Name}"));
            if (height > 550)
                Assert.All(names, a => Assert.All(seen.Models, model => Assert.False(Over(a.Box, model), $"{said}: {a.Name} lies on a city")));
            looks++;
        }
        Assert.True(looks > 15, $"{looks} looks");
    }

    /// <summary>With two regions entered, neighbours, there is room for their own names early on: the cities' wait until they lie neither on each other nor on the other city.</summary>
    [Theory]
    [InlineData("sunward-coast", "stoneveil-foothills")]
    [InlineData("alder-vale", "verdant-reach")]
    public void TwoNeighboursNamesWaitForRoom(string one, string other)
    {
        var overlay = Overlay(made.Bare);
        var camera = new MapCamera(Everywhere.Regions);
        camera.Resize(950, 292.3);
        camera.WholeMap();
        for (var step = 0; step < 4; step++, camera.ZoomIn())
        {
            var seen = LookAt(made.Bare, overlay, Everywhere, camera.Look, one, other);
            Assert.Equal((step < 2, step < 2 ? 0 : 2, 2), (seen.Quiet, seen.Cities.Count, seen.Regions.Count));
            Assert.All(seen.Cities, a => Assert.True(seen.Cities.All(b => a == b || !Over(a.Box, b.Box)) && !seen.Models.Any(m => Over(a.Box, m)), $"{a.Name}, step {step}"));
        }
    }

    /// <summary>
    /// Over the whole continent the seventeen regions' names stand where the user saw them (picture B of GM4-128, 2026-12-24), to the px, in the window and at
    /// the scale of that picture. One is another: Gloamfen Marsh stood in one line there, because Canopyhold's name, which is gone, took the second one's place.
    /// </summary>
    [Fact]
    public void TheRegionsNamesStandWhereTheUserSawThem()
    {
        using var h = new GameUiHarness(1440, 960, 1.65f, extra: MapStage.WorldPack);
        using var stage = new MapStage(h);
        stage.At("stormwake-hills", "stormhold", more: w => w with { Entered = [.. stage.World.Regions.Where(r => !new[] { "hollow-tors", "starpit-plain", "low-city" }.Contains(r.Id)).Select(r => r.Id)] }).Open();
        stage.Camera.WholeMap();
        h.Frame();
        (string Name, double X, double Y, bool Line)[] approved =
        [
            ("Alder Vale", -44.85, -59.39, false), ("Stoneveil Foothills", -91.52, -115.15, false), ("High Stoneveil", -71.52, -170.91, false), ("Stoneveil Summit", -71.52, -226.67, false),
            ("Verdant Reach", -153.33, -43.03, false), ("Sunward Coast", 56.36, -115.15, false), ("Cinder Isle", 200.61, -43.03, false), ("Stormwake Hills", -117.58, 30.91, false),
            ("Verdigris Jungle", -207.27, 84.85, false), ("Mirrormere Basin", -143.03, 64.85, false), ("Saffron Expanse", -109.7, 130.91, true), ("Deep Desert", -35.15, 83.03, false),
            ("Crimson Divide", -116.36, 172.73, false), ("Bloodstone Coast", -116.36, 214.55, false), ("Ancient Battlefield", -198.18, 226.67, false), ("Duskpine Forest", -198.18, 196.97, false),
            ("Gloamfen Marsh", -199.39, 30.91, false),
        ];
        var names = Marks(stage, ".map-region");
        Assert.Equal(17, names.Count);
        Assert.All(approved, a =>
        {
            var name = names.Single(n => n.TextContent == a.Name);
            var at = Regex.Match(name.GetAttribute("style")!, @"translate\((-?[\d.]+)px, (-?[\d.]+)px\)");
            double X(int i) => double.Parse(at.Groups[i].Value, CultureInfo.InvariantCulture);
            Assert.True(Drawn(name) && Math.Abs(X(1) - a.X) < 0.01 && Math.Abs(X(2) - a.Y) < 0.01 && name.HasClass("is-line") == a.Line, $"{a}: {name.GetAttribute("style")} {name.ClassName}");
        });
    }

    /// <summary>
    /// Over the whole continent a castle city's name shows while the city is pointed at or has the focus (GM4-128), readable (GM4-61): on no region's name and
    /// not under the frame. It doesn't take the pointer on the way to a neighbour.
    /// </summary>
    [Fact]
    public void FarOutACitysNameShowsWhenItIsPointedAt()
    {
        var stage = Open(more: w => All(made.Stage, w));
        stage.Camera.WholeMap();
        stage.H.Frame();
        var cities = Marks(stage, ".map-place.is-castle-city");
        Assert.Equal(14, cities.Count); // (the old world's eleven and step C8's three)
        Assert.All(cities, c => Assert.False(Drawn(c.Descendants().First(e => e.Tag == "b"))));
        var view = stage.Q("#map-viewport").GetBoundingClientRect();
        foreach (var city in cities)
        {
            var name = city.Descendants().First(e => e.Tag == "b");
            void IsThere(string how)
            {
                var box = name.GetBoundingClientRect();
                Assert.True(Drawn(name) && Letter(name) >= 11.5, $"{name.TextContent} {how}");
                Assert.True(box.Top > view.Top + 18 && box.Bottom < view.Bottom - 18, $"{name.TextContent} lies under the frame: {box}");
                Assert.All(Marks(stage, ".map-region"), r => Assert.False(Over(Letters(name), Letters(r)), $"{name.TextContent} lies on {r.TextContent}"));
                Assert.Single(cities, c => Drawn(c.Descendants().First(e => e.Tag == "b")));
            }
            // The hero stands in Alderkeep: their mark lies over the city's middle.
            if (city.GetAttribute("data-map-place") != "alderkeep")
            {
                stage.Q("#map-viewport").Focus();
                stage.H.Move(stage.H.Middle(city));
                IsThere("pointed at");
                var box = name.GetBoundingClientRect();
                stage.H.Move(new(box.X + box.Width / 2, box.Y + box.Height - 2));
                Assert.False(Drawn(name) && stage.H.Input.Hovered is { } on && on.IsDescendantOf(city), name.TextContent);
            }
            stage.H.Move(new(-5, -5));
            stage.Key("Tab", "Tab");
            city.Focus();
            stage.H.Frame();
            IsThere("in focus");
        }
        stage.Q("#map-viewport").Focus();
        stage.H.Frame();
        // One step of the button nearer they stand there by themselves.
        stage.Camera.ZoomIn();
        stage.H.Frame();
        Assert.All(cities, c => Assert.True(Drawn(c.Descendants().First(e => e.Tag == "b"))));
        Assert.Equal(20, Marks(stage, ".map-region").Count(Drawn));
    }

    /// <summary>Another window finds its own places, whatever was seen before it: the same ones as if it were the first.</summary>
    [Fact]
    public void AWindowOfAnotherSizeFindsItsOwnPlaces()
    {
        var stage = made.Bare;
        MapLook Whole(double width, double height)
        {
            var camera = new MapCamera(Everywhere.Regions);
            camera.Resize(width, height);
            camera.WholeMap();
            return camera.Look;
        }
        List<string?> Places(params MapLook[] looks)
        {
            var overlay = Overlay(stage);
            foreach (var look in looks)
                overlay.Show(Everywhere, [.. Everywhere.Regions.Select(r => r.Id)], look, new(null, null, false, null, false));
            return [.. Marks(stage, ".map-region, .map-place.is-castle-city").Select(m => m.GetAttribute("style") + m.ClassName)];
        }
        var (large, low) = (Whole(1398, 690.3), Whole(950, 292.3));
        Assert.Equal(Places(low), Places(large, low));
        Assert.NotEqual(Places(low), Places(large));
    }

    // ---------- At any zoom ----------

    /// <summary>
    /// Every settlement and site of the twenty regions is clicked in its middle, at every zoom from the farthest to the nearest: no name of another and no
    /// region's name lies over it for the pointer. The land's names never take it.
    /// </summary>
    [Fact]
    public void ANameNeverCoversAnothersClick()
    {
        var stage = made.Bare;
        var overlay = Overlay(stage);
        var world = Everywhere;
        var camera = new MapCamera(world.Regions);
        camera.Resize(1390, 552.3);
        camera.WholeMap();
        var asked = 0;
        for (var i = 0; i < 24; i++, camera.ZoomAt(Math.Pow(1.5, 0.5), 0, 0))
            foreach (var region in world.Regions)
            {
                var middle = region.ToContinent(new(region.Record.Width / 2, region.Record.Height / 2));
                var look = camera.Look with { X = middle.X, Y = middle.Y };
                overlay.Show(world, [.. world.Regions.Select(r => r.Id)], look, new(null, null, false, null, false));
                stage.H.Document.UpdateLayout();
                var box = stage.Q("#map-marks").GetBoundingClientRect();
                foreach (var (id, at) in region.Record.Places.Select(p => (p.Id, p.At)).Concat(region.Record.Sites.Select(s => (s.Id, s.At))))
                {
                    var (x, y) = look.ToView(region.ToContinent(at));
                    if (x < 2 || y < 2 || x > look.Width - 2 || y > look.Height - 2 || !Drawn(stage.Q($"[data-map-place={id}]")))
                        continue;
                    var hit = stage.H.Document.HitTest(new((float)(box.X + x), (float)(box.Y + y)))?.Element;
                    while (hit is not null && !hit.HasAttribute("data-map-place"))
                        hit = hit.Parent;
                    Assert.True(hit?.GetAttribute("data-map-place") == id, $"{id} at {look.Scale / look.Region:0.###} of a region: a click there is {hit?.GetAttribute("data-map-place") ?? "the land's"}");
                    asked++;
                }
                Assert.All(Marks(stage, ".map-region, .map-lettering, .map-flag"), m => Assert.Equal("None", m.Style?.PointerEvents.ToString()));
            }
        Assert.True(asked > 400, $"{asked} asked");
    }

    /// <summary>What is out of view isn't drawn, and only what has its middle in view is reached with Tab; Enter there sets out, as a click does (GM4-28).</summary>
    [Fact]
    public void OnlyWhatIsInViewIsThereAndIsReachedWithTab()
    {
        var stage = Open(more: w => All(made.Stage, w));
        var places = Marks(stage, "[data-map-place]");
        Assert.True(places.Count > 25);
        foreach (var (x, y) in new[] { (0.0, 0.0), (700, 0), (-500, 300), (0, -400) })
        {
            stage.Camera.Pan(x, y);
            stage.H.Frame();
            var look = stage.Camera.Look;
            var inside = 0;
            foreach (var place in places)
            {
                var at = look.ToView(stage.World.Regions.SelectMany(r => r.Record.Places.Select(p => (p.Id, At: r.ToContinent(p.At))).Concat(r.Record.Sites.Select(s => (s.Id, At: r.ToContinent(s.At))))).First(p => p.Id == place.GetAttribute("data-map-place")).At);
                var middle = at.X >= 0 && at.Y >= 0 && at.X <= look.Width && at.Y <= look.Height;
                Assert.True(place.GetAttribute("tabindex") == (middle ? "0" : "-1"), $"{place.GetAttribute("data-map-place")} at {at}");
                Assert.True(!middle || Drawn(place));
                Assert.True(place.Hidden || at.X > -400 && at.Y > -400 && at.X < look.Width + 400 && at.Y < look.Height + 400, $"{place.GetAttribute("data-map-place")} at {at} is still there");
                inside += middle ? 1 : 0;
            }
            Assert.True(inside < places.Count);
        }
        // While the hero is kept, what comes into view isn't reached either.
        stage.Clock.Stands = true;
        stage.Clock.Pass(0);
        foreach (var go in new Action[] { () => stage.Camera.Pan(4000, 0), stage.Camera.Follow })
        {
            go();
            stage.H.Frame();
            Assert.All(places, p => Assert.Equal("-1", p.GetAttribute("tabindex")));
        }
        Assert.True(Drawn(stage.Q("[data-map-place=alderkeep]")));
        stage.Clock.Stands = false;
        stage.Clock.Pass(0);
        stage.Camera.Settle();
        stage.H.Frame();
        stage.Q("#map-viewport").Focus();
        for (var i = 0; i < 6 && stage.H.Document.FocusedElement?.GetAttribute("data-map-place") is null; i++)
            stage.Key("Tab", "Tab");
        var focused = stage.H.Document.FocusedElement!;
        Assert.NotNull(focused.GetAttribute("data-map-place"));
        stage.Clock.Asked.Clear();
        Assert.True(stage.Key("Enter", "Enter"));
        // Alderkeep is the hero's own town: they are there already.
        Assert.Single(stage.Clock.Asked);
        Assert.StartsWith("set out ", stage.Clock.Asked[0]);
        // Its name is lit as long as it has the focus.
        var name = focused.Descendants().First(e => e.Tag == "b");
        var lit = name.Style!.Color;
        stage.Q("#map-viewport").Focus();
        stage.H.Frame();
        Assert.True(Drawn(name));
        Assert.NotEqual(lit, name.Style!.Color);
    }

    /// <summary>
    /// A mark stays the same element while the clock redraws the map (the old check of the same name): what was pressed is what is let go, on a journey too, and
    /// where nothing is different nothing is written.
    /// </summary>
    [Fact]
    public void MarksKeepTheirTargetWhileTheClockDraws()
    {
        var stage = Open(more: w => w with { Minute = 480 });
        stage.Camera.ZoomAt(0.4, 0, 0);
        stage.H.Frame();
        var town = stage.Q("[data-map-place=millhaven]");
        var hero = stage.Q("[data-map-hero]");
        var at = stage.H.Middle(town);
        stage.H.Input.PointerMove(at);
        stage.H.Input.PointerDown(at, Statventure.Platform.MouseButton.Left);
        for (var i = 0; i < 8; i++)
        {
            stage.Clock.Pass(0.02);
            stage.H.Frame();
        }
        stage.H.Input.PointerUp(at, Statventure.Platform.MouseButton.Left);
        stage.H.Frame();
        Assert.Same(town, stage.Q("[data-map-place=millhaven]"));
        Assert.Single(stage.Clock.Asked);
        Assert.StartsWith("set out ", stage.Clock.Asked[0]);
        Assert.True(stage.Clock.Travelling);
        // On the way: the hero's own mark goes, the towns' stay.
        town.Focus();
        var first = hero.GetAttribute("style");
        for (var i = 0; i < 30; i++)
        {
            stage.Clock.Pass(0.05);
            stage.H.Frame();
        }
        Assert.NotEqual(first, hero.GetAttribute("style"));
        Assert.Same(town, stage.Q("[data-map-place=millhaven]"));
        Assert.Same(town, stage.H.Document.FocusedElement);
        Assert.Same(hero, stage.Q("[data-map-hero]"));

        stage = made.Bare;
        var overlay = Overlay(stage);
        var marks = new MapMarks(new(588, 686), new(900, 700), true, "human", false);
        overlay.Show(stage.World, ["alder-vale"], stage.Camera.Look, marks);
        var writes = overlay.Writes;
        overlay.Show(stage.World, ["alder-vale"], stage.Camera.Look, marks);
        Assert.Equal(writes, overlay.Writes);
        // A step of the hero is one line, the land under them another, however many marks lie on it.
        overlay.Show(stage.World, ["alder-vale"], stage.Camera.Look, marks with { Hero = new(590, 686) });
        Assert.Equal(writes + 1, overlay.Writes);
        overlay.Show(stage.World, ["alder-vale"], stage.Camera.Look with { X = stage.Camera.Look.X + 2 }, marks with { Hero = new(592, 686) });
        Assert.Equal(writes + 2, overlay.Writes);
    }

    /// <summary>A region entered brings its names; the settlement in focus keeps it, and with one that goes out of view it goes to the map.</summary>
    [Fact]
    public void ARegionEnteredBringsItsNames()
    {
        var stage = Open("alder-vale", null, w => w with { });
        Assert.Null(stage.H.Document.QuerySelector("[data-map-place=greenwatch]"));
        Assert.Contains("GREAT ALDERWOOD", Marks(stage, ".map-lettering").Select(m => m.TextContent));
        var before = stage.Q("[data-map-place=alderkeep]");
        before.Focus();
        stage.S.Session.Change(save => save with { World = save.World! with { Entered = ["alder-vale", "verdant-reach"] } });
        stage.H.Frame();
        Assert.Equal("Travel to Greenwatch", stage.Q("[data-map-place=greenwatch]").GetAttribute("aria-label"));
        Assert.NotSame(before, stage.Q("[data-map-place=alderkeep]"));
        Assert.Same(stage.Q("[data-map-place=alderkeep]"), stage.H.Document.FocusedElement);
        stage.Camera.Pan(4000, 0);
        stage.H.Frame();
        Assert.Same(stage.Q("#map-viewport"), stage.H.Document.FocusedElement);
        stage.Camera.Follow();
        stage.H.Frame();
        Assert.Contains("THE DEEPWOOD", Marks(stage, ".map-lettering").Select(m => m.TextContent));
        // Water keeps its small letters.
        var river = Marks(stage, ".map-lettering.is-water").Find(m => m.TextContent == "River Aster")!;
        // It runs along the river.
        Assert.EndsWith(" rotate(67deg)", river.GetAttribute("style"));
        // An uncharted region has no names, entered or not.
        stage.S.Session.Change(save => save with { World = save.World! with { Entered = [.. stage.World.Regions.Select(r => r.Id)] } });
        stage.H.Frame();
        Assert.Equal(stage.World.Regions.Count(r => !r.Record.Uncharted), Marks(stage, ".map-region").Count);
    }

    // ---------- The hero and where they go ----------

    /// <summary>The hero's mark shows their race's emblem (GM4-41); a mod's race without one the sheet's ✦. On a trip it is away, with a destination there is the flag.</summary>
    [Fact]
    public void TheHerosMarkShowsTheirRace()
    {
        var stage = Open();
        var (hero, picture) = (stage.Q(".map-hero"), stage.Q(".map-hero img"));
        Assert.StartsWith("ui/emblems/human-", picture.GetAttribute("src"));
        Assert.False(hero.HasClass("has-no-emblem"));
        Assert.False(Drawn(stage.Q(".map-hero-sign")));
        Assert.True(stage.Q(".map-flag").Hidden);
        var overlay = new MapOverlay(made.Bare.Q("#map-marks"), made.Bare.H.Document);
        foreach (var emblem in new[] { null, "nobodys" })
        {
            overlay.Show(made.Bare.World, ["alder-vale"], stage.Camera.Look, new(new(588, 686), null, false, "elf", false));
            made.Bare.H.Frame();
            Assert.StartsWith("ui/emblems/elf-", made.Bare.Q(".map-hero img").GetAttribute("src"));
            overlay.Show(made.Bare.World, ["alder-vale"], stage.Camera.Look, new(new(588, 686), null, false, emblem, false));
            made.Bare.H.Frame();
            Assert.True(made.Bare.Q(".map-hero").HasClass("has-no-emblem"));
            Assert.Equal("✦", made.Bare.Q(".map-hero-sign").TextContent);
            Assert.True(Drawn(made.Bare.Q(".map-hero-sign")));
        }

        stage = Open();
        stage.H.Click(new Vector2(900, 400));
        var goal = stage.Now.Destination!.Value;
        var flag = stage.Q(".map-flag");
        Assert.True(Drawn(flag));
        // Its pole's foot stands on the point: 12 px from its left and 35.2 from its top, at a region's size and nearer.
        var box = flag.GetBoundingClientRect();
        var view = stage.Q("#map-viewport").GetBoundingClientRect();
        var (x, y) = stage.Camera.Look.ToView(goal);
        Assert.Equal((x, y), (box.X + 12 - view.X, box.Y + 35.2 - view.Y), (a, b) => Math.Abs(a.Item1 - b.Item1) < 1.05 && Math.Abs(a.Item2 - b.Item2) < 1.05);
        stage.Press("map-cancel");
        Assert.False(Drawn(flag));

        stage = made.Stage.Fresh().At("sunward-coast", "seabridge").Open();
        stage.Press("map-boat");
        Assert.False(Drawn(stage.Q(".map-hero")));
        stage.Key("Escape", "Escape");
        Assert.True(Drawn(stage.Q(".map-hero")));
    }
}
