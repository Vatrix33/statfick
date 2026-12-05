# The anime family's kit (from the manager's fit builders of 2026-12-02, claude-work/gm2/anime-fit/kit2.py, as approved;
# the look study's kit, Tools/Models/anime-study/kit2.py, with each point's weights): sRGB colours, smooth curves through
# knots, a mesh builder (MB: rings bridged, fans, merged and mirrored, every height through `lifted`, its points'
# weights laid on as vertex groups), sweeps along paths, superellipse sections, ellipsoids, and the study's cel material
# (`toon`, for the study's renders only: study.py; the models carry plain materials by palette slot, figure.py).
import math

import bpy
import numpy as np
from mathutils import Vector


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hexc(h):
    h = h.lstrip("#")
    return tuple(srgb_to_linear(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4))


class Curve1:
    """A smooth curve through knots (t, value): cubic Hermite with Catmull-Rom tangents; values are numbers or vectors."""

    def __init__(self, knots):
        self.t = np.array([k[0] for k in knots], float)
        self.v = np.array([np.atleast_1d(np.array(k[1], float)) for k in knots])
        n = len(self.t)
        m = np.zeros_like(self.v)
        for i in range(n):
            if i == 0:
                m[i] = (self.v[1] - self.v[0]) / (self.t[1] - self.t[0])
            elif i == n - 1:
                m[i] = (self.v[-1] - self.v[-2]) / (self.t[-1] - self.t[-2])
            else:
                m[i] = (self.v[i + 1] - self.v[i - 1]) / (self.t[i + 1] - self.t[i - 1])
        self.m = m

    def __call__(self, x):
        t = self.t
        x = min(max(x, t[0]), t[-1])
        i = int(min(max(np.searchsorted(t, x) - 1, 0), len(t) - 2))
        h = t[i + 1] - t[i]
        s = (x - t[i]) / h
        r = ((2 * s ** 3 - 3 * s ** 2 + 1) * self.v[i] + (s ** 3 - 2 * s ** 2 + s) * h * self.m[i]
             + (-2 * s ** 3 + 3 * s ** 2) * self.v[i + 1] + (s ** 3 - s ** 2) * h * self.m[i + 1])
        return float(r[0]) if r.shape[0] == 1 else r


def spline_path(anchors, count):
    """count points along a smooth curve through the anchors (Vectors), evenly spaced by chord length; with each
    point's share of the way (0..1)."""
    lengths = [0.0]
    for a, b in zip(anchors, anchors[1:]):
        lengths.append(lengths[-1] + max((Vector(b) - Vector(a)).length, 1e-6))
    curve = Curve1([(t, tuple(p)) for t, p in zip(lengths, anchors)])
    total = lengths[-1]
    return [Vector(curve(total * i / (count - 1))) for i in range(count)], [i / (count - 1) for i in range(count)]


def spline_values(anchors, values, count):
    """The values (numbers or vectors) carried along the same curve, at the same shares."""
    lengths = [0.0]
    for a, b in zip(anchors, anchors[1:]):
        lengths.append(lengths[-1] + max((Vector(b) - Vector(a)).length, 1e-6))
    curve = Curve1(list(zip(lengths, values)))
    total = lengths[-1]
    return [curve(total * i / (count - 1)) for i in range(count)]


STRETCH, NECK, SPLIT, CHIN = 1.065, 1.22, 1.33, 1.392


def lifted(z):
    """A height on the figure as modelled, on the figure as built: legs, trunk and arms longer, the neck longer, the
    head carried up unchanged."""
    if z <= SPLIT:
        return z * STRETCH
    if z <= CHIN:
        return SPLIT * STRETCH + (z - SPLIT) * NECK
    return SPLIT * STRETCH + (CHIN - SPLIT) * NECK + (z - CHIN)


HEAD_LIFT = lifted(CHIN) - CHIN


