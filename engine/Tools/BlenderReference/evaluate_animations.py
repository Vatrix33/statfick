# Evaluates the test models' actions in Blender at the times the tests ask and writes every bone's
# pose (Docs/Animation.md, "Method"): Tests/Statventure.Tests/Golden/anim-<scene>.json. A scene with
# a "target" plays the model's action on the target model's armature instead (clips shared by bone
# names) and writes the target's bones; an action with a measure (GM2-P22, clip_measure.py) has its
# locations scaled there by the target's measure over the model's own, as the engine's ClipBinding, an action that
# keeps its contacts (GM2-P37, clip_contacts.py) keeps them on the target's body, and an action that holds an item in both
# hands (GM3-P51, clip_grips.py) brings its second hand onto the item there.
# Run by Tools/Scripts/make-blender-references.sh:
#   blender -b --factory-startup --python evaluate_animations.py -- <anim-scenes.json> <golden folder> [scene ...]
#
# The models are built again by make_models.py (their source), so Blender evaluates its own actions
# (F-curves, constraints), not the exported samples. A bone's pose is written as its deformation in
# model space: its posed matrix after the inverse of its rest matrix (both in the armature object's
# world), in glTF's coordinates ((x, y, z) -> (x, z, -y), as the exporter converts); the 3x4 part, row
# by row, for column vectors. With it each bone's rest head and tail (glTF coordinates), so the tests
# can measure how far a bone's ends are off.
#
# Composite items (GM3 step 11; Docs/Animation.md, "Composite items"): a scene's "composites" are items of part models,
# each part's root object parented where the engine joins it (the root under the socket bone, scaled by the item's size;
# a part under its join empty, or under its join bone at the bone's head), an aimed part with a Damped Track, a followed
# bone with a Copy Location toward the wearer's socket whose influence is the follow's weight: a property of the wearer
# keyed in each clip the scene plays (1 in a followed clip until its marker, then 0; 0 in any other), mixed by Blender's
# NLA as any channel, read by a driver. Written: each part's root world, each followed bone's world and each weight.
#
# Node scenes (Docs/Scene.md, step 1: Reference/node-scenes.json beside the animation scenes, written
# by SceneReferenceTests) play a model's object and armature actions together and write every
# object's and bone's world matrix at the times: Golden/nodes-<scene>.json (evaluate_nodes).
#
# Stage scenes (Docs/Scene.md, step 3: Reference/stage-scenes.json beside them, written by
# SceneStageTests) play a stage's timeline as Blender plays it and write every object's world matrix,
# each camera's field of view and projection at the given render sizes, and the sun's direction,
# strength and angle at the times: Golden/stage-<scene>.json (evaluate_stage).
import json
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import clip_contacts  # noqa: E402
import clip_grips  # noqa: E402
import clip_measure  # noqa: E402
import make_models  # noqa: E402

HUMANOID = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Models", "humanoid")
ENGINE = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
MODELS = os.path.join(ENGINE, "Assets", "Models")


def build(name):
    """Builds the model `name` again from its source without exporting it: a test model of make_models.py, or with
    "humanoid/" one of the humanoid family's (Tools/Models/humanoid, its manifest's builder: GM2 step 4a)."""
    if name.startswith("humanoid/"):
        sys.path.insert(0, os.path.normpath(HUMANOID))
        import build as humanoid  # noqa: E402  (the family's build.py: its manifest and builders)
        spec = next((m for m in humanoid.manifest() if m["name"] == name[len("humanoid/"):]), None)
        if spec is None:
            raise SystemExit(f"no model {name} in the humanoid family's manifest")
        humanoid.builder(spec)(None, *spec.get("args", []))
    else:
        make_models.BUILDERS[name](None)

TO_GLTF = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))
# The exporter turns a camera's and a light's world by this (tree.py: a quarter turn about X after it)
# before the axis conversion, so that glTF's -Z and +Y are the Blender camera's (or light's) own.
CORRECTION = Quaternion((2 ** 0.5 / 2, -(2 ** 0.5) / 2, 0, 0)).to_matrix().to_4x4()


def numbers(values):
    return [float("%.9g" % v) for v in values]


def model_glb(name):
    """A humanoid model's .glb (its manifest's "out", the file the engine reads), or None for a test model of make_models.py."""
    if not name.startswith("humanoid/"):
        return None
    sys.path.insert(0, os.path.normpath(HUMANOID))
    import build as humanoid  # noqa: E402
    spec = next(m for m in humanoid.manifest() if m["name"] == name[len("humanoid/"):])
    return os.path.normpath(os.path.join(ENGINE, spec["out"]))


