# Renders the 3D test scenes (Tests/Statventure.Tests/Reference/r3d-scenes.json, written by the
# tests) with Blender's EEVEE into Golden/r3d-<scene>.png: the look the engine's 3D renderer is
# compared with (Docs/Renderer-3D.md). Scenes with models or terrain also get their Freestyle ink
# lines alone in Golden/r3d-<scene>-ink.png (the alpha is the lines' coverage). Scenes with glowing
# parts also write those parts alone and their models' coverage into <glow folder>/<scene>-glow.png
# and -mask.png, which compose_glow.py turns into the halo; scenes with particles write them alone,
# the rest held out, into <scene>-particles.png, which compose_glow.py lays over the view. Terrain is
# rebuilt from the engine's test terrain (make_terrain.py), particles from the quads the engine
# draws. Run by Tools/Scripts/make-blender-references.sh:
#   blender -b --factory-startup --python render_scenes.py -- <scenes.json> <output folder> <glow folder> [scene ...]
#
# The scenes are in glTF's coordinates (right-handed, Y up); Blender's are Z up, so every position
# and direction goes through GLTF_TO_BLENDER, as Blender's glTF importer converts them. Models are
# read by Blender's own glTF importer, so the engine's reader is checked against it. A model with
# "objects" set is a stage as a scene instances it (Docs/Scene.md, step 1): each of its top-level
# objects a model of its own (add_model_objects, flatten_transforms); a stage's own cameras and lights
# are left out (Docs/Scene.md, step 3), the scene file giving the camera and the sun. A model's "hide"
# names the pieces of it a garment takes the place of (a fit body's "top", "shorts": GM3 step 18, batch
# 2c), left out as the engine leaves them out (ItemPictures.Hidden): the meshes of its nodes so named.
import json
import math
import os
import shutil
import sys

import bmesh
import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Matrix, Vector

GLTF_TO_BLENDER = Matrix(((1, 0, 0), (0, 0, -1), (0, 1, 0)))


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_to_linear(text):
    value = int(text.lstrip("#"), 16)
    return tuple(srgb_to_linear(((value >> shift) & 255) / 255) for shift in (16, 8, 0))


def column_matrix(columns):
    """The scene file's 4×4 matrix (four columns) as a mathutils Matrix (rows)."""
    return Matrix([[columns[c][r] for c in range(4)] for r in range(4)])


def to_blender(v):
    return GLTF_TO_BLENDER @ Vector(v)


def eevee_engine():
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    return "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else "BLENDER_EEVEE_NEXT"


def reset():
    GLOWS.clear()
    NEW_GLOWS.clear()
    for collection in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.armatures, bpy.data.lights, bpy.data.linestyles):
        for block in list(collection):
            collection.remove(block)


def setup_render(scene, spec):
    render = scene.render
    render.engine = eevee_engine()
    render.resolution_x = spec["width"]
    render.resolution_y = spec["height"]
    render.resolution_percentage = 100
    render.pixel_aspect_x = render.pixel_aspect_y = 1
    render.film_transparent = False
    render.use_freestyle = False
    render.dither_intensity = 0
    render.filter_size = 1.0
    render.use_motion_blur = False
    render.use_compositing = False
    render.use_sequencer = False
    render.image_settings.file_format = "PNG"
    render.image_settings.color_mode = "RGB"
    render.image_settings.color_depth = "8"
    # No date, render time or file name in the PNG: a render of an unchanged scene stays byte for byte the same.
    for prop in render.bl_rna.properties:
        if prop.identifier.startswith("use_stamp"):
            setattr(render, prop.identifier, False)
    scene.eevee.taa_render_samples = 64
    # Only the sun lights surfaces: no screen-space or ray-traced bounces (the world is black to them).
    scene.eevee.use_raytracing = False
    scene.eevee.use_fast_gi = False
    # Linear values go out as sRGB with nothing else applied, as the engine's sRGB target encodes them.
    scene.display_settings.display_device = "sRGB"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0
    scene.view_settings.gamma = 1
    scene.view_settings.use_curve_mapping = False


def setup_world(scene, background):
    """The background colour seen by the camera only: to light it's black, as in the lizardman test
    (which had no world), so only the sun lights surfaces."""
    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    nodes = world.node_tree.nodes
    nodes.clear()
    seen = nodes.new("ShaderNodeBackground")
    seen.inputs["Color"].default_value = (*hex_to_linear(background), 1)
    dark = nodes.new("ShaderNodeBackground")
    dark.inputs["Color"].default_value = (0, 0, 0, 1)
    path = nodes.new("ShaderNodeLightPath")
    mix = nodes.new("ShaderNodeMixShader")
    output = nodes.new("ShaderNodeOutputWorld")
    links = world.node_tree.links
    links.new(path.outputs["Is Camera Ray"], mix.inputs[0])
    links.new(dark.outputs[0], mix.inputs[1])
    links.new(seen.outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], output.inputs["Surface"])


def add_sun(scene, spec, shadows, fine=False):
    """A sun shining from the direction given (toward the light), of the strength given. With
    shadows (a scene with scenery or new-style models), its angular size softens them, jittered over
    the samples: the exact disc light. Without, it's a direction, as in steps 3 and 4. `fine` (a scene
    with new-style models, whose shadows fall on themselves: hair on a neck) takes the study's finest
    shadow texel, a quarter millimetre."""
    light = bpy.data.lights.new("sun", "SUN")
    light.energy = spec["strength"]
    light.angle = math.radians(spec["angle"]) if shadows else 0
    light.use_shadow = shadows
    if shadows:
        light.use_shadow_jitter = True
        light.shadow_jitter_overblur = 0
    if fine:
        light.shadow_maximum_resolution = 0.00025
    sun = bpy.data.objects.new("sun", light)
    scene.collection.objects.link(sun)
    # A sun shines down its local −Z.
    sun.rotation_euler = (-to_blender(spec["direction"])).to_track_quat("-Z", "Y").to_euler()


def srgb(c):
    return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


def shadow_of(lit_linear, style):
    """The lizardman's shadow tone: the lit tone mixed toward the ink in sRGB."""
    ink = [((int(style["ink"].lstrip("#"), 16) >> shift) & 255) / 255 for shift in (16, 8, 0)]
    return tuple(srgb_to_linear(srgb(c) + (i - srgb(c)) * style["shadowMix"]) for c, i in zip(lit_linear, ink))


def hatch_amount(nodes, links, in_shadow, hatch):
    """The engine's hatching (Docs/Renderer-3D.md, "Hatching"): lines across the screen, `spacing`
    pixels apart and `width` wide, at `angle` (clockwise from the right, Y down), from the model's
    anchor (pixels); on a line and in shadow, a sample takes `ink` of the ink. Window coordinates
    run 0..1 over the render, Y up; per sample, so EEVEE's samples antialias the lines."""
    def op(operation, a, b=None, c=None):
        node = nodes.new("ShaderNodeMath")
        node.operation = operation
        for index, value in enumerate((a, b, c)):
            if value is None:
                continue
            if isinstance(value, (int, float)):
                node.inputs[index].default_value = value
            else:
                links.new(value, node.inputs[index])
        return node.outputs[0]
    coordinates = nodes.new("ShaderNodeTexCoord")
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coordinates.outputs["Window"], split.inputs[0])
    width, height = hatch["size"]
    x = op("MULTIPLY", split.outputs["X"], width)
    y = op("MULTIPLY_ADD", split.outputs["Y"], -height, height)
    nx, ny = -math.sin(math.radians(hatch["angle"])), math.cos(math.radians(hatch["angle"]))
    ax, ay = hatch["anchor"]
    across = op("ADD", op("MULTIPLY", op("SUBTRACT", x, ax), nx), op("MULTIPLY", op("SUBTRACT", y, ay), ny))
    phase = op("FRACT", op("MULTIPLY_ADD", across, 1 / hatch["spacing"], 0.5))
    distance = op("MULTIPLY", op("ABSOLUTE", op("SUBTRACT", phase, 0.5)), hatch["spacing"])
    on_line = op("LESS_THAN", distance, hatch["width"] / 2)
    return op("MULTIPLY", op("MULTIPLY", on_line, in_shadow), hatch["ink"])


def shine_light(nodes, links, shine):
    """The light a new-style material's hard highlight thresholds (Docs/Renderer-3D.md, "New-style models"; the engine's
    shineLight, mesh_lighting.glsl), built from nodes rather than taken from a Glossy BSDF: what a white glossy surface of
    the roughness reflects of the sun toward the viewer, GGX's distribution D (α the roughness squared) times the
    height-correlated Smith visibility V times N·L times the sun's strength; 0 where the sun or the viewer is behind
    the surface. The Geometry node's normal (the shading normal, toward the viewer on back faces) and Incoming (toward
    the viewer: the camera's axis in an orthographic view)."""
    geometry = nodes.new("ShaderNodeNewGeometry")
    n, v = geometry.outputs["Normal"], geometry.outputs["Incoming"]
    sun = tuple(shine["sun"])
    a = shine["roughness"] ** 2
    a2 = max(a * a, 1e-7)
    nl = vector_math(nodes, links, "DOT_PRODUCT", n, sun)
    nv = vector_math(nodes, links, "DOT_PRODUCT", n, v)
    h = vector_math(nodes, links, "NORMALIZE", vector_math(nodes, links, "ADD", v, sun))
    nh = node_math(nodes, links, "MAXIMUM", vector_math(nodes, links, "DOT_PRODUCT", n, h), 0)
    # D = a2 / (π (N·H² (a2 − 1) + 1)²)
    d = node_math(nodes, links, "MULTIPLY_ADD", node_math(nodes, links, "MULTIPLY", nh, nh), a2 - 1, 1)
    distribution = node_math(nodes, links, "DIVIDE", a2 / math.pi, node_math(nodes, links, "MULTIPLY", d, d))
    # V = 0.5 / (N·L √(N·V² (1 − a2) + a2) + N·V √(N·L² (1 − a2) + a2))
    view_term = node_math(nodes, links, "SQRT", node_math(nodes, links, "MULTIPLY_ADD", node_math(nodes, links, "MULTIPLY", nv, nv), 1 - a2, a2))
    light_term = node_math(nodes, links, "SQRT", node_math(nodes, links, "MULTIPLY_ADD", node_math(nodes, links, "MULTIPLY", nl, nl), 1 - a2, a2))
    denominator = node_math(nodes, links, "ADD", node_math(nodes, links, "MULTIPLY", nl, view_term), node_math(nodes, links, "MULTIPLY", nv, light_term))
    visibility = node_math(nodes, links, "DIVIDE", 0.5, denominator)
    value = node_math(nodes, links, "MULTIPLY", node_math(nodes, links, "MULTIPLY", distribution, visibility),
                      node_math(nodes, links, "MULTIPLY", nl, shine["strength"]))
    facing = node_math(nodes, links, "MULTIPLY", node_math(nodes, links, "GREATER_THAN", nl, 0), node_math(nodes, links, "GREATER_THAN", nv, 0))
    return node_math(nodes, links, "MULTIPLY", value, facing)


