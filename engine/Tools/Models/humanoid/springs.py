# The spring bones' extras on a model's skeleton (GM3 step 5; Docs/Animation.md, "Spring bones": the form GM3 step 1
# settled, GM3-P4, P47): custom properties on the armature's bones, which make_models.export writes as the joints'
# extras (export_extras). The one writer of the families' chains and colliders: the fit bodies' and their parts'
# (Tools/Models/anime: the bust, the long hair, the test skirt and cape), the tails' (parts/tail.py) and the tailed
# races' bodies' (bodies/__init__.py).
#   - A chain: its bones from a root down a line of single children to the leaf `<name>.end`, which deforms nothing
#     (its head is where the last bone ends: the chain's last tail). `spring` on the root names its preset (a record,
#     data/springs/<preset>) and the body's collider groups it meets ("ground": the figure's ground plane), and, for a
#     garment's chains, the roots of the chains it is tied to ("ties": the user's Q44, GM3-P66; a garment declares its
#     neighbours, each pair once): the engine keeps each link within its rest distance and a slack of the tied chain's
#     link at the same place down.
#   - Colliders on a body bone (never on a chain's; `colliders`, a list: several on one bone, as VRM's do, GM3-P62),
#     fitted to the body's surface: a sphere, a capsule along the bone, or the trunk's and the thighs' bands of capsules
#     (fit_bands); their offsets and tails in the bone's space (Y along it), their radii in metres (the engine doesn't
#     scale them).
#   - A limit on a chain's joint: a cone or a hinge turned by `rotation` from the bone's rest axis; its angle is the
#     preset's (limitAngle), so a preset's variants tune it without a new model.
import math

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

GROUND = "ground"

# The body's collider groups (the fit bodies' and the tailed races'): each body bone's group and how its colliders are
# fitted ("sphere"; "along": a capsule along a short bone; "limb": one along a limb's long bone; "trunk": the trunk's
# bands, chest, spine and hips together; "bands": bands across a thigh: fit_bands). A chain names the groups it meets.
BODY_COLLIDERS = {
    "head": ("head", "sphere"),
    "neck": ("neck", "along"),
    "chest": ("chest", "trunk"),
    "spine": ("waist", "trunk"),
    "hips": ("hips", "trunk"),
    "shoulder.L": ("shoulders", "along"), "shoulder.R": ("shoulders", "along"),
    "upper_arm.L": ("upper-arms", "limb"), "upper_arm.R": ("upper-arms", "limb"),
    "forearm.L": ("forearms", "limb"), "forearm.R": ("forearms", "limb"),
    "hand.L": ("hands", "along"), "hand.R": ("hands", "along"),
    "thigh.L": ("thighs", "bands"), "thigh.R": ("thighs", "bands"),
    "shin.L": ("shins", "limb"), "shin.R": ("shins", "limb"),
}

# The colliders of the tailed races' bodies (the lizardmen's and the Half-Beasts': bodies.body_model, parts/tail.py): the
# trunk's and the legs', which a tail can swing into (their heads are parts, so a body has no head to fit one to).
TAIL_BODY_COLLIDERS = {bone: BODY_COLLIDERS[bone] for bone in ("chest", "spine", "hips", "thigh.L", "thigh.R", "shin.L", "shin.R")}

# How far out a collider reaches (fitted): the head's sphere and the short bones' capsules (the neck, the shoulders, the
# hands) leave OUTSIDE of their vertices (by distance from the axis or centre) outside, so they lie a little inside the
# skin and the hair resting there isn't pushed; the arms' and the shins' reach their skin (SURFACE of the vertices
# measured inside), so a hem, a cape or a tail swinging into a limb is stopped at it, not inside.
OUTSIDE = 0.70
SURFACE = 0.90

# The trunk's and the thighs' bands (GM3-P62, fit_bands): slices BAND high across the body (the trunk's across its up
# axis, a thigh's across the bone), each slice's outline (the convex outline of its surface's vertices) simplified so no
# vertex dropped lies more than SIMPLIFY out past the edge kept, each edge moved out to its farthest dropped vertex, the
# whole shrunk by SHELL and INSET; a capsule of radius SHELL along each edge of the shrunk outline, so its outer side
# lies INSET inside the surface's outline all round (where a slice is thinner than the shell, the radius is what the
# slice leaves, less INSET). None thinner than LEAST.
BAND = 0.04
SIMPLIFY = 0.010
SHELL = 0.05
INSET = 0.004
LEAST = 0.005


