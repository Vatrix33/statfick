# The anime-style human man (a look study, scratch, the manager's): builds him and renders the views asked for.
#   blender -b --factory-startup -t 8 --python man.py -- <out folder> <parts: all | head,hair,body,outfit> <view>[,...] [scale] [save]
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kit2      # noqa: E402
kit2.STRETCH, kit2.NECK = 1.115, 1.10          # taller than the elf woman; a shorter, thicker neck
kit2.HEAD_LIFT = kit2.lifted(kit2.CHIN) - kit2.CHIN
import man_head as head   # noqa: E402
try:
    import man_body       # noqa: E402
except ImportError:
    man_body = None
from kit2 import toon  # noqa: E402

INK = "#43282a"
HEAD = kit2.HEAD_LIFT
TALL = kit2.lifted(1.392) + head.HH * head.K + 0.03
MID = TALL / 2 + 0.005
SHOWN = TALL + 0.18
VIEWS = {
    "front": (0, (0, 0, MID), SHOWN, 940, round(940 * SHOWN / 0.94)),
    "three-quarter": (-35, (0, 0, MID), SHOWN, 940, round(940 * SHOWN / 0.94)),
    "side": (-90, (0, 0, MID), SHOWN, 940, round(940 * SHOWN / 0.94)),
    "back": (180, (0, 0, MID), SHOWN, 940, round(940 * SHOWN / 0.94)),
    "back-quarter": (145, (0, 0, MID), SHOWN, 940, round(940 * SHOWN / 0.94)),
    "face": (0, (0, 0, 1.497 + HEAD), 0.36, 1400, 1400),
    "face-quarter": (-32, (0, 0, 1.497 + HEAD), 0.36, 1400, 1400),
    "face-side": (-90, (0, 0, 1.497 + HEAD), 0.36, 1400, 1400),
    "bust": (-25, (0, 0, 1.36 + HEAD * 0.75), 0.84, 1500, 1600),
    "bust-other": (30, (0, 0, 1.36 + HEAD * 0.75), 0.84, 1500, 1600),
    "trunk-front": (0, (0, 0, kit2.lifted(1.10)), 1.00, 1300, 1300),
    "trunk-side": (-90, (0, 0, kit2.lifted(1.10)), 1.00, 1300, 1300),
    "hip": (40, (0.10, 0, kit2.lifted(0.90)), 0.90, 1300, 1300),
    "legs": (-30, (0, 0, 0.45), 1.00, 1200, 1400),
    "shoulders": (0, (0, 0, kit2.lifted(1.27)), 0.52, 1500, 1000),
    "shoulders-back": (180, (0, 0, kit2.lifted(1.25)), 0.62, 1500, 1100),
    "hip-left": (55, (0.12, 0, kit2.lifted(0.92)), 0.90, 1200, 1300),
}


def reset():
    for collection in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights,
                       bpy.data.linestyles):
        for block in list(collection):
            collection.remove(block)


def materials(face_picture):
    m = {}
    m["face"] = toon("face", "#fbdec6", texture=face_picture, tint="#eeb9aa", band=0.16)
    m["skin"] = toon("skin", "#fbdec6", "#e8ab98", band=0.16)
    m["ear-inner"] = toon("ear-inner", "#eeb9a6", "#d6978a", band=0.16)
    m["hair"] = toon("hair", "#8a5d3c", "#57352a", band=0.22,
                     shine=("#c79a68", 0.55, 0.30, (1.392 + 0.158 * head.K + HEAD, 0.011, 0.014, 13, -0.009, 21)))
    m["blue"] = toon("blue", "#2f5fae", "#1c3a7c", inside="#172f66")
    m["white"] = toon("white", "#fdf6ea", "#d6cbd9", inside="#c9bdcf")
    m["gold"] = toon("gold", "#f0c75e", "#b98237", shine=("#fff3c2", 0.30, 0.9))
    m["leather"] = toon("leather", "#8f5b3d", "#5c3530", inside="#4a2a28")
    m["leather-dark"] = toon("leather-dark", "#5a3528", "#3a2020")
    m["red"] = toon("red", "#cc3b30", "#8c2434", inside="#7a1f2e")
    m["slate"] = toon("slate", "#53566e", "#33354a")
    m["steel"] = toon("steel", "#dfe6ee", "#8f9db3", shine=("#ffffff", 0.25, 0.9))
    return m


def soften_face(obj):
    """The face is lit as a rounder, noseless form (as drawn faces are): its normals lean toward a ball's."""
    mesh = obj.data
    centre = Vector((0, 0.0, 1.497))
    normals = []
    for vertex in mesh.vertices:
        p = Vector((vertex.co.x, vertex.co.y, vertex.co.z - HEAD))
        ball = Vector((p.x, p.y - centre.y, (p.z - centre.z) * 0.9)).normalized()
        life = (p - head.PIVOT) / head.K + head.PIVOT
        share = 0.40 + 0.60 * min(1.0, head.nose(life.x, life.z - head.CH) / 0.0020) if p.y < 0 else 0.40
        normals.append((vertex.normal.lerp(ball, share)).normalized())
    mesh.normals_split_custom_set_from_vertices(normals)
    mesh.update()


def build(parts, out):
    m = materials(os.path.join(out, "man-facetex.png"))
    made = []
    want = (lambda name: True) if "all" in parts else (lambda name: name in parts)
    if want("head"):
        skull = head.head_mesh().build([m["face"]])
        soften_face(skull)
        made.append(skull)
        made.append(head.neck_mesh().build([m["skin"]]))
        ear = head.ear_mesh()
        made.append(ear.build([m["skin"], m["ear-inner"]]))
        made.append(ear.mirrored("ear-right").build([m["skin"], m["ear-inner"]]))
    if want("hair"):
        made.append(head.cap_mesh().build([m["hair"]]))
        made.append(head.hair_mesh().build([m["hair"]]))
    if man_body is not None:
        made += man_body.build(m, want)
    return made


def setup_render(scene, width, height, scale):
    render = scene.render
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else "BLENDER_EEVEE_NEXT"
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


def place(scene, yaw, target, shown, width, height):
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
    args = sys.argv[sys.argv.index("--") + 1:]
    out, parts, views = args[0], args[1].split(","), args[2].split(",")
    scale = float(args[3]) if len(args) > 3 else 1.0
    reset()
    scene = bpy.context.scene
    build(parts, out)
    for view in views:
        yaw, target, shown, width, height = VIEWS[view]
        setup_render(scene, width, height, scale)
        setup_ink(scene, scale)
        place(scene, yaw, target, shown, width, height)
        scene.render.filepath = os.path.join(out, f"man-{view}.png")
        bpy.ops.render.render(write_still=True)
        print("wrote", scene.render.filepath)
    if "save" in args:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "man.blend"))


main()
