# The weapon-parts family (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18): every part model a forged weapon is
# drawn with, made by the manager's approved step 9 builders (this folder: the kit itemkit.py and forge.py, the types
# specs.py, the assembly weapons.py, a module per maker, the arrows, the flail's rig), exported as .glb with role slots
# (slots.py). Run inside Blender 5.2, headless, by Tools/Scripts/make-parts.sh:
#   blender -b --factory-startup -t 8 --python build.py -- <engine folder> <out folder> [path prefix ...]
# writes <out folder>/<path>.glb for each model of the table (those whose path starts with a prefix given).
#
# The table, from the forge's data (Assets/Data/data/forge): for each weapon type (not the casters) and each of its part
# shapes, each maker that can make the shape (a natural material of the shape's role that the maker works, the maker
# taking the role; the type's only maker if it has one: the forge's partOptions), at each rarity step:
#   weapon-parts/<type>/<shape>/<maker>/<rarity>          rarity common, uncommon, rare, epic, legendary
#   weapon-parts/club/staff-shaft/outlaw/<rarity>-<kind>  the club's body by its material's kind, wood or metal (Q56)
#   weapon-parts/<crossbow>/bolt                          the crossbow's plain bolt (Q60), one shape
#   weapon-parts/arrow/<maker>                            a bow's arrow by its limbs' maker (Q59), the same at every rarity
# A part is built as step 9's weapons.py builds it for its type (weapon(): the builder of its role, (type, spec)), by its
# maker's builder, at its rarity's step. The main part (the type's first shape) in the item's frame where weapons.py puts
# it, the others each in its own frame, joined at the main part's `join.<role>` (each other part's place in weapons.py:
# a blade's guard and handle at the hand's lift, a haft's cap at its butt, the rest at the grip); the crossbow's bolt at
# `join.bolt`. A bow's grip carries `rest`, where an arrow aims from the nock (Q83: on the archer's left of the stave,
# over the bow hand, as step 9's hands.py drew it). A bow's string is skinned to `string.bottom`, `nock` and
# `string.top` (GM3-P13): the string and what is tied on it each by where along the string it lies, so a drawn nock
# pulls it in two straight runs; a compound bow's cable stays with the wheels. The flail's head carries its chain's
# spring bones (Q18; flail.py). An arrow lies along +Y from its nock, its head's flat up the bow when on the string
# (on the nock bone: its +Y the arrow's way, its -Z up the bow), ARROW_LENGTH long.
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "BlenderReference")))

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import make_models as MM  # noqa: E402
import arrows  # noqa: E402
import flail  # noqa: E402
import forge as F  # noqa: E402
import rt  # noqa: E402
import rt_xbow  # noqa: E402
import slots as S  # noqa: E402
import specs as T  # noqa: E402
import weapons as W  # noqa: E402
import table  # noqa: E402

# The arrow's length (GM3 step 18, the manager's ruling of 2026-12-13): the keyed man's full draw (his string hand 732–738 mm
# behind the bow's grip, step 22's measure) plus the 85 mm step 9's hands.py gave an arrow past the rest, for every bow.
ARROW_LENGTH = 0.82
# An arrow along the builders' +X from its nock to the item's +Y, its Y to X and its Z (the flat head's up) to -Z.
ARROW_TURN = Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, -1, 0), (0, 0, 0, 1)))
# The sample materials a type's parts are built with (step 9's first rung; a club's body by its kind): only the slots'
# own colours come from them, never a shape (but the club's body, Q56).
SAMPLES = {None: ("iron", "iron", "oakwood"), "wood": ("driftwood", "iron", "driftwood"), "metal": ("scrap-metal", "iron", "driftwood")}
KEYS = ("w.main", "w.guard", "w.third")
_recipes = {}


def recipe(kind, material_kind=None):
    """The type's parts as weapons.weapon lays them out: [((function, material, args, kw), its matrix)], the crossbow's bolt
    left out (a fixed part, bolt())."""
    if (kind, material_kind) not in _recipes:
        calls = []

        def stub(key, maker, function, material, tier, args, **kw):
            calls.append((function, material, args, kw))
            return len(calls) - 1
        made = W._made
        W._made = stub
        try:
            laid = W.weapon(kind, 0, materials=SAMPLES[material_kind])
        finally:
            W._made = made
        _recipes[(kind, material_kind)] = [(calls[p], own) for p, own in laid if isinstance(p, int)]
    return _recipes[(kind, material_kind)]


def string_line(kind):
    """Where a bow's string runs at rest: (its reach from the grip to each end, its X in the builders' frame)."""
    spec = T.BOWS[kind]
    reach, sx = spec["half"], spec["string_x"]
    if spec.get("compound"):
        cx, cz, wheel, _ = rt.compound_wheel(spec)
        reach, sx = cz, cx - wheel
    return reach, sx