class MB:
    """A mesh being made: points, faces, each face's material."""

    def __init__(self, name):
        self.name = name
        self.v = []
        self.f = []
        self.m = []
        self.uv = {}
        self.w = None            # per point: {bone: weight}, once a figure's weights are laid on

    def add(self, pts):
        start = len(self.v)
        self.v.extend(tuple(p) for p in pts)
        return list(range(start, start + len(pts)))

    def bridge(self, r0, r1, mat=0, closed=True):
        n = len(r0)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            self.f.append((r0[i], r0[j], r1[j], r1[i]))
            self.m.append(mat)

    def fan(self, ring, point, mat=0, flip=False):
        c = self.add([point])[0]
        n = len(ring)
        for i in range(n):
            j = (i + 1) % n
            self.f.append((ring[j], ring[i], c) if flip else (ring[i], ring[j], c))
            self.m.append(mat)

    def merge(self, other, mat_offset=0):
        base = len(self.v)
        self.v.extend(other.v)
        self.f.extend(tuple(i + base for i in face) for face in other.f)
        self.m.extend(m + mat_offset for m in other.m)
        for index, uv in other.uv.items():
            self.uv[index + base] = uv
        if self.w is not None or other.w is not None:
            self.w = (self.w or [{} for _ in range(base)]) + (other.w or [{} for _ in other.v])
        return self

    def mirrored(self, name=None):
        out = MB(name or self.name + "-mirror")
        out.v = [(-x, y, z) for x, y, z in self.v]
        out.f = [tuple(reversed(face)) for face in self.f]
        out.m = list(self.m)
        out.uv = dict(self.uv)
        if self.w is not None:
            swap = lambda name: name[:-2] + (".R" if name.endswith(".L") else ".L") if name[-2:] in (".L", ".R") else name   # noqa: E731
            out.w = [{swap(bone): weight for bone, weight in row.items()} for row in self.w]
        return out

    def build(self, materials, smooth=True):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata([(x, y, lifted(z)) for x, y, z in self.v], [], self.f)
        mesh.update()
        for material in materials:
            mesh.materials.append(material)
        mesh.polygons.foreach_set("material_index", self.m)
        if self.uv:
            layer = mesh.uv_layers.new(name="face")
            for loop in mesh.loops:
                layer.data[loop.index].uv = self.uv.get(loop.vertex_index, (0.0, 0.0))
        if smooth:
            mesh.shade_smooth()
        mesh.update()
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        if self.w is not None:
            groups = {}
            for index, row in enumerate(self.w):
                kept = sorted(row.items(), key=lambda item: -item[1])[:4]          # the engine skins with four
                total = sum(weight for _, weight in kept)
                for bone, weight in kept:
                    if weight > 0 and total > 0:
                        groups.setdefault(bone, []).append((index, weight / total))
            for bone, rows in groups.items():
                group = obj.vertex_groups.new(name=bone)
                for index, weight in rows:
                    group.add([index], weight, "REPLACE")
        return obj


def frame(tangent, reference):
    """N (toward the reference, square to the tangent) and B with N x B = tangent."""
    t = tangent.normalized()
    n = reference - reference.dot(t) * t
    if n.length < 1e-6:
        n = Vector((1, 0, 0)) - Vector((1, 0, 0)).dot(t) * t
    n.normalize()
    return n, t.cross(n)


def tangents(points):
    out = []
    for i in range(len(points)):
        a = points[max(i - 1, 0)]
        b = points[min(i + 1, len(points) - 1)]
        out.append((b - a).normalized())
    return out


def sweep(mb, points, references, section, mat=0, cap_start=True, cap_end=True):
    """Rings along the points: section(i) gives the ring's (toward N, toward B) offsets; N from the reference."""
    tans = tangents(points)
    rings = []
    for i, (p, t) in enumerate(zip(points, tans)):
        ref = references[i] if isinstance(references, (list, tuple)) else references
        n, b = frame(t, Vector(ref))
        rings.append(mb.add([p + n * a + b * c for a, c in section(i)]))
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1, mat)
    if cap_start:
        mb.fan(rings[0], points[0], mat, flip=True)
    if cap_end:
        mb.fan(rings[-1], points[-1], mat)
    return rings


