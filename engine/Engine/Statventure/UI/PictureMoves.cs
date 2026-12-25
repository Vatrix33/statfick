using System.Globalization;
using System.Numerics;
using Statventure.Records;

namespace Statventure.UI;

// What moves in a painted picture (GM6-115; Docs/Game/Towns.md, "How it works"): a sheet of cut-outs of it, as a drawn film is laid over its
// ground in cels, and a record that says where each lies and how it moves. MovingPicture draws them.

/// <summary>
/// What moves in a painted picture (record <c>ui.picture-moves</c>): beside <c>&lt;picture&gt;.jpg</c> lie <c>&lt;picture&gt;-moves.png</c>, the sheet
/// with the cut-outs, and <c>&lt;picture&gt;-moves</c>, this record. All places are in the picture's pixels, those on the sheet in the sheet's.
/// </summary>
[Record("ui.picture-moves", 1)]
[Kind("Picture's movement", "ui/images")]
[Help("What moves in a painted picture: its flames, steam, sparks and the light they throw. It lies beside the picture as <picture>-moves, with a sheet of cut-outs, <picture>-moves.png.")]
public sealed record PictureMoves
{
    /// <summary>The most layers a picture has, and the most sparks a layer.</summary>
    internal const int MostLayers = 200, MostSparks = 60;

    [Field(1)] [Help("The picture's width and height, in its pixels: all places are in them.")] public required Vector2 Size { get; init; }

    [Field(2)] [Help("What is laid over the picture, from the back to the front.")] public IReadOnlyList<PictureLayer> Layers { get; init; } = [];

    [Field(3)] [Help("What throws the light, up to three: the first one's share of every point's light is the red of the sheet's map, the second's the green, the third's the blue.")]
    public IReadOnlyList<PictureLight> Lights { get; init; } = [];

    [Field(4)] [Help("The width and height of the map of light, which lies in the sheet's left upper corner and covers the whole picture (needed with lights).")]
    public Vector2 Map { get; init; }

    [Check]
    static void Whole(PictureMoves moves, CheckContext check)
    {
        void Report(string field, string message) => check.Report(RecordPath.Root.Field(field), message);
        if (!PictureLayer.Positive(moves.Size))
            Report(nameof(Size), $"the picture's size {PictureLayer.Pair(moves.Size)} must be two numbers above 0");
        if (moves.Layers.Count > MostLayers)
            Report(nameof(Layers), $"{moves.Layers.Count} layers, at most {MostLayers}");
        if (moves.Lights.Count > 3)
            Report(nameof(Lights), $"{moves.Lights.Count} lights, at most 3: the map has three colours");
        if (moves.Lights.Count > 0 && !PictureLayer.Positive(moves.Map))
            Report(nameof(Map), $"the map's size {PictureLayer.Pair(moves.Map)} must be two numbers above 0");
    }
}

/// <summary>A light that wavers (record <c>ui.picture-light</c>): never brighter than it is painted.</summary>
[Record("ui.picture-light", 1)]
[Help("A light in the picture that wavers: never brighter than it is painted.")]
public sealed record PictureLight(
    [property: Field(1), Help("How much of its light is gone when it is at its dimmest."), Limits(0, 1)] float Strength,
    [property: Field(2), Help("How quickly it wavers: a fire 1, a lantern less."), Limits(0, 10)] float Quick)
{
    [Check]
    static void Sound(PictureLight light, CheckContext check)
    {
        foreach (var (field, message) in (IEnumerable<(string, string)>)[.. PictureLayer.Within("strength", light.Strength, 0, 1), .. PictureLayer.Within("quick", light.Quick, 0, 10)])
            check.Report(RecordPath.Root.Field(field), message);
    }
}

/// <summary>What is laid over a picture (record union <c>ui.picture-layer</c>).</summary>
[Record("ui.picture-layer", 1)]
[Help("A layer over the picture.")]
[Subtype(1, typeof(Still))]
[Subtype(2, typeof(Flame))]
[Subtype(3, typeof(Steam))]
[Subtype(4, typeof(Rising))]
[Subtype(5, typeof(Struck))]
public abstract record PictureLayer
{
    PictureLayer() { }

    /// <summary>What's wrong with it: each problem with the field it names.</summary>
    internal abstract IEnumerable<(string Field, string Message)> Problems();

    /// <summary>A cut-out that stands still: the picture without what moves, or what stands before it.</summary>
    [Record("ui.picture-layer.still", 1)]
    [Help("A cut-out that stands still: the ground behind what moves, painted without it, or what stands before it.")]
    public sealed record Still(
        [property: Field(1), Help("Where it lies in the picture: left, top, right, bottom.")] Vector4 Place,
        [property: Field(2), Help("Where its left upper corner is on the sheet.")] Vector2 Sheet) : PictureLayer
    {
        internal override IEnumerable<(string Field, string Message)> Problems() => Cut(Place, Sheet);
    }