def skin_string(obj, kind):
    """The bow's string skinned to its three bones (the stand-in's composite_string as the form): cut where the nock sits
    (so the string has a ring there to pull), each piece weighted by where it lies along the string, u from the nock (0)
    to a tip (1): the string itself vertex by vertex, a short piece (a serving, a bead, a leaf, a charm) whole by its
    middle; a piece off the string's line (a compound bow's cable) held by its tip."""
    reach, sx = string_line(kind)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, 0, 0), plane_no=(0, 1, 0))
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    names = ["string.bottom", "nock", "string.top"]
    armature = MM.armature("Bowstring", [
        ("string.bottom", (0, -reach, sx), (0, -reach, sx + 0.02), None, False),
        ("nock", (0, 0, sx), (0, 0, sx + 0.03), None, False),
        ("string.top", (0, reach, sx), (0, reach, sx + 0.02), None, False),
    ])
    groups = {name: obj.vertex_groups.new(name=name) for name in names}
    for island, centre in flail.islands_of(obj):
        ys = [obj.data.vertices[i].co.y for i in island]
        tip = "string.top" if centre.y > 0 else "string.bottom"
        if ((centre.x ** 2 + (centre.z - sx) ** 2) ** 0.5) > 0.02:
            groups[tip].add(island, 1.0, "REPLACE")
            continue
        whole = max(ys) - min(ys) > 0.1
        for i in island:
            y = obj.data.vertices[i].co.y if whole else centre.y
            u = min(1.0, abs(y) / reach)
            if u < 1:
                groups["nock"].add([i], 1.0 - u, "REPLACE")
            if u > 0:
                groups["string.top" if y > 0 else "string.bottom"].add([i], u, "REPLACE")
    obj.parent = armature
    obj.modifiers.new("Armature", "ARMATURE").object = armature
    return armature


def part(path, kind, index, maker, tier, material_kind=None):
    """A part of a weapon type by its maker at a rarity step (the table's weapon-parts/<type>/<shape>/...)."""
    S.begin(MM)
    laid = recipe(kind, material_kind)
    (function, material, args, kw), own = laid[index]
    made = W._made(KEYS[index], maker, function, material, tier, args, **kw)
    objects = S.objects_of([(made, own if index == 0 else Matrix.Identity(4))])
    rig = None
    if index == 0 and kind == "flail":
        bpy.ops.object.select_all(action="DESELECT")
        for obj in objects:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = objects[0]
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        rig = flail.rig(MM, objects, maker)
    obj = S.joined(objects, function)
    if index == 0:
        roles = table.ROLES[kind]
        for j, (_, place) in enumerate(laid[1:], start=1):
            MM.point(table.join_of(roles[j]), rig or obj, tuple((S.TO_ITEM @ place).translation))
        if kind in T.CROSSBOWS:
            MM.point(table.join_of("bolt"), rig or obj, (0, 0, 0))
    if kind in T.BOWS and index == 1:
        spec = T.BOWS[kind]
        MM.point("rest", obj, tuple(S.TO_ITEM @ Vector((spec["grip_x"], spec["wide"][0] + 0.0045, 0.050))))
    if kind in T.BOWS and index == 2:
        rig = skin_string(obj, kind)
    S.write(MM, path, skinned=rig is not None)


def bolt(path, kind):
    """The crossbow's plain bolt (Q60: kept as it was, no maker's), in the item's frame as it lies in the stock."""
    S.begin(MM)
    made = F.Part("w.bolt", "roundtable", "oakwood", 0)
    rt_xbow.bolt(made, T.CROSSBOWS[kind])
    S.joined(S.objects_of([(made, Matrix.Identity(4))]), "bolt")
    S.write(MM, path)


def arrow(path, maker):
    """A bow's arrow by its limbs' maker (Q59), along +Y from its nock (ARROW_TURN)."""
    S.begin(MM)
    made = arrows.arrow(maker, "w.arrow", ARROW_LENGTH)
    S.joined(S.objects_of([(made, Matrix.Identity(4))], ARROW_TURN), "arrow")
    S.write(MM, path)


def models(engine):
    """The family's models: [(path, build(.glb path))], the table's order."""
    forge = table.Forge(engine)
    out = []
    for kind, index, shape, maker, tier, material_kind in forge.weapon_parts():
        path = table.part_path(kind, shape, maker, tier, material_kind)
        out.append((path, lambda p, a=(kind, index, maker, tier, material_kind): part(p, *a)))
    for kind in sorted(T.CROSSBOWS):
        out.append((f"weapon-parts/{kind}/bolt", lambda p, k=kind: bolt(p, k)))
    for maker in sorted(arrows.ARROWS):
        out.append((f"weapon-parts/arrow/{maker}", lambda p, m=maker: arrow(p, m)))
    return out


if __name__ == "__main__":
    table.run(models)
