using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Graphics;
using Statventure.Render3D;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// The stage's drawings as models (GM5 step D1): each picture of a <see cref="StageDrawing"/> flat shapes one before the other,
/// a metre across, in one even colour each, lined with ink as the figures are, or glowing. Made once for each drawing, colouring and
/// manner, and held until the battle is left.
/// </summary>
sealed class StageDrawings(GpuDevice device) : IDisposable
{
    /// <summary>Each shape lies this far before the one under it, as a share of the drawing's size.</summary>
    const float Before = .004f;

    readonly Dictionary<(StageDrawing Drawing, string Colours, bool Ink, bool Glows), Model?[]> _made = [];

    /// <summary>The pictures of <paramref name="drawing"/> as <paramref name="part"/> wants them; none for an empty one.</summary>
    public IReadOnlyList<Model?> Of(StageDrawing drawing, StagePart.Drawn part)
    {
        var key = (drawing, string.Join(' ', part.Colours.OrderBy(colour => colour.Key, StringComparer.Ordinal).Select(colour => colour.Key + colour.Value)), part.Ink, part.Glows);
        if (!_made.TryGetValue(key, out var models))
            _made[key] = models = [.. drawing.Pictures.Select(picture => Flat(picture, part.Colours, part.Ink, part.Glows) is { } data ? Model.Create(device, data) : null)];
        return models;
    }

    /// <summary>A picture as a flat model in the plane X, Y (Y up), facing +Z; a colour nobody gave is the ink's black.</summary>
    internal static ModelData? Flat(StagePicture picture, IReadOnlyDictionary<string, string> colours, bool ink, bool glows)
    {
        List<ModelPrimitive> primitives = [];
        List<ModelMaterial> materials = [];
        foreach (var shape in picture.Shapes)
        {
            List<Vector3> points = [];
            List<uint> corners = [];
            foreach (var outline in shape.Outlines())
            {
                var first = (uint)points.Count;
                var piece = Simple(outline);
                foreach (var corner in Triangles(piece))
                    corners.Add(first + (uint)corner);
                points.AddRange(piece.Select(at => new Vector3(at.X / 100, -at.Y / 100, primitives.Count * Before)));
            }
            if (corners.Count == 0)
                continue;
            var colour = Colors.LinearFromHex(colours.GetValueOrDefault(shape.Colour, "#000000"));
            primitives.Add(new() { Positions = [.. points], Normals = [.. points.Select(_ => Vector3.UnitZ)], Indices = [.. corners], Material = materials.Count });
            // (Lit by nothing: the drawing's colours are the ones seen. What glows is its light alone, the engine's halo around it.)
            materials.Add(glows
                ? new($"{shape.Colour}.{materials.Count}", new(0, 0, 0, 1), true) { Emission = new(colour.X, colour.Y, colour.Z), Hatch = false }
                : new($"{shape.Colour}.{materials.Count}", colour, true) { Unlit = true, Hatch = false });
        }
        if (primitives.Count == 0)
            return null;
        return new()
        {
            Nodes = [new("drawing", -1, [], Matrix4x4.Identity, Vector3.Zero, Quaternion.Identity, Vector3.One, 0, -1) { Ink = ink }],
            Meshes = [new("drawing", primitives)],
            Materials = materials,
            Skins = [],
            Roots = [0],
        };
    }

    /// <summary>An outline's corners once each: no two alike beside each other, the last not the first again.</summary>
    internal static List<Vector2> Simple(List<Vector2> outline)
    {
        List<Vector2> corners = [];
        foreach (var at in outline)
            if (corners.Count == 0 || Vector2.DistanceSquared(corners[^1], at) > 1e-6f)
                corners.Add(at);
        while (corners.Count > 1 && Vector2.DistanceSquared(corners[^1], corners[0]) <= 1e-6f)
            corners.RemoveAt(corners.Count - 1);
        return corners;
    }

    /// <summary>
    /// The triangles that fill an outline that doesn't cross itself, as its corners' numbers: an ear is cut off again and again (a corner
    /// that turns outward with no other corner in its triangle). One that does cross itself is filled as far as that goes.
    /// </summary>
    internal static List<int> Triangles(IReadOnlyList<Vector2> outline)
    {
        List<int> triangles = [], left = [.. Enumerable.Range(0, outline.Count)];
        var area = 0f;
        for (var i = 0; i < outline.Count; i++)
            area += Cross(outline[i], outline[(i + 1) % outline.Count]);
        var way = area < 0 ? -1 : 1;
        while (left.Count >= 3)
        {
            var ear = -1;
            for (var i = 0; i < left.Count && ear < 0; i++)
            {
                var (a, b, c) = (outline[left[(i + left.Count - 1) % left.Count]], outline[left[i]], outline[left[(i + 1) % left.Count]]);
                if (Cross(b - a, c - b) * way <= 0)
                    continue;
                if (!left.Any(other => outline[other] is var at && at != a && at != b && at != c && Inside(at, a, b, c, way)))
                    ear = i;
            }
            // Corners in one line, or crossed: that corner alone goes.
            var cut = ear >= 0 ? ear : left.Count - 1;
            if (ear >= 0)
                triangles.AddRange([left[(cut + left.Count - 1) % left.Count], left[cut], left[(cut + 1) % left.Count]]);
            left.RemoveAt(cut);
        }
        return triangles;
    }

    static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    static bool Inside(Vector2 at, Vector2 a, Vector2 b, Vector2 c, int way) =>
        Cross(b - a, at - a) * way >= 0 && Cross(c - b, at - b) * way >= 0 && Cross(a - c, at - c) * way >= 0;

    public void Dispose()
    {
        foreach (var model in _made.Values.SelectMany(models => models))
            model?.Dispose();
        _made.Clear();
    }
}
