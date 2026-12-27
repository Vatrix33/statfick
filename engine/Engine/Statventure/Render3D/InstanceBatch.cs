using System.Numerics;
using System.Runtime.InteropServices;
using Brutal.VulkanApi;
using Statventure.Graphics;

namespace Statventure.Render3D;

/// <summary>
/// Where one instance stands (Docs/Renderer-3D.md, "Instances"): the place of its model's origin, its turn about the upright
/// axis in radians (counter-clockwise seen from above) and its size (1: as modelled, on every axis alike).
/// </summary>
public readonly record struct Placement(Vector3 Place, float Turn = 0, float Size = 1)
{
    /// <summary>Which of the draw's tones it wears (<see cref="DrawItem.Tones"/>; counted round past the last).</summary>
    public int Tone { get; init; }

    /// <summary>
    /// When it goes as a draw is thinned, 0 to 1 (<see cref="DrawItem.Shown"/>): the lowest stay longest. Ranks spread evenly
    /// from 0 to 1 make the share shown the share of the instances drawn.
    /// </summary>
    public float Rank { get; init; }

    /// <summary>Its model matrix, as a model drawn on its own at this place would have it.</summary>
    public Matrix4x4 Matrix => Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Place);
}

/// <summary>An upright box: its lowest and its highest corner.</summary>
readonly record struct Box(Vector3 Min, Vector3 Max)
{
    public static readonly Box Empty = new(new(float.MaxValue), new(float.MinValue));

    public Vector3 Corner(int corner) => new((corner & 1) == 0 ? Min.X : Max.X, (corner & 2) == 0 ? Min.Y : Max.Y, (corner & 4) == 0 ? Min.Z : Max.Z);

    public Box With(Vector3 point) => new(Vector3.Min(Min, point), Vector3.Max(Max, point));

    public Box With(in Box other) => new(Vector3.Min(Min, other.Min), Vector3.Max(Max, other.Max));

    /// <summary>The box round it once <paramref name="matrix"/> has moved it.</summary>
    public Box Through(in Matrix4x4 matrix)
    {
        var box = Empty;
        for (var corner = 0; corner < 8; corner++)
            box = box.With(Vector3.Transform(Corner(corner), matrix));
        return box;
    }
}

/// <summary>
/// The places of one thing that stands in many (Docs/Renderer-3D.md, "Instances"): in the GPU's memory once, drawn by any
/// number of draw items (<see cref="DrawItem.Instances"/>: a model's materials, its levels), each in one call however many
/// there are. They are kept by buckets, squares of the ground (<see cref="BucketSize"/>), so that a view and a shadow map take
/// or leave out a bucket at a time; in a bucket by their rank, so that a thinned draw takes the first of each.
/// </summary>
public sealed class InstanceBatch : IDisposable
{
    /// <summary>A placement as mesh_instances.glsl reads it (32 bytes): its size times its turn's cosine and sine lie ready.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct PlacementData
    {
        public Vector3 Place;
        public float Across;
        public float Along;
        public float Size;
        public float Rank;
        public uint Tone;
    }

    /// <summary>One bucket: a run of the batch's instances, by rank.</summary>
    internal readonly record struct Bucket(int First, int Count);

    /// <summary>
    /// The buckets' boxes in the world for one mesh drawn at the placements, and the one round them all; and in the light's
    /// view, for as long as the light stays where it is.
    /// </summary>
    internal sealed class Boxes(Box whole, Box[] buckets)
    {
        Matrix4x4 _light;
        Box[]? _inLight;

        public Box Whole { get; } = whole;
        public Box[] Buckets { get; } = buckets;

        public Box[] InLight(in Matrix4x4 view)
        {
            if (_inLight is null || _light != view)
            {
                _inLight ??= new Box[Buckets.Length];
                for (var b = 0; b < Buckets.Length; b++)
                    _inLight[b] = Buckets[b].Through(view);
                _light = view;
            }
            return _inLight;
        }
    }

    /// <summary>How many instances a bucket holds on average when no size is given (measured: Docs/Renderer-3D.md, "Instances, what they cost").</summary>
    const int PerBucket = 32;

    /// <summary>How many meshes' boxes a batch keeps; past them it starts anew, as a mesh that turns (a mill's sails) has others each frame.</summary>
    internal const int BoxesKept = 64;

    readonly PlacementData[] _placements;
    readonly Dictionary<(Vector3 Min, Vector3 Max, Matrix4x4 Model, bool Growing), Boxes> _boxes = [];