def oval(rn, rb, count, power=2.0):
    """A ring's offsets: an oval (a superellipse with the power) of half sizes rn (toward N) and rb (toward B)."""
    out = []
    for k in range(count):
        a = 2 * math.pi * k / count
        c, s = math.cos(a), math.sin(a)
        out.append((rn * math.copysign(abs(c) ** (2 / power), c), rb * math.copysign(abs(s) ** (2 / power), s)))
    return out


def ellipsoid(mb, centre, ax, ay, az, mat=0, seg=20, rows=10):
    """A ball squeezed along three axes (Vectors, their lengths the half sizes)."""
    centre = Vector(centre)
    rings = []
    for r in range(1, rows):
        lat = -math.pi / 2 + math.pi * r / rows
        rings.append(mb.add([centre + (ax * math.cos(lon) + ay * math.sin(lon)) * math.cos(lat) + az * math.sin(lat)
                             for lon in (2 * math.pi * k / seg for k in range(seg))]))
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1, mat)
    mb.fan(rings[0], centre - az, mat, flip=True)
    mb.fan(rings[-1], centre + az, mat)


def smoothstep(a, b, x):
    u = min(max((x - a) / (b - a), 0.0), 1.0)
    return u * u * (3 - 2 * u)


def toon(name, lit, shadow=None, band=0.30, texture=None, tint=None, inside=None, shine=None):
    """A cel material: lit and shadow tones split at the band of the sun's light (with cast shadows). With a texture
    the lit tone is the picture and the shadow the picture times the tint. `inside` colours back faces; `shine`
    (colour, roughness, threshold) lays a hard highlight over the lit tone."""
    material = bpy.data.materials.new(name)
    material.use_backface_culling = False
    nodes = material.node_tree.nodes
    nodes.clear()
    links = material.node_tree.links
    diffuse = nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    to_rgb = nodes.new("ShaderNodeShaderToRGB")
    bw = nodes.new("ShaderNodeRGBToBW")
    links.new(diffuse.outputs[0], to_rgb.inputs[0])
    links.new(to_rgb.outputs[0], bw.inputs[0])
    ramp = nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].position = 0
    ramp.color_ramp.elements[0].color = (0, 0, 0, 1)
    ramp.color_ramp.elements[1].position = band
    ramp.color_ramp.elements[1].color = (1, 1, 1, 1)
    links.new(bw.outputs[0], ramp.inputs[0])

    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    links.new(ramp.outputs[0], mix.inputs["Factor"])
    if texture:
        image = nodes.new("ShaderNodeTexImage")
        image.image = bpy.data.images.load(texture)
        image.interpolation = "Cubic"
        image.extension = "EXTEND"
        uv = nodes.new("ShaderNodeUVMap")
        uv.uv_map = "face"
        links.new(uv.outputs[0], image.inputs["Vector"])
        # The picture is laid on from the front: behind the given depth the surface is the plain tone.
        where = nodes.new("ShaderNodeNewGeometry")
        parts = nodes.new("ShaderNodeSeparateXYZ")
        links.new(where.outputs["Position"], parts.inputs[0])
        behind = nodes.new("ShaderNodeMath")
        behind.operation = "GREATER_THAN"
        behind.inputs[1].default_value = 0.012
        links.new(parts.outputs["Y"], behind.inputs[0])
        plain = nodes.new("ShaderNodeMix")
        plain.data_type = "RGBA"
        links.new(behind.outputs[0], plain.inputs["Factor"])
        links.new(image.outputs["Color"], plain.inputs[6])
        plain.inputs[7].default_value = (*hexc(lit), 1)
        dark = nodes.new("ShaderNodeMix")
        dark.data_type = "RGBA"
        dark.blend_type = "MULTIPLY"
        dark.inputs["Factor"].default_value = 1
        links.new(plain.outputs[2], dark.inputs[6])
        dark.inputs[7].default_value = (*hexc(tint), 1)
        links.new(dark.outputs[2], mix.inputs[6])
        links.new(plain.outputs[2], mix.inputs[7])
    else:
        mix.inputs[6].default_value = (*hexc(shadow), 1)
        mix.inputs[7].default_value = (*hexc(lit), 1)
    colour = mix.outputs[2]

    if shine:
        shine_colour, roughness, threshold = shine[:3]
        glossy = nodes.new("ShaderNodeBsdfGlossy")
        glossy.inputs["Color"].default_value = (1, 1, 1, 1)
        glossy.inputs["Roughness"].default_value = roughness
        glossy_rgb = nodes.new("ShaderNodeShaderToRGB")
        glossy_bw = nodes.new("ShaderNodeRGBToBW")
        links.new(glossy.outputs[0], glossy_rgb.inputs[0])
        links.new(glossy_rgb.outputs[0], glossy_bw.inputs[0])
        step = nodes.new("ShaderNodeMath")
        step.operation = "GREATER_THAN"
        step.inputs[1].default_value = threshold
        links.new(glossy_bw.outputs[0], step.inputs[0])
        both = nodes.new("ShaderNodeMath")
        both.operation = "MULTIPLY"
        links.new(step.outputs[0], both.inputs[0])
        links.new(ramp.outputs[0], both.inputs[1])
        if len(shine) > 3:
            # Only in a zigzag band around the crown: the ring of light drawn hair has.
            z0, half, low_amp, low_count, high_amp, high_count = shine[3]
            position = nodes.new("ShaderNodeNewGeometry")
            split = nodes.new("ShaderNodeSeparateXYZ")
            links.new(position.outputs["Position"], split.inputs[0])
            angle = nodes.new("ShaderNodeMath")
            angle.operation = "ARCTAN2"
            links.new(split.outputs["X"], angle.inputs[0])
            links.new(split.outputs["Y"], angle.inputs[1])
            for operation, edge, amp, count, phase in (("GREATER_THAN", z0 - half, low_amp, low_count, 0.0),
                                                       ("LESS_THAN", z0 + half, high_amp, high_count, 0.37)):
                scaled = nodes.new("ShaderNodeMath")
                scaled.operation = "MULTIPLY_ADD"
                links.new(angle.outputs[0], scaled.inputs[0])
                scaled.inputs[1].default_value = count / math.pi
                scaled.inputs[2].default_value = phase + 40.0
                wave = nodes.new("ShaderNodeMath")
                wave.operation = "PINGPONG"
                links.new(scaled.outputs[0], wave.inputs[0])
                wave.inputs[1].default_value = 1.0
                bound = nodes.new("ShaderNodeMath")
                bound.operation = "MULTIPLY_ADD"
                links.new(wave.outputs[0], bound.inputs[0])
                bound.inputs[1].default_value = amp
                bound.inputs[2].default_value = edge
                test = nodes.new("ShaderNodeMath")
                test.operation = operation
                links.new(split.outputs["Z"], test.inputs[0])
                links.new(bound.outputs[0], test.inputs[1])
                band_mix = nodes.new("ShaderNodeMath")
                band_mix.operation = "MULTIPLY"
                links.new(both.outputs[0], band_mix.inputs[0])
                links.new(test.outputs[0], band_mix.inputs[1])
                both = band_mix
        over = nodes.new("ShaderNodeMix")
        over.data_type = "RGBA"
        links.new(both.outputs[0], over.inputs["Factor"])
        links.new(colour, over.inputs[6])
        over.inputs[7].default_value = (*hexc(shine_colour), 1)
        colour = over.outputs[2]

    if inside:
        geometry = nodes.new("ShaderNodeNewGeometry")
        back = nodes.new("ShaderNodeMix")
        back.data_type = "RGBA"
        links.new(geometry.outputs["Backfacing"], back.inputs["Factor"])
        links.new(colour, back.inputs[6])
        back.inputs[7].default_value = (*hexc(inside), 1)
        colour = back.outputs[2]

    emission = nodes.new("ShaderNodeEmission")
    output = nodes.new("ShaderNodeOutputMaterial")
    links.new(colour, emission.inputs[0])
    links.new(emission.outputs[0], output.inputs["Surface"])
    return material
