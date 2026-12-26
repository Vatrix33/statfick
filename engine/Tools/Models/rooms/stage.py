# The rooms' stage (GM6 step C1): the materials, the camera, the lamps and what Blender is asked for. It does not make the picture: it
# makes what the picture is painted from (paint.py), once for each hour of the day, whose scene is its own (GM6-164). Cycles gives, for each point of the picture:
#   lit, shade   the material's own colour in the light and in the shadow (GP-11's two tones), with its painted grain, unlit by anything
#   light-<g>    how much light each group of lamps throws there (the sun, the fire, the lanterns ... each apart), on white
#   aux          what it is: r it glows by itself, g a figure (1) or out of doors (0.5), b how much it shines
#   place, turn  where it is and which way it faces
#   line-*       the same place, facing and the numbers of object, part and material at twice the size and without softened edges: the ink
# So an hour's light is a mixing of lamps in paint.py, seconds; Blender runs once a scene.
import math
import os
import struct

import bpy
import numpy as np
from mathutils import Vector

from kit import kit2

WIDTH, HEIGHT = 1280, 900             # the room's picture as the shop window measures it (Survey/towns-trade.md, part 8)
LONG = 1460                           # the lens, in those pixels: a thing 1 m wide and 1460 pixels' distance ... one metre away is so wide
EYE = 1.42                            # the eye's height
VANISH = (690, 232)                   # where the lines into the room meet: every standing person's face lies by this height


def spot(x, y, depth):
    """The point of the room that stands at (x, y) of the 1280 x 900 picture, `depth` metres from the eye."""
    return Vector(((x - VANISH[0]) * depth / LONG, depth, EYE - (y - VANISH[1]) * depth / LONG))


def seen(p):
    """Where a point of the room stands in the picture."""
    return VANISH[0] + p[0] * LONG / p[1], VANISH[1] + (EYE - p[2]) * LONG / p[1]


def clear():
    for collection in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.armatures,
                       bpy.data.images):
        for block in list(collection):
            collection.remove(block)


def camera():
    data = bpy.data.cameras.new("eye")
    data.sensor_width = 36
    data.lens = 36 * LONG / WIDTH
    data.shift_x = (WIDTH / 2 - VANISH[0]) / WIDTH
    data.shift_y = (VANISH[1] - HEIGHT / 2) / WIDTH
    data.clip_start, data.clip_end = 0.1, 2000
    obj = bpy.data.objects.new("eye", data)
    obj.location = (0, 0, EYE)
    obj.rotation_euler = (math.pi / 2, 0, 0)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.scene.camera = obj
    return obj


class Nodes:
    """A material's nodes, named by what they do."""

    def __init__(self, tree):
        self.tree, self.nodes, self.links = tree, tree.nodes, tree.links

    def add(self, kind, **inputs):
        node = self.nodes.new(kind)
        for name, value in inputs.items():
            self.put(node, name, value)
        return node

    def put(self, node, name, value):
        socket = node.inputs[int(name[1:])] if name[0] == "i" and name[1:].isdigit() else node.inputs[name]
        if hasattr(value, "links"):
            self.links.new(value, socket)
        else:
            socket.default_value = value

    def math(self, operation, a, b=None, c=None):
        node = self.nodes.new("ShaderNodeMath")
        node.operation = operation
        for i, value in enumerate((a, b, c)):
            if value is not None:
                self.put(node, f"i{i}", value)
        return node.outputs[0]

    def mix(self, factor, a, b, blend="MIX"):
        node = self.nodes.new("ShaderNodeMix")
        node.data_type, node.blend_type = "RGBA", blend
        for index, value in ((0, factor), (6, a), (7, b)):
            self.put(node, f"i{index}", value)
        return node.outputs[2]

    def attribute(self, name):
        node = self.nodes.new("ShaderNodeAttribute")
        node.attribute_type, node.attribute_name = "GEOMETRY", name
        return node

    def noise(self, vector, seed, scale, detail=2.0, rough=0.5):
        node = self.nodes.new("ShaderNodeTexNoise")
        node.noise_dimensions = "4D"
        for name, value in (("Vector", vector), ("W", seed), ("Scale", scale), ("Detail", detail), ("Roughness", rough)):
            self.put(node, name, value)
        return node.outputs[0]

    def step(self, value, low, high):
        """0 under low, 1 over high, smooth between: a brush's edge."""
        node = self.nodes.new("ShaderNodeMapRange")
        node.interpolation_type = "SMOOTHSTEP"
        for index, given in enumerate((value, low, high, 0.0, 1.0)):
            self.put(node, f"i{index}", given)
        return node.outputs[0]

    def scaled(self, vector, by):
        node = self.nodes.new("ShaderNodeVectorMath")
        node.operation = "MULTIPLY"
        self.put(node, "i0", vector)
        self.put(node, "i1", by)
        return node.outputs[0]


