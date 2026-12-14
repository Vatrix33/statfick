# Renders a figure (a body .glb with its garments and items) or a scene file in a look (look.py), at a size and in
# views (GM2 step 3a; Docs/Game/Hero.md, "How it works", step 3a): the mood board's and the approval sheets' renders.
# Blender's side of the look is the engine's references' own (Tools/BlenderReference/render_scenes.py, imported and run
# on a scene file written here: EEVEE's cel shading, the hatching, the glow's renders and Freestyle's ink), so a render
# is what the engine's renderer is held to; Tools/Scripts/make-humanoid.sh then composes the glow (compose_glow.py) and
# lays the ink over the shading (compose.py), as the engine draws its lines over its view.
# Run inside Blender 5.2, headless, by make-humanoid.sh render:
#   blender -b --factory-startup --python render.py -- --work <folder> --name <stem> [--look <name or file>]
#       (--model <body.glb> [--garment <glb>]... [--item <glb>@<socket>]... | --scene <scene file>)
#       [--views front,three-quarter,side,back,close-up,<degrees>] [--size WxH] [--scale s] [--elevation degrees]
#       [--focus <bone>] [--extent metres] [--margin fraction] [--perspective degrees]
#       [--clip <name> [--time seconds] [--clips <clip library .glb>]] [--scenes-only]
# Views (the figure turned under a fixed camera and sun, so each side is lit alike; the figure faces glTF's +Z): front
# (0°), three-quarter (45°: its front turned toward the screen's right), side (90°: facing the screen's right), back
# (180°), a number of degrees, and close-up (45°, framed on --focus, the "head" bone by default, else the figure's top,
# --extent high). Each view frames the figure at rest (the sandbox's figure mode frames the same way, Figure/
# FigureView.cs), so the frames of a clip share one camera. Orthographic unless --perspective gives a vertical field of
# view; the camera looks --elevation degrees down (5 by default: a face exactly edge-on is where Freestyle and the
# engine part, Docs/Renderer-3D.md, "Freestyle's limits seen"). A clip poses the figure at --time (its own or the clip
# library's, played by bone names), evaluated by Blender, its locations scaled by the body's measure (GM2-P22: the
# engine's ClipBinding.Scale, clip_measure.py), its contacts kept on the body and its garments (GM2-P37: the engine's
# ClipBinding.Contacts, clip_contacts.py) and its second hand on the item (GM3-P51: the engine's ClipBinding.Grip,
# clip_grips.py, at the item's keyed size). The figure stands by its soles (GM2-P22: raised by its lowest point at
# rest, its body's and garments', to the micrometre, the hatching anchored at its raised origin: the engine's
# Actor.Ground), framed as it stands. With --scene, every scene of the file is rendered, the look (if given)
# replacing its background, sun, style and palette. Writes <work>/<stem>-scenes.json (the scenes as render_scenes.py
# reads them: render them again, or compare the engine's with them) and r3d-<stem>-<view>.png and -ink.png beside it;
# with --scenes-only the scene file alone (how the engine's tests hold the figure mode's framing to this one's:
# Tests/Statventure.Tests/Reference/figure-framing-scenes.json, make-humanoid.sh framing).
import json
import math
import os
import struct
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "BlenderReference")))

import clip_contacts  # noqa: E402
import clip_grips  # noqa: E402
import clip_measure  # noqa: E402
import look as looks  # noqa: E402
import render_scenes  # noqa: E402

# The models folder a data path (models/<path>) names a model in: a clip's keyed body (GM2-P37).
MODELS = os.path.normpath(os.path.join(HERE, "..", "..", "..", "Assets", "Models"))

# glTF (x, y, z) → Blender (x, −z, y), and back.
TO_BLENDER = render_scenes.GLTF_TO_BLENDER.to_4x4()
TO_GLTF = TO_BLENDER.inverted()
VIEWS = {"front": 0, "three-quarter": 45, "side": 90, "back": 180, "close-up": 45}


