using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Statventure.Game.Data.World;

/// <summary>
/// Land for a region outside today's coast (GM4 step B5; Docs/Game/World.md, "The land and the bake"): the picture widened as
/// needed, by whole steps so no point of it moves, and the region's ground laid into the sea, with a coast that wanders by
/// the place on the continent and the seed, joined to a coast near it. Every point that was land stays as it is, to the
/// byte; only water near the new region rises. It refuses to cover what needs its water: a boat's way, a harbour, a pier, a
/// river's mouth; and it tells which shores are none any more.
/// </summary>
public static class LandGrowth
{
    // How far past the region's map its land goes, how round its corners are, how far its coast wanders from there, and by how large steps.
    const double Past = 60, Round = 380, Wander = 280, Large = 620, Small = 190;

    // How near two coasts lie, together, to grow into one.
    const double Join = 400;

    /// <summary>How near to a boat's way, a pier or a river's mouth water must stay water, in the continent's units; round a harbour that much past its town.</summary>
    public const double Clear = 60;

    /// <summary>Something that needs the water round it: a boat's way, a harbour, a pier, a river's mouth.</summary>
    readonly record struct Kept(string What, IReadOnlyList<WorldPoint> Points, double Radius);

    /// <summary>Grown land, the part of it that changed (in its columns and rows, one more round it), and the shores that are none any more, a line each.</summary>
    public sealed record Grown(WorldLand Land, int Left, int Top, int Right, int Bottom, IReadOnlyList<string> LostShores)
    {
        /// <summary>
        /// The changed part by itself, on the same points: a mod's own land (<see cref="WorldRegion.Land"/>), which beside the
        /// continent's as it was makes the same land everywhere as the grown one (the higher of the two holds).
        /// </summary>
        public WorldLand Own()
        {
            var (columns, rows) = (Right - Left + 1, Bottom - Top + 1);
            var cells = new byte[columns * rows];
            for (var row = 0; row < rows; row++)
                Land.Cells.AsSpan((Top + row) * Land.Columns + Left, columns).CopyTo(cells.AsSpan(row * columns));
            var first = Land.PlaceOf(Left, Top);
            return new() { X0 = first.X, Y0 = first.Y, Step = Land.Step, Unit = Land.Unit, Columns = columns, Rows = rows, Cells = cells };
        }
    }

    /// <summary>
    /// The continent's land grown for a region of <paramref name="world"/>. An <see cref="InvalidOperationException"/> with every place named when it would cover
    /// what needs its water.
    /// </summary>
    public static Grown For(WorldTables world, string region, int seed)
    {
        var continent = world.Continent ?? throw new InvalidDataException("the world has no continent (world/continent)");
        if (!world.Regions.ContainsKey(region))
            throw new ArgumentException($"there is no region \"{region}\"", nameof(region));
        var old = world.Land[continent.Land];
        var own = new Continent(world).Region(region);

        // As many steps more on each side as the region's coast, and the water that slopes down from it, needs.
        const double Deepest = WorldLand.Shore;
        var reach = Past + Wander + Deepest * old.Unit;
        int More(double distance) => Math.Max(0, (int)Math.Ceiling(distance / old.Step));
        int left = More(old.X0 - (own.X0 - reach)), top = More(old.Y0 - (own.Y0 - reach));
        int right = More(own.X1 + reach - (old.X0 + (old.Columns - 1) * old.Step)), bottom = More(own.Y1 + reach - (old.Y0 + (old.Rows - 1) * old.Step));
        var (columns, rows) = (left + old.Columns + right, top + old.Rows + bottom);
        var cells = new byte[columns * rows];
        var land = new WorldLand { X0 = old.X0 - left * old.Step, Y0 = old.Y0 - top * old.Step, Step = old.Step, Unit = old.Unit, Columns = columns, Rows = rows, Cells = cells };
        int firstColumn = columns, firstRow = rows, lastColumn = -1, lastRow = -1;
        for (var row = 0; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                // Past the picture the rules have water as deep as the nearest edge is from the shore.
                int c = column - left, r = row - top;
                var before = old.Cells[Math.Clamp(r, 0, old.Rows - 1) * old.Columns + Math.Clamp(c, 0, old.Columns - 1)];
                if (c < 0 || r < 0 || c >= old.Columns || r >= old.Rows)
                    before = Math.Min(before, (byte)(2 * WorldLand.Shore - Math.Min(before, (byte)(2 * WorldLand.Shore))));
                var now = before <= WorldLand.Shore ? Math.Max(before, Raised((before - WorldLand.Shore) * old.Unit, own, land.PlaceOf(column, row), seed, old.Unit)) : before;
                cells[row * columns + column] = now;
                if (now != before)
                    (firstColumn, firstRow, lastColumn, lastRow) = (Math.Min(firstColumn, column), Math.Min(firstRow, row), Math.Max(lastColumn, column), Math.Max(lastRow, row));
            }
        if (lastColumn < 0)
            throw new InvalidOperationException($"the region \"{region}\" lies on land already: nothing would change");

        Refuse(world, region, continent.Land, land);
        return new(land, Math.Max(0, firstColumn - 1), Math.Max(0, firstRow - 1), Math.Min(columns - 1, lastColumn + 1), Math.Min(rows - 1, lastRow + 1), LostShores(world, old, land, left, top));
    }