def rgba(colour):
    return (*kit2.hexc(colour), 1.0)


def material(name, lit, shade, kind="plain", mark=None, mark_shade=None, figure=0.0, gloss=0.0, glow=0.0, number=None, picture=None,
             strength=1.0, grain=1.0, other=None, worn=None):
    """A material by its two tones. `kind`: how it is painted (plain, wood, stone, plaster, earth, metal, thatch); `mark`, `mark_shade`:
    the grain's or the stains' tone in light and shadow. `picture`: a face's picture, laid on by the corner coordinates. `other`: (share, its
    two tones): so many of the parts (a wall's stones) are of another stone. `worn`: the two tones a timber shows where its edges are worn
    (the parts `kit.timber` makes lighter)."""
    made = bpy.data.materials.new(name)
    made.use_backface_culling = False
    n = Nodes(made.node_tree)
    n.nodes.clear()
    part = n.attribute("part").outputs["Fac"]
    tint = n.attribute("tint").outputs["Fac"]
    seed = n.math("MULTIPLY", part, 7.31)
    where = n.nodes.new("ShaderNodeNewGeometry").outputs["Position"]
    grain_at = n.nodes.new("ShaderNodeUVMap")
    grain_at.uv_map = "grain"
    grain_at = grain_at.outputs[0]
    marked, wash = 0.0, 0.0                                       # where the darker brush went, and the slow change under it
    if kind == "wood":
        long_ = n.noise(n.scaled(grain_at, (1.6 * grain, 34 * grain, 0)), seed, 1.0, 3.0, 0.55)
        fine = n.noise(n.scaled(grain_at, (3.5 * grain, 90 * grain, 0)), seed, 1.0, 2.0)
        marked = n.math("MAXIMUM", n.step(long_, 0.56, 0.62), n.math("MULTIPLY", n.step(fine, 0.60, 0.68), 0.6))
        wash = n.step(n.noise(n.scaled(grain_at, (0.8, 6, 0)), seed, 1.0, 1.0), 0.35, 0.65)
    elif kind == "stone":
        big = n.noise(where, seed, 7.0 * grain, 3.0, 0.6)
        specks = n.noise(where, seed, 46.0 * grain, 2.0)
        marked = n.math("MAXIMUM", n.math("MULTIPLY", n.step(big, 0.54, 0.60), 0.75), n.step(specks, 0.66, 0.70))
        wash = n.step(n.noise(where, seed, 2.6, 1.0), 0.35, 0.65)
    elif kind == "plaster":
        cloud = n.noise(where, 3.0, 1.15 * grain, 5.0, 0.62)
        specks = n.noise(where, 9.0, 24.0 * grain, 3.0, 0.7)
        marked = n.math("MAXIMUM", n.step(cloud, 0.54, 0.66), n.math("MULTIPLY", n.step(specks, 0.62, 0.70), 0.35))
        wash = n.step(n.noise(where, 5.0, 0.55, 2.0), 0.35, 0.65)
    elif kind == "earth":
        lain = n.scaled(where, (0.7, 1.4, 1.0))
        big = n.noise(lain, 2.0, 1.5 * grain, 5.0, 0.62)
        scuffs = n.noise(n.scaled(where, (2.0, 9.0, 1.0)), 4.0, 1.6 * grain, 4.0, 0.7)
        marked = n.math("MAXIMUM", n.math("MULTIPLY", n.step(big, 0.52, 0.60), 0.6), n.step(scuffs, 0.60, 0.66))
        wash = n.step(n.noise(lain, 7.0, 0.5, 2.0), 0.35, 0.65)
    elif kind == "metal":
        blot = n.noise(where, seed, 15.0 * grain, 4.0, 0.7)
        marked = n.math("MULTIPLY", n.step(blot, 0.52, 0.60), 0.7)
        wash = n.step(n.noise(where, seed, 5.0, 1.0), 0.35, 0.65)
    marked = n.math("MULTIPLY", marked, strength)
    second_tones = []                                             # what lies over the grain: (where, its tone in the light, in the shadow)
    if other:
        dice = n.nodes.new("ShaderNodeTexWhiteNoise")
        dice.noise_dimensions = "1D"
        n.put(dice, "W", seed)
        second_tones.append((n.math("MULTIPLY", n.math("LESS_THAN", dice.outputs["Value"], other[0]), 0.9), *other[1:]))
    if worn:
        second_tones.append((n.step(tint, 0.10, 0.17), *worn))
    tone = n.math("ADD", n.math("ADD", tint, 1.0), n.math("MULTIPLY", n.math("ADD", wash, -0.5), 0.16 * strength if kind != "plain" else 0.0))
    for aov, base, second in (("lit", lit, mark or shade), ("shade", shade, mark_shade or shade)):
        colour = rgba(base)
        if picture:
            image = n.nodes.new("ShaderNodeTexImage")
            image.image = bpy.data.images.load(picture, check_existing=True)
            image.interpolation, image.extension = "Cubic", "EXTEND"
            n.links.new(grain_at, image.inputs["Vector"])
            # Behind the face the head is the plain skin (its corners lie outside the picture there).
            parts = n.nodes.new("ShaderNodeSeparateXYZ")
            n.links.new(grain_at, parts.inputs[0])
            plain = n.math("LESS_THAN", parts.outputs[0], -1.0)
            colour = n.mix(plain, image.outputs[0], rgba(lit))
            if aov == "shade":
                colour = n.mix(1.0, colour, rgba(shade), "MULTIPLY")
        if kind != "plain":
            colour = n.mix(marked, colour, rgba(second))
        for there, in_light, in_shade in second_tones:
            colour = n.mix(there, colour, rgba(in_light if aov == "lit" else in_shade))
        scale = n.nodes.new("ShaderNodeCombineXYZ")
        for i in range(3):
            n.put(scale, f"i{i}", tone)
        colour = n.mix(1.0, colour, scale.outputs[0], "MULTIPLY")
        out = n.nodes.new("ShaderNodeOutputAOV")
        out.aov_name = aov
        n.put(out, "i0", colour)
    out = n.nodes.new("ShaderNodeOutputAOV")
    out.aov_name = "aux"
    out.inputs[0].default_value = (glow, figure, gloss, 1)
    numbers = n.nodes.new("ShaderNodeCombineXYZ")
    n.put(numbers, "i0", n.nodes.new("ShaderNodeObjectInfo").outputs["Object Index"])
    n.put(numbers, "i1", part)
    made["number"] = number if number is not None else len(bpy.data.materials)
    n.put(numbers, "i2", float(made["number"]))
    out = n.nodes.new("ShaderNodeOutputAOV")
    out.aov_name = "numbers"
    n.put(out, "i0", numbers.outputs[0])
    # What the lamps see: one grey, so that their light can be read back; a thing that glows takes no light.
    diffuse = n.nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs[0].default_value = (0, 0, 0, 1) if glow >= 1 else (GREY, GREY, GREY, 1)
    end = n.nodes.new("ShaderNodeOutputMaterial")
    n.links.new(diffuse.outputs[0], end.inputs[0])
    return made