def arguments(argv):
    options = {"models": [], "garments": [], "items": [], "views": "three-quarter", "size": "600x800", "scale": 1.0,
               "elevation": 5.0, "margin": 0.06}
    i = 0
    while i < len(argv):
        if argv[i] == "--scenes-only":
            options["scenes-only"] = True
            i += 1
            continue
        key, value = argv[i], argv[i + 1] if i + 1 < len(argv) else None
        if value is None:
            raise SystemExit(f"{key} needs a value")
        name = key.lstrip("-")
        if name == "model":
            options["models"].append(value)
        elif name == "garment":
            options["garments"].append(value)
        elif name == "item":
            options["items"].append(value)
        elif name in ("work", "name", "look", "scene", "views", "size", "focus", "clip", "clips"):
            options[name] = value
        elif name in ("scale", "elevation", "extent", "margin", "perspective", "time"):
            options[name] = float(value)
        else:
            raise SystemExit(f"render.py: unknown option {key}")
        i += 2
    if not options.get("work") or not options.get("name"):
        raise SystemExit("render.py: --work and --name are needed")
    if bool(options.get("scene")) == bool(options["models"]):
        raise SystemExit("render.py: a --model or a --scene")
    return options


def columns(m):
    """A mathutils matrix as the scene file's four columns."""
    return [[m[r][c] for r in range(4)] for c in range(4)]


def flat_columns(m):
    return [m[r][c] for c in range(4) for r in range(4)]


def import_glb(path):
    before = set(bpy.data.objects)
    actions_before = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=path)
    # Only what the view shows (the importer also makes its bone shape, an icosphere in a collection the view layer
    # excludes, "glTF_not_exported": in the scene's objects, but not visible).
    return [o for o in bpy.data.objects if o not in before and o.visible_get()], [a for a in bpy.data.actions if a not in actions_before]


def glb_rest_worlds(path, children=None):
    """Every node's rest world matrix (glTF model space, column vectors) by name, from the file's TRS; with a dict
    `children`, each node's children's names go into it."""
    data = open(path, "rb").read()
    length = struct.unpack_from("<I", data, 12)[0]
    gltf = json.loads(data[20:20 + length])
    nodes = gltf.get("nodes", [])
    local = []
    for node in nodes:
        if "matrix" in node:
            m = node["matrix"]
            local.append(Matrix([[m[c * 4 + r] for c in range(4)] for r in range(4)]))
            continue
        t = Matrix.Translation(node.get("translation", (0, 0, 0)))
        x, y, z, w = node.get("rotation", (0, 0, 0, 1))
        from mathutils import Quaternion
        r = Quaternion((w, x, y, z)).to_matrix().to_4x4()
        s = Matrix.Diagonal((*node.get("scale", (1, 1, 1)), 1))
        local.append(t @ r @ s)
    parent = {c: i for i, n in enumerate(nodes) for c in n.get("children", [])}
    worlds = {}

    def world(i):
        if i not in worlds:
            worlds[i] = (world(parent[i]) @ local[i]) if i in parent else local[i]
        return worlds[i]
    names = [node.get("name", str(i)) for i, node in enumerate(nodes)]
    if children is not None:
        for i, node in enumerate(nodes):
            children[names[i]] = [names[c] for c in node.get("children", [])]
    return {names[i]: world(i) for i in range(len(nodes))}


def glb_json(path):
    data = open(path, "rb").read()
    length = struct.unpack_from("<I", data, 12)[0]
    return json.loads(data[20:20 + length])


def rest_pose(body):
    """Every joint at rest (no deformation). Given explicitly: Blender's importer leaves an animated armature at its
    first clip's pose a frame in, which clearing the animation data keeps."""
    gltf = glb_json(body)
    nodes = gltf.get("nodes", [])
    return {nodes[j].get("name", str(j)): flat_columns(Matrix.Identity(4)) for skin in gltf.get("skins", []) for j in skin["joints"]}


def clip_scale(keyed, body, clip):
    """What the clip's locations are multiplied by on the body (GM2-P22; clip_measure.py, the engine's ClipBinding.Scale):
    its measure (the animation's extras in the .glb it was keyed in) at rest on the body over on the keyed model."""
    animation = next((a for a in glb_json(keyed).get("animations", []) if a.get("name") == clip), None)
    chain = (animation or {}).get("extras", {}).get("measure")
    return clip_measure.ratio(clip_measure.glb_chain(glb_rest_worlds(keyed), chain), clip_measure.glb_chain(glb_rest_worlds(body), chain))


