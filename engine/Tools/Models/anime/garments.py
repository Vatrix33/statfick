# The springs' test garments on the fit woman (GM3 step 5; Docs/Game/Arms.md, "How it works", step 5): a pleated skirt
# from the waist to above the knee and a cape from the shoulders to under the knee, each one cloth surface (the anime
# family's materials are double-sided, GM3-P49) on spring chains of its own (GM3-P8: a hanging piece brings its chain,
# its roots under a body bone by name). Not the game's clothes (the armour batches make those, Arms.md's steps 17-19):
# the pieces the springs' look, presets and tests are tried on.
#
# Each hangs from the body as cloth would, measured on the fit body's own pieces (body_pieces, modelled heights): the
# skirt in every direction round the waist at least `SKIRT_MARGIN` outside the widest of the body above (the hips, the
# shorts), the cape behind the back as far out as the shoulder blades and the seat (`CAPE_MARGIN`); then the folds,
# outward only.
#   - Skirt: 16 pleats and two chains down each (`skirt.1` at the front, then round over the left), their roots under
#     `hips` on the hips' widest line (about the hip joints' height), four links each to the hem; above them a yoke from
#     the waist that follows the body's skin under it, the thighs' share with it, as the body's shorts do (GM3-P63: a
#     lifted thigh carries the cloth at the roots forward instead of passing through it). The 13 chains across the front
#     on a softer preset of their own (`SKIRT_FRONT`, Q40).
#   - Cape: laid over the shoulders and the back of the neck (the bare shoulders' lines, fitbody.BARE_*), 9 folds;
#     9 chains across it (`cape.1` at the right edge to `cape.9` at the left), their roots under `chest` at the shoulders,
#     seven links each to the hem.
# Above a chain's root the cloth follows the body's skin there (skeleton.trunk_weights), blending into the chain over a
# third of its first link; between two chains it follows both by the share of the way across (springs.along_weights).
# Every chain's joints are hinged (the user's Q31, 2026-12-07; figure.write_springs): a chain swings straight out from
# the body and back, never round it. Neighbouring chains are tied (the user's Q44, 2026-12-11; `TIES`): the engine keeps
# each link within its rest distance and a slack of the next chain's at the same place down (GM3-P66), so a knee lifts
# the cloth between two chains instead of parting it.
import math

from mathutils import Vector
from mathutils.bvhtree import BVHTree

import body
import fitbody
import skeleton
import springs
from kit2 import MB, smoothstep

# The cloth's clearance at rest (metres): where it hangs, enough that no chain's joint (its preset's hit radius counted:
# the skirt's 0.04, the user's Q40, the cape's 0.03, Q41) lies more than 10 mm into the body's colliders, which reach
# the skin (springs.SURFACE), so nothing is pushed more than 10 mm at rest (Q41, 2026-12-11: the cape's joint over the
# seat lies 9.5 mm in); where it rests on the shoulders, close. The skirt 4.5 cm out (Q40): the soft front chains and
# the larger hit radius cover the lifted thigh, and the hip no longer shows through it as the leg swings (at 3 cm it
# did by 4.9 mm in the advance; at 6 cm the yoke stood out from the waist as a shelf).
SKIRT_MARGIN, CAPE_MARGIN, RESTING = 0.045, 0.030, 0.0072

SKIRT_TOP, SKIRT_HEM = 0.975, 0.600               # modelled heights: over the shorts' band, mid-thigh
SKIRT_FOLDS, SKIRT_ROWS = 16, 30
SKIRT_LEAVES = 0.870                               # the hips' widest (modelled; body.TORSO), where the chains start
SKIRT_HEM_RADII = (0.300, 0.270, 0.280)           # the hem's flare: half width, to the front, to the back
SKIRT_PLEAT = 0.07                                # how far a pleat stands out at the hem (share of the radius)
SKIRT_CHAINS, SKIRT_LINKS = 32, 4                 # two chains down each pleat, so a leg can't pass between two
# The chains across the front, 67.5 degrees each way from the middle (`skirt.27` to `skirt.32`, `skirt.1` to `skirt.7`):
# on a softer, heavier preset of their own (figure.FRONT_PRESET; the user's Q40, 2026-12-11), so a panel a lifted thigh
# carries drapes over the knee instead of standing up off it as a board.
SKIRT_FRONT = tuple(range(27, 33)) + tuple(range(1, 8))
SKIRT_TRIM = 2                                    # rows of the hem in `cloth.trim`

