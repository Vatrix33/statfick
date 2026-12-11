// The figure mode's measures of its spring chains (--measure <file>, GM3 step 5; Docs/Animation.md, "Spring bones"): what
// is measured before the user sees a chain's motion (the approval videos' numbers). At each dumped frame, for each chain
// of the body and what it wears: how deep its tails are into the colliders they meet and under the ground (with their
// hit radius: what the step and the last pass hold), how deep its skin is (the vertices following its joints for at least
// half their weight, skinned as drawn) into those colliders and under the ground (the figure's node's plane), the largest
// turn of a joint from its shape at rest (degrees), and the largest change of a joint's turn from one frame to the next
// (degrees a frame: a pop shows there), and the largest turn of a joint from its rest shape as the body carries it (a
// panel folding over); and the body through each worn chained model's cloth (its skin out on the cloth's outer side).
// Written as JSON: each frame's rows and each chain's worst with when it was.
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Statventure.Animation;
using Statventure.Render3D;
using Statventure.Scene;

namespace Statventure.Sandbox.Figure;

public sealed class FigureMeasure
{
    /// <summary>A chain's measures at a frame (metres and degrees; a depth above 0 is inside or under by that much).</summary>
    public sealed record Row(string Chain, double TailDepth, double TailUnder, double SkinDepth, double SkinUnder, double Angle, double Turn, string? SkinIn = null)
    {
        /// <summary>The chain's tails in the world (metres), for a look at where they went.</summary>
        public IReadOnlyList<DVector3> Tails { get; init; } = [];

        /// <summary>The deepest skin vertex (its place in the world and the joints it follows with their weights), and how many of the skin's vertices are inside a collider.</summary>
        public string? Deepest { get; init; }
        public int Inside { get; init; }

        /// <summary>
        /// The largest turn of a joint's bone from where its rest shape, carried by the chain's slot (the bone it hangs
        /// from), would point it (degrees): how far a panel or a lock swung from the body, a fold showing past 90°.
        /// </summary>
        public double PanelTurn { get; init; }
    }

    readonly Dictionary<string, DQuaternion[]> _last = [];
    readonly List<object> _frames = [];
    readonly Dictionary<string, Dictionary<string, (double Value, double Time)>> _worst = [];

    /// <summary>Measures the figure as it is drawn now (after <see cref="FigureView.Show"/>) at the playing time <paramref name="time"/>.</summary>
    public IReadOnlyList<Row> Add(FigureView figure, double time, string clip, double clipTime)
    {
        var names = new Dictionary<ModelData, string> { [figure.Body.Data] = Named(figure.Spec.Body) };
        for (var g = 0; g < figure.Actor.Garments.Count && g < figure.Spec.Garments.Count; g++)
            names[figure.Actor.Garments[g].Model.Data] = Named(figure.Spec.Garments[g]);
        var rows = Measure(figure.Actor, _last, names);
        var through = Through(figure.Actor, names);
        _frames.Add(new { time = Round(time), clip, clipTime = Round(clipTime), chains = rows.Select(Json).ToList(), colliders = Colliders(figure.Actor), cover = Cover(figure.Actor), through });
        foreach (var row in rows)
        {
            var worst = _worst.TryGetValue(row.Chain, out var w) ? w : _worst[row.Chain] = [];
            void Keep(string name, double value)
            {
                if (double.IsFinite(value) && (!worst.TryGetValue(name, out var was) || value > was.Value))
                    worst[name] = (value, time);
            }
            Keep("tailDepth", row.TailDepth);
            Keep("tailUnder", row.TailUnder);
            Keep("skinDepth", row.SkinDepth);
            Keep("skinUnder", row.SkinUnder);
            Keep("angle", row.Angle);
            Keep("turn", row.Turn);
            Keep("panelTurn", row.PanelTurn);
        }
        return rows;
    }

    /// <summary>A worn model's cloth and the body's skin it covers at rest (<see cref="Through"/>), worked out once.</summary>
    sealed record Covering(int[] Triangles, bool[] BoundaryEdge, bool[] BoundaryVertex, int[] Welded, int WeldedCount, int[] Candidates, int[][] Regions, double Inward);

    readonly Dictionary<ModelData, Covering?> _coverings = [];