def toon_material(name, lit, shadow, band, unshadowed=None, hatch=None, shine=None):
    """The lizardman test's cel material: a white Diffuse BSDF through Shader to RGB and RGB to BW
    into a constant colour ramp (shadow below the band edge, lit from it), shown as emission. With
    `unshadowed` (the sun's direction and strength), the light is Lambert's from nodes instead,
    strength / π · N·L: the same light without shadows, for models that don't receive them. With
    `shine` (a new-style material's hard highlight: its colour, roughness and threshold, and the sun's
    direction and strength), the shine colour lies over the lit tone where shine_light passes the
    threshold. With `hatch`, samples in shadow on a hatch line mix toward the ink."""
    material = bpy.data.materials.new(name)
    nodes = material.node_tree.nodes
    nodes.clear()
    links = material.node_tree.links
    if unshadowed:
        direction, strength = unshadowed
        # The Geometry node's normal already faces the viewer on back faces (EEVEE flips it).
        geometry = nodes.new("ShaderNodeNewGeometry")
        dot = nodes.new("ShaderNodeVectorMath")
        dot.operation = "DOT_PRODUCT"
        links.new(geometry.outputs["Normal"], dot.inputs[0])
        dot.inputs[1].default_value = tuple(direction)
        clamp = nodes.new("ShaderNodeMath")
        clamp.operation = "MAXIMUM"
        clamp.inputs[1].default_value = 0
        links.new(dot.outputs["Value"], clamp.inputs[0])
        light = nodes.new("ShaderNodeMath")
        light.operation = "MULTIPLY"
        light.inputs[1].default_value = strength / math.pi
        links.new(clamp.outputs[0], light.inputs[0])
        source = light.outputs[0]
    else:
        diffuse = nodes.new("ShaderNodeBsdfDiffuse")
        diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
        to_rgb = nodes.new("ShaderNodeShaderToRGB")
        bw = nodes.new("ShaderNodeRGBToBW")
        links.new(diffuse.outputs[0], to_rgb.inputs[0])
        links.new(to_rgb.outputs[0], bw.inputs[0])
        source = bw.outputs[0]
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].position = 0
    ramp.color_ramp.elements[0].color = (*shadow, 1)
    ramp.color_ramp.elements[1].position = band
    ramp.color_ramp.elements[1].color = (*lit, 1)
    emission = nodes.new("ShaderNodeEmission")
    output = nodes.new("ShaderNodeOutputMaterial")
    links.new(source, ramp.inputs[0])
    colour = ramp.outputs[0]
    if shine:
        # The highlight where lit (the ramp's lit side: past the band, cast shadows included), as the engine mixes it.
        over = node_math(nodes, links, "GREATER_THAN", shine_light(nodes, links, shine), shine["threshold"])
        lit_side = node_math(nodes, links, "GREATER_THAN", source, band - 1e-7)
        highlight = nodes.new("ShaderNodeMix")
        highlight.data_type = "RGBA"
        links.new(node_math(nodes, links, "MULTIPLY", over, lit_side), highlight.inputs["Factor"])
        links.new(colour, highlight.inputs[6])
        highlight.inputs[7].default_value = (*shine["colour"], 1)
        colour = highlight.outputs[2]
    if hatch:
        in_shadow = nodes.new("ShaderNodeMath")
        in_shadow.operation = "LESS_THAN"
        in_shadow.inputs[1].default_value = band
        links.new(source, in_shadow.inputs[0])
        mix = nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        links.new(hatch_amount(nodes, links, in_shadow.outputs[0], hatch), mix.inputs["Factor"])
        links.new(colour, mix.inputs[6])
        mix.inputs[7].default_value = (*hatch["inkColour"], 1)
        colour = mix.outputs[2]
    links.new(colour, emission.inputs[0])
    links.new(emission.outputs[0], output.inputs["Surface"])
    return material


