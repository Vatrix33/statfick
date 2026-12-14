# GM3 step 9: a weapon put together from its three parts, as the game will join them (the main part, the guard, the
# third), for the pictures. The item's origin is the main hand's middle.
import os
import sys

from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import itemkit as K   # noqa: E402
from itemkit import MOVE  # noqa: E402
import forge as F     # noqa: E402
import specs as T     # noqa: E402
import rt             # noqa: E402
import dw             # noqa: E402
import el             # noqa: E402
import bb             # noqa: E402
import ab             # noqa: E402
import hm             # noqa: E402
import hf             # noqa: E402
import ol             # noqa: E402

MAKERS = {"roundtable": rt, "dwarven": dw, "elven": el, "boreal-bolt": bb, "abyss": ab, "hellmade": hm, "hearthforge": hf, "outlaw": ol}
# The five steps' sample materials: (main, guard, third).
LADDER = [("iron", "iron", "oakwood"), ("damascus-steel", "damascus-steel", "reinforced-wood"),
          ("blacksteel", "blacksteel", "boreal-pine"), ("vulcan-alloy", "vulcan-alloy", "foundationbark"),
          ("star-metal", "star-metal", "elven-birch")]
# Bows are wood with a metal grip and a thread string; the quarterstaff a wooden shaft with metal caps.
WOOD_LADDER = ["oakwood", "reinforced-wood", "boreal-pine", "foundationbark", "elven-birch"]
# The club's ladders (Outlaw's materials): the body of wood or of scrap, the cap of iron, the grip's wood.
CLUB_WOOD = [("driftwood", "scrap-metal", "driftwood"), ("reinforced-wood", "iron", "reinforced-wood"), ("boreal-pine", "blacksteel", "boreal-pine"),
             ("foundationbark", "abyssal-iron", "foundationbark"), ("foundationbark", "abyssal-iron", "foundationbark")]
CLUB_METAL = [("scrap-metal", "scrap-metal", "driftwood"), ("iron", "iron", "reinforced-wood"), ("blacksteel", "blacksteel", "boreal-pine"),
              ("abyssal-iron", "abyssal-iron", "foundationbark"), ("abyssal-iron", "abyssal-iron", "foundationbark")]


def _made(key, maker, function, material, tier, args, **kw):
    """A part built by its maker; a maker that does not make this part (no builder of that name) leaves it to
    Roundtable, as a mixed item of the game would."""
    if not hasattr(MAKERS.get(maker), function):
        maker = "roundtable"
    part = F.Part(key, maker, material, tier, **kw)
    getattr(MAKERS[maker], function)(part, *args)
    return part


def weapon(kind, tier, makers=("roundtable",) * 3, materials=None, key="w"):
    """The parts of a weapon: [(Part, matrix)] in the item's frame. makers: (main, guard, third)."""
    given, materials = materials, materials or LADDER[tier]
    out = []
    if kind in T.BLADES:
        spec = T.BLADES[kind]
        lift = MOVE(0, 0, -spec["hand"])
        main = _made(f"{key}.main", makers[0], "blade", materials[0], tier, (kind, spec), plain_body=True)
        guard = _made(f"{key}.guard", makers[1], "crossguard", materials[1], tier, (kind, spec))
        third = _made(f"{key}.third", makers[2], "sword_handle", materials[2], tier, (kind, spec))
        out = [(main, lift), (guard, lift), (third, lift)]
    elif kind in T.HAFTED:
        spec = T.HAFTED[kind]
        head = {"axe-head": "axe_head", "blunt-head": "blunt_head", "spearhead": "spearhead"}[spec["shape"]]
        main = _made(f"{key}.main", makers[0], head, materials[0], tier, (kind, spec))
        guard = _made(f"{key}.guard", makers[1], "butt_cap", materials[1], tier, (kind, spec))
        third = _made(f"{key}.third", makers[2], "haft", materials[2], tier, (kind, spec))
        out = [(main, MOVE(0, 0, spec["top"])), (guard, MOVE(0, 0, spec["butt"])), (third, MOVE(0, 0, 0))]
    elif kind in T.STAVES:
        spec = T.STAVES[kind]
        main = _made(f"{key}.main", makers[0], "staff_shaft", WOOD_LADDER[tier], tier, (kind, spec))
        guard = _made(f"{key}.guard", makers[1], "staff_caps", materials[1], tier, (kind, spec))
        out = [(main, MOVE(0, 0, 0)), (guard, MOVE(0, 0, 0))]
    elif kind in T.CLUBS:
        spec = T.CLUBS[kind]
        mats = given or (CLUB_METAL if os.environ.get("SHEET_CLUB") == "metal" else CLUB_WOOD)[tier]
        main = _made(f"{key}.main", makers[0], "club_body", mats[0], tier, (kind, spec))
        guard = _made(f"{key}.guard", makers[1], "club_cap", mats[1], tier, (kind, spec))
        third = _made(f"{key}.third", makers[2], "club_grip", mats[2], tier, (kind, spec))
        out = [(main, MOVE(0, 0, 0)), (guard, MOVE(0, 0, spec["butt"])), (third, MOVE(0, 0, 0))]
    elif kind in T.BOWS:
        spec = T.BOWS[kind]
        main = _made(f"{key}.main", makers[0], "bow_limbs", WOOD_LADDER[tier], tier, (kind, spec))
        guard = _made(f"{key}.guard", makers[1], "bow_grip", materials[1], tier, (kind, spec))
        third = _made(f"{key}.third", makers[2], "bow_string", "hemp-string", tier, (kind, spec))
        out = [(main, MOVE(0, 0, 0)), (guard, MOVE(0, 0, 0)), (third, MOVE(0, 0, 0))]
    elif kind in T.CROSSBOWS:
        import rt_xbow
        spec = T.CROSSBOWS[kind]
        main = _made(f"{key}.main", makers[0], "heft", WOOD_LADDER[tier], tier, (kind, spec))
        guard = _made(f"{key}.guard", makers[1], "mechanism", materials[1], tier, (kind, spec))
        third = _made(f"{key}.third", makers[2], "crossbow_string", "hemp-string", tier, (kind, spec))
        bolt = F.Part(f"{key}.bolt", "roundtable", "oakwood", 0)
        rt_xbow.bolt(bolt, spec)
        out = [(part, MOVE(0, 0, 0)) for part in (main, guard, third, bolt)]
    else:
        raise KeyError(kind)
    return out


