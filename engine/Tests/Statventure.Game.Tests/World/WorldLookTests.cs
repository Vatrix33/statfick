using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The rules of the map's looks and models (GM4 step C7; Docs/Assets.md, "The world's records"): which look goes over which,
/// a look like another, the colours only some of a thing's places have, and two looks at odds; and the records' checks, each
/// broken once with the words its maker reads. (The game's own looks: <see cref="MapModelTests"/>.)
/// </summary>
public class WorldLookTests
{
    static WorldLookTone Tone(string lit) => new() { Lit = lit };

    static IReadOnlyDictionary<string, WorldLookTone> Tones(params (string Slot, string Lit)[] tones) => tones.ToDictionary(t => t.Slot, t => Tone(t.Lit), StringComparer.Ordinal);

    static WorldLook Look(string[]? regions = null, string[]? seasons = null, params (string Slot, string Lit)[] tones) =>
        new() { Name = "Test", Regions = regions ?? [], Seasons = seasons ?? [], Tones = Tones(tones) };

    static WorldLooks Of(params (string Id, WorldLook Look)[] looks) => new(looks.ToDictionary(l => l.Id, l => l.Look, StringComparer.Ordinal));

    static string Lit(WorldLooks looks, string slot, string? region, string? season) => looks.In(region, season).Tones[slot].Lit;

    // ---------------- What goes over what ----------------

    /// <summary>A slot's own colour, over it the region's, over that the season's (GM4-58), over all the one that names both, however they are called and listed.</summary>
    [Fact]
    public void TheSeasonGoesOverTheRegionAndTheOneOfBothOverAll()
    {
        const string own = "#000001", region = "#000002", season = "#000003", both = "#000004";
        var looks = Of(("a-both", Look(["vale"], ["winter"], ("both", both))), ("b-season", Look(null, ["winter"], ("both", season), ("season", season))),
            ("c-region", Look(["vale", "fen"], null, ("both", region), ("season", region), ("region", region))),
            ("d-own", Look(null, null, ("both", own), ("season", own), ("region", own), ("own", own))));
        Assert.Equal([0, 1, 2, 3], new[] { "d-own", "c-region", "b-season", "a-both" }.Select(id => looks.Looks[id].Step));
        string[] In(string? r, string? s) => [.. new[] { "own", "region", "season", "both" }.Select(slot => Lit(looks, slot, r, s))];
        Assert.Equal([own, region, season, both], In("vale", "winter"));
        Assert.Equal([own, region, season, season], In("fen", "winter"));
        Assert.Equal([own, region, region, region], In("vale", "summer"));
        Assert.Equal([own, own, season, season], In("tors", "winter"));
        // In no region, in no season.
        Assert.Equal([own, own, season, season], In(null, "winter"));
        Assert.Equal([own, own, own, own], In(null, null));
        Assert.False(looks.In("vale", "summer").Tones.ContainsKey("other"));
    }

    /// <summary>The seasons a region follows are what a look of it lists; none says it: all of them, one added later too. A look that names the region and the season itself holds whatever the region follows.</summary>
    [Fact]
    public void ARegionFollowsTheSeasonsItsLookLists()
    {
        const string own = "#000001", winter = "#000002", ember = "#000003", both = "#000004";
        var looks = Of(("own", Look(null, null, ("roof", own))), ("winter", Look(null, ["winter"], ("roof", winter))), ("embertide", Look(null, ["embertide"], ("roof", ember))),
            ("green", Look(["coast"]) with { Follows = ["embertide"] }), ("still", Look(["desert"]) with { Follows = [] }), ("feast", Look(["desert"], ["embertide"], ("roof", both))));
        Assert.Null(looks.FollowedBy("vale"));
        Assert.Null(looks.FollowedBy(null));
        Assert.Equal(["embertide"], looks.FollowedBy("coast"));
        Assert.Equal([], looks.FollowedBy("desert"));
        Assert.Equal((winter, ember), (Lit(looks, "roof", "vale", "winter"), Lit(looks, "roof", "vale", "embertide")));
        Assert.Equal((own, ember), (Lit(looks, "roof", "coast", "winter"), Lit(looks, "roof", "coast", "embertide")));
        Assert.Equal((own, both), (Lit(looks, "roof", "desert", "winter"), Lit(looks, "roof", "desert", "embertide")));
    }

