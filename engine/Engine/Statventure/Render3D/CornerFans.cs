using System.Numerics;

namespace Statventure.Render3D;

/// <summary>
/// A skinned primitive's normals as Blender keeps them (Docs/Renderer-3D.md, "GPU skinning, how it's done"): Blender's
/// glTF importer (5.2, <c>io_scene_gltf2/blender/imp/mesh.py</c>) keeps every glTF vertex a vertex of its own, shades a
/// triangle flat when all three of its normals are its face normal, and sets the file's normals as custom normals
/// (<c>normals_split_custom_set_from_vertices</c>): each smooth fan of corners about a vertex gets a space from its own
/// geometry, and the normal is kept as two angles in it (<c>mesh_normals.cc</c>: <c>normals_calc_corners</c>,
/// <c>corner_fan_space_define</c>, <c>corner_space_custom_normal_to_data</c>). An armature moves the positions only; the
/// posed normal is those angles read back in the posed fan's space (<c>corner_space_custom_data_to_normal</c>), which
/// normals.comp does each frame. Here, at load: each fan found as Blender walks it, given a vertex of its own (a vertex
/// whose corners fall into several fans is split, as a flat triangle's vertices are), its corners in Blender's order,
/// and the file's normal encoded at rest. In Blender's axes (x, −z, y of glTF's) and in single precision, as Blender
/// computes it, so the encoded angles are Blender's.
/// </summary>
static class CornerFans
{
    /// <summary>
    /// The primitive to draw (a vertex per fan), and for normals.comp: <paramref name="Fans"/> the vertex count + 1
    /// offsets, then each vertex's corners (triangle · 4 + corner) in Blender's order; <paramref name="Custom"/> two words
    /// a vertex, the custom normal's two angles as Blender stores them (16-bit, low then high) and 1 when the fan's last
    /// corner's previous edge is an edge of its own (an open fan), else 0.
    /// </summary>
    public sealed record Result(ModelPrimitive Primitive, uint[] Fans, uint[] Custom);

    /// <summary>The importer's test for a flat triangle (set_poly_smoothing): each corner's normal · the face normal above 0.9999999 (in single precision).</summary>
    const float FlatDot = 0.9999999f;

    /// <summary>mesh_normals.cc's LNOR_SPACE_TRIGO_THRESHOLD.</summary>
    const float Trigo = 1.0f - 1e-4f;

