using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The small world the tests of the strewn things use (GM4 step D4): two regions side by side (<see cref="BakeWorld.Small"/>), all land, baked once. West has grass, a square
/// of sand (<see cref="IsSand"/>), a pond (<see cref="Pond"/>), a road, a river and a town, and rises in its south; east is flat grass. (The border between them wanders, up to 200 units
/// into the west in its north and south.) What is strewn there a test says itself.
/// </summary>
static class ThingWorld
{
    /// <summary>A thing that stands, in its region's units.</summary>
    public sealed record Thing(string Name, double X, double Y, double Size, double Turn, int Rank, int Tone, bool Single)
    {
        public double To(double x, double y) => Math.Sqrt((X - x) * (X - x) + (Y - y) * (Y - y));
    }

    public const double RoadY = 380, RiverX = 100, SlopeFrom = 600, RoundX = 320, RoundY = 690, RoundRadius = 110;

    public static readonly WorldPoint Town = new(400, 180);

    public static bool IsSand(double x, double y) => x is >= 460 and < 680 && y is >= 400 and < 600;

    static bool Pond(double x, double y) => x is >= 250 and < 350 && y is >= 450 and < 530;

    /// <summary>How far a point is from the pond, 0 in it.</summary>
    public static double ToPond(double x, double y) => Math.Sqrt(Math.Pow(Math.Max(0, Math.Max(250 - x, x - 350)), 2) + Math.Pow(Math.Max(0, Math.Max(450 - y, y - 530)), 2));

    static WorldPath Straight(WorldPoint from, WorldPoint to, string name = "") => new() { Name = name, Start = from, Pieces = [new WorldPathPiece.Line { To = to }] };

    static WorldRegion West(WorldRegion region) => region with
    {
        Roads = [Straight(new(-40, RoadY), new(790, RoadY))], Rivers = [Straight(new(RiverX, 790), new(RiverX, -250), "Rill")],
        Places = [new() { Id = "westown", Name = "Westown", Kind = WorldNames.Town, At = Town }],
        Zones = [new() { Id = "round", Name = "Round", Shapes = [new WorldShape.Ellipse { At = new(RoundX, RoundY), Rx = RoundRadius, Ry = RoundRadius }] }, new() { Id = "field", Name = "Field" }],
    };

    static double Shelf(WorldPoint p) => 1000 - Math.Max(Math.Abs(p.X - 1120) - 200, Math.Abs(p.Y - 560));

    static readonly Lazy<IReadOnlyList<KeyValuePair<TilePlace, WorldTile>>> BakedValue = new(() =>
    {
        using var folder = new ScratchFolder();
        WorldTerrain west = BakeWorld.Ground((_, y) => 100 + Math.Max(0, y - SlopeFrom), IsSand, water: (x, y) => Pond(x, y) ? 1 : 0), east = BakeWorld.Ground((_, _) => 100);
        return [.. BakeWorld.Bake(BakeWorld.Small(folder, Shelf, West), name => name == "west" ? west : east).All().Select(b => KeyValuePair.Create(b.Place, b.Baked.Tile))];
    });

    /// <summary>The baked tiles, as a pack holds them.</summary>
    public static IReadOnlyList<KeyValuePair<TilePlace, WorldTile>> Baked => BakedValue.Value;

    static readonly Lazy<ContinentTiles> TilesValue = new(() => new(Baked));

    public static ContinentTiles Tiles => TilesValue.Value;

    /// <summary>Whose the ground is at a sample, counted from the continent's fixed point, and in which shares.</summary>
    public static (IReadOnlyList<WorldTileGround> Grounds, GroundMix Mix) MixAt(int column, int row)
    {
        var place = new TilePlace((int)Math.Floor(column / (double)WorldTile.Size), (int)Math.Floor(row / (double)WorldTile.Size));
        var tile = Tiles.Places.Select((p, i) => (p, i)).First(p => p.p == place).i;
        var (grounds, _, _, mixes) = Tiles.SamplesOf(tile);
        return (grounds, mixes[(row - place.Row * WorldTile.Size) * WorldTile.Size + column - place.Column * WorldTile.Size]);
    }

    /// <summary>The small world with these things' models and the regions as they are changed; what a change moves on the ground isn't baked anew.</summary>
    public static WorldTables With(IReadOnlyDictionary<string, WorldModel> models, Func<WorldRegion, WorldRegion>? west = null, Func<WorldRegion, WorldRegion>? east = null, ScratchFolder? into = null)
    {
        using var own = into is null ? new ScratchFolder() : null;
        var folder = into ?? own!;
        foreach (var (name, model) in models)
            BakeWorld.Write(folder, $"{WorldNames.ModelsFolder}/{name}", model);
        var tables = BakeWorld.Small(folder, Shelf, r => west?.Invoke(West(r)) ?? West(r), east);
        return tables;
    }

    public static WorldModel Model(WorldStance? stance = null, WorldOpening? opening = null, double? across = null) =>
        new() { Name = "Thing", Shapes = [new() { Levels = ["models/thing"] }], Stance = stance, Opening = opening, Tile = across is { } a ? new() { Across = a } : null };

    public static ThingPlacer Placer(WorldTables tables) => new(tables, new(tables), Tiles);

    /// <summary>What stands in a region, read back out of its entry.</summary>
    public static List<Thing> Read(WorldPlaced placed, Continent continent, string region)
    {
        var placements = placed.ReadPlacements();
        return [.. from bucket in placed.ReadBuckets()
                   from i in Enumerable.Range(bucket.First, bucket.End - bucket.First)
                   let p = placements[i]
                   let thing = placed.Things[p.Thing]
                   let at = continent.Region(region).ToLocal(p.At(bucket.Place))
                   select new Thing(thing.Thing, at.X, at.Y, p.SizeOf(thing), p.Turn, p.Rank, p.Tone, thing.Single)];
    }

    /// <summary>What is strewn in the west by these rules, and what the placer told of each.</summary>
    public static (List<Thing> Things, List<PlacedCount> Told) Strewn(IReadOnlyDictionary<string, WorldModel> models, params WorldScatter[] rules) => Strewn(models, r => r, rules);

    public static (List<Thing> Things, List<PlacedCount> Told) Strewn(IReadOnlyDictionary<string, WorldModel> models, Func<WorldRegion, WorldRegion> change, params WorldScatter[] rules)
    {
        var tables = With(models, r => change(r with { Scatter = rules }));
        var told = new List<PlacedCount>();
        return (Read(Placer(tables).Place("west", told.Add), new(tables), "west"), told);
    }

    public static byte[] Bytes(WorldPlaced placed) => RecordSerializer.ToBinary(typeof(WorldPlaced), placed);
}