    /// <summary>The byte a point of water becomes: the region's own land there, or the smooth joint of the two coasts.</summary>
    static byte Raised(double water, ContinentRegion region, WorldPoint at, int seed, double unit)
    {
        var wander = (ContinentPainting.Noise(at.X / Large, at.Y / Large, seed) * 0.65 + ContinentPainting.Noise(at.X / Small, at.Y / Small, seed + 1) * 0.35 - 0.5) * 2 * Wander;
        double x = Math.Max(region.X0 - at.X, at.X - region.X1) + Round, y = Math.Max(region.Y0 - at.Y, at.Y - region.Y1) + Round;
        var outside = Math.Sqrt(Math.Max(x, 0) * Math.Max(x, 0) + Math.Max(y, 0) * Math.Max(y, 0)) + Math.Min(Math.Max(x, y), 0) - Round;
        var own = Past - outside + wander;
        var value = Math.Max(water, own);
        // Water as deep as the picture tells is any depth: only where both coasts are in sight do they pull each other up.
        var deepest = -WorldLand.Shore * unit;
        var sight = Math.Clamp((Math.Min(water, own) - deepest) / (deepest / -2), 0, 1);
        var near = Math.Max(0, Join - Math.Abs(water - own));
        value += near * near / (4 * Join) * sight;
        return (byte)Math.Clamp(Math.Floor(value / unit + 0.5) + WorldLand.Shore, 0, 2 * WorldLand.Shore);
    }

    static void Refuse(WorldTables world, string region, string name, WorldLand land)
    {
        Continent before = new(world.Without(region)), after = new(world.With(name, land));
        var covered = new OrderedDictionary<string, string>();
        foreach (var kept in NeedingWater(before))
            if (!covered.ContainsKey(kept.What) && Covered(kept, before, after, land.Step) is { } at)
            {
                var there = before.RegionAt(at);
                var local = there.ToLocal(at);
                covered.Add(kept.What, string.Create(CultureInfo.InvariantCulture, $"{kept.What}, at x {at.X:0}, y {at.Y:0} of the continent (x {local.X:0}, y {local.Y:0} of {there.Id})"));
            }
        if (covered.Count > 0)
            throw new InvalidOperationException($"the land for \"{region}\" would cover water that is needed: {string.Join("; ", covered.Values)}. Move the region, or try another seed");
    }

    static IEnumerable<Kept> NeedingWater(Continent continent)
    {
        var ways = new HashSet<(string, string)>();
        foreach (var region in continent.Regions)
        {
            foreach (var place in region.Record.Places)
            {
                if (place.Boat is not { } boat)
                    continue;
                var from = region.ToContinent(place.At);
                yield return new($"the harbour of {place.Name}", [from], (place.Kind == WorldNames.CastleCity ? continent.Record.Keep.CastleCity : continent.Record.Keep.Town) + Clear);
                if (continent.Regions.FirstOrDefault(r => r.Id == boat.Region) is not { } other || other.Record.Places.FirstOrDefault(p => p.Id == boat.Place) is not { } landing)
                    continue;
                // (A boat that goes both ways has a way each: the curve is found from where it starts.)
                var way = SeaWay.Between(continent, from, other.ToContinent(landing.At));
                yield return new($"the boat's way from {place.Name} to {landing.Name}", [.. Enumerable.Range(0, 101).Select(i => way.At(i / 100.0))], Clear);
            }
            foreach (var pier in region.Record.Features.Where(f => f.Feature == WorldNames.Pier))
                yield return new($"a pier in {region.Record.Name}", [region.ToContinent(pier.At)], Clear);
            foreach (var river in region.Record.Rivers)
            {
                var points = river.Points().Select(region.ToContinent).ToArray();
                foreach (var at in points.Where(p => continent.LandAt(p) <= 0))
                    yield return new($"the mouth of {river.Name} in {region.Record.Name}", [at], Clear);
            }
        }
    }

