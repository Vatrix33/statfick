using System.Numerics;
using Statventure.Core;

namespace Statventure.Canvas;

/// <summary>A clip of a masked shape: a closed path kept, or cut away (<paramref name="Difference"/>), antialiased or by pixel centres.</summary>
public sealed record PathClip(Path Path, bool Difference, bool Antialiased);

/// <summary>A shape of a masked draw: a path filled (non-zero), or stroked with <paramref name="Stroke"/>, under its clips.</summary>
public sealed record MaskedShape(Path Path, StrokeStyle? Stroke, IReadOnlyList<PathClip> Clips);

/// <summary>
/// A masked draw: its shapes in one colour, and the clips of them all, applied once to what they cover together (Blink's
/// clip layer: a rounded box's outer edge over its background and border as one, BoxFragmentPainter's
/// kBackgroundBleedClipLayer).
/// </summary>
public sealed record MaskedDraw(Color Color, IReadOnlyList<MaskedShape> Shapes, IReadOnlyList<PathClip> Clips);

public sealed partial class Canvas
{
    /// <summary>The cache key of a masked draw: its shapes (compared item by item) and where the pixels fall.</summary>
    sealed class MaskKey(IReadOnlyList<MaskedShape> shapes, IReadOnlyList<PathClip> clips, Vector4 linear, Vector2 fraction) : IEquatable<MaskKey>
    {
        readonly int _hash = Hash(shapes, clips, linear, fraction);

        static int Hash(IReadOnlyList<MaskedShape> shapes, IReadOnlyList<PathClip> clips, Vector4 linear, Vector2 fraction)
        {
            var hash = new HashCode();
            hash.Add(linear);
            hash.Add(fraction);
            foreach (var clip in clips)
                hash.Add(clip);
            foreach (var shape in shapes)
            {
                hash.Add(shape.Path);
                hash.Add(shape.Stroke);
                foreach (var clip in shape.Clips)
                    hash.Add(clip);
            }
            return hash.ToHashCode();
        }

        public bool Equals(MaskKey? other) =>
            other is not null && _hash == other._hash && linear == other.Linear && fraction == other.Fraction && shapes.Count == other.Shapes.Count
            && clips.SequenceEqual(other.Clips)
            && shapes.Zip(other.Shapes).All(pair => pair.First.Path.Equals(pair.Second.Path) && Equals(pair.First.Stroke, pair.Second.Stroke)
                && pair.First.Clips.SequenceEqual(pair.Second.Clips));

        public IReadOnlyList<MaskedShape> Shapes => shapes;
        public IReadOnlyList<PathClip> Clips => clips;
        public Vector4 Linear => linear;
        public Vector2 Fraction => fraction;
        public override bool Equals(object? obj) => Equals(obj as MaskKey);
        public override int GetHashCode() => _hash;
    }

    readonly Dictionary<MaskKey, (int Generation, AtlasEntry Entry, Vector2 Origin)> _maskCache = [];