def end_bone(bones, last, name, length=0.04):
    """Edit mode: the chain's leaf `<name>.end` under the edit bone `last`, from its tail `length` on along it,
    deforming nothing. Returns it."""
    leaf = bones.new(f"{name}.end")
    leaf.head = last.tail
    leaf.tail = last.tail + (last.tail - last.head).normalized() * length
    leaf.parent = last
    leaf.use_connect = True
    leaf.use_deform = False
    leaf.roll = last.roll
    return leaf


def chain_bones(bones, name, points, parent, up=Vector((0, 0, 1)), end=0.04):
    """Edit mode: a chain through `points`: `<name>.0`, `<name>.1` … from each point to the next, the first under the
    edit bone `parent` (not connected), each rolled toward `up`, then its leaf `<name>.end`. Returns the bones' names,
    the root first, the leaf last."""
    names, previous = [], parent
    for index in range(len(points) - 1):
        bone = bones.new(f"{name}.{index}")
        bone.head, bone.tail = Vector(points[index]), Vector(points[index + 1])
        bone.parent = previous
        bone.use_connect = index > 0
        bone.align_roll(up)
        names.append(bone.name)
        previous = bone
    names.append(end_bone(bones, previous, name, end).name)
    return names


def chain_of(rig, root):
    """The chain's bones from `root` down its line of single children to its leaf (the root first)."""
    bones, bone = [], rig.data.bones[root]
    while True:
        bones.append(bone.name)
        if len(bone.children) != 1:
            break
        bone = bone.children[0]
    return bones


def check_chain(rig, root):
    """The chain's form (Docs/Animation.md, "Spring bones"): a line of single children ending in a leaf `<x>.end` that
    deforms nothing, with a bone below the root."""
    bones = chain_of(rig, root)
    leaf = rig.data.bones[bones[-1]]
    if len(leaf.children) != 0:
        raise ValueError(f"the chain at {root} branches at {leaf.name}")
    if len(bones) < 2:
        raise ValueError(f"the chain at {root} has no bone below its root")
    if not leaf.name.endswith(".end") or leaf.use_deform:
        raise ValueError(f"the chain at {root} ends in {leaf.name}, not a leaf `.end` that deforms nothing")
    return bones


def points_of(rig, objects, bone, share=0.5):
    """The rest places (the armature's space) of the vertices of `objects` that follow `bone` with at least `share`."""
    to_rig = rig.matrix_world.inverted()
    points = []
    for obj in objects:
        group = obj.vertex_groups.get(bone)
        if group is None:
            continue
        world = to_rig @ obj.matrix_world
        for vertex in obj.data.vertices:
            for g in vertex.groups:
                if g.group == group.index and g.weight >= share:
                    points.append(world @ vertex.co)
                    break
    return points


def quantile(values, q):
    ordered = sorted(values)
    return ordered[min(len(ordered) - 1, max(0, int(round(q * (len(ordered) - 1)))))]


