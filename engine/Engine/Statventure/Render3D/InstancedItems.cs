using System.Numerics;
using System.Runtime.InteropServices;
using Statventure.Graphics;

namespace Statventure.Render3D;

/// <summary>
/// The items with instances in one render (Docs/Renderer-3D.md, "Instances"): what the shaders read of each
/// (mesh_instances.glsl), and for each pass the list of the instances it draws, those of the buckets that the view or the
/// shadow map takes. A list is made once for all the items that draw the same boxes (a model's materials).
/// </summary>
sealed class InstancedItems
{
    /// <summary>What mesh_instances.glsl reads of an item.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct InstancesData
    {
        public ulong Placements;
        public ulong Tones;
        public uint ToneCount;
        public float Shown;
        public float PerRank;
    }

    /// <summary>Which instances one call draws: their indices in the batch, by address, and how many.</summary>
    public readonly record struct List(ulong Address, int Count);

    /// <summary>What an item's instances cast into the sun's maps: those that fall into every map, and for each map those beside them (null: none).</summary>
    public sealed record Casts(List Everywhere, List[]? Beside);

    readonly record struct Item(InstanceBatch Batch, InstanceBatch.Boxes Boxes, float Limit, ulong Data);

    readonly Frame _frame;
    readonly Item[] _items;
    readonly Dictionary<(InstanceBatch.Boxes, float), List> _seen = [], _everything = [];
    readonly Dictionary<(InstanceBatch.Boxes, float), Casts> _casts = [];
    readonly List<(int First, int Count)> _runs = [];