    /// <summary>A painted flame, cut out, which licks: it is bent and drawn out from its foot up.</summary>
    [Record("ui.picture-layer.flame", 1)]
    [Help("A painted flame, cut out: it licks, bent and drawn out from its foot up.")]
    public sealed record Flame(
        [property: Field(1), Help("Where it lies in the picture: left, top, right, bottom.")] Vector4 Place,
        [property: Field(2), Help("Where its left upper corner is on the sheet.")] Vector2 Sheet,
        [property: Field(3), Help("How far down the picture its foot is, which stands still.")] float Foot,
        [property: Field(4), Help("How high it is painted.")] float High,
        [property: Field(5), Help("How wildly it licks: an open fire 1, a candle's flame less than half of that."), Limits(0, 2)] float Strength) : PictureLayer
    {
        internal override IEnumerable<(string Field, string Message)> Problems() => [.. Cut(Place, Sheet), .. Finite("foot", Foot), .. Above("high", High), .. Within("strength", Strength, 0, 2)];
    }

    /// <summary>Steam that rises from a place and thins out.</summary>
    [Record("ui.picture-layer.steam", 1)]
    [Help("Steam that rises from a place and thins out.")]
    public sealed record Steam(
        [property: Field(1), Help("Where it rises from.")] Vector2 At,
        [property: Field(2), Help("How wide it is there.")] float Wide,
        [property: Field(3), Help("How high it rises.")] float High,
        [property: Field(4), Help("Its colour (#rrggbb)."), Colour] string Colour,
        [property: Field(5), Help("How thick it is."), Limits(0, 1)] float Much) : PictureLayer
    {
        internal override IEnumerable<(string Field, string Message)> Problems() =>
            [.. Finite("at", At.X, At.Y), .. Above("wide", Wide), .. Above("high", High), .. Tinted(Colour), .. Within("much", Much, 0, 1)];
    }

    /// <summary>Sparks that climb out of a fire, or glints out of a brew.</summary>
    [Record("ui.picture-layer.rising", 1)]
    [Help("Sparks that climb out of a fire, or glints out of a brew, and go out.")]
    public sealed record Rising(
        [property: Field(1), Help("The middle of where they come from.")] Vector2 At,
        [property: Field(2), Help("How far to each side of it most of them begin.")] float Wide,
        [property: Field(3), Help("How high they climb.")] float High,
        [property: Field(4), Help("How many are in the air at once."), Limits(1, PictureMoves.MostSparks)] int Count,
        [property: Field(5), Help("Their colour when they cool (#rrggbb)."), Colour] string Colour) : PictureLayer
    {
        internal override IEnumerable<(string Field, string Message)> Problems() =>
            [.. Finite("at", At.X, At.Y), .. Above("wide", Wide), .. Above("high", High), .. Within("count", Count, 1, PictureMoves.MostSparks), .. Tinted(Colour)];
    }

    /// <summary>Sparks that fly off hot iron, a few at a time.</summary>
    [Record("ui.picture-layer.struck", 1)]
    [Help("Sparks that fly off hot iron in low arcs, a few now and then.")]
    public sealed record Struck(
        [property: Field(1), Help("Where they fly off.")] Vector2 At,
        [property: Field(2), Help("How far they fly.")] float Reach) : PictureLayer
    {
        internal override IEnumerable<(string Field, string Message)> Problems() => [.. Finite("at", At.X, At.Y), .. Above("reach", Reach)];
    }

    [Check]
    static void Sound(PictureLayer layer, CheckContext check)
    {
        foreach (var (field, message) in layer.Problems())
            check.Report(RecordPath.Root.Field(field), message);
    }

    static IEnumerable<(string Field, string Message)> Cut(Vector4 place, Vector2 sheet)
    {
        if (!(float.IsFinite(place.X) && float.IsFinite(place.Y) && float.IsFinite(place.Z) && float.IsFinite(place.W) && place.Z > place.X && place.W > place.Y))
            yield return ("place", $"its place ({Number(place.X)}, {Number(place.Y)}, {Number(place.Z)}, {Number(place.W)}) must be left, top, right, bottom");
        if (!(float.IsFinite(sheet.X) && float.IsFinite(sheet.Y) && sheet.X >= 0 && sheet.Y >= 0))
            yield return ("sheet", $"its corner on the sheet {Pair(sheet)} must be two numbers, 0 or more");
    }

    static IEnumerable<(string Field, string Message)> Finite(string field, params ReadOnlySpan<float> values)
    {
        foreach (var value in values)
            if (!float.IsFinite(value))
                return [(field, $"{Number(value)} isn't a place in the picture")];
        return [];
    }

    static IEnumerable<(string Field, string Message)> Above(string field, float value) =>
        float.IsFinite(value) && value > 0 ? [] : [(field, $"{Number(value)} must be a number above 0")];

    internal static IEnumerable<(string Field, string Message)> Within(string field, float value, float min, float max) =>
        value >= min && value <= max ? [] : [(field, $"{Number(value)} isn't from {Number(min)} to {Number(max)}")];

    static IEnumerable<(string Field, string Message)> Tinted(string colour) =>
        Rgb(colour) is null ? [("colour", $"\"{colour}\" isn't a colour (#rrggbb)")] : [];

    /// <summary>A colour "#rrggbb" from 0 to 1, or null when it is none.</summary>
    internal static Vector3? Rgb(string colour) =>
        colour is ['#', _, _, _, _, _, _] && uint.TryParse(colour.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb)
            ? new Vector3(rgb >> 16, (rgb >> 8) & 255, rgb & 255) / 255 : null;

    internal static bool Positive(Vector2 size) => float.IsFinite(size.X) && float.IsFinite(size.Y) && size.X > 0 && size.Y > 0;

    internal static string Pair(Vector2 value) => $"({Number(value.X)}, {Number(value.Y)})";

    static string Number(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