    /// <summary>A place near what needs water that was water and would be land; null: there is none.</summary>
    static WorldPoint? Covered(Kept kept, Continent before, Continent after, double step)
    {
        for (var i = 0; i < kept.Points.Count; i++)
        {
            var (a, b) = (kept.Points[Math.Max(0, i - 1)], kept.Points[i]);
            var parts = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b) / step));
            for (var k = 1; k <= parts; k++)
            {
                WorldPoint middle = new(a.X + (b.X - a.X) * k / parts, a.Y + (b.Y - a.Y) * k / parts);
                for (var y = -kept.Radius; y <= kept.Radius; y += step / 2)
                    for (var x = -kept.Radius; x <= kept.Radius; x += step / 2)
                        if (new WorldPoint(middle.X + x, middle.Y + y) is var at && x * x + y * y <= kept.Radius * kept.Radius && before.LandAt(at) <= 0 && after.LandAt(at) > 0)
                            return at;
            }
        }
        return null;
    }

    /// <summary>The old shores that aren't any more, each stretch of them a line, the longest first.</summary>
    static IReadOnlyList<string> LostShores(WorldTables world, WorldLand old, WorldLand land, int left, int top)
    {
        static bool IsShore(WorldLand of, int column, int row)
        {
            bool Wet(int c, int r) => c < 0 || r < 0 || c >= of.Columns || r >= of.Rows || of.Cells[r * of.Columns + c] <= WorldLand.Shore;
            return !Wet(column, row) && (Wet(column - 1, row) || Wet(column + 1, row) || Wet(column, row - 1) || Wet(column, row + 1));
        }
        var lost = new HashSet<(int Column, int Row)>();
        for (var row = 0; row < old.Rows; row++)
            for (var column = 0; column < old.Columns; column++)
                if (IsShore(old, column, row) && !IsShore(land, column + left, row + top))
                    lost.Add((column, row));
        var stretches = new List<List<(int Column, int Row)>>();
        foreach (var start in lost.OrderBy(p => (p.Row, p.Column)).ToArray())
        {
            if (!lost.Remove(start))
                continue;
            var stretch = new List<(int Column, int Row)> { start };
            for (var i = 0; i < stretch.Count; i++)
                for (var y = -1; y <= 1; y++)
                    for (var x = -1; x <= 1; x++)
                        if ((stretch[i].Column + x, stretch[i].Row + y) is var beside && lost.Remove(beside))
                            stretch.Add(beside);
            stretches.Add(stretch);
        }
        var continent = new Continent(world);
        return
        [
            .. stretches.OrderByDescending(s => s.Count).Select(s =>
            {
                var middle = old.PlaceOf(s[s.Count / 2].Column, s[s.Count / 2].Row);
                WorldPoint first = old.PlaceOf(s.Min(p => p.Column), s.Min(p => p.Row)), last = old.PlaceOf(s.Max(p => p.Column), s.Max(p => p.Row));
                return string.Create(CultureInfo.InvariantCulture, $"{s.Count} points of the shore near {continent.RegionAt(middle).Id} are inland now: x {first.X:0} to {last.X:0}, y {first.Y:0} to {last.Y:0} of the continent");
            }),
        ];
    }

    /// <summary>The regions that <paramref name="description"/> (a land's) says were added, with their seeds, in order.</summary>
    public static IReadOnlyList<(string Region, int Seed)> Added(byte[] description)
    {
        using var document = JsonDocument.Parse(description);
        return document.RootElement.TryGetProperty("grown"u8, out var grown) ? [.. grown.EnumerateArray().Select(g => (g.GetProperty("region"u8).GetString()!, g.GetProperty("seed"u8).GetInt32()))] : [];
    }

    /// <summary>A land's description: where its picture lies, and the regions added to it with their seeds, so it is known how the picture came to be.</summary>
    public static byte[] Describe(WorldLand land, string picture, IReadOnlyList<(string Region, int Seed)> added)
    {
        var text = new StringBuilder(string.Create(CultureInfo.InvariantCulture, $"{{\n  \"x0\": {land.X0},\n  \"y0\": {land.Y0},\n  \"step\": {land.Step},\n  \"unit\": {land.Unit},\n  \"picture\": {JsonSerializer.Serialize(picture)}"));
        if (added.Count > 0)
            text.Append(",\n  \"grown\": [\n").AppendJoin(",\n", added.Select(a => string.Create(CultureInfo.InvariantCulture, $"    {{ \"region\": {JsonSerializer.Serialize(a.Region)}, \"seed\": {a.Seed} }}"))).Append("\n  ]");
        return Encoding.UTF8.GetBytes(text.Append("\n}\n").ToString());
    }
}
