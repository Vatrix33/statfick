# A model of the anime family drawn in the look study's toon look, as the manager's sheets of the fit bodies were drawn
# (claude-work/gm2/anime-fit/fit.py; Docs/Game/Style.md): EEVEE with a cel material per palette slot (the slot's lit and
# shadow tones from tones.json; the hair's ring of light as the study draws it), Freestyle's ink (a 2.3 px outline, 1.25
# px inner lines, the study's warm ink), the study's camera (a 110 mm lens at 2 m of figure shown) and sun. For pictures
# to compare with the approved sheets (GM3 step 2); the game draws the models in its own look. The model is the .glb as
# exported, so the picture shows what the engine is given. Run by Tools/Scripts/make-anime.sh render:
#   blender -b --factory-startup -t 8 --python study.py -- --out <folder> --name <stem> --model <glb> [--hair <glb>]
#       [--views front,three-quarter,side,back] [--scale 1.0] [--ink <factor>] [--clip <name>@<seconds>]
#       [--sway <degrees>] [--gear <item>@<socket>[+...]] [--focus <bone> [--shown <metres>]]
# --scale sizes the picture (1: 1160 x 2000 a view of 2 m) and the ink with it; --ink sizes the ink alone (a small picture,
# at a battle's size, keeps lines a pixel wide).
# --clip lays a clip of the game's library (Assets/Models/humanoid/clips.glb) on the figure at that time, its locations
# scaled by the leg's measure as the engine scales them (GM2-P22; no contacts kept), and stands it on its soles; --sway
# turns the hair's chains back link by link and the bust's bones up (only to show that they carry their vertices);
# --gear puts the humanoid family's items (Assets/Models/humanoid/gear/<item>.glb) on sockets. --focus frames each view on a
# bone's posed head, square, --shown metres high (0.4 by default): a hand from the front and the side, as GM3 step 5
# looked at the closed hands (Q17, Q20).
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ENGINE = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
sys.dont_write_bytecode = True
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(ENGINE, "Tools", "BlenderReference"))
import clip_measure   # noqa: E402
import figure         # noqa: E402
import head           # noqa: E402
import kit2           # noqa: E402
import make_models    # noqa: E402

INK = "#43282a"
SHOWN = 2.00
TARGET = (0, 0, 0.92)
VIEWS = {   # yaw, target, metres shown (the picture's height), width, height
    "front": (0, TARGET, SHOWN, 1160, 2000),
    "three-quarter": (-35, TARGET, SHOWN, 1160, 2000),
    "side": (-90, TARGET, SHOWN, 1160, 2000),
    "back": (180, TARGET, SHOWN, 1160, 2000),
    "pose": (-35, TARGET, SHOWN, 1500, 2000),
    "pose-front": (0, TARGET, SHOWN, 1500, 2000),
    "pose-side": (-90, TARGET, SHOWN, 1500, 2000),
    "pose-other": (40, TARGET, SHOWN, 1500, 2000),
}
# The cel band of each slot's material (the study's: skin 0.16, the hair 0.22).
BANDS = {"mannequin": 0.16, "hair": 0.22}
GEAR_TONES = {"blade": ("#dfe6ee", "#8f9db3"), "steel": ("#dfe6ee", "#8f9db3"), "metal": ("#dfe6ee", "#8f9db3"),
              "wood": ("#8f5b3d", "#5c3530"), "leather": ("#8f5b3d", "#5c3530"), "grip": ("#5a3528", "#3a2020"),
              "trim": ("#f0c75e", "#b98237"), "gold": ("#f0c75e", "#b98237"), "brass": ("#f0c75e", "#b98237")}


def arguments(argv):
    options = {"views": "front,three-quarter,side,back", "scale": "1.0", "ink": None, "gear": "", "hair": None, "clip": None,
               "sway": None, "focus": None, "shown": "0.4"}
    while argv:
        key = argv.pop(0)
        if not key.startswith("--") or not argv:
            raise SystemExit(f"study.py: {key} needs a value")
        options[key[2:]] = argv.pop(0)
    for needed in ("out", "name", "model"):
        if needed not in options:
            raise SystemExit(f"study.py needs --{needed}")
    return options