def clip_contacts_of(library, clip):
    """A clip's contacts (GM2-P37) from the animation's extras in the .glb it was keyed in, or None."""
    animation = next((a for a in glb_json(library).get("animations", []) if a.get("name") == clip), None)
    return (animation or {}).get("extras", {}).get("contacts")


def clip_grip_of(library, clip):
    """A clip's grip (GM3-P51) from the animation's extras in the .glb it was keyed in, its event's time with it, or None."""
    animation = next((a for a in glb_json(library).get("animations", []) if a.get("name") == clip), None)
    return clip_grips.grip_of_extras((animation or {}).get("extras", {}))


def pose_at(body, options):
    """The joints' deformations (glTF model space; the scene file's "pose") at the clip's time, as Blender evaluates
    the clip on the body's armature (a clip library's played by bone names), or every joint at rest."""
    if not options.get("clip"):
        return rest_pose(body)
    render_scenes.reset()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = 60, 1
    objects, actions = import_glb(body)
    rig = next((o for o in objects if o.type == "ARMATURE"), None)
    if rig is None:
        raise SystemExit(f"{body}: no armature to pose")
    if options.get("clips"):
        library, actions = import_glb(options["clips"])
        for o in library:
            bpy.data.objects.remove(o)
    action = next((a for a in actions if a.name == options["clip"]), None) \
        or next((a for a in actions if a.name.startswith(options["clip"] + "_")), None)
    if action is None:
        raise SystemExit(f"no clip {options['clip']} (clips: {', '.join(sorted(a.name for a in actions))})")
    # A clip's locations follow the body's size (GM2-P22): scaled by its measure on this body over the keyed one's. A clip
    # that keeps its contacts (GM2-P37, clip_contacts.py; its .glb's extras) keeps them on this body and its garments, from
    # the keyed body's clearances taken before the scaling. A clip that holds an item in both hands (GM3-P51,
    # clip_grips.py; its .glb's extras) brings its second hand onto it on this body after them, from the keyed body's
    # places taken first.
    library = options.get("clips") or body
    factor = clip_scale(library, body, options["clip"])
    kept = clip_contacts_of(library, options["clip"])
    clearances = clip_contacts.keyed_clearances(action, clip_contacts.model_file(MODELS, kept["keyedOn"]), kept) if kept else None
    grip = clip_grip_of(library, options["clip"])
    places = clip_grips.keyed_places(action, clip_contacts.model_file(MODELS, grip["keyedOn"]), grip) if grip else None
    clip_measure.scale_locations(action, factor)
    if kept:
        clip_contacts.keep(action, clearances, body, [os.path.abspath(g) for g in options["garments"]], factor, kept)
    if grip:
        clip_grips.hold(action, places, body, grip)
    if rig.animation_data is None:
        rig.animation_data_create()
    for track in list(rig.animation_data.nla_tracks):
        rig.animation_data.nla_tracks.remove(track)
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]
    frame = action.frame_range[0] + options.get("time", 0.0) * 60
    whole = math.floor(frame + 1e-6)
    scene.frame_set(whole, subframe=max(0.0, frame - whole))
    world = rig.matrix_world
    pose = {}
    for bone in rig.pose.bones:
        d = TO_GLTF @ world @ bone.matrix @ bone.bone.matrix_local.inverted() @ world.inverted() @ TO_BLENDER
        pose[bone.name] = flat_columns(d)
    return pose


def skin_joints(path):
    """The names of a .glb's skins' joints (its bones)."""
    gltf = glb_json(path)
    nodes = gltf.get("nodes", [])
    return {nodes[j].get("name", str(j)) for skin in gltf.get("skins", []) for j in skin["joints"]}