    public static Result Of(ModelPrimitive p)
    {
        var count = p.Positions.Length;
        var positions = new Vector3[count];
        var normals = new Vector3[count];
        for (var i = 0; i < count; i++)
            (positions[i], normals[i]) = (ToBlender(p.Positions[i]), ToBlender(p.Normals[i]));
        var indices = p.Indices;
        var triangles = indices.Length / 3;
        // Triangles that name a vertex twice are no faces to Blender (Mesh.validate drops them).
        var valid = new bool[triangles];
        var faceNormals = new Vector3[triangles];
        var flat = new bool[triangles];
        var cornerCounts = new int[count];
        for (var t = 0; t < triangles; t++)
        {
            uint a = indices[t * 3], b = indices[t * 3 + 1], c = indices[t * 3 + 2];
            valid[t] = a != b && b != c && a != c;
            faceNormals[t] = FaceNormal(positions[a], positions[b], positions[c]);
            flat[t] = valid[t] && Dot(normals[a], faceNormals[t]) > FlatDot && Dot(normals[b], faceNormals[t]) > FlatDot
                && Dot(normals[c], faceNormals[t]) > FlatDot;
            if (valid[t])
                (cornerCounts[a], cornerCounts[b], cornerCounts[c]) = (cornerCounts[a] + 1, cornerCounts[b] + 1, cornerCounts[c] + 1);
        }
        // Each vertex's corners (triangle · 3 + corner), faces ascending (Blender's vertex-to-face map).
        var cornerStarts = new int[count + 1];
        for (var v = 0; v < count; v++)
            cornerStarts[v + 1] = cornerStarts[v] + cornerCounts[v];
        var corners = new int[cornerStarts[count]];
        var filled = (int[])cornerStarts.Clone();
        for (var t = 0; t < triangles; t++)
            if (valid[t])
                for (var k = 0; k < 3; k++)
                    corners[filled[indices[t * 3 + k]]++] = t * 3 + k;
        // Each fan a vertex: a vertex's first fan keeps its place, any more get copies of it after the file's vertices.
        var newIndices = (uint[])indices.Clone();
        var order = new List<uint>(count);
        for (var i = 0; i < count; i++)
            order.Add((uint)i);
        var fansOf = new List<int[]?>(new int[]?[count]);
        var custom = new List<uint>(new uint[count * 2]);
        var walker = new Walker(indices, flat, positions, faceNormals);
        for (var v = 0; v < count; v++)
        {
            if (cornerCounts[v] == 0)
                continue;
            var first = true;
            foreach (var (fan, data, open) in walker.Fans(v, corners.AsSpan(cornerStarts[v], cornerCounts[v]), normals[v]))
            {
                var index = v;
                if (!first)
                {
                    index = order.Count;
                    order.Add((uint)v);
                    fansOf.Add(null);
                    custom.Add(0);
                    custom.Add(0);
                }
                first = false;
                fansOf[index] = fan;
                foreach (var c in fan)
                    newIndices[c] = (uint)index;
                custom[index * 2] = (uint)(ushort)data.Alpha | (uint)(ushort)data.Beta << 16;
                custom[index * 2 + 1] = open ? 1u : 0u;
            }
        }
        var fans = new List<uint>(order.Count + 1 + corners.Length);
        var offset = 0u;
        foreach (var fan in fansOf)
        {
            fans.Add(offset);
            offset += (uint)(fan?.Length ?? 0);
        }
        fans.Add(offset);
        foreach (var fan in fansOf)
            if (fan != null)
                foreach (var c in fan)
                    fans.Add((uint)(c / 3 * 4 + c % 3));
        T[] Take<T>(T[] values)
        {
            var taken = new T[order.Count];
            for (var i = 0; i < taken.Length; i++)
                taken[i] = values[order[i]];
            return taken;
        }
        var primitive = order.Count == count && newIndices.AsSpan().SequenceEqual(indices) ? p : new ModelPrimitive
        {
            Positions = Take(p.Positions),
            Normals = Take(p.Normals),
            TexCoords = p.TexCoords == null ? null : Take(p.TexCoords),
            Joints = p.Joints == null ? null : Take(p.Joints),
            Weights = p.Weights == null ? null : Take(p.Weights),
            Indices = newIndices,
            Material = p.Material,
            MoreJoints = p.MoreJoints == null ? null : Take(p.MoreJoints),
            MoreWeights = p.MoreWeights == null ? null : Take(p.MoreWeights),
        };
        return new Result(primitive, [.. fans], [.. custom]);
    }

    /// <summary>
    /// normals_calc_corners about one vertex at a time, its scratch kept from vertex to vertex: the corners' edges (each named
    /// by the vertex at its other end) joined where exactly two corners of opposite winding share one and neither face is
    /// flat; each fan walked from its first unvisited corner forward (by next edges), reversed, then back (by previous
    /// edges), a closed fan turned to start at its lowest corner (traverse_fan_local_corners); and each fan's custom
    /// normal found in its rest space (handle_fan_result_and_custom_normals, corner_space_custom_normal_to_data).
    /// </summary>
    sealed class Walker(uint[] indices, bool[] flat, Vector3[] positions, Vector3[] faceNormals)
    {
        int[] _corner = new int[16], _previous = new int[16], _next = new int[16], _fan = new int[16];
        bool[] _visited = new bool[16];
        uint[] _others = new uint[32];
        int[] _state = new int[32], _firstCorner = new int[32], _secondCorner = new int[32];
        bool[] _toward = new bool[32];
        Vector3[] _directions = new Vector3[32];
        Vector3[] _edges = new Vector3[17];
        int _edgeCount;
        int _v;