def slot_toon(slot):
    """The study's cel material for a palette slot of the family (tones.json)."""
    tones = figure.TONES[slot]
    if slot == "hair":
        ring = (1.392 + 0.150 * head.K + kit2.HEAD_LIFT, 0.012, 0.015, 13, -0.009, 21)
        return kit2.toon("toon-hair", tones["lit"], tones["shadow"], band=BANDS["hair"], shine=("#fffbe6", 0.55, 0.30, ring))
    return kit2.toon("toon-" + slot, tones["lit"], tones["shadow"], band=BANDS.get(slot, 0.30))


def import_glb(path):
    before = set(bpy.data.objects)
    actions_before = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    for obj in new:
        obj.animation_data_clear()
    return [o for o in new if o.visible_get()], [a for a in bpy.data.actions if a not in actions_before]


def to_hex(linear):
    def channel(c):
        c = min(max(c, 0.0), 1.0)
        return round(255 * (c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055))
    return "#%02x%02x%02x" % tuple(channel(c) for c in linear[:3])


def figure_objects(options):
    """The model (and the hair part, bound to the model's skeleton by bone names) with the study's materials. Returns
    the armature and the meshes."""
    objects, _ = import_glb(options["model"])
    rig = next(o for o in objects if o.type == "ARMATURE")
    meshes = [o for o in objects if o.type == "MESH"]
    if options["hair"]:
        hair_objects, _ = import_glb(options["hair"])
        for obj in hair_objects:
            if obj.type == "MESH":
                obj.parent = rig
                obj.matrix_parent_inverse = Matrix.Identity(4)
                for modifier in obj.modifiers:
                    if modifier.type == "ARMATURE":
                        modifier.object = rig
                meshes.append(obj)
        # the hair's own skeleton: its chains joined to the body's by bone names (GM3-P8)
        hair_rig = next(o for o in hair_objects if o.type == "ARMATURE")
        chains = {b.name: (b.head_local.copy(), b.tail_local.copy(), b.matrix_local.copy(), b.parent.name if b.parent else None)
                  for b in hair_rig.data.bones if b.name not in rig.data.bones}
        bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode="EDIT")
        for name, (head_at, tail_at, matrix, parent) in chains.items():
            bone = rig.data.edit_bones.new(name)
            bone.head, bone.tail = head_at, tail_at
            bone.matrix = matrix
            bone.parent = rig.data.edit_bones[parent]
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.data.objects.remove(hair_rig)
    for obj in meshes:
        for slot in obj.material_slots:
            slot.material = slot_toon(slot.material.name)
    return rig, meshes


def lay_clip(rig, clip, seconds):
    """A clip of the game's library on the figure at a time (played by bone names, its locations scaled by the leg's
    measure, GM2-P22). Returns the action."""
    bpy.context.scene.render.fps, bpy.context.scene.render.fps_base = 60, 1
    library, actions = import_glb(os.path.join(ENGINE, "Assets", "Models", "humanoid", "clips.glb"))
    keyed = next(o for o in library if o.type == "ARMATURE")
    action = next((a for a in actions if a.name == clip), None) or next((a for a in actions if a.name.startswith(clip + "_")), None)
    if action is None:
        raise SystemExit(f"no clip {clip} (clips: {', '.join(sorted(a.name for a in actions))})")
    measure = clip_measure.measure_of(action) or ["thigh.L", "shin.L", "foot.L"]
    factor = clip_measure.ratio(clip_measure.armature_chain(keyed, measure), clip_measure.armature_chain(rig, measure))
    clip_measure.scale_locations(action, factor)
    for obj in library:
        bpy.data.objects.remove(obj)
    rig.animation_data_create()
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    frame = action.frame_range[0] + seconds * 60
    whole = math.floor(frame)
    bpy.context.scene.frame_set(whole, subframe=max(0.0, frame - whole))
    bpy.context.view_layer.update()
    print(f"clip {action.name} at {seconds} s (frame {frame:.1f} of {action.frame_range[1]:.0f}), locations times {factor:.4f}")
    return action


