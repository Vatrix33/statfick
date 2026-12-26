# weights.py: the armour's weight rules and the shells copied from the body (GM3 step 18; Docs/Game/Arms.md, "How it
# works", step 18): the manager's step 13 wear.py (claude-work/gm3/step13/wear.py) as approved, its "weights" and "copies
# of the body" sections copied unchanged; its clips, measures, renders and main are the scratch's own and not here. Each
# piece of an outfit names its rule (trunk, arm, leg, hanging, head, neck, cape, skirt, side-skirt, robe, mantle, cowl,
# mermaid, mermaid-coat, peplum, furcoat, bone:<bone>, mix:<bone>=<share>,..., skin:<body pieces>), by which bind() weights
# it to the fit body's bones, a piece of small rigid things (leaves, locks of fur, pouches) each as one at the seat it grows
# from (its `seats`); copy_of() lays a shell over part of a body piece with that piece's own weights (the lining, the
# gloves, the shoes). The cloth (the tabard, the
# capes, Hellmade's skirt, Hearthforge's surcoat) follows these rules too, not spring chains: the manager's choice of
# 2026-12-14 (chains come when armour is first worn on a moving figure). The rule robe, step 13's later one for a long
# skirt all round, came with the user's Q236 (2026-12-16): the tabard, the surcoat and the skirts under them follow a
# stride by it (rt13.STRIDE, HELD). Its clothing rules (mantle, cowl, the seats, and the Vampiric women's mermaid,
# mermaid-coat, peplum and furcoat) came with batch 2c's clothing.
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


def arm_line_x(z):
    """How far out the left arm's line lies at a modelled height (its shoulder above it)."""
    line = [p for p in body.ARM[1:]]
    if z >= line[0].z:
        return line[0].x
    for a, b in zip(line, line[1:]):
        if z >= b.z:
            return a.x + (b.x - a.x) * (a.z - z) / (a.z - b.z)
    return line[-1].x


def smooth_share(q):
    """G.arm_share without its steps: the nearest point on the arm's line itself, not the nearest of its samples."""
    path, shares = G._arm_path()
    i = min(range(len(path)), key=lambda k: (path[k] - q).length_squared)
    best = None
    for a, b in ((i - 1, i), (i, i + 1)):
        if a < 0 or b >= len(path):
            continue
        d = path[b] - path[a]
        t = min(max((q - path[a]).dot(d) / max(d.length_squared, 1e-12), 0.0), 1.0)
        far = (path[a] + d * t - q).length_squared
        if best is None or far < best[0]:
            best = (far, shares[a] + (shares[b] - shares[a]) * t)
    return best[1]