        /// <summary>Each fan about <paramref name="v"/>: its corners (triangle · 3 + corner) in Blender's order, the custom normal's two angles, and whether it is open.</summary>
        public List<(int[] Fan, (short Alpha, short Beta) Data, bool Open)> Fans(int v, ReadOnlySpan<int> corners, Vector3 normal)
        {
            var n = corners.Length;
            if (_corner.Length < n)
                (_corner, _previous, _next, _fan, _visited) = (new int[n], new int[n], new int[n], new int[n], new bool[n]);
            if (_others.Length < 2 * n)
                (_others, _state, _firstCorner, _secondCorner, _toward, _directions, _edges) =
                    (new uint[2 * n], new int[2 * n], new int[2 * n], new int[2 * n], new bool[2 * n], new Vector3[2 * n], new Vector3[n + 1]);
            (_v, _edgeCount) = (v, 0);
            for (var i = 0; i < n; i++)
            {
                int t = corners[i] / 3, k = corners[i] % 3;
                _corner[i] = corners[i];
                _previous[i] = Local(indices[t * 3 + (k + 2) % 3]);
                _next[i] = Local(indices[t * 3 + (k + 1) % 3]);
                _visited[i] = false;
            }
            for (var i = 0; i < n; i++)
            {
                if (flat[_corner[i] / 3])
                {
                    _state[_previous[i]] = 3;
                    _state[_next[i]] = 3;
                    continue;
                }
                Add(_previous[i], i, true);
                Add(_next[i], i, false);
            }
            var result = new List<(int[], (short, short), bool)>(1);
            var start = 0;
            var done = 0;
            while (true)
            {
                var size = 0;
                _fan[size++] = start;
                var current = start;
                var edge = _next[current];
                var cyclic = false;
                while (_state[edge] == 2)
                {
                    current = Other(edge, current);
                    if (current == start)
                    {
                        cyclic = true;
                        break;
                    }
                    _fan[size++] = current;
                    edge = _next[current];
                }
                _fan.AsSpan(0, size).Reverse();
                if (cyclic)
                {
                    // Turned to start at its lowest corner: [lowest .. end) then [0 .. lowest).
                    var lowest = 0;
                    for (var i = 1; i < size; i++)
                        if (_corner[_fan[i]] < _corner[_fan[lowest]])
                            lowest = i;
                    _fan.AsSpan(0, lowest).Reverse();
                    _fan.AsSpan(lowest, size - lowest).Reverse();
                    _fan.AsSpan(0, size).Reverse();
                }
                else
                {
                    current = start;
                    edge = _previous[current];
                    while (_state[edge] == 2)
                    {
                        current = Other(edge, current);
                        _fan[size++] = current;
                        edge = _previous[current];
                    }
                }
                var fan = new int[size];
                for (var i = 0; i < size; i++)
                {
                    fan[i] = _corner[_fan[i]];
                    _visited[_fan[i]] = true;
                }
                var (data, open) = Encode(size, normal);
                result.Add((fan, data, open));
                done += size;
                if (done >= n)
                    break;
                while (_visited[start])
                    start++;
            }
            return result;
        }

        /// <summary>The vertex's edge to <paramref name="other"/> (a new one: unset, its direction from the vertex).</summary>
        int Local(uint other)
        {
            for (var e = 0; e < _edgeCount; e++)
                if (_others[e] == other)
                    return e;
            _others[_edgeCount] = other;
            _state[_edgeCount] = 0;
            _directions[_edgeCount] = Normalize(positions[other] - positions[_v]);
            return _edgeCount++;
        }

        /// <summary>A corner on an edge. Its state: 0 unset, 1 one corner (winding toward the vertex in _toward), 2 two corners, 3 sharp.</summary>
        void Add(int edge, int corner, bool towardVertex)
        {
            switch (_state[edge])
            {
                case 0:
                    (_state[edge], _firstCorner[edge], _toward[edge]) = (1, corner, towardVertex);
                    break;
                case 1 when _toward[edge] != towardVertex:
                    (_state[edge], _secondCorner[edge]) = (2, corner);
                    break;
                default:
                    _state[edge] = 3;
                    break;
            }
        }

        int Other(int edge, int corner) => _firstCorner[edge] == corner ? _secondCorner[edge] : _firstCorner[edge];

