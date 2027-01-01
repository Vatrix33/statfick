using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The three regions the old game left empty (GM4 step C8): the approved data files of step A6 (<c>Docs/Game/New-Regions/</c>,
/// GM4-48 to GM4-52) made into records over the old game's world (<see cref="OldWorldConverter"/>). Each file gives its region
/// and its guide, and the road and the exit it adds to its neighbours; an exit and the neighbour's make a link. The old
/// game's regions and links stay as they were, but for those roads. What later steps put into the regions' files is
/// kept from them, as the old regions' is.
/// </summary>
static class NewRegionConverter
{
    /// <summary>The regions' ids in the regions' order.</summary>
    public static readonly string[] Ids = ["hollow-tors", "starpit-plain", "low-city"];

    static readonly Lazy<IReadOnlyList<(string Id, JsonElement Draft)>> Files = new(() =>
        [.. Ids.Select(id => (id, JsonDocument.Parse(File.ReadAllBytes(Path.Combine(RaceOracle.Engine, "Docs", "Game", "New-Regions", id + ".json"))).RootElement))]);

    public static IReadOnlyList<(string Id, JsonElement Draft)> Drafts => Files.Value;

    /// <summary>
    /// Half as wide as they are drawn, the four names that begin at their point on the approved maps, beside a hole or a water; all
    /// others have their middle there, as every name in the records has.
    /// </summary>
    static readonly Dictionary<string, double> BeginAtTheirPoint = new() { ["The Gulp"] = 46, ["The Lostwater"] = 82, ["the old cistern"] = 78, ["The Kingswater"] = 81 };

    static readonly Lazy<IReadOnlyList<(string Path, object Record)>> All = new(() =>
    {
        var records = new OrderedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (path, record) in OldWorldConverter.Records)
            records.Add(path, record);
        WorldRegion Now(string id) => (WorldRegion)records[WorldNames.RegionPath(id)];

        // Every road out, in the order of the regions that hold them.
        var ends = new List<(WorldLinkEnd End, string To)>();
        foreach (var (id, draft) in Drafts)
        {
            records[WorldNames.RegionPath(id)] = Region(draft, Now(id));
            records.Add($"{WorldNames.GuidesFolder}/{id}", Guide(draft, id));
            foreach (var exit in draft.GetProperty("exits").EnumerateArray())
                ends.Add(End(id, exit));
            foreach (var old in draft.GetProperty("elsewhere").EnumerateArray())
            {
                var neighbour = Text(old, "regionId");
                records[WorldNames.RegionPath(neighbour)] = Now(neighbour) with { Roads = [.. Now(neighbour).Roads, PathOf(old.GetProperty("road"))] };
                ends.Add(End(neighbour, old.GetProperty("exit")));
            }
        }
        // The links after the old game's, numbered as it numbered them: by the first of their two regions, named after both.
        var order = records.Values.OfType<WorldLink>().Max(l => l.Order);
        List<string> regions = [.. records.Keys.Where(p => p.StartsWith(WorldNames.RegionsFolder + "/", StringComparison.Ordinal)).Select(p => p[(WorldNames.RegionsFolder.Length + 1)..])];
        foreach (var (from, to) in ends.OrderBy(e => regions.IndexOf(e.End.Region)).Where(e => regions.IndexOf(e.End.Region) < regions.IndexOf(e.To)))
            records.Add($"{WorldNames.LinksFolder}/{from.Region}--{to}", new WorldLink { Order = order += 10, From = from, To = ends.Single(e => e.End.Region == to && e.To == from.Region).End });
        return [.. records.Select(r => (r.Key, r.Value))];
    });

    /// <summary>The world's records that are converted: the old game's and the new regions', each at its entry path.</summary>
    public static IReadOnlyList<(string Path, object Record)> Records => All.Value;

    /// <summary>A region over the empty one the old game had in its place, whose place on the continent and order it keeps.</summary>
    static WorldRegion Region(JsonElement draft, WorldRegion empty)
    {
        var id = Text(draft, "id");
        var title = Regex.Match(Text(draft, "title"), "^([^<]*)<em>([^<]+)</em>$");
        var file = OldWorldConverter.InTheFile<WorldRegion>(WorldNames.RegionPath(id));
        var made = empty with
        {
            Name = Text(draft, "name"), Uncharted = false, Origin = PointOf(draft.GetProperty("origin")), Title = title.Groups[1].Value + title.Groups[2].Value, TitleEmphasis = title.Groups[2].Value,
            Description = Text(draft, "description"), Levels = Levels(draft.GetProperty("levelRange")), Start = PointOf(draft.GetProperty("start")), Retreat = null,
            Places = [.. draft.GetProperty("settlements").EnumerateArray().Select(s => new WorldPlace { Id = Text(s, "id"), Name = Text(s, "name"), Kind = Lower(Text(s, "kind")), At = PointOf(s) })],
            Roads = [.. draft.GetProperty("roads").EnumerateArray().Select(PathOf)],
            Rivers = [.. draft.GetProperty("rivers").EnumerateArray().Select(PathOf)],
            Zones = [.. draft.GetProperty("zones").EnumerateArray().Select(z => new WorldZone
            {
                Id = Text(z, "id"), Name = Text(z, "name"), Shapes = [.. z.GetProperty("shapes").EnumerateArray().Select(ShapeOf)], Speed = Number(z, "speed"), Carriage = z.GetProperty("carriage").GetBoolean(),
                Levels = Levels(z.GetProperty("levels")), Land = LandOf(Text(z, "landKind")),
            })],
        };
        var rivers = made.Rivers.Select(r => r.Name).ToHashSet();
        return OldWorldConverter.KeepOf(made with
        {
            Lettering = [.. draft.GetProperty("labels").EnumerateArray().Select(l => new WorldLettering
            {
                Text = Text(l, "text"), At = PointOf(l) is var at && BeginAtTheirPoint.TryGetValue(Text(l, "text"), out var half) ? at with { X = at.X + half } : at, Water = rivers.Contains(Text(l, "text")),
            })],
        }, file ?? made) with { Zones = made.Zones, Theme = file?.Theme, BattleTheme = file?.BattleTheme, Climate = file?.Climate ?? empty.Climate };
    }

    /// <summary>What the file says beside the map: the words, the carriage's ways, and Featherfall Head, whose name stands only in the approved document (what it is kept for is GM16's).</summary>
    static WorldGuide Guide(JsonElement draft, string id) => new()
    {
        Region = id,
        Settlements = draft.GetProperty("settlements").EnumerateArray().ToDictionary(s => Text(s, "id"), s => Text(s, "text")),
        Ground = draft.GetProperty("zones").EnumerateArray().ToDictionary(z => Text(z, "id"), z => Text(z, "ground")),
        OpenWays = [.. draft.GetProperty("openWay").EnumerateArray().Select(w => w.EnumerateArray().Select(Pair).ToList()).Select(w => new WorldPath { Start = w[0], Pieces = [new WorldPathPiece.Through { Points = w[1..] }] })],
        FreePlaces = [.. draft.GetProperty("kept").EnumerateArray().Select(k => Text(k, "id") == "harpy-dungeon"
            ? new WorldFreePlace { Id = "featherfall-head", Name = "Featherfall Head", At = PointOf(k), Radius = Number(k, "radius"), ClearOfRoads = Number(k, "clearOfRoads"), ClearOfPlaces = Number(k, "clearOfTowns") }
            : throw new InvalidDataException($"a kept place without a name: {k}"))],
    };

    /// <summary>A road out: its end in its own region, where the way back in arrives (<c>retreat</c>), and the region it leads to.</summary>
    static (WorldLinkEnd End, string To) End(string region, JsonElement exit) =>
        (new() { Region = region, Id = Text(exit, "id"), Name = Text(exit, "name"), At = PointOf(exit.GetProperty("point")), Arrival = PointOf(exit.GetProperty("retreat")) }, OldWorldConverter.IdOf(Text(exit, "targetRegionId")));

    /// <summary>The coast counts as water to the classes that read the land (Class-Rework-Features.md, "Ley Lines": "rivers, lakes and the coast Water").</summary>
    static string LandOf(string kind) => kind == "coast" ? "water" : kind;

    static WorldShape ShapeOf(JsonElement shape) => shape.TryGetProperty("ellipse", out var e)
        ? new WorldShape.Ellipse { At = PointOf(e), Rx = Number(e, "rx"), Ry = Number(e, "ry") }
        : shape.GetProperty("box") is var b ? new WorldShape.Box { Left = Number(b, "x0"), Top = Number(b, "y0"), Right = Number(b, "x1"), Bottom = Number(b, "y1") } : throw new InvalidDataException($"not a shape: {shape}");

    /// <summary>A road or a river from its pieces, each beginning where the one before it ended.</summary>
    static WorldPath PathOf(JsonElement path)
    {
        var pieces = path.GetProperty("pieces").EnumerateArray().Select(p => (Curve: Text(p, "curve"), Points: p.GetProperty("points").EnumerateArray().Select(Pair).ToList(), Steps: p.TryGetProperty("steps", out var steps) ? steps.GetInt32() : (int?)null)).ToList();
        for (var i = 1; i < pieces.Count; i++)
            if (pieces[i].Points[0] != pieces[i - 1].Points[^1])
                throw new InvalidDataException($"a gap before piece {i + 1} of {path}");
        return new()
        {
            Name = path.TryGetProperty("name", out var name) ? name.GetString()! : "", Start = pieces[0].Points[0],
            Pieces = [.. pieces.Select(p => (WorldPathPiece)((p.Curve, p.Points.Count, p.Steps) switch
            {
                // Its two ends and no point between, as the drafts were measured with.
                ("line", 2, null) => new WorldPathPiece.Line { To = p.Points[1], Steps = 1 },
                ("quadratic", 3, { } steps) => new WorldPathPiece.Quadratic { Control = p.Points[1], To = p.Points[2], Steps = steps },
                ("cubic", 4, { } steps) => new WorldPathPiece.Cubic { First = p.Points[1], Second = p.Points[2], To = p.Points[3], Steps = steps },
                _ => throw new InvalidDataException($"a path's piece {p.Curve} with {p.Points.Count} points and {p.Steps} steps"),
            }))],
        };
    }

    static string Lower(string kind) => kind.ToLowerInvariant().Replace(' ', '-');
    static string Text(JsonElement e, string name) => e.GetProperty(name).GetString()!;
    static double Number(JsonElement e, string name) => e.GetProperty(name).GetDouble();
    static WorldPoint PointOf(JsonElement e) => new(Number(e, "x"), Number(e, "y"));
    static WorldPoint Pair(JsonElement e) => new(e[0].GetDouble(), e[1].GetDouble());
    static WorldLevels Levels(JsonElement e) => new(e.GetProperty("minimum").GetInt32(), e.GetProperty("maximum").GetInt32());
}