def evaluate(scene, folder):
    make_models.reset()
    build(scene["model"])
    rig = keyed = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    if scene.get("target"):
        # Another model of the rig family plays the model's action: Blender finds each F-curve's bone
        # by name (pose.bones["name"]) and applies its channels on that bone's own rest.
        build(scene["target"])
        rig = next(o for o in bpy.data.objects if o.type == "ARMATURE" and o is not rig)

    def follow_the_body(action):
        # A clip's locations follow the body's size (GM2-P22; clip_measure.py): scaled on a body whose measure differs
        # from the one the clip was keyed on (the model's own armature), as the engine's ClipBinding scales them. A clip
        # that keeps its contacts (GM2-P37; clip_contacts.py) keeps them on the target's body (its .glb, as the engine
        # reads it), from the keyed body's clearances taken before the scaling; one that holds an item in both hands
        # (GM3-P51; clip_grips.py) brings its second hand onto it after them, from the keyed body's places taken first, the
        # places times the scene's size in the hand ("itemSize", 1 when not given; Q2).
        chain = clip_measure.measure_of(action)
        factor = clip_measure.ratio(clip_measure.armature_chain(keyed, chain), clip_measure.armature_chain(rig, chain))
        kept = clip_contacts.contacts_of(action) if scene.get("target") else None
        target_glb = model_glb(scene["target"]) if kept else None
        clearances = clip_contacts.keyed_clearances(action, clip_contacts.model_file(MODELS, kept["keyedOn"]), kept) if target_glb else None
        grip = clip_grips.grip_of(action, fps) if scene.get("target") else None
        grip_glb = model_glb(scene["target"]) if grip else None
        places = clip_grips.keyed_places(action, clip_contacts.model_file(MODELS, grip["keyedOn"]), grip) if grip_glb else None
        clip_measure.scale_locations(action, factor)
        if target_glb:
            stats = clip_contacts.keep(action, clearances, target_glb, [], factor, kept)
            print("contacts", scene["name"], stats)
        if grip_glb:
            print("grip", scene["name"], clip_grips.hold(action, places, grip_glb, grip, size=scene.get("itemSize", 1.0), fps=fps))
    if rig.animation_data is None:
        rig.animation_data_create()
    blender_scene = bpy.context.scene
    fps = blender_scene.render.fps / blender_scene.render.fps_base
    # The builder leaves the actions on NLA tracks for the exporter: a scene plays one as the active
    # action over nothing else, or builds NLA tracks of its own.
    for track in list(rig.animation_data.nla_tracks):
        rig.animation_data.nla_tracks.remove(track)
    composites = scene.get("composites") or []
    if scene.get("layers"):
        rig.animation_data.action = None
        for name in sorted({strip["clip"] for layer in scene["layers"] for strip in layer}):
            bake_rotations(bpy.data.actions[name])
            follow_the_body(bpy.data.actions[name])
            key_follows(rig, bpy.data.actions[name], composites)
        build_layers(rig, scene["layers"], fps, scene.get("transitions") or (), scene.get("masks") or ())
        start = 0
    else:
        action = bpy.data.actions[scene["clip"]]
        follow_the_body(action)
        key_follows(rig, action, composites)
        rig.animation_data.action = action
        rig.animation_data.action_slot = action.slots[0]
        start = action.frame_range[0]
        markers = [{"name": m.name, "frame": m.frame - start} for m in sorted(action.pose_markers, key=lambda m: (m.frame, m.name))]
    world = rig.matrix_world
    bones = {}
    for bone in rig.data.bones:
        head = TO_GLTF @ world @ bone.head_local
        tail = TO_GLTF @ world @ bone.tail_local
        bones[bone.name] = {"head": numbers(head), "tail": numbers(tail)}
    if scene.get("layers"):
        markers = None
    items = attach_items(rig, scene.get("items") or [])
    joined, followed = attach_composites(rig, composites)
    joined_poses = [[[] for _ in parts] for parts in joined]
    followed_poses = [[] for _ in followed]
    weights = [[] for _ in followed]
    clothing = dress(rig, scene.get("clothing") or [])
    item_poses = {name: [] for name in items}
    clothing_poses = {name: [] for name in clothing}
    poses = []
    for time in scene["times"]:
        frame = start + time * fps
        if abs(frame - round(frame)) < 1e-6:
            frame = round(frame)
        whole = math.floor(frame)
        blender_scene.frame_set(whole, subframe=frame - whole)
        pose = {}
        for bone in rig.pose.bones:
            deformation = TO_GLTF @ world @ bone.matrix @ bone.bone.matrix_local.inverted() @ world.inverted() @ TO_GLTF.inverted()
            pose[bone.name] = numbers([deformation[r][c] for r in range(3) for c in range(4)])
        poses.append(pose)
        for name, obj in items.items():
            # An object's glTF transform converts its axes too: C · M · C⁻¹.
            m = TO_GLTF @ obj.matrix_world @ TO_GLTF.inverted()
            item_poses[name].append(numbers([m[r][c] for r in range(3) for c in range(4)]))
        depsgraph = bpy.context.evaluated_depsgraph_get()
        for c, parts in enumerate(joined):
            for k, obj in enumerate(parts):
                m = TO_GLTF @ obj.evaluated_get(depsgraph).matrix_world @ TO_GLTF.inverted()
                joined_poses[c][k].append(numbers([m[r][c2] for r in range(3) for c2 in range(4)]))
        for f, (owner, bone, prop) in enumerate(followed):
            # A bone's world in glTF's coordinates keeps the bone's axes (the exporter's joints): C · M.
            evaluated = owner.evaluated_get(depsgraph)
            m = TO_GLTF @ evaluated.matrix_world @ evaluated.pose.bones[bone].matrix
            followed_poses[f].append(numbers([m[r][c] for r in range(3) for c in range(4)]))
            weights[f].append(float("%.9g" % evaluated.pose.bones[bone].constraints["follow"].influence))
        for name, obj in clothing.items():
            evaluated = obj.evaluated_get(depsgraph)
            mesh = evaluated.to_mesh()
            clothing_poses[name].append([numbers(TO_GLTF @ evaluated.matrix_world @ v.co) for v in mesh.vertices])
            evaluated.to_mesh_clear()
    path = os.path.join(folder, "anim-" + scene["name"] + ".json")
    with open(path, "w") as f:
        out = {"bones": bones, "times": scene["times"], "poses": poses}
        if items:
            out["items"] = item_poses
        if joined:
            out["composites"] = joined_poses
            out["followed"] = followed_poses
            out["weights"] = weights
        if clothing:
            out["clothing"] = {name: {"rest": [numbers(TO_GLTF @ obj.matrix_world @ v.co) for v in obj.data.vertices], "posed": clothing_poses[name]}
                               for name, obj in clothing.items()}
        if markers is not None:
            # The action's pose markers (frames from its first frame): the clip's events must be these.
            out["markers"] = markers
        json.dump(out, f, separators=(",", ":"))
    print("wrote", path)