def arm_rule(q, side, share=None):
    lengths = [0.0]
    for a, b in zip(body.ARM, body.ARM[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    at_shoulder, at_elbow = lengths[1] / lengths[-1], lengths[3] / lengths[-1]
    s = G.arm_share(q) if share is None else share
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


def across_weights(names, pb, reach=0.060, steps=4, tall=0.0):
    """skin_weights taken over a width across the body (a tent of +- reach): between the thighs the nearest one changes
    sides at a line, and the cloth there tore into a step when one of them moved (GM3 step 13, after Q211). With `tall`,
    over a height too (+- tall: cloth standing off the seat, its nearest skin changing from the seat's to the thigh's at
    the fold below it, stepped there when the thigh moved)."""
    if tall > 0.0:
        pairs = []
        for k in range(-2, 3):
            w = 1.0 - abs(k) / 3
            pairs += [(bone, v * w) for bone, v in across_weights(names, Vector((pb.x, pb.y, pb.z + tall * k / 2)), reach, steps).items()]
        return _blend(pairs)
    if abs(pb.x) > reach + 0.02:
        return skin_weights(names, pb)
    pairs = []
    for i in range(-steps, steps + 1):
        w = 1.0 - abs(i) / (steps + 1)
        pairs += [(bone, v * w) for bone, v in skin_weights(names, Vector((pb.x + reach * i / steps, pb.y, pb.z))).items()]
    return _blend(pairs)


# The rule robe's cloth behind the legs (step 13's ROBE as approved, Q222): from how far before to how far behind the leg's
# line it counts as behind, the shin's share there and the heights it comes in between, the hips' share behind the thighs.
ROBE = (-0.05, 0.05, 1.0, 0.53, 0.27, 0.35)
# The Vampiric women's gown, coat and peplum (step 13's MERMAID, SEAT, SEATZ, LAP, LAPZ, PEPLUM and FURCOAT as approved,
# Q305, Q308, Q313; its BACK, all nothing, is left out): the mermaid gown's reach across the middle, the heights its flare
# comes in between, its sides' widths at the knee and at the hem, the shin's share, the reach and the height added low down,
# where behind the seat begins; the seat's heights and the thighs' share there; the lap's; the peplum's reach and height;
# the fur coat's thighs' share.
MERMAID = (0.020, 0.42, 0.32, 0.035, 0.075, 0.45, 0.015, 0.020, 0.04, 0.09)
SEAT = (0.70, 0.90, 0.66, 0.060)
SEATZ = (0.40, 0.48, 0.0)
LAP = (0.02, 0.06, 0.80, 0.030)
LAPZ = (0.52, 0.60)
PEPLUM = (0.040, 0.030)
FURCOAT = 0.60
# The Hellmade throne knight's cape on the ground (step 13's TRAIN as approved, Q296, Q331): the legs' share at its hem,
# the shins' share of that, and the width across which a point is shared between the legs.
TRAIN = (0.85, 0.75, 0.20)


def weights_for(rule, pb, reach=None, tall=None):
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
    if rule == "cowl":
        # a raised hood whose cowl lies over a short cape: the neck's, its edge on the shoulders moving as the cape does
        w = smoothstep(1.365, 1.315, q.z) * smoothstep(arm_line_x(q.z) - 0.056, arm_line_x(q.z) + 0.004, q.x)
        neck = skeleton.neck_weights(q) if q.z >= 1.300 else trunk_rule(q, side)
        return _blend([(b, v * (1 - w)) for b, v in neck.items()] + [(b, v * w) for b, v in arm_rule(q, side, smooth_share(q)).items()])
    if rule == "mantle":
        # a short cape over the shoulders (the Church of Talos's clothing): the chest's between the arms, giving way over
        # the shoulder's width to the arm's own shares, so a raised arm carries its side of the cape
        # (on top of the shoulder all the arm's from its root out, as the sleeve is; lower, in front of and behind the
        # armpit, the chest's further out, so an arm drawn back doesn't pull the cape through the chest)
        # (measured from the arm's own line at the height, whatever the build; the arm's share walked smoothly)
        low = smoothstep(1.285, 1.205, q.z)
        line = arm_line_x(q.z)
        back = 0.024 * low * smoothstep(0.000, 0.040, q.y)        # (behind the arm from further in: an elbow drawn back)
        w = smoothstep(line - 0.056 + 0.018 * low - back, line + 0.004 - 0.014 * low - back, q.x)
        return _blend([(b, v * (1 - w)) for b, v in trunk_rule(q, side).items()] + [(b, v * w) for b, v in arm_rule(q, side, smooth_share(q)).items()])
    if rule == "skirt":
        # a long pleated skirt (Hellmade's, to above the knee): each side's cloth the hips' at the waist, more and more its
        # thigh's toward the hem, so a striding thigh carries its side of the skirt with it (the springs swing it in the engine)
        t = smoothstep(0.97, 0.78, q.z)
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 0.97))), side)
        return _blend([(bone, w * (1 - t)) for bone, w in above.items()] + [("hips", t * 0.14), (f"thigh.{side}", t * 0.86)])
    if rule == "robe" or rule.startswith("robe:"):
        # a long skirt all round (a robe's, a coat's, a short skirt under them; GM3 step 13's clothing): the trunk's at
        # the waist; below it more and more the thighs', each point shared between them by how far it lies to one side
        # (the middle half each), so a striding thigh carries the cloth before and behind it and the middle stretches
        # between; below the knee a part of each side goes with its shin (the springs swing it in the engine)
        # (over the hips it moves as the body under it does, so the tops of the thighs carry it out of their way)
        a = smoothstep(0.96, 0.87, q.z)
        t = smoothstep(0.93, 0.64, q.z)
        behind = smoothstep(ROBE[0], ROBE[1], q.y - G.leg_at(min(max(q.z, 0.12), 0.88)).y)
        if ":" in rule:
            # (robe:<height>:<less>: behind, the cloth keeps to the trunk, not the seat's skin, down to that height, and the
            # thighs' share begins that much lower: a plate's fauld moves with the trunk, and its rim came out through the
            # cloth; GM3 step 18, after Q236)
            top, less = (float(v) for v in rule.split(":")[1:])
            a += (smoothstep(top, top - 0.09, q.z) - a) * behind
            t += (smoothstep(0.93 - less, 0.64, q.z) - t) * behind
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 0.96))), side)
        near = across_weights("shorts,torso,leg,leg-right", pb) if a > 0.0 and t < 1.0 else {}
        s = max(-1.0, min(1.0, p.x / 0.075))
        sides = (("L", 0.5 + 0.5 * s), ("R", 0.5 - 0.5 * s))
        # (behind the shin the cloth is carried by it: a bent knee takes the shin back, and it came out through the robe)
        u = 0.35 * smoothstep(0.50, 0.22, q.z)
        u = u + (ROBE[2] - u) * behind * smoothstep(ROBE[3], ROBE[4], q.z)
        pairs = [(bone, w * (1 - a) * (1 - t)) for bone, w in above.items()]
        # (and behind the thighs it hangs from the seat: the hips' share larger there, so it falls straighter to the hem)
        h = 0.10 + ROBE[5] * behind * (1.0 - smoothstep(ROBE[3] + 0.04, ROBE[4], q.z))
        pairs += [(bone, w * a * (1 - t)) for bone, w in near.items()] + [("hips", t * h)]
        for name, w in sides:
            pairs += [(f"thigh.{name}", t * (1 - h) * w * (1 - u)), (f"shin.{name}", t * (1 - h) * w * u)]
        return _blend(pairs)
    if rule == "peplum":
        # a short skirt standing off a mermaid gown over the hips (the Vampiric women's garb, Q313): the gown's rule taken
        # across the middle more widely (narrowly, its hem stood off the seat and stepped where the sides met)
        return weights_for("mermaid", pb, reach=PEPLUM[0], tall=PEPLUM[1])
    if rule in ("mermaid", "mermaid-coat"):
        # a gown hugging the hips and the legs to the knee, flaring below (the Vampiric women's, Q305): the trunk's at the
        # waist; over the hips and thighs the skin's under it (the shorts', the legs': a striding thigh carries the close
        # cloth over it), taken across the middle narrowly (wider, the other thigh's pulled the cloth off the front of a
        # striding one); from above the knee down each side its thigh's, the two sides shared linearly across the middle
        # (narrowly at the knees, so each carries the cloth over it, widening toward the hem, so the cloth between the
        # parting shins stretches evenly), the shin's share growing below the knee (all of it, the flare folded over
        # itself when the knees bent), all the shin's behind the calf (it carries the cloth there)
        # (the robe's rule left the knees through; the skin's all down creased the flare)
        a = smoothstep(0.96, 0.87, q.z)
        b = smoothstep(MERMAID[1], MERMAID[2], q.z)
        pairs = []
        if b < 1.0:
            above = trunk_rule(Vector((q.x, q.y, max(q.z, 0.96))), side)
            reach = (MERMAID[0] if reach is None else reach) + MERMAID[6] * smoothstep(0.62, 0.52, q.z)
            tall = (MERMAID[7] if tall is None else tall) * smoothstep(0.58, 0.68, q.z)
            near = across_weights("shorts,torso,leg,leg-right", pb, reach=reach, tall=tall) if a > 0.0 else {}
            pairs += [(n, w * (1 - a) * (1 - b)) for n, w in above.items()] + [(n, w * a * (1 - b)) for n, w in near.items()]
        # (behind the seat none of the skin's: there the shorts' shell, the hips', and the tops of its legs, the thighs',
        # overlap, and the nearest skin to cloth standing off them flipped between the two, stepping the hem of a skirt
        # over it; instead the hips' at the top, falling to the thighs' toward the hem, each side its own, shared across
        # the middle)
        seat = smoothstep(MERMAID[8], MERMAID[9], q.y - G.leg_at(min(max(q.z, 0.12), 0.88)).y) * smoothstep(SEATZ[0], SEATZ[1], q.z)
        if seat > 0.0 and rule == "mermaid-coat":
            # (under a coat whose skirt hangs by the robe's rule the robe's, so the two move together: the smooth one
            # took the gown through the coat's tail)
            pairs = [(n, w * (1 - seat)) for n, w in pairs] + [(n, w * seat) for n, w in weights_for("robe", pb).items()]
        elif seat > 0.0:
            t = SEAT[0] * smoothstep(SEAT[1], SEAT[2], q.z)
            t += SEATZ[2] * (1 - t) * smoothstep(0.62, 0.50, q.z)
            sx = smoothstep(-SEAT[3], SEAT[3], p.x)
            hang = [(n, w * (1 - t)) for n, w in trunk_rule(Vector((q.x, q.y, max(q.z, 0.96))), side).items()]
            hang += [("thigh.L", t * sx), ("thigh.R", t * (1 - sx))]
            pairs = [(n, w * (1 - seat)) for n, w in pairs] + [(n, w * seat * (1 - b)) for n, w in _blend(hang).items()]
        # (before the groin the thighs': the skin nearest the cloth bridging the thighs there is the belly's, the hips', and
        # a lifted thigh's groin came 4 cm forward through it; so from under the corset down each side its thigh's, shared
        # across the middle)
        lap = smoothstep(LAP[0], LAP[1], G.leg_at(min(max(q.z, 0.12), 0.88)).y - q.y) * smoothstep(0.93, 0.89, q.z) * smoothstep(LAPZ[0], LAPZ[1], q.z)
        if lap > 0.0:
            t = smoothstep(0.92, LAP[2], q.z)
            sx = smoothstep(-LAP[3], LAP[3], p.x)
            hang = [(n, w * (1 - t)) for n, w in trunk_rule(Vector((q.x, q.y, max(q.z, 0.96))), side).items()]
            hang += [("thigh.L", t * sx), ("thigh.R", t * (1 - sx))]
            pairs = [(n, w * (1 - lap)) for n, w in pairs] + [(n, w * lap) for n, w in _blend(hang).items()]
        if b > 0.0:
            half = MERMAID[3] + (MERMAID[4] - MERMAID[3]) * smoothstep(MERMAID[1], 0.18, q.z)
            s = smoothstep(-half, half, p.x)
            behind = smoothstep(ROBE[0], ROBE[1], q.y - G.leg_at(min(max(q.z, 0.12), 0.88)).y)
            u = 1.0 - MERMAID[5] * smoothstep(MERMAID[1], 0.18, q.z)
            u += (1.0 - u) * behind
            for name, w in (("L", s), ("R", 1.0 - s)):
                pairs += [(f"thigh.{name}", b * w * (1 - u)), (f"shin.{name}", b * w * u)]
        return _blend(pairs)
    if rule == "furcoat":
        # a long coat slipped down off the shoulders and held at the elbows (the Vampiric women's robe, Q308), hanging well
        # off the legs round the back: the trunk's (the hips') over the lower back, the thighs' growing toward the hem,
        # each point shared between them by how far it lies to one side, and none the shins' (a robe's shins carry the
        # cloth behind the calves: this far off, a bent knee creased the coat across and a step back kicked its hem up);
        # by the elbows the arm's own (its share walked smoothly), giving way within a few centimetres
        t = FURCOAT * smoothstep(0.92, 0.36, q.z)
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 0.96))), side)
        sx = max(-1.0, min(1.0, p.x / 0.120))
        base = _blend([(b, v * (1 - t)) for b, v in above.items()] + [("thigh.L", t * (0.5 + 0.5 * sx)), ("thigh.R", t * (0.5 - 0.5 * sx))])
        path, _ = G._arm_path()
        d = min((c - q).length for c in path)
        w = smoothstep(0.105, 0.040, d) * smoothstep(0.80, 0.98, q.z)
        near = arm_rule(q, side, smooth_share(q)) if w > 0.0 else {}
        return _blend([(b, v * (1 - w)) for b, v in base.items()] + [(b, v * w) for b, v in near.items()])
    if rule == "side-skirt":
        # a skirt's half beside one thigh (a hauberk's, split front and back): the hips' at the top, more and more its
        # thigh's toward the hem
        t = smoothstep(0.92, 0.66, q.z)
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 0.92))), side)
        return _blend([(bone, w * (1 - t)) for bone, w in above.items()] + [("hips", t * 0.35), (f"thigh.{side}", t * 0.65)])
    if rule == "train":
        # a cape falling to the ground behind, its foot running back over it (the Hellmade throne knight's, Q296): the
        # cape's at the top (the chest's at the shoulders, the hips' below); toward the hem more and more both legs',
        # the shins' below the knee, so its foot stays by the feet as the hips sink in a crouch (on the hips' alone it
        # went up to 16 cm into the ground); shared between the legs widely across, so it follows them as one cloth
        # (a robe's narrow middle tore it into two halves and stretched the middle into a box in a wide stance)
        t = smoothstep(1.12, 0.80, q.z)
        above = trunk_rule(Vector((q.x, q.y, max(q.z, 1.12))), side)
        legs = TRAIN[0] * smoothstep(0.80, 0.10, q.z)
        u = TRAIN[1] * smoothstep(0.55, 0.05, q.z)
        sx = max(-1.0, min(1.0, p.x / TRAIN[2]))
        pairs = [(bone, w * (1 - t)) for bone, w in above.items()] + [("hips", t * (1 - legs))]
        for name, w in (("L", 0.5 + 0.5 * sx), ("R", 0.5 - 0.5 * sx)):
            pairs += [(f"thigh.{name}", t * legs * w * (1 - u)), (f"shin.{name}", t * legs * w * u)]
        return _blend(pairs)
    if rule.startswith("bone:"):
        return {rule[5:].replace("{s}", side): 1.0}
    if rule.startswith("mix:"):
        return _blend([(pair.split("=")[0].replace("{s}", side), float(pair.split("=")[1])) for pair in rule[4:].split(",")])
    raise KeyError(rule)


def seated(obj, seats):
    """Per vertex the seat its connected piece grows from (the seat nearest any of its points): a leaf or a blossom laid
    on cloth keeps its shape and rides on the cloth there, instead of stretching with it."""
    from mathutils.kdtree import KDTree
    tree = KDTree(len(seats))
    for i, p in enumerate(seats):
        tree.insert(p, i)
    tree.balance()
    parent = list(range(len(obj.data.vertices)))

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for e in obj.data.edges:
        a, b = root(e.vertices[0]), root(e.vertices[1])
        if a != b:
            parent[a] = b
    best = {}
    for v in obj.data.vertices:
        p, _, d = tree.find(obj.matrix_world @ v.co)
        k = root(v.index)
        if k not in best or d < best[k][0]:
            best[k] = (d, p)
    return [best[root(i)][1] for i in range(len(parent))]


def bind(obj, rig, rule, seats=None):
    """Vertex groups by the rule, the armature modifier, parented to the rig; with `seats` each connected piece by the
    rule at its seat."""
    groups = {}
    at = seated(obj, seats) if seats else None
    for v in obj.data.vertices:
        for bone, w in weights_for(rule, at[v.index] if at else obj.matrix_world @ v.co).items():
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