def place(parts, matrix):
    objects = []
    for part, own in parts:
        for im, sharp in part.pieces:
            if im.f:
                objects.append(im.build(sharp=sharp, matrix=matrix @ own))
    return objects


def extent(kind):
    """(lowest z, highest z, widest x) of a type, roughly, for laying a row out."""
    if kind in T.BLADES:
        spec = T.BLADES[kind]
        return spec["hand"] * 0 - 0.2, spec["blade"], max(2 * spec["span"] + 0.06, 0.2)
    if kind in T.HAFTED:
        spec = T.HAFTED[kind]
        wide = {"axe": 0.40 * spec["head"], "mace": 0.20, "hammer": 0.32, "knob": 0.26, "flail": 0.30, "spear": 0.22}[spec["family"]]
        return spec["butt"], spec["top"] + 0.4, wide
    if kind in T.STAVES:
        return T.STAVES[kind]["butt"], T.STAVES[kind]["top"], 0.14
    if kind in T.CLUBS:
        return T.CLUBS[kind]["butt"] - 0.02, T.CLUBS[kind]["top"] + 0.02, 0.20
    if kind in T.BOWS:
        return -T.BOWS[kind]["half"], T.BOWS[kind]["half"], 0.36
    raise KeyError(kind)


def close(kind):
    """The z range of a type's close view (its hilt or head), in the item's frame."""
    if kind in T.BLADES:
        spec = T.BLADES[kind]
        low = spec["grip_top"] - spec["grip"] - 0.075 * spec["pommel"] - spec["hand"]
        return low, low + max(spec["grip"] + 0.34 * spec["orn"], 0.30)
    if kind in T.HAFTED:
        spec = T.HAFTED[kind]
        tall = {"axe": 0.30 * spec["head"], "mace": 0.30, "hammer": 0.30, "knob": 0.40, "flail": 0.30, "spear": 0.50}[spec["family"]]
        if spec.get("lance"):
            tall = 0.66
        high = spec["top"] + {"axe": 0.11 * spec["head"], "mace": 0.20, "hammer": 0.06, "knob": 0.30, "flail": 0.08, "spear": 0.36}[
            spec["family"]] + (0.09 if spec.get("lance") else 0.0)
        return high - tall - 0.04, high
    if kind in T.STAVES:
        return T.STAVES[kind]["top"] - 0.42, T.STAVES[kind]["top"] + 0.05
    if kind in T.CLUBS:
        return T.CLUBS[kind]["top"] - 0.38, T.CLUBS[kind]["top"] + 0.02
    if kind in T.BOWS:
        return -0.20, 0.24
    raise KeyError(kind)
