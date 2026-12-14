# A hero's look assembled in Blender (GM2 step 5; GM2-P8, GM2-P9; Docs/Game/Hero.md, "Assembly in Blender" and "How it
# works", step 5): a look.hero (its JSON form: race, sex, body, parts, colours) read against the game's data as the game
# reads it, here on its own (the records' JSON forms in data folders, a later folder's entry over an earlier's as a mod's
# over the game's; the models' .glb files in a models folder, models/<path> being <models>/<path>.glb), then posed,
# framed and written as Blender's reference harness renders a scene (Tools/BlenderReference/render_scenes.py, through
# render.py's figure, views and framing), so the engine's figure built from the same look (Game/Statventure.Game/Figures/
# HeroFigure.cs) is held to Blender's picture of it, and to what this assembly holds (its models and its palette).
# The figure: the look's body model (its skeleton and plain outfit); each part the look chooses, its model for the look's
# body and face (a model naming faces fits only those, Q65), bound to the body's armature by bone names as a garment
# ("Rendered gear", Docs/Animation.md); the gear's garments likewise and its rigid items on their sockets, and its
# composite items (GM3 step 18: an item with "parts" or "tones", the forged items the game's ItemFigures makes): the root
# on its socket at the race's size in the hand (its record's itemSize, Q2), each part at its join (render.py's
# figure_models), each model in the tones the list gives it (the game's palettes, ItemPalettes: what Blender holds the
# engine to here is where the parts go, their colours are held alone, PartReferenceTests); the palette: each colour the
# look chooses (by slot, a swatch's name) the race's swatch of that name, then the gear's own colours. The style and the sun: the data's render.style entry
# render/styles/game (the game's look); the background the caller's (the view's own). A look naming what the data
# hasn't is refused, every missing thing named (as the game refuses it, GM2-P18).
# Run inside Blender 5.2, headless:
#   make-blender-references.sh (the references: Tests/Statventure.Tests/Reference/assembly-looks.json, written by the game's
#     tests, AssemblyTests, into Reference/assembly-scenes.json, then rendered into Golden/r3d-assembly-*.png):
#     blender -b --factory-startup --python assemble.py -- --list <assembly-looks.json> --scenes <scene file>
#   make-humanoid.sh assemble (a look's pictures, for approvals):
#     blender -b --factory-startup --python assemble.py -- --look-hero <look.json> --data <folder> [--data <folder>]...
#       [--models <folder>] [--background #rrggbb] --work <folder> --name <stem> [render.py's --views, --size, --scale,
#       --elevation, --focus, --extent, --margin, --perspective, --clip, --time, --clips]
#       [--garment models/<path>]... [--item models/<path>@<socket>]... [--gear-colour <slot>=#rrggbb]...
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)

# The maker's categories in its order (Game/Statventure.Game.Data/Looks/LookPart.cs, the [Choices] of its category): the
# figure's parts in this order, a category that isn't one after them by name, as the game orders them.
CATEGORIES = ["face", "brows", "hair", "beard", "crest", "ears", "tail", "marks", "head-piece"]
FACE = "face"
STYLE = "render/styles/game"


class Refused(Exception):
    """A look the data can't build: every problem found."""

    def __init__(self, problems):
        super().__init__("the look can't be built: " + "; ".join(problems))
        self.problems = problems


def data_records(folders):
    """Every record's JSON form in the data folders by its data path (its path under the folder without ".json"), a later
    folder's over an earlier's."""
    records = {}
    for folder in folders:
        for root, _, files in os.walk(folder):
            for name in sorted(files):
                if name.endswith(".json"):
                    path = os.path.relpath(os.path.join(root, name), folder)[:-len(".json")].replace(os.sep, "/")
                    records[path] = os.path.join(root, name)
    return records


def record(records, path):
    if path not in records:
        return None
    with open(records[path]) as f:
        return json.load(f)


def model_file(models, path):
    """A model's data path (models/<path>) as its .glb in the models folder, or None when it isn't one."""
    if not path.startswith("models/"):
        return None
    return os.path.join(models, path[len("models/"):] + ".glb")


