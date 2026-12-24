# The anime family's models (GM3 step 2; Docs/Game/Arms.md, "The fit bodies in the repo"): the six fit bodies as
# mannequins and the fit woman's long hair as a part of its own, built from the approved fit bodies' pieces (fitbody.py,
# body.py, head.py, man_head.py; skeleton.py's rig and weights) and exported as the humanoid family's are
# (make_models.export, the triangles in their canonical order). A figure is named as the game's bodies are,
# human-<female|male>-<slender|average|strong> (the fit bodies have human proportions, GP-11a); its pieces are the fit
# body's as the manager built them (fit.py's build), in the same order, each with its weights.
#
# A mannequin (Q8: a tailor's dummy of the hero's sex and build, the fit body in one neutral tone, no face or hair): the
# head without its face picture, the ears, neck, trunk, arms with their hands, legs, the close top and shorts and the soft
# shoes, all in one material, the palette slot `mannequin` (its tone the look's; the material's own colour, TONES, shows
# where a look has none), joined into one object (one primitive, GM2-P19), on the game's skeleton with the bust's two
# bones on a woman (GM3-P8).
# The long hair (GM3-P22): the ground coat over the scalp and the locks, in the slot `hair`, on the woman's skeleton with
# the 26 bones of its chains (five down the back of four links, one of three at each side of the face; GM3-P8: the hair
# part brings them, their roots on `head`).
import json
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "BlenderReference")))

import body          # noqa: E402
import detail        # noqa: E402
import fitbody       # noqa: E402
import garments      # noqa: E402
import head as woman_head  # noqa: E402
import kit2          # noqa: E402
import man_head      # noqa: E402
import skeleton      # noqa: E402
import springs       # noqa: E402  (Tools/Models/humanoid, on the path through skeleton.py)
from make_models import export  # noqa: E402

SEXES = {"female": "woman", "male": "man"}
BUILDS = ("slender", "average", "strong")
HEADS = {"woman": woman_head, "man": man_head}

with open(os.path.join(HERE, "tones.json")) as _file:
    TONES = json.load(_file)["tones"]

# The springs (GM3 step 5; springs.py, the form GM3 step 1 settled): a mannequin's colliders (springs.BODY_COLLIDERS,
# fitted to its pieces) and on a woman the bust's two chains, a cone each (its angle the preset's); the long hair's seven
# chains and the test garments' (garments.py), each meeting the body's groups it can reach and the ground (Q16: the arms
# among them, so a lock no longer passes through a raised forearm; the long hair reaches the seat, so the hips and the
# thighs too: without them its tips hung 15-43 mm into the hips in the idle stance). The presets are records,
# data/springs/<name>.
BUST_PRESET = "bust"
HAIR_PRESET = "hair-long"
HAIR_GROUPS = ("head", "neck", "shoulders", "chest", "waist", "hips", "upper-arms", "forearms", "thighs", springs.GROUND)
GARMENT_SPRINGS = {"skirt": ("skirt-pleated", ("hips", "thighs", "shins", springs.GROUND)),
                   "cape": ("cape", ("chest", "waist", "hips", "upper-arms", "forearms", "thighs", "shins", springs.GROUND))}
# The skirt's chains across the front (garments.SKIRT_FRONT) on a preset of their own, softer and heavier (the user's Q40,
# 2026-12-11): the rest keep the garment's.
FRONT_PRESET = "skirt-front"
CHAIN_PRESETS = {f"skirt.{n}": FRONT_PRESET for n in garments.SKIRT_FRONT}
GARMENT_SLOTS = ("cloth", "cloth.trim")


def figure_of(name):
    """A figure's name (human-female-average) as the fit body's sex and build (woman, average)."""
    parts = name.split("-")
    if len(parts) != 3 or parts[0] != "human" or parts[1] not in SEXES or parts[2] not in BUILDS:
        raise ValueError(f"no fit body {name} (human-<female|male>-<slender|average|strong>)")
    return SEXES[parts[1]], parts[2]