    /// <summary>A look like another has its colours under its own, and those of the one that is like; not where, when or what it follows.</summary>
    [Fact]
    public void ALookLikeAnotherHasItsColoursUnderItsOwn()
    {
        var first = Look(["vale"], null, ("roof", "#000001"), ("wall", "#000001"), ("door", "#000001")) with { Follows = [], Some = [new() { OneIn = 3, Models = ["tree", "bush"], Tones = Tones(("leaf", "#00000a")) }] };
        var second = Look(["fen"], null, ("wall", "#000002"), ("door", "#000002")) with { Like = "first", Some = [new() { OneIn = 5, Models = ["bush"], Tones = Tones(("leaf", "#00000b")) }] };
        var looks = Of(("first", first), ("second", second), ("third", Look(["tors"], null, ("door", "#000003")) with { Like = "second" }), ("winter", Look(null, ["winter"], ("door", "#000004"))));
        string[] In(string r, string s) => [.. new[] { "roof", "wall", "door" }.Select(slot => Lit(looks, slot, r, s))];
        Assert.Equal(["#000001", "#000002", "#000003"], In("tors", "summer"));
        Assert.Equal(["#000001", "#000002", "#000002"], In("fen", "summer"));
        Assert.Equal(["#000001", "#000002", "#000004"], In("fen", "winter"));
        Assert.Equal(["#000001", "#000001", "#000001"], In("vale", "winter"));
        Assert.Empty(looks.In("elsewhere", "summer").Tones);
        // The shares too, each model's by the nearest look that has it.
        Assert.Equal([("bush", 5, "#00000b"), ("tree", 3, "#00000a")], looks.In("tors", "summer").Some.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => (s.Key, s.Value.OneIn, s.Value.Tones["leaf"].Lit)));
    }

    /// <summary>The colours some of a thing's places have are whole and lie where their look lies: what goes over that look goes over them.</summary>
    [Fact]
    public void SomeOfAThingsPlacesHaveColoursOfTheirOwn()
    {
        var looks = Of(("own", Look(null, null, ("leaf", "#000001"), ("bark", "#000001"), ("moss", "#000001")) with { Some = [new() { OneIn = 9, Models = ["bush"], Tones = Tones(("moss", "#00000a"), ("bark", "#00000a")) }] }),
            ("spring", Look(null, ["spring"], ("leaf", "#000002"), ("bark", "#000002")) with { Some = [new() { OneIn = 7, Models = ["tree"], Tones = Tones(("leaf", "#00000b")) }] }));
        var spring = looks.In("vale", "spring");
        Assert.Equal(["bush", "tree"], spring.Some.Keys.Order(StringComparer.Ordinal));
        Assert.Equal((7, "#00000b", "#000002", "#000001"), (spring.Some["tree"].OneIn, spring.Some["tree"].Tones["leaf"].Lit, spring.Some["tree"].Tones["bark"].Lit, spring.Some["tree"].Tones["moss"].Lit));
        Assert.Equal((9, "#000002", "#000002", "#00000a"), (spring.Some["bush"].OneIn, spring.Some["bush"].Tones["leaf"].Lit, spring.Some["bush"].Tones["bark"].Lit, spring.Some["bush"].Tones["moss"].Lit));
        Assert.Equal("#000002", spring.Tones["leaf"].Lit);
        Assert.Equal(["bush"], looks.In("vale", "summer").Some.Keys);
        // A later look's share for the same thing takes its place.
        var twice = Of(("a", Look() with { Some = [new() { OneIn = 2, Models = ["tree"], Tones = Tones(("leaf", "#00000c")) }] }), ("b", Look(["vale"]) with { Some = [new() { OneIn = 4, Models = ["tree"], Tones = Tones(("leaf", "#00000d")) }] }));
        Assert.Equal((4, "#00000d"), (twice.In("vale", null).Some["tree"].OneIn, twice.In("vale", null).Some["tree"].Tones["leaf"].Lit));
    }

    /// <summary>Two looks of one step on one slot: the later by its entry's name, in whatever order the data lists them, so a mod never makes it depend on chance.</summary>
    [Fact]
    public void OfTwoLooksAtOddsTheLaterByNameIsTaken()
    {
        (string, WorldLook) a = ("a-look", Look(["vale"], null, ("roof", "#000001")) with { Follows = ["winter"] }), b = ("b-look", Look(["vale", "fen"], null, ("roof", "#000002")) with { Follows = [] });
        foreach (var looks in new[] { Of(a, b), Of(b, a) })
        {
            Assert.Equal(("#000002", "#000002"), (Lit(looks, "roof", "vale", null), Lit(looks, "roof", "fen", null)));
            Assert.Equal([], looks.FollowedBy("vale"));
        }
    }

    /// <summary>A circle of looks like each other ends where it closes.</summary>
    [Fact]
    public void ACircleOfLooksEnds()
    {
        var looks = Of(("a", Look(["vale"], null, ("roof", "#000001")) with { Like = "b" }), ("b", Look(["fen"], null, ("wall", "#000002")) with { Like = "a" }), ("c", Look(["tors"]) with { Like = "nothing" }));
        Assert.Equal(["roof", "wall"], looks.In("vale", null).Tones.Keys);
        Assert.Equal(["roof", "wall"], looks.In("fen", null).Tones.Keys);
        Assert.Empty(looks.In("tors", null).Tones);
    }

    // ---------------- The looks' checks ----------------

    static string[] Problems(params (string Id, WorldLook Look)[] looks)
    {
        using var world = new TestWorld();
        foreach (var (id, look) in looks)
            world.Write($"{WorldNames.LooksFolder}/{id}", look);
        return [.. world.Problems(looks[^1].Look)];
    }

    static string[] Problems(object record)
    {
        using var world = new TestWorld();
        return [.. world.Problems(record)];
    }

    /// <summary>A mod's look: a slot of its own in one region.</summary>
    static WorldLook Caps => Look(["alder-vale"], null, ("cap", "#aa3344"));

    [Fact]
    public void ALookNamesWhatThereIs()
    {
        Assert.Empty(Problems(("caps", Caps)));
        Assert.Equal(["the name is empty (at $.name)"], Problems(("caps", Caps with { Name = " " })));
        Assert.Equal(["no region \"alder-vale-2\" (world/regions/alder-vale-2) (at $.regions[0])"], Problems(("caps", Caps with { Regions = ["alder-vale-2"] })));
        Assert.Equal(["no season \"monsoon\" (world/seasons/monsoon) (at $.seasons[0])"], Problems(("caps", Caps with { Seasons = ["monsoon"] })));
        Assert.Equal(["no season \"monsoon\" (world/seasons/monsoon) (at $.follows[0])"], Problems(("caps", Look(["low-city"]) with { Follows = ["monsoon"] })));
        Assert.Equal(["no map look \"lowland\" (world/looks/lowland) (at $.like)"], Problems(("caps", Caps with { Like = "lowland" })));
        Assert.Equal(["a colour without the name of the part it is for (at $.tones[\"\"])"], Problems(("caps", Caps with { Tones = Tones(("", "#aa3344")) })));
    }

    [Fact]
    public void ATonesColoursAreColours()
    {
        Assert.Empty(Problems(new WorldLookTone { Lit = "#aa3344", Shadow = "#661122", Glow = "#ff8800", Strength = 1.5 }));
        Assert.Equal(["\"red\" isn't a colour (#rrggbb) (at $.lit)"], Problems(Tone("red")));
        Assert.Equal(["\"#12\" isn't a colour (#rrggbb) (at $.shadow)", "\"#ff88zz\" isn't a colour (#rrggbb) (at $.glow)"], Problems(new WorldLookTone { Lit = "#aa3344", Shadow = "#12", Glow = "#ff88zz" }));
        Assert.Single(Problems(Tone("#aa3344") with { Strength = 11 }));
        Assert.Single(Problems(Tone("#aa3344") with { Strength = -0.1 }));
    }

    [Fact]
    public void WhichSeasonsARegionFollowsIsItsLooksForTheWholeYear()
    {
        const string noRegion = "it names no region, so there is none whose seasons this could say: name the regions, or leave it out (at $.follows)";
        Assert.Equal([noRegion], Problems(("x", Look() with { Follows = [] })));
        Assert.Equal([noRegion], Problems(("x", Look(null, ["winter"]) with { Follows = ["winter"] })));
        Assert.Equal(["it is seen in some seasons only: say which seasons a region follows in a look of the region for the whole year (at $.follows)"], Problems(("x", Look(["low-city"], ["winter"]) with { Follows = [] })));
        Assert.Empty(Problems(("x", Look(["low-city"]) with { Follows = [] })));
    }

    [Fact]
    public void LooksLikeEachOtherLeadToAnEnd()
    {
        Assert.Equal(["it leads in a circle: x, then x again (at $.like)"], Problems(("x", Caps with { Like = "x" })));
        Assert.Equal(["it leads in a circle: y, then x, then y again (at $.like)"], Problems(("y", Look(["low-city"]) with { Like = "x" }), ("x", Caps with { Like = "y" })));
        Assert.Empty(Problems(("y", Look(["low-city"], null, ("hat", "#aa3344"))), ("x", Caps with { Like = "y" })));
    }

    /// <summary>Two looks of one step in one region and season don't colour one slot, say what one region follows or give some of one thing colours: each is told with the looks and what to do.</summary>
    [Fact]
    public void TwoLooksOfOneStepAreNotAtOdds()
    {
        const string settle = "leave it out of all but one, or let one name fewer regions or seasons";
        Assert.Equal([$"2 looks colour \"cap\" in the same regions and seasons (caps, more-caps): {settle} (at $.tones[\"cap\"])"], Problems(("caps", Caps), ("more-caps", Caps with { Regions = ["low-city", "alder-vale"] })));
        // The game's own among them; and through the look it is like.
        Assert.Equal([$"2 looks colour \"roof1\" in the same regions and seasons (coasts, shore): {settle} (at $.tones[\"roof1\"])"], Problems(("shore", Look(["low-city"], null, ("roof1", "#aa3344")))));
        Assert.Equal([$"2 looks colour \"cap\" in the same regions and seasons (caps, x): {settle} (at $.like)"], Problems(("caps", Caps), ("y", Look(["low-city"], null, ("cap", "#aa3344"))), ("x", Look(["alder-vale"]) with { Like = "y" })));
        Assert.Equal([$"2 looks colour \"roof1\" in the same regions and seasons (snow, winter): {settle} (at $.tones[\"roof1\"])"], Problems(("snow", Look(null, ["winter"], ("roof1", "#aa3344")))));
        Assert.Equal([$"2 looks colour \"stone\" in the same regions and seasons (buildings, x): {settle} (at $.tones[\"stone\"])"], Problems(("x", Look(null, null, ("stone", "#aa3344")))));
        // Another region, another season or another step is no odds.
        Assert.Empty(Problems(("caps", Caps), ("more-caps", Caps with { Regions = ["low-city"] })));
        Assert.Empty(Problems(("caps", Caps with { Seasons = ["winter"] }), ("more-caps", Caps with { Seasons = ["spring"] })));
        Assert.Empty(Problems(("caps", Caps), ("more-caps", Caps with { Seasons = ["spring"] })));
        // Which seasons a region follows.
        Assert.Equal([$"2 looks say which seasons the same regions follow (warm, without-snow): {settle} (at $.follows)"], Problems(("warm", Look(["hollow-tors"]) with { Follows = [] })));
        // And the colours some have.
        WorldLookSome some = new() { OneIn = 3, Models = ["tree-pine", "tree-broad"], Tones = Tones(("leaf1", "#aa3344")) };
        Assert.Equal([$"2 looks give some of \"tree-broad\" colours of their own in the same regions and seasons (blossom, spring): {settle} (at $.some)"], Problems(("blossom", Look(null, ["spring"]) with { Some = [some] })));
        Assert.Empty(Problems(("blossom", Look(null, ["autumn"]) with { Some = [some] })));
    }

    [Fact]
    public void ColoursOfSomeSayOfWhatAndWhich()
    {
        WorldLookSome some = new() { OneIn = 7, Models = ["tree-broad"], Tones = Tones(("leaf1", "#aa3344")) };
        Assert.Empty(Problems(some));
        Assert.Equal(["no model is named that these colours are for (at $.models)"], Problems(some with { Models = [] }));
        Assert.Equal(["there is no colour (at $.tones)"], Problems(some with { Tones = Tones() }));
        Assert.Equal(["a colour without the name of the part it is for (at $.tones[\" \"])"], Problems(some with { Tones = Tones((" ", "#aa3344")) }));
        Assert.Equal(["no map model \"tree-oak\" (world/models/tree-oak) (at $.models[0])"], Problems(some with { Models = ["tree-oak"] }));
        Assert.Single(Problems(some with { OneIn = 0 }));
        Assert.Equal(["\"tree-pine\" is named twice: a model has one such share in a look (at $.some[1].models[1])"],
            Problems(("x", Look(["low-city"]) with { Some = [some with { Models = ["tree-pine"] }, some with { Models = ["tree-broad", "tree-pine"] }] })));
    }

    // ---------------- The models' checks ----------------

    static WorldModel Rift => WorldDataTests.Committed.Models["abyssal-rift"];
    static WorldOpening.Chasm Chasm => (WorldOpening.Chasm)Rift.Opening!;

    [Fact]
    public void AModelHasANameShapesAndModels()
    {
        Assert.Empty(Problems(Rift));
        Assert.Equal(["the name is empty (at $.name)"], Problems(Rift with { Name = "" }));
        Assert.Equal(["it has no shape: name its models (at $.shapes)"], Problems(Rift with { Shapes = [] }));
        Assert.Equal(["it has no model (at $.shapes[0].levels)"], Problems(Rift with { Shapes = [new() { Levels = [] }] }));
        Assert.Equal(["no model \"models/map/landmarks/rift\" (models/map/landmarks/rift) (at $.shapes[0].levels[0])"], Problems(Rift with { Shapes = [new() { Levels = ["models/map/landmarks/rift"] }] }));
        Assert.Single(Problems(new WorldModelTile { Across = 0 }));
        Assert.Single(Problems(new WorldModelTile { Across = 1, Down = 0 }));
        Assert.Empty(Problems(new WorldModelTile { Across = 16 }));
    }

    [Fact]
    public void AChasmGoesFromWestToEast()
    {
        Assert.Empty(Problems(Chasm));
        Assert.Equal(["a chasm needs two points at least (at $.points)"], Problems(Chasm with { Points = [Chasm.Points[0]] }));
        Assert.Equal(["it isn't east of the point before it: the line goes from west to east (at $.points[2].at)"],
            Problems(new WorldOpening.Chasm { Points = [new() { At = new(0, 0) }, new() { At = new(5, 0) }, new() { At = new(5, 9) }] }));
        Assert.Equal(["every 5 of 37 points leaves the last one out: the chasm would end before it (at $.every[1])"], Problems(Chasm with { Every = [1, 5] }));
        Assert.Single(Problems(Chasm with { Every = [0] }));
        Assert.Single(Problems(new WorldChasmPoint { At = default, North = -1 }));
        Assert.Single(Problems(new WorldOpening.Round { Radius = 0 }));
        Assert.Single(Problems(new WorldOpening.Round { Radius = 1, Squash = 0 }));
    }

    /// <summary>A chasm is open evenly between two of its points, its edge included, to the north and the south by their own measures; a level that keeps every second point goes straight past the others, and past the last level's number that one holds on.</summary>
    [Fact]
    public void AChasmIsOpenBetweenItsPoints()
    {
        var chasm = new WorldOpening.Chasm
        {
            Points = [new() { At = new(-10, 0), North = 0, South = 0 }, new() { At = new(0, 4), North = 8, South = 2 }, new() { At = new(10, 0), North = 2, South = 4 }], Every = [1, 2],
        };
        bool At(double x, double y, int level = 0) => chasm.Holds(new(x, y), level);
        // Halfway to the second point: the line at 2, open 4 to the north and 1 to the south.
        Assert.True(At(-5, -2) && At(-5, 3) && !At(-5, -2.01) && !At(-5, 3.01));
        Assert.True(At(0, -4) && At(0, 6) && !At(0, 6.01) && At(10, 4) && !At(10, 4.01));
        Assert.True(At(-10, 0) && !At(-10, 0.01) && !At(-10.01, 0) && !At(10.01, 0));
        // Every second point: from the first to the last, the middle one gone.
        foreach (var level in new[] { 1, 2, 7 })
            Assert.True(At(0, -1, level) && At(0, 2, level) && !At(0, -1.01, level) && !At(0, 2.01, level), $"level {level}");
        // Nothing listed: every point at every level.
        chasm = chasm with { Every = [] };
        Assert.True(At(0, 6, 3));
    }
}
