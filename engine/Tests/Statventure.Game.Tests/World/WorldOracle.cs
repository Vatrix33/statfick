using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Point = Statventure.Game.Tests.OldWorld.Point;

namespace Statventure.Game.Tests;

/// <summary>
/// The old world's oracle results as the port's tests read them (GM4 step A1; Docs/Game/World.md, "How it works", "A1"):
/// Reference/old-game/world-*.json, made by the modules of the same names (Tools/OldGameOracle/modules/; each one's head
/// says what its cases hold) over the old regions, frozen in <see cref="OldWorld"/>. This is the reading of the forms that
/// keep them small (Tools/OldGameOracle/shared/world-cases.cjs writes them): run-length texts, digests of numbers, routes
/// told by their measures and the lettered grids, given back point by point.
/// </summary>
static class WorldOracle
{
    /// <summary>A module's cases of one part, in the order they were made.</summary>
    public static IEnumerable<(JsonElement Input, JsonElement Output)> Cases(string module, string part) =>
        OldGameReference.Load(module).Cases.Where(c => c.Input.GetProperty("part").GetString() == part);

    /// <summary>A run-length text whole: "a3Bc2" is "aaaBcc".</summary>
    public static string Runs(string text)
    {
        var whole = new StringBuilder();
        for (var i = 0; i < text.Length;)
        {
            var letter = text[i++];
            var digits = i;
            while (i < text.Length && char.IsAsciiDigit(text[i])) i++;
            whole.Append(letter, digits == i ? 1 : int.Parse(text.AsSpan(digits, i - digits)));
        }
        return whole.ToString();
    }

    /// <summary>The first 16 hex digits of the SHA-256 of the numbers as little-endian doubles, −0 as 0: two lists have the
    /// same digest when every number is the same double.</summary>
    public static string Digest(IEnumerable<double> numbers)
    {
        var bytes = new List<byte>();
        Span<byte> one = stackalloc byte[8];
        foreach (var number in numbers)
        {
            BinaryPrimitives.WriteDoubleLittleEndian(one, number + 0.0);
            bytes.AddRange(one);
        }
        return Convert.ToHexStringLower(SHA256.HashData([.. bytes]))[..16];
    }

    public static string Digest(IEnumerable<Point> points) => Digest(points.SelectMany(p => new[] { p.X, p.Y }));

    /// <summary>
    /// A route's measures: how many points it has (the start isn't one), its length in km, its minutes at the case's travel
    /// bonus and the digest of its points. A caravan's trip is compared whole, made by <see cref="Of"/>; a way the port
    /// plans takes at most these minutes over the same land and may be another (GM4-53).
    /// </summary>
    public sealed record Route(int Points, double Km, double Minutes, string Digest)
    {
        public static Route? Of(IReadOnlyList<Point> points, double km, double minutes) => points.Count == 0 ? null : new(points.Count, km, minutes, WorldOracle.Digest(points));

        /// <summary>The oracle's [points, km, minutes, digest]; null where the old planner found no way.</summary>
        public static Route? Read(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null
            : new(value[0].GetInt32(), OldGameReference.Number(value[1]), OldGameReference.Number(value[2]), value[3].GetString()!);
    }

    /// <summary>A travel bonus: km/h everywhere, on rivers, and whether the carriage is driven.</summary>
    public readonly record struct Bonus(double All, double River, bool Carriage)
    {
        /// <summary>The oracle's { all, river, carriage }, or a plain number for <c>all</c> (the old short form).</summary>
        public static Bonus Read(JsonElement value) => value.ValueKind == JsonValueKind.Number ? new(value.GetDouble(), 0, false)
            : new(value.GetProperty("all").GetDouble(), value.GetProperty("river").GetDouble(), value.GetProperty("carriage").GetDouble() > 0);
    }

    /// <summary>What the old game says of a point of a region's ground: its terrain, its zone, the speed on foot in km/h and
    /// whether the carriage may go there.</summary>
    public sealed record Spot(string Terrain, string Zone, double Speed, bool Carriage);

    /// <summary>Every point of <c>world-zones</c>' grids (20 units apart) or of its pairs either side of a line, in the
    /// region's own units, with the old game's answer.</summary>
    public static IEnumerable<(string Region, Point At, Spot Spot)> Grids()
    {
        foreach (var (input, output) in Cases("world-zones", "grid"))
        {
            var region = input.GetProperty("region").GetString()!;
            double x = input.GetProperty("x").GetDouble(), y = input.GetProperty("y").GetDouble(), step = input.GetProperty("step").GetDouble();
            var legend = Legend(output);
            var row = 0;
            foreach (var text in output.GetProperty("rows").EnumerateArray())
            {
                var letters = Runs(text.GetString()!);
                for (var column = 0; column < letters.Length; column++) yield return (region, new(x + column * step, y + row * step), legend[letters[column] - 'a']);
                row++;
            }
        }
    }

    /// <inheritdoc cref="Grids"/>
    public static IEnumerable<(string Region, Point At, Spot Spot)> Lines()
    {
        foreach (var (input, output) in Cases("world-zones", "lines"))
        {
            var region = input.GetProperty("region").GetString()!;
            var legend = Legend(output);
            var letters = output.GetProperty("points").GetString()!;
            var points = input.GetProperty("points");
            if (letters.Length != points.GetArrayLength()) throw new FormatException($"{region}: {letters.Length} answers for {points.GetArrayLength()} points");
            for (var i = 0; i < letters.Length; i++) yield return (region, OldWorld.PointOf(points[i]), legend[letters[i] - 'a']);
        }
    }

    static Spot[] Legend(JsonElement output) =>
        [.. output.GetProperty("legend").EnumerateArray().Select(g => new Spot(g[0].GetString()!, g[1].GetString()!, g[2].GetDouble(), g[3].GetBoolean()))];

    /// <summary>Every point of <c>world-land</c>'s grid (64 units apart, over the whole land and one step past it), on the
    /// continent: the region it belongs to and whether it can be stood on.</summary>
    public static IEnumerable<(Point At, string Region, bool Passable)> Territory()
    {
        const double step = 64, off = 0.37;
        foreach (var (input, output) in Cases("world-land", "row"))
        {
            var y = input.GetProperty("y").GetDouble();
            var letters = Runs(output.GetString()!);
            for (var column = 0; column < letters.Length; column++)
                yield return (new(OldWorld.Land.X0 + (column - 1) * step + off, y), OldWorld.Constants.TieOrder[char.ToLowerInvariant(letters[column]) - 'a'], char.IsAsciiLetterUpper(letters[column]));
        }
    }
}
