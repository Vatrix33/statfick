# A thing as a finished picture instead of a model (GM6 step C4, the page's first question: what the other way would look like),
# made of the same shapes in Blender with what the engine doesn't draw: clear glass, soft light, a glow inside. Inside Blender
# 5.2, headless:
#   blender -b --factory-startup --python picture.py -- <file.png> <flask> [width height]
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)

import flasks  # noqa: E402
import kit as W  # noqa: E402

K = W.K


def tree(material):
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    return nodes, links, nodes.new("ShaderNodeOutputMaterial")


def rgba(h):
    return (*K.hexc(h), 1)


def ramp(nodes, stops):
    made = nodes.new("ShaderNodeValToRGB")
    elements = made.color_ramp.elements
    while len(elements) < len(stops):
        elements.new(0.5)
    for element, (at, colour) in zip(elements, stops):
        element.position, element.color = at, rgba(colour)
    return made


def soft(material, lit, shadow):
    """Painted: from shadow to light over a soft edge, a lighter tone where the light falls full."""
    nodes, links, out = tree(material)
    diffuse, to_rgb = nodes.new("ShaderNodeBsdfDiffuse"), nodes.new("ShaderNodeShaderToRGB")
    diffuse.inputs[0].default_value = (1, 1, 1, 1)
    links.new(diffuse.outputs[0], to_rgb.inputs[0])
    tones = ramp(nodes, [(0.0, W.mix(shadow, W.shade(shadow, 0.80), 0.6)), (0.16, shadow), (0.42, lit), (0.75, lit), (1.0, W.bright(lit, 0.38))])
    links.new(to_rgb.outputs[0], tones.inputs[0])
    gloss, gloss_rgb, spot, add = (nodes.new(n) for n in ("ShaderNodeBsdfGlossy", "ShaderNodeShaderToRGB", "ShaderNodeMath", "ShaderNodeMixRGB"))
    gloss.inputs["Roughness"].default_value = 0.34
    links.new(gloss.outputs[0], gloss_rgb.inputs[0])
    spot.operation, spot.inputs[1].default_value, spot.use_clamp = "MULTIPLY", 0.30, True
    links.new(gloss_rgb.outputs[0], spot.inputs[0])
    links.new(spot.outputs[0], add.inputs[0])
    links.new(tones.outputs[0], add.inputs[1])
    add.inputs[2].default_value = (1, 1, 1, 1)
    glow = nodes.new("ShaderNodeEmission")
    links.new(add.outputs[0], glow.inputs[0])
    links.new(glow.outputs[0], out.inputs[0])


def liquid(material, colour):
    """Lit from inside: dark where one looks through its edge, bright low down where the light gathers, with slow currents."""
    nodes, links, out = tree(material)
    weight, place, split, height, noise, mixed, add = (nodes.new(n) for n in
        ("ShaderNodeLayerWeight", "ShaderNodeNewGeometry", "ShaderNodeSeparateXYZ", "ShaderNodeMapRange", "ShaderNodeTexNoise", "ShaderNodeMath", "ShaderNodeMath"))
    weight.inputs[0].default_value = 0.35
    links.new(place.outputs["Position"], split.inputs[0])
    links.new(split.outputs["Z"], height.inputs[0])
    height.inputs[1].default_value, height.inputs[2].default_value, height.inputs[3].default_value, height.inputs[4].default_value = 0.0, 0.085, 0.30, -0.16
    noise.inputs["Scale"].default_value, noise.inputs["Detail"].default_value, noise.inputs["Distortion"].default_value = 26, 2, 2.4
    links.new(place.outputs["Position"], noise.inputs["Vector"])
    mixed.operation = "MULTIPLY_ADD"
    links.new(noise.outputs[0], mixed.inputs[0])
    mixed.inputs[1].default_value = 0.62
    links.new(height.outputs[0], mixed.inputs[2])
    add.operation = "SUBTRACT"
    facing = nodes.new("ShaderNodeMath")
    facing.operation, facing.inputs[1].default_value = "MULTIPLY", 0.62
    links.new(weight.outputs["Facing"], facing.inputs[0])
    lift = nodes.new("ShaderNodeMath")
    lift.operation, lift.inputs[1].default_value = "ADD", 0.30
    links.new(mixed.outputs[0], lift.inputs[0])
    links.new(lift.outputs[0], add.inputs[0])
    links.new(facing.outputs[0], add.inputs[1])
    tones = ramp(nodes, [(0.0, W.shade(colour, 0.36)), (0.28, W.shade(colour, 0.66)), (0.50, colour), (0.72, W.bright(colour, 0.34)), (0.95, W.bright(colour, 0.80))])
    links.new(add.outputs[0], tones.inputs[0])
    glow = nodes.new("ShaderNodeEmission")
    links.new(tones.outputs[0], glow.inputs[0])
    links.new(glow.outputs[0], out.inputs[0])


def clear(material, colour, edge, least):
    """Clear glass: seen only where one looks along it."""
    nodes, links, out = tree(material)
    material.surface_render_method = "BLENDED"
    weight, power, clear_, glow, mixed = (nodes.new(n) for n in ("ShaderNodeLayerWeight", "ShaderNodeMapRange", "ShaderNodeBsdfTransparent", "ShaderNodeEmission", "ShaderNodeMixShader"))
    weight.inputs[0].default_value = 0.5
    links.new(weight.outputs["Facing"], power.inputs[0])
    power.interpolation_type = "SMOOTHSTEP"
    power.inputs[1].default_value, power.inputs[2].default_value, power.inputs[3].default_value, power.inputs[4].default_value = 0.62, 1.0, least, edge
    glow.inputs[0].default_value = rgba(colour)
    links.new(power.outputs[0], mixed.inputs[0])
    links.new(clear_.outputs[0], mixed.inputs[1])
    links.new(glow.outputs[0], mixed.inputs[2])
    links.new(mixed.outputs[0], out.inputs[0])


def main(path, name, width, height):
    W.K.reset()
    flask = flasks.Flask(name)
    thing = flask.t
    # The near wall of the glass, which the model leaves to its glints.
    near = thing.piece()
    thing.tones.flat("near", "#eafcff")
    flask.body.skin(near, "near", grow=0.004)
    made = thing.objects()
    for material in bpy.data.materials:
        tone = thing.tones[material.name]
        material.use_backface_culling = material.name in ("near", "glass.far")
        if material.name.startswith("liquid") and material.name != "liquid.light":
            liquid(material, tone["lit"])
        elif material.name == "near":
            clear(material, "#e6f8ff", 0.80, 0.0)
        elif material.name == "glass.far":
            clear(material, "#a9cfdc", 0.62, 0.22)
        else:
            soft(material, tone["lit"], tone["shadow"])
    scene = bpy.context.scene
    K.setup_render(scene, width * 2, height * 2, samples=48)
    K.setup_ink(scene, outline=3.6, inner=1.8, ink="#4a2f3a", crease=False)
    K.sun(scene, toward=(-0.35, -0.86, 0.62))
    points = [obj.matrix_world @ v.co for obj in made for v in obj.data.vertices]
    low, high = min(p.z for p in points), max(p.z for p in points)
    wide = max(abs(p.x) for p in points) * 2
    size = max(wide, (high - low) * width / height) / 0.84
    K.camera_ortho(scene, (0, 0, (low + high) / 2), size, pitch=-12)
    K.render(scene, path)


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1:]
    main(os.path.abspath(arguments[0]), arguments[1], *(int(a) for a in (arguments[2:4] or (640, 520))))
