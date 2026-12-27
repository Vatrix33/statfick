using System.Text.Json;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Map;

namespace Statventure.Game.Tests;

/// <summary>
/// The view of the map (GM4 step C2; Docs/Game/World.md, "How it works", "C2") without a document: beside the old map's in the same steps (the oracle's
/// <c>map-camera</c>), then what the port does otherwise on purpose.
/// </summary>
public class MapCameraTests
{
    static Continent World => ContinentOracleTests.World;

    static (double, double) Pair(JsonElement e) => (e[0].GetDouble(), e[1].GetDouble());

    static WorldPoint Hero(JsonElement input)
    {
        var region = World.Region(input.GetProperty("region").GetString()!);
        if (input.TryGetProperty("place", out var place))
            return region.ToContinent(region.Record.Places.First(p => p.Id == place.GetString()).At);
        var (x, y) = Pair(input.GetProperty("position"));
        return region.ToContinent(new(x, y));
    }

    static MapCamera Camera(JsonElement input)
    {
        var camera = new MapCamera(World.Regions);
        var (width, height) = Pair(input.GetProperty("view"));
        camera.Resize(width, height);
        camera.Stand(Hero(input));
        camera.Settle();
        return camera;
    }

    static MapCamera Camera(double width = 1390, double height = 552, double x = 588, double y = 686)
    {
        var camera = new MapCamera(World.Regions);
        camera.Resize(width, height);
        camera.Stand(new(x, y));
        camera.Settle();
        return camera;
    }

    // The old view is read from the page, where it has two decimals and the svg's own small numbers.
    static void Same(JsonElement old, MapLook look, string what)
    {
        Assert.True(Math.Abs(old[0].GetDouble() - look.X) < 0.011 && Math.Abs(old[1].GetDouble() - look.Y) < 0.011 && Math.Abs(old[2].GetDouble() / look.Scale - 1) < 2e-5,
            $"{what}: {old} was the old view, this one is {look.X} {look.Y} {look.Scale}");
    }

    /// <summary>The buttons, the wheel, drags, the arrows, windows of other sizes and the way after a walking hero: the same view after every step.</summary>
    [Fact]
    public void EveryStepEndsWhereTheOldOneDid()
    {
        var (cases, steps) = (0, 0);
        foreach (var (input, output) in MapTextsTests.Cases("camera", "map-camera"))
        {
            var camera = Camera(input);
            var mouse = new MapInput(camera, _ => false);
            Same(output[0], camera.Look, "at first");
            var walked = 0;
            foreach (var (step, old) in input.GetProperty("do").EnumerateArray().Zip(output.EnumerateArray().Skip(1)))
            {
                double N(int i) => step[i].GetDouble();
                var what = $"{input.GetProperty("view")} {step}, the {++steps}th";
                switch (step[0].GetString())
                {
                    case "in": camera.ZoomIn(); break;
                    case "out": camera.ZoomOut(); break;
                    case "whole": camera.WholeMap(); break;
                    case "follow": camera.Follow(); break;
                    case "size": camera.Resize(N(1), N(2)); break;
                    case "wheel": mouse.Wheel(N(1), N(2), step[3].GetBoolean(), N(4), N(5)); break;
                    case "arrow":
                        camera.Pan(step[1].GetString() switch { "ArrowLeft" => -90, "ArrowRight" => 90, _ => 0 }, step[1].GetString() switch { "ArrowUp" => -90, "ArrowDown" => 90, _ => 0 });
                        break;
                    case "drag":
                        Assert.True(mouse.Press(2, 0, 0, steers: false));
                        mouse.Move(N(1), N(2));
                        mouse.Let();
                        break;
                    case "go":
                        // Frame for frame: the hero a step further, the view a little after them.
                        foreach (var frame in old.EnumerateArray())
                        {
                            camera.Stand(new(frame[0].GetDouble(), frame[1].GetDouble()));
                            camera.Pass(1 / 60.0);
                            Assert.True(Math.Abs(frame[2].GetDouble() - camera.Look.X) < 0.06 && Math.Abs(frame[3].GetDouble() - camera.Look.Y) < 0.06, $"frame {walked}: {frame}, here {camera.Look.X} {camera.Look.Y}");
                            walked++;
                        }
                        continue;
                    default: throw new InvalidOperationException(what);
                }
                Same(old, camera.Look, what);
                Assert.True((old[3].GetBoolean(), old[4].GetBoolean(), old[5].GetBoolean()) == (camera.Following, camera.CanZoomOut, camera.CanZoomIn), $"{what}: {old}, here {camera.Following} {camera.CanZoomOut} {camera.CanZoomIn}");
            }
            cases++;
        }
        Assert.True(cases == 23 && steps > 150, $"{cases} cases, {steps} steps");
    }

