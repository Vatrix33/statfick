using Statventure.Audio;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The ways the old game had no answer to (GM4 step B2): where the hero is on a way after so many minutes, a new way from the middle
/// of one, the same answer whatever was asked before and in whatever order the records stand, a mod's region and the three new
/// ones, and the net the ways are looked for over. What the old game says of ways is in <see cref="WorldRoutesOracleTests"/>.
/// </summary>
public class WorldRoutesTests
{
    static Continent World => ContinentOracleTests.World;
    static WorldRoutes Routes => WorldRoutesOracleTests.Routes;
    static readonly IReadOnlyDictionary<string, WorldPoint> Places = WorldRoutesOracleTests.Places(World);
    static readonly IReadOnlySet<string> Vampire = new HashSet<string> { "vampire" };
    static readonly WorldTraveller Driving = new(new(Carriage: true));

    static Continent With(Action<TestWorld> change)
    {
        using var world = new TestWorld();
        change(world);
        return new(WorldTables.Load(world.Data));
    }

    static double Distance(WorldPoint a, WorldPoint b) => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
    static void Same(WorldPoint a, WorldPoint b, double within = 1e-7) => Assert.True(Distance(a, b) <= within, $"{a} isn't {b}");
    static WorldRoute Way(string from, string to, WorldTraveller traveller = default) => Routes.Plan(Places[from], Places[to], traveller)!;

    // ---------------- Along a way ----------------

    /// <summary>Where the hero is after so many minutes is where the old game's steps bring them (<c>stepToward</c>), at every minute of a way over roads and country.</summary>
    [Theory]
    [InlineData("westport", "ravenwatch", false)]
    [InlineData("nocturne-keep", "amberpost", false)]
    [InlineData("canopyhold", "lastlight", true)]
    public void AfterSoManyMinutesTheHeroIsWhereTheOldStepsLead(string from, string to, bool carriage)
    {
        var bonus = new TravelBonus(Carriage: carriage);
        var way = Way(from, to, new(bonus));
        Assert.True(way.Points.Count > 3);
        for (var k = 0; k < 490; k++)
        {
            // Never just at a point, where the last digits decide whether it is reached.
            var minutes = way.Minutes * (k + 0.37) / 487;
            // The old steps, from the start.
            var (here, next, left, walked) = (way.Start, 0, minutes, 0.0);
            while (next < way.Points.Count && left > 1e-8)
            {
                var length = Distance(here, way.Points[next]);
                var (travelled, from5) = (0.0, here);
                while (left > 1e-8 && travelled < length - 1e-8)
                {
                    var piece = Math.Min(5, length - travelled);
                    WorldPoint At(double along) => new(from5.X + (way.Points[next].X - from5.X) * (along / length), from5.Y + (way.Points[next].Y - from5.Y) * (along / length));
                    var takes = piece / World.Record.UnitsPerKm / World.GroundAt(At(travelled + piece / 2), bonus).Speed * 60;
                    var used = Math.Min(left, takes);
                    travelled += piece * used / takes;
                    left -= used;
                    here = At(travelled);
                    if (used < takes)
                        break;
                }
                walked += travelled;
                if (length - travelled >= 1e-7)
                    break;
                here = way.Points[next++];
            }
            var spot = way.At(minutes);
            Same(here, spot.Point, 1e-6);
            Assert.Equal((next, walked / World.Record.UnitsPerKm), (spot.Next, spot.Km), new Near(1e-6));
            Assert.Equal(Math.Min(minutes, way.Minutes), spot.Minutes);
        }
    }

    sealed class Near(double within) : IEqualityComparer<(int, double)>
    {
        public bool Equals((int, double) a, (int, double) b) => a.Item1 == b.Item1 && Math.Abs(a.Item2 - b.Item2) <= within;
        public int GetHashCode((int, double) value) => value.Item1;
    }

    [Fact]
    public void AWayBeginsAtItsStartAndEndsAtItsEnd()
    {
        var way = Way("alderkeep", "greenwatch");
        foreach (var before in new[] { 0, -5, double.NegativeInfinity, double.NaN })
            Assert.Equal(new WorldRouteSpot(way.Start, 0, 0, 0), way.At(before));
        foreach (var after in new[] { way.Minutes, way.Minutes + 1, double.PositiveInfinity })
            Assert.Equal(new WorldRouteSpot(Places["greenwatch"], way.Points.Count, way.Km, way.Minutes), way.At(after));
        Assert.Equal((Places["alderkeep"], Places["greenwatch"]), (way.Start, way.Points[^1]));

        // At each of its points the hero walks on to the next.
        for (var i = 0; i < way.Points.Count - 1; i++)
        {
            var until = Routes.Along(way.Start, [.. way.Points.Take(i + 1)])!;
            var spot = way.At(until.Minutes);
            Assert.Equal((i + 1, until.Minutes), (spot.Next, spot.Minutes));
            Same(way.Points[i], spot.Point);
            Assert.Equal(until.Km, spot.Km, 9);
        }
    }

    /// <summary>Its pieces, one after the other from start to end, each with its own ground: walked at half the speed the way takes twice as long.</summary>
    [Fact]
    public void AWaysPiecesAreItsGround()
    {
        var way = Way("alderkeep", "lakespire");
        var (at, slowed, roads, pieces, last) = (0.0, 0.0, 0, 0, way.Start);
        while (at < way.Minutes)
        {
            var piece = way.PieceAt(at)!.Value;
            Assert.Equal(at, piece.From);
            Assert.True(piece.Until > piece.From);
            Assert.Equal(piece, way.PieceAt((piece.From + piece.Until) / 2));
            var ground = World.GroundAt(piece.Middle);
            Assert.Equal(ground.Terrain == ContinentTerrain.Road, piece.OnRoad);
            Same(way.At((piece.From + piece.Until) / 2).Point, piece.Middle, 1e-6);
            Assert.InRange(Distance(last, piece.Middle), 0, 5 + 1e-6);
            // Half as fast on a road, as ever elsewhere.
            slowed += (piece.Until - piece.From) * (piece.OnRoad ? 2 : 1);
            roads += piece.OnRoad ? 1 : 0;
            (at, last) = (piece.Until, piece.Middle);
            pieces++;
        }
        Assert.Equal(way.Minutes, at);
        Assert.InRange(roads, 1, pieces - 1);
        Assert.InRange(slowed, way.Minutes * 1.01, way.Minutes * 1.99);
        Assert.Equal((way.PieceAt(0), way.PieceAt(way.Minutes - 1e-6)), (way.PieceAt(-3), way.PieceAt(way.Minutes + 3)));
    }

    /// <summary>A ford is no road, though it has a speed of its own like one.</summary>
    [Fact]
    public void AFordIsNoRoad()
    {
        var fords = 0;
        foreach (var region in World.Regions)
            foreach (var river in region.Record.Rivers)
            {
                var points = river.Points();
                for (var i = 1; i < points.Count; i++)
                {
                    WorldPoint a = region.ToContinent(points[i - 1]), b = region.ToContinent(points[i]);
                    if (Routes.Along(a, [b])?.PieceAt(0) is { } piece && World.GroundAt(piece.Middle).Terrain == ContinentTerrain.River)
                    {
                        Assert.False(piece.OnRoad);
                        fords++;
                    }
                }
            }
        Assert.True(fords > 100, $"{fords} fords");
    }

    [Fact]
    public void AWayOfNoLengthIsThereAtOnce()
    {
        var here = Places["alderkeep"];
        var way = Routes.Plan(here, here)!;
        Assert.Equal((0, 0, 1, here), (way.Minutes, way.Km, way.Points.Count, way.Points[0]));
        Assert.Null(way.PieceAt(0));
        Assert.Equal(new WorldRouteSpot(here, 1, 0, 0), way.At(1));
        Assert.Equal(new WorldRouteSpot(here, 0, 0, 0), way.At(0));
        Assert.Equal(here, Routes.Replan(way, 0)!.Points[^1]);
        var none = Routes.Along(here, [])!;
        Assert.Equal((0, 0, 0), (none.Minutes, none.Km, none.Points.Count));
        Assert.Equal(new WorldRouteSpot(here, 0, 0, 0), none.At(5));
        Assert.Same(none, Routes.Replan(none, 5));
    }

