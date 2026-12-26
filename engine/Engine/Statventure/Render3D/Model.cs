using System.Numerics;
using System.Runtime.InteropServices;
using Brutal.VulkanApi;
using Statventure.Graphics;
using Statventure.Packs;

namespace Statventure.Render3D;

/// <summary>Four joints and weights of a skinned vertex as skin.comp reads them (24 bytes): its first four, or its next four.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
struct SkinVertex
{
    public uint Joints01;
    public uint Joints23;
    public Vector4 Weights;
}

/// <summary>
/// A primitive's edges for the ink (Docs/Renderer-3D.md, "Ink lines"), every one, as feature.vert reads them to find
/// the creases, open edges and silhouettes (vertex indices, the vertex opposite the edge in each of its two faces, the
/// cosine between the faces' normals, −2 for an open or non-manifold edge, and the island it lies on),
/// found at rest with the mesh's primitives welded by position.
/// </summary>
public sealed class FeatureEdges(GpuBuffer buffer, int count)
{
    internal GpuBuffer Buffer { get; } = buffer;
    public int Count { get; } = count;
}

/// <summary>
/// A mesh's islands (Docs/Renderer-3D.md, "Ink lines", "Feature edges"): each vertex's piece of it, its primitives welded by
/// position and joined by their triangles, numbered from 0 in the order first met. The ink tells an edge's own piece from
/// another surface by it: a piece is one connected surface, so a model joined from many pieces (GM2-P19) still has them
/// apart. The primitives of one mesh share it, and the renderer numbers the mesh by it.
/// </summary>
public sealed class SurfaceIslands(GpuBuffer buffer)
{
    internal GpuBuffer Buffer { get; } = buffer;
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
struct FeatureEdge
{
    public uint A;
    public uint B;
    /// <summary>The vertex opposite the edge in its first face, and in its second (<see cref="uint.MaxValue"/>: none, an open edge or one whose second face lies in another primitive with no vertex there).</summary>
    public uint C;
    public uint D;
    public float Cosine;
    /// <summary>The island it lies on, with <see cref="Model.MaterialBoundary"/> where its two faces' materials differ.</summary>
    public uint Island;
}

/// <summary>
/// A mesh's data for its skinning on the GPU, all its primitives' together (Docs/Renderer-3D.md, "GPU skinning"): the rest
/// vertices and the triangles (the buffers its primitives share, <see cref="Mesh.CreateParts"/>), each vertex's joints and
/// weights (and its next four, or null: no primitive has more than four, <see cref="ModelPrimitive.MoreJoints"/>), its fan
/// (the vertex count + 1 offsets, then triangle · 4 + corner entries) and its custom normal as Blender keeps it in its fan's
/// space, with whether the fan is open (<see cref="CornerFans.Result"/>).
/// </summary>
sealed record SkinData(int VertexCount, GpuBuffer Rest, GpuBuffer Indices, GpuBuffer Influences, GpuBuffer? More, GpuBuffer Fans, GpuBuffer Custom);

/// <summary>
/// One mesh in a pose (Docs/Renderer-3D.md, "GPU skinning"): its skinning data and the pose's joint matrices, shared by the
/// draw items of all its primitives. The renderer runs skin.comp and normals.comp on it once a frame, whatever draws it in
/// that frame (its primitives, the shadow maps, another view of the same items), into its own buffer.
/// </summary>
public sealed class SkinJob
{
    internal SkinJob(SkinData data, Matrix4x4[] joints) => (Data, Joints) = (data, joints);

    internal SkinData Data { get; }
    internal Matrix4x4[] Joints { get; }

    /// <summary>
    /// The frame it was last posed in and where its posed vertices are; they are there for that frame alone. The frame itself,
    /// not its number: one begun and never submitted has the next one's.
    /// </summary>
    internal (Frame Frame, ulong Vertices)? Posed { get; set; }
}

/// <summary>
/// A model on the GPU: one <see cref="Mesh"/> per primitive, placed by the node hierarchy in a pose
/// (the file's rest pose by default). A skinned mesh is placed by its joints instead (glTF ignores
/// its node's transform): the renderer skins it on the GPU each frame (Docs/Renderer-3D.md, "GPU
/// skinning"); animation comes in M7.
/// </summary>
public sealed class Model : IDisposable
{
    readonly Mesh[][] _meshes;
    readonly FeatureEdges?[][] _features;
    readonly SurfaceIslands?[] _islands;
    /// <summary>Per mesh: its skinning data, or null when none of its primitives has joints.</summary>
    readonly SkinData?[] _skins;
    readonly Matrix4x4[] _rest;
    readonly bool[] _reached;

