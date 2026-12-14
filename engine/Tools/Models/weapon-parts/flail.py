# The flail's chain as spring bones in its head's model (GM3 step 18; the manager's step 9 flail_rig.py, Q18): the helpers
# of flail_rig.py as they were (its render and its arguments left out), used by build.py to rig the flail's head. The
# chain's joints where its links meet, walked from the ring on the head's cap, the last bone to the ball's centre; every
# piece skinned whole to the bone nearest it (a link never bends); the ball on the last bone.
import bmesh
from mathutils import Matrix, Vector

import rt
import specs as T

TO_ITEM = Matrix(((0, 1, 0, 0), (0, 0, 1, 0), (1, 0, 0, 0), (0, 0, 0, 1)))     # builders' (x, y, z) -> the item's (y, z, x)
GROUPS = ["chest", "waist", "hips", "thighs", "shins", "ground"]               # what the chain meets (the manager's choice)
# Each maker's ball: its radius and how far its centre hangs under the chain path's end (rt.py, dw.py ... `_flail`).
BALL = {"roundtable": (0.050, 0.058), "dwarven": (0.046, 0.058), "elven": (0.049, 0.060), "abyss": (0.044, 0.056), "hellmade": (0.044, 0.056),
        "hearthforge": (0.040, 0.058), "outlaw": (0.038, 0.058)}


def item(x, z):
    return TO_ITEM @ Vector((x, 0.0, z))


def islands_of(obj):
    """The pieces of a mesh object: [(vertex indices, centre in the world)], vertices joined by edges."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    seen, out = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        stack, island = [v], []
        seen.add(v.index)
        while stack:
            u = stack.pop()
            island.append(u.index)
            for e in u.link_edges:
                w = e.other_vert(u)
                if w.index not in seen:
                    seen.add(w.index)
                    stack.append(w)
        out.append((island, sum((obj.matrix_world @ bm.verts[i].co for i in island), Vector()) / len(island)))
    bm.free()
    return out


def chain_points(objects, spec, maker):
    """The chain's joints where its links meet: the links walked from the ring on the cap, a joint where each link and
    the next touch; the last bone from the last joint to the ball's centre. In the item's frame."""
    chain = [o for o in objects if o.name.endswith(".chain")][0]
    links = islands_of(chain)
    anchor = item(0.0, spec["top"] + 0.018)
    order = [min(links, key=lambda pc: (pc[1] - anchor).length)]
    rest = [pc for pc in links if pc is not order[0]]
    while rest:
        nxt = min(rest, key=lambda pc: (pc[1] - order[-1][1]).length)
        order.append(nxt)
        rest = [pc for pc in rest if pc is not nxt]
    joints = []
    for (a, _), (b, _) in zip(order, order[1:]):          # where a link and the next touch: their nearest two vertices
        pa = [chain.matrix_world @ chain.data.vertices[i].co for i in a]
        pb = [chain.matrix_world @ chain.data.vertices[i].co for i in b]
        u, v = min(((u, v) for u in pa for v in pb), key=lambda uv: (uv[0] - uv[1]).length)
        joints.append((u + v) / 2)
    end = rt.FLAIL_PATH[-1]
    radius, drop = BALL.get(maker, BALL["roundtable"])
    return joints + [item(end[0] + 0.004, end[1] - drop + spec["top"])], len(order), radius


def segment_distance(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-12)))
    return (p - (a + ab * t)).length


def rig(MM, objects, maker):
    """The head's rig (flail_rig.py's main without its render): the bone `haft` (the rigid parts) and the chain
    `flail.0`.. + `flail.end`; each piece of each object weighted whole to its bone (on the ball, even facing the haft, the
    last bone); the objects parented to the rig with an Armature modifier; the spring on `flail.0` with the maker's preset
    (`flail-chain-<maker>`: its hit radius the ball's, the manager's rule, which a chain's model can't carry itself)."""
    spec = T.HAFTED["flail"]
    points, _, radius = chain_points(objects, spec, maker)
    haft = (item(0, spec["butt"]), item(0, spec["top"] + 0.022))
    bones = [("haft", tuple(haft[0]), tuple(haft[1]), None, False)]
    bones += MM.chain_bones("flail", [tuple(p) for p in points], "haft")
    armature = MM.armature("Flail", bones)
    segments = {"haft": haft}
    for i in range(len(points) - 1):
        segments[f"flail.{i}"] = (points[i], points[i + 1])
    for obj in objects:
        groups = {name: obj.vertex_groups.new(name=name) for name in segments}
        for island, centre in islands_of(obj):
            bone = min(segments, key=lambda n: segment_distance(centre, *segments[n]))
            if ".main." in obj.name and (centre - points[-1]).length < radius + 0.030:     # on the ball, even facing the haft
                bone = f"flail.{len(points) - 2}"
            groups[bone].add(island, 1.0, "REPLACE")
        obj.parent = armature
        obj.matrix_parent_inverse = armature.matrix_world.inverted()
        obj.modifiers.new("Armature", "ARMATURE").object = armature
    MM.spring(armature, "flail.0", preset(maker), GROUPS)
    return armature


def preset(maker):
    """The spring preset of a maker's flail chain: its hit radius its ball's (BALL)."""
    return "flail-chain-" + (maker if maker in BALL else "roundtable")