    // ---------------- From the middle of a way ----------------

    /// <summary>
    /// Planned again from any place on a way, in the middle of a road or the open country, it begins exactly there, and it is the rest of
    /// the way, or else one faster by a hundredth and more.
    /// </summary>
    [Theory]
    [InlineData("alderkeep", "lakespire", false)]
    [InlineData("dunecross", "nocturne-keep", false)]
    [InlineData("canopyhold", "lastlight", true)]
    [InlineData("ravenwatch", "westport", false)]
    public void PlannedAgainFromTheMiddleItGoesOnFromThere(string from, string to, bool carriage)
    {
        var traveller = new WorldTraveller(new(Carriage: carriage));
        var way = Way(from, to, traveller);
        var (kept, roads) = (0, 0);
        for (var k = 1; k < 24; k++)
        {
            var spot = way.At(way.Minutes * k / 24 + 0.123);
            var next = Routes.Replan(way, way.Minutes * k / 24 + 0.123, traveller)!;
            Assert.Equal((spot.Point, way.Points[^1]), (next.Start, next.Points[^1]));
            Assert.Null(WorldRoutesOracleTests.Fault(World, next, spot.Point, way.Points[^1], traveller));
            var rest = Routes.Along(spot.Point, [.. way.Points.Skip(spot.Next)], traveller);
            if (rest != null && next.Points.SequenceEqual(rest.Points))
                kept++;
            else
                Assert.True(next.Minutes < (rest?.Minutes * 0.99 ?? double.PositiveInfinity), $"{k}: {next.Minutes} minutes, the rest {rest?.Minutes}");
            // Not longer than what was left, but for the pieces' other places.
            Assert.InRange(next.Minutes, 0, (way.Minutes - spot.Minutes) * 1.005 + 2);
            roads += way.PieceAt(spot.Minutes)!.Value.OnRoad ? 1 : 0;
        }
        Assert.True(kept >= 12, $"only {kept} kept");
        Assert.InRange(roads, 1, 23);
    }

    /// <summary>With the carriage taken on the way it is the carriage's way from there; with a region entered on the way, one across it.</summary>
    [Fact]
    public void PlannedAgainForAnotherTravellerItIsTheirs()
    {
        var way = Way("alderkeep", "greenwatch");
        var spot = way.At(400);
        var driven = Routes.Replan(way, 400, Driving)!;
        Assert.Equal(spot.Point, driven.Start);
        Assert.True(driven.Minutes < (way.Minutes - 400) * 0.6, $"{driven.Minutes} of {way.Minutes - 400}");
        Assert.True(driven.Minutes <= Routes.Plan(spot.Point, Places["greenwatch"], Driving)!.Minutes);

        // Through the wood on foot, round it by carriage.
        WorldPoint edge = World.Region("alder-vale").ToContinent(new(420, 640)), wood = World.Region("alder-vale").ToContinent(new(300, 250)), beyond = World.Region("alder-vale").ToContinent(new(420, 100));
        Assert.Null(Routes.Replan(Routes.Plan(edge, wood)!, 1, Driving));

        WorldTraveller home = new(Entered: new HashSet<string> { "alder-vale" }), known = new(Entered: new HashSet<string> { "alder-vale", "starpit-plain", "stormwake-hills" });
        var round = Way("alderkeep", "lakespire", home);
        var across = Routes.Replan(round, 10, known)!;
        Assert.True(across.Minutes < round.Minutes - 10 - 100, $"{across.Minutes} of {round.Minutes - 10}");
        Assert.Equal(round.Points.Skip(round.At(10).Next), Routes.Replan(round, 10, home)!.Points);
        // A way once begun isn't asked again which regions were entered.
        var begun = Way("alderkeep", "lakespire", known);
        Assert.Equal(begun.Points.Skip(begun.At(10).Next), Routes.Replan(begun, 10, home)!.Points);
    }

    // ---------------- Who may go where ----------------

    /// <summary>Off the roads only over the regions entered and the two ends' own; along the roads through any.</summary>
    [Fact]
    public void UnknownRegionsAreCrossedOnTheirRoadsAlone()
    {
        static string[] Crossed(WorldRoute way)
        {
            var regions = new HashSet<string>();
            for (var m = 0.0; m < way.Minutes; m = way.PieceAt(m)!.Value.Until)
                regions.Add(World.RegionAt(way.PieceAt(m)!.Value.Middle).Id);
            return [.. regions.Order()];
        }
        WorldRoute On(params string[] entered) => Way("alderkeep", "lakespire", new(Entered: new HashSet<string>(entered)));
        WorldRoute home = On(), all = Way("alderkeep", "lakespire");
        Assert.DoesNotContain("starpit-plain", Crossed(home));
        Assert.Contains("starpit-plain", Crossed(On("starpit-plain", "stormwake-hills")));
        Assert.True(all.Minutes < home.Minutes - 200);
        // The start's and the end's own regions needn't be named, one there isn't changes nothing.
        Assert.Equal(home.Points, On("alder-vale", "mirrormere-basin", "no-such-region").Points);
        Assert.Equal(all.Points, On([.. World.Regions.Select(r => r.Id)]).Points);
    }

    /// <summary>The carriage drives to Nocturne Keep for a vampire alone, and into no water, wood or barred region for anyone.</summary>
    [Fact]
    public void TheCarriageGoesWhereItIsLetIn()
    {
        Assert.Null(Routes.Plan(Places["amberpost"], Places["nocturne-keep"], Driving));
        var way = Routes.Plan(Places["amberpost"], Places["nocturne-keep"], Driving with { Classes = Vampire })!;
        Assert.Null(WorldRoutesOracleTests.Fault(World, way, Places["amberpost"], Places["nocturne-keep"], Driving with { Classes = Vampire }));
        Assert.True(way.Minutes < Way("amberpost", "nocturne-keep").Minutes * 0.7);
        Assert.Null(Routes.Plan(Places["amberpost"], Places["nocturne-keep"], Driving with { Classes = new HashSet<string> { "knight" } }));
        Assert.Null(Routes.Plan(Places["amberpost"], Places["nocturne-keep"], Driving));

        foreach (var (region, x, y) in new[] { ("alder-vale", 300, 250), ("mirrormere-basin", 740, 200), ("cinder-isle", 300, 500) })
            Assert.Null(Routes.Plan(Places["alderkeep"], World.Region(region).ToContinent(new(x, y)), Driving));
        // On foot the wood is no hindrance, the lake is.
        Assert.NotNull(Routes.Plan(Places["alderkeep"], World.Region("alder-vale").ToContinent(new(300, 250))));
        Assert.Null(Routes.Plan(Places["alderkeep"], World.Region("mirrormere-basin").ToContinent(new(740, 200))));
        Assert.Null(Routes.Along(Places["lakespire"], [World.Region("mirrormere-basin").ToContinent(new(740, 200))]));
        Assert.Null(Routes.Along(Places["alderkeep"], [World.Region("alder-vale").ToContinent(new(300, 250))], Driving));
    }

    /// <summary>To and from a road's point just over a border, by the road from a region that wasn't entered: it is the way's end, or its start, and no point of it besides.</summary>
    [Fact]
    public void AWayNamesNoPointTwice()
    {
        var home = Places["alderkeep"];
        var stranger = new WorldTraveller(Entered: new HashSet<string>());
        var ways = 0;
        for (var road = Net.Cells; road < Net.Points.Length; road++)
            foreach (var next in Net.Lines[Net.FirstLine[road - Net.Cells]..Net.FirstLine[road - Net.Cells + 1]])
            {
                WorldPoint at = Net.Points[road], before = Net.Points[next];
                if (World.RegionAt(before) == World.RegionAt(at) || World.RegionAt(before) == World.RegionAt(home))
                    continue;
                foreach (var (from, to) in new[] { (home, at), (at, home) })
                    if (Routes.Plan(from, to, stranger) is { } way)
                    {
                        Assert.Null(WorldRoutesOracleTests.Fault(World, way, from, to, stranger));
                        ways++;
                    }
            }
        Assert.True(ways > 10, $"{ways} ways");
    }