def attach_items(rig, specs):
    """Item models on socket bones, as an artist parents them: each root object of the item parented
    to the bone (Blender places a bone's children at its tail, so the parent inverse moves back by the
    bone's length to its head) with its own transform in the item kept: the item's axes are the
    bone's. Its own actions don't play. Returns the root objects by "item/object" name."""
    roots = {}
    for spec in specs:
        before = set(bpy.data.objects)
        build(spec["model"])
        bone = rig.data.bones[spec["socket"]]
        for obj in sorted(set(bpy.data.objects) - before, key=lambda o: o.name):
            if obj.animation_data:
                for track in obj.animation_data.nla_tracks:
                    track.mute = True
                obj.animation_data.action = None
            if obj.parent is not None:
                continue
            # Its transform in the item (a root's basis: matrix_world isn't updated until the depsgraph is).
            local = obj.matrix_basis.copy()
            obj.parent = rig
            obj.parent_type = "BONE"
            obj.parent_bone = bone.name
            obj.matrix_parent_inverse = Matrix.Translation((0, -bone.length, 0))
            obj.matrix_basis = local
            roots[spec["model"] + "/" + obj.name] = obj
    return roots


def key_follows(rig, action, composites):
    """The follows' weights as properties of the wearer ("follow.<c>.<f>": composite c's follow f), keyed in `action`
    (a clip the scene plays) with constant steps: 1 from the clip's first frame where the follow lists it, then 0 at
    its marker (if it names one); 0 where it doesn't list the clip. Blender's NLA mixes them as it mixes the bones."""
    channelbag = action.layers[0].strips[0].channelbag(action.slots[0])
    first = action.frame_range[0]
    for c, composite in enumerate(composites):
        for f, follow in enumerate(composite.get("follows") or []):
            name = "follow.%d.%d" % (c, f)
            rig[name] = 0.0
            path = '["%s"]' % name
            curve = channelbag.fcurves.find(path) or channelbag.fcurves.new(path)
            curve.keyframe_points.clear()
            listed = action.name in follow["clips"]
            keys = [(first, 1.0 if listed else 0.0)]
            marker = follow["clips"].get(action.name) if listed else None
            if marker is not None:
                frames = [m.frame for m in action.pose_markers if m.name == marker]
                if frames:
                    keys.append((min(frames), 0.0))
            curve.keyframe_points.add(len(keys))
            for point, (frame, value) in zip(curve.keyframe_points, keys):
                point.co = (frame, value)
                point.interpolation = "CONSTANT"