        /// <summary>
        /// The file's normal as Blender keeps it in the rest space of the fan in _fan[0..size) (its fan normal, then
        /// corner_fan_space_define and corner_space_custom_normal_to_data), and whether the fan's last corner's previous edge
        /// is an edge of its own.
        /// </summary>
        ((short Alpha, short Beta) Data, bool Open) Encode(int size, Vector3 normal)
        {
            Vector3 lnor;
            if (size == 1)
                lnor = faceNormals[_corner[_fan[0]] / 3];
            else
            {
                var sum = Vector3.Zero;
                for (var i = 0; i < size; i++)
                {
                    var c = _fan[i];
                    sum += faceNormals[_corner[c] / 3] * AcosApprox(Dot(_directions[_previous[c]], _directions[_next[c]]));
                }
                lnor = Normalize(sum);
            }
            int firstEdge = _next[_fan[0]], lastEdge = _previous[_fan[size - 1]];
            var open = lastEdge != firstEdge;
            var edges = 0;
            if (size > 1)
            {
                for (var i = 0; i < size; i++)
                    _edges[edges++] = _directions[_next[_fan[i]]];
                if (open)
                    _edges[edges++] = _directions[lastEdge];
            }
            var space = Space(lnor, _directions[firstEdge], _directions[lastEdge], _edges.AsSpan(0, edges));
            // The custom normal: the vertex's (normalized: mesh_set_custom_normals_from_verts), averaged over the fan's corners.
            var custom = Normalize(normal);
            if (size > 1)
            {
                var sum = Vector3.Zero;
                for (var i = 0; i < size; i++)
                    sum += custom;
                custom = sum * (1.0f / size);
            }
            return (ToData(space, custom), open);
        }
    }

    /// <summary>corner_fan_space_define's result (all zero when invalid: value-initialized).</summary>
    public readonly record struct FanSpace(Vector3 Lnor, Vector3 Ref, Vector3 Ortho, float RefAlpha, float RefBeta);

    /// <summary>corner_fan_space_define.</summary>
    public static FanSpace Space(Vector3 lnor, Vector3 vecRef, Vector3 vecOther, ReadOnlySpan<Vector3> edgeVectors)
    {
        var pi2 = MathF.PI * 2.0f;
        var dtpRef = Dot(vecRef, lnor);
        var dtpOther = Dot(vecOther, lnor);
        if (MathF.Abs(dtpRef) >= Trigo || MathF.Abs(dtpOther) >= Trigo)
            return default;
        float refAlpha;
        if (edgeVectors.Length > 0)
        {
            var alpha = 0.0f;
            foreach (var vec in edgeVectors)
                alpha += AcosApprox(Dot(vec, lnor));
            refAlpha = alpha / edgeVectors.Length;
        }
        else
            refAlpha = (AcosApprox(Dot(vecRef, lnor)) + AcosApprox(Dot(vecOther, lnor))) / 2.0f;
        var reference = Normalize(vecRef - lnor * dtpRef);
        var ortho = Normalize(Vector3.Cross(lnor, reference));
        var otherProjected = Normalize(vecOther - lnor * dtpOther);
        var dtp = Dot(reference, otherProjected);
        float refBeta;
        if (dtp < Trigo)
        {
            var beta = AcosApprox(dtp);
            refBeta = Dot(ortho, otherProjected) < 0.0f ? pi2 - beta : beta;
        }
        else
            refBeta = pi2;
        return new FanSpace(lnor, reference, ortho, refAlpha, refBeta);
    }

    /// <summary>corner_space_custom_normal_to_data.</summary>
    public static (short Alpha, short Beta) ToData(FanSpace space, Vector3 custom)
    {
        if (custom == Vector3.Zero || Compare(space.Lnor, custom, 1e-4f))
            return (0, 0);
        var pi2 = MathF.PI * 2.0f;
        var cosAlpha = Dot(space.Lnor, custom);
        var alpha = AcosApprox(cosAlpha);
        var a = alpha > space.RefAlpha ? ToShort(-(pi2 - alpha) / (pi2 - space.RefAlpha)) : ToShort(alpha / space.RefAlpha);
        var vec = Normalize(space.Lnor * -cosAlpha + custom);
        var cosBeta = Dot(space.Ref, vec);
        short b = 0;
        if (cosBeta < Trigo)
        {
            var beta = AcosApprox(cosBeta);
            if (Dot(space.Ortho, vec) < 0.0f)
                beta = pi2 - beta;
            b = beta > space.RefBeta ? ToShort(-(pi2 - beta) / (pi2 - space.RefBeta)) : ToShort(beta / space.RefBeta);
        }
        return (a, b);
    }