GREY = 0.5


def lamp(group, kind, at, power, toward=None, **settings):
    """A lamp of a group; `toward`: a point it looks at. The groups are the painter's to tint and to switch off."""
    data = bpy.data.lights.new(group, kind)
    data.energy = power
    for name, value in settings.items():
        setattr(data, name, value)
    obj = bpy.data.objects.new(group, data)
    obj.location = at
    if toward is not None:
        obj.rotation_euler = (Vector(toward) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    layer = bpy.context.view_layer
    if group not in layer.lightgroups:
        layer.lightgroups.add(name=group)
    obj.lightgroup = group
    bpy.context.scene.collection.objects.link(obj)
    return obj


def sun(group, way, power, angle):
    """A sun (or the moon) whose light runs along `way`."""
    obj = lamp(group, "SUN", (0, 0, 10), power, angle=math.radians(angle))
    obj.rotation_euler = Vector(way).to_track_quat("-Z", "Y").to_euler()
    return obj


def read_exr(path):
    """A picture Blender wrote as an unpacked EXR: (height, width, channels), its channels as r g b a or x y z."""
    with open(path, "rb") as file:
        data = file.read()
    at, p = {}, 8
    while data[p]:
        end = data.index(b"\0", p)
        name = data[p:end].decode()
        p = data.index(b"\0", end + 1) + 1
        size = struct.unpack_from("<i", data, p)[0]
        at[name] = data[p + 4:p + 4 + size]
        p += 4 + size
    p += 1
    x0, y0, x1, y1 = struct.unpack("<4i", at["dataWindow"])
    width, height = x1 - x0 + 1, y1 - y0 + 1
    if at["compression"][0] != 0:
        raise ValueError(f"{path}: packed")
    channels, table, q = [], at["channels"], 0
    while table[q]:
        end = table.index(b"\0", q)
        channels.append((table[q:end].decode().split(".")[-1], struct.unpack_from("<i", table, end + 1)[0]))
        q = end + 17
    first = struct.unpack_from("<Q", data, p)[0]
    sizes = [2 if kind == 1 else 4 for _, kind in channels]
    rows = np.frombuffer(data, np.uint8, (8 + width * sum(sizes)) * height, first).reshape(height, -1)
    out, q = {}, 8
    for (name, kind), size in zip(channels, sizes):
        out[name] = rows[:, q:q + width * size].copy().view({0: "<u4", 1: "<f2", 2: "<f4"}[kind])
        q += width * size
    order = [k for k in "RGBXYZVA" if k in out]
    return np.stack([out[k] for k in order], -1)


def spread(mask, by):
    """A mask grown by some pixels (or, `by` below 0, shrunk)."""
    mask = ~mask if by < 0 else mask
    for _ in range(abs(by)):
        grown = mask.copy()
        for axis in (0, 1):
            a, b = [slice(None)] * 2, [slice(None)] * 2
            a[axis], b[axis] = slice(None, -1), slice(1, None)
            grown[tuple(a)] |= mask[tuple(b)]
            grown[tuple(b)] |= mask[tuple(a)]
        mask = grown
    return ~mask if by < 0 else mask


def abroad(folder, after):
    """Where the country is seen, in these passes or in those of `after`: a mask, and the rectangle (x0, y0, x1, y1) round it, in pixels."""
    seen_ = False
    for passes in (folder, after):
        cover = np.load(os.path.join(passes, "alpha.npy"))[..., 0].astype(np.float32)
        kind = np.load(os.path.join(passes, "aux.npy"))[..., 1].astype(np.float32) / np.maximum(cover, 1e-3)
        seen_ = seen_ | (np.abs(kind - 0.5) < 0.03) | (cover < 0.97)
    seen_ = spread(spread(seen_, -2), 6) & spread(seen_, 3)               # without the odd pixel on a person's edge
    if not seen_.any():
        return None, None
    ys, xs = np.nonzero(seen_)
    x0, x1, y0, y1 = xs.min() - 8, xs.max() + 9, ys.min() - 8, ys.max() + 9
    return seen_, (max(int(x0), 0), max(int(y0), 0), min(int(x1), seen_.shape[1]), min(int(y1), seen_.shape[0]))


def render(folder, size, samples, parts=("light", "lines"), after=None):
    """The room's passes into `folder`, for a picture `size` times 1280 x 900. `parts`: "light" (the things' tones, the light on them, where
    they lie), "lines" (what the ink is drawn from), "tones" (just the things' two tones: another region's, the rest being the same room's),
    "country" (with "tones", for a region with a country of its own: the light and the lines out of doors anew, laid into those of `after`)."""
    os.makedirs(folder, exist_ok=True)
    scene, layer = bpy.context.scene, bpy.context.view_layer
    scene.render.engine = "CYCLES"
    cycles = scene.cycles
    cycles.device = "CPU"
    cycles.use_adaptive_sampling = False
    cycles.max_bounces = cycles.diffuse_bounces = 3
    cycles.glossy_bounces = cycles.transmission_bounces = cycles.volume_bounces = 0
    cycles.sample_clamp_indirect = 4.0
    cycles.seed = 1
    cycles.pixel_filter_type = "BLACKMAN_HARRIS"
    cycles.filter_width = 1.5
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    world.node_tree.nodes.clear()
    for name in ("lit", "shade", "aux", "numbers"):
        if name not in layer.aovs:
            aov = layer.aovs.add()
            aov.name, aov.type = name, "COLOR"
    layer.use_pass_normal = layer.use_pass_position = True
    groups = [g.name for g in layer.lightgroups]
    scene.render.resolution_percentage = 100

    tree = bpy.data.node_groups.new("passes", "CompositorNodeTree")
    scene.compositing_node_group = tree
    scene.render.use_compositing = True

    def shot(wanted, width, height, count, line, within=None, mask=None):
        """`within`: only this rectangle (in pixels), and of it only where `mask` says so; the rest is `after`'s."""
        render_ = scene.render
        render_.use_border = render_.use_crop_to_border = within is not None
        if within:
            x0, y0, x1, y1 = within
            render_.border_min_x, render_.border_max_x = (x0 + 0.25) / width, (x1 + 0.25) / width
            render_.border_min_y, render_.border_max_y = (height - y1 + 0.25) / height, (height - y0 + 0.25) / height
        tree.nodes.clear()
        layers = tree.nodes.new("CompositorNodeRLayers")
        out = tree.nodes.new("CompositorNodeOutputFile")
        out.directory, out.file_name = folder, ""
        out.format.media_type = "IMAGE"
        out.format.file_format, out.format.color_depth, out.format.exr_codec = "OPEN_EXR", "32", "NONE"
        for name, source in wanted:
            socket = layers.outputs[source]
            if name.startswith("light-"):
                smooth = tree.nodes.new("CompositorNodeDenoise")
                tree.links.new(socket, smooth.inputs["Image"])
                tree.links.new(layers.outputs["Normal"], smooth.inputs["Normal"])
                socket = smooth.outputs[0]
            out.file_output_items.new({"VALUE": "FLOAT", "RGBA": "RGBA", "VECTOR": "VECTOR"}[socket.type], name)
            tree.links.new(socket, out.inputs[name])
        scene.render.resolution_x, scene.render.resolution_y = width, height
        cycles.samples = count
        cycles.use_denoising = False
        cycles.pixel_filter_type = "BOX" if line else "BLACKMAN_HARRIS"
        cycles.filter_width = 0.01 if line else 1.5
        bpy.ops.render.render()
        for name, _ in wanted:
            path = os.path.join(folder, name + ".exr")
            picture = read_exr(path)
            os.remove(path)
            if name.startswith("light-"):
                picture = picture[..., 0] / GREY                  # white lamps on grey: one number, how much light
            elif name == "lit":
                pass                                              # with its alpha: nothing there, the sky shows
            elif name == "line-turn":
                picture = picture[..., :3]
            else:
                picture = picture[..., :3]
            picture = picture.astype(np.float16 if name not in ("line-numbers",) else np.float32)
            path = os.path.join(folder, name + ".npy")
            if within:
                whole = np.load(os.path.join(after, name + ".npy"))
                x0, y0, x1, y1 = within
                if picture.shape[:2] != (y1 - y0, x1 - x0):
                    raise ValueError(f"{name}: {picture.shape[1]} x {picture.shape[0]} pixels, asked for {x1 - x0} x {y1 - y0}")
                there = mask[y0:y1, x0:x1]
                whole[y0:y1, x0:x1][there] = picture[there]
                picture = whole
            if os.path.islink(path):                              # another region's pass: this one's own takes the link's place
                os.remove(path)
            np.save(path, picture)

    lamps = [o for o in scene.objects if o.type == "LIGHT"]
    tones = [("lit", "lit"), ("alpha", "Alpha"), ("shade", "shade"), ("aux", "aux")]
    lit_ = [("place", "Position"), ("turn", "Normal")] + [("light-" + g, "Combined_" + g) for g in groups]
    width, height = round(WIDTH * size), round(HEIGHT * size)
    if "light" in parts:
        shot(tones + lit_, width, height, samples, False)

    def lamps_on(on):
        for obj in lamps:
            obj.hide_render = not on
        cycles.max_bounces = 3 if on else 0
    lamps_on(False)
    if "tones" in parts:
        shot(tones, width, height, samples, False)
    within = mask = None
    if "country" in parts:
        mask, within = abroad(folder, after)
        if within:
            lamps_on(True)
            shot(lit_, width, height, samples, False, within, mask)
            lamps_on(False)
            mask = np.repeat(np.repeat(mask, 2, 0), 2, 1)
            within = tuple(2 * v for v in within)
    if "lines" not in parts and not within:
        return
    # Four times the pixels: only what this shot writes is kept in memory (at size 2 the lamps' passes alone would be 2 GB).
    for name in groups:
        layer.lightgroups.remove(layer.lightgroups[name])
    for name in ("lit", "shade", "aux"):
        layer.aovs.remove(layer.aovs[name])
    shot([("line-place", "Position"), ("line-turn", "Normal"), ("line-numbers", "numbers")], width * 2, height * 2, 1, True, within, mask)


def burning():
    """What burns, as (thing's number, material's number): the parts painted "flame-..." or "fire. ...", but for those of a thing that only glows
    (named "...glow" or "embers"). moves.py cuts these out of the picture and lets them lick."""
    found = set()
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH" or obj.name.split(".")[0].endswith(("glow", "embers")):
            continue
        for slot, made in enumerate(obj.data.materials):
            if made.name.startswith(("flame-", "fire.")) and any(p.material_index == slot for p in obj.data.polygons):
                found.add((obj.pass_index, made["number"]))
    return sorted(found)