    static readonly Palette Empty = new();

    /// <summary>
    /// A feature edge's island bit where the edge's two faces have different materials (Freestyle's material boundary), which
    /// a new-style model inks (Docs/Renderer-3D.md, "New-style models"; feature.vert).
    /// </summary>
    internal const uint MaterialBoundary = 1u << 31;

    public ModelData Data { get; }

    Model(GpuDevice device, ModelData data)
    {
        Data = data;
        _rest = data.WorldMatrices();
        _reached = new bool[data.Nodes.Count];
        var stack = new Stack<int>(data.Roots);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            _reached[node] = true;
            foreach (var child in data.Nodes[node].Children)
                stack.Push(child);
        }
        // Skinned primitives draw with a vertex for each of Blender's fans (CornerFans); everything else as read.
        var fans = data.Meshes.Select(mesh => mesh.Primitives.Select(p => IsSkinned(p) ? CornerFans.Of(p) : null).ToArray()).ToArray();
        var drawn = data.Meshes.Select((mesh, m) => new ModelMesh(mesh.Name, mesh.Primitives.Select((p, i) => fans[m][i]?.Primitive ?? p).ToArray())).ToArray();
        _meshes = drawn.Select(mesh => Mesh.CreateParts(device, mesh.Primitives.Select(p => (VerticesOf(p), p.Indices)).ToList())).ToArray();
        _skins = drawn.Select((mesh, m) => SkinOf(device, mesh, _meshes[m], fans[m])).ToArray();
        var surfaces = drawn.Select(mesh => FeaturesOf(device, mesh)).ToArray();
        _features = surfaces.Select(s => s.Features).ToArray();
        _islands = surfaces.Select(s => s.Islands).ToArray();
    }