    InstancedItems(Frame frame, IReadOnlyList<DrawItem> items)
    {
        _frame = frame;
        _items = new Item[items.Count];
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item.Instances is not { } batch)
                continue;
            if (item.Shading is Shading.Terrain or Shading.Water)
                throw new NotSupportedException($"{item.Shading} has no instances");
            // An instance grows from nothing to its size as the share shown passes over its rank (DrawItem.Fade):
            // grown = shown' − rank · perRank, held between 0 and 1; with everything shown exactly 1.
            var all = item.Shown >= 1;
            var fade = all ? 0 : MathF.Max(item.Fade, 0);
            var limit = all ? float.PositiveInfinity : item.Shown * (1 + fade);
            var (min, max) = item.Bounds;
            var tones = item.Tones is { Count: > 0 } worn ? worn.SelectMany(tone => new[] { tone.Lit, tone.Shadow }).ToArray() : [];
            _items[i] = new Item(batch, batch.BoxesOf(min, max, item.Model, item.Fade > 0), limit, frame.Upload<InstancesData>([new InstancesData
            {
                Placements = batch.Buffer.Address,
                Tones = tones.Length > 0 ? frame.Upload<Vector4>(tones) : 0,
                ToneCount = (uint)tones.Length / 2,
                Shown = fade > 0 ? limit / fade : 2,
                PerRank = fade > 0 ? 1 / fade : 0,
            }]));
        }
    }

    /// <summary>The items' instances; null when none has any.</summary>
    public static InstancedItems? Of(Frame frame, IReadOnlyList<DrawItem> items)
    {
        for (var i = 0; i < items.Count; i++)
            if (items[i].Instances is not null)
                return new InstancedItems(frame, items);
        return null;
    }

    public bool Has(int item) => _items[item].Batch is not null;

    /// <summary>What the shaders read of an item, by address.</summary>
    public ulong DataOf(int item) => _items[item].Data;

    /// <summary>The box in the world round all of an item's instances, those a thinned draw leaves out included: so nothing fitted to it moves as they come and go.</summary>
    public Box BoxOf(int item) => _items[item].Boxes.Whole;

    /// <summary>Whether two items draw the same instances in the same boxes, and so take the same lists.</summary>
    public bool Alike(int item, int other) => _items[item].Boxes == _items[other].Boxes && _items[item].Limit == _items[other].Limit;

    /// <summary>All of an item's instances but those thinned out.</summary>
    public List Everything(int item)
    {
        var (batch, boxes, limit, _) = _items[item];
        if (_everything.TryGetValue((boxes, limit), out var known))
            return known;
        _runs.Clear();
        foreach (ref readonly var bucket in batch.Buckets.AsSpan())
            Take(batch, bucket, limit);
        return _everything[(boxes, limit)] = Write();
    }

    /// <summary>The instances of an item in the buckets the view sees.</summary>
    public List Seen(int item, in ViewVolume view)
    {
        var (batch, boxes, limit, _) = _items[item];
        if (_seen.TryGetValue((boxes, limit), out var known))
            return known;
        var whole = view.Holds(boxes.Whole);
        _runs.Clear();
        if (whole != Within.None)
            for (var b = 0; b < batch.Buckets.Length; b++)
                if (whole == Within.All || view.Holds(boxes.Buckets[b]) != Within.None)
                    Take(batch, batch.Buckets[b], limit);
        return _seen[(boxes, limit)] = Write();
    }

    /// <summary>
    /// The instances of an item in the buckets that can fall into the sun's maps. <paramref name="light"/>: the light's view;
    /// <paramref name="reaches"/>: whether a box there reaches a map, asked only for the buckets at the area's rim.
    /// </summary>
    public Casts CastsOf(int item, in Matrix4x4 light, in ShadowArea area, int maps, Func<Box, int, bool> reaches)
    {
        var (batch, boxes, limit, _) = _items[item];
        if (_casts.TryGetValue((boxes, limit), out var known))
            return known;
        var whole = boxes.Whole.Through(light);
        if (area.Holds(whole))
            return _casts[(boxes, limit)] = new Casts(Everything(item), null);
        if (area.Reached(whole) == Within.None)
            return _casts[(boxes, limit)] = new Casts(default, null);
        var inLight = boxes.InLight(light);
        List<int> rim = [];
        _runs.Clear();
        for (var b = 0; b < inLight.Length; b++)
            switch (area.Reached(inLight[b]))
            {
                case Within.All:
                    Take(batch, batch.Buckets[b], limit);
                    break;
                case Within.Part:
                    rim.Add(b);
                    break;
            }
        var everywhere = Write();
        List[]? beside = null;
        if (rim.Count > 0)
        {
            beside = new List[maps];
            for (var map = 0; map < maps; map++)
            {
                _runs.Clear();
                foreach (var b in rim)
                    if (reaches(inLight[b], map))
                        Take(batch, batch.Buckets[b], limit);
                beside[map] = Write();
            }
        }
        return _casts[(boxes, limit)] = new Casts(everywhere, beside);
    }

    void Take(InstanceBatch batch, in InstanceBatch.Bucket bucket, float limit)
    {
        if (batch.Below(bucket, limit) is > 0 and var count)
            _runs.Add((bucket.First, count));
    }

    /// <summary>The buckets taken, written out as a list of indices.</summary>
    List Write()
    {
        var count = 0;
        foreach (var run in _runs)
            count += run.Count;
        if (count == 0)
            return default;
        var list = _frame.Allocate<uint>(count);
        InTurn(_runs, list.Data);
        return new List(list.Address, count);
    }

    /// <summary>
    /// The runs' indices in the order they are drawn: the first of each bucket, then the second of each, and so on. One bucket
    /// after another would put thousands of triangles in a row into one corner of the picture, which a GPU draws more slowly
    /// than the same ones spread over it (measured: Docs/Renderer-3D.md, "Instances, what they cost"). Which of two instances
    /// comes first doesn't depend on what else is drawn. The runs are used up.
    /// </summary>
    internal static void InTurn(List<(int First, int Count)> runs, Span<uint> into)
    {
        for (int k = 0, at = 0; runs.Count > 0; k++)
        {
            // The buckets that have a k-th stay, in their order.
            var left = 0;
            for (var r = 0; r < runs.Count; r++)
                if (runs[r] is var run && k < run.Count)
                {
                    into[at++] = (uint)(run.First + k);
                    runs[left++] = run;
                }
            runs.RemoveRange(left, runs.Count - left);
        }
    }
}