    /// <summary>Whatever helps a traveller along makes their way shorter, and a bonus on rivers alone makes none longer (by more than half a hundredth: another way over the net can be found).</summary>
    [Fact]
    public void ABonusShortensAWay()
    {
        foreach (var (from, to) in new[] { ("alderkeep", "greenwatch"), ("lakespire", "alderkeep"), ("ravenwatch", "westport") })
        {
            double plain = Way(from, to).Minutes, driven = Way(from, to, Driving)?.Minutes ?? double.PositiveInfinity;
            Assert.InRange(Way(from, to, new(new(1))).Minutes, 0, plain * 7 / 7.9);
            Assert.InRange(Way(from, to, new(new(River: 5))).Minutes, 0, plain * 1.005);
            if (driven < double.PositiveInfinity)
                Assert.True(Way(from, to, new(new(2, Carriage: true))).Minutes < driven);
            // Below 0 is none.
            Assert.Equal(plain, Way(from, to, new(new(-3, -3))).Minutes);
        }
    }

    // ---------------- The same answer ----------------

    static readonly (string From, string To)[] Pairs =
        [("alderkeep", "lakespire"), ("lakespire", "alderkeep"), ("dunecross", "nocturne-keep"), ("canopyhold", "lastlight"), ("westport", "ravenwatch"), ("institute-of-magic", "stonefoot"),
         ("emberhaven", "hearth-home"), ("seabridge", "church-of-talos"), ("reedcross", "mirewatch"), ("heartgrove", "rainford"), ("cairnrest", "brackenrise"), ("southwatch", "lastlight")];

    static IEnumerable<WorldTraveller> Travellers => [default, Driving, new(Entered: new HashSet<string>()), new(new(2, 4)), new(new(1, Carriage: true), Vampire), new(new(4))];

    /// <summary>A planner fresh from the start, one that was asked much else, and one asked from several threads at once give the same ways.</summary>
    [Fact]
    public async Task TheAnswerHangsOnNothingAskedBefore()
    {
        var fresh = new WorldRoutes(World);
        var asked = Travellers.SelectMany(t => Pairs.Select(p => (p.From, p.To, Traveller: t))).ToArray();
        var ways = asked.Select(a => fresh.Plan(Places[a.From], Places[a.To], a.Traveller)).ToArray();
        // More travellers than a planner keeps the roads' times of.
        for (var i = 0; i < 12; i++)
            fresh.Plan(Places["alderkeep"], Places["greenwatch"], new(new(0.5 * i)));
        var again = await Task.WhenAll(asked.Select((a, i) => (a, i)).Reverse().Select(x => Task.Run(() => (x.i, Way: fresh.Plan(Places[x.a.From], Places[x.a.To], x.a.Traveller)))));
        foreach (var (i, way) in again)
            Assert.Equal((asked[i], ways[i]?.Minutes, string.Join(' ', ways[i]?.Points ?? [])), (asked[i], way?.Minutes, string.Join(' ', way?.Points ?? [])));
        Assert.True(ways.Count(w => w != null) > 50);
    }

    /// <summary>The regions and the roads between them in the other order, and each region's roads too: the same ways and trips. Two ways as fast are settled by where they lie.</summary>
    [Fact]
    public void TheAnswerHangsOnNoOrderOfTheRecords()
    {
        var turned = With(w =>
        {
            foreach (var (id, region) in WorldDataTests.Committed.Regions)
                w.Write(WorldNames.RegionPath(id), region with { Order = -region.Order, Roads = [.. region.Roads.Reverse()] });
            foreach (var (id, link) in WorldDataTests.Committed.Links)
                w.Write($"{WorldNames.LinksFolder}/{id}", link with { Order = -link.Order, From = link.To, To = link.From });
        });
        Assert.Equal(World.Regions.Select(r => r.Id).Reverse(), turned.Regions.Select(r => r.Id));
        var routes = new WorldRoutes(turned);
        foreach (var traveller in Travellers)
            foreach (var (from, to) in Pairs)
            {
                var (one, other) = (Routes.Plan(Places[from], Places[to], traveller), routes.Plan(Places[from], Places[to], traveller));
                Assert.Equal((from, to, traveller.Bonus, one?.Points.Count), (from, to, traveller.Bonus, other?.Points.Count));
                // A point in the middle between two regions is reckoned from either.
                for (var i = 0; i < one?.Points.Count; i++)
                    Same(one.Points[i], other!.Points[i]);
            }
        foreach (var to in new[] { "greenwatch", "nocturne-keep", "ravenwatch", "westport" })
            Assert.Equal((Routes.Caravan("alderkeep", to)!.Minutes, Routes.Caravan("alderkeep", to)!.Fare), (routes.Caravan("alderkeep", to)!.Minutes, routes.Caravan("alderkeep", to)!.Fare));
    }

    // ---------------- Regions added ----------------

    /// <summary>
    /// A mod's isles over the sea, far past the continent's land: the way there leads over its causeway, on foot, by carriage and by
    /// its caravan, by the records alone, and from the causeway's middle, far from any of the roads' points, both ways.
    /// </summary>
    [Fact]
    public void AModsRegionIsReachedByItsRoad()
    {
        var world = With(WorldModTests.PutOver);
        var routes = new WorldRoutes(world);
        var isles = world.Region("ember-isles");
        var port = WorldRoutesOracleTests.Places(world)["emberport"];
        WorldPoint sands = isles.ToContinent(new(250, 450)), causeway = world.Region("bloodstone-coast").ToContinent(new(900, 830)), landing = isles.ToContinent(new(400, 20));
        // No road of Bloodstone's comes near the causeway: one has to have been there.
        Assert.Null(routes.Plan(Places["amberpost"], port, new(Entered: new HashSet<string>())));
        foreach (var traveller in new[] { default, Driving, new(Entered: new HashSet<string> { "bloodstone-coast" }) })
            foreach (var (from, to) in new[] { (Places["amberpost"], port), (port, Places["amberpost"]), (Places["alderkeep"], sands), (sands, Places["miragehold"]) })
            {
                var way = routes.Plan(from, to, traveller)!;
                Assert.Null(WorldRoutesOracleTests.Fault(world, way, from, to, traveller));
                Assert.Contains(way.Points, p => Distance(p, landing) < 60);
                Assert.Contains(way.Points, p => Distance(p, causeway) < 60);
            }
        // A quarter of the way over, a little beside the road's middle.
        var on = new WorldPoint(causeway.X + (landing.X - causeway.X) * 0.27 + 3, causeway.Y + (landing.Y - causeway.Y) * 0.27);
        double back = Distance(on, causeway) / world.Record.UnitsPerKm / 7 * 60, forth = Distance(on, landing) / world.Record.UnitsPerKm / 7 * 60;
        Assert.Equal(back, routes.Plan(on, causeway)!.Minutes, 0.02 * back);
        Assert.Equal(forth, routes.Plan(on, landing)!.Minutes, 0.02 * forth);
        Assert.True(routes.Plan(on, port)!.Minutes > forth);
        Assert.Equal(back / 2, routes.Plan(causeway, on, Driving)!.Minutes, 0.02 * back);
        // The game's own ways are what they were.
        Assert.Equal(Way("alderkeep", "lakespire").Points, routes.Plan(Places["alderkeep"], Places["lakespire"])!.Points);
    }

