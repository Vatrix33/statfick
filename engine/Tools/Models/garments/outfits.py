# The garments family's table (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18), shared by build.py (inside Blender)
# and share.py (plain Python): the rarity steps (O3), the makers' modules by the armour's category, each category's folder
# of pieces, a category's variants of one garment (the clothing's trim and hood), and, from the forge's data
# (Assets/Data/data/forge) and the anime family's mannequins, the garments in the family's order, the order a model's
# first use is named by.
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, ".."))
RARITIES = ["common", "uncommon", "rare", "epic", "legendary"]
# The makers' modules (step 13's) by the armour's category: a maker of it in the data needs one. The armour is step 13's
# remake (the user's Q322, Q323, Q325-Q329, Q331-Q338, 2026-12-18 to 2026-12-20): Hearthforge's remade in place (hf13,
# hflt13), every other maker's a module of its own beside the old one, which stays (the remakes and the clothing import
# the old ones).
MODULES = {
    "heavy": {"roundtable": "rtc13", "dwarven": "dwr13", "church-of-talos": "ctr13", "abyss": "abr13", "hearthforge": "hf13", "hellmade": "hmr13"},
    "light": {"elven": "eltr13", "boreal-bolt": "bbltr13", "abyss": "abltr13", "hellmade": "hmltr13", "hearthforge": "hflt13", "outlaw": "oultr13",
              "vampiric": "vpltr13"},
    "clothing": {"institute-of-magic": "imcl13", "church-of-talos": "ctcl13", "elven": "eltcl13", "boreal-bolt": "bbcl13", "outlaw": "oucl13",
                 "hellmade": "hmcl13", "vampiric": "vpcl13"},
}
# The folder of a category's pieces under a maker's body.
PIECES = {"heavy": "pieces", "light": "pieces-light", "clothing": "pieces-clothing"}
# A category's variants of one garment, each the end of its name after the rarity: none for armour; the clothing's by its
# trim's kind (the user's Q208: a metal trim is braid, which a fabric one hasn't; as a shield's by its face's kind; the
# braid's pieces of their own beside the fabric's, build.py) and by its hood, down or up (Q201, Q203). Each (the name's end,
# the trim's kind, the hood up).
VARIANTS = {"clothing": [("-fabric", "fabric", False), ("-metal", "metal", False), ("-fabric-hood-up", "fabric", True), ("-metal-hood-up", "metal", True)]}
PLAIN = [("", None, False)]


def records(engine, kind):
    folder = os.path.join(engine, "Assets", "Data", "data", "forge", kind)
    out = {}
    for name in sorted(os.listdir(folder)):
        if name.endswith(".json"):
            with open(os.path.join(folder, name)) as f:
                out[name[:-5]] = json.load(f)
    return out


def table(engine):
    """The family's table: ([(category, its makers [(id, module)], its types)], bodies), in the data's orders."""
    makers = records(engine, "makers")
    armors = records(engine, "armors")
    out = []
    for category, modules in MODULES.items():
        of = [name for _, name in sorted((m["order"], name) for name, m in makers.items()
                                         if category in (m.get("armor") or {}).get("categories", []))]
        missing = [name for name in of if name not in modules]
        if missing:
            raise SystemExit(f"garments: no builder for the {category} armour of {', '.join(missing)} (outfits.py MODULES)")
        types = [name for _, name in sorted((a["order"], name) for name, a in armors.items() if a["category"] == category)]
        out.append((category, [(name, modules[name]) for name in of], types))
    with open(os.path.join(MODELS, "anime", "manifest.json")) as f:
        manifest = json.load(f)
    bodies = [m["name"].split("/", 1)[1] for m in manifest["models"] if m["name"].startswith("mannequins/")]
    return out, bodies


def variants(category):
    """A category's variants of one garment: [(the end of its name, its trim's kind or None, its hood up)]."""
    return VARIANTS.get(category, PLAIN)


def garments(engine):
    """Every garment's path (garments/<maker>/<body>/<type>/<rarity><variant>) in the family's order: by category, maker,
    type, rarity step, variant and body."""
    categories, bodies = table(engine)
    return [f"garments/{maker}/{body}/{kind}/{rarity}{end}" for category, makers, types in categories for maker, _ in makers for kind in types
            for rarity in RARITIES for end, _, _ in variants(category) for body in bodies]