    /// <summary>
    /// A mesh's feature edges, as Freestyle finds them on a mesh: its primitives welded by position
    /// (glTF splits a mesh by material and at seams), every edge with one face (open) or more than two
    /// kept, and every edge between two faces with the cosine of their normals' angle (the crease
    /// test is the style's, at draw). Each edge goes with the primitive of its first face, with the vertex
    /// opposite it in each of its faces (by which the ink finds its silhouettes) and its island. And the mesh's
    /// islands (<see cref="SurfaceIslands"/>): the welded vertices joined by their triangles. Both count the vertices as the
    /// mesh's shared buffer has them (<see cref="Mesh.CreateParts"/>).
    /// </summary>
    static (FeatureEdges?[] Features, SurfaceIslands? Islands) FeaturesOf(GpuDevice device, ModelMesh mesh)
    {
        var welded = new Dictionary<Vector3, int>();
        var weldOf = mesh.Primitives.Select(primitive => primitive.Positions.Select(position =>
            welded.TryGetValue(position, out var w) ? w : welded[position] = welded.Count).ToArray()).ToArray();
        // The islands: welded vertices joined by every triangle (union by the smaller id, so roots are the first met).
        var root = Enumerable.Range(0, welded.Count).ToArray();
        int Find(int w)
        {
            while (root[w] != w)
                w = root[w] = root[root[w]];
            return w;
        }
        for (var p = 0; p < mesh.Primitives.Count; p++)
            for (var t = 0; t + 2 < mesh.Primitives[p].Indices.Length; t += 3)
                for (var k = 1; k < 3; k++)
                {
                    int x = Find(weldOf[p][mesh.Primitives[p].Indices[t]]), y = Find(weldOf[p][mesh.Primitives[p].Indices[t + k]]);
                    if (x != y)
                        root[Math.Max(x, y)] = Math.Min(x, y);
                }
        var islandOf = new Dictionary<int, uint>();
        uint Island(int w) => islandOf.TryGetValue(Find(w), out var i) ? i : islandOf[Find(w)] = (uint)islandOf.Count;
        var islands = weldOf.Select(weld => weld.Select(Island).ToArray()).ToArray();
        // Each primitive's vertex at a welded position (the first), for a face's opposite vertex lying in another primitive.
        var local = weldOf.Select(weld =>
        {
            var map = new Dictionary<int, uint>();
            for (var i = 0; i < weld.Length; i++)
                map.TryAdd(weld[i], (uint)i);
            return map;
        }).ToArray();
        var edges = new Dictionary<(int, int), List<(int Primitive, uint A, uint B, uint Opposite, Vector3 Normal)>>();
        for (var p = 0; p < mesh.Primitives.Count; p++)
        {
            var primitive = mesh.Primitives[p];
            for (var t = 0; t + 2 < primitive.Indices.Length; t += 3)
            {
                uint i0 = primitive.Indices[t], i1 = primitive.Indices[t + 1], i2 = primitive.Indices[t + 2];
                var normal = Vector3.Cross(primitive.Positions[i1] - primitive.Positions[i0], primitive.Positions[i2] - primitive.Positions[i0]);
                if (normal.LengthSquared() == 0)
                    continue;
                normal = Vector3.Normalize(normal);
                foreach (var (a, b, c) in new[] { (i0, i1, i2), (i1, i2, i0), (i2, i0, i1) })
                {
                    int wa = weldOf[p][a], wb = weldOf[p][b];
                    var key = wa < wb ? (wa, wb) : (wb, wa);
                    if (!edges.TryGetValue(key, out var faces))
                        edges[key] = faces = [];
                    faces.Add((p, a, b, c, normal));
                }
            }
        }
        // Each primitive's first vertex in the mesh's buffer.
        var starts = new uint[mesh.Primitives.Count];
        for (var p = 1; p < starts.Length; p++)
            starts[p] = starts[p - 1] + (uint)mesh.Primitives[p - 1].Positions.Length;
        var lists = Enumerable.Range(0, mesh.Primitives.Count).Select(_ => new List<FeatureEdge>()).ToArray();
        foreach (var faces in edges.Values)
        {
            var first = faces[0];
            var cosine = faces.Count == 2 ? Vector3.Dot(faces[0].Normal, faces[1].Normal) : -2f;
            var d = uint.MaxValue;
            if (faces.Count >= 2)
                d = faces[1].Primitive == first.Primitive ? faces[1].Opposite
                    : local[first.Primitive].GetValueOrDefault(weldOf[faces[1].Primitive][faces[1].Opposite], uint.MaxValue);
            // Where two materials meet (Freestyle's material boundary: the two faces' materials differ), for new-style models.
            var boundary = faces.Count == 2 && mesh.Primitives[faces[0].Primitive].Material != mesh.Primitives[faces[1].Primitive].Material;
            var start = starts[first.Primitive];
            lists[first.Primitive].Add(new FeatureEdge
            {
                A = start + first.A, B = start + first.B, C = start + first.Opposite, D = d == uint.MaxValue ? d : start + d, Cosine = cosine, Island = islands[first.Primitive][first.A] | (boundary ? MaterialBoundary : 0),
            });
        }
        var shared = mesh.Primitives.Count == 0 ? null
            : new SurfaceIslands(GpuBuffer.CreateWithData<uint>(device, islands.SelectMany(ids => ids).ToArray(), VkBufferUsageFlags.StorageBufferBit));
        return (lists.Select(list => list.Count == 0 ? null
                : new FeatureEdges(GpuBuffer.CreateWithData<FeatureEdge>(device, list.ToArray(), VkBufferUsageFlags.StorageBufferBit), list.Count)).ToArray(),
            shared);
    }

    public static Model Create(GpuDevice device, ModelData data) => new(device, data);

    static bool IsSkinned(ModelPrimitive p) => p is { Joints: not null, Weights: not null };

