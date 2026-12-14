# The caster-parts family (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18): the part models a spell staff and a
# wand are drawn with, made by the manager's approved step 9 builders (cs.py, with the weapons' kit and makers in
# ../weapon-parts), exported as .glb with role slots (../weapon-parts/slots.py). Run inside Blender 5.2, headless, by
# Tools/Scripts/make-parts.sh:
#   blender -b --factory-startup -t 8 --python build.py -- <engine folder> <out folder> [path prefix ...]
#
# The table, from the forge's data: for the staff (its jewel) and the wand (its gem), <kind> staff or wand:
#   caster-parts/<kind>/setting/<maker>/<cut>/<grade>/<rarity>   a jewel's or gem's setting by its maker (the makers whose
#       caster parts take the jewel or gem), made for each cut of the stones the maker sets (cs.py's STONES: a setting
#       holds its stone's girdle, CUT_BOX), at each grade (lesser, regular, greater: the stone's size) and rarity step;
#       the stone left out and its place the setting's `join.stone`; the handle's and the inscription's places
#       `join.caster-handle` and `join.inscription` (the grip: every caster part is made in the item's frame)
#   caster-parts/<kind>/stone/<stone>/<grade>                    the stone in its cut and size, its face to the viewer
#   caster-parts/<kind>/handle/<maker>/<rarity>                  a handle by its maker (the makers whose caster parts
#       take the handle)
#   caster-parts/<kind>/inscription/<hand>/<surface>/<rarity>    the script in its maker's hand (the makers whose caster
#       parts take the inscription), on the handle's surface: dwarven (Dwarven's eight-sided handle) or round (every
#       other's); its ink and the cut it lies in are the palette's (the ink's and the handle's material's)
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
KIT = os.path.normpath(os.path.join(HERE, "..", "weapon-parts"))
sys.path.insert(0, HERE)
sys.path.insert(0, KIT)
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "BlenderReference")))

from mathutils import Matrix, Vector  # noqa: E402

import make_models as MM  # noqa: E402
import cs  # noqa: E402
import forge as F  # noqa: E402
import slots as S  # noqa: E402
import table  # noqa: E402

CASTERS = {"staff": "jewel", "wand": "gem"}


def setting(path, kind, maker, stone, grade, tier):
    """A setting at its grade and rarity, made for `stone` (its cut's box), the stone itself left out (stone()): where
    the setting puts it is `join.stone`."""
    S.begin(MM)
    made = F.Part("c.jewel", maker, "iron", tier)
    centres = []
    make_stone = cs.make_stone
    cs.make_stone = lambda P, im, stone_, grade_, size, centre: centres.append(Vector(centre)) or im
    try:
        cs.setting(made, kind, stone, grade)
    finally:
        cs.make_stone = make_stone
    if len(centres) != 1:
        raise ValueError(f"{path}: the setting holds {len(centres)} stones")
    obj = S.joined(S.objects_of([(made, Matrix.Identity(4))]), "setting")
    for role in ("caster-handle", "inscription"):
        MM.point(table.join_of(role), obj, (0, 0, 0))
    MM.point(table.join_of("stone"), obj, tuple(S.TO_ITEM @ centres[0]))
    S.write(MM, path)


def stone(path, kind, name, grade):
    """A stone in its cut at its grade's size for the kind (cs.CASTERS), its centre the origin, its face to the viewer."""
    S.begin(MM)
    made = F.Part("c.stone", "institute-of-magic", "iron", 0)
    cs.make_stone(made, made.piece("stone", 2.5), name, grade, cs.CASTERS[kind]["stone"][grade], (0.0, 0.0, 0.0))
    S.joined(S.objects_of([(made, Matrix.Identity(4))]), "stone")
    S.write(MM, path)


def handle(path, kind, maker, tier):
    S.begin(MM)
    made = F.Part("c.handle", maker, "oakwood", tier)
    cs.handle(made, kind)
    S.joined(S.objects_of([(made, Matrix.Identity(4))]), "handle")
    S.write(MM, path)


def inscription(path, kind, hand, surface, tier):
    """The script in a maker's hand on a handle's surface (dwarven or round), as cs.caster writes it."""
    S.begin(MM)
    under = F.Part("c.handle", "dwarven" if surface == "dwarven" else "plain", "oakwood", tier)
    made = F.Part("c.script", hand, "oakwood", tier)
    made.m = cs._script_roles(made, under)
    cs.write(made, dict(cs.CASTERS[kind], _maker=under.maker), "red-ink")
    S.joined(S.objects_of([(made, Matrix.Identity(4))]), "inscription")
    S.write(MM, path)


def models(engine):
    forge = table.Forge(engine)
    makers, stones = forge.kinds["makers"], forge.kinds["stones"]

    def taking(part):
        return sorted(m for m, record in makers.items() if part in ((record.get("caster") or {}).get("parts") or []))
    out = []
    for kind, part in CASTERS.items():
        for maker in taking(part):
            cuts = {}
            for name in sorted(stones):
                if maker in stones[name]["makers"]:
                    cuts.setdefault(cs.STONES[name][4], name)
            for cut, sample in sorted(cuts.items()):
                for grade, grade_name in table.GRADES.items():
                    for tier, rarity in enumerate(table.RARITIES):
                        out.append((f"caster-parts/{kind}/setting/{maker}/{cut}/{grade_name}/{rarity}",
                                    lambda p, a=(kind, maker, sample, grade, tier): setting(p, *a)))
        for name in sorted(stones):
            for grade, grade_name in table.GRADES.items():
                out.append((f"caster-parts/{kind}/stone/{name}/{grade_name}", lambda p, a=(kind, name, grade): stone(p, *a)))
        for maker in taking("handle"):
            for tier, rarity in enumerate(table.RARITIES):
                out.append((f"caster-parts/{kind}/handle/{maker}/{rarity}", lambda p, a=(kind, maker, tier): handle(p, *a)))
        for hand in taking("inscription"):
            for surface in ("dwarven", "round"):
                for tier, rarity in enumerate(table.RARITIES):
                    out.append((f"caster-parts/{kind}/inscription/{hand}/{surface}/{rarity}",
                                lambda p, a=(kind, hand, surface, tier): inscription(p, *a)))
    return out


if __name__ == "__main__":
    table.run(models)
