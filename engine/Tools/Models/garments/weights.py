# weights.py: the armour's weight rules and the shells copied from the body (GM3 step 18; Docs/Game/Arms.md, "How it
# works", step 18): the manager's step 13 wear.py (claude-work/gm3/step13/wear.py) as approved, its "weights" and "copies
# of the body" sections copied unchanged; its clips, measures, renders and main are the scratch's own and not here. Each
# piece of an outfit names its rule (trunk, arm, leg, hanging, head, neck, cape, skirt, side-skirt, bone:<bone>,
# mix:<bone>=<share>,..., skin:<body pieces>), by which bind() weights it to the fit body's bones; copy_of() lays a shell
# over part of a body piece with that piece's own weights (the lining, the gloves, the shoes). The cloth (the tabard, the
# capes, Hellmade's skirt, Hearthforge's surcoat) follows these rules too, not spring chains: the manager's choice of
# 2026-12-14 (chains come when armour is first worn on a moving figure).
import bmesh
import bpy
from mathutils import Vector

import body
import fitkit as G
import itemkit as K
import skeleton
from kit2 import smoothstep

# ------------------------------------------------------------------------------------------------ weights

def _rename(weights, side):
    return {(k[:-2] + "." + side if k.endswith(".L") else k): v for k, v in weights.items()}


def _blend(pairs):
    out = {}
    for bone, weight in pairs:
        if weight > 1e-4:
            out[bone] = out.get(bone, 0.0) + weight
    total = sum(out.values()) or 1.0
    return {bone: weight / total for bone, weight in out.items()}


def trunk_rule(q, side):
    w = skeleton.trunk_weights(q, side)
    bust = w.pop(f"bust.{side}", 0.0)           # a plate or a coat doesn't ride on the bust's springs
    if bust:
        w["chest"] = w.get("chest", 0.0) + bust
    return w


