# Makes a room's passes in Blender (GM6 step C1; Tools/Scripts/make-room.sh runs it, then paint.py):
#   blender -b --factory-startup --python make.py -- <room> <out folder> [--hour day] [--region oak] [--size 1] [--samples 32]
#     [--after <passes>] [--parts light,lines]
#     [--no-people] [--save]
import argparse
import importlib
import json
import os
import resource
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True                      # no __pycache__ in the repo
sys.path.insert(0, HERE)

import bpy                                          # noqa: E402

import country                                      # noqa: E402
import stage                                        # noqa: E402


def main():
    parser = argparse.ArgumentParser(prog="make.py")
    parser.add_argument("room")
    parser.add_argument("out")
    parser.add_argument("--hour", default="day", choices=("day", "dusk", "night"), help="whose scene: who is there and what they do (GM6-164)")
    parser.add_argument("--region", default="oak")
    parser.add_argument("--size", type=float, default=1.0)
    parser.add_argument("--samples", type=int, default=32)
    parser.add_argument("--after", help="the same room's passes at the same hour in another region: only the tones and what stands out of doors "
        "are made anew, the rest is taken from there")
    parser.add_argument("--parts", help="which passes to make, others stay as they are: light,lines (all, the default), tones or tones,country")
    parser.add_argument("--no-people", action="store_true")
    parser.add_argument("--save", action="store_true")
    given = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    begun = time.time()
    stage.clear()
    stage.camera()
    room = importlib.import_module(given.room)
    os.makedirs(given.out, exist_ok=True)
    os.environ["ROOM_OUT"] = given.out
    room.build(given.region, not given.no_people, given.hour)
    triangles = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons)
    print(f"checked {len(bpy.data.objects)} objects, {triangles} triangles, built in {time.time() - begun:.0f} s")
    if given.save:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(given.out, "room.blend"))
    begun = time.time()
    # Another region's room is the same but for its tones and, out of doors, its own trees and houses.
    other = "tones,country" if given.region in country.LAND else "tones"
    parts = (given.parts or (other if given.after else "light,lines")).split(",")
    stage.render(given.out, given.size, given.samples, parts, given.after)
    for name in os.listdir(given.after) if given.after else ():
        if name == "ink.npy" and "country" in parts:              # drawn by the painter from the lines, which are others here
            continue
        if name.endswith(".npy") and not os.path.exists(os.path.join(given.out, name)):
            os.symlink(os.path.join(os.path.abspath(given.after), name), os.path.join(given.out, name))
    with open(os.path.join(given.out, "facts.json"), "w") as file:
        json.dump(room.facts(given.hour) | {"hour": given.hour, "size": given.size, "region": given.region, "burning": stage.burning()}, file, indent=1)
    print(f"wrote {given.out} in {time.time() - begun:.0f} s; "
        f"{resource.getrusage(resource.RUSAGE_SELF).ru_maxrss / 1e6:.1f} GB of memory at the most")


main()