    internal GpuBuffer Buffer { get; }
    internal Bucket[] Buckets { get; }
    internal int BoxesKnown => _boxes.Count;

    public int Count => _placements.Length;

    /// <summary>The side of a bucket's square, in the world's units.</summary>
    public float BucketSize { get; }

    InstanceBatch(GpuDevice device, IReadOnlyList<Placement> placements, float? bucketSize)
    {
        if (placements.Count == 0)
            throw new ArgumentException("a batch needs placements", nameof(placements));
        Vector2 low = new(float.MaxValue), high = new(float.MinValue);
        foreach (var placement in placements)
        {
            if (!(placement.Size > 0) || placement.Tone < 0 || !(placement.Rank is >= 0 and <= 1))
                throw new ArgumentException($"a placement needs a size above 0, a tone from 0 on and a rank from 0 to 1: {placement}", nameof(placements));
            var at = new Vector2(placement.Place.X, placement.Place.Z);
            (low, high) = (Vector2.Min(low, at), Vector2.Max(high, at));
        }
        var ground = Vector2.Max(high - low, new Vector2(1e-3f));
        BucketSize = bucketSize ?? MathF.Sqrt(ground.X * ground.Y * PerBucket / placements.Count);
        if (!(BucketSize > 0))
            throw new ArgumentOutOfRangeException(nameof(bucketSize), "a bucket needs a size above 0");
        var groups = placements.GroupBy(p => (Z: (int)MathF.Floor((p.Place.Z - low.Y) / BucketSize), X: (int)MathF.Floor((p.Place.X - low.X) / BucketSize)))
            .OrderBy(g => g.Key).Select(g => g.OrderBy(p => p.Rank).ToArray()).ToArray();
        var first = 0;
        Buckets = [.. groups.Select(g => new Bucket((first += g.Length) - g.Length, g.Length))];
        _placements = [.. groups.SelectMany(g => g).Select(p =>
        {
            var matrix = p.Matrix;
            return new PlacementData { Place = p.Place, Across = matrix.M11, Along = matrix.M31, Size = matrix.M22, Rank = p.Rank, Tone = (uint)p.Tone };
        })];
        Buffer = GpuBuffer.CreateWithData<PlacementData>(device, _placements, VkBufferUsageFlags.StorageBufferBit);
    }

    /// <summary>
    /// The placements on the GPU. <paramref name="bucketSize"/>: the side of the squares they are culled by; none: so that one
    /// holds about 32.
    /// </summary>
    public static InstanceBatch Create(GpuDevice device, IReadOnlyList<Placement> placements, float? bucketSize = null) => new(device, placements, bucketSize);

    /// <summary>
    /// The boxes of a mesh whose own bounds are <paramref name="min"/> to <paramref name="max"/>, moved by
    /// <paramref name="model"/> and then to each placement. <paramref name="growing"/>: with the way up from the placement's
    /// own point, which an instance fading in comes by.
    /// </summary>
    internal Boxes BoxesOf(Vector3 min, Vector3 max, in Matrix4x4 model, bool growing)
    {
        if (_boxes.TryGetValue((min, max, model, growing), out var known))
            return known;
        var box = new Box(min, max);
        var points = new Vector3[growing ? 9 : 8];
        for (var corner = 0; corner < 8; corner++)
            points[corner] = Vector3.Transform(box.Corner(corner), model);
        var buckets = new Box[Buckets.Length];
        var whole = Box.Empty;
        for (var b = 0; b < buckets.Length; b++)
        {
            var round = Box.Empty;
            foreach (ref readonly var p in _placements.AsSpan(Buckets[b].First, Buckets[b].Count))
                foreach (var point in points)
                    round = round.With(p.Place + new Vector3(p.Across * point.X + p.Along * point.Z, p.Size * point.Y, p.Across * point.Z - p.Along * point.X));
            buckets[b] = round;
            whole = whole.With(round);
        }
        if (_boxes.Count == BoxesKept)
            _boxes.Clear();
        return _boxes[(min, max, model, growing)] = new Boxes(whole, buckets);
    }

    /// <summary>How many of a bucket's instances have a rank below <paramref name="limit"/>: the first ones.</summary>
    internal int Below(in Bucket bucket, float limit)
    {
        if (limit > 1)
            return bucket.Count;
        int low = 0, high = bucket.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_placements[bucket.First + middle].Rank < limit)
                low = middle + 1;
            else
                high = middle;
        }
        return low;
    }

    public void Dispose() => Buffer.Dispose();
}