    /// <summary>
    /// A region made for the roads' own rules: on its land, roads a gap apart that is just narrow enough and one too wide, a road that begins on another and
    /// one as good as at another's end, and gaps to two places as near; and far out at sea, past any cell of the net, a long road with a tangle beside
    /// it and two roads that end in a settlement for vampires.
    /// </summary>
    static readonly Lazy<(Continent World, ContinentRegion Region, WorldRoutes Routes)> Made = new(() =>
    {
        static WorldPath Road(params (double X, double Y)[] points) =>
            new() { Start = new(points[0].X, points[0].Y), Pieces = [.. points.Skip(1).Select(p => new WorldPathPiece.Line { To = new(p.X, p.Y), Steps = 1 })] };
        var world = With(w =>
        {
            WorldModTests.PutOver(w);
            // Far enough south that the sea to its east is its own too.
            var isles = WorldModTests.Isles;
            w.Write("world/regions/ember-isles", isles with
            {
                Origin = new(3000, 20000), Width = 1600, Height = 1000,
                Places = [.. isles.Places, new() { Id = "red-barn", Name = "Red Barn", At = new(650, 800), Access = new() { Class = "vampire", Zone = "red-barn", Name = "Red Barn" } }, new() { Id = "red-isle", Name = "Red Isle", At = new(3900, 600), Radius = 80, Access = new() { Class = "vampire", Zone = "red-isle", Name = "Red Isle" } }],
                Zones = [new() { Id = "swift-spot", Name = "Swift Spot", Shapes = [new WorldShape.Ellipse { At = new(801, 101), Rx = 0.5, Ry = 0.5 }], Speed = 9 }, .. isles.Zones],
                Roads =
                [
                    Road((60, 300), (150, 300)), Road((340, 300), (420, 300)), Road((640, 300), (700, 300)),
                    Road((100, 600), (200, 600), (300, 600)), Road((200, 600), (200, 530)), Road((60, 750), (240, 640), (420, 750)),
                    Road((100, 950), (200, 950)), Road((200.2, 950), (300, 950)),
                    Road((1000, 720), (1200, 600), (1400, 720)), Road((1000, 150), (1200, 400), (1400, 150)), Road((1200, 500), (1230, 500)),
                    Road((1420, 980), (1300, 900), (1450, 860)), Road((980, 980), (1100, 900), (950, 860)), Road((1200, 900), (1200, 920)),
                    Road((2800, 100), (3000, 300), (3000, 7700), (2800, 7900)),
                    new() { Start = new(3250, 3900), Pieces = [new WorldPathPiece.Quadratic { Control = new(3350, 4000), To = new(3250, 4100) }] },
                    Road((3780, 300), (3850, 600)), Road((3950, 600), (4020, 300)), Road((650, 800), (700, 800)), Road((10, 450), (10, 530)),
                    // From the woods over a gap to the sands.
                    Road((640, 440), (640, 420)),
                ],
            });
            // A region beside it, on the same land, without a road; one of the first's leads by 14 units from the border.
            w.Write("world/regions/west-isles", isles with { Name = "West Isles", Order = 501, Origin = new(2440, 20000), Width = 400, Height = 1000, Places = [], Roads = [] });
            w.Write("world/land/ember-isles", new WorldLand { X0 = 2900, Y0 = 19900, Step = 20, Unit = 4, Columns = 170, Rows = 90, Cells = [.. Enumerable.Repeat((byte)187, 170 * 90)] });
        });
        return (world, world.Region("ember-isles"), new(world));
    });

    /// <summary>Whether the made region's road graph has a line between the points at two places of it.</summary>
    static bool Joined(WorldRoutesRoads roads, WorldPoint a, WorldPoint b)
    {
        int Of(WorldPoint local) => Enumerable.Range(0, roads.Points.Count).Single(i => Distance(roads.Points[i], Made.Value.Region.ToContinent(local)) < 1e-6);
        int one = Of(a), other = Of(b);
        Assert.Equal(roads.Edges[one].Contains(other), roads.Edges[other].Contains(one));
        return roads.Edges[one].Contains(other);
    }

    /// <summary>A road's end goes on over a gap to the nearest point of another road less than 280 units off: never to where it stands already, and of two as near to the more northern, then the more western.</summary>
    [Fact]
    public void ARoadsEndGoesOnToTheNearestRoad()
    {
        var roads = new WorldRoutesRoads(Made.Value.World);
        // 266 units and 308.
        Assert.True(Joined(roads, new(150, 300), new(340, 300)));
        Assert.False(Joined(roads, new(420, 300), new(640, 300)));
        // Beginning on another road it goes on to the next.
        Assert.True(Joined(roads, new(200, 600), new(240, 640)));
        // Less than a unit apart, but two places.
        Assert.True(Joined(roads, new(200, 950), new(200.2, 950)));
        // The southern and the eastern road come first in the record.
        Assert.True(Joined(roads, new(1200, 500), new(1200, 400)));
        Assert.False(Joined(roads, new(1200, 500), new(1200, 600)));
        Assert.True(Joined(roads, new(1200, 900), new(1100, 900)));
        Assert.False(Joined(roads, new(1200, 900), new(1300, 900)));
    }

    /// <summary>The net has the land a picture shows past every region's reach, and the grounds no cell's middle lies on.</summary>
    [Fact]
    public void TheNetHasAllLandAndEveryGround()
    {
        var net = Made.Value.Routes.Net;
        var (last, there) = (Made.Value.Region.ToContinent(new(1600, 500)), new WorldPoint(6240.5, 20672.5));
        Assert.True(there.X - last.X > World.Record.Reach * World.Record.Scale);
        Assert.Contains(there, net.CellsRound(there, 0).Select(c => net.Points[c]));
        Assert.Contains((ContinentTerrain.Land, 9.0), net.Grounds);
        Assert.DoesNotContain((ContinentTerrain.Land, 9.0), Enumerable.Range(0, net.Cells).Select(c => net.Grounds[net.Ground[c]]));
    }

    /// <summary>From the middle of a long road at sea, a little beside it, one gets to both its ends though two dozen points of another road, over the water, are nearer.</summary>
    [Fact]
    public void ARoadOneStandsOnIsKnownHoweverFarItsEnds()
    {
        var (world, region, routes) = Made.Value;
        var on = region.ToContinent(new(3002, 4000));
        Assert.Empty(routes.Net.CellsRound(on, 3));
        foreach (var traveller in new[] { default, Driving })
            foreach (var y in new[] { 100, 7900 })
            {
                var end = region.ToContinent(new(2800, y));
                Assert.True(Distance(on, end) > WorldRoutesShortest.Farthest);
                foreach (var (a, b) in new[] { (on, end), (end, on) })
                {
                    var way = routes.Plan(a, b, traveller);
                    Assert.True(way != null, $"{y}: {a} to {b}");
                    Assert.Null(WorldRoutesOracleTests.Fault(world, way, a, b, traveller));
                    // By the bend on that side, not by the other.
                    Assert.Equal(routes.Along(a, [region.ToContinent(new(3000, y == 100 ? 300 : 7700)), b], traveller)!.Minutes, way.Minutes, 1e-6);
                }
            }
        Assert.Null(routes.Plan(on, region.ToContinent(new(3250, 3900))));

        // Along it one goes straight, not by one of its ends, farther than the old game looked across country too.
        WorldPoint north = region.ToContinent(new(3002, 350)), south = region.ToContinent(new(3002, 7650));
        Assert.True(Distance(north, south) > WorldRoutesShortest.Farthest);
        Assert.Equal(routes.Along(north, [south])!.Minutes, routes.Plan(north, south)!.Minutes);
    }

    /// <summary>Through a settlement for vampires no road goes through: across it the carriage takes a vampire, and no one else; on foot everyone gets by.</summary>
    [Fact]
    public void TheCarriageCrossesASettlementForThoseItLetsIn()
    {
        var (world, region, routes) = Made.Value;
        WorldPoint from = region.ToContinent(new(3780, 300)), to = region.ToContinent(new(4020, 300));
        Assert.Empty(routes.Net.CellsRound(region.ToContinent(new(3900, 600)), 3));
        Assert.Null(routes.Plan(from, to, Driving));
        Assert.Null(routes.Plan(from, to, Driving with { Classes = new HashSet<string> { "knight" } }));
        var way = routes.Plan(from, to, Driving with { Classes = Vampire })!;
        Assert.Null(WorldRoutesOracleTests.Fault(world, way, from, to, Driving with { Classes = Vampire }));
        Assert.True(way.Minutes < routes.Plan(from, to)!.Minutes);

        // The ground there hangs together, for there is someone who can drive over it.
        int Of(WorldPoint at) => Enumerable.Range(routes.Net.Cells, routes.Net.Points.Length - routes.Net.Cells).Single(i => Distance(routes.Net.Points[i], at) < 1e-6);
        Assert.Equal(routes.Net.AreaOf(Of(from), carriage: true), routes.Net.AreaOf(Of(to), carriage: true));

        // Beside such a settlement's road on land the steps off it are marked too, to be asked for each traveller.
        var barn = Of(region.ToContinent(new(650, 800)));
        var joins = routes.Net.Joins[routes.Net.FirstJoin[barn]..routes.Net.FirstJoin[barn + 1]];
        Assert.All(joins, j => Assert.Equal(1, j & 1));
        Assert.Contains(joins, j => world.GroundAt(routes.Net.Points[j >> 1]) is { Terrain: ContinentTerrain.Land, CarriageRefusal: not null });

        // Off every road there, on the settlement's own ground, one still gets onto them.
        var beside = region.ToContinent(new(3900, 660));
        Assert.Null(WorldRoutesOracleTests.Fault(world, routes.Plan(beside, from)!, beside, from, default));
        Assert.Null(WorldRoutesOracleTests.Fault(world, routes.Plan(to, beside)!, to, beside, default));
    }