CAPE_HEM = 0.420                                  # under the knee (modelled)
CAPE_COLUMNS, CAPE_ROWS = 73, 40
CAPE_SPREAD = 95.0                                # the top edge from the back round to ±this (degrees)
CAPE_LINE = 0.65                                  # where along the shoulders' lines it lies (0 the collar): their tops
CAPE_HEM_WIDTH, CAPE_HEM_BACK, CAPE_HEM_WRAP = 0.270, 0.190, 0.120
CAPE_FOLDS, CAPE_FOLD = 9, 0.022
CAPE_CHAINS = tuple(round(-0.8 + 0.2 * n, 2) for n in range(9))   # across it, a fold apart
CAPE_LINKS, CAPE_ROOT = 7, 0.04
CAPE_TRIM = 2


def obstacle(pieces, leave_out=()):
    """The body's pieces (modelled space) as one tree for rays, those named in `leave_out` (or starting so) left out."""
    points, faces = [], []
    for name, mb in pieces:
        if any(name.startswith(left) for left in leave_out):
            continue
        base = len(points)
        points += [Vector(v) for v in mb.v]
        faces += [tuple(i + base for i in face) for face in mb.f]
    return BVHTree.FromPolygons(points, faces)


def reach(tree, origin, way, far=1.0):
    """How far from `origin` along `way` the body's outermost surface is (a ray from `far` out back toward it), or 0."""
    hit = tree.ray_cast(origin + way * far, -way, far)
    return far - hit[3] if hit[0] is not None else 0.0


def soft_wave(u):
    c = math.cos(u)
    return math.copysign(abs(c) ** 0.6, c)


def skirt_shape(pieces):
    """The skirt's points as rows top to hem of SKIRT_FOLDS * 12 round (the front first, then round over the left), and
    its smooth surface's (without the pleats): (rows, smooth rows). It hangs over the trunk and the legs (the hanging
    arms' hands are beside it, not under it)."""
    tree = obstacle(pieces, ("arm", "head", "ear", "neck"))
    count = SKIRT_FOLDS * 12
    top = body.torso_ring(SKIRT_TOP, 0.0075, count)
    a, df, db, cy = body.TORSO(SKIRT_TOP)
    rows, smooth = [], []
    envelope = [0.0] * count
    for i in range(SKIRT_ROWS):
        v = i / (SKIRT_ROWS - 1)
        z = SKIRT_TOP + (SKIRT_HEM - SKIRT_TOP) * v
        row, base = [], []
        for k in range(count):
            theta = 2 * math.pi * k / count
            way = Vector((math.sin(theta), -math.cos(theta), 0))
            centre = Vector((0, cy, z))
            first = (top[k] - Vector((0, cy, SKIRT_TOP))).length
            hx, hf, hb = SKIRT_HEM_RADII
            hem = 1 / math.sqrt((way.x / hx) ** 2 + (way.y / (hf if way.y < 0 else hb)) ** 2)
            line = first + (hem - first) * v ** 0.85
            envelope[k] = max(envelope[k], reach(tree, centre, way) + SKIRT_MARGIN)
            r = max(line, envelope[k]) if i > 0 else first
            pleat = SKIRT_PLEAT * smoothstep(0.0, 1.0, v) * (1 + soft_wave(SKIRT_FOLDS * theta + 0.4)) / 2
            base.append(centre + way * r)
            row.append(centre + way * r * (1 + pleat))
        rows.append(row)
        smooth.append(base)
    return rows, smooth