def new_style_material(name, source, slot_name, base, emission, tones, style, hatch, index):
    """A new-style model's lit material (Docs/Renderer-3D.md, "New-style models"; the model's "tones"): its slot's lit
    and shadow tones, its own band edge (else the style's), its hard highlight and its glow (colour times strength,
    linear; else the material's own emission); a slot the tones don't give, its base colour and the style's shadow of
    it, as the engine's palette gives them. It receives shadows (the sun's, cast by the figure on itself: "Own
    shadows"), so its light is the Diffuse BSDF's. Its Freestyle material is its own (a viewport colour from its index:
    Freestyle tells materials apart by their line, diffuse and specular colours, so two of one look would make no
    boundary between them)."""
    tone = tones.get(slot_name)
    lit = hex_to_linear(tone["lit"]) if tone else tuple(base)
    shadow = hex_to_linear(tone["shadow"]) if tone else shadow_of(lit, style)
    band = tone.get("band", style["bandEdge"]) if tone else style["bandEdge"]
    shine = None
    if tone and tone.get("shine"):
        sun = SCENE_SUN[0]
        shine = {"colour": hex_to_linear(tone["shine"]["colour"]), "roughness": tone["shine"]["roughness"],
                 "threshold": tone["shine"]["threshold"], "sun": to_blender(sun["direction"]).normalized(), "strength": sun["strength"]}
    hatched = source.get("hatch", 1) != 0
    material = toon_material(name, lit, shadow, band, None, hatch if hatched else None, shine)
    material.diffuse_color = ((index % 251) / 251, (index // 251 % 251) / 251, 0.5, 1)
    glow = tuple(tone["glow"]) if tone and tone.get("glow") else emission
    if any(glow):
        NEW_GLOWS[material] = glow
    if tone and tone.get("castsNoShadow"):
        let_light_through(material)
    return material


def let_light_through(material):
    """A slot that casts no shadow (PaletteTone.CastsNoShadow: glass): transparent to the shadow's rays alone. For the
    lines it is marked: Freestyle takes a face for solid from both sides, so bake_model takes away what is culled of it."""
    nodes, links = material.node_tree.nodes, material.node_tree.links
    output = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
    drawn = output.inputs["Surface"].links[0].from_socket
    mix = nodes.new("ShaderNodeMixShader")
    links.new(nodes.new("ShaderNodeLightPath").outputs["Is Shadow Ray"], mix.inputs["Fac"])
    links.new(drawn, mix.inputs[1])
    links.new(nodes.new("ShaderNodeBsdfTransparent").outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], output.inputs["Surface"])
    material.use_transparent_shadow = True
    material["seen_through"] = 1


# The scene's sun (its direction toward the light, glTF's, and its strength), for the highlights (set per scene).
SCENE_SUN = [None]


def flat_material(name, linear):
    """An unlit colour: emission of strength 1 shows the colour itself (flat colours so far)."""
    material = bpy.data.materials.new(name)
    nodes = material.node_tree.nodes
    nodes.clear()
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Color"].default_value = (*linear, 1)
    emission.inputs["Strength"].default_value = 1
    output = nodes.new("ShaderNodeOutputMaterial")
    material.node_tree.links.new(emission.outputs["Emission"], output.inputs["Surface"])
    return material


def add_object(scene, index, shape, spec):
    """The shape's positions placed by its model matrix, then turned into Blender's coordinates."""
    model = column_matrix(spec["matrix"])
    vertices = [to_blender((model @ Vector((*p, 1))).xyz) for p in shape["positions"]]
    t = shape["triangles"]
    faces = [(t[i], t[i + 1], t[i + 2]) for i in range(0, len(t), 3)]
    mesh = bpy.data.meshes.new(f"{spec['shape']}-{index}")
    mesh.from_pydata([tuple(v) for v in vertices], [], faces)
    mesh.update()
    mesh.materials.append(flat_material(f"color-{index}", hex_to_linear(spec["color"])))
    obj = bpy.data.objects.new(mesh.name, mesh)
    scene.collection.objects.link(obj)


def slot_of(name):
    """A material name's palette slot: without the ".001"-style suffix Blender gives a second material of a name."""
    return name[:-4] if len(name) > 4 and name[-4] == "." and name[-3:].isdigit() else name


def bake_model(objects, noink):
    """One object per model for Freestyle, whose "Contour" outlines each object: the model's parts
    with ink are joined (skins applied at rest, parents cleared keeping their places); parts with
    ink = 0 (the importer turns extras into custom properties) go to the collection the linesets
    leave out."""
    meshes = [o for o in objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.make_single_user(object=True, obdata=True)
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        if o.name in bpy.context.view_layer.objects:
            o.select_set(True)
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.select_all(action="DESELECT")
    inked = [o for o in meshes if o.get("ink", 1) != 0]
    for o in meshes:
        if o.get("ink", 1) == 0:
            for collection in list(o.users_collection):
                collection.objects.unlink(o)
            noink.objects.link(o)
    for o in inked:
        o.select_set(True)
    # Joined into a mesh the join takes (GM2-P50): Blender joins the selected editable meshes into the active object and,
    # when the active object isn't one of them, cancels with a warning alone ("Active object is not a selected mesh",
    # editors/mesh/mesh_join.cc, join_objects_exec), no Python error. The glTF importer adds a bone shape per armature,
    # an "Icosphere" in its collection "glTF_not_exported", hidden (io_scene_gltf2/blender/imp/node.py,
    # armature_display), which can't be selected; and Blender sorts names case-insensitively (blenkernel/intern/
    # lib_id.cc, id_sort_by_name), so a body named after it (the lizardman's, the Merfolk's) put the bone shape first:
    # the join was cancelled and each of the figure's files stayed a Freestyle shape of its own, a part over another
    # part outlined as another object (the user's Q86: the thin inner line, as the game draws it). So the join's
    # target is the first inked mesh that could be selected, and a join that leaves more than one is an error.
    joining = [o for o in inked if o.select_get()]
    if len(joining) > 1:
        names = [o.name for o in joining]
        bpy.context.view_layer.objects.active = joining[0]
        done = bpy.ops.object.join()
        if "FINISHED" not in done or sum(name in bpy.data.objects for name in names) != 1:
            raise RuntimeError(f"the join of {names} into one object for Freestyle was cancelled ({done})")
    bpy.ops.object.select_all(action="DESELECT")
    # glTF splits a mesh's materials into primitives with their own vertices; welded again, the
    # edge where they meet is the crease it was in Blender rather than two open borders on top of
    # each other (which Freestyle draws only in pieces).
    for o in [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name not in noink.objects]:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        through = {i for i, m in enumerate(o.data.materials) if m and m.get("seen_through")}
        if through:
            # let_light_through: the side of it that is turned away from the camera isn't drawn, so it hides no line.
            camera = bpy.context.scene.camera
            place, along = camera.matrix_world.translation, camera.matrix_world.to_3x3() @ Vector((0, 0, 1))
            normal = o.matrix_world.to_3x3()
            behind = [f for f in bm.faces if f.material_index in through
                      and (normal @ f.normal).dot(along if camera.data.type == "ORTHO" else place - o.matrix_world @ f.calc_center_median()) <= 0]
            bmesh.ops.delete(bm, geom=behind, context="FACES")
        bm.to_mesh(o.data)
        bm.free()


def setup_ink(scene, style, noink, newstyle=None):
    """The lizardman's Freestyle setup per model: the outline is each (baked) model's contour; inner
    lines are silhouettes, open edges and creases sharper than the crease angle; visible lines only,
    round caps, widths in pixels. With `newstyle` (the collection of new-style models, Docs/Renderer-3D.md,
    "New-style models"), a third lineset draws where their materials meet (Freestyle's material
    boundaries), as wide as the inner lines."""
    render = scene.render
    render.line_thickness_mode = "ABSOLUTE"
    settings = bpy.context.view_layer.freestyle_settings
    settings.crease_angle = math.radians(style["creaseAngle"])
    settings.use_smoothness = False
    settings.use_culling = False
    for lineset in list(settings.linesets):
        settings.linesets.remove(lineset)
    for name, width, outline in (("Outline", style["outlineWidth"], True), ("Inner", style["innerWidth"], False)):
        lineset = settings.linesets.new(name)
        lineset.linestyle = bpy.data.linestyles.new(name)
        lineset.linestyle.color = (1, 1, 1)
        lineset.linestyle.thickness = width
        lineset.linestyle.caps = "ROUND"
        lineset.select_by_visibility = True
        lineset.visibility = "VISIBLE"
        lineset.select_by_edge_types = True
        lineset.select_by_collection = True
        lineset.collection = noink
        lineset.collection_negation = "EXCLUSIVE"
        lineset.select_silhouette = not outline
        lineset.select_border = not outline
        lineset.select_crease = not outline
        lineset.select_material_boundary = False
        lineset.select_contour = outline
        lineset.select_external_contour = False
    if newstyle is not None and len(newstyle.objects) > 0:
        lineset = settings.linesets.new("Boundary")
        lineset.linestyle = bpy.data.linestyles.new("Boundary")
        lineset.linestyle.color = (1, 1, 1)
        lineset.linestyle.thickness = style["innerWidth"]
        lineset.linestyle.caps = "ROUND"
        lineset.select_by_visibility = True
        lineset.visibility = "VISIBLE"
        lineset.select_by_edge_types = True
        lineset.select_by_collection = True
        lineset.collection = newstyle
        lineset.collection_negation = "INCLUSIVE"
        lineset.select_silhouette = False
        lineset.select_border = False
        lineset.select_crease = False
        lineset.select_material_boundary = True
        lineset.select_contour = False
        lineset.select_external_contour = False


def render_ink(scene, path):
    """The ink lines alone: every surface held out over a transparent film, so the PNG's alpha is the
    lines' coverage. A new-style model (in the "newstyle" collection) keeps its materials apart, a holdout of its own
    for each with the material's display colour (new_style_material's, one per material): Freestyle tells materials
    apart by their colours (FrsMaterial), and one holdout for all would leave no boundary between them."""
    holdout = holdout_material()
    newstyle = bpy.data.collections.get("newstyle")
    own = {}
    for obj in scene.objects:
        for slot in getattr(obj, "material_slots", []):
            if newstyle is not None and obj.name in newstyle.objects and slot.material is not None:
                if slot.material not in own:
                    own[slot.material] = holdout_material()
                    own[slot.material].diffuse_color = slot.material.diffuse_color
                slot.material = own[slot.material]
            else:
                slot.material = holdout
    scene.render.use_freestyle = True
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("wrote", path)
    scene.render.use_freestyle = False
    scene.render.film_transparent = False
    scene.render.image_settings.color_mode = "RGB"


def add_model(scene, path, spec, palette, shadows, style, unshadowed=None, scale=1):
    """Imports a .glb, places it by the matrix (glTF coordinates) and cel-shades each material in the
    tones its palette slot gives (lit, and shadow if the palette has one), or its own base colour
    when the palette has no such slot; shadow tones the palette doesn't give come from the style. A
    new-style model ("tones" given: Docs/Renderer-3D.md, "New-style models") takes its materials from
    its tones instead (new_style_material)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    imported = [o for o in bpy.data.objects if o not in before]
    # The importer gives an animated model's armature its first clip as the active action, which
    # would override the scene's pose when the depsgraph evaluates: the scene poses it by hand.
    for obj in imported:
        obj.animation_data_clear()
    for piece in spec.get("hide") or []:
        leave_out(imported, piece, path)
    to_blender4 = GLTF_TO_BLENDER.to_4x4()
    holder = bpy.data.objects.new("placement", None)
    scene.collection.objects.link(holder)
    holder.matrix_world = to_blender4 @ column_matrix(spec["matrix"]) @ to_blender4.inverted()
    for obj in imported:
        if obj.parent is None:
            obj.parent = holder
    imported.append(holder)
    if spec.get("pose"):
        pose_model(imported, holder, spec["pose"])
    # The hatching moves with the model: anchored where its origin is on screen (pixels, Y down); a
    # model in a group (a character with its gear) at the group's anchor.
    bpy.context.view_layer.update()
    anchor = to_blender(spec["anchor"]) if spec.get("anchor") else holder.matrix_world.translation
    seen = world_to_camera_view(scene, scene.camera, anchor)
    width, height = scene.render.resolution_x, scene.render.resolution_y
    hatch = {
        "size": (width, height), "anchor": (seen.x * width, (1 - seen.y) * height),
        "spacing": style["hatchSpacing"] * scale, "width": style["hatchWidth"] * scale,
        "angle": style["hatchAngle"], "ink": style["hatchInk"], "inkColour": hex_to_linear(style["ink"]),
    }
    # The importer keeps glTF's material name, base colour (Principled BSDF), emission and doubleSided
    # (backface culling); an unlit material comes back as an Emission shader without a Principled
    # BSDF. Each material is replaced once: a mesh used by two objects shares its slots.
    replaced = {}
    for obj in imported:
        for slot in getattr(obj, "material_slots", []):
            source = slot.material
            if source is None or source in replaced.values():
                continue
            if source not in replaced:
                slot_name = slot_of(source.name)
                colour = palette.get(slot_name)
                kind, base, emission = material_kind(source)
                if kind == "unlit":
                    flat = flat_material(f"unlit-{source.name}", hex_to_linear(colour) if colour else base)
                elif kind == "emission":
                    flat = flat_material(f"emission-{source.name}", emission)
                    (NEW_GLOWS if spec.get("tones") is not None else GLOWS)[flat] = emission
                elif spec.get("tones") is not None:
                    flat = new_style_material(f"toon-{source.name}", source, slot_name, base, emission, spec["tones"], style, hatch, len(replaced))
                else:
                    lit = hex_to_linear(colour) if colour else tuple(base)
                    shadow = hex_to_linear(shadows[slot_name]) if colour and slot_name in shadows else shadow_of(lit, style)
                    hatched = source.get("hatch", 1) != 0
                    flat = toon_material(f"toon-{source.name}", lit, shadow, style["bandEdge"], unshadowed, hatch if hatched else None)
                    if any(emission):
                        GLOWS[flat] = emission
                flat.use_backface_culling = source.use_backface_culling
                replaced[source] = flat
            slot.material = replaced[source]
    return imported


def leave_out(imported, piece, path):
    """The mesh of the node named piece taken out of a model just imported (a body's piece a garment
    hides): the importer names an object by its node, with a number after it where the name is taken
    (the same body twice on a sheet)."""
    found = [o for o in imported if o.type == "MESH"
             and (o.name == piece or o.name.startswith(piece + ".") and o.name[len(piece) + 1:].isdigit())]
    if len(found) != 1:
        raise ValueError(f"{path} has {len(found)} pieces named {piece} to leave out, not one")
    imported.remove(found[0])
    bpy.data.objects.remove(found[0])


def add_model_objects(scene, path, spec, palette, shadows, style, unshadowed=None, scale=1):
    """A model whose top-level objects are models of their own (Docs/Scene.md, Q2: a scene instances a
    stage so): imported and placed as add_model places it, then each top-level object (a root of the
    file with its descendants) cel-shaded as add_model shades a model, in materials of its own whose
    hatching is anchored at that object's origin. Returns one list of objects per top-level object,
    in name order, each one model for the glow's mask and the ink's contour."""
    if spec.get("hide"):
        raise ValueError(f"{path}: a stage's pieces aren't left out (hide)")
    before = set(bpy.data.objects)
    camera = scene.camera
    bpy.ops.import_scene.gltf(filepath=path)
    # Only what the scene shows (not the importer's bone shape).
    imported = [o for o in bpy.data.objects if o not in before and o.name in scene.objects]
    # A stage's own cameras and sun (Docs/Scene.md, step 3) aren't drawn: the scene file gives the
    # camera and the sun (the engine's, from the same file), and the file's sun would light it again.
    for obj in [o for o in imported if o.type in ("CAMERA", "LIGHT")]:
        imported.remove(obj)
        bpy.data.objects.remove(obj)
    scene.camera = camera
    # The importer leaves an object a clip animates at that clip's pose for the scene's frame (1, a
    # frame into clips it starts at frame 0): at the clips' start each object has the file's own
    # transform, which it keeps once the animation data is gone.
    starts = [o.animation_data.action.frame_range[0] for o in imported if o.animation_data and o.animation_data.action]
    frame = scene.frame_current
    if starts:
        # A stage at a moment of its clip ("clipTime", seconds: Docs/Scene.md, step 7): the imported clip
        # evaluated there (the importer keys it at the scene's frame rate).
        at = min(starts) + (spec.get("clipTime") or 0) * scene.render.fps / scene.render.fps_base
        scene.frame_set(int(math.floor(at)), subframe=at - math.floor(at))
    for obj in imported:
        obj.animation_data_clear()
    scene.frame_set(frame)
    to_blender4 = GLTF_TO_BLENDER.to_4x4()
    holder = bpy.data.objects.new("placement", None)
    scene.collection.objects.link(holder)
    holder.matrix_world = to_blender4 @ column_matrix(spec["matrix"]) @ to_blender4.inverted()
    tops = sorted((o for o in imported if o.parent is None), key=lambda o: o.name)
    for obj in tops:
        obj.parent = holder
    bpy.context.view_layer.update()
    width, height = scene.render.resolution_x, scene.render.resolution_y
    groups = []
    for top in tops:
        members = [top] + sorted(top.children_recursive, key=lambda o: o.name)
        # A top-level object showing nothing (a stage's camera dolly, now without its camera) is no model.
        if not any(o.type == "MESH" for o in members):
            continue
        seen = world_to_camera_view(scene, scene.camera, top.matrix_world.translation)
        hatch = {
            "size": (width, height), "anchor": (seen.x * width, (1 - seen.y) * height),
            "spacing": style["hatchSpacing"] * scale, "width": style["hatchWidth"] * scale,
            "angle": style["hatchAngle"], "ink": style["hatchInk"], "inkColour": hex_to_linear(style["ink"]),
        }
        # As add_model replaces a model's materials, once per material within the object.
        replaced = {}
        for obj in members:
            for slot in getattr(obj, "material_slots", []):
                source = slot.material
                if source is None or source in replaced.values():
                    continue
                if source not in replaced:
                    slot_name = slot_of(source.name)
                    colour = palette.get(slot_name)
                    kind, base, emission = material_kind(source)
                    name = f"{top.name}-{source.name}"
                    if kind == "unlit":
                        flat = flat_material(f"unlit-{name}", hex_to_linear(colour) if colour else base)
                    elif kind == "emission":
                        flat = flat_material(f"emission-{name}", emission)
                        (NEW_GLOWS if spec.get("tones") is not None else GLOWS)[flat] = emission
                    elif spec.get("tones") is not None:
                        flat = new_style_material(f"toon-{name}", source, slot_name, base, emission, spec["tones"], style, hatch, len(replaced))
                    else:
                        lit = hex_to_linear(colour) if colour else tuple(base)
                        shade = hex_to_linear(shadows[slot_name]) if colour and slot_name in shadows else shadow_of(lit, style)
                        hatched = source.get("hatch", 1) != 0
                        flat = toon_material(f"toon-{name}", lit, shade, style["bandEdge"], unshadowed, hatch if hatched else None)
                        if any(emission):
                            GLOWS[flat] = emission
                    flat.use_backface_culling = source.use_backface_culling
                    replaced[source] = flat
                slot.material = replaced[source]
        groups.append(members)
    return groups


def flatten_transforms(objects):
    """Each plain mesh's world matrix baked into its vertices, the object then at the origin without a
    parent: a world matrix may be sheared (non-uniform scale above a turned child), which an object's
    own transform can't hold, so bake_model clearing parents and keeping transforms would lose the
    shear before Freestyle draws the contour. (Done after the shading render: the importer's custom
    normals aren't carried over, and Freestyle works from face normals.) A mirroring matrix turns
    the faces inside out, so they're turned back."""
    bpy.context.view_layer.update()
    worlds = {o: o.matrix_world.copy() for o in objects}
    for o in objects:
        if o.type != "MESH" or o.modifiers:
            continue
        o.data = o.data.copy()
        o.parent = None
        o.data.transform(worlds[o])
        if worlds[o].determinant() < 0:
            bm = bmesh.new()
            bm.from_mesh(o.data)
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
            bm.to_mesh(o.data)
            bm.free()
        o.matrix_world = Matrix.Identity(4)
    bpy.context.view_layer.update()


def node_math(nodes, links, operation, a, b=None, c=None):
    """A Math node on values (numbers or sockets); returns its output."""
    node = nodes.new("ShaderNodeMath")
    node.operation = operation
    for index, value in enumerate((a, b, c)):
        if value is None:
            continue
        if isinstance(value, (int, float)):
            node.inputs[index].default_value = value
        else:
            links.new(value, node.inputs[index])
    return node.outputs[0]


def vector_math(nodes, links, operation, a, b=None, scale=None):
    node = nodes.new("ShaderNodeVectorMath")
    node.operation = operation
    for index, value in enumerate((a, b)):
        if value is None:
            continue
        if isinstance(value, (tuple, list)):
            node.inputs[index].default_value = value
        else:
            links.new(value, node.inputs[index])
    if scale is not None:
        if isinstance(scale, (int, float)):
            node.inputs["Scale"].default_value = scale
        else:
            links.new(scale, node.inputs["Scale"])
    return node.outputs["Value" if operation in ("DOT_PRODUCT", "LENGTH", "DISTANCE") else "Vector"]


def gltf_xz(nodes, links):
    """The shading point's glTF X and Z (Blender's X and −Y) as two sockets."""
    geometry = nodes.new("ShaderNodeNewGeometry")
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(geometry.outputs["Position"], split.inputs[0])
    return split.outputs["X"], node_math(nodes, links, "MULTIPLY", split.outputs["Y"], -1)


def cel_from_tones(material, nodes, links, lit, shadow, band, hatch, normal=None, colour_nodes=True):
    """The lizardman's toon chain with tones from sockets: Diffuse BSDF (with `normal`) through Shader to
    RGB and RGB to BW, lit tone from the band edge, hatching in shadow, shown as emission."""
    diffuse = nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    if normal is not None:
        links.new(normal, diffuse.inputs["Normal"])
    to_rgb = nodes.new("ShaderNodeShaderToRGB")
    bw = nodes.new("ShaderNodeRGBToBW")
    links.new(diffuse.outputs[0], to_rgb.inputs[0])
    links.new(to_rgb.outputs[0], bw.inputs[0])
    lit_factor = node_math(nodes, links, "GREATER_THAN", bw.outputs[0], band - 1e-7)
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    links.new(lit_factor, mix.inputs["Factor"])
    for socket, value in ((mix.inputs[6], shadow), (mix.inputs[7], lit)):
        if isinstance(value, tuple):
            socket.default_value = (*value, 1)
        else:
            links.new(value, socket)
    colour = mix.outputs[2]
    if hatch:
        in_shadow = node_math(nodes, links, "LESS_THAN", bw.outputs[0], band)
        ink = nodes.new("ShaderNodeMix")
        ink.data_type = "RGBA"
        links.new(hatch_amount(nodes, links, in_shadow, hatch), ink.inputs["Factor"])
        links.new(colour, ink.inputs[6])
        ink.inputs[7].default_value = (*hatch["inkColour"], 1)
        colour = ink.outputs[2]
    emission = nodes.new("ShaderNodeEmission")
    output = nodes.new("ShaderNodeOutputMaterial")
    links.new(colour, emission.inputs[0])
    links.new(emission.outputs[0], output.inputs["Surface"])


def data_image(path):
    """An image as data (no colour conversion), its pixels as floats."""
    image = bpy.data.images.load(path, check_existing=False)
    image.colorspace_settings.name = "Non-Color"
    image.reload()
    return image


def add_terrain(scene, spec, folder, palette, style, hatch):
    """The engine's terrain (Docs/Renderer-3D.md, "Terrain") rebuilt: the same grid mesh (each cell
    split along the same diagonal), smooth-shaded; its tones blended from the covers as terrain.frag
    does (the same warp, the 4×4 points about a point weighted by tents of radius 1.5 cells, read from
    the one-hot cover image), lit through the toon chain; the water a quad at its level, its normal
    tilted by the same two wave trains at the scene's time."""
    with open(os.path.join(folder, spec["file"])) as f:
        meta = json.load(f)
    width, depth, cell = meta["width"], meta["depth"], meta["cellSize"]
    low, high = meta["heightMin"], meta["heightMax"]
    ox, oy, oz = spec["translation"]
    heights_image = data_image(os.path.join(folder, meta["height"]))
    pixels = list(heights_image.pixels)
    channels = heights_image.channels
    # Blender keeps an image's rows bottom up; the file's first row is z = 0.
    def h(i, j):
        return low + pixels[((depth - 1 - j) * width + i) * channels] * (high - low)
    vertices = [to_blender((ox + i * cell, oy + h(i, j), oz + j * cell)) for j in range(depth) for i in range(width)]
    faces = []
    for j in range(depth - 1):
        for i in range(width - 1):
            p00, p01, p11, p10 = j * width + i, (j + 1) * width + i, (j + 1) * width + i + 1, j * width + i + 1
            faces += [(p00, p01, p11), (p00, p11, p10)]
    mesh = bpy.data.meshes.new("terrain")
    mesh.from_pydata([tuple(v) for v in vertices], [], faces)
    mesh.update()
    mesh.shade_smooth()
    ground = bpy.data.objects.new("terrain", mesh)
    scene.collection.objects.link(ground)

    material = bpy.data.materials.new("terrain")
    nodes = material.node_tree.nodes
    nodes.clear()
    links = material.node_tree.links
    x, z = gltf_xz(nodes, links)
    gx = node_math(nodes, links, "DIVIDE", node_math(nodes, links, "SUBTRACT", x, ox), cell)
    gy = node_math(nodes, links, "DIVIDE", node_math(nodes, links, "SUBTRACT", z, oz), cell)
    def sine(a, b, c, k, phase):
        # sin(k·(a·gx + b·gy) + phase), the warp's terms
        inner = node_math(nodes, links, "ADD", node_math(nodes, links, "MULTIPLY", gx, k * a), node_math(nodes, links, "MULTIPLY", gy, k * b))
        return node_math(nodes, links, "SINE", node_math(nodes, links, "ADD", inner, phase))
    wx = node_math(nodes, links, "MULTIPLY", node_math(nodes, links, "ADD", sine(0, 1, 0, 0.93, 1.3), node_math(nodes, links, "MULTIPLY", sine(1, 1, 0, 0.37, 0.4), 0.5)), 0.45)
    wy = node_math(nodes, links, "MULTIPLY", node_math(nodes, links, "ADD", sine(1, 0, 0, 0.81, 2.1), node_math(nodes, links, "MULTIPLY", sine(1, -1, 0, 0.41, 1.7), 0.5)), 0.45)
    gx = node_math(nodes, links, "ADD", gx, wx)
    gy = node_math(nodes, links, "ADD", gy, wy)
    fx, fy = node_math(nodes, links, "FLOOR", gx), node_math(nodes, links, "FLOOR", gy)
    onehot = data_image(os.path.join(folder, os.path.splitext(meta["cover"])[0] + "-onehot.png"))
    total = None
    sums = None
    for dy in (-1, 0, 1, 2):
        for dx in (-1, 0, 1, 2):
            px, py = node_math(nodes, links, "ADD", fx, dx), node_math(nodes, links, "ADD", fy, dy)
            tent_x = node_math(nodes, links, "MAXIMUM", node_math(nodes, links, "SUBTRACT", 1, node_math(nodes, links, "DIVIDE", node_math(nodes, links, "ABSOLUTE", node_math(nodes, links, "SUBTRACT", gx, px)), 1.5)), 0)
            tent_y = node_math(nodes, links, "MAXIMUM", node_math(nodes, links, "SUBTRACT", 1, node_math(nodes, links, "DIVIDE", node_math(nodes, links, "ABSOLUTE", node_math(nodes, links, "SUBTRACT", gy, py)), 1.5)), 0)
            weight = node_math(nodes, links, "MULTIPLY", tent_x, tent_y)
            # The point's cover, clamped to the grid: u from its column, v from its row (rows bottom up).
            u = node_math(nodes, links, "DIVIDE", node_math(nodes, links, "ADD", node_math(nodes, links, "MINIMUM", node_math(nodes, links, "MAXIMUM", px, 0), width - 1), 0.5), width)
            v = node_math(nodes, links, "SUBTRACT", 1, node_math(nodes, links, "DIVIDE", node_math(nodes, links, "ADD", node_math(nodes, links, "MINIMUM", node_math(nodes, links, "MAXIMUM", py, 0), depth - 1), 0.5), depth))
            uv = nodes.new("ShaderNodeCombineXYZ")
            links.new(u, uv.inputs["X"])
            links.new(v, uv.inputs["Y"])
            texture = nodes.new("ShaderNodeTexImage")
            texture.image = onehot
            texture.interpolation = "Closest"
            texture.extension = "EXTEND"
            links.new(uv.outputs[0], texture.inputs["Vector"])
            weighted = vector_math(nodes, links, "SCALE", texture.outputs["Color"], scale=weight)
            sums = weighted if sums is None else vector_math(nodes, links, "ADD", sums, weighted)
            total = weight if total is None else node_math(nodes, links, "ADD", total, weight)
    share = vector_math(nodes, links, "SCALE", sums, scale=node_math(nodes, links, "DIVIDE", 1, total))
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(share, split.inputs[0])
    tones = []
    for slot in meta["covers"]:
        colour = palette.get(slot)
        lit = hex_to_linear(colour) if colour else (0.5, 0.5, 0.5)
        tones.append((lit, shadow_of(lit, style)))
    def blend(which):
        result = None
        for c, socket in enumerate(("X", "Y", "Z")[:len(tones)]):
            term = vector_math(nodes, links, "SCALE", tones[c][which], scale=split.outputs[socket])
            result = term if result is None else vector_math(nodes, links, "ADD", result, term)
        return result
    cel_from_tones(material, nodes, links, blend(0), blend(1), style["bandEdge"], hatch)
    mesh.materials.append(material)
    placed = [ground]

    if meta.get("waterLevel") is not None:
        level = meta["waterLevel"]
        # For Freestyle, which outlines a border only when nothing of its own object lies behind: the
        # quad is made of the terrain's cells, as its grid places a triangle by its corners' projections
        # (a long edge's projection strays from the chord between them, and the borders right above
        # it would miss the water behind them), and inset by a millimetre, as the terrain's borders lie
        # right over the quad's (the ray looking behind them would hit its edge or miss it as rounding
        # falls).
        inset = 0.001
        xs = [inset] + [i * cell for i in range(1, width - 1)] + [(width - 1) * cell - inset]
        zs = [inset] + [j * cell for j in range(1, depth - 1)] + [(depth - 1) * cell - inset]
        corners = [to_blender((ox + a, oy + level, oz + b)) for b in zs for a in xs]
        cells = []
        for j in range(depth - 1):
            for i in range(width - 1):
                p00, p01, p11, p10 = j * width + i, (j + 1) * width + i, (j + 1) * width + i + 1, j * width + i + 1
                cells += [(p00, p01, p11), (p00, p11, p10)]
        water_mesh = bpy.data.meshes.new("water")
        water_mesh.from_pydata([tuple(c) for c in corners], [], cells)
        water = bpy.data.objects.new("water", water_mesh)
        water.visible_shadow = False
        scene.collection.objects.link(water)
        wm = bpy.data.materials.new("water")
        wn, wl = wm.node_tree.nodes, wm.node_tree.links
        wn.clear()
        x, z = gltf_xz(wn, wl)
        def train(dx, dz, length, steep, speed):
            phase = node_math(wn, wl, "MULTIPLY", node_math(wn, wl, "SUBTRACT", node_math(wn, wl, "ADD", node_math(wn, wl, "MULTIPLY", x, dx), node_math(wn, wl, "MULTIPLY", z, dz)), speed * spec_time[0]), 2 * math.pi / length)
            c = node_math(wn, wl, "MULTIPLY", node_math(wn, wl, "COSINE", phase), steep)
            return node_math(wn, wl, "MULTIPLY", c, dx), node_math(wn, wl, "MULTIPLY", c, dz)
        a = train(0.93969262, 0.34202014, 1.5, 0.08, 0.3)
        b = train(-0.42261826, 0.90630779, 0.6, 0.06, 0.18)
        gxs, gzs = node_math(wn, wl, "ADD", a[0], b[0]), node_math(wn, wl, "ADD", a[1], b[1])
        # glTF normal (−gx, 1, −gz) is Blender's (−gx, gz, 1).
        normal = wn.new("ShaderNodeCombineXYZ")
        wl.new(node_math(wn, wl, "MULTIPLY", gxs, -1), normal.inputs["X"])
        wl.new(gzs, normal.inputs["Y"])
        normal.inputs["Z"].default_value = 1
        unit = vector_math(wn, wl, "NORMALIZE", normal.outputs[0])
        colour = palette.get("water")
        lit = hex_to_linear(colour) if colour else (0.2, 0.35, 0.5)
        cel_from_tones(wm, wn, wl, lit, shadow_of(lit, style), style["bandEdge"], hatch, normal=unit)
        water_mesh.materials.append(wm)
        placed.append(water)
    return placed


# The scene's clock, for the water's waves (set per scene).
spec_time = [0.0]


def pose_model(imported, holder, pose):
    """Poses the model's armature so each joint deforms the mesh by the matrix the engine computed
    (glTF model space, columns): Blender deforms by a bone's pose matrix times its rest matrix's
    inverse (armature space), so the pose matrix is that deformation, brought into armature space,
    times the rest matrix. The scene file gives each matrix as 16 numbers, column by column. Parents first, as Blender reads a child's matrix against its parent's pose."""
    to_blender4 = GLTF_TO_BLENDER.to_4x4()
    for rig in (o for o in imported if o.type == "ARMATURE"):
        bpy.context.view_layer.update()
        armature = rig.matrix_world.copy()
        bones = sorted(rig.pose.bones, key=lambda b: len(b.parent_recursive))
        for bone in bones:
            if bone.name not in pose:
                continue
            flat = pose[bone.name]
            deformation = column_matrix([flat[c * 4:c * 4 + 4] for c in range(4)])
            world = holder.matrix_world @ to_blender4 @ deformation @ to_blender4.inverted() @ holder.matrix_world.inverted()
            bone.matrix = armature.inverted() @ world @ armature @ bone.bone.matrix_local
            bpy.context.view_layer.update()


# Replaced materials that glow, and their glow colours (linear): old-style models' (the lizardman's halo) and new-style
# models' (GM3 step 9's rule, render_new_style_glow).
GLOWS = {}
NEW_GLOWS = {}


def material_kind(material):
    """How the Blender shader marks a material (Docs/Renderer-3D.md, "Glow"): "unlit" (glTF unlit, which
    the importer rebuilds around an Emission shader), "emission" (an Emission shader alone: a
    Principled BSDF with a black base and only emission) or "lit"; its base colour and its emission
    (colour times strength), linear."""
    nodes = material.node_tree.nodes
    principled = next((n for n in nodes if n.bl_idname == "ShaderNodeBsdfPrincipled"), None)
    if principled is None:
        emission = next(n for n in nodes if n.bl_idname == "ShaderNodeEmission")
        return "unlit", tuple(emission.inputs["Color"].default_value[:3]), (0, 0, 0)
    base = tuple(principled.inputs["Base Color"].default_value[:3])
    strength = principled.inputs["Emission Strength"].default_value
    emission = tuple(c * strength for c in principled.inputs["Emission Color"].default_value[:3])
    return ("emission" if any(emission) and not any(base) else "lit"), base, emission


def render_glow(scene, placed, folder, name, particles=()):
    """For compose_glow.py: the glowing parts alone in their glow colours over a transparent film, as
    the lizardman's glow render (everything else hidden), and the coverage of the models they belong
    to (their halo goes behind them). Glowing particles join the first as their shapes in their
    colours; they hold no halo back (the engine lays its particles over the halo)."""
    glowing = [objects for objects in placed if any(slot.material in GLOWS for o in objects for slot in getattr(o, "material_slots", []))]
    glowing_particles = [(o, quad) for o, quad in particles if quad["glow"]]
    if not glowing and not glowing_particles:
        return
    mine = {o for o, _ in particles}
    saved = {o: [slot.material for slot in o.material_slots] for o in scene.objects if o.type == "MESH" and o not in mine}
    for o, quad in glowing_particles:
        o.hide_render = False
        o.material_slots[0].material = particle_material(f"{o.name}-glow", quad, (0, 0, 0), glow_only=True)
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    for o in saved:
        lights = [GLOWS.get(m) for m in saved[o]]
        o.hide_render = not any(lights)
        for slot, light in zip(o.material_slots, lights):
            slot.material = flat_material("glow", light) if light else holdout_material()
    scene.render.filepath = os.path.join(folder, f"{name}-glow.png")
    bpy.ops.render.render(write_still=True)
    print("wrote", scene.render.filepath)
    owners = {o for objects in glowing for o in objects}
    for o, _ in glowing_particles:
        o.hide_render = True
    white = flat_material("mask", (1, 1, 1))
    for o in saved:
        o.hide_render = o not in owners
        for slot in o.material_slots:
            slot.material = white
    scene.render.filepath = os.path.join(folder, f"{name}-mask.png")
    bpy.ops.render.render(write_still=True)
    print("wrote", scene.render.filepath)
    hold_by_owner(scene, placed, glowing, saved, folder, name)
    for o, materials in saved.items():
        o.hide_render = False
        for slot, m in zip(o.material_slots, materials):
            slot.material = m
    for o, quad in glowing_particles:
        o.hide_render = True
        o.material_slots[0].material = bpy.data.materials[o.name]
    scene.render.film_transparent = False
    scene.render.image_settings.color_mode = "RGB"


def render_new_style_glow(scene, particles, folder, name):
    """For compose_glow.py, the new-style glow (Docs/Renderer-3D.md, "New-style glow"; GM3-P60, the user's Q28) as GM3
    step 9's glow pass made it (its itemkit.render_glow): every material an emission, a new-style model's glowing one in
    its glow colour and every other black, no lines, over a transparent film, so what lies in front of a glowing part
    holds it out, whatever it is (its own model's other parts, another model, an old-style model or its glow). The
    particles stay out of it, as the engine leaves them out of the glow's source. compose_glow.py blurs it and screens
    it over the view (step 9's compose.py)."""
    if not NEW_GLOWS:
        return
    mine = {o for o, _ in particles}
    saved = {o: [slot.material for slot in o.material_slots] for o in scene.objects if o.type == "MESH" and o not in mine}
    # One for each material, culled as it is (as the engine draws each part again as its 3D pass drew it).
    lights = {}
    for o, materials in saved.items():
        for slot, m in zip(o.material_slots, materials):
            if m not in lights:
                lights[m] = flat_material(f"new-style-glow-{m.name if m else 'none'}", NEW_GLOWS.get(m, (0, 0, 0)))
                lights[m].use_backface_culling = bool(m and m.use_backface_culling)
            slot.material = lights[m]
    freestyle = scene.render.use_freestyle
    scene.render.use_freestyle = False
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.filepath = os.path.join(folder, f"{name}-screen.png")
    bpy.ops.render.render(write_still=True)
    print("wrote", scene.render.filepath)
    for o, materials in saved.items():
        for slot, m in zip(o.material_slots, materials):
            slot.material = m
    scene.render.use_freestyle = freestyle
    scene.render.film_transparent = False
    scene.render.image_settings.color_mode = "RGB"


def id_depth_material(index):
    """Flat: the model's index in red and the view depth (along the camera's axis, as the engine's glow
    owner records -view.z) in green, for float renders."""
    material = bpy.data.materials.new(f"id-depth-{index}")
    nodes = material.node_tree.nodes
    nodes.clear()
    links = material.node_tree.links
    camera = nodes.new("ShaderNodeCameraData")
    combine = nodes.new("ShaderNodeCombineColor")
    combine.inputs[0].default_value = index
    combine.inputs[2].default_value = 0
    links.new(camera.outputs["View Z Depth"], combine.inputs[1])
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 1
    links.new(combine.outputs[0], emission.inputs["Color"])
    output = nodes.new("ShaderNodeOutputMaterial")
    links.new(emission.outputs[0], output.inputs["Surface"])
    return material


def render_float(scene, path):
    """One sample, no filter, a float file: each pixel one surface's values exactly (as the engine's
    per-pixel records), read back as an array (rows top down)."""
    import numpy
    settings = (scene.eevee.taa_render_samples, scene.render.filter_size, scene.render.image_settings.file_format,
                scene.render.image_settings.color_depth, scene.view_settings.view_transform)
    scene.eevee.taa_render_samples = 1
    scene.render.filter_size = 0
    scene.render.image_settings.file_format = "OPEN_EXR"
    scene.render.image_settings.color_depth = "32"
    scene.view_settings.view_transform = "Raw"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    (scene.eevee.taa_render_samples, scene.render.filter_size, scene.render.image_settings.file_format,
     scene.render.image_settings.color_depth, scene.view_settings.view_transform) = settings
    image = bpy.data.images.load(path, check_existing=False)
    w, h = image.size
    pixels = numpy.array(image.pixels[:], dtype=numpy.float64).reshape(h, w, 4)[::-1]
    bpy.data.images.remove(image)
    os.remove(path)
    return pixels


def box_whole(sigma):
    """The engine's box for a Gaussian of this radius (Renderer3D.BoxOf): its whole half width."""
    variance = sigma * sigma / 3
    return int(math.floor((math.sqrt(12 * variance + 1) - 1) / 2))


def hold_by_owner(scene, placed, glowing, saved, folder, name):
    """The engine's rule for which halo reaches a pixel and what hides it (Docs/Renderer-3D.md, "Glow";
    glow_owner.frag, glow_composite.frag; Docs/Scene.md, S7-8): the owner is the nearest glowing pixel's
    model within the halo's reach (one axis, then the other), and the halo is held back behind that model
    (its own coverage) and behind any other model nearer than its glowing part. The mask written before
    (every glowing model's coverage) is that rule when one model glows and nothing is nearer: then it stays
    as it is; otherwise it is written again by the rule."""
    import numpy
    groups = [objects for objects in placed]
    index = {o: k + 1 for k, objects in enumerate(groups) for o in objects}
    glowing_ids = sorted({index[o] for objects in glowing for o in objects if o in index})
    style = SCENE_STYLE[0]
    reach = 3 * (box_whole(style["glowWide"] * style["scale"]) + 1) + 1
    # The glowing parts alone (the glow's source): each pixel's nearest glowing model and its depth.
    for o in saved:
        lights = [GLOWS.get(m) for m in saved[o]]
        o.hide_render = not any(lights) or o not in index
        for slot, light in zip(o.material_slots, lights):
            slot.material = id_depth_material(index.get(o, 0)) if light else holdout_material()
    source = render_float(scene, os.path.join(folder, f"{name}-owner.exr"))
    # Every model's surface: each pixel's model and depth.
    for o in saved:
        o.hide_render = o not in index
        for slot in o.material_slots:
            slot.material = id_depth_material(index.get(o, 0))
    surface = render_float(scene, os.path.join(folder, f"{name}-surface.exr"))
    owner = numpy.where(source[..., 3] > 0.5, numpy.rint(source[..., 0]), 0).astype(int)
    depth = numpy.where(owner > 0, source[..., 1], numpy.inf)
    for axis in (1, 0):
        best_owner, best_depth = owner.copy(), depth.copy()
        for k in range(-reach, reach + 1):
            if k == 0:
                continue
            shifted_owner = numpy.zeros_like(owner)
            shifted_depth = numpy.full_like(depth, numpy.inf)
            if axis == 1:
                if k > 0:
                    shifted_owner[:, :-k], shifted_depth[:, :-k] = owner[:, k:], depth[:, k:]
                else:
                    shifted_owner[:, -k:], shifted_depth[:, -k:] = owner[:, :k], depth[:, :k]
            else:
                if k > 0:
                    shifted_owner[:-k], shifted_depth[:-k] = owner[k:], depth[k:]
                else:
                    shifted_owner[-k:], shifted_depth[-k:] = owner[:k], depth[:k]
            better = shifted_depth < best_depth
            best_owner = numpy.where(better, shifted_owner, best_owner)
            best_depth = numpy.where(better, shifted_depth, best_depth)
        owner, depth = best_owner, best_depth
    seen = numpy.where(surface[..., 3] > 0.5, numpy.rint(surface[..., 0]), 0).astype(int)
    nearer = (owner > 0) & (seen > 0) & (seen != owner) & (surface[..., 1] < depth)
    if len(glowing_ids) <= 1 and not nearer.any():
        return
    union = read_alpha(os.path.join(folder, f"{name}-mask.png"))
    mask = union.copy()
    if len(glowing_ids) > 1:
        # Each glowing model's own coverage (as the union was rendered: white, every part, antialiased).
        white = flat_material("mask", (1, 1, 1))
        for gid in glowing_ids:
            for o in saved:
                o.hide_render = index.get(o) != gid
                for slot in o.material_slots:
                    slot.material = white
            path = os.path.join(folder, f"{name}-mask-{gid}.png")
            scene.render.filepath = path
            bpy.ops.render.render(write_still=True)
            coverage = read_alpha(path)
            os.remove(path)
            mask = numpy.where(owner == gid, coverage, mask)
    mask = numpy.where(nearer, 255, mask)
    write_alpha(os.path.join(folder, f"{name}-mask.png"), mask)
    print("wrote", os.path.join(folder, f"{name}-mask.png"), "(each halo behind its own model and what is nearer)")


def read_alpha(path):
    """A PNG's alpha as 0–255 values (rows top down), read by Blender (its Python has no Pillow)."""
    import numpy
    image = bpy.data.images.load(path, check_existing=False)
    w, h = image.size
    alpha = numpy.rint(numpy.array(image.pixels[:], dtype=numpy.float64).reshape(h, w, 4)[::-1, :, 3] * 255)
    bpy.data.images.remove(image)
    return alpha


def write_alpha(path, alpha):
    """White with this alpha (0–255, rows top down) as an 8-bit RGBA PNG."""
    import numpy
    h, w = alpha.shape
    pixels = numpy.ones((h, w, 4), dtype=numpy.float32)
    pixels[..., 3] = numpy.clip(numpy.rint(alpha), 0, 255) / 255
    image = bpy.data.images.new("mask-out", w, h, alpha=True)
    image.pixels.foreach_set(pixels[::-1].ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


# The scene's style and scale, for the glow's reach (set per scene).
SCENE_STYLE = [None]


def holdout_material():
    holdout = bpy.data.materials.new("holdout")
    nodes = holdout.node_tree.nodes
    nodes.clear()
    hold = nodes.new("ShaderNodeHoldout")
    output = nodes.new("ShaderNodeOutputMaterial")
    holdout.node_tree.links.new(hold.outputs[0], output.inputs["Surface"])
    return holdout


def principled_base_color(material):
    for node in material.node_tree.nodes:
        if node.bl_idname == "ShaderNodeBsdfPrincipled":
            return node.inputs["Base Color"].default_value[:3]
    return material.diffuse_color[:3]


def add_camera(scene, spec):
    """A camera at the position looking at the target, its vertical extent fixed (sensor fit vertical)."""
    data = bpy.data.cameras.new("camera")
    data.sensor_fit = "VERTICAL"
    data.sensor_height = 24
    data.clip_start = spec["near"]
    data.clip_end = spec["far"]
    if spec["projection"] == "orthographic":
        data.type = "ORTHO"
        data.ortho_scale = spec["orthographicHeight"]
    else:
        data.type = "PERSP"
        data.lens = data.sensor_height / (2 * math.tan(math.radians(spec["fieldOfViewDegrees"]) / 2))
    camera = bpy.data.objects.new("camera", data)
    scene.collection.objects.link(camera)
    position = to_blender(spec["position"])
    forward = (to_blender(spec["target"]) - position).normalized()
    right = forward.cross(to_blender(spec["up"])).normalized()
    up = right.cross(forward)
    # A Blender camera looks down its local −Z with +Y up.
    rotation = Matrix((right, up, -forward)).transposed().to_4x4()
    camera.matrix_world = Matrix.Translation(position) @ rotation
    scene.camera = camera


def particle_material(name, quad, ink, glow_only=False):
    """A particle's look (Docs/Renderer-3D.md, "Particles") as particle.frag draws it, but per sample:
    the shape's signed distance from its edge in metres (from the quad's UV), inside below 0 (a puff
    fading over its outer part), the ink line within half its width of the edge; the ink over the
    colour, both times the opacity, as emission blended over what's behind (EEVEE sorts blended
    objects by their origin, the particle's centre). For the glow's render, the shape alone in its
    colour."""
    material = bpy.data.materials.new(name)
    material.surface_render_method = "BLENDED"
    nodes = material.node_tree.nodes
    nodes.clear()
    links = material.node_tree.links

    def m(operation, a, b=None, c=None):
        return node_math(nodes, links, operation, a, b, c)

    def length(a, b):
        return m("SQRT", m("ADD", m("MULTIPLY", a, a), m("MULTIPLY", b, b)))

    coords = nodes.new("ShaderNodeTexCoord")
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coords.outputs["UV"], split.inputs[0])
    x = m("MULTIPLY", m("SUBTRACT", split.outputs["X"], 0.5), 2 * quad["halfU"])
    y = m("MULTIPLY", m("SUBTRACT", split.outputs["Y"], 0.5), 2 * quad["halfV"])
    r = length(x, y)
    p0, p1, shape = quad["p0"], quad["p1"], quad["shape"]
    fade = None
    if shape == 1:  # ring
        d = m("SUBTRACT", m("ABSOLUTE", m("SUBTRACT", r, (p0 + p1) / 2)), (p0 - p1) / 2)
    elif shape == 2:  # spark: a capsule along U
        d = m("SUBTRACT", length(m("MAXIMUM", m("SUBTRACT", m("ABSOLUTE", x), p0), 0), y), p1)
    elif shape == 3:  # puff
        d = m("SUBTRACT", r, p0)
        t = m("MINIMUM", m("MAXIMUM", m("DIVIDE", m("SUBTRACT", r, p1), max(p0 - p1, 1e-9)), 0), 1)
        fade = m("SUBTRACT", 1, m("MULTIPLY", m("MULTIPLY", t, t), m("SUBTRACT", 3, m("MULTIPLY", t, 2))))
    elif shape == 4:  # shard: a rhombus (Inigo Quilez's sdRhombus)
        ax, ay = m("ABSOLUTE", x), m("ABSOLUTE", y)
        bx, by = p0, p1
        across = m("SUBTRACT", m("MULTIPLY", m("SUBTRACT", bx, m("MULTIPLY", ax, 2)), bx), m("MULTIPLY", m("SUBTRACT", by, m("MULTIPLY", ay, 2)), by))
        h = m("MINIMUM", m("MAXIMUM", m("DIVIDE", across, bx * bx + by * by), -1), 1)
        qx = m("SUBTRACT", ax, m("MULTIPLY", m("SUBTRACT", 1, h), 0.5 * bx))
        qy = m("SUBTRACT", ay, m("MULTIPLY", m("ADD", 1, h), 0.5 * by))
        side = m("SIGN", m("SUBTRACT", m("ADD", m("MULTIPLY", ax, by), m("MULTIPLY", ay, bx)), bx * by))
        d = m("MULTIPLY", length(qx, qy), side)
    else:  # disc
        d = m("SUBTRACT", r, p0)
    pixels = m("DIVIDE", d, quad["pixel"])
    inside = m("LESS_THAN", pixels, 0)
    shape_alpha = m("MULTIPLY", inside if fade is None else m("MULTIPLY", inside, fade), quad["opacity"])
    colour = tuple(quad["color"])
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Strength"].default_value = 1
    if quad["outline"] > 0 and not glow_only:
        on_line = m("LESS_THAN", m("ABSOLUTE", pixels), quad["outline"] / 2)
        alpha = m("ADD", m("MULTIPLY", on_line, quad["opacity"]), m("MULTIPLY", m("SUBTRACT", 1, on_line), shape_alpha))
        towards_ink = vector_math(nodes, links, "SCALE", tuple(i - c for i, c in zip(ink, colour)), scale=on_line)
        links.new(vector_math(nodes, links, "ADD", towards_ink, colour), emission.inputs["Color"])
    else:
        alpha = shape_alpha
        emission.inputs["Color"].default_value = (*colour, 1)
    transparent = nodes.new("ShaderNodeBsdfTransparent")
    mixer = nodes.new("ShaderNodeMixShader")
    links.new(alpha, mixer.inputs["Fac"])
    links.new(transparent.outputs[0], mixer.inputs[1])
    links.new(emission.outputs["Emission"], mixer.inputs[2])
    output = nodes.new("ShaderNodeOutputMaterial")
    links.new(mixer.outputs[0], output.inputs["Surface"])
    return material


def add_particles(scene, quads, ink):
    """Each particle as the engine draws it (the scene file's ParticleQuads): a quad facing the camera,
    its object at the particle's centre, UVs across it, its look in nodes. Hidden until wanted."""
    placed = []
    for index, quad in enumerate(quads):
        centre = Vector(quad["centre"])
        u, v = Vector(quad["axisU"]) * quad["halfU"], Vector(quad["axisV"]) * quad["halfV"]
        origin = to_blender(centre)
        mesh = bpy.data.meshes.new(f"particle{index}")
        mesh.from_pydata([tuple(to_blender(c) - origin) for c in (centre - u - v, centre + u - v, centre + u + v, centre - u + v)], [], [(0, 1, 2, 3)])
        layer = mesh.uv_layers.new(name="UVMap")
        for loop, corner in zip(layer.data, ((0, 0), (1, 0), (1, 1), (0, 1))):
            loop.uv = corner
        mesh.materials.append(particle_material(f"particle{index}", quad, ink))
        obj = bpy.data.objects.new(f"particle{index}", mesh)
        obj.location = origin
        obj.hide_render = True
        scene.collection.objects.link(obj)
        placed.append((obj, quad))
    return placed


def render_particles(scene, particles, folder, name):
    """For compose_glow.py: the particles alone over a transparent film, everything else held out (so
    what's in front still hides them), to be laid over the view after the glow, as the engine lays
    its particle layer over everything."""
    mine = {o for o, _ in particles}
    others = [o for o in scene.objects if o.type == "MESH" and o not in mine]
    saved = {o: [slot.material for slot in o.material_slots] for o in others}
    holdout = holdout_material()
    for o in others:
        if not o.material_slots:
            o.data.materials.append(holdout)
        for slot in o.material_slots:
            slot.material = holdout
    for o in mine:
        o.hide_render = False
    scene.render.film_transparent = True
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.filepath = os.path.join(folder, f"{name}-particles.png")
    bpy.ops.render.render(write_still=True)
    print("wrote", scene.render.filepath)
    for o, materials in saved.items():
        for slot, material in zip(o.material_slots, materials):
            slot.material = material
    for o in mine:
        o.hide_render = True
    scene.render.film_transparent = False
    scene.render.image_settings.color_mode = "RGB"


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    scenes_path, output, glow_folder = argv[0], argv[1], argv[2]
    os.makedirs(glow_folder, exist_ok=True)
    with open(scenes_path) as f:
        data = json.load(f)
    # --by-group among the names: each scene drawn a group at a time (render_by_group).
    by_group = "--by-group" in argv[3:]
    only = {name for name in argv[3:] if name != "--by-group"}
    scene = bpy.context.scene
    for spec in data["scenes"]:
        if only and spec["name"] not in only:
            continue
        (render_by_group if by_group else render_spec)(scene, spec, data, scenes_path, output, glow_folder)


def passes_of(spec):
    """A scene's passes for render_by_group: none of its models (the background alone), then each group's models (a model
    without a group a pass of its own), in the order they first appear."""
    groups = {}
    for index, model in enumerate(spec.get("models", [])):
        groups.setdefault(model.get("group") or f"#{index}", []).append(model)
    return [[]] + list(groups.values())


def render_by_group(scene, spec, data, scenes_path, output, glow_folder):
    """A scene of models alone (a sheet of items or figures, GarmentReferenceTests') drawn a group at a time, so Blender
    holds one group's models at a time and its memory is one group's (a clothing sheet's ten figures took 9 to 16 GB at
    once; GM3 step 18, batch 2c, the manager's choice of 2026-12-19): each pass the scene with only that group's models,
    the same camera, sun, style and size, its files (render_spec's: the view, the lines, the glow's) into
    <glow folder>/passes/<scene>/<pass>/; the first pass is the background alone. compose_glow.py lays them together into
    the scene's own files (each pixel from the pass that drew something there; two passes drawing one pixel differently
    is an error) before it lays the glow's halo: the groups' figures don't overlap on a sheet, so it is the scene drawn
    at once."""
    if spec.get("objects") or spec.get("terrain") or spec.get("particles"):
        raise ValueError(f"{spec['name']}: only a scene of models alone is drawn a group at a time")
    root = os.path.join(glow_folder, "passes", spec["name"])
    shutil.rmtree(root, ignore_errors=True)
    for part in ("glow", "mask", "particles", "screen"):
        stale = os.path.join(glow_folder, f"{spec['name']}-{part}.png")
        if os.path.exists(stale):
            os.remove(stale)
    passes = passes_of(spec)
    for index, models in enumerate(passes):
        into = os.path.join(root, f"{index:03d}")
        os.makedirs(into)
        render_spec(scene, dict(spec, models=models), data, scenes_path, into, into)
        # (what the pass imported let go before the next: the importer's actions too, which reset leaves)
        reset()
        for action in list(bpy.data.actions):
            bpy.data.actions.remove(action)
        bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
    print("wrote", root, f"({len(passes)} passes: compose_glow.py lays them together)")


def render_spec(scene, spec, data, scenes_path, output, glow_folder):
    """A scene drawn (the view into <output>/r3d-<scene>.png, its lines into -ink.png when it has models, the glow's parts
    into <glow folder>): the models in the scene file's folder (data's modelFolder, beside scenes_path)."""
    reset()
    setup_render(scene, spec)
    setup_world(scene, spec["background"])
    add_camera(scene, spec["camera"])
    # Only scenery receives shadows, and new-style models their own (Docs/Renderer-3D.md, "Own shadows"); the rest
    # is lit by Lambert's law alone (Docs/Renderer-3D.md, "Shadows").
    new_style = any(m.get("tones") is not None for m in spec.get("models", []))
    shadows = any(m.get("scenery") for m in spec.get("models", [])) or bool(spec.get("terrain")) or new_style
    if spec.get("sun"):
        add_sun(scene, spec["sun"], shadows, fine=new_style)
    SCENE_SUN[0] = spec.get("sun")
    unshadowed = (to_blender(spec["sun"]["direction"]).normalized(), spec["sun"]["strength"]) if shadows else None
    for index, obj in enumerate(spec["objects"]):
        add_object(scene, index, data["shapes"][obj["shape"]], obj)
    models = os.path.normpath(os.path.join(os.path.dirname(scenes_path), data["modelFolder"]))
    # A model's own palette ("palette") instead of the scene's: figures of one rig in different colours.
    placed = [(add_model_objects if model.get("objects") else add_model)(scene, os.path.join(models, model["file"]), model, model.get("palette") or spec.get("palette", {}),
              spec.get("shadows", {}), spec["style"], None if model.get("scenery") else unshadowed, spec.get("scale", 1))
              for model in spec.get("models", [])]
    # Models of one group (a character with its gear, Docs/Animation.md) are one model for the
    # glow's mask and the ink's outline; a model in objects mode is one per top-level object.
    grouped, groups, instanced = [], {}, []
    # The new-style models' objects (by name: baking joins and renames), for the lines where their materials meet.
    new_style_names = {o.name for model, objects in zip(spec.get("models", []), placed) if model.get("tones") is not None
                       for o in (objects if not model.get("objects") else [o for group in objects for o in group])}
    for model, objects in zip(spec.get("models", []), placed):
        if model.get("objects"):
            grouped.extend(objects)
            instanced.extend(objects)
        elif model.get("group"):
            if model["group"] not in groups:
                groups[model["group"]] = []
                grouped.append(groups[model["group"]])
            groups[model["group"]].extend(objects)
        else:
            grouped.append(objects)
    placed = grouped
    spec_time[0] = spec.get("time", 0)
    SCENE_STYLE[0] = dict(spec["style"], scale=spec.get("scale", 1))
    if spec.get("terrain"):
        seen = world_to_camera_view(scene, scene.camera, to_blender(spec["terrain"]["translation"]))
        width, height = scene.render.resolution_x, scene.render.resolution_y
        hatch = {
            "size": (width, height), "anchor": (seen.x * width, (1 - seen.y) * height),
            "spacing": spec["style"]["hatchSpacing"] * spec.get("scale", 1), "width": spec["style"]["hatchWidth"] * spec.get("scale", 1),
            "angle": spec["style"]["hatchAngle"], "ink": spec["style"]["hatchInk"], "inkColour": hex_to_linear(spec["style"]["ink"]),
        }
        terrain_folder = os.path.normpath(os.path.join(os.path.dirname(scenes_path), data["terrainFolder"]))
        placed.append(add_terrain(scene, spec["terrain"], terrain_folder, spec.get("palette", {}), spec["style"], hatch))
    particles = add_particles(scene, spec.get("particles", []), hex_to_linear(spec["style"]["ink"]))
    scene.render.filepath = os.path.join(output, f"r3d-{spec['name']}.png")
    bpy.ops.render.render(write_still=True)
    print("wrote", scene.render.filepath)
    stale = [os.path.join(glow_folder, f"{spec['name']}-{part}.png") for part in ("glow", "mask", "particles", "screen")]
    for path in stale:
        if os.path.exists(path):
            os.remove(path)
    render_glow(scene, placed, glow_folder, spec["name"], particles)
    render_new_style_glow(scene, particles, glow_folder, spec["name"])
    if particles:
        render_particles(scene, particles, glow_folder, spec["name"])
    if placed:
        # Baking joins and converts meshes, which loses their imported normals: only after the
        # shading render (Freestyle works from face normals).
        noink = bpy.data.collections.get("noink") or bpy.data.collections.new("noink")
        if noink.name not in scene.collection.children:
            scene.collection.children.link(noink)
        newstyle = None
        if new_style_names:
            newstyle = bpy.data.collections.get("newstyle") or bpy.data.collections.new("newstyle")
            if newstyle.name not in scene.collection.children:
                scene.collection.children.link(newstyle)
        for objects in placed:
            if any(objects is group for group in instanced):
                flatten_transforms(objects)
            names = [o.name for o in objects if o.type == "MESH"]
            bake_model(objects, noink)
            if newstyle is not None and any(name in new_style_names for name in names):
                # Only what the view shows: not the importer's hidden bone shape (bake_model), which linked here would show.
                for name in names:
                    if name in bpy.data.objects and bpy.data.objects[name].visible_get() and name not in noink.objects and name not in newstyle.objects:
                        newstyle.objects.link(bpy.data.objects[name])
        setup_ink(scene, spec["style"], noink, newstyle)
        render_ink(scene, os.path.join(output, f"r3d-{spec['name']}-ink.png"))


# Run as Blender's script (make-blender-references.sh); imported, its look is another script's (the humanoid family's
# render.py, GM2 step 3a), which calls main() on a scene file of its own.
if __name__ == "__main__":
    main()