    /// <summary>On a shore too narrow for the cells beside it to be gone to straight there is still a way, there and back.</summary>
    [Theory]
    [InlineData(-4553.543217737946, 4247.77173821245, false)]
    [InlineData(3159.0514011490413, 5516.65747981363, false)]
    [InlineData(1779.7452610823075, 450.95184093851276, true)]
    public void FromANarrowShoreThereIsAWay(double x, double y, bool carriage)
    {
        var (shore, home, traveller) = (new WorldPoint(x, y), Places["alderkeep"], carriage ? Driving : default);
        Assert.DoesNotContain(Net.CellsRound(shore, 1), c => Routes.Along(shore, [Net.Points[c]], traveller) != null);
        Assert.Null(WorldRoutesOracleTests.Fault(World, Routes.Plan(shore, home, traveller)!, shore, home, traveller));
        Assert.Null(WorldRoutesOracleTests.Fault(World, Routes.Plan(home, shore, traveller)!, home, shore, traveller));
    }

    /// <summary>Two places the net knows no way between, for the neck of land is narrower than its cells, are still gone between where the straight line can be.</summary>
    [Fact]
    public void OverANarrowNeckOneGoesStraight()
    {
        var (necks, apart) = (0, 0);
        foreach (var traveller in new[] { default, Driving })
        {
            int Area(int cell) => Net.AreaOf(cell, traveller.Bonus.Carriage);
            for (var cell = 0; cell < Net.Cells; cell++)
                foreach (var other in Net.CellsRound(Net.Points[cell], 3).Where(c => Area(c) != Area(cell)))
                    if (WorldRoute.Passes(World.GroundAt(Net.Points[other]), traveller.Bonus) && Routes.Along(Net.Points[cell], [Net.Points[other]], traveller) is { } straight)
                    {
                        Assert.True(Routes.Plan(Net.Points[cell], Net.Points[other], traveller) is { } way && way.Minutes <= straight.Minutes, $"{Net.Points[cell]} to {Net.Points[other]}");
                        necks++;
                        IEnumerable<int> Round(int middle) => Net.CellsRound(Net.Points[middle], 1).Where(c => Routes.Along(Net.Points[middle], [Net.Points[c]], traveller) != null).Select(Area);
                        apart += Round(cell).Intersect(Round(other)).Any() ? 0 : 1;
                    }
        }
        Assert.True(apart > 0, $"{necks} necks, {apart} with nothing in common on either side");
    }

    /// <summary>No way ends where one can't stand, though the last piece's middle is ground: a step into the sea, or by carriage into a wood.</summary>
    [Fact]
    public void NoWayEndsWhereOneCantStand()
    {
        var ends = 0;
        foreach (var traveller in new[] { default, Driving })
            for (var i = 0; i < 400; i++)
            {
                // From a cell towards the first ground that is closed, found to a thousandth of a unit, and a tenth past it.
                WorldPoint from = Net.Points[i * 173 % Net.Cells];
                bool Closed(double x) => World.GroundAt(new(x, from.Y), traveller.Bonus) is var ground && (!ground.Passable || traveller.Bonus.Carriage && ground.CarriageRefusal != null);
                if (Closed(from.X) || Enumerable.Range(1, 60).Select(k => from.X + 5.0 * k).FirstOrDefault(Closed) is var past && past == 0)
                    continue;
                for (var open = past - 5; past - open > 0.001;)
                    if ((open + past) / 2 is var half && Closed(half)) past = half; else open = half;
                var end = new WorldPoint(past + 0.1, from.Y);
                if (!Closed(end.X))
                    continue;
                Assert.Null(Routes.Plan(from, end, traveller));
                ends += Routes.Along(from, [end], traveller) != null ? 1 : 0;
            }
        Assert.True(ends > 20, $"{ends} whose last piece could be gone");
    }

    /// <summary>
    /// The old game's search across country, asked itself (<c>landPath</c>, <c>world-engine.js</c>, which exports it to no one; GM4 step B2): the points it names, where the
    /// order of its queue decides between ways as short. (1,500 such ways were the same, point for point.)
    /// </summary>
    [Theory]
    [InlineData(1216.5, -3103.5, 221.5, -2623.5, 189.5, -2617.5)]
    [InlineData(-1343.5, 2912.5, -1055.5, 3328.5, -1058.5, 3359.5)]
    [InlineData(2848.5, 640.5, 3616.5, 1184.5, 3694.5, 1211.5)]
    public void AcrossCountryTheOldSearchTakesTheOldWay(double fromX, double fromY, double viaX, double viaY, double toX, double toY) =>
        Assert.Equal([new(viaX, viaY), new(toX, toY)], WorldRoutesShortest.Find(World, new(fromX, fromY), new(toX, toY), new(World, Net, default, null), null)!);

    /// <summary>
    /// On ground as it comes, up to 4,800 units apart, no way is slower than the old game's across country (which its own bounds hid at times), whether or not
    /// the end's place on its grid is land.
    /// </summary>
    [Fact]
    public void NoWayIsSlowerThanTheOldOneAcrossCountry()
    {
        var random = new System.Random(41);
        var going = new WorldRoutesGoing(World, Net, default, null);
        int far = 0, drowned = 0;
        for (var i = 0; i < 400; i++)
        {
            WorldPoint from = Net.Points[random.Next(Net.Cells)], to = Net.Points[random.Next(Net.Cells)];
            // Every other end on a shore, a little beside a cell that has no step to one side.
            if (i % 2 == 1)
            {
                var shore = random.Next(Net.Cells);
                while (Enumerable.Range(shore * WorldRoutesNet.Ways, 8).All(step => Net.Steps[step] >= 0))
                    shore = (shore + 1) % Net.Cells;
                to = new(Net.Points[shore].X + random.NextDouble() * 60 - 30, Net.Points[shore].Y + random.NextDouble() * 60 - 30);
            }
            if (Distance(from, to) > WorldRoutesShortest.Farthest || !World.GroundAt(to).Passable || going.Passes(from, to, null) || WorldRoutesShortest.Find(World, from, to, going, null) is not { } old)
                continue;
            var minutes = going.Minutes(from, WorldRoutesLines.Across(old), null);
            if (minutes < double.PositiveInfinity)
                Assert.True(Routes.Plan(from, to)!.Minutes <= minutes + 1e-6, $"{from} to {to}: {Routes.Plan(from, to)!.Minutes} minutes, {minutes} across country");
            far += Distance(from, to) > WorldRoutesShortest.Farthest / 2 ? 1 : 0;
            double x0 = Math.Min(from.X, to.X) - 2400, y0 = Math.Min(from.Y, to.Y) - 2400;
            drowned += World.GroundAt(new(x0 + Math.Round((to.X - x0) / 32, MidpointRounding.AwayFromZero) * 32, y0 + Math.Round((to.Y - y0) / 32, MidpointRounding.AwayFromZero) * 32)).Passable ? 0 : 1;
        }
        Assert.True(far > 20 && drowned > 0, $"{far} far, {drowned} whose end's cell is water");
    }