def arm_rule(q, side):
    lengths = [0.0]
    for a, b in zip(body.ARM, body.ARM[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    at_shoulder, at_elbow = lengths[1] / lengths[-1], lengths[3] / lengths[-1]
    s = G.arm_share(q)
    t0 = smoothstep(at_shoulder - 0.05, at_shoulder + 0.05, s)
    t1 = smoothstep(at_elbow - 0.07, at_elbow + 0.07, s)
    t2 = smoothstep(0.93, 1.0, s)
    return _rename(_blend([("shoulder.L", 1 - t0), ("upper_arm.L", t0 * (1 - t1)), ("forearm.L", t1 * (1 - t2)), ("hand.L", t2)]), side)


def leg_rule(q, side):
    return _rename(skeleton.leg_weights(q), side)


def hanging_rule(q, side, top=0.90, low=0.62):
    """Cloth hanging in front of or behind the thighs (a tabard's skirt, a robe's): the trunk's above `top`; below, the
    hips' giving way to both thighs, half each, by the hem (until step 18 hangs it on chains)."""
    t = smoothstep(top, low, q.z)
    above = trunk_rule(Vector((q.x, q.y, max(q.z, top))), side)
    pairs = [(bone, w * (1 - t)) for bone, w in above.items()]
    pairs += [("hips", t * 0.30), ("thigh.L", t * 0.35), ("thigh.R", t * 0.35)]
    return _blend(pairs)


PIECES = {}     # the body's pieces by name, for the skin rule
_SKIN = {}


def skin_weights(names, pb):
    """The weights of the body under a point: the four nearest points of the named body pieces, by inverse distance
    (a shell that moves as the skin under it does, as the lining does)."""
    if names not in _SKIN:
        from mathutils.kdtree import KDTree
        found = []
        for name in names.split(","):
            o = PIECES[name]
            groups = {g.index: g.name for g in o.vertex_groups}
            for v in o.data.vertices:
                found.append((o.matrix_world @ v.co, {groups[g.group]: g.weight for g in v.groups if g.weight > 1e-4}))
        tree = KDTree(len(found))
        for i, (co, _) in enumerate(found):
            tree.insert(co, i)
        tree.balance()
        _SKIN[names] = (tree, found)
    tree, found = _SKIN[names]
    pairs = []
    for _, i, d in tree.find_n(pb, 4):
        pairs += [(bone, w / (d + 1e-4)) for bone, w in found[i][1].items()]
    return _blend(pairs)


def weights_for(rule, pb):
    if rule.startswith("skin:"):
        return skin_weights(rule[5:], pb)
    p = G.modelled(pb)
    side = "L" if p.x >= 0 else "R"
    q = Vector((abs(p.x), p.y, p.z))
    if rule == "trunk":
        return trunk_rule(q, side)
    if rule == "arm":
        return arm_rule(q, side)
    if rule == "leg":
        return leg_rule(q, side)
    if rule == "hanging":
        return hanging_rule(q, side)
    if rule == "head":
        return {"head": 1.0}
    if rule == "neck":
        return skeleton.neck_weights(q) if q.z >= 1.300 else trunk_rule(q, side)
    if rule == "cape":
        # a cape hanging from the upper back: the chest's at the shoulders, giving way to the hips' (and a little the
        # thighs') toward the hem (step 5's cloth springs swing it in the engine)
        t = smoothstep(1.12, 0.80, q.z)
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 1.12))), side)
        return _blend([(bone, w * (1 - t)) for bone, w in above.items()] + [("hips", t * 0.80), ("thigh.L", t * 0.10), ("thigh.R", t * 0.10)])
    if rule == "skirt":
        # a long pleated skirt (Hellmade's, to above the knee): each side's cloth the hips' at the waist, more and more its
        # thigh's toward the hem, so a striding thigh carries its side of the skirt with it (the springs swing it in the engine)
        t = smoothstep(0.97, 0.78, q.z)
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 0.97))), side)
        return _blend([(bone, w * (1 - t)) for bone, w in above.items()] + [("hips", t * 0.14), (f"thigh.{side}", t * 0.86)])
    if rule == "side-skirt":
        # a skirt's half beside one thigh (a hauberk's, split front and back): the hips' at the top, more and more its
        # thigh's toward the hem
        t = smoothstep(0.92, 0.66, q.z)
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 0.92))), side)
        return _blend([(bone, w * (1 - t)) for bone, w in above.items()] + [("hips", t * 0.35), (f"thigh.{side}", t * 0.65)])
    if rule.startswith("bone:"):
        return {rule[5:].replace("{s}", side): 1.0}
    if rule.startswith("mix:"):
        return _blend([(pair.split("=")[0].replace("{s}", side), float(pair.split("=")[1])) for pair in rule[4:].split(",")])
    raise KeyError(rule)


def bind(obj, rig, rule):
    """Vertex groups by the rule, the armature modifier, parented to the rig."""
    groups = {}
    for v in obj.data.vertices:
        for bone, w in weights_for(rule, obj.matrix_world @ v.co).items():
            if bone not in groups:
                groups[bone] = obj.vertex_groups.new(name=bone)
            groups[bone].add([v.index], w, "REPLACE")
    _armature(obj, rig)


def _armature(obj, rig):
    modifier = obj.modifiers.new("armature", "ARMATURE")
    modifier.object = rig
    obj.parent = rig


# ------------------------------------------------------------------------------------------------ copies of the body

def copy_of(source, keep, grow, mats, name, rig):
    """A shell laid over part of a body piece: its points that `keep(index, built point)` grown out along their
    normals by `grow` (metres, or a rule of the built point), in `mats` (a material name, or a rule of the face's
    centre giving one), with the piece's own weights."""
    mesh = source.data.copy()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.matrix_world = source.matrix_world.copy()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    drop = [v for v in bm.verts if not keep(v.index, obj.matrix_world @ v.co)]
    bmesh.ops.delete(bm, geom=drop, context="VERTS")
    bm.normal_update()
    for v in bm.verts:
        g = grow(obj.matrix_world @ v.co) if callable(grow) else grow
        v.co = v.co + v.normal * g
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.clear()
    names = []
    for poly in mesh.polygons:
        m = mats(obj.matrix_world @ poly.center) if callable(mats) else mats
        if m not in names:
            names.append(m)
            mesh.materials.append(K.MATERIALS[m])
        poly.material_index = names.index(m)
    for modifier in list(obj.modifiers):
        obj.modifiers.remove(modifier)
    _armature(obj, rig)
    return obj