def figure_models(options, pose, lift=None):
    """The figure as the scene file's models (one group: one outline, the hatching anchored at its origin), placed
    unturned and raised by `lift` (standing by its soles: figure_ground): the body, its garments (posed by the same
    joints), its items on their sockets (their grip the socket's posed world after the object axes' conversion is
    undone, as Animation/Gear.cs's Socket places them), then its composite items (GM3 step 18; options["composites"],
    Docs/Animation.md, "Composite items"): the root on its socket under a scale of the item's size (the race's size in
    the hand, Q2), each part at the node its join names in an earlier part at rest (an empty's world as it is, a bone's
    with glTF's object axes undone first, as on a socket), each with its own tones; a part drawn only while a follow
    moves its join (the bow's arrow) left out, as nothing here follows."""
    lift = lift if lift is not None else Matrix.Identity(4)
    body = os.path.abspath(options["models"][0])
    models = [{"file": body, "pose": pose, "local": lift}]
    models += [{"file": os.path.abspath(g), "pose": pose, "local": lift} for g in options["garments"]]
    composites = options.get("composites") or []
    if options["items"] or composites:
        rest = glb_rest_worlds(body)
        object_axes_to_bone = TO_BLENDER  # C⁻¹: glTF object axes back to Blender's, as a bone's are

        def on_socket(socket):
            if socket not in rest:
                raise SystemExit(f"{body}: no socket {socket}")
            deformation = Matrix.Identity(4)
            if pose and socket in pose:
                p = pose[socket]
                deformation = Matrix([[p[c * 4 + r] for c in range(4)] for r in range(4)])
            return lift @ deformation @ rest[socket] @ object_axes_to_bone
        for spec in options["items"]:
            path, _, socket = spec.partition("@")
            models.append({"file": os.path.abspath(path), "pose": None, "local": on_socket(socket)})
        for item in composites:
            root = on_socket(item["socket"]) @ Matrix.Scale(item.get("size", 1.0), 4)
            placed, worlds, bones = [root], [glb_rest_worlds(item["file"])], [skin_joints(item["file"])]
            models.append({"file": os.path.abspath(item["file"]), "pose": None, "local": root, "tones": item.get("tones")})
            for k, part in enumerate(item.get("parts", []), start=1):
                on = part.get("on", 0)
                if not 0 <= on < k or part["join"] not in worlds[on]:
                    raise SystemExit(f"{item['file']}: the part {k} joins \"{part['join']}\" of the part {on}, which hasn't it")
                if part.get("aim") and not part.get("whileFollowed"):
                    raise SystemExit(f"{item['file']}: the part {k} is aimed, which only a followed part is here")
                local = placed[on] @ worlds[on][part["join"]] @ (object_axes_to_bone if part["join"] in bones[on] else Matrix.Identity(4))
                placed.append(local)
                worlds.append(glb_rest_worlds(part["file"]))
                bones.append(skin_joints(part["file"]))
                if not part.get("whileFollowed"):
                    models.append({"file": os.path.abspath(part["file"]), "pose": None, "local": local, "tones": part.get("tones")})
    return models


def figure_ground(options):
    """Where the figure stands (GM2-P22, "the figure's ground"; the engine's Actor.GroundOf): the lowest point at rest
    (glTF's Y) of its body and garments, its items left out and what a spring chain moves (GM3-P7, spring_moved: a
    tail's lowest point would lift the figure), to the micrometre (as the engine rounds it, so both sides lift a figure
    alike)."""
    body = os.path.abspath(options["models"][0])
    rest = rest_pose(body)
    moved = spring_moved(body)
    models = [{"file": body, "pose": rest, "leave_out": moved}]
    models += [{"file": os.path.abspath(g), "pose": rest, "leave_out": spring_moved(os.path.abspath(g), moved)} for g in options["garments"]]
    points = figure_points(models)
    return round(min(p.y for p in points) * 1e6) / 1e6


def spring_moved(path, body_moved=frozenset()):
    """The names of a model's nodes a spring chain moves (GM3-P7; the engine's ModelData.SpringMoved): each chain's root
    (a node with a `spring` in its extras) and every node below it; a garment's also those named like a body's bone a
    chain moves (`body_moved`, the engine's Skeleton.SpringMovedOf)."""
    nodes = glb_json(path).get("nodes", [])
    moved = set()

    def walk(index, under):
        under = under or "spring" in nodes[index].get("extras", {})
        if under:
            moved.add(nodes[index].get("name", str(index)))
        for child in nodes[index].get("children", []):
            walk(child, under)
    children = {c for n in nodes for c in n.get("children", [])}
    for index in range(len(nodes)):
        if index not in children:
            walk(index, False)
    return moved | {n.get("name") for n in nodes if n.get("name") in body_moved}