def resolve(look, records, models, gear=None):
    """What the look comes to: {"body", "garments" (the parts' then the gear's), "items" [(glb, socket)], "composites"
    [render.py's composite items], "palette", "parts" [(category, part, model path or None)]}, or Refused with everything
    it names that isn't there."""
    gear = gear or {}
    problems = []

    def model(path, whose):
        glb = model_file(models, path)
        if glb is None or not os.path.isfile(glb):
            problems.append(f"{whose}: no model \"{path}\"")
        return glb

    body = record(records, f"data/looks/bodies/{look['body']}")
    body_glb = None
    if body is None:
        problems.append(f"no look body \"{look['body']}\" (data/looks/bodies/{look['body']})")
    else:
        body_glb = model(body["model"], f"the body \"{look['body']}\"")
    order = {c: i for i, c in enumerate(CATEGORIES)}
    parts = []
    # A part's model is the one fitted to the look's body and its face: a model naming faces fits only those (a mark is
    # made for each face, the user's Q65), one naming none fits any face.
    face = look.get("parts", {}).get(FACE)
    for category, name in sorted(look.get("parts", {}).items(), key=lambda p: (order.get(p[0], len(CATEGORIES)), p[0])):
        part = record(records, f"data/looks/parts/{name}")
        if part is None:
            problems.append(f"no look part \"{name}\" (data/looks/parts/{name})")
            continue
        if not part.get("models"):
            parts.append((category, name, None))
            continue
        fitted = next((m for m in part["models"] if look["body"] in m["bodies"] and (not m.get("faces") or face in m["faces"])), None)
        if fitted is None:
            # Without the body its fit is moot: the body is named missing already.
            if body is not None:
                if not any(look["body"] in m["bodies"] for m in part["models"]):
                    problems.append(f"\"{name}\" has no model for the body \"{look['body']}\"")
                elif face is None:
                    problems.append(f"\"{name}\" has no model for the body \"{look['body']}\" without a face")
                else:
                    problems.append(f"\"{name}\" has no model for the face \"{face}\" on the body \"{look['body']}\"")
            continue
        model(fitted["model"], f"\"{name}\"")
        parts.append((category, name, fitted["model"]))
    palette = {}
    if look.get("colours"):
        race = record(records, f"data/races/{look['race']}")
        if race is None:
            problems.append(f"no race \"{look['race']}\" (data/races/{look['race']}) for the colours")
        else:
            for slot, name in sorted(look["colours"].items()):
                swatch = next((s for s in race.get("swatches", []) if s["slot"] == slot and s["name"] == name), None)
                if swatch is None:
                    problems.append(f"the {look['race']} has no {slot} colour \"{name}\"")
                else:
                    palette[slot] = swatch["colour"]
    garments = [model_file(models, p) for _, _, p in parts if p is not None]
    for path in gear.get("garments", []):
        garments.append(model(path, "a garment"))
    items, composites = [], []
    for item in gear.get("items", []):
        glb = model(item["model"], f"an item on {item['socket']}")
        if "parts" not in item and "tones" not in item:
            items.append((glb, item["socket"]))
            continue
        race = record(records, f"data/races/{look['race']}")
        if race is None:
            problems.append(f"no race \"{look['race']}\" (data/races/{look['race']}) for the size in the hand")
        composites.append({"file": glb, "socket": item["socket"], "size": (race or {}).get("itemSize", 1.0), "tones": item.get("tones"),
                           "parts": [{"file": model(part["model"], f"a part of {item['model']}"), "join": part["join"], "on": part.get("on", 0),
                                      "tones": part.get("tones"), "aim": part.get("aim"), "whileFollowed": part.get("whileFollowed", False)}
                                     for part in item.get("parts", [])]})
    for slot, colour in sorted(gear.get("colours", {}).items()):
        palette[slot] = colour
    if problems:
        raise Refused(problems)
    return {"body": body_glb, "garments": garments, "items": items, "composites": composites, "palette": palette, "parts": parts}


def style_of(records):
    """The data's render style (render/styles/game) as a look's style and sun (the same names, render.style's fields)."""
    style = record(records, STYLE)
    if style is None:
        raise Refused([f"no render style \"{STYLE}\""])
    style.pop("$types", None)
    sun = style.pop("sun")
    return style, sun


def rest_points(assembled, options):
    """An assembled figure's surface points at rest, standing by its soles (render.py's figure_points of its models
    raised by its ground), with `options` but its own models, garments and items."""
    import render
    figure = dict(options, models=[assembled["body"]], garments=assembled["garments"],
                  items=[f"{glb}@{socket}" for glb, socket in assembled["items"]], composites=assembled["composites"])
    lift = render.lift_of(render.figure_ground(figure))
    return render.figure_points(render.figure_models(figure, render.rest_pose(assembled["body"]), lift))