def object_named(objects, name):
    """The object of a part (its objects by the names they were built with) named `name`."""
    if name not in objects:
        raise SystemExit("no object %s among %s" % (name, sorted(objects)))
    return objects[name]


# The engine's aim axes (a part's model space, glTF's axes) as Blender's track axes (C⁻¹: (x, y, z) -> (x, -z, y)).
TRACK_AXES = {(1, 0, 0): "TRACK_X", (0, 0, -1): "TRACK_Y", (0, 1, 0): "TRACK_Z",
              (-1, 0, 0): "TRACK_NEGATIVE_X", (0, 0, 1): "TRACK_NEGATIVE_Y", (0, -1, 0): "TRACK_NEGATIVE_Z"}


def attach_composites(rig, specs):
    """Composite items as an artist would join them: each part built, its one root object parented to the socket bone
    (the item's root, at its head, under a scale of the item's size), to the empty its join names in an earlier part, or
    to the bone it names there (at its head, as on a socket), its own transform kept; an aim a Damped Track at the node
    it names (an empty, or a bone at its head); a follow a Copy Location (world to world) of the bone toward the wearer's
    socket, its influence driven by the follow's property. Returns each composite's parts' root objects, and each
    follow's (armature, bone, property)."""
    joined, followed = [], []
    for c, spec in enumerate(specs):
        bone = rig.data.bones[spec["socket"]]
        parts, made_by = [], []
        for k, part in enumerate(spec["parts"]):
            before = set(bpy.data.objects)
            build(part["model"])
            # Its objects by the names it built them with, then renamed apart (the next part's own "rune.1" or "Glyph"
            # would take another name from Blender).
            made = {obj.name: obj for obj in set(bpy.data.objects) - before}
            for name, obj in made.items():
                obj.name = "c%d.p%d|%s" % (c, k, name)
            for obj in made.values():
                if obj.animation_data:
                    for track in obj.animation_data.nla_tracks:
                        track.mute = True
                    obj.animation_data.action = None
            roots = [o for o in made.values() if o.parent is None]
            assert len(roots) == 1, (part["model"], [o.name for o in roots])
            root = roots[0]
            local = root.matrix_basis.copy()
            if k == 0:
                root.parent = rig
                root.parent_type = "BONE"
                root.parent_bone = bone.name
                root.matrix_parent_inverse = Matrix.Translation((0, -bone.length, 0))
                root.matrix_basis = Matrix.Scale(spec.get("scale", 1.0), 4) @ local
            else:
                on = made_by[part["on"]]
                armature = next((o for o in on.values() if o.type == "ARMATURE" and part["join"] in o.data.bones), None)
                if armature is not None:
                    root.parent = armature
                    root.parent_type = "BONE"
                    root.parent_bone = part["join"]
                    root.matrix_parent_inverse = Matrix.Translation((0, -armature.data.bones[part["join"]].length, 0))
                else:
                    root.parent = object_named(on, part["join"])
                    root.matrix_parent_inverse = Matrix.Identity(4)
                root.matrix_basis = local
            if part.get("aim"):
                aim = part["aim"]
                track = root.constraints.new("DAMPED_TRACK")
                target_objects = made_by[aim["part"]]
                armature = next((o for o in target_objects.values() if o.type == "ARMATURE" and aim["node"] in o.data.bones), None)
                if armature is not None:
                    track.target, track.subtarget = armature, aim["node"]
                else:
                    track.target = object_named(target_objects, aim["node"])
                track.track_axis = TRACK_AXES[tuple(int(round(v)) for v in aim["axis"])]
            parts.append(root)
            made_by.append(made)
        for f, follow in enumerate(spec.get("follows") or []):
            owner = next(o for o in made_by[follow["part"]].values() if o.type == "ARMATURE" and follow["node"] in o.data.bones)
            constraint = owner.pose.bones[follow["node"]].constraints.new("COPY_LOCATION")
            constraint.name = "follow"
            constraint.target, constraint.subtarget = rig, follow["target"]
            constraint.owner_space = constraint.target_space = "WORLD"
            prop = "follow.%d.%d" % (c, f)
            if prop not in rig:
                rig[prop] = 0.0
            driver = constraint.driver_add("influence").driver
            driver.type = "AVERAGE"
            variable = driver.variables.new()
            variable.type = "SINGLE_PROP"
            variable.targets[0].id = rig
            variable.targets[0].data_path = '["%s"]' % prop
            followed.append((owner, follow["node"], prop))
        joined.append(parts)
    return joined, followed