    /// <summary>A road pointed at in the caravan's list and a trip, framed as the old map framed them where nothing covers the view; the course the boat's or the wagon's picture takes.</summary>
    [Fact]
    public void ARoadAndATripAreFramedAsTheyWere()
    {
        var routes = WorldRoutesOracleTests.Routes;
        var castles = World.Regions.SelectMany(r => r.Record.Places.Where(p => p.Kind == WorldNames.CastleCity)).Select(p => p.Id).ToList();
        var seen = 0;
        foreach (var (input, output) in MapTextsTests.Cases("row", "map-camera"))
        {
            var camera = Camera(input);
            var trip = routes.Caravans(castles, input.GetProperty("place").GetString()!).First(t => t.To == input.GetProperty("to").GetString());
            camera.Frame([trip.Way.Start, .. trip.Way.Points], 500);
            Same(output[0], camera.Look, $"the road to {trip.To}");
            Assert.False(camera.Following);
            // The list is closed: back to the hero, as near as the road was.
            camera.Follow();
            Same(output[1], camera.Look, $"after the road to {trip.To}");
            seen++;
        }
        foreach (var (input, output) in MapTextsTests.Cases("trip", "map-camera"))
        {
            var camera = Camera(input);
            var world = new WorldState { Caravans = castles }.At(World, Hero(input));
            var by = input.GetProperty("by").GetString()!;
            var trip = by == "boat" ? WorldTrip.ByBoat(World, world)! : WorldTrip.ByCaravan(World, routes, world, by)!;
            var course = trip.Course(World);
            camera.Frame(trip.Road is null ? [course[0], course[^1]] : course, 700);
            Same(output.GetProperty("camera"), camera.Look, $"by {by}");
            // The old picture went along its line at an even pace.
            var length = course.Zip(course.Skip(1), Away).Sum();
            foreach (var (i, old) in output.GetProperty("way").EnumerateArray().Index())
            {
                var (x, y) = Pair(old);
                Assert.True(Line(course).Min(p => Away(p, new(x, y))) < 6, $"by {by}, {i} of 20: {x} {y} isn't on the course");
            }
            Assert.True(Away(course[0], Hero(input)) < 1e-6 && length > 1000);
            camera.Stand(course[^1]);
            camera.Settle();
            Same(output.GetProperty("after")[0], camera.Look, $"after the trip by {by}");
            seen++;
        }
        Assert.Equal(28, seen);
    }