def slot_material(slot):
    """The material of a palette slot (its name; the engine colours it from the look's palette), its own colour the
    family's tone for the slot (TONES' lit tone, linear), unhatched (GM3-P16: no hatching on new-style models) and
    double-sided (GM3-P49: as the approved renders drew them; unlike make_models.material's one-sided convention, on
    purpose, since a lock or a hem swung by its chain shows its inside)."""
    material = bpy.data.materials.get(slot)
    if material is None:
        material = bpy.data.materials.new(slot)
        material.use_nodes = True
        principled = next(n for n in material.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
        principled.inputs["Base Color"].default_value = (*kit2.hexc(TONES[slot]["lit"]), 1)
        principled.inputs["Roughness"].default_value = 1.0
        principled.inputs["Metallic"].default_value = 0.0
        material["hatch"] = 0
        material.use_backface_culling = False
    return material


def soften_face(obj, head):
    """The face is lit as a rounder, noseless form (as drawn faces are): its normals lean toward a ball's."""
    mesh = obj.data
    centre = Vector((0, 0.0, 1.497))
    lift = kit2.HEAD_LIFT
    normals = []
    for vertex in mesh.vertices:
        p = Vector((vertex.co.x, vertex.co.y, vertex.co.z - lift))
        ball = Vector((p.x, p.y - centre.y, (p.z - centre.z) * 0.9)).normalized()
        life = (p - head.PIVOT) / head.K + head.PIVOT
        share = 0.40 + 0.60 * min(1.0, head.nose(life.x, life.z - head.CH) / 0.0020) if p.y < 0 else 0.40
        normals.append((vertex.normal.lerp(ball, share)).normalized())
    mesh.normals_split_custom_set_from_vertices(normals)
    mesh.update()


def body_pieces(sex):
    """The fit body's pieces in fit.py's order, each a mesh being made with its weights: [(name, MB)]."""
    head = HEADS[sex]
    one = lambda bone, mb: [{bone: 1.0} for _ in mb.v]                        # noqa: E731
    by_point = lambda rule, mb: [rule(Vector(v)) for v in mb.v]                # noqa: E731
    pieces = []
    face = head.head_mesh()
    face.w = one("head", face)
    pieces.append(("head", face))
    neck = fitbody.neck_mesh()
    neck.w = by_point(skeleton.neck_weights, neck)
    pieces.append(("neck", neck))
    ear = head.ear_mesh()
    ear.w = one("head", ear)
    pieces += [("ear.L", ear), ("ear.R", ear.mirrored("ear-right"))]
    torso = fitbody.trunk_mesh()
    torso.w = by_point(skeleton.trunk_weights, torso)
    pieces.append(("torso", torso))
    body.HAND_SOCKET = skeleton.hand_socket()          # the hands closed round the grip (Q17, Q20; GM3 step 5)
    arm = body.arm_mesh()
    arm.w = skeleton.arm_weights(arm)
    pieces += [("arm.L", arm), ("arm.R", arm.mirrored("arm-right"))]
    hem = fitbody.HEM[sex]
    for name, mb in (("leg", fitbody.leg_mesh(hem)), ("shoe", fitbody.foot_mesh())):
        mb.w = [skeleton.leg_weights(Vector(v)) for v in mb.v]
        pieces += [(name + ".L", mb), (name + ".R", mb.mirrored(name + "-right"))]
    top = fitbody.top_mesh()
    top.w = by_point(skeleton.trunk_weights, top)
    pieces.append(("top", top))
    pieces.append(("shorts", fitbody.shorts_mesh(hem, skeleton.trunk_weights, skeleton.leg_weights)))
    return pieces


def hair_pieces():
    """The long hair's pieces (the woman's: fit.py's order) with their weights, and its chains: ([(name, MB)], chains)."""
    cap = woman_head.cap_mesh()
    cap.w = [{"head": 1.0} for _ in cap.v]
    fitbody.drape_on_shoulders()
    hair, locks = woman_head.hair_mesh(body.cape, fitbody.clear)
    chains, member = skeleton.hair_chains(locks)
    hair.w = skeleton.hair_weights(hair, locks, member)
    return [("hair-cap", cap), ("hair", hair)], chains


def build(name, level, hair=False, garment=None):
    """The figure `name` at the detail `level` in the scene: its skeleton and either its body's pieces (a mannequin), its
    long hair's (`hair`) or a test garment's (`garment`: garments.GARMENTS), each bound to it in its slot's material.
    Returns (the armature, the pieces' objects)."""
    detail.use(level)
    sex, build_name = figure_of(name)
    fitbody.configure(sex, build_name)
    head = HEADS[sex]
    worn = None
    if hair or garment:
        if sex != "woman":
            raise ValueError(f"{name}: the long hair and the test garments are the fit woman's")
    if hair:
        pieces, chains = hair_pieces()
        slots = ["hair"]
    elif garment:
        fitbody.drape_on_shoulders()
        made_by = garments.GARMENTS[garment]
        mb, worn, parent = made_by(body_pieces(sex))
        pieces, chains, slots = [(garment, mb)], {}, list(GARMENT_SLOTS)
    else:
        pieces, chains = body_pieces(sex), {}
        slots = ["mannequin"]
    rig = skeleton.build_rig(name, head, chains)
    if worn:
        garment_chains(rig, worn, parent)
    materials = [slot_material(slot) for slot in slots]
    made = []
    for piece, mb in pieces:
        if len(materials) == 1:
            mb.m = [0] * len(mb.f)             # one material: the ear's hollow and the foot's sole are the same tone
        obj = mb.build(materials)
        if piece == "head":
            soften_face(obj, head)
        made.append(obj)
    skeleton.bind(rig, made)
    write_springs(rig, made, chains, garment and (worn, GARMENT_SPRINGS[garment], garments.TIES[garment]))
    return rig, made


def garment_chains(rig, chains, parent):
    """A test garment's chains on the rig ({name: modelled points}: `<name>.0` … under the bone `parent`, then
    `<name>.end`)."""
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bones = rig.data.edit_bones
    for name, points in chains.items():
        lifted = [skeleton.lift(p) for p in points]
        out = (lifted[0] - lifted[-1]).cross(Vector((0, 0, 1))).cross(lifted[-1] - lifted[0])
        under = bones[parent]
        springs.chain_bones(bones, name, lifted, under, up=out if out.length > 1e-6 else Vector((0, 1, 0)))
    bpy.ops.object.mode_set(mode="OBJECT")


def write_springs(rig, made, hair_chains, garment=None):
    """The figure's spring extras, by springs.write: the long hair's chains (`hair_chains`, their roots `<name>.1`), a
    test garment's (`garment`: its chains, (preset, groups) and its ties, garments.TIES), or a mannequin's colliders and
    its bust's chains."""
    if hair_chains:
        springs.write(rig, made, [(f"{name}.1", HAIR_PRESET, HAIR_GROUPS, None) for name in hair_chains])
        return
    if garment:
        chains, (preset, groups), tied = garment
        ties = tied(list(chains))
        # Every joint hinged (the user's Q31, 2026-12-07): it swings only out from the body and back (about its own X,
        # along the garment's edge: chain_bones turns its Z out), so a leg or the seat pushes a chain out, not round to
        # one side, and the cloth between two chains stays out of the body.
        hinges = {name: {f"{name}.{n}": ("hinge", (0, 0, 0, 1)) for n in range(len(points) - 1)} for name, points in chains.items()}
        springs.write(rig, made, [(f"{name}.0", CHAIN_PRESETS.get(name, preset), groups, hinges[name], [f"{n}.0" for n in ties[name]])
                                  for name in chains])
        return
    bust = [(f"bust.{side}", BUST_PRESET, (), {f"bust.{side}": ("cone", (0, 0, 0, 1))}) for side in ("L", "R")
            if f"bust.{side}" in rig.data.bones]
    springs.write(rig, made, bust, springs.BODY_COLLIDERS)


def join(objects, name):
    """The pieces joined into the first, renamed `name` (their vertex groups merge by name; one material)."""
    bpy.context.view_layer.update()
    for obj in bpy.context.view_layer.objects:
        obj.select_set(False)
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    objects[0].name = name
    objects[0].data.name = name
    return objects[0]


# The body's pieces a mannequin keeps as nodes of their own (GM3 step 18, batch 2c; the manager's answer): clothing worn in
# their place hides them (forge.garment's hides: Elven's women's coat and garb the shorts, an open neckline the top).
APART = ("top", "shorts")


def mannequin_model(path, name, level):
    """The mannequin of the fit body `name` (manifest.json: "figure:mannequin_model", args [name], its level): the body one
    surface, named `name`, but for its top and shorts, each a node of its own of its piece's name (APART)."""
    rig, made = build(name, level)
    if sorted(obj.name for obj in made if obj.name in APART) != sorted(APART):
        raise ValueError(f"{name}: the body has no {' or '.join(APART)} to keep apart")
    join([obj for obj in made if obj.name not in APART], name)
    export(path, export_skins=True)


def garment_model(path, kind, style, name, level):
    """A test garment (GM3 step 5, garments.py: `kind` "skirt" or "cape", its one `style` "test") fitted to the fit body
    `name` (manifest.json: "figure:garment_model", args [kind, style, name], its level), with the body's skeleton and
    the garment's chains."""
    if kind not in garments.GARMENTS or style != "test":
        raise ValueError(f"no test garment {kind}/{style} in the anime family (garments.py: skirt/test, cape/test)")
    rig, made = build(name, level, garment=kind)
    join(made, f"{name}-{kind}-{style}")
    export(path, export_skins=True)


def hair_model(path, style, name, level):
    """The hair style `style` (the long hair: "long") fitted to the fit body `name` (manifest.json: "figure:hair_model",
    args [style, name], its level), with the body's skeleton and the hair's chains."""
    if style != "long":
        raise ValueError(f"no hair style {style} in the anime family (its one: long)")
    rig, made = build(name, level, hair=True)
    join(made, f"{name}-{style}")
    export(path, export_skins=True)