    /// <summary>
    /// Shapes drawn one over another in one colour, each under its own clips (GM3 step 24: Blink's dashed border sides,
    /// each a stroke under the box's rounded clips and the side's own): each shape's coverage the path's times its clips'
    /// (a cut-away clip's taken from one; one by pixel centres is 0 or 1), the shapes' together as opaque draws of one
    /// colour cover (one less the product of what each leaves), times the coverage of the clips of them all
    /// (<paramref name="clips"/>, a clip layer's), drawn as one coverage mask. <paramref name="toLocal"/> takes the shapes'
    /// units to the canvas's.
    /// </summary>
    public void FillMasked(IReadOnlyList<MaskedShape> shapes, Brush brush, Matrix3x2 toLocal, IReadOnlyList<PathClip>? clips = null)
    {
        clips ??= [];
        if (shapes.Count == 0)
            return;
        var m = toLocal * _transform * Matrix3x2.CreateScale(Scale);
        var fraction = new Vector2(Quantize(m.M31 - MathF.Floor(m.M31), 4), Quantize(m.M32 - MathF.Floor(m.M32), 4));
        var linear = new Vector4(Quantize(m.M11, 1000), Quantize(m.M12, 1000), Quantize(m.M21, 1000), Quantize(m.M22, 1000));
        var whole = new Vector2(MathF.Floor(m.M31), MathF.Floor(m.M32));
        var key = new MaskKey(shapes, clips, linear, fraction);
        if (!_maskCache.TryGetValue(key, out var cached) || cached.Generation != Atlas.Generation)
        {
            var local = new Matrix3x2(linear.X, linear.Y, linear.Z, linear.W, fraction.X, fraction.Y);
            var scale = MathF.Sqrt(MathF.Abs(linear.X * linear.W - linear.Y * linear.Z));
            var polygons = shapes.Select(shape =>
            {
                var contours = shape.Path.Flatten(local);
                return shape.Stroke is { } stroke
                    ? PathRasterizer.Stroke(contours, stroke with { Width = stroke.Width * scale })
                    : contours.Select(c => (IReadOnlyList<Vector2>)c.Points).ToList();
            }).ToList();
            var min = new Vector2(float.MaxValue);
            var max = new Vector2(float.MinValue);
            foreach (var list in polygons)
                foreach (var polygon in list)
                    foreach (var point in polygon)
                    {
                        min = Vector2.Min(min, point);
                        max = Vector2.Max(max, point);
                    }
            if (min.X > max.X)
                return;
            var origin = new Vector2(MathF.Floor(min.X) - 1, MathF.Floor(min.Y) - 1);
            var width = (int)(MathF.Ceiling(max.X) - origin.X) + 1;
            var height = (int)(MathF.Ceiling(max.Y) - origin.Y) + 1;
            if (width <= 0 || height <= 0 || width > Atlas.PageSize - 2 || height > Atlas.PageSize - 2)
                return;
            // What the shapes leave uncovered, multiplied shape by shape.
            var left = new float[width * height];
            Array.Fill(left, 1f);
            for (var s = 0; s < shapes.Count; s++)
            {
                var coverage = PathRasterizer.Fill(polygons[s].Select(p => (IReadOnlyList<Vector2>)p.Select(q => q - origin).ToList()), width, height, FillRule.NonZero);
                var shape = new float[width * height];
                for (var i = 0; i < shape.Length; i++)
                    shape[i] = coverage[i] / 255f;
                foreach (var clip in shapes[s].Clips)
                    ApplyClip(clip, shape);
                for (var i = 0; i < left.Length; i++)
                    left[i] *= 1 - shape[i];
            }
            var covered = new float[width * height];
            for (var i = 0; i < covered.Length; i++)
                covered[i] = 1 - left[i];
            foreach (var clip in clips)
                ApplyClip(clip, covered);
            var mask = new byte[width * height];
            for (var i = 0; i < mask.Length; i++)
                mask[i] = (byte)MathF.Round(covered[i] * 255f);

            // A clip's coverage multiplied into a grid of coverage (a cut-away clip's taken from one; one by pixel centres
            // is 0 or 1).
            void ApplyClip(PathClip clip, float[] coverage)
            {
                var clipCoverage = ClipCoverage(clip.Path.Flatten(local), origin, width, height);
                for (var i = 0; i < coverage.Length; i++)
                {
                    var c = clipCoverage[i] / 255f;
                    if (!clip.Antialiased)
                        c = c >= 0.5f ? 1 : 0;
                    coverage[i] *= clip.Difference ? 1 - c : c;
                }
            }
            cached = (Atlas.Generation, Atlas.Add(width, height, mask), origin);
            _maskCache[key] = cached;
        }
        var entry = cached.Entry;
        var pixels = new RectF(whole.X + cached.Origin.X, whole.Y + cached.Origin.Y, entry.Width, entry.Height);
        var primitive = PixelPrimitive(pixels, KindCoverage);
        primitive.Texture = (uint)entry.TextureIndex;
        primitive.Uv = new Vector4(entry.U0, entry.V0, entry.U1, entry.V1);
        primitive.ColorMatrix = CurrentMatrix();
        primitive.Color = brush.Color.Premultiplied;
        Add(primitive);
    }

    /// <summary>A clip path's coverage of a grid at <paramref name="origin"/>: its contours cut to the grid first (the rasterizer takes points inside it).</summary>
    static byte[] ClipCoverage(List<(List<Vector2> Points, bool Closed)> contours, Vector2 origin, int width, int height)
    {
        var inside = new List<IReadOnlyList<Vector2>>();
        foreach (var (points, _) in contours)
        {
            var polygon = points.Select(p => p - origin).ToList();
            polygon = CutPolygon(polygon, p => p.X, 0, true);
            polygon = CutPolygon(polygon, p => p.X, width, false);
            polygon = CutPolygon(polygon, p => p.Y, 0, true);
            polygon = CutPolygon(polygon, p => p.Y, height, false);
            if (polygon.Count >= 3)
                inside.Add(polygon);
        }
        return PathRasterizer.Fill(inside, width, height, FillRule.NonZero);
    }

    /// <summary>One edge of Sutherland–Hodgman: the polygon on the side of <paramref name="limit"/> kept (above it, or below).</summary>
    static List<Vector2> CutPolygon(List<Vector2> polygon, Func<Vector2, float> axis, float limit, bool above)
    {
        if (polygon.Count == 0)
            return polygon;
        bool In(Vector2 p) => above ? axis(p) >= limit : axis(p) <= limit;
        var result = new List<Vector2>(polygon.Count + 4);
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            var aIn = In(a);
            var bIn = In(b);
            if (aIn)
                result.Add(a);
            if (aIn != bIn)
            {
                var t = (limit - axis(a)) / (axis(b) - axis(a));
                result.Add(a + (b - a) * t);
            }
        }
        return result;
    }
}
