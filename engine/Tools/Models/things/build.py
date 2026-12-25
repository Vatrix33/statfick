# The things family (GM6 steps C3 to C6; README.md here): what a town sells and works with. Run inside Blender 5.2, headless, by
# Tools/Scripts/make-parts.sh:
#   blender -b --factory-startup -t 8 --python build.py -- <engine folder> <out folder> [path prefix ...]
# writes for each thing (those whose path starts with a prefix given)
#   <out>/things/<name>/model.glb      its model
#   <out>/things/<name>/look.json      its thing.look record (Game/Statventure.Game.Data/Things/ThingLook.cs): how it stands, its
#                                      colours, the colour of its brew
# An item's name is its id. What the other answers to the samples' questions want (README.md) is written only when asked for, at
# <out>/other-things/<name>, and never packed.
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)

import beasts  # noqa: E402
import blooms  # noqa: E402
import brews  # noqa: E402
import fixtures  # noqa: E402
import flasks  # noqa: E402
import ingredients  # noqa: E402
import minerals  # noqa: E402
import plants  # noqa: E402
import supplies  # noqa: E402
import traps  # noqa: E402
import vehicles  # noqa: E402

UPRIGHT = {"yaw": 0, "pitch": 12}


def table():
    """Every thing by its path: how it is made, how it stands, and the colour of its brew by its colours (none: it has none)."""
    things = {}
    for name in flasks.NAMES:
        things["things/consumable-" + name] = (lambda name=name: flasks.make(name), UPRIGHT, lambda thing: thing.tones["liquid"]["lit"])
    for name in flasks.VARIANTS:
        things["other-things/" + name] = (lambda name=name: flasks.make(name), UPRIGHT, None)
    for modules, prefix in (((ingredients, plants, blooms, beasts, minerals), "things/ingredient-"), ((supplies, traps), "things/consumable-"), ((vehicles, fixtures), "things/")):
        for module in modules:
            for name, make in module.MAKERS.items():
                brew = (lambda thing, colour=brews.INGREDIENTS[name]: colour) if prefix == "things/ingredient-" else None
                things[("other-things/" if name in getattr(module, "OTHERS", ()) else prefix) + name] = (make, module.POSES.get(name, UPRIGHT), brew)
    return things


def check(engine, things):
    """Fails on an item that isn't made, on a thing no item is, and on a flask whose finish is another rarity's than the item's."""
    items = {}
    for kind in ("consumables", "ingredients"):
        folder = os.path.join(engine, "Assets", "Data", "data", "items", kind)
        items |= {name[:-5]: json.load(open(os.path.join(folder, name))) for name in os.listdir(folder) if name.endswith(".json")}
    made = {path.removeprefix("things/") for path in things if path.startswith(("things/consumable-", "things/ingredient-"))}
    finishes = {"consumable-" + name: flasks.RARITIES[flask[1]] for name, flask in flasks.FLASKS.items()}
    wrong = sorted(made ^ set(items)) + sorted(name for name in finishes if name in items and items[name]["rarity"] != finishes[name])
    if wrong:
        raise SystemExit(f"things: not as the items are: {', '.join(wrong)}")


def look(path, tones, pose, brew):
    """The thing.look record: what the tones leave out has its default."""
    def tone(t):
        made = {"lit": t["lit"], "shadow": t["shadow"], "band": t["band"]}
        if "shine" in t:
            made["shine"], made["shineRoughness"], made["shineThreshold"] = t["shine"]
        if "glow" in t:
            made["glow"], made["glowStrength"] = t["glow"]
        if t.get("castsNoShadow"):
            made["castsNoShadow"] = True
        return made
    record = {"$types": {"thing.look": 1, "thing.tone": 1}, "model": f"models/{path}/model", "turn": pose["yaw"], "fromAbove": pose["pitch"],
              "tones": {slot: tone(t) for slot, t in sorted(tones.items())}}
    return record | ({"brew": brew} if brew else {})


def main(engine, out, prefixes):
    things = table()
    check(engine, things)
    for path, (make, pose, brew) in things.items():
        if not path.startswith(tuple(prefixes) or "things/"):
            continue
        thing = make()
        folder = os.path.join(out, path)
        triangles = thing.write(os.path.join(folder, "model.glb"))
        with open(os.path.join(folder, "look.json"), "w") as f:
            used = {slot for piece, *_ in thing.pieces for slot in piece.m}
            json.dump(look(path, {slot: thing.tones[slot] for slot in used}, pose, brew and brew(thing)), f, indent=1)
            f.write("\n")
        print(f"made {path}: {triangles} triangles")
        print(f"wrote {folder}/model.glb")


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1:]
    main(os.path.abspath(arguments[0]), os.path.abspath(arguments[1]), arguments[2:])