    /// <summary>
    /// The three new regions as drafted (A6): the carriage's way from Canopyhold and from Southwatch to Lastlight, which the old planner lost there
    /// (62.2 and 67.5 hours), and no journey slower than without the three; the Low City's road for the caravans (GM4-50).
    /// </summary>
    [Fact]
    public void TheNewRegionsMakeNoJourneySlower()
    {
        var world = ContinentNewRegionTests.Drafted;
        var routes = new WorldRoutes(world);
        Assert.InRange(routes.Plan(Places["canopyhold"], Places["lastlight"], Driving)!.Minutes / 60, 40, 49.7);
        Assert.InRange(routes.Plan(Places["southwatch"], Places["lastlight"], Driving)!.Minutes / 60, 40, 49.8);
        foreach (var traveller in new[] { default, Driving })
            foreach (var (from, to) in Pairs)
                if (Routes.Plan(Places[from], Places[to], traveller) is { } was)
                {
                    var way = routes.Plan(Places[from], Places[to], traveller)!;
                    Assert.Null(WorldRoutesOracleTests.Fault(world, way, Places[from], Places[to], traveller));
                    // Their ground is slower in parts than the empty regions' was, which nobody will have walked.
                    if (!Crosses(was))
                        Assert.True(way.Minutes <= was.Minutes * 1.01, $"{from} to {to}: {way.Minutes} minutes, {was.Minutes} without them");
                }
        Assert.Equal((1302, 264), ((int)Math.Round(Routes.Caravan("canopyhold", "ravenwatch")!.Km), (int)Math.Round(routes.Caravan("canopyhold", "ravenwatch")!.Km)));
        string[] cities = [.. World.Regions.SelectMany(r => r.Record.Places).Where(p => p.Kind == WorldNames.CastleCity).Select(p => p.Id)];
        var shorter = cities.SelectMany((a, i) => cities.Skip(i + 1).Select(b => (a, b))).Count(p => routes.Caravan(p.a, p.b)!.Fare < Routes.Caravan(p.a, p.b)!.Fare);
        Assert.Equal((11, 10), (cities.Length, shorter));

        static bool Crosses(WorldRoute way)
        {
            for (var m = 0.0; m < way.Minutes; m = way.PieceAt(m)!.Value.Until)
                if (World.RegionAt(way.PieceAt(m)!.Value.Middle).Record.Uncharted)
                    return true;
            return false;
        }
    }

    // ---------------- The net ----------------

    static WorldRoutesNet Net => Routes.Net;

    /// <summary>Whether one can walk and drive from one point to another and back (or may, where a settlement lets in only some), and the regions on the way, by the ground of every piece.</summary>
    static (bool Walk, bool Drive, HashSet<int> Regions) Open(WorldPoint a, WorldPoint b)
    {
        var (walk, drive, closed, regions) = (true, true, false, new HashSet<int>());
        foreach (var (from, to) in new[] { (a, b), (b, a) })
            for (double along = 0, length = Distance(a, b); along < length - 1e-8; along += 5)
            {
                var middle = (along + Math.Min(5, length - along) / 2) / length;
                var ground = World.GroundAt(new(from.X + (to.X - from.X) * middle, from.Y + (to.Y - from.Y) * middle));
                walk &= ground.Passable;
                drive &= ground.CarriageRefusal == null;
                closed |= ground.Place?.Access != null;
                regions.Add(ground.Region.Index);
            }
        return (walk, drive || closed, regions);
    }