def framed_among(view, size, margin, elevation, points, tallest):
    """The framing of a figure among others at one scale (the game's race carousel: the user's Q83, 2026-12-02, "True
    sizes in carousel"; Game/Statventure.Game/Figures/Portraits.cs, CameraAmong): `tallest` the rest points of the
    tallest figure it stands among (its own when it is the tallest), framed as render.py's view_spec frames a figure; the
    figure drawn at that framed height, centred across the picture by its own box, its target moved along the camera's up
    so its ground (the origin, where it stands by its soles) is on the row of the tallest's. The target and the extent."""
    import math
    import render
    from mathutils import Matrix, Vector
    width, height = (int(v) for v in size.lower().split("x"))
    turn = render.VIEWS[view] if view in render.VIEWS else float(view)
    rotation = Matrix.Rotation(math.radians(turn), 4, "Y")

    def framing(of):
        turned = [rotation @ p for p in of]
        xs, ys, zs = [p.x for p in turned], [p.y for p in turned], [p.z for p in turned]
        middle = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (min(zs) + max(zs)) / 2))
        return middle, max(max(ys) - min(ys), (max(xs) - min(xs)) / (width / height)) * (1 + 2 * margin)

    own, _ = framing(points)
    frame, extent = framing(tallest)
    up = Vector((0, math.cos(math.radians(elevation)), -math.sin(math.radians(elevation))))
    return own + (frame - own).dot(up) * up, extent


def scene_of(name, look, gear, records, models, background, view, size, pose_options, sun_override=None, among=None):
    """One scene of render_scenes.py's format: the assembled figure in the data's style, posed (a clip at a time, or at
    rest; a clip's locations following the body's size, render.py's pose_at), standing by its soles (GM2-P22, as the
    game's HeroFigure stands), turned for the view and framed at rest as render.py frames a figure (the sandbox's figure
    mode alike), or, with `among` (the look of the tallest figure it stands among: the game's race carousel, Q83), at
    that one's scale on its ground (framed_among); the sun the data's, or `sun_override` (the game's live portraits' own,
    GM2 step 11)."""
    import render
    assembled = resolve(look, records, models, gear)
    style, sun = style_of(records)
    if sun_override is not None:
        sun = sun_override
    options = {"models": [assembled["body"]], "garments": assembled["garments"],
               "items": [f"{glb}@{socket}" for glb, socket in assembled["items"]], "composites": assembled["composites"],
               "size": size, "scale": 1.0, "elevation": 5.0, "margin": 0.06}
    options.update({k: v for k, v in pose_options.items() if v is not None})
    pose = render.pose_at(assembled["body"], options)
    ground = render.figure_ground(options)
    lift = render.lift_of(ground)
    figure = render.figure_models(options, pose, lift)
    points = render.figure_points(render.figure_models(options, render.rest_pose(assembled["body"]), lift))
    if among is not None:
        tallest = rest_points(resolve(among, records, models), options)
        target, extent = framed_among(view, size, options["margin"], options["elevation"], points, tallest)
        options.update(target=list(target), extent=extent)
    focus = render.bone_point(assembled["body"], options.get("focus") or "head")
    focus = (lift @ focus.to_4d()).xyz if focus is not None else None
    the_look = {"background": background, "style": style, "sun": sun, "palette": assembled["palette"], "shadows": {}}
    spec = render.view_spec(options, name, view, the_look, figure, points, focus, ground)
    spec["name"] = name
    return spec