def lift_of(ground):
    """The figure raised so its soles are on its origin's plane (a ground of 0: not at all)."""
    return Matrix.Translation((0, -ground, 0)) if ground != 0 else Matrix.Identity(4)


def figure_points(models):
    """The figure's posed surface points (glTF model space), for framing it; a model's `leave_out` (node names) leaves
    out the vertices with any weight on those joints and the meshes hung on those nodes (the engine's RestPoints)."""
    render_scenes.reset()
    points = []
    for model in models:
        objects, _ = import_glb(model["file"])
        for o in objects:
            o.animation_data_clear()
        holder = bpy.data.objects.new("placement", None)
        bpy.context.scene.collection.objects.link(holder)
        holder.matrix_world = TO_BLENDER @ model.get("local", Matrix.Identity(4)) @ TO_GLTF
        for o in objects:
            if o.parent is None:
                o.parent = holder
        if model["pose"]:
            render_scenes.pose_model(objects + [holder], holder, model["pose"])
        bpy.context.view_layer.update()
        depsgraph = bpy.context.evaluated_depsgraph_get()
        leave_out = model.get("leave_out") or set()
        for o in objects:
            if o.type != "MESH" or o.parent_type == "BONE" and o.parent_bone in leave_out:
                continue
            groups = {g.index for g in o.vertex_groups if g.name in leave_out}
            evaluated = o.evaluated_get(depsgraph)
            mesh = evaluated.to_mesh()
            if groups and len(mesh.vertices) != len(o.data.vertices):
                raise SystemExit(f"{model['file']}: {o.name}'s evaluated mesh isn't its own, its spring-moved vertices can't be told")
            points += [(TO_GLTF @ evaluated.matrix_world @ v.co) for v, own in zip(mesh.vertices, o.data.vertices)
                       if not any(g.group in groups and g.weight > 0 for g in own.groups)]
            evaluated.to_mesh_clear()
    if not points:
        raise SystemExit("the figure has no mesh")
    return points


def bone_point(body, bone):
    """A bone's middle at rest (glTF model space), or None without that bone. A joint node's tail isn't in glTF: the
    middle is halfway to its first child, or without one 0.1 m up its own Y (the bone's direction)."""
    children = {}
    rest = glb_rest_worlds(body, children)
    if bone not in rest:
        return None
    head = rest[bone].translation
    tail = rest[children[bone][0]].translation if children[bone] else (rest[bone] @ Vector((0, 0.2, 0, 1))).xyz
    return head.lerp(tail, 0.5)


def view_spec(options, name, view, look, models, points, focus, ground=0.0):
    """One view's scene: the figure (standing by its soles on the origin's plane: raised by -`ground`, its hatching
    anchored at its raised origin, as the engine's Actor.Placement) turned for the view and framed at rest."""
    width, height = (int(v) for v in options["size"].lower().split("x"))
    turn = VIEWS[view] if view in VIEWS else float(view)
    rotation = Matrix.Rotation(math.radians(turn), 4, "Y")
    turned = [rotation @ p for p in points]
    xs, ys, zs = [p.x for p in turned], [p.y for p in turned], [p.z for p in turned]
    aspect = width / height
    margin = 1 + 2 * options["margin"]
    if view == "close-up":
        tall = max(ys) - min(ys)
        target = rotation @ focus if focus is not None else Vector(((min(xs) + max(xs)) / 2, max(ys) - 0.15 * tall, (min(zs) + max(zs)) / 2))
        extent = options.get("extent") or 0.3 * tall
    else:
        # A target given (assemble.py's figure among others at one scale, the race carousel's: Q83), else the box's middle.
        target = Vector(options["target"]) if options.get("target") else Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (min(zs) + max(zs)) / 2))
        extent = options.get("extent") or max(max(ys) - min(ys), (max(xs) - min(xs)) / aspect) * margin
    elevation = math.radians(options["elevation"])
    reach = max(max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))
    camera = {"near": 0.1, "far": 50, "up": [0, 1, 0], "target": list(target), "orthographicHeight": extent, "fieldOfViewDegrees": 40}
    if options.get("perspective"):
        fov = options["perspective"]
        distance = extent / 2 / math.tan(math.radians(fov) / 2)
        camera.update(projection="perspective", fieldOfViewDegrees=fov)
    else:
        distance = reach + 5
        camera.update(projection="orthographic")
    camera["far"] = max(50, distance + reach + 10)
    camera["position"] = list(target + distance * Vector((0, math.sin(elevation), math.cos(elevation))))
    scale = options["scale"]
    style = dict(look["style"], outlineWidth=look["style"]["outlineWidth"] * scale, innerWidth=look["style"]["innerWidth"] * scale)
    return {
        "name": f"{name}-{view}", "width": width, "height": height, "background": look["background"], "camera": camera,
        "objects": [],
        "models": [{"file": m["file"], "matrix": columns(rotation @ m.get("local", Matrix.Identity(4))), "scenery": False,
                    "pose": m["pose"], "group": "figure", "anchor": [0, -ground if ground != 0 else 0, 0], "objects": None,
                    "clipTime": None, "palette": None, **({"tones": m["tones"]} if m.get("tones") is not None else {})}
                   for m in models],
        "palette": look["palette"], "shadows": look["shadows"], "sun": look["sun"], "style": style, "scale": scale,
        "terrain": None, "time": 0, "particles": [],
    }