    static Vertex3D[] VerticesOf(ModelPrimitive p)
    {
        var vertices = new Vertex3D[p.Positions.Length];
        for (var i = 0; i < vertices.Length; i++)
            vertices[i] = new Vertex3D(p.Positions[i], p.Normals[i], p.TexCoords?[i] ?? default);
        return vertices;
    }

    /// <summary>
    /// A mesh's joints and weights, and its fans as Blender's importer keeps them (<see cref="CornerFans"/>; no fan crosses a
    /// primitive): each vertex's corners in Blender's order, and the file's normal as its two angles in the fan's rest space,
    /// which normals.comp reads back in the posed fan's space. All its primitives' together, their vertices and triangles
    /// counted as the mesh's buffers have them; a primitive without joints in it (drawn at its node) keeps empty places, and
    /// one of four joints a vertex beside one of eight keeps weights of 0 in the next four, which add nothing.
    /// </summary>
    static SkinData? SkinOf(GpuDevice device, ModelMesh mesh, Mesh[] parts, CornerFans.Result?[] fans)
    {
        if (fans.All(f => f is null))
            return null;
        var count = mesh.Primitives.Sum(p => p.Positions.Length);
        var influences = new SkinVertex[count];
        var more = mesh.Primitives.Any(p => IsSkinned(p) && p.Influences == 8) ? new SkinVertex[count] : null;
        static void Fill(SkinVertex[] influences, int first, JointIndices[] joints, Vector4[] weights)
        {
            for (var i = 0; i < joints.Length; i++)
                influences[first + i] = new SkinVertex
                {
                    Joints01 = joints[i].J0 | (uint)joints[i].J1 << 16,
                    Joints23 = joints[i].J2 | (uint)joints[i].J3 << 16,
                    Weights = weights[i],
                };
        }
        var offsets = new List<uint>(count + 1);
        var entries = new List<uint>();
        var custom = new List<uint>(count * 2);
        int vertex = 0, triangle = 0;
        for (var p = 0; p < parts.Length; p++)
        {
            var primitive = mesh.Primitives[p];
            var own = primitive.Positions.Length;
            if (fans[p] is { } kept && primitive is { Joints: { } joints, Weights: { } weights })
            {
                Fill(influences, vertex, joints, weights);
                if (primitive.Influences == 8)
                    Fill(more!, vertex, primitive.MoreJoints!, primitive.MoreWeights!);
                // Its own offsets but the last (the next primitive's first), then its corners, four to a triangle.
                var before = (uint)entries.Count;
                offsets.AddRange(kept.Fans.Take(own).Select(offset => before + offset));
                entries.AddRange(kept.Fans.Skip(own + 1).Select(entry => (uint)triangle * 4 + entry));
                custom.AddRange(kept.Custom);
            }
            else
            {
                offsets.AddRange(Enumerable.Repeat((uint)entries.Count, own));
                custom.AddRange(Enumerable.Repeat(0u, own * 2));
            }
            vertex += own;
            triangle += primitive.Indices.Length / 3;
        }
        offsets.Add((uint)entries.Count);
        return new SkinData(count, parts[0].Vertices, parts[0].Indices,
            GpuBuffer.CreateWithData<SkinVertex>(device, influences, VkBufferUsageFlags.StorageBufferBit),
            more is null ? null : GpuBuffer.CreateWithData<SkinVertex>(device, more, VkBufferUsageFlags.StorageBufferBit),
            GpuBuffer.CreateWithData<uint>(device, [.. offsets, .. entries], VkBufferUsageFlags.StorageBufferBit),
            GpuBuffer.CreateWithData<uint>(device, [.. custom], VkBufferUsageFlags.StorageBufferBit));
    }

    /// <summary>A model from a .glb (or .gltf) file (<see cref="GltfImport"/>).</summary>
    public static Model Load(GpuDevice device, string path) => Create(device, ModelData.Load(path));

    /// <summary>A model from the game's data: the model record at <paramref name="path"/> (<see cref="ModelData.Load(VirtualFileSystem, string)"/>).</summary>
    public static Model Load(GpuDevice device, VirtualFileSystem files, string path) => Create(device, ModelData.Load(files, path));