def from_list(list_path, out_path):
    """Every scene of an assembly list (AssemblyTests' Reference/assembly-looks.json; the live views' live-view-looks.json,
    GM2 step 11) into a scene file at out_path, its models by their paths from the models folder, named relative to the
    file's folder. A scene read against other data folders than the list's names its own ("data": the game's alone, say,
    where the list's add the tests' race); a scene may give its own "background" (else the list's), "scale" (the device
    scale: the line widths, the hatching and the glow; else 1), "margin" (the framing's margin, a share of the figure at
    rest on each side; else 0.06: GM3 step 18's forged looks, their items swung out past the figure), "sun" (else the data's
    style's) and "among" (the look of the tallest figure it stands among at one scale, the race carousel's: Q83; else it
    fills its picture)."""
    base =os.path.dirname(os.path.abspath(list_path))
    with open(list_path) as f:
        listed = json.load(f)
    if listed.get("format") != "statventure.assembly" or listed.get("version") != 1:
        raise SystemExit(f"{list_path}: not a statventure.assembly file of version 1")
    models = os.path.normpath(os.path.join(base, listed["models"]))
    known = {}

    def records_of(names):
        folders = tuple(os.path.normpath(os.path.join(base, folder)) for folder in names)
        if folders not in known:
            known[folders] = data_records(folders)
        return known[folders]

    scenes = []
    for item in listed["scenes"]:
        pose = {"clip": item.get("clip"), "time": item.get("time"),
                "clips": os.path.normpath(os.path.join(base, item["clips"])) if item.get("clips") else None,
                "scale": item.get("scale"), "margin": item.get("margin")}
        records = records_of(item.get("data") or listed["data"])
        scenes.append(scene_of(item["name"], item["look"], item.get("gear"), records, models, item.get("background", listed["background"]),
                               item["view"], f"{item['width']}x{item['height']}", pose, item.get("sun"), item.get("among")))
    out_dir = os.path.dirname(os.path.abspath(out_path))
    for spec in scenes:
        for model in spec["models"]:
            model["file"] = os.path.relpath(model["file"], models).replace(os.sep, "/")
    with open(out_path, "w") as f:
        json.dump({"modelFolder": os.path.relpath(models, out_dir).replace(os.sep, "/"), "terrainFolder": ".", "shapes": {}, "scenes": scenes},
                  f, indent=2)
        f.write("\n")
    print("wrote", out_path, len(scenes), "scenes")


def arguments(argv):
    options = {"data": [], "garments": [], "items": [], "gear-colours": [], "views": "three-quarter", "size": "600x800",
               "background": None, "models": os.path.normpath(os.path.join(HERE, "..", "..", "..", "Assets", "Models"))}
    i = 0
    while i < len(argv):
        key, value = argv[i], argv[i + 1] if i + 1 < len(argv) else None
        if value is None:
            raise SystemExit(f"{key} needs a value")
        name = key.lstrip("-")
        if name == "data":
            options["data"].append(value)
        elif name == "garment":
            options["garments"].append(value)
        elif name == "item":
            options["items"].append(value)
        elif name == "gear-colour":
            options["gear-colours"].append(value)
        elif name in ("list", "scenes", "look-hero", "models", "background", "work", "name", "views", "size", "focus", "clip", "clips"):
            options[name] = value
        elif name in ("scale", "elevation", "extent", "margin", "perspective", "time"):
            options[name] = float(value)
        else:
            raise SystemExit(f"assemble.py: unknown option {key}")
        i += 2
    return options


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    options = arguments(argv)
    if options.get("list"):
        if not options.get("scenes"):
            raise SystemExit("assemble.py: --list needs --scenes <scene file>")
        from_list(options["list"], options["scenes"])
        return
    if not (options.get("look-hero") and options["data"] and options.get("work") and options.get("name")):
        raise SystemExit("assemble.py: --look-hero, --data, --work and --name are needed (or --list and --scenes)")
    import render
    import render_scenes
    with open(options["look-hero"]) as f:
        look = json.load(f)
    records = data_records(options["data"])
    gear = {"garments": options["garments"],
            "items": [{"model": spec.partition("@")[0], "socket": spec.partition("@")[2]} for spec in options["items"]],
            "colours": dict(entry.split("=", 1) for entry in options["gear-colours"])}
    background = options["background"] or "#2a1f1a"
    pose = {k: options.get(k) for k in ("clip", "time", "clips", "focus", "extent", "perspective")}
    for k in ("scale", "elevation", "margin"):
        if k in options:
            pose[k] = options[k]
    work = os.path.abspath(options["work"])
    os.makedirs(work, exist_ok=True)
    scenes = [scene_of(f"{options['name']}-{view.strip()}", look, gear, records, options["models"], background, view.strip(),
                       options["size"], pose) for view in options["views"].split(",") if view.strip()]
    path = os.path.join(work, options["name"] + "-scenes.json")
    for spec in scenes:
        for model in spec["models"]:
            model["file"] = os.path.relpath(model["file"], work)
    with open(path, "w") as f:
        json.dump({"modelFolder": ".", "terrainFolder": ".", "shapes": {}, "scenes": scenes}, f, indent=2)
    print("wrote", path)
    sys.argv = [sys.argv[0], "--", path, work, os.path.join(work, "glow")]
    render_scenes.main()


if __name__ == "__main__":
    try:
        main()
    except Refused as refused:
        raise SystemExit(str(refused))