    /// <summary>How far outside the cloth's surface (from its inner side) a body vertex counts as through it (metres).</summary>
    const double ThroughBy = 0.001;
    /// <summary>
    /// The body's skin a cloth covers at rest: within this of it on its inner side (metres), nearest a point inside its
    /// surface; as far as a flared skirt stands from the thighs under it (8 cm missed the thighs' fronts).
    /// </summary>
    const double CoveredWithin = 0.25;
    /// <summary>How far from a vertex the cloth is looked for at a frame (metres).</summary>
    const double LookWithin = 0.10;
    /// <summary>
    /// The cloth a covered vertex is looked for in at a frame: the triangles within this of the point that covered it at
    /// rest (metres), so a vertex out from under the cloth's side, near another part of it, isn't taken as through that part.
    /// </summary>
    const double RegionWithin = 0.10;

    /// <summary>
    /// The body through the cloth (GM3 step 5): for each worn model with spring chains, the body's skin vertices it covers at
    /// rest (on its inner side, within <see cref="CoveredWithin"/>, nearest a point inside its surface rather than on its
    /// edge; the body's own chains' vertices left out), skinned as drawn at the frame, each one's side of the cloth there
    /// (the cloth's smooth normal at the nearest point of the part that covered it at rest, <see cref="RegionWithin"/>,
    /// within <see cref="LookWithin"/>; a vertex nearest the cloth's edge is out from under it, not through it): how many
    /// are more than <see cref="ThroughBy"/> outside it, the farthest and where (the bone the vertex follows most).
    /// </summary>
    Dictionary<string, object> Through(Actor actor, IReadOnlyDictionary<ModelData, string> names)
    {
        var result = new Dictionary<string, object>();
        if (actor.Springs is not { } springs || springs.SlotWorlds.Count == 0)
            return result;
        var body = actor.Model.Data;
        var pose = actor.Animator.Pose();
        var worn = springs.Apply(pose);
        var rest = body.WorldMatrices();
        var world = body.WorldMatrices(pose);
        var moved = body.SpringMoved();
        (DVector3[] Points, int[] Bone)? bodyNow = null;
        foreach (var garment in actor.Garments)
        {
            var cloth = garment.Model.Data;
            if (!springs.Chains.Any(c => ReferenceEquals(c.Owner, cloth)))
                continue;
            if (!_coverings.TryGetValue(cloth, out var covering))
                covering = _coverings[cloth] = Cover(body, moved, rest, cloth, garment.Garment);
            if (covering is null)
                continue;
            bodyNow ??= Skinned(body, world, actor.Placement);
            var clothNow = Skinned(cloth, garment.Garment.WorldMatrices(rest, world, worn.GetValueOrDefault(garment.Garment)), actor.Placement).Points;
            var normals = SmoothNormals(clothNow, covering);
            var (count, farthest, at) = (0, double.NegativeInfinity, (string?)null);
            var byBone = new SortedDictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < covering.Candidates.Length; i++)
            {
                var v = covering.Candidates[i];
                var point = bodyNow.Value.Points[v];
                if (Nearest(point, clothNow, covering, covering.Regions[i], LookWithin) is not var (t, p, u, w, x))
                    continue;
                if (OnEdge(covering, t, u, w, x))
                    continue;
                var (a, b, c) = (covering.Triangles[3 * t], covering.Triangles[3 * t + 1], covering.Triangles[3 * t + 2]);
                var normal = normals[covering.Welded[a]] * u + normals[covering.Welded[b]] * w + normals[covering.Welded[c]] * x;
                var side = (point - p).Dot(normal.Normalized()) * -covering.Inward;
                if (side > ThroughBy)
                {
                    count++;
                    var bone = body.Nodes[bodyNow.Value.Bone[v]].Name;
                    byBone[bone] = byBone.GetValueOrDefault(bone) + 1;
                }
                if (side > farthest)
                    (farthest, at) = (side, FormattableString.Invariant($"v{v} at [{point.X:0.000}, {point.Y:0.000}, {point.Z:0.000}] follows {body.Nodes[bodyNow.Value.Bone[v]].Name}"));
            }
            result[names.GetValueOrDefault(cloth, "model")] = new { covered = covering.Candidates.Length, through = count, farthest = Round(farthest), at, bones = byBone };
        }
        return result;
    }

    /// <summary>
    /// The cloth's triangles with its vertices welded by place at rest (its hem's and its cloth's meeting), its edges that
    /// only one triangle has (the hem's, the top's, a cape's sides), and the body's vertices it covers at rest; which way
    /// is in (the side most of those body vertices are on); null when it covers none.
    /// </summary>
    static Covering? Cover(ModelData body, bool[] moved, Matrix4x4[] rest, ModelData cloth, Garment garment)
    {
        var bodyRest = Skinned(body, rest, Matrix4x4.Identity);
        var clothRest = Skinned(cloth, garment.WorldMatrices(rest, rest), Matrix4x4.Identity).Points;
        var triangles = Triangles(cloth);
        var welded = new int[clothRest.Length];
        var byPlace = new Dictionary<(long, long, long), int>();
        for (var v = 0; v < clothRest.Length; v++)
        {
            var key = ((long)Math.Round(clothRest[v].X * 1e5), (long)Math.Round(clothRest[v].Y * 1e5), (long)Math.Round(clothRest[v].Z * 1e5));
            welded[v] = byPlace.TryGetValue(key, out var w) ? w : byPlace[key] = byPlace.Count;
        }
        var edges = new Dictionary<(int, int), int>();
        (int, int) Edge(int a, int b) => welded[a] < welded[b] ? (welded[a], welded[b]) : (welded[b], welded[a]);
        for (var t = 0; t < triangles.Length / 3; t++)
            for (var k = 0; k < 3; k++)
            {
                var e = Edge(triangles[3 * t + k], triangles[3 * t + (k + 1) % 3]);
                edges[e] = edges.GetValueOrDefault(e) + 1;
            }
        var boundaryEdge = new bool[triangles.Length];
        var boundaryVertex = new bool[byPlace.Count];
        for (var t = 0; t < triangles.Length / 3; t++)
            for (var k = 0; k < 3; k++)
                if (edges[Edge(triangles[3 * t + k], triangles[3 * t + (k + 1) % 3])] == 1)
                {
                    boundaryEdge[3 * t + k] = true;
                    boundaryVertex[welded[triangles[3 * t + k]]] = boundaryVertex[welded[triangles[3 * t + (k + 1) % 3]]] = true;
                }
        var shape = new Covering(triangles, boundaryEdge, boundaryVertex, welded, byPlace.Count, [], [], 1);
        var normals = SmoothNormals(clothRest, shape);
        var grid = Grid(clothRest, triangles, CoveredWithin);
        var near = new List<(int Vertex, double Side, DVector3 At)>();
        for (var v = 0; v < bodyRest.Points.Length; v++)
        {
            if (moved[bodyRest.Bone[v]] || Nearest(bodyRest.Points[v], clothRest, shape, grid, CoveredWithin) is not var (t, p, u, w, x) || OnEdge(shape, t, u, w, x))
                continue;
            var (a, b, c) = (triangles[3 * t], triangles[3 * t + 1], triangles[3 * t + 2]);
            var normal = (normals[welded[a]] * u + normals[welded[b]] * w + normals[welded[c]] * x).Normalized();
            var side = (bodyRest.Points[v] - p).Dot(normal);
            if (Math.Abs(side) <= CoveredWithin)
                near.Add((v, side, p));
        }
        if (near.Count == 0)
            return null;
        var inward = near.Count(n => n.Side < 0) >= near.Count / 2.0 ? -1.0 : 1.0;
        var covered = near.Where(n => n.Side * inward > 0).ToArray();
        // Each covered vertex's part of the cloth: the triangles within RegionWithin of the point that covered it.
        var regionGrid = Grid(clothRest, triangles, RegionWithin);
        var regions = covered.Select(n => Within(n.At, clothRest, triangles, regionGrid, RegionWithin)).ToArray();
        return shape with { Candidates = [.. covered.Select(n => n.Vertex)], Regions = regions, Inward = inward };
    }

    /// <summary>Whether a point nearest triangle <paramref name="t"/> at the weights (u, w, x) is on the cloth's edge (an edge or corner of it there).</summary>
    static bool OnEdge(Covering covering, int t, double u, double w, double x)
    {
        const double Zero = 1e-9;
        if (x <= Zero && covering.BoundaryEdge[3 * t]) return true;        // a–b
        if (u <= Zero && covering.BoundaryEdge[3 * t + 1]) return true;    // b–c
        if (w <= Zero && covering.BoundaryEdge[3 * t + 2]) return true;    // c–a
        var corners = new[] { (u, 0), (w, 1), (x, 2) }.Where(q => q.Item1 >= 1 - Zero).ToArray();
        return corners.Any(q => covering.BoundaryVertex[covering.Welded[covering.Triangles[3 * t + q.Item2]]]);
    }

    /// <summary>Each welded vertex's normal: the sum of its triangles' (by area), unit.</summary>
    static DVector3[] SmoothNormals(DVector3[] points, Covering covering)
    {
        var sums = new DVector3[covering.WeldedCount];
        var triangles = covering.Triangles;
        for (var t = 0; t < triangles.Length / 3; t++)
        {
            var (a, b, c) = (points[triangles[3 * t]], points[triangles[3 * t + 1]], points[triangles[3 * t + 2]]);
            var n = Cross(b - a, c - a);
            for (var k = 0; k < 3; k++)
                sums[covering.Welded[triangles[3 * t + k]]] += n;
        }
        return [.. sums.Select(s => s.LengthSquared > 0 ? s.Normalized() : s)];
    }

    static DVector3 Cross(DVector3 a, DVector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    /// <summary>The model's skinned meshes' triangles, as indices into <see cref="Skinned"/>'s vertices.</summary>
    static int[] Triangles(ModelData model)
    {
        var list = new List<int>();
        var offset = 0;
        foreach (var node in model.Nodes.Where(n => n.Mesh >= 0 && n.Skin >= 0))
            foreach (var primitive in model.Meshes[node.Mesh].Primitives)
            {
                if (primitive.Joints is null || primitive.Weights is null)
                    continue;
                list.AddRange(primitive.Indices.Select(i => offset + (int)i));
                offset += primitive.Positions.Length;
            }
        return [.. list];
    }

    /// <summary>Every vertex of the model's skinned meshes skinned by <paramref name="world"/> then <paramref name="placement"/>, with the node each follows most.</summary>
    static (DVector3[] Points, int[] Bone) Skinned(ModelData model, Matrix4x4[] world, Matrix4x4 placement)
    {
        var (points, bones) = (new List<DVector3>(), new List<int>());
        foreach (var node in model.Nodes.Where(n => n.Mesh >= 0 && n.Skin >= 0))
        {
            var skin = model.Skins[node.Skin];
            var matrices = skin.Joints.Select((joint, k) => skin.InverseBindMatrices[k] * world[joint] * placement).ToArray();
            foreach (var primitive in model.Meshes[node.Mesh].Primitives)
            {
                if (primitive.Joints is not { } js || primitive.Weights is not { } ws)
                    continue;
                for (var v = 0; v < primitive.Positions.Length; v++)
                {
                    var (j, w) = (js[v], ws[v]);
                    (int Joint, float Weight)[] pairs = [(j.J0, w.X), (j.J1, w.Y), (j.J2, w.Z), (j.J3, w.W)];
                    var sum = Vector3.Zero;
                    foreach (var (joint, weight) in pairs)
                        if (weight != 0)
                            sum += weight * Vector3.Transform(primitive.Positions[v], matrices[joint]);
                    points.Add(DVector3.From(sum));
                    bones.Add(skin.Joints[pairs.MaxBy(p => p.Weight).Joint]);
                }
            }
        }
        return ([.. points], [.. bones]);
    }

    /// <summary>The triangles in cells of half <paramref name="reach"/> (each in every cell its box meets), for <see cref="Nearest"/> with the same reach.</summary>
    static Dictionary<(int, int, int), List<int>> Grid(DVector3[] points, int[] triangles, double reach)
    {
        var grid = new Dictionary<(int, int, int), List<int>>();
        var Cell = reach / 2;
        for (var t = 0; t < triangles.Length / 3; t++)
        {
            var (a, b, c) = (points[triangles[3 * t]], points[triangles[3 * t + 1]], points[triangles[3 * t + 2]]);
            int Lo(double p, double q, double r) => (int)Math.Floor(Math.Min(p, Math.Min(q, r)) / Cell);
            int Hi(double p, double q, double r) => (int)Math.Floor(Math.Max(p, Math.Max(q, r)) / Cell);
            for (var i = Lo(a.X, b.X, c.X); i <= Hi(a.X, b.X, c.X); i++)
                for (var j = Lo(a.Y, b.Y, c.Y); j <= Hi(a.Y, b.Y, c.Y); j++)
                    for (var k = Lo(a.Z, b.Z, c.Z); k <= Hi(a.Z, b.Z, c.Z); k++)
                        (grid.TryGetValue((i, j, k), out var list) ? list : grid[(i, j, k)] = []).Add(t);
        }
        return grid;
    }

    /// <summary>The triangles with a point within <paramref name="reach"/> of <paramref name="point"/> (the grid's reach).</summary>
    static int[] Within(DVector3 point, DVector3[] points, int[] triangles, Dictionary<(int, int, int), List<int>> grid, double reach)
    {
        var cell = reach / 2;
        var (ci, cj, ck) = ((int)Math.Floor(point.X / cell), (int)Math.Floor(point.Y / cell), (int)Math.Floor(point.Z / cell));
        var found = new SortedSet<int>();
        for (var i = ci - 2; i <= ci + 2; i++)
            for (var j = cj - 2; j <= cj + 2; j++)
                for (var k = ck - 2; k <= ck + 2; k++)
                    if (grid.TryGetValue((i, j, k), out var list))
                        foreach (var t in list)
                            if (!found.Contains(t) && (NearestOnTriangle(point, points[triangles[3 * t]], points[triangles[3 * t + 1]], points[triangles[3 * t + 2]]).Point - point).LengthSquared <= reach * reach)
                                found.Add(t);
        return [.. found];
    }

    /// <summary>The cloth's nearest point to <paramref name="point"/> among <paramref name="region"/>'s triangles, within <paramref name="reach"/>.</summary>
    static (int Triangle, DVector3 Point, double U, double W, double X)? Nearest(DVector3 point, DVector3[] points, Covering covering, int[] region, double reach)
    {
        (int, DVector3, double, double, double)? best = null;
        var bestDistance = reach * reach;
        var tris = covering.Triangles;
        foreach (var t in region)
        {
            var (q, u, w, x) = NearestOnTriangle(point, points[tris[3 * t]], points[tris[3 * t + 1]], points[tris[3 * t + 2]]);
            var d = (point - q).LengthSquared;
            if (d < bestDistance)
                (bestDistance, best) = (d, (t, q, u, w, x));
        }
        return best;
    }

    /// <summary>The cloth's nearest point to <paramref name="point"/> within <paramref name="reach"/> (the grid's): its triangle, the point and its weights on the triangle's corners.</summary>
    static (int Triangle, DVector3 Point, double U, double W, double X)? Nearest(DVector3 point, DVector3[] points, Covering covering, Dictionary<(int, int, int), List<int>> grid, double reach)
    {
        var Cell = reach / 2;
        var (ci, cj, ck) = ((int)Math.Floor(point.X / Cell), (int)Math.Floor(point.Y / Cell), (int)Math.Floor(point.Z / Cell));
        (int, DVector3, double, double, double)? best = null;
        var bestDistance = reach * reach;
        var seen = new HashSet<int>();
        for (var i = ci - 2; i <= ci + 2; i++)
            for (var j = cj - 2; j <= cj + 2; j++)
                for (var k = ck - 2; k <= ck + 2; k++)
                {
                    if (!grid.TryGetValue((i, j, k), out var list))
                        continue;
                    foreach (var t in list)
                    {
                        if (!seen.Add(t))
                            continue;
                        var tris = covering.Triangles;
                        var (q, u, w, x) = NearestOnTriangle(point, points[tris[3 * t]], points[tris[3 * t + 1]], points[tris[3 * t + 2]]);
                        var d = (point - q).LengthSquared;
                        if (d < bestDistance)
                            (bestDistance, best) = (d, (t, q, u, w, x));
                    }
                }
        return best;
    }

    /// <summary>The nearest point of triangle abc to p and its weights on a, b, c (Ericson, "Real-Time Collision Detection", 5.1.5).</summary>
    static (DVector3 Point, double U, double W, double X) NearestOnTriangle(DVector3 p, DVector3 a, DVector3 b, DVector3 c)
    {
        var (ab, ac, ap) = (b - a, c - a, p - a);
        double d1 = ab.Dot(ap), d2 = ac.Dot(ap);
        if (d1 <= 0 && d2 <= 0) return (a, 1, 0, 0);
        var bp = p - b;
        double d3 = ab.Dot(bp), d4 = ac.Dot(bp);
        if (d3 >= 0 && d4 <= d3) return (b, 0, 1, 0);
        var vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0)
        {
            var s = d1 / (d1 - d3);
            return (a + ab * s, 1 - s, s, 0);
        }
        var cp = p - c;
        double d5 = ab.Dot(cp), d6 = ac.Dot(cp);
        if (d6 >= 0 && d5 <= d6) return (c, 0, 0, 1);
        var vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0)
        {
            var s = d2 / (d2 - d6);
            return (a + ac * s, 1 - s, 0, s);
        }
        var va = d3 * d6 - d5 * d4;
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0)
        {
            var s = (d4 - d3) / (d4 - d3 + (d5 - d6));
            return (b + (c - b) * s, 0, 1 - s, s);
        }
        var denominator = 1 / (va + vb + vc);
        double v = vb * denominator, w2 = vc * denominator;
        return (a + ab * v + ac * w2, 1 - v - w2, v, w2);
    }

    /// <summary>The measures as JSON: each chain's worst (its value and the playing time), then every frame's rows.</summary>
    public string ToJson() => JsonSerializer.Serialize(new
    {
        worst = _worst.ToDictionary(c => c.Key, c => c.Value.ToDictionary(m => m.Key, m => new { value = Round(m.Value.Value), time = Round(m.Value.Time) })),
        frames = _frames,
    }, new JsonSerializerOptions { WriteIndented = true });

    static object Json(Row row) => new
    {
        chain = row.Chain, tailDepth = Round(row.TailDepth), tailUnder = Round(row.TailUnder), skinDepth = Round(row.SkinDepth),
        skinUnder = Round(row.SkinUnder), angle = Round(row.Angle), turn = Round(row.Turn), skinIn = row.SkinIn,
        tails = row.Tails.Select(t => new[] { Round(t.X), Round(t.Y), Round(t.Z) }).ToList(),
        deepest = row.Deepest, inside = row.Inside, panelTurn = Round(row.PanelTurn),
    };

    /// <summary>A measure to five places, or null where there is none (a chain meeting no collider, a skin not measured).</summary>
    static double? Round(double value) => double.IsFinite(value) ? Math.Round(value, 5) : null;

    /// <summary>A model's name in the rows: its folder's name and its file's (lizard/lizardman-male-average).</summary>
    static string Named(string path) => $"{Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(path)))}/{Path.GetFileNameWithoutExtension(path)}";

    /// <summary>Each chain's measures (<paramref name="last"/>: each chain's joints' turns at the frame before, updated).</summary>
    public static List<Row> Measure(Actor actor, Dictionary<string, DQuaternion[]> last, IReadOnlyDictionary<ModelData, string> names)
    {
        var rows = new List<Row>();
        if (actor.Springs is not { } springs || springs.SlotWorlds.Count == 0)
            return rows;
        var slots = springs.SlotWorlds.ToArray();
        var body = actor.Model.Data;
        var pose = actor.Animator.Pose();
        var worn = springs.Apply(pose);
        var world = body.WorldMatrices(pose);
        var rest = body.WorldMatrices();
        var placement = actor.Placement;
        foreach (var (owner, root, joints, solver) in springs.Chains)
        {
            var name = $"{names.GetValueOrDefault(owner, "model")}:{owner.Nodes[root].Name}";
            var garment = actor.Garments.FirstOrDefault(g => ReferenceEquals(g.Model.Data, owner));
            var ownerWorld = garment is null ? ReferenceEquals(owner, body) ? world : null : garment.Garment.WorldMatrices(rest, world, worn.GetValueOrDefault(garment.Garment));
            var colliders = new HashSet<int>();
            double tailDepth = double.NegativeInfinity, tailUnder = double.NegativeInfinity, angle = 0, turn = 0;
            var turns = new DQuaternion[solver.Count];
            var before = last.GetValueOrDefault(name);
            for (var j = 0; j < solver.Count; j++)
            {
                var setup = solver.Joints[j];
                var tail = solver.Tail(j);
                foreach (var c in setup.Colliders)
                {
                    var collider = solver.Colliders[c];
                    var distance = SpringSolver.Distance(collider, slots, tail, setup.HitRadius);
                    if (collider.Shape == SpringShape.Plane)
                        tailUnder = Math.Max(tailUnder, -distance);
                    else
                    {
                        colliders.Add(c);
                        tailDepth = Math.Max(tailDepth, -distance);
                    }
                }
                turns[j] = solver.Rotation(j);
                angle = Math.Max(angle, Degrees(setup.Rotation, turns[j]));
                if (before is { Length: var n } && n == solver.Count)
                    turn = Math.Max(turn, Degrees(before[j], turns[j]));
            }
            last[name] = turns;
            var restWorld = new DAffine[solver.Count];
            var panelTurn = 0.0;
            for (var j = 0; j < solver.Count; j++)
            {
                var setup = solver.Joints[j];
                restWorld[j] = (setup.Parent >= 0 ? restWorld[setup.Parent] : slots[setup.Slot]) * DAffine.Compose(setup.Translation, setup.Rotation, setup.Scale);
                var (was, now) = (restWorld[j].Linear(setup.Tail).Normalized(), (solver.Tail(j) - solver.Position(j)).Normalized());
                panelTurn = Math.Max(panelTurn, Math.Acos(Math.Clamp(was.Dot(now), -1, 1)) * 180 / Math.PI);
            }
            var (skinDepth, skinUnder, deepest, vertex, inside) = ownerWorld is null ? (double.NaN, double.NaN, -1, null, 0) : SkinDepths(owner, ownerWorld, placement, joints, solver, colliders, slots);
            var where = deepest >= 0 && springs.Slots[solver.Colliders[deepest].Slot] is ({ } model, >= 0 and var node) ? model.Nodes[node].Name : null;
            rows.Add(new Row(name, tailDepth, tailUnder, skinDepth, skinUnder, angle, turn, where)
            {
                Tails = [.. Enumerable.Range(0, solver.Count).Select(solver.Tail)], Deepest = vertex, Inside = inside, PanelTurn = panelTurn,
            });
        }
        return rows;
    }

    /// <summary>The body's colliders in the world at the frame: each one's bone, ends and radius.</summary>
    static List<object> Colliders(Actor actor)
    {
        var list = new List<object>();
        if (actor.Springs is not { } springs || springs.SlotWorlds.Count == 0 || !springs.Chains.Any())
            return list;
        var slots = springs.SlotWorlds;
        var solver = springs.Chains.First().Solver;
        foreach (var c in solver.Colliders.Where(c => c.Shape != SpringShape.Plane))
        {
            var (model, node) = springs.Slots[c.Slot];
            var a = slots[c.Slot].Point(c.Offset);
            var b = c.Shape == SpringShape.Capsule ? slots[c.Slot].Point(c.Tail) : a;
            list.Add(new { bone = model is null || node < 0 ? "?" : model.Nodes[node].Name, a = new[] { Round(a.X), Round(a.Y), Round(a.Z) },
                b = new[] { Round(b.X), Round(b.Y), Round(b.Z) }, radius = Round(c.Radius) });
        }
        return list;
    }

    static readonly string[] Covered = ["chest", "spine", "hips", "thigh.L", "thigh.R"];

    /// <summary>
    /// How well the body's colliders cover its skin as posed (GM3-P62's measure at rest, here at each frame): the body's
    /// vertices that follow the chest, the spine, the hips or a thigh most (not a chain's), skinned as drawn, each one's
    /// distance outside every collider (under 0 inside one); per bone the count, the share more than 10 mm outside and
    /// the largest distance.
    /// </summary>
    static Dictionary<string, object> Cover(Actor actor)
    {
        var result = new Dictionary<string, object>();
        if (actor.Springs is not { } springs || springs.SlotWorlds.Count == 0 || !springs.Chains.Any())
            return result;
        var slots = springs.SlotWorlds.ToArray();
        var solver = springs.Chains.First().Solver;
        var colliders = solver.Colliders.Where(c => c.Shape != SpringShape.Plane).ToArray();
        var body = actor.Model.Data;
        var world = body.WorldMatrices(actor.Animator.Pose());
        var placement = actor.Placement;
        var moved = body.SpringMoved();
        var tally = Covered.ToDictionary(b => b, _ => (Count: 0, Far: 0, Worst: double.NegativeInfinity));
        var worstAt = new Dictionary<string, string>();
        foreach (var node in body.Nodes.Where(n => n.Mesh >= 0 && n.Skin >= 0))
        {
            var skin = body.Skins[node.Skin];
            var matrices = skin.Joints.Select((joint, k) => skin.InverseBindMatrices[k] * world[joint] * placement).ToArray();
            foreach (var primitive in body.Meshes[node.Mesh].Primitives)
            {
                if (primitive.Joints is not { } js || primitive.Weights is not { } ws)
                    continue;
                for (var v = 0; v < primitive.Positions.Length; v++)
                {
                    var (j, w) = (js[v], ws[v]);
                    (int Joint, float Weight)[] pairs = [(j.J0, w.X), (j.J1, w.Y), (j.J2, w.Z), (j.J3, w.W)];
                    var top = pairs.MaxBy(p => p.Weight);
                    var bone = body.Nodes[skin.Joints[top.Joint]].Name;
                    if (!tally.TryGetValue(bone, out var t) || moved[skin.Joints[top.Joint]])
                        continue;
                    var sum = Vector3.Zero;
                    foreach (var (joint, weight) in pairs)
                        if (weight != 0)
                            sum += weight * Vector3.Transform(primitive.Positions[v], matrices[joint]);
                    var point = DVector3.From(sum);
                    var outside = colliders.Min(c => SpringSolver.Distance(c, slots, point, 0));
                    if (outside > t.Worst)
                        worstAt[bone] = FormattableString.Invariant($"{node.Name} v{v} at [{point.X:0.000}, {point.Y:0.000}, {point.Z:0.000}] follows ") +
                            string.Join(", ", pairs.Where(p => p.Weight != 0).Select(p => FormattableString.Invariant($"{body.Nodes[skin.Joints[p.Joint]].Name} {p.Weight:0.00}")));
                    tally[bone] = (t.Count + 1, t.Far + (outside > 0.010 ? 1 : 0), Math.Max(t.Worst, outside));
                }
            }
        }
        foreach (var (bone, t) in tally.Where(t => t.Value.Count > 0))
            result[bone] = new { count = t.Count, far = Round((double)t.Far / t.Count), worst = Round(t.Worst), at = worstAt.GetValueOrDefault(bone) };
        return result;
    }

    /// <summary>The angle between two turns, in degrees.</summary>
    static double Degrees(DQuaternion a, DQuaternion b)
    {
        var dot = Math.Abs(a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W);
        return 2 * Math.Acos(Math.Min(1, dot)) * 180 / Math.PI;
    }

    /// <summary>
    /// How deep the chain's skin is (the owner's vertices following the chain's joints and those below them for at least half
    /// their weight, skinned by <paramref name="world"/> then <paramref name="placement"/>) into the chain's colliders and
    /// under the ground (y 0). Each below 0: the nearest it comes.
    /// </summary>
    static (double Depth, double Under, int Deepest, string? Vertex, int Inside) SkinDepths(ModelData owner, Matrix4x4[] world, Matrix4x4 placement, IReadOnlyList<int> joints,
        SpringSolver solver, HashSet<int> colliders, DAffine[] slots)
    {
        var moved = new bool[owner.Nodes.Count];
        var stack = new Stack<int>(joints);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (moved[node])
                continue;
            moved[node] = true;
            foreach (var child in owner.Nodes[node].Children)
                stack.Push(child);
        }
        double depth = double.NegativeInfinity, under = double.NegativeInfinity;
        var deepest = -1;
        string? vertex = null;
        var insideCount = 0;
        foreach (var node in owner.Nodes.Where(n => n.Mesh >= 0 && n.Skin >= 0))
        {
            var skin = owner.Skins[node.Skin];
            var matrices = skin.Joints.Select((joint, k) => skin.InverseBindMatrices[k] * world[joint] * placement).ToArray();
            foreach (var primitive in owner.Meshes[node.Mesh].Primitives)
            {
                if (primitive.Joints is not { } js || primitive.Weights is not { } ws)
                    continue;
                for (var v = 0; v < primitive.Positions.Length; v++)
                {
                    var (j, w) = (js[v], ws[v]);
                    (int Joint, float Weight)[] pairs = [(j.J0, w.X), (j.J1, w.Y), (j.J2, w.Z), (j.J3, w.W)];
                    if (pairs.Where(p => p.Weight != 0 && moved[skin.Joints[p.Joint]]).Sum(p => p.Weight) < 0.5f)
                        continue;
                    var sum = Vector3.Zero;
                    foreach (var (joint, weight) in pairs)
                        if (weight != 0)
                            sum += weight * Vector3.Transform(primitive.Positions[v], matrices[joint]);
                    var point = DVector3.From(sum);
                    under = Math.Max(under, -point.Y);
                    var wasDepth = depth;
                    var anyInside = false;
                    foreach (var c in colliders)
                        if (-SpringSolver.Distance(solver.Colliders[c], slots, point, 0) is var inside)
                        {
                            anyInside |= inside > 0;
                            if (inside > depth)
                                (depth, deepest) = (inside, c);
                        }
                    insideCount += anyInside ? 1 : 0;
                    if (depth > wasDepth)
                        vertex = FormattableString.Invariant($"v{v} at [{point.X:0.000}, {point.Y:0.000}, {point.Z:0.000}] follows ") +
                            string.Join(", ", pairs.Where(p => p.Weight != 0).Select(p => FormattableString.Invariant($"{owner.Nodes[skin.Joints[p.Joint]].Name} {p.Weight:0.00}")));
                }
            }
        }
        return (depth, under, deepest, vertex, insideCount);
    }

    public static string Describe(IReadOnlyList<Row> rows) => string.Join("; ", rows.Select(r => string.Create(CultureInfo.InvariantCulture,
        $"{r.Chain} tail {r.TailDepth * 1000:0.0}/{r.TailUnder * 1000:0.0} mm skin {r.SkinDepth * 1000:0.0}/{r.SkinUnder * 1000:0.0} mm {r.Angle:0.0}° {r.Turn:0.0}°/frame")));
}