def dress(rig, names):
    """Garments made on the figure's body, deformed by the wearer's armature (its Armature modifier
    points at the wearer, whatever its proportions: Blender's rule). Only the tabard exists."""
    clothing = {}
    for name in names:
        assert name == "tabard"
        clothing[name] = make_models.tabard_mesh(rig, make_models.DEFORMING(make_models.FIGURE_BONES))
    return clothing


def bake_rotations(action):
    """Replaces the action's quaternion curves by a key per frame holding the normalised value
    (Docs/Animation.md, "Fades of rotations"): Blender's NLA mixes the curves' raw values, which
    aren't unit length between keys, while the exported clips hold unit quaternions; baked, both
    hold the same values on frames, so the NLA rule itself can be checked exactly."""
    channelbag = action.layers[0].strips[0].channelbag(action.slots[0])
    start, end = (int(f) for f in action.frame_range)
    bones = {c.data_path for c in channelbag.fcurves if c.data_path.endswith(".rotation_quaternion")}
    for path in sorted(bones):
        curves = [channelbag.fcurves.find(path, index=i) for i in range(4)]
        frames = range(start, end + 1)
        values = [Quaternion([c.evaluate(f) for c in curves]).normalized() for f in frames]
        for i, curve in enumerate(curves):
            curve.keyframe_points.clear()
            curve.keyframe_points.add(len(values))
            for point, f, q in zip(curve.keyframe_points, frames, values):
                point.co = (f, q[i])
                point.interpolation = "LINEAR"


def add_transitions(rig, track):
    """Transition strips in the gaps between the track's strips: Blender makes them only with the
    NLA editor's operator, which needs an NLA editor: the window's largest area becomes one."""
    for other in rig.animation_data.nla_tracks:
        other.select = other == track
        for strip in other.strips:
            strip.select = other == track
    window = bpy.context.window
    area = max(window.screen.areas, key=lambda a: a.width * a.height)
    area.type = "NLA_EDITOR"
    region = next(r for r in area.regions if r.type == "WINDOW")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    with bpy.context.temp_override(window=window, screen=window.screen, area=area, region=region):
        bpy.ops.nla.transition_add()


def masked(rig, action, bones):
    """What a layer with a bone mask plays of an action (the engine's StackLayer.Mask; Blender's NLA has none): a copy with
    the F-curves of the bones named and of every bone under them, no others."""
    covered = {b.name for name in bones if name in rig.data.bones for b in (rig.data.bones[name], *rig.data.bones[name].children_recursive)}
    copy = action.copy()
    curves = copy.layers[0].strips[0].channelbag(copy.slots[0]).fcurves
    for curve in [c for c in curves if c.data_path.split('"')[1] not in covered]:
        curves.remove(curve)
    return copy