    /// <summary>
    /// Adds a cel-shaded draw item per primitive of every node in the scene, placed by
    /// <paramref name="transform"/> (model to world), in the tones <paramref name="palette"/> and
    /// <paramref name="style"/> give its materials. The items make one model for the ink lines (its
    /// outline goes around all of them); each node is a part, with lines unless its <c>ink</c> is 0.
    /// Every model casts shadows; <paramref name="scenery"/> (the stage, terrain and its features)
    /// also receives them (Docs/Renderer-3D.md, "Shadows"). <paramref name="pose"/> moves nodes and
    /// joints; skinned meshes are posed on the GPU when drawn. <paramref name="world"/>, when given,
    /// is every node's world matrix instead (a garment deformed by its wearer's bones,
    /// Docs/Animation.md). <paramref name="owner"/> is the items' group, which a 3D view's picking
    /// gives back (a new object when none is given): gear drawn with its wearer's owner is one model
    /// with it (one outline, one glow mask). The hatching is anchored at <paramref name="anchor"/> on
    /// screen (world space; the transform's origin when none is given): gear takes its wearer's. A
    /// new-style palette (<see cref="Palette.NewStyle"/>; Docs/Renderer-3D.md, "New-style models") gives
    /// its slots' band edges, highlights and glows, and makes the items new-style ones that receive their
    /// own shadows; the hatching stays the material's flag. A slot of any palette may cast no shadow
    /// (<see cref="PaletteTone.CastsNoShadow"/>).
    /// </summary>
    public void Draw(List<DrawItem> items, Matrix4x4 transform, Palette? palette = null, CelStyle? style = null, bool scenery = false, ModelPose? pose = null,
        object? owner = null, Matrix4x4[]? world = null, Vector3? anchor = null)
    {
        palette ??= Empty;
        style ??= CelStyle.Default;
        world ??= pose == null ? _rest : Data.WorldMatrices(pose);
        var group = owner ?? new object();
        // The joint matrices of each skin, and a skinning job for each mesh a skin moves, however many of its primitives and
        // nodes draw it (Docs/Renderer-3D.md, "GPU skinning").
        var joints = new Matrix4x4[Data.Skins.Count][];
        var jobs = new Dictionary<(int Mesh, int Skin), SkinJob>();
        for (var node = 0; node < Data.Nodes.Count; node++)
        {
            var meshIndex = Data.Nodes[node].Mesh;
            if (meshIndex < 0 || !_reached[node])
                continue;
            var primitives = Data.Meshes[meshIndex].Primitives;
            // glTF skinning: each joint's matrix is its inverse bind matrix, then its transform in the pose.
            var skin = Data.Nodes[node].Skin;
            if (skin >= 0)
                joints[skin] ??= Data.Skins[skin].Joints.Select((joint, j) => Data.Skins[skin].InverseBindMatrices[j] * world[joint]).ToArray();
            var job = skin < 0 || _skins[meshIndex] is not { } data ? null
                : jobs.TryGetValue((meshIndex, skin), out var known) ? known : jobs[(meshIndex, skin)] = new SkinJob(data, joints[skin]);
            for (var p = 0; p < primitives.Count; p++)
            {
                var material = Data.MaterialOf(primitives[p]);
                var (lit, shadow) = palette.Resolve(material, style);
                var tone = palette.ToneOf(material);
                var mesh = _meshes[meshIndex][p];
                var item = job != null && IsSkinned(primitives[p])
                    ? new DrawItem(mesh, transform, lit, material.DoubleSided) { Skin = job, PosedBounds = PosedBounds(mesh, job.Joints) }
                    : new DrawItem(mesh, world[node] * transform, lit, material.DoubleSided);
                item = item with
                {
                    Shading = Shading.Cel, Shadow = shadow, Group = group, Part = node + 1, Ink = Data.Nodes[node].Ink,
                    CastsShadow = tone is not { CastsNoShadow: true }, ReceivesShadows = scenery, Hatch = material.Hatch, Anchor = anchor ?? transform.Translation,
                    Glow = tone?.Glow ?? material.Emission, Features = _features[meshIndex][p], Islands = _islands[meshIndex],
                    Band = tone?.Band, Shine = tone?.Shine, NewStyle = palette.NewStyle, OwnShadows = palette.NewStyle,
                };
                // Unlit (a Background shader): flat in its colour. An Emission shader alone: flat in
                // its emission, glowing. Neither is hatched (Docs/Renderer-3D.md, "Glow").
                if (material.Unlit)
                    item = item with { Shading = Shading.Flat, Hatch = false, Glow = Vector3.Zero };
                else if (material.EmissionOnly)
                    item = item with { Shading = Shading.Flat, Color = new Vector4(material.Emission, 1), Hatch = false };
                items.Add(item);
            }
        }
    }