def fitted(rig, objects, bone, kind):
    """A collider for `bone` fitted to the vertices that follow it (points_of): `kind` "sphere" (about the middle of
    their box), "along" or "limb" (a capsule along the bone through the middle of their cross-section); its radius as
    OUTSIDE and SURFACE say; a capsule shorter than its two ends is a sphere. Returns the collider's value without its
    group, in the bone's space."""
    data = rig.data.bones[bone]
    to_bone = data.matrix_local.inverted()
    points = [to_bone @ p for p in points_of(rig, objects, bone)]
    if len(points) < 8:
        raise ValueError(f"{bone}: only {len(points)} vertices follow it, too few to fit a collider")
    if kind == "sphere":
        low = Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points)))
        high = Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))
        centre = (low + high) / 2
        radius = quantile([(p - centre).length for p in points], 1 - OUTSIDE)
        return {"shape": "sphere", "radius": round(radius, 5), "offset": [round(c, 5) for c in centre]}
    if kind in ("along", "limb"):
        axis = Vector((0, 1, 0))
        u = axis.orthogonal().normalized()
        w = axis.cross(u).normalized()
        # A limb's cross-section and radius from its middle half (its joints' flesh left out: a buttock on the thigh, the
        # armpit on the upper arm), its radius at its surface; a short bone's (the neck, a shoulder, a hand) from all of it,
        # a little inside.
        length = data.length
        middle = [p for p in points if 0.25 * length <= p.y <= 0.75 * length] if kind == "limb" else points
        if len(middle) < 8:
            middle = points
        mu, mw = [p.dot(u) for p in middle], [p.dot(w) for p in middle]
        cu, cw = (min(mu) + max(mu)) / 2, (min(mw) + max(mw)) / 2
        share = SURFACE if kind == "limb" else 1 - OUTSIDE
        radius = quantile([math.hypot(a - cu, b - cw) for a, b in zip(mu, mw)], share)
        line = u * cu + w * cw
    else:
        raise ValueError(f"{bone}: no collider kind {kind}")
    us, ws, ts = [p.dot(u) for p in points], [p.dot(w) for p in points], [p.dot(axis) for p in points]
    lu, lw = line.dot(u), line.dot(w)
    across = [math.hypot(a - lu, b - lw) for a, b in zip(us, ws)]
    # Its ends where the surface closes in on its line (the vertices within its radius of the line), so its round ends
    # stay inside the body there; a limb's open tube has none: its box.
    centre = (min(ts) + max(ts)) / 2
    near = [t for t, d in zip(ts, across) if d <= radius]
    first = min([t for t in near if t < centre], default=min(ts)) + radius
    last = max([t for t in near if t > centre], default=max(ts)) - radius
    if last <= first:
        middle = line + axis * centre
        return {"shape": "sphere", "radius": round(radius, 5), "offset": [round(c, 5) for c in middle]}
    head, tail = line + axis * first, line + axis * last
    return {"shape": "capsule", "radius": round(radius, 5), "offset": [round(c, 5) for c in head], "tail": [round(c, 5) for c in tail]}


def surface(rig, objects, moved=()):
    """The body's outside at rest (the armature's space): the vertices of `objects` (as evaluated) that lie on it, each
    with its normal and the bone it follows most. A vertex lies on the outside when, looking out along its normal, the
    first surface met (if any) faces back toward it (another part's outside: the other thigh), not away from it (a
    surface seen from inside: the vertex is an inner piece's, the trunk under a close top, a leg inside the shorts, a cap
    closing a piece). Those that follow a bone of `moved` most (a chain's: the bust's) are left out. Returns (places,
    normals, bones): numpy arrays, (n, 3), (n, 3) and the bones' names."""
    import bpy
    depsgraph = bpy.context.evaluated_depsgraph_get()
    to_rig = np.array(rig.matrix_world.inverted())
    places, normals, bones, polygons, base = [], [], [], [], 0
    for obj in objects:
        evaluated = obj.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        world = to_rig @ np.array(obj.matrix_world)
        count = len(mesh.vertices)
        co, no = np.empty(count * 3), np.empty(count * 3)
        mesh.vertices.foreach_get("co", co)
        mesh.vertex_normals.foreach_get("vector", no)
        places.append(co.reshape(-1, 3) @ world[:3, :3].T + world[:3, 3])
        turned = no.reshape(-1, 3) @ np.linalg.inv(world[:3, :3])
        normals.append(turned / np.maximum(np.linalg.norm(turned, axis=1, keepdims=True), 1e-12))
        names = {group.index: group.name for group in obj.vertex_groups}
        for vertex in mesh.vertices:
            main = max(vertex.groups, key=lambda g: g.weight, default=None)
            bones.append(names.get(main.group) if main is not None and main.weight > 0 else None)
        polygons += [[base + i for i in polygon.vertices] for polygon in mesh.polygons]
        base += count
        evaluated.to_mesh_clear()
    places, normals = np.concatenate(places), np.concatenate(normals)
    tree = BVHTree.FromPolygons([Vector(p) for p in places], polygons)
    outside = np.ones(len(places), bool)
    for i, (p, n) in enumerate(zip(places, normals)):
        n = Vector(n)
        hit, facing, _, _ = tree.ray_cast(Vector(p) + n * 0.0005, n, 1.0)
        outside[i] = hit is None or facing.dot(n) < 0
    keep = outside & np.array([bone is not None and bone not in moved for bone in bones])
    return places[keep], normals[keep], np.array([bone for bone, k in zip(bones, keep) if k], dtype=str)