def scene_from_file(options, look):
    """Every scene of a scene file, its models' paths made absolute, the look (if given) in place of its own."""
    path = os.path.abspath(options["scene"])
    with open(path) as f:
        data = json.load(f)
    models = os.path.normpath(os.path.join(os.path.dirname(path), data["modelFolder"]))
    terrain = os.path.normpath(os.path.join(os.path.dirname(path), data["terrainFolder"]))
    for spec in data["scenes"]:
        spec["name"] = f"{options['name']}-{spec['name']}"
        for model in spec.get("models", []):
            model["file"] = os.path.join(models, model["file"])
        if look is not None:
            scale = spec.get("scale", 1)
            spec.update(background=look["background"], sun=look["sun"], palette=look["palette"], shadows=look["shadows"],
                        style=dict(look["style"], outlineWidth=look["style"]["outlineWidth"] * scale,
                                   innerWidth=look["style"]["innerWidth"] * scale))
            for model in spec.get("models", []):
                model["palette"] = None
    return data["scenes"], data.get("shapes", {}), terrain


def main():
    options = arguments(sys.argv[sys.argv.index("--") + 1:])
    work = os.path.abspath(options["work"])
    os.makedirs(work, exist_ok=True)
    look = looks.load(options["look"]) if options.get("look") else None
    terrain = "."
    shapes = {}
    if options.get("scene"):
        scenes, shapes, terrain = scene_from_file(options, look)
    else:
        look = look or looks.load("today")
        pose = pose_at(options["models"][0], options)
        # Standing by its soles (GM2-P22), as the engine's figures stand.
        ground = figure_ground(options)
        lift = lift_of(ground)
        models = figure_models(options, pose, lift)
        # Framed at rest: the camera doesn't follow the pose.
        points = figure_points(figure_models(options, rest_pose(options["models"][0]), lift))
        focus = bone_point(options["models"][0], options.get("focus") or "head")
        if options.get("focus") and focus is None:
            raise SystemExit(f"no bone {options['focus']} to frame")
        focus = (lift @ focus.to_4d()).xyz if focus is not None else None
        views = [v.strip() for v in options["views"].split(",") if v.strip()]
        for view in views:
            if view not in VIEWS:
                float(view)
        scenes = [view_spec(options, options["name"], view, look, models, points, focus, ground) for view in views]
    path = os.path.join(work, options["name"] + "-scenes.json")
    # The models by their paths from the file's folder (a file to keep, not this machine's paths).
    for spec in scenes:
        for model in spec.get("models", []):
            model["file"] = os.path.relpath(model["file"], work)
    with open(path, "w") as f:
        json.dump({"modelFolder": ".", "terrainFolder": os.path.relpath(terrain, work), "shapes": shapes, "scenes": scenes}, f, indent=2)
    print("wrote", path)
    if options.get("scenes-only"):
        return
    sys.argv = [sys.argv[0], "--", path, work, os.path.join(work, "glow")]
    render_scenes.main()


if __name__ == "__main__":
    main()