def build_layers(rig, layers, fps, transitions=(), masks=()):
    """NLA tracks as the scene's layers (bottom first): each strip placed at its start (seconds times
    the frame rate), its action range the clip's part (clip time 0 is the action's first frame, as
    the exporter slides it), then scale, repeat, direction, blend type, extrapolation, blend in and
    out (after the length, which clamps them, in then out as Blender's setters do) and a fixed
    influence (an influence F-curve whose one key holds the value). A layer with a mask plays its clips' masked() copies."""
    for index, layer in enumerate(layers):
        track = rig.animation_data.nla_tracks.new()
        for number, spec in enumerate(layer):
            action = bpy.data.actions[spec["clip"]]
            first = action.frame_range[0]
            played = masked(rig, action, masks[index]) if masks and masks[index] else action
            strip = track.strips.new("%s.%d" % (spec["clip"], number), int(math.floor(spec["start"] * fps)), played)
            strip.action_slot = played.slots[0]
            strip.action_frame_end = first + (spec["clipEnd"] if spec.get("clipEnd") is not None else (action.frame_range[1] - first) / fps) * fps
            strip.action_frame_start = first + spec["clipStart"] * fps
            strip.scale = spec["scale"]
            strip.repeat = spec["repeat"]
            strip.frame_start_ui = spec["start"] * fps
            strip.use_reverse = spec["reversed"]
            strip.blend_type = spec["mode"]
            strip.extrapolation = spec["extrapolation"]
            strip.blend_in = spec["blendIn"] * fps
            strip.blend_out = spec["blendOut"] * fps
            if spec.get("influence") is not None:
                strip.use_animated_influence = True
                for point in strip.fcurves.find("influence").keyframe_points:
                    point.co[1] = point.handle_left[1] = point.handle_right[1] = spec["influence"]
        if index in transitions:
            add_transitions(rig, track)


def evaluate_nodes(scene, folder):
    """A node scene (Docs/Scene.md, step 1): the model built again, the scene's clips (actions by name,
    on whichever object the builder left them, as NLA tracks named after them) made the active actions
    of their objects with every other NLA track removed, and at each time (frame = the clips' first
    frame + time × 60) every object's and every bone's world matrix in glTF's coordinates, as the
    exporter's nodes have them: an object's C · M · C⁻¹ (its axes converted too), a bone's C · M (a
    joint node keeps the bone's axes), where M is the armature's world times the pose bone's matrix.
    Written as Golden/nodes-<scene>.json: per node name, per time, the 3×4 part row by row (column
    vectors)."""
    make_models.reset()
    build(scene["model"])
    blender_scene = bpy.context.scene
    fps = blender_scene.render.fps / blender_scene.render.fps_base
    owners = {}
    for obj in bpy.data.objects:
        if obj.animation_data:
            for track in obj.animation_data.nla_tracks:
                owners[track.name] = obj
    for obj in bpy.data.objects:
        if obj.animation_data:
            for track in list(obj.animation_data.nla_tracks):
                obj.animation_data.nla_tracks.remove(track)
            obj.animation_data.action = None
    starts = set()
    for name in scene["clips"]:
        action = bpy.data.actions[name]
        owner = owners[name]
        owner.animation_data.action = action
        owner.animation_data.action_slot = action.slots[0]
        starts.add(action.frame_range[0])
    assert len(starts) <= 1, "the scene's clips start at different frames"
    start = starts.pop() if starts else 1
    nodes = {}
    for time in scene["times"]:
        frame = start + time * fps
        if abs(frame - round(frame)) < 1e-6:
            frame = round(frame)
        whole = math.floor(frame)
        blender_scene.frame_set(whole, subframe=frame - whole)
        for obj in bpy.data.objects:
            m = TO_GLTF @ obj.matrix_world @ TO_GLTF.inverted()
            nodes.setdefault(obj.name, []).append(numbers([m[r][c] for r in range(3) for c in range(4)]))
            if obj.type == "ARMATURE":
                for bone in obj.pose.bones:
                    assert bone.name not in bpy.data.objects, "a bone named like an object"
                    m = TO_GLTF @ obj.matrix_world @ bone.matrix
                    nodes.setdefault(bone.name, []).append(numbers([m[r][c] for r in range(3) for c in range(4)]))
    path = os.path.join(folder, "nodes-" + scene["name"] + ".json")
    with open(path, "w") as f:
        json.dump({"times": scene["times"], "nodes": nodes}, f, separators=(",", ":"))
    print("wrote", path)


