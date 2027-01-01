using System.Globalization;
using System.Text.Json;
using Brutal.StbApi;

namespace Statventure.Game.Data.World;

/// <summary>A place down a region's map and the place down its pictures that lies there, both in the region's units (<see cref="WorldTerrain.Lies"/>).</summary>
public readonly record struct WorldTerrainFrame(double Map, double Picture);

/// <summary>
/// A region's ground as its sources hold it (GM4 step B4; Docs/Assets.md, "The regions' ground"): a grid of cells every
/// <see cref="Step"/> of the region's units from (<see cref="X0"/>, <see cref="Y0"/>), row by row, each with a height, a cover
/// (<see cref="WorldCover"/>) with one of the region's tones, and the depth of water that is the region's own (its lakes and
/// pools; the sea is the land's, <see cref="WorldLand"/>). Read from a description <c>&lt;name&gt;.ground.json</c> and the
/// pictures it names. The bake reads it; the game reads what is baked.
/// </summary>
public sealed class WorldTerrain
{
    /// <summary>The byte of water from which a cell is water.</summary>
    public const byte Wet = 128;

    /// <summary>What a colour of the ground's picture stands for: a cover and the name of its tone in the region's record.</summary>
    public readonly record struct Kind(string Colour, string Cover, string Tone);

    public required double X0 { get; init; }
    public required double Y0 { get; init; }

    /// <summary>The distance between two cells, in the region's units.</summary>
    public required double Step { get; init; }
    public required int Columns { get; init; }
    public required int Rows { get; init; }

    /// <summary>Each cell's height in metres (nothing where there is no ground).</summary>
    public required float[] Heights { get; init; }

    /// <summary>Each cell's kind of ground: 0 where there is none, else one more than its place in <see cref="Kinds"/>.</summary>
    public required byte[] Grounds { get; init; }
    public required IReadOnlyList<Kind> Kinds { get; init; }

    /// <summary>Each cell's own water, <see cref="Wet"/> and more where it is water, the more the deeper; empty for a region without any.</summary>
    public required byte[] Water { get; init; }

    /// <summary>
    /// Two places down the region's map and the rows of the pictures' places that lie there, in the region's units: between and past them it goes
    /// evenly, so pictures drawn in another frame than their neighbours' can be laid into the neighbours'. Null: they lie as they are.
    /// </summary>
    public (WorldTerrainFrame North, WorldTerrainFrame South)? Lies { get; init; }

    /// <summary>The place in the pictures that lies at a place of the region's map.</summary>
    public WorldPoint InPictures(WorldPoint local)
    {
        if (Lies is not var (north, south))
            return local;
        // South of a frame that ends where the two agree the pictures go on as they are.
        if (south.Map == south.Picture && local.Y >= south.Map)
            return local;
        return local with { Y = north.Picture + (local.Y - north.Map) * (south.Picture - north.Picture) / (south.Map - north.Map) };
    }

    /// <summary>The kind of ground of the cell at a column and row; null where there is none.</summary>
    public Kind? At(int column, int row) => Grounds[row * Columns + column] is var ground and > 0 ? Kinds[ground - 1] : null;

    /// <summary>The ground called <paramref name="name"/> out of the first of the folders that has it; null: none has.</summary>
    public static WorldTerrain? FromFolders(IEnumerable<string> folders, string name)
    {
        foreach (var folder in folders)
            if (Path.Combine(folder, name + ".ground.json") is var file && File.Exists(file))
                try
                {
                    return FromDescription(File.ReadAllBytes(file), picture => File.ReadAllBytes(Path.Combine(folder, picture)));
                }
                catch (Exception problem) when (problem is InvalidDataException or JsonException or IOException)
                {
                    throw new InvalidDataException($"{file}: {problem.Message}", problem);
                }
        return null;
    }