    static double Away(WorldPoint a, WorldPoint b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    // The points of a way, 5 apart.
    static IEnumerable<WorldPoint> Line(IReadOnlyList<WorldPoint> way)
    {
        foreach (var (a, b) in way.Zip(way.Skip(1)))
            for (double at = 0, length = Away(a, b); at <= length; at += 5)
                yield return new(a.X + (b.X - a.X) * at / length, a.Y + (b.Y - a.Y) * at / length);
    }

    /// <summary>The wheel keeps the land under the pointer where it is, as long as the continent's edge isn't reached.</summary>
    [Theory]
    [InlineData(100, 50, 1.3)]
    [InlineData(1300, 500, 0.8)]
    [InlineData(695, 276, 2)]
    public void TheLandStaysUnderThePointer(double x, double y, double factor)
    {
        var camera = Camera();
        camera.Pan(1, 0);
        var under = camera.Look.ToLand(x, y);
        camera.ZoomAt(factor, x, y);
        var now = camera.Look.ToLand(x, y);
        Assert.Equal((under.X, under.Y), (now.X, now.Y), (a, b) => Math.Abs(a.Item1 - b.Item1) < 1e-6 && Math.Abs(a.Item2 - b.Item2) < 1e-6);
        Assert.Equal(camera.Look.ToView(under), (x, y), (a, b) => Math.Abs(a.Item1 - b.Item1) < 1e-6 && Math.Abs(a.Item2 - b.Item2) < 1e-6);
    }

    /// <summary>From the whole continent to ten times a region; nothing goes past either end, and the view never leaves the continent and the sea round it.</summary>
    [Fact]
    public void TheZoomAndTheViewHaveTheirLimits()
    {
        var camera = Camera();
        camera.ZoomAt(1e6, 10, 10);
        Assert.Equal(10 * camera.Look.Region, camera.Look.Scale, 1e-9);
        Assert.Equal((false, true), (camera.CanZoomIn, camera.CanZoomOut));
        camera.ZoomAt(1e-6, 10, 10);
        Assert.Equal(camera.Look.Whole, camera.Look.Scale, 1e-12);
        Assert.Equal((true, false), (camera.CanZoomIn, camera.CanZoomOut));
        camera.ZoomAt(3, 10, 10);
        var (x0, y0, x1, y1) = MapCamera.Bounds(World.Regions);
        foreach (var (x, y) in new[] { (-1e6, -1e6), (1e6, 1e6), (-1e6, 1e6), (1e6, -1e6) })
        {
            camera.Pan(x, y);
            WorldPoint a = camera.Look.ToLand(0, 0), b = camera.Look.ToLand(camera.Look.Width, camera.Look.Height);
            Assert.True(a.X >= x0 - 1e-6 && a.Y >= y0 - 1e-6 && b.X <= x1 + 1e-6 && b.Y <= y1 + 1e-6, $"{a} to {b}");
            Assert.Equal(x < 0 ? x0 : x1, x < 0 ? a.X : b.X, 1e-6);
            Assert.Equal(y < 0 ? y0 : y1, y < 0 ? a.Y : b.Y, 1e-6);
        }
    }

    /// <summary>A walk of four seconds with a turn in it, seen at 30, 60 and 144 frames a second, or with a frame that took long: the view ends at the same place, and is there when the hero has stood for a while.</summary>
    [Fact]
    public void TheViewGoesAfterTheHeroTheSameAtAnyFrameRate()
    {
        (double, double)[] After(double seconds, Func<int, double> frame)
        {
            var camera = Camera();
            var (passed, i) = (0.0, 0);
            while (passed < seconds - 1e-9)
            {
                var step = Math.Min(frame(i++), seconds - passed);
                // The hero stands still in a frame and goes on between two, so the steps are the same for all.
                for (var part = 0.0; part < step - 1e-9;)
                {
                    var tick = Math.Min(step - part, Math.Ceiling((passed + part + 1e-9) * 6) / 6 - (passed + part));
                    var turn = Math.Floor((passed + part + 1e-9) * 6);
                    camera.Stand(new(588 + 20 * Math.Min(turn, 12), 686 + 30 * Math.Max(0, turn - 12)));
                    camera.Pass(tick);
                    part += tick;
                }
                passed += step;
            }
            return [(camera.Look.X, camera.Look.Y)];
        }
        var sixty = After(4, _ => 1 / 60.0);
        foreach (var other in new[] { After(4, _ => 1 / 30.0), After(4, _ => 1 / 144.0), After(4, i => i == 40 ? 0.7 : 1 / 60.0) })
            Assert.True(Math.Abs(sixty[0].Item1 - other[0].Item1) < 0.05 && Math.Abs(sixty[0].Item2 - other[0].Item2) < 0.05, $"{sixty[0]} and {other[0]}");

        var still = Camera();
        still.Stand(new(700, 800));
        Assert.True(still.Moving);
        still.Pass(1);
        Assert.False(still.Moving);
        Assert.Equal((700.0, 800.0), (still.Look.X, still.Look.Y));
        // Who has moved the view keeps it.
        still.Pan(10, 0);
        var at = still.Look;
        still.Stand(new(2000, 2000));
        still.Pass(1);
        Assert.Equal((at, false, false), (still.Look, still.Following, still.Moving));
    }

    /// <summary>
    /// A road goes into the part of the view beside the caravan's list (GM4-130), from every castle city to every other, in windows from the smallest to a
    /// large one: all of it is to be seen, as large as it fits. The old map framed it in the whole view, so roads to the west ended under the list.
    /// </summary>
    [Theory]
    [InlineData(1390, 552, 391)]
    [InlineData(1398, 690, 391)]
    [InlineData(950, 292, 391)]
    [InlineData(2200, 1300, 391)]
    [InlineData(750, 260, 391)]
    public void ARoadIsFramedBesideTheList(double width, double height, double covered)
    {
        var routes = WorldRoutesOracleTests.Routes;
        var castles = World.Regions.SelectMany(r => r.Record.Places.Where(p => p.Kind == WorldNames.CastleCity)).Select(p => p.Id).ToList();
        var under = new List<string>();
        foreach (var from in castles)
            foreach (var trip in routes.Caravans(castles, from))
            {
                var camera = Camera(width, height);
                WorldPoint[] way = [trip.Way.Start, .. trip.Way.Points];
                camera.Frame(way, 500, covered);
                Assert.True(camera.Look.Scale >= camera.Look.Whole);
                var seen = way.Select(p => camera.Look.ToView(p)).ToList();
                if (seen.Any(p => p.X < covered || p.X > width || p.Y < 0 || p.Y > height))
                    under.Add($"{from} to {trip.To}: {seen.Min(p => p.X):0} to {seen.Max(p => p.X):0} of {covered} to {width}");
            }
        Assert.True(under.Count == 0, $"{under.Count} roads aren't seen whole: {string.Join("; ", under.Take(6))}");
    }

    /// <summary>It says once that it is another, and only then.</summary>
    [Fact]
    public void ItTellsOfEveryChangeAndOfNothingElse()
    {
        var camera = Camera();
        var told = 0;
        camera.Changed += () => told++;
        camera.Follow();
        camera.Stand(new(588, 686));
        camera.Resize(1390, 552);
        camera.Pass(1);
        Assert.Equal(0, told);
        camera.ZoomIn();
        Assert.Equal(1, told);
        camera.Stand(new(600, 700));
        Assert.Equal(1, told);
        camera.Pass(0.01);
        Assert.Equal(2, told);
        camera.WholeMap();
        Assert.Equal(3, told);
        camera.WholeMap();
        camera.ZoomOut();
        Assert.Equal(3, told);
    }

    /// <summary>In a sixtieth of a second 18 % of the way are done, as the old map had it, and the view isn't there before it can't be seen any more; at once is at once, but not for a view that was moved.</summary>
    [Fact]
    public void TheViewGoesAfterTheHeroByTheOldShare()
    {
        var camera = Camera();
        camera.Stand(new(688, 686));
        camera.Pass(1 / 60.0);
        Assert.Equal(588 + 18, camera.Look.X, 1e-9);
        camera.Stand(new(700, 800), atOnce: true);
        Assert.Equal((700.0, 800.0, false), (camera.Look.X, camera.Look.Y, camera.Moving));
        camera.Stand(new(701, 800));
        camera.Pass(1 / 60.0);
        Assert.Equal(700.18, camera.Look.X, 1e-9);
        Assert.True(camera.Moving);
        camera.Pan(10, 0);
        var at = camera.Look;
        camera.Stand(new(2000, 2000), atOnce: true);
        Assert.Equal(at, camera.Look);
    }

    /// <summary>One region much larger than the others doesn't change what "a region" is for the zoom.</summary>
    [Fact]
    public void ALargeRegionLeavesTheZoomAlone()
    {
        var before = Camera().Look;
        var alder = World.Region("alder-vale").Record;
        var large = new ContinentRegion(World.Regions.Count, "large", alder with { Width = alder.Width * 2, Height = alder.Height * 2 }, WorldDataTests.Committed.Continent!);
        var camera = new MapCamera([.. World.Regions, large]);
        camera.Resize(before.Width, before.Height);
        Assert.Equal(before.Region, camera.Look.Region, 1e-12);
    }

    /// <summary>The least zoom is the whole continent however it was reached: a window of another size shows as much after it.</summary>
    [Theory]
    [InlineData(1390, 552, 600, 1300)]
    [InlineData(600, 1300, 1390, 552)]
    public void ZoomedOutIsTheWholeMap(double width, double height, double thenWidth, double thenHeight)
    {
        MapCamera whole = Camera(width, height), steps = Camera(width, height);
        whole.WholeMap();
        for (var i = 0; i < 20; i++)
            steps.ZoomOut();
        steps.Pan(0, 1);
        Assert.Equal(whole.Look, steps.Look);
        // In a wide window the continent's height decides, in a high one its width.
        foreach (var camera in new[] { whole, steps })
            camera.Resize(thenWidth, thenHeight);
        Assert.Equal(whole.Look.Scale, steps.Look.Scale, 1e-12);
    }

    /// <summary>A road was framed beside the caravan's list; when the view goes back to the hero nothing is covered any more, so it stays inside the continent's edge again.</summary>
    [Fact]
    public void AfterTheRoadTheEdgeCountsAgain()
    {
        var (x0, y0, _, _) = MapCamera.Bounds(World.Regions);
        foreach (var back in new Action<MapCamera>[] { c => c.Follow(), c => c.Settle(), c => c.WholeMap() })
        {
            var camera = Camera(x: x0 + 10, y: y0 + 10);
            var inside = camera.Look.ToLand(0, 0).X;
            Assert.Equal(x0, inside, 1e-6);
            camera.Frame([new(x0 + 900, y0 + 900), new(x0 + 1900, y0 + 1900)], 500, 391);
            Assert.True(camera.Look.ToLand(0, 0).X < x0);
            back(camera);
            camera.ZoomAt(4, 0, 0);
            camera.Pan(-1e6, 0);
            Assert.Equal(x0, camera.Look.ToLand(0, 0).X, 1e-6);
        }
    }

    /// <summary>One button at a time holds something; the side buttons never do, and the left one doesn't without a hero to steer.</summary>
    [Fact]
    public void OneButtonHoldsAtATime()
    {
        var asked = 0;
        var mouse = new MapInput(Camera(), _ => ++asked > 0);
        Assert.False(mouse.Press(3, 5, 5, steers: true));
        Assert.False(mouse.Press(4, 5, 5, steers: true));
        Assert.False(mouse.Press(0, 5, 5, steers: false));
        Assert.Equal(MapGrip.None, mouse.Grip);
        Assert.True(mouse.Press(0, 100, 100, steers: true));
        mouse.Look();
        Assert.False(mouse.Press(2, 100, 100, steers: true));
        Assert.Equal((MapGrip.Steering, 1), (mouse.Grip, asked));
        mouse.Let();
        Assert.True(mouse.Press(1, 100, 100, steers: false));
        Assert.Equal(MapGrip.Panning, mouse.Grip);
    }

    /// <summary>A way the hero can't go is asked for again as long as the pointer is there; and the steering swallows the one click that ends it, not the Enter after it.</summary>
    [Fact]
    public void ARefusedWayIsAskedForAgain()
    {
        var (asked, goes) = (0, false);
        var mouse = new MapInput(Camera(), _ => ++asked > 0 && goes);
        mouse.Press(0, 100, 100, steers: true);
        mouse.Look();
        mouse.Look();
        Assert.Equal(2, asked);
        goes = true;
        mouse.Look();
        mouse.Look();
        Assert.Equal(3, asked);
        mouse.Let();
        Assert.True(mouse.Swallows());
        Assert.False(mouse.Swallows());
    }
}