    /// <summary>corner_space_custom_data_to_normal (what normals.comp does on the GPU; here for the tests).</summary>
    public static Vector3 ToNormal(FanSpace space, (short Alpha, short Beta) data)
    {
        if (data.Alpha == 0 || space.RefAlpha == 0.0f || space.RefBeta == 0.0f)
            return space.Lnor;
        var pi2 = MathF.PI * 2.0f;
        var alphaFactor = data.Alpha / (float)short.MaxValue;
        var alpha = (alphaFactor > 0.0f ? space.RefAlpha : pi2 - space.RefAlpha) * alphaFactor;
        var betaFactor = data.Beta / (float)short.MaxValue;
        var normal = space.Lnor * MathF.Cos(alpha);
        if (betaFactor == 0.0f)
            return normal + space.Ref * MathF.Sin(alpha);
        var sinAlpha = MathF.Sin(alpha);
        var beta = (betaFactor > 0.0f ? space.RefBeta : pi2 - space.RefBeta) * betaFactor;
        return normal + space.Ref * (sinAlpha * MathF.Cos(beta)) + space.Ortho * (sinAlpha * MathF.Sin(beta));
    }

    /// <summary>BLI_math_base.hh's safe_acos_approx (its maximum error 4.5e-5).</summary>
    public static float AcosApprox(float x)
    {
        var f = MathF.Abs(x);
        var m = f < 1.0f ? 1.0f - (1.0f - f) : 1.0f;
        var a = MathF.Sqrt(1.0f - m) * (1.5707963267f + m * (-0.213300989f + m * (0.077980478f + m * -0.02164095f)));
        return x < 0.0f ? MathF.PI - a : a;
    }

    /// <summary>BLI's math::normalize: zero for a vector of squared length 1e-35 or less.</summary>
    static Vector3 Normalize(Vector3 v)
    {
        var lengthSquared = Dot(v, v);
        return lengthSquared > 1.0e-35f ? v / MathF.Sqrt(lengthSquared) : Vector3.Zero;
    }

    /// <summary>
    /// A face's normal as Blender computes it for a triangle (normals_calc_faces: Newell's method, normalize_v3, which
    /// multiplies by the reciprocal; a zero normal is +Z).
    /// </summary>
    static Vector3 FaceNormal(Vector3 v1, Vector3 v2, Vector3 v3)
    {
        float x = 0, y = 0, z = 0;
        void Newell(Vector3 previous, Vector3 current)
        {
            x += (previous.Y - current.Y) * (previous.Z + current.Z);
            y += (previous.Z - current.Z) * (previous.X + current.X);
            z += (previous.X - current.X) * (previous.Y + current.Y);
        }
        Newell(v3, v1);
        Newell(v1, v2);
        Newell(v2, v3);
        var n = new Vector3(x, y, z);
        var d = Dot(n, n);
        return d > 1.0e-35f ? n * (1.0f / MathF.Sqrt(d)) : new Vector3(0, 0, 1);
    }

    /// <summary>The importer's dot product (numpy's sum over three products, in order).</summary>
    static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    static bool Compare(Vector3 a, Vector3 b, float limit) =>
        MathF.Abs(a.X - b.X) <= limit && MathF.Abs(a.Y - b.Y) <= limit && MathF.Abs(a.Z - b.Z) <= limit;

    static short ToShort(float value) => (short)MathF.Floor(value * short.MaxValue + 0.5f);

    /// <summary>glTF's axes to Blender's, as its importer converts them (x, −z, y).</summary>
    static Vector3 ToBlender(Vector3 v) => new(v.X, -v.Z, v.Y);
}