    /// <summary>The net has every cell whose middle is land, and a step wherever one can walk it both ways, marked where the carriage can drive it.</summary>
    [Fact]
    public void TheNetsStepsAreWhereOneCanWalk()
    {
        const int size = 32;
        var cells = new Dictionary<(int X, int Y), int>();
        for (var y = -8000; y <= 12000; y += size)
            for (var x = -8000; x <= 12000; x += size)
                if (World.GroundAt(new(x + 0.5, y + 0.5)).Passable)
                    cells.Add((x / size, y / size), cells.Count);
        Assert.Equal(cells.Count, Net.Cells);
        var (steps, driven, corners) = (0, 0, 0);
        // The ground near Nocturne Keep, within its 32 units and the longest step, is asked for each traveller: there a step may be marked that no one can drive.
        bool Near(WorldPoint at) => Distance(at, Places["nocturne-keep"]) <= 32 * 1.4 + size * Math.Sqrt(5);
        void Marked(int from, bool near, Dictionary<int, bool> expected, Dictionary<int, bool> found)
        {
            Assert.Equal(expected.Keys.Order(), found.Keys.Order());
            foreach (var (to, drive) in expected)
                Assert.True(drive == found[to] || near && found[to], $"{Net.Points[from]} to {Net.Points[to]}: {drive}, marked {found[to]}");
        }
        foreach (var ((x, y), cell) in cells.Where(c => c.Value % 29 == 0 || Net.Special[c.Value] != 0))
        {
            Assert.Equal(new WorldPoint(x * size + 0.5, y * size + 0.5), Net.Points[cell]);
            var ground = World.GroundAt(Net.Points[cell]);
            Assert.Equal((ground.Terrain, ground.Region.Index), (Net.Grounds[Net.Ground[cell]].Terrain, (int)Net.Region[cell]));
            if (ground.Terrain == ContinentTerrain.Land)
                Assert.Equal(ground.Speed, Net.Grounds[Net.Ground[cell]].Speed);
            Assert.Equal(Near(Net.Points[cell]), (Net.Special[cell] & WorldRoutesNet.Access) != 0);
            (bool Walk, bool Drive) To(int fromX, int fromY, int toX, int toY) =>
                cells.TryGetValue((fromX, fromY), out var a) && cells.TryGetValue((toX, toY), out var b) && Open(Net.Points[a], Net.Points[b]) is { Walk: true } way ? (true, way.Drive) : default;
            var expected = new Dictionary<int, bool>();
            var third = false;
            for (var dy = -2; dy <= 2; dy++)
                for (var dx = -2; dx <= 2; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) is var far && (far == 0 || far == 2 && Math.Abs(dx) + Math.Abs(dy) != 3) || To(x, y, x + dx, y + dy) is not { Walk: true } way)
                        continue;
                    var to = cells[(x + dx, y + dy)];
                    third |= Open(Net.Points[cell], Net.Points[to]).Regions.Any(r => r != Net.Region[cell] && r != Net.Region[to]);
                    if (far == 2)
                    {
                        // The two cells a knight's move goes between: beside it and across.
                        (int X, int Y) one = Math.Abs(dx) == 2 ? (x + dx / 2, y) : (x, y + dy / 2), other = Math.Abs(dx) == 2 ? (x + dx / 2, y + dy) : (x + dx, y + dy / 2);
                        var sides = new[] { To(x, y, one.X, one.Y), To(x, y, other.X, other.Y), To(x + dx, y + dy, one.X, one.Y), To(x + dx, y + dy, other.X, other.Y) };
                        if (!sides.All(s => s.Walk))
                            continue;
                        way.Drive &= sides.All(s => s.Drive);
                    }
                    expected.Add(to, way.Drive);
                }
            var found = Enumerable.Range(cell * WorldRoutesNet.Ways, WorldRoutesNet.Ways).Select(i => Net.Steps[i]).Where(s => s >= 0).ToDictionary(s => s >> 1, s => (s & 1) == 1);
            Marked(cell, Near(Net.Points[cell]), expected, found);
            Assert.True(!third || (Net.Special[cell] & WorldRoutesNet.Corner) != 0, $"a step from {Net.Points[cell]} crosses a third region");
            steps += found.Count;
            driven += found.Count(f => f.Value);
            corners += third ? 1 : 0;
        }
        Assert.True(steps > 30_000 && driven > 10_000 && driven < steps && corners > 5, $"{steps} steps, {driven} driven, {corners} corners");
        Assert.Equal(cells.Values.Count(c => Near(Net.Points[c])), Net.Special.Count(s => (s & WorldRoutesNet.Access) != 0));

        // The roads' points with the cells round them, from both.
        Dictionary<int, bool> JoinsOf(int point) => Net.Joins[Net.FirstJoin[point]..Net.FirstJoin[point + 1]].ToDictionary(j => j >> 1, j => (j & 1) == 1);
        for (var road = Net.Cells; road < Net.Points.Length; road++)
        {
            var at = Net.Points[road];
            if (road % 7 != 0 && !Near(at))
                continue;
            int column = (int)Math.Round((at.X - 0.5) / size), row = (int)Math.Round((at.Y - 0.5) / size);
            var expected = new Dictionary<int, bool>();
            for (var y = row - 1; y <= row + 1; y++)
                for (var x = column - 1; x <= column + 1; x++)
                    if (cells.TryGetValue((x, y), out var cell) && Open(at, Net.Points[cell]) is { Walk: true } way)
                        expected.Add(cell, way.Drive);
            var found = JoinsOf(road);
            Marked(road, Near(at), expected, found);
            foreach (var (cell, drive) in found)
                Assert.Equal(drive, JoinsOf(cell)[road]);
        }
    }

    /// <summary>What the search finds is the fastest way over the net: no slower than the plainest search, point after point by its minutes, finds.</summary>
    [Fact]
    public void TheSearchFindsTheNetsFastestWay()
    {
        var search = new WorldRoutesSearch(Net);
        foreach (var (from, to, traveller) in new (string, string, WorldTraveller)[]
            { ("alderkeep", "lakespire", default), ("dunecross", "nocturne-keep", default), ("canopyhold", "lastlight", Driving), ("amberpost", "stonefoot", new(new(1, 6))), ("westport", "seabridge", new(new(3, Carriage: true))),
              ("alderkeep", "lakespire", new(Entered: new HashSet<string> { "stormwake-hills" })), ("heartgrove", "reedcross", new(Entered: new HashSet<string> { "verdigris-jungle", "saffron-expanse", "deep-desert" })) })
        {
            var going = new WorldRoutesGoing(World, Net, traveller.Bonus, traveller.Classes);
            var regions = traveller.Entered is { } entered ? World.Regions.Select(r => entered.Contains(r.Id) || r == World.RegionAt(Places[from]) || r == World.RegionAt(Places[to])).ToArray() : null;
            var by = traveller.Bonus.Carriage ? 1 : 0;
            // From any of the cells round the one to any round the other, each with minutes of its own past the least there can be, the nearest with the most.
            List<(int Point, double Minutes)> Round(string place) =>
                [.. Net.CellsRound(Places[place], 1).OrderByDescending(c => Distance(Net.Points[c], Places[place])).Select((c, i) => (c, Distance(Net.Points[c], Places[place]) * going.Least + 5.3 * i))];
            List<(int Point, double Minutes)> starts = Round(from), ends = Round(to);
            double Straight(int a, int b) => Distance(Net.Points[a], Net.Points[b]);
            double Pace(int cell) => 60 / World.Record.UnitsPerKm / ContinentRegion.SpeedOn(Net.Grounds[Net.Ground[cell]].Terrain, Net.Grounds[Net.Ground[cell]].Speed, traveller.Bonus, World.Record);
            // Every point one gets to from another, with the minutes.
            IEnumerable<(int To, double Minutes)> From(int at)
            {
                bool Barred(int cell) => regions != null && !regions[Net.Region[cell]];
                // Where a step may touch a third region, or a settlement not everyone may enter, it is walked for itself.
                bool Asked(int cell) => (Net.Special[cell] & WorldRoutesNet.Access) != 0 || regions != null && Net.Special[cell] != 0;
                if (at < Net.Cells)
                    for (var way = 0; way < WorldRoutesNet.Ways; way++)
                        if (Net.Steps[at * WorldRoutesNet.Ways + way] is >= 0 and var step && (step & by) == by && !Barred(step >> 1))
                        {
                            var there = step >> 1;
                            WorldPoint a = Net.Points[at], b = Net.Points[there];
                            var paces = (Pace(at) + Pace(there)) / 2;
                            if (Straight(at, there) > 60)
                            {
                                // The two cells between: those nearest to its middle.
                                WorldPoint middle = new((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                                var between = Net.CellsRound(a, 1).OrderBy(c => Distance(Net.Points[c], middle)).Take(2).ToArray();
                                paces = (paces + (Pace(between[0]) + Pace(between[1])) / 2) / 2;
                            }
                            yield return (there, Asked(at) ? going.Minutes(a, b, regions) : Straight(at, there) * paces);
                        }
                for (var k = Net.FirstJoin[at]; k < Net.FirstJoin[at + 1]; k++)
                    if (Net.Joins[k] >> 1 is var joined && Math.Min(at, joined) is var cell && (Net.Joins[k] & by) == by && !Barred(cell))
                        yield return (joined, Asked(cell) ? going.Minutes(Net.Points[at], Net.Points[joined], regions) : Straight(at, joined) * Pace(cell));
                if (at >= Net.Cells)
                    for (var k = Net.FirstLine[at - Net.Cells]; k < Net.FirstLine[at - Net.Cells + 1]; k++)
                        yield return (Net.Lines[k], going.Minutes(Net.Points[at], Net.Points[Net.Lines[k]], null));
            }
            var best = starts.ToDictionary(s => s.Point, s => s.Minutes);
            var open = new PriorityQueue<int, double>(starts);
            var done = new HashSet<int>();
            var least = double.PositiveInfinity;
            while (open.TryDequeue(out var at, out var sofar) && sofar < least)
                if (done.Add(at))
                {
                    least = Math.Min(least, best[at] + ends.Where(e => e.Point == at).Select(e => e.Minutes).FirstOrDefault(double.PositiveInfinity));
                    foreach (var (next, minutes) in From(at))
                        if (minutes < double.PositiveInfinity && best[at] + minutes < best.GetValueOrDefault(next, double.PositiveInfinity))
                            open.Enqueue(next, best[next] = best[at] + minutes);
                }

            var found = search.Find(Places[to], starts, ends, going, regions, overLand: true);
            Assert.True(found != null && least < double.PositiveInfinity, $"{from} to {to}: {found?.Count} points, {least} minutes");
            var taken = starts.Single(s => s.Point == found[0]).Minutes + ends.Single(e => e.Point == found[^1]).Minutes
                + found.Zip(found.Skip(1)).Sum(s => From(s.First).Where(n => n.To == s.Second).Min(n => n.Minutes));
            Assert.Equal(least, taken, 1e-6);

            // Along the roads alone, no cell.
            int road = Net.RoadsOf(World.RegionAt(Places[from]))[0], last = Net.RoadsOf(World.RegionAt(Places[to]))[^1];
            var roads = search.Find(Net.Points[last], [(road, 0)], [(last, 0)], going, regions, overLand: false);
            Assert.All(roads ?? [], p => Assert.True(p >= Net.Cells));
        }
    }

    /// <summary>
    /// Where a step touches a third region the traveller hasn't entered, or a settlement that doesn't let them in, the search takes none that can't be gone:
    /// round every corner of three regions with the other two entered, and round Nocturne Keep by carriage.
    /// </summary>
    [Fact]
    public void TheSearchTakesNoStepThatIsClosed()
    {
        // The ways found between two points of a net, none with a step the traveller can't go, and how many of the pairs can't be gone straight.
        static (int Ways, int Closed) Tried(WorldRoutesNet net, WorldRoutesGoing going, IEnumerable<(int From, int To, bool[]? Regions)> pairs)
        {
            var search = new WorldRoutesSearch(net);
            int ways = 0, closed = 0;
            foreach (var (from, to, regions) in pairs)
            {
                closed += going.Passes(net.Points[from], net.Points[to], regions) ? 0 : 1;
                if (search.Find(net.Points[to], [(from, 0)], [(to, 0)], going, regions, overLand: true) is not { } way)
                    continue;
                ways++;
                for (var i = 1; i < way.Count; i++)
                    Assert.True(going.Passes(net.Points[way[i - 1]], net.Points[way[i]], way[i - 1] >= net.Cells && way[i] >= net.Cells ? null : regions), $"{net.Points[from]} to {net.Points[to]}: {net.Points[way[i - 1]]} to {net.Points[way[i]]}");
            }
            return (ways, closed);
        }

        var (ways, closed) = Tried(Net, new(World, Net, default, null), 
            Enumerable.Range(0, Net.Cells).Where(c => (Net.Special[c] & WorldRoutesNet.Corner) != 0)
                .SelectMany(c => Enumerable.Range(c * WorldRoutesNet.Ways, WorldRoutesNet.Ways).Select(way => (Cell: c, To: Net.Steps[way] >> 1)))
                .Where(s => s.To >= 0 && Net.Region[s.Cell] != Net.Region[s.To])
                .Select(s => (s.Cell, s.To, (bool[]?)[.. World.Regions.Select(r => r.Index == Net.Region[s.Cell] || r.Index == Net.Region[s.To])])));
        Assert.True(ways > 20 && closed > 5, $"{ways} ways round the corners, {closed} closed straight on");

        int[] round = [.. Enumerable.Range(0, Net.Cells).Where(c => (Net.Special[c] & WorldRoutesNet.Access) != 0)];
        (int Ways, int Closed) Round(IReadOnlySet<string>? classes) => Tried(Net, new(World, Net, Driving.Bonus, classes), round.Select((c, i) => (c, round[(i * 7 + 3) % round.Length], (bool[]?)null)));
        (ways, closed) = Round(null);
        Assert.True(ways > 10 && closed > 5 && Round(Vampire).Ways > ways, $"{ways} ways round the Keep, {closed} closed straight on, {Round(Vampire).Ways} for a vampire");

        // Between a road's point and a cell over the border beside it, with the cell's side entered alone.
        var (world, _, routes) = Made.Value;
        var net = routes.Net;
        var beside = Enumerable.Range(net.Cells, net.Points.Length - net.Cells)
            .SelectMany(road => net.Joins[net.FirstJoin[road]..net.FirstJoin[road + 1]].Select(join => (Road: road, Cell: join >> 1)))
            .Where(b => world.Regions[net.Region[b.Cell]] != world.RegionAt(net.Points[b.Road])).ToArray();
        bool[] Entered(int cell) => [.. world.Regions.Select(r => r.Index == net.Region[cell])];
        (ways, closed) = Tried(net, new(world, net, default, null), beside.SelectMany(b => new (int, int, bool[]?)[] { (b.Road, b.Cell, Entered(b.Cell)), (b.Cell, b.Road, Entered(b.Cell)) }));
        Assert.True(ways > 20 && closed > 5, $"{ways} ways over the border, {closed} closed straight on");
    }

    /// <summary>A road's line has its minutes from the point it leaves, whichever way it was met first: over a gap where the ground changes the way back's differ.</summary>
    [Fact]
    public void ARoadsLineHasItsMinutesFromWhereItBegins()
    {
        var other = 0;
        foreach (var (world, net) in new[] { (World, Net), (Made.Value.World, Made.Value.Routes.Net) })
        {
            var going = new WorldRoutesGoing(world, net, default, null);
            for (var road = net.Cells; road < net.Points.Length; road++)
                for (var line = net.FirstLine[road - net.Cells]; line < net.FirstLine[road - net.Cells + 1]; line++)
                {
                    WorldPoint from = net.Points[road], to = net.Points[net.Lines[line]];
                    var minutes = going.Minutes(from, to, null);
                    Assert.Equal(minutes, going.Line(road, line));
                    Assert.Equal(minutes, going.Line(road, line));
                    other += Math.Abs(minutes - going.Minutes(to, from, null)) > 1e-3 ? 1 : 0;
                }
        }
        Assert.True(other > 0, "no line is another the way back");
    }

    /// <summary>Of two ends as near the search takes the more northern, and of two as far north the more western.</summary>
    [Fact]
    public void OfTwoWaysAsFastTheNorthernIsTaken()
    {
        var net = Made.Value.Routes.Net;
        var search = new WorldRoutesSearch(net);
        var going = new WorldRoutesGoing(Made.Value.World, net, default, null);
        var middle = Made.Value.Region.ToContinent(new(600, 850));
        int At(int x, int y) => Assert.Single(net.CellsRound(new(middle.X + x * WorldRoutesNet.Cell, middle.Y + y * WorldRoutesNet.Cell), 0));
        foreach (var (one, other, towards) in new[] { ((3, -1), (3, 1), (3, 0)), ((-1, 3), (1, 3), (0, 3)), ((-3, -1), (-3, 1), (-3, 0)), ((-1, -3), (1, -3), (0, -3)) })
            foreach (var turned in new[] { false, true })
            {
                int first = At(one.Item1, one.Item2), second = At(other.Item1, other.Item2);
                List<(int, double)> ends = turned ? [(second, 1), (first, 1)] : [(first, 1), (second, 1)];
                Assert.Equal(first, search.Find(net.Points[At(towards.Item1, towards.Item2)], [(At(0, 0), 0)], ends, going, null, overLand: true)![^1]);
            }
    }

    // ---------------- Pulling straight ----------------

    /// <summary>A way over the net pulled straight has no point left that it is faster without, but on the roads, and is no slower than before.</summary>
    [Fact]
    public void APulledWayHasNoPointItIsFasterWithout()
    {
        var search = new WorldRoutesSearch(Net);
        var tried = 0;
        foreach (var traveller in new[] { default, Driving })
        {
            var going = new WorldRoutesGoing(World, Net, traveller.Bonus, null);
            foreach (var (from, to) in Pairs)
            {
                int start = Net.CellsRound(Places[from], 0).First(), end = Net.CellsRound(Places[to], 0).First();
                if (search.Find(Net.Points[end], [(start, 0)], [(end, 0)], going, null, overLand: true) is not { } found)
                    continue;
                var lines = new WorldRoutesLines([.. found.Skip(1).Select(p => Net.Points[p])], [.. found.Zip(found.Skip(1), (a, b) => a >= Net.Cells && b >= Net.Cells)]);
                var pulled = lines.Pulled(Net.Points[start], going, null);
                Assert.True(going.Minutes(Net.Points[start], pulled, null) <= going.Minutes(Net.Points[start], lines, null) + 1e-6);
                Assert.Equal(Net.Points[end], pulled.Points[^1]);
                var here = Net.Points[start];
                for (var i = 0; i + 1 < pulled.Points.Count; here = pulled.Points[i++])
                    if (!(pulled.Road[i] && pulled.Road[i + 1]))
                    {
                        var straight = going.Minutes(here, pulled.Points[i + 1], null);
                        Assert.True(straight >= going.Minutes(here, pulled.Points[i], null) + going.Minutes(pulled.Points[i], pulled.Points[i + 1], null) - 1e-8, $"{from} to {to}: without {pulled.Points[i]} it is faster");
                        tried++;
                    }
            }
        }
        Assert.True(tried > 100, $"{tried} points");
    }

    /// <summary>Points that are the one before them are dropped; a way still ends just where it should, to the last digit.</summary>
    [Fact]
    public void AWayWithoutItsDoubledPointsEndsWhereItDid()
    {
        WorldPoint start = new(10, 10), bend = new(50, 10), end = new(50, 90), almost = new(50, 90.00000001);
        var way = new WorldRoutesLines([start, bend, bend, almost, end], [false, true, false, true, false]).Cleaned(start);
        Assert.Equal([bend, end], way.Points);
        Assert.Equal([true, true], way.Road);
    }

    /// <summary>Two steps on along a shore can each be gone where the two as one line can't, for its pieces lie elsewhere: such a way stays two lines and can be gone.</summary>
    [Fact]
    public void StepsOnAlongAShoreAreMadeOneOnlyWhereThatCanBeGone()
    {
        var going = new WorldRoutesGoing(World, Net, default, null);
        var shores = 0;
        for (var cell = 0; cell < Net.Cells; cell++)
            for (var way = 0; way < WorldRoutesNet.Ways; way++)
                if (Net.Steps[cell * WorldRoutesNet.Ways + way] is >= 0 and var one && Net.Steps[(one >> 1) * WorldRoutesNet.Ways + way] is >= 0 and var two
                    && !going.Passes(Net.Points[cell], Net.Points[two >> 1], null))
                {
                    var way2 = WorldRoutesLines.Across([Net.Points[one >> 1], Net.Points[two >> 1]]).Pulled(Net.Points[cell], going, null);
                    Assert.True(going.Minutes(Net.Points[cell], way2, null) < double.PositiveInfinity, $"{Net.Points[cell]} by {Net.Points[one >> 1]} to {Net.Points[two >> 1]}");
                    shores++;
                }
        Assert.True(shores > 0);
    }
}