def lowest_sole(meshes):
    """The lowest point of the posed shoes (the body's points under its shoe tops at rest)."""
    graph = bpy.context.evaluated_depsgraph_get()
    low = None
    for obj in meshes:
        rest = [v.co.z for v in obj.data.vertices]
        evaluated = obj.evaluated_get(graph)
        mesh = evaluated.to_mesh()
        world = evaluated.matrix_world
        for v, z in zip(mesh.vertices, rest):
            if z < kit2.lifted(0.118):
                height = (world @ v.co).z
                low = height if low is None else min(low, height)
        evaluated.to_mesh_clear()
    return low


def sway(rig, degrees):
    """The hair's chains swung back link by link and the bust's bones a little up, as a simulation might leave them."""
    for bone in rig.pose.bones:
        if bone.name.startswith("hair."):
            link = int(bone.name.rsplit(".", 1)[1])
            bone.rotation_mode = "XYZ"
            bone.rotation_euler = (math.radians(degrees * (0.55 if link == 1 else 0.35)), 0, 0)
        elif bone.name.startswith("bust."):
            bone.rotation_mode = "XYZ"
            bone.rotation_euler = (math.radians(-degrees * 0.25), 0, 0)
    bpy.context.view_layer.update()


def attach(rig, name, socket):
    """One of the humanoid family's items on a socket: its grip at the socket's head, its axes the socket's, in the
    figure's present pose, in the study's tones."""
    objects, _ = import_glb(os.path.join(ENGINE, "Assets", "Models", "humanoid", "gear", name + ".glb"))
    bpy.context.view_layer.update()
    placed = rig.matrix_world @ rig.pose.bones[socket].matrix
    for obj in objects:
        if obj.parent is None:
            obj.matrix_world = placed @ obj.matrix_world
    for obj in objects:
        for slot in getattr(obj, "material_slots", []):
            material = slot.material
            if material is None or material.name.startswith("toon-"):
                continue
            key = next((k for k in GEAR_TONES if k in material.name.lower()), None)
            if key:
                lit, shadow = GEAR_TONES[key]
            else:
                principled = next((n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
                colour = tuple(principled.inputs["Base Color"].default_value[:3]) if principled else (0.5, 0.5, 0.5)
                lit, shadow = to_hex(colour), to_hex(tuple(c * 0.42 for c in colour))
            slot.material = kit2.toon("toon-" + material.name, lit, shadow)


def setup_render(scene, width, height, scale):
    render = scene.render
    render.engine = "BLENDER_EEVEE"
    render.resolution_x = round(width * scale)
    render.resolution_y = round(height * scale)
    render.resolution_percentage = 100
    render.film_transparent = True
    render.filter_size = 1.2
    render.use_compositing = False
    render.use_sequencer = False
    render.image_settings.file_format = "PNG"
    render.image_settings.color_mode = "RGBA"
    render.image_settings.color_depth = "8"
    scene.eevee.taa_render_samples = 64
    scene.eevee.shadow_ray_count = 2
    scene.eevee.shadow_step_count = 8
    scene.eevee.use_raytracing = False
    scene.eevee.use_fast_gi = False
    scene.display_settings.display_device = "sRGB"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    nodes = world.node_tree.nodes
    nodes.clear()
    background = nodes.new("ShaderNodeBackground")
    background.inputs["Color"].default_value = (0, 0, 0, 1)
    output = nodes.new("ShaderNodeOutputWorld")
    world.node_tree.links.new(background.outputs[0], output.inputs["Surface"])


def setup_ink(scene, scale):
    render = scene.render
    render.use_freestyle = True
    render.line_thickness_mode = "ABSOLUTE"
    settings = bpy.context.view_layer.freestyle_settings
    settings.crease_angle = math.radians(120)
    settings.use_smoothness = False
    settings.use_culling = False
    for lineset in list(settings.linesets):
        settings.linesets.remove(lineset)
    for name, width, outline in (("Outline", 2.3 * scale, True), ("Inner", 1.25 * scale, False)):
        lineset = settings.linesets.new(name)
        lineset.linestyle = bpy.data.linestyles.new(name)
        lineset.linestyle.color = kit2.hexc(INK)
        lineset.linestyle.thickness = width
        lineset.linestyle.caps = "ROUND"
        lineset.select_by_visibility = True
        lineset.visibility = "VISIBLE"
        lineset.select_by_edge_types = True
        lineset.select_silhouette = not outline
        lineset.select_border = not outline
        lineset.select_crease = False
        lineset.select_material_boundary = not outline
        lineset.select_contour = outline
        lineset.select_external_contour = False


def place(scene, yaw, target, shown):
    for obj in [o for o in scene.objects if o.type in ("CAMERA", "LIGHT")]:
        bpy.data.objects.remove(obj)
    turn = Matrix.Rotation(math.radians(yaw), 3, "Z")
    camera_data = bpy.data.cameras.new("camera")
    camera_data.lens = 110
    camera_data.sensor_fit = "VERTICAL"
    camera_data.sensor_height = 24
    distance = (shown / 2) / math.tan(math.atan(12 / 110))
    camera = bpy.data.objects.new("camera", camera_data)
    scene.collection.objects.link(camera)
    aim = Vector(target)
    camera.location = aim + turn @ Vector((0, -distance, 0.0))
    camera.rotation_euler = (aim - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera_data.clip_start = 0.1
    camera_data.clip_end = 100
    scene.camera = camera
    light = bpy.data.lights.new("sun", "SUN")
    light.energy = math.pi
    light.angle = math.radians(0.8)
    light.use_shadow = True
    sun = bpy.data.objects.new("sun", light)
    scene.collection.objects.link(sun)
    light.shadow_maximum_resolution = 0.00025
    light.use_shadow_jitter = True
    light.shadow_jitter_overblur = 2
    toward = turn @ Vector((-0.20, -0.86, 0.47)).normalized()
    sun.rotation_euler = toward.to_track_quat("Z", "Y").to_euler()


def main():
    options = arguments(sys.argv[sys.argv.index("--") + 1:])
    make_models.reset()
    for block in list(bpy.data.linestyles):
        bpy.data.linestyles.remove(block)
    scene = bpy.context.scene
    rig, meshes = figure_objects(options)
    if options["clip"]:
        clip, seconds = options["clip"].split("@")
        lay_clip(rig, clip, float(seconds))
        low = lowest_sole(meshes)
        print(f"lowest point of the shoes: {low * 1000:.1f} mm")
        rig.location.z -= low                     # stood on the ground by its soles for the picture
        bpy.context.view_layer.update()
    if options["sway"]:
        sway(rig, float(options["sway"]))
    for item in [g for g in options["gear"].split("+") if g]:
        name, socket = item.split("@")
        attach(rig, name, socket)
    scale = float(options["scale"])
    ink = float(options["ink"] or scale)
    for view in options["views"].split(","):
        yaw, target, shown, width, height = VIEWS[view]
        if options["focus"]:
            target = tuple((rig.matrix_world @ rig.pose.bones[options["focus"]].matrix).translation)
            shown = float(options["shown"])
            width = height = 1200
        setup_render(scene, width, height, scale)
        setup_ink(scene, ink)
        place(scene, yaw, target, shown)
        scene.render.filepath = os.path.join(options["out"], f"{options['name']}-{view}.png")
        bpy.ops.render.render(write_still=True)
        print("wrote", scene.render.filepath)


main()