def _hull(points):
    """The convex outline of 2D points, counter-clockwise (the monotone chain), without repeated points."""
    pts = sorted(set(map(tuple, np.round(points, 7))))
    if len(pts) < 3:
        return np.array(pts)

    def turn(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lower, upper = [], []
    for p in pts:
        while len(lower) >= 2 and turn(lower[-2], lower[-1], p) <= 0:
            lower.pop()
        lower.append(p)
    for p in reversed(pts):
        while len(upper) >= 2 and turn(upper[-2], upper[-1], p) <= 0:
            upper.pop()
        upper.append(p)
    return np.array(lower[:-1] + upper[:-1])


def _simplified(outline, tolerance):
    """A convex counter-clockwise outline with only the vertices needed for every dropped one to lie within `tolerance`
    of the edge kept over it (Douglas-Peucker from its two farthest-apart vertices), and each kept edge's line moved out
    to its farthest dropped vertex. Returns the kept vertices and each kept edge's line ((point, inward normal), its
    first vertex's edge first)."""
    n = len(outline)
    if n < 3:
        return outline, []
    apart = np.linalg.norm(outline[:, None] - outline[None], axis=2)
    i, j = sorted(np.unravel_index(int(np.argmax(apart)), apart.shape))
    keep = {int(i), int(j)}

    def split(a, b):
        run = [(a + k) % n for k in range((b - a) % n + 1)]
        if len(run) <= 2:
            return
        p, q = outline[run[0]], outline[run[-1]]
        edge = q - p
        inward = np.array([-edge[1], edge[0]]) / np.linalg.norm(edge)
        out = -(outline[run[1:-1]] - p) @ inward
        k = int(np.argmax(out))
        if out[k] > tolerance:
            keep.add(run[1 + k])
            split(run[0], run[1 + k])
            split(run[1 + k], run[-1])
    split(i, j)
    split(j, i)
    kept = sorted(keep)
    lines = []
    for a, b in zip(kept, kept[1:] + kept[:1]):
        p, q = outline[a], outline[b]
        edge = q - p
        inward = np.array([-edge[1], edge[0]]) / np.linalg.norm(edge)
        dropped = [outline[(a + k) % n] for k in range(1, (b - a) % n)]
        out = max([0.0] + [-(v - p) @ inward for v in dropped])
        lines.append((p - inward * out, inward))
    return outline[kept], lines


def _shrunk(lines, distance, around):
    """The convex outline the lines' inward half planes bound, each line moved in by `distance` (clipped from a box about
    the point `around`): its vertices (nearer than 0.5 mm merged), or None when nothing is left."""
    size = 4.0
    out = [around + np.array(c) * size for c in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for p, inward in lines:
        clipped = []
        for k in range(len(out)):
            u, v = out[k], out[(k + 1) % len(out)]
            su, sv = (u - p) @ inward - distance, (v - p) @ inward - distance
            if su >= 0:
                clipped.append(u)
            if (su >= 0) != (sv >= 0):
                clipped.append(u + (v - u) * (su / (su - sv)))
        out = clipped
        if not out:
            return None
    merged = []
    for v in out:
        if not merged or np.linalg.norm(v - merged[-1]) > 0.0005:
            merged.append(v)
    while len(merged) > 1 and np.linalg.norm(merged[0] - merged[-1]) <= 0.0005:
        merged.pop()
    return np.array(merged)


def fit_bands(points, owners):
    """The bands of capsules covering a body part's surface (GM3-P62; BAND, SIMPLIFY, SHELL, INSET, LEAST): `points` its
    outside's vertices in a frame whose third axis runs across the bands (the trunk's up, a thigh's bone), `owners` the
    bone each follows most. Returns [(bone, head, tail, radius)] in that frame, each band's capsules on the bone most of
    its vertices follow."""
    out = []
    low, high = points[:, 2].min(), points[:, 2].max()
    count = max(1, int(round((high - low) / BAND)))
    edges = np.linspace(low, high, count + 1)
    for b in range(count):
        inside = (points[:, 2] >= edges[b]) & (points[:, 2] <= edges[b + 1])
        if inside.sum() < 3:
            continue
        names, counts = np.unique(owners[inside], return_counts=True)
        bone = str(names[int(np.argmax(counts))])
        level = (edges[b] + edges[b + 1]) / 2
        outline = _hull(points[inside][:, :2])
        if len(outline) < 3:
            continue
        kept, lines = _simplified(outline, SIMPLIFY)
        around = kept.mean(axis=0)
        radius = SHELL
        shrunk = _shrunk(lines, radius + INSET, around)
        if shrunk is None:
            # Thinner than the shell: shrunk as far as it can be (to a line or a point), the radius what that leaves.
            lo, hi = 0.0, radius + INSET
            for _ in range(30):
                mid = (lo + hi) / 2
                lo, hi = (mid, hi) if _shrunk(lines, mid, around) is not None else (lo, mid)
            radius = lo - INSET
            shrunk = _shrunk(lines, lo, around)
            if shrunk is None or radius < LEAST:
                continue
        ends = [(shrunk[k], shrunk[(k + 1) % len(shrunk)]) for k in range(len(shrunk))] if len(shrunk) > 2 else [(shrunk[0], shrunk[-1])]
        for a, c in ends:
            out.append((bone, np.array([a[0], a[1], level]), np.array([c[0], c[1], level]), radius))
    return out


def _cut(head, tail, radius, clear):
    """A capsule's pieces that keep `clear` ((points, distance)) clear: the parts of its line whose points stay at least
    its radius and the distance from every point (at most two pieces per point; none shorter than a millimetre, a piece
    no longer than its line's step a sphere). Returns [(head, tail)]."""
    points, distance = clear
    length = np.linalg.norm(tail - head)
    steps = max(1, int(math.ceil(length / 0.001)))
    line = head + np.outer(np.linspace(0, 1, steps + 1), tail - head)
    free = np.ones(len(line), bool)
    for p in points:
        free &= np.linalg.norm(line - p, axis=1) >= radius + distance
    pieces, start = [], None
    for k, ok in enumerate(list(free) + [False]):
        if ok and start is None:
            start = k
        elif not ok and start is not None:
            pieces.append((line[start], line[k - 1]))
            start = None
    return pieces


def write(rig, objects, chains=(), colliders=None, clear=None):
    """The one writer of a model's spring extras: each chain of `chains` ((root, preset, groups, limits) or (root,
    preset, groups, limits, ties): limits {bone: (shape, rotation)}, ties the roots of the chains of `chains` it is tied
    to, each pair once, of its own length) as `spring` on its root ("ties" only when it has some) and `limit` on its
    joints, after checking its form; the colliders of
    `colliders` ({bone: (group, kind)}, BODY_COLLIDERS' form) fitted to `objects`: a sphere's or a capsule's to the
    vertices that follow its bone (fitted), the trunk's and the thighs' bands to the body's outside (surface, fit_bands:
    the trunk's from the lowest of its vertices that follow the hips up, those of the thighs above it among them, each
    thigh's over all of its vertices, above the crotch too, as they go with the thigh when it swings). `clear` ((points,
    distance, groups), the points in the world as built): points the colliders of
    those groups keep the distance clear of (a tailed race's tails' joints at rest, each capsule cut short where it passes
    them: their chains aren't pushed at rest). Writes each bone's list as `colliders`; returns them ({bone: [value]})."""
    moved = set()
    lengths = {chain[0]: len(chain_of(rig, chain[0])) for chain in chains}
    pairs = set()
    for root, preset, groups, limits, *rest in chains:
        bones = check_chain(rig, root)
        moved.update(bones)
        ties = list(rest[0]) if rest else []
        for tie in ties:
            if tie == root or tie not in lengths:
                raise ValueError(f"the chain at {root} is tied to {tie}, not another chain written with it")
            if lengths[tie] != len(bones):
                raise ValueError(f"the chain at {root} is tied to {tie}, of another length")
            if frozenset((root, tie)) in pairs:
                raise ValueError(f"the chains at {root} and {tie} are tied twice")
            pairs.add(frozenset((root, tie)))
        rig.data.bones[root]["spring"] = {"preset": preset, "colliders": list(groups)} | ({"ties": ties} if ties else {})
        for bone, (shape, rotation) in (limits or {}).items():
            if bone not in bones[:-1]:
                raise ValueError(f"a limit on {bone}, not a joint of the chain at {root}")
            rig.data.bones[bone]["limit"] = {"shape": shape, "rotation": list(rotation)}
    colliders = colliders or {}
    for bone, (group, kind) in colliders.items():
        if bone in moved:
            raise ValueError(f"a collider on {bone}, a chain's bone")
        if group == GROUND:
            raise ValueError(f"{bone}'s collider in the group {GROUND}, the figure's ground")
    written = {}
    for bone, (group, kind) in colliders.items():
        if kind not in ("trunk", "bands"):
            written[bone] = [dict(fitted(rig, objects, bone, kind), group=group)]
    banded = [bone for bone, (_, kind) in colliders.items() if kind in ("trunk", "bands")]
    if banded:
        places, _, owners = surface(rig, objects, moved)
        trunk = [bone for bone in banded if colliders[bone][1] == "trunk"]
        if "hips" not in trunk:
            raise ValueError("the trunk's bands need the hips among the trunk's bones (their lowest vertex is the crotch)")
        crotch = places[owners == "hips"][:, 2].min()
        thighs = [bone for bone in banded if colliders[bone][1] == "bands"]
        pick = np.isin(owners, trunk) | (np.isin(owners, thighs) & (places[:, 2] >= crotch))
        # Each band on the trunk's bone most of its vertices follow (a buttock's lower part follows a thigh).
        trunk_owners = np.where(np.isin(owners[pick], trunk), owners[pick], "hips")
        pieces = fit_bands(places[pick], trunk_owners)
        for bone in thighs:
            frame = rig.data.bones[bone].matrix_local
            to_bone = np.array(frame.inverted())
            # All of the thigh's, those above the crotch too (the hips' bands cover them at rest, but they go with the
            # thigh as it swings: a skirt's or a cape's chain meets them there).
            mine = places[owners == bone]
            local = mine @ to_bone[:3, :3].T + to_bone[:3, 3]
            # The bone's frame turned so its Y (along it) is the third axis: (X, Z, Y).
            across = local[:, [0, 2, 1]]
            for _, a, c, r in fit_bands(across, np.array([bone] * len(across))):
                head, tail = ((np.array(frame) @ np.array([v[0], v[2], v[1], 1.0]))[:3] for v in (a, c))
                pieces.append((bone, head, tail, r))
        if clear:
            to_rig = np.array(rig.matrix_world.inverted())
            kept = [to_rig[:3, :3] @ np.array(p) + to_rig[:3, 3] for p in clear[0]]
        for bone, head, tail, radius in pieces:
            group = colliders[bone][0]
            parts = [(head, tail)]
            if clear and group in clear[2]:
                parts = _cut(head, tail, radius, (kept, clear[1]))
            to_bone = np.array(rig.data.bones[bone].matrix_local.inverted())
            for a, c in parts:
                a, c = (to_bone[:3, :3] @ v + to_bone[:3, 3] for v in (a, c))
                value = {"shape": "sphere", "radius": round(float(radius), 5), "offset": [round(float(x), 5) for x in a]}
                if np.linalg.norm(c - a) > 1e-4:
                    value = dict(value, shape="capsule", tail=[round(float(x), 5) for x in c])
                written.setdefault(bone, []).append(dict(value, group=group))
        for bone in banded:
            if bone not in written:
                raise ValueError(f"{bone}: no band of the body's surface follows it, so it has no colliders")
    for bone, values in written.items():
        rig.data.bones[bone]["colliders"] = values
    return written


def scale_colliders(rig, size):
    """The colliders' offsets, tails and radii at `size` (a body exported at its size, bodies.export_sized)."""
    for bone in rig.data.bones:
        if "colliders" in bone:
            values = []
            for value in bone["colliders"]:
                value = value.to_dict()
                value["radius"] = round(value["radius"] * size, 5)
                for key in ("offset", "tail"):
                    if key in value:
                        value[key] = [round(c * size, 5) for c in value[key]]
                values.append(value)
            bone["colliders"] = values


def arc_length(path, point):
    """How far along the polyline `path` the point nearest `point` is (before its start or past its end: on along its
    first or last stretch, so below 0 or past the whole length)."""
    best, start = None, 0.0
    last = len(path) - 2
    for index, (a, b) in enumerate(zip(path, path[1:])):
        way = b - a
        length = way.length
        if length < 1e-12:
            continue
        t = (point - a).dot(way) / (length * length)
        if index > 0:                            # only the first stretch runs on before the start
            t = max(t, 0.0)
        if index < last:                         # only the last runs on past the end
            t = min(t, 1.0)
        distance = (point - (a + way * min(max(t, 0.0), 1.0))).length
        if best is None or distance < best[0] - 1e-9:
            best = (distance, start + t * length)
        start += length
    return best[1]


def chain_weights(points, path, marks, bones, parent, blend=0.35):
    """Weights along a chain for points of a piece laid along the polyline `path` (dense: a rounded path), `marks` the
    arc lengths along it of the chain's joints (its root's head first, its last tail last), `bones` the chain's bones
    but its leaf, `parent` what the piece follows before the chain (a bone's name): each point by along_weights at its
    nearest point's arc length on the path. Returns [{bone: weight}]."""
    return [along_weights(arc_length(path, point), marks, bones, parent, blend) for point in points]


def along_weights(s, marks, bones, parent, blend=0.35):
    """The weights of a point `s` along a chain whose joints are at `marks` (increasing; its root's head first, its last
    tail last), `bones` the chain's bones but its leaf: the bone of the stretch it lies along, near a joint blended with
    the bone before it (half and half at the joint, its own alone `blend` of the shorter stretch on); before the root's
    head `parent` (a bone's name, or weights {bone: weight}, as a piece's skin there follows the body's), blended toward
    the root over `blend` of the first stretch. Returns {bone: weight}."""
    lengths = [b - a for a, b in zip(marks, marks[1:])]
    before_root = list(parent.items()) if isinstance(parent, dict) else [(parent, 1.0)]
    if s < marks[0]:
        share = 0.5 * max(0.0, 1 - (marks[0] - s) / (blend * lengths[0]))
        return _blend([(bone, weight * (1 - share)) for bone, weight in before_root] + [(bones[0], share)])
    index = len(lengths) - 1
    for i in range(len(lengths)):
        if s < marks[i + 1]:
            index = i
            break
    before = before_root if index == 0 else [(bones[index - 1], 1.0)]
    width = blend * min(lengths[index], lengths[index - 1] if index > 0 else lengths[index])
    share = 0.5 * max(0.0, 1 - (s - marks[index]) / width) if width > 0 else 0.0
    return _blend([(bone, weight * share) for bone, weight in before] + [(bones[index], 1 - share)])


def bind_weighted(rig, obj, rows):
    """A piece deformed by the rig with these weights ({bone: weight} per vertex, in its vertices' order)."""
    groups = {}
    for index, row in enumerate(rows):
        for bone, weight in row.items():
            group = groups.get(bone) or obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
            groups[bone] = group
            group.add([index], weight, "REPLACE")
    modifier = obj.modifiers.new("armature", "ARMATURE")
    modifier.object = rig
    obj.parent = rig


def _blend(pairs):
    out = {}
    for bone, weight in pairs:
        if weight > 1e-4:
            out[bone] = out.get(bone, 0.0) + weight
    total = sum(out.values()) or 1.0
    return {bone: weight / total for bone, weight in out.items()}