    /// <summary>
    /// The ground from its description's bytes, the pictures read by name through <paramref name="read"/>, all of one size. An
    /// <see cref="InvalidDataException"/> (a <see cref="JsonException"/> for text that isn't JSON) when it can't be used.
    /// </summary>
    public static WorldTerrain FromDescription(byte[] description, Func<string, byte[]> read)
    {
        using var document = JsonDocument.Parse(description);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("the description isn't a JSON object");
        double x0 = Number(root, "x0"), y0 = Number(root, "y0"), step = Number(root, "step"), perMetre = Number(root, "perMetre"), lowest = Number(root, "lowest");
        if (!(step > 0) || !(perMetre > 0))
            throw new InvalidDataException($"\"{(step > 0 ? "perMetre" : "step")}\" must be above 0");
        var kinds = new List<Kind>();
        var byColour = new Dictionary<int, byte>();
        if (!root.TryGetProperty("grounds"u8, out var grounds) || grounds.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("the description has no list \"grounds\"");
        foreach (var ground in grounds.EnumerateArray())
        {
            var kind = new Kind(Text(ground, "colour"), Text(ground, "cover"), Text(ground, "tone"));
            if (kind.Colour.Length != 7 || kind.Colour[0] != '#' || !int.TryParse(kind.Colour.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var colour))
                throw new InvalidDataException($"\"{kind.Colour}\" isn't a colour (#rrggbb)");
            if (colour == 0)
                throw new InvalidDataException("black is where there is no ground: a ground can't have it");
            if (kinds.Count == byte.MaxValue)
                throw new InvalidDataException($"more than {byte.MaxValue} grounds");
            kinds.Add(kind);
            if (!byColour.TryAdd(colour, (byte)kinds.Count))
                throw new InvalidDataException($"two grounds have the colour {kind.Colour}");
        }

        var name = Text(root, "heights");
        var image = Stb.Load16FromMemory(read(name), 1);
        if (image.IsNull())
            throw new InvalidDataException($"the picture {name} isn't an image stb_image reads");
        float[] heights;
        int columns = image.Width, rows = image.Height;
        try
        {
            var values = image.AsSpan();
            heights = new float[values.Length];
            for (var i = 0; i < heights.Length; i++)
                heights[i] = (float)(values[i] / perMetre + lowest);
        }
        finally
        {
            image.Dispose();
        }

        name = Text(root, "ground");
        var cells = new byte[heights.Length];
        var picture = Picture(name, 3);
        for (int i = 0, last = 0, ground = 0; i < cells.Length; i++)
        {
            var colour = picture[i * 3] << 16 | picture[i * 3 + 1] << 8 | picture[i * 3 + 2];
            if (colour != last)
            {
                if (colour != 0 && !byColour.ContainsKey(colour))
                    throw new InvalidDataException($"the picture {name} has the colour #{colour:x6} at {i % columns}, {i / columns}, which is none of the grounds'");
                (last, ground) = (colour, colour == 0 ? 0 : byColour[colour]);
            }
            cells[i] = (byte)ground;
        }
        return new()
        {
            Lies = Frame(root), X0 = x0, Y0 = y0, Step = step, Columns = columns, Rows = rows, Heights = heights, Grounds = cells, Kinds = kinds,
            Water = root.TryGetProperty("water"u8, out _) ? Picture(Text(root, "water"), 1) : [],
        };

        byte[] Picture(string file, int channels)
        {
            var loaded = Stb.LoadFromMemory(read(file), channels);
            if (loaded.IsNull())
                throw new InvalidDataException($"the picture {file} isn't an image stb_image reads");
            try
            {
                return (loaded.Width, loaded.Height) == (columns, rows)
                    ? loaded.AsSpan().ToArray()
                    : throw new InvalidDataException($"the picture {file} is {loaded.Width} × {loaded.Height}, the heights' {columns} × {rows}");
            }
            finally
            {
                loaded.Dispose();
            }
        }
    }

    /// <summary>The optional <c>lies</c>: two pairs of a place down the map and the pictures' place there, the northern first.</summary>
    static (WorldTerrainFrame, WorldTerrainFrame)? Frame(JsonElement root)
    {
        if (!root.TryGetProperty("lies"u8, out var lies))
            return null;
        static bool IsPair(JsonElement pair) => pair.ValueKind == JsonValueKind.Array && pair.GetArrayLength() == 2 && pair.EnumerateArray().All(n => n.ValueKind == JsonValueKind.Number);
        if (lies.ValueKind != JsonValueKind.Array || lies.GetArrayLength() != 2 || !lies.EnumerateArray().All(IsPair))
            throw new InvalidDataException("\"lies\" isn't two pairs of numbers, [[map, picture], [map, picture]]");
        WorldTerrainFrame Of(JsonElement pair) => new(pair[0].GetDouble(), pair[1].GetDouble());
        var (north, south) = (Of(lies[0]), Of(lies[1]));
        return north.Map < south.Map && north.Picture < south.Picture ? (north, south) : throw new InvalidDataException("\"lies\" must go down the map and the pictures both, the northern place first");
    }

    static double Number(JsonElement root, string key) =>
        root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : throw new InvalidDataException($"the description has no number \"{key}\"");

    static string Text(JsonElement holder, string key) =>
        holder.ValueKind == JsonValueKind.Object && holder.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : throw new InvalidDataException($"the description has no string \"{key}\"");
}