def skirt_mesh(pieces):
    """The skirt (its mesh, its chains' points {name: [points]} and each point's weights, and the chains' parent bone)."""
    rows, smooth = skirt_shape(pieces)
    count = len(rows[0])
    mb = MB("skirt")
    rings = [mb.add(row) for row in rows]
    for i, (r0, r1) in enumerate(zip(rings, rings[1:])):
        mb.bridge(r1, r0, mat=1 if i >= len(rings) - 1 - SKIRT_TRIM else 0)
    # the chains: from where the cloth leaves the hips (their widest) to the hem
    v_root = (SKIRT_TOP - SKIRT_LEAVES) / (SKIRT_TOP - SKIRT_HEM)
    marks = [v_root + (1 - v_root) * n / SKIRT_LINKS for n in range(SKIRT_LINKS + 1)]
    chains, names = {}, []
    for c in range(SKIRT_CHAINS):
        k = c * count // SKIRT_CHAINS
        name = f"skirt.{c + 1}"
        chains[name] = [point_at(smooth, k, m) for m in marks]
        names.append(name)
    mb.w = []
    for i, row in enumerate(rows):
        v = i / (SKIRT_ROWS - 1)
        for k, p in enumerate(row):
            share = k * SKIRT_CHAINS / count
            c = int(share) % SKIRT_CHAINS
            f = share - int(share)
            # The yoke follows the body's skin under it, the thighs' share with it (GM3-P63).
            skin = skeleton.trunk_weights(p)
            pairs = []
            for chain, weight in ((names[c], 1 - f), (names[(c + 1) % SKIRT_CHAINS], f)):
                bones = [f"{chain}.{n}" for n in range(SKIRT_LINKS)]
                pairs += [(bone, w * weight) for bone, w in springs.along_weights(v, marks, bones, skin).items()]
            mb.w.append(skeleton.blend(pairs))
    return mb, chains, "hips"


def point_at(rows, k, v):
    """A point of the smooth surface at column `k`, `v` of the way down (between its rows)."""
    f = v * (len(rows) - 1)
    i = min(int(f), len(rows) - 2)
    return rows[i][k].lerp(rows[i + 1][k], f - i)


def skin_above(p, lowest):
    """What the cape follows above its chains: the trunk's skin there (skeleton.trunk_weights), taken no lower than
    `lowest` (modelled), its shoulders' (so none of it follows an arm)."""
    return skeleton.trunk_weights(Vector((p.x, p.y, max(p.z, lowest))))


def cape_top(u):
    """The cape's top edge at `u` (-1 the right end, 1 the left): on the shoulders' lines (body.cape), from the back of
    the neck round to CAPE_SPREAD each side."""
    point, normal = body.cape(CAPE_LINE, 180 - CAPE_SPREAD * u, RESTING)
    return point


def cape_shape(pieces):
    """The cape's points as rows top to hem of CAPE_COLUMNS from its right edge to its left, and its smooth surface's."""
    tree = obstacle(pieces, ("head", "ear"))
    behind = Vector((0, 1, 0))
    rows, smooth = [], []
    envelope = [-1.0] * CAPE_COLUMNS
    for i in range(CAPE_ROWS):
        v = i / (CAPE_ROWS - 1)
        row, base = [], []
        for j in range(CAPE_COLUMNS):
            u = -1 + 2 * j / (CAPE_COLUMNS - 1)
            top = cape_top(u)
            hem = Vector((u * CAPE_HEM_WIDTH, CAPE_HEM_BACK - CAPE_HEM_WRAP * u * u, CAPE_HEM))
            x = top.x + (hem.x - top.x) * v
            z = top.z + (hem.z - top.z) * v
            y = top.y + (hem.y - top.y) * smoothstep(0.0, 1.0, v)
            # it hangs over what stands out most above it: the shoulder blades, then the seat
            out = reach(tree, Vector((x, 0.0, z)), behind) + CAPE_MARGIN if i > 0 else top.y
            envelope[j] = max(envelope[j], out)
            y = max(y, envelope[j]) if i > 0 else top.y
            base.append(Vector((x, y, z)))
        smooth.append(base)
    smooth = smoothed_down(smooth, 3)
    for i, base in enumerate(smooth):
        v = i / (CAPE_ROWS - 1)
        row = []
        for j, p in enumerate(base):
            u = -1 + 2 * j / (CAPE_COLUMNS - 1)
            fold = CAPE_FOLD * smoothstep(0.1, 1.0, v) * (1 + math.cos(CAPE_FOLDS * math.pi * u)) / 2
            row.append(p + Vector((0, fold, 0)))
        rows.append(row)
    return rows, smooth