    /// <summary>
    /// Adds the draw items of the model at all of <paramref name="instances"/>' places (Docs/Renderer-3D.md, "Instances"): one
    /// for each primitive of every node, however many places there are, each drawn in one call. They are one model to the ink
    /// (<paramref name="owner"/>): an outline round them all where they stand together, a thin line where one stands in front of
    /// another. An instance wears the tones of the palette its <see cref="Placement.Tone"/> counts to; what else a palette says
    /// (band edges, highlights, glows, the style) is the first one's for all. <paramref name="shown"/> and
    /// <paramref name="fade"/>: how far they are thinned (<see cref="DrawItem.Shown"/>, <see cref="DrawItem.Fade"/>).
    /// </summary>
    public void Draw(List<DrawItem> items, InstanceBatch instances, IReadOnlyList<Palette>? palettes = null, CelStyle? style = null, bool scenery = false,
        float shown = 1, float fade = 0, ModelPose? pose = null, object? owner = null)
    {
        owner ??= new object();
        var first = items.Count;
        Draw(items, Matrix4x4.Identity, palettes is { Count: > 0 } ? palettes[0] : null, style, scenery, pose, owner);
        var others = new List<DrawItem>[Math.Max((palettes?.Count ?? 0) - 1, 0)];
        for (var p = 0; p < others.Length; p++)
            Draw(others[p] = [], Matrix4x4.Identity, palettes![p + 1], style, scenery, pose, owner);
        // The primitives of one mesh by one box, so that they are drawn from one list and cast as one.
        var bounds = new Dictionary<(SurfaceIslands?, int), (Vector3 Min, Vector3 Max)>();
        foreach (var item in items.Skip(first))
        {
            var (min, max) = item.Bounds;
            bounds[(item.Islands, item.Part)] = bounds.TryGetValue((item.Islands, item.Part), out var known) ? (Vector3.Min(known.Min, min), Vector3.Max(known.Max, max)) : (min, max);
        }
        for (var i = first; i < items.Count; i++)
        {
            var item = items[i];
            items[i] = item with
            {
                Instances = instances, Shown = shown, Fade = fade, PosedBounds = bounds[(item.Islands, item.Part)],
                Tones = others.Length == 0 ? null : [(item.Color, item.Shadow), .. others.Select(other => (other[i - first].Color, other[i - first].Shadow))],
            };
        }
    }

    /// <summary>A skinned primitive's bounds in a pose (model space): its rest bounds' corners through every joint's matrix.</summary>
    static (Vector3 Min, Vector3 Max) PosedBounds(Mesh mesh, Matrix4x4[] joints)
    {
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (var joint in joints)
            for (var corner = 0; corner < 8; corner++)
            {
                var point = Vector3.Transform(new Vector3((corner & 1) == 0 ? mesh.BoundsMin.X : mesh.BoundsMax.X,
                    (corner & 2) == 0 ? mesh.BoundsMin.Y : mesh.BoundsMax.Y, (corner & 4) == 0 ? mesh.BoundsMin.Z : mesh.BoundsMax.Z), joint);
                (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
            }
        return (min, max);
    }

    public void Dispose()
    {
        foreach (var mesh in _meshes.SelectMany(m => m))
            mesh.Dispose();
        foreach (var features in _features.SelectMany(f => f))
            features?.Buffer.Dispose();
        foreach (var islands in _islands)
            islands?.Buffer.Dispose();
        foreach (var data in _skins)
        {
            data?.Influences.Dispose();
            data?.More?.Dispose();
            data?.Fans.Dispose();
            data?.Custom.Dispose();
        }
    }
}
