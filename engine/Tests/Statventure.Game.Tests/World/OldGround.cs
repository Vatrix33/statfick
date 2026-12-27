using System.Globalization;
using System.Text.Json;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// The old map's ground (GM4 step B4; Docs/Assets.md, "The regions' ground"): the oracle module <c>world-ground</c>'s
/// results, what <c>createWorld</c>'s finished grids hold, a case a region; the sources made of the same grids
/// (<c>Assets/Ground/</c>, <c>Tools/Scripts/make-old-ground.sh</c>); and a region's record with the look those give
/// (<see cref="On"/>), which <see cref="OldWorldConverter"/> puts into the files that have none yet.
/// </summary>
static class OldGround
{
    public const string Module = "world-ground";

    /// <summary>The sources' folder; it isn't packed, the bake reads it.</summary>
    public static string Folder => Path.Combine(RaceOracle.Engine, "Assets", "Ground");

    static readonly Lazy<IReadOnlyDictionary<string, JsonElement>> Cases = new(() =>
        OldGameReference.Load(Module).Cases.ToDictionary(c => c.Input.GetProperty("region").GetString()!, c => c.Output, StringComparer.Ordinal));

    /// <summary>What the old game's finished grid of each region holds.</summary>
    public static IReadOnlyDictionary<string, JsonElement> Regions => Cases.Value;

    static readonly Dictionary<string, WorldTerrain> Read = [];

    /// <summary>A region's ground from its sources.</summary>
    public static WorldTerrain Load(string region)
    {
        lock (Read)
        {
            if (!Read.TryGetValue(region, out var ground))
                Read[region] = ground = WorldTerrain.FromDescription(File.ReadAllBytes(Path.Combine(Folder, region + ".ground.json")), name => File.ReadAllBytes(Path.Combine(Folder, name)));
            return ground;
        }
    }

    /// <summary>The region with its ground, what is strewn, what stands and the banks as the old painter had them; as it is where the old game has no ground.</summary>
    public static WorldRegion On(string id, WorldRegion region)
    {
        if (!Regions.TryGetValue(id, out var old))
            return region;
        var look = old.GetProperty("look");
        return region with
        {
            Terrain = id,
            Ground = new()
            {
                Tones = [.. Tones(look.GetProperty("tones")), .. Load(id).Kinds.Where(k => k.Cover != "water").Select(k => new WorldTone { Name = k.Tone, Colour = k.Colour }), .. Tones(old.GetProperty("featureTones"))],
                Patterns = [.. look.GetProperty("patterns").EnumerateArray().Select(p => new WorldPattern
                {
                    Kind = Text(p, "kind"), Tones = [.. p.GetProperty("tones").EnumerateArray().Select(t => t.GetString()!)],
                    Numbers = p.GetProperty("numbers").EnumerateObject().ToDictionary(n => n.Name, n => n.Value.GetDouble()),
                })],
                RoadWidth = Number(look, "roadWidth"), RiverWidth = Number(look, "riverWidth"),
            },
            Scatter = [.. old.GetProperty("scatter").EnumerateArray().Select(Strewn)],
            Features = [.. old.GetProperty("single").EnumerateArray().Select(f => new WorldFeature { Feature = Text(f, "feature"), At = new(Number(f, "x"), Number(f, "y")), Size = Round(Number(f, "size")), Turn = Round(Number(f, "turn")) })],
            Banks = [.. look.GetProperty("banks").EnumerateArray().Select(b => new WorldBank { At = new(Number(b, "x"), Number(b, "y")), Radius = Number(b, "radius"), Colour = Text(b, "colour"), Strength = Number(b, "strength") })],
        };
    }

    /// <summary>
    /// How thickly the old map strewed a thing: what stood on each cover over the cover's free cells. The few that stood where no
    /// density is given (past the picture, on a cover's last corner) are shared out over the covers it is given for.
    /// </summary>
    static WorldScatter Strewn(JsonElement group)
    {
        var on = group.GetProperty("on").EnumerateArray().Select(o => (Cover: Text(o, "cover"), Count: Number(o, "count"), Cells: Number(o, "cells"))).ToList();
        var share = Number(group, "count") / on.Sum(o => o.Count);
        return new()
        {
            Feature = Text(group, "feature"),
            Density = on.ToDictionary(o => o.Cover, o => double.Parse((o.Count * share / o.Cells).ToString("G4", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)),
            Smallest = Round(Number(group, "smallest")), Largest = Round(Number(group, "largest")),
            FromRoads = group.GetProperty("from")[0].GetDouble(), FromPlaces = group.GetProperty("from")[1].GetDouble(),
        };
    }

    static IEnumerable<WorldTone> Tones(JsonElement tones) => tones.EnumerateArray().Select(t => new WorldTone { Name = Text(t, "name"), Colour = Text(t, "colour") });
    static double Round(double value) => Math.Round(value, 2);
    static double Number(JsonElement holder, string key) => holder.GetProperty(key).GetDouble();
    static string Text(JsonElement holder, string key) => holder.GetProperty(key).GetString()!;
}