def smoothed_down(rows, rounds):
    """Each column's depth (y) evened along it, never in: a hanging cloth bends smoothly over what it lies on."""
    for _ in range(rounds):
        out = [list(rows[0])]
        for i in range(1, len(rows) - 1):
            out.append([Vector((p.x, max(p.y, (rows[i - 1][j].y + p.y * 2 + rows[i + 1][j].y) / 4), p.z)) for j, p in enumerate(rows[i])])
        out.append(list(rows[-1]))
        rows = out
    return rows


def cape_mesh(pieces):
    """The cape (its mesh, its chains' points and each point's weights)."""
    rows, smooth = cape_shape(pieces)
    mb = MB("cape")
    grid = [mb.add(row) for row in rows]
    for i, (r0, r1) in enumerate(zip(grid, grid[1:])):
        mb.bridge(r1, r0, mat=1 if i >= len(grid) - 1 - CAPE_TRIM else 0, closed=False)
    marks = [CAPE_ROOT + (1 - CAPE_ROOT) * n / CAPE_LINKS for n in range(CAPE_LINKS + 1)]
    chains, names = {}, []
    for c, u in enumerate(CAPE_CHAINS):
        j = round((u + 1) / 2 * (CAPE_COLUMNS - 1))
        name = f"cape.{c + 1}"
        chains[name] = [point_at(smooth, j, m) for m in marks]
        names.append(name)
    mb.w = []
    for i, row in enumerate(rows):
        v = i / (CAPE_ROWS - 1)
        for j, p in enumerate(row):
            u = -1 + 2 * j / (CAPE_COLUMNS - 1)
            skin = skin_above(p, 1.10)
            c = max(0, min(len(CAPE_CHAINS) - 2, sum(1 for x in CAPE_CHAINS if x <= u) - 1))
            f = min(max((u - CAPE_CHAINS[c]) / (CAPE_CHAINS[c + 1] - CAPE_CHAINS[c]), 0.0), 1.0)
            pairs = []
            for chain, weight in ((names[c], 1 - f), (names[c + 1], f)):
                bones = [f"{chain}.{n}" for n in range(CAPE_LINKS)]
                pairs += [(bone, w * weight) for bone, w in springs.along_weights(v, marks, bones, skin).items()]
            mb.w.append(skeleton.blend(pairs))
    return mb, chains, "chest"


GARMENTS = {"skirt": skirt_mesh, "cape": cape_mesh}


def round_ties(names):
    """Each chain tied to the next round the garment, the last to the first ({name: [neighbour]}: each pair once)."""
    return {name: [names[(n + 1) % len(names)]] for n, name in enumerate(names)}


def across_ties(names):
    """Each chain tied to the next across the garment, the last to none ({name: [neighbour]})."""
    return {name: names[n + 1:n + 2] for n, name in enumerate(names)}


# Each garment's neighbours (Q44): the skirt's 32 chains round the waist, the cape's 9 across it from edge to edge.
TIES = {"skirt": round_ties, "cape": across_ties}