def evaluate_stage(scene, folder):
    """A stage scene (Docs/Scene.md, step 3): the stage built again as the exporter saw it (every
    object's action active, the scene's timeline from its first frame), and at each time (frame = the
    first frame + time × 60) every object's world matrix in glTF's coordinates as the exporter's nodes
    have them (C · M · C⁻¹, a camera's and a light's after the exporter's quarter turn: C · M · R · C⁻¹);
    each camera's projection, its vertical field of view (Blender's angle, the vertical one for sensor
    fit Vertical), its orthographic scale, near and far, and the x and y scales of its projection
    matrix at each of the scene's render sizes (calc_matrix_camera: Blender's own view plane); and
    each sun's direction toward it (its local +Z), strength and angle in degrees; and the scene's
    timeline markers, if it has any (Ji'ruan's stage, step 7). Written as Golden/stage-<scene>.json."""
    make_models.reset()
    build(scene["model"])
    blender_scene = bpy.context.scene
    fps = blender_scene.render.fps / blender_scene.render.fps_base
    start = blender_scene.frame_start
    nodes, cameras, suns = {}, {}, {}
    for time in scene["times"]:
        frame = start + time * fps
        if abs(frame - round(frame)) < 1e-6:
            frame = round(frame)
        whole = math.floor(frame)
        blender_scene.frame_set(whole, subframe=frame - whole)
        depsgraph = bpy.context.evaluated_depsgraph_get()
        for obj in bpy.data.objects:
            m = TO_GLTF @ obj.matrix_world @ (CORRECTION if obj.type in ("CAMERA", "LIGHT") else Matrix.Identity(4)) @ TO_GLTF.inverted()
            nodes.setdefault(obj.name, []).append(numbers([m[r][c] for r in range(3) for c in range(4)]))
            if obj.type == "CAMERA":
                data = obj.data
                camera = cameras.setdefault(obj.name, {
                    "projection": "orthographic" if data.type == "ORTHO" else "perspective",
                    "fieldOfView": [], "orthographicScale": [], "near": [], "far": [], "scales": []})
                camera["fieldOfView"].append(float("%.9g" % data.angle))
                camera["orthographicScale"].append(float("%.9g" % data.ortho_scale))
                camera["near"].append(float("%.9g" % data.clip_start))
                camera["far"].append(float("%.9g" % data.clip_end))
                scales = []
                for width, height in scene["aspects"]:
                    p = obj.calc_matrix_camera(depsgraph, x=width, y=height)
                    scales.append(numbers([p[0][0], p[1][1]]))
                camera["scales"].append(scales)
            if obj.type == "LIGHT":
                sun = suns.setdefault(obj.name, {"type": obj.data.type, "direction": [], "strength": [], "angle": []})
                toward = (TO_GLTF.to_3x3() @ obj.matrix_world.to_3x3() @ Vector((0, 0, 1))).normalized()
                sun["direction"].append(numbers(toward))
                sun["strength"].append(float("%.9g" % (obj.data.energy * 2 ** obj.data.exposure)))
                sun["angle"].append(float("%.9g" % math.degrees(obj.data.angle)))
    out = {"times": scene["times"], "aspects": scene["aspects"], "nodes": nodes, "cameras": cameras, "suns": suns}
    # The scene's timeline markers (seconds from its first frame), which the stage clip's events must be
    # (Docs/Scene.md, step 4, "Markers"; a stage without markers writes none).
    markers = sorted(blender_scene.timeline_markers, key=lambda m: (m.frame, m.name))
    if markers:
        out["markers"] = [{"name": m.name, "time": (m.frame - start) / fps} for m in markers]
    path = os.path.join(folder, "stage-" + scene["name"] + ".json")
    with open(path, "w") as f:
        json.dump(out, f, separators=(",", ":"))
    print("wrote", path)


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    scenes = json.load(open(args[0]))["scenes"]
    wanted = set(args[2:])
    for scene in scenes:
        if not wanted or scene["name"] in wanted:
            evaluate(scene, args[1])
    # Node scenes (Docs/Scene.md, step 1) are in node-scenes.json beside the animation scenes.
    node_scenes = os.path.join(os.path.dirname(args[0]), "node-scenes.json")
    if os.path.exists(node_scenes):
        for scene in json.load(open(node_scenes))["scenes"]:
            if not wanted or scene["name"] in wanted:
                evaluate_nodes(scene, args[1])
    # Stage scenes (Docs/Scene.md, step 3) are in stage-scenes.json beside them.
    stage_scenes = os.path.join(os.path.dirname(args[0]), "stage-scenes.json")
    if os.path.exists(stage_scenes):
        for scene in json.load(open(stage_scenes))["scenes"]:
            if not wanted or scene["name"] in wanted:
                evaluate_stage(scene, args[1])


if __name__ == "__main__":
    main()
