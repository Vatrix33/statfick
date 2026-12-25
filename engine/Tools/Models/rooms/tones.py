# The rooms' colours (GM6 step C1): every material by its two tones, in the light and in the shadow (GP-11; the shadows warm and a little
# violet, as on the study's sheets), with the tones of its grain or stains. What a region changes is stone, mortar, brick, wood, beams,
# plaster, floor, cloth and trim (the old rooms' MATERIALS, Docs/Game/Survey/towns-trade.md, 8.1, brought into the new style); the rest,
# iron and leather, straw and skin, is the same everywhere.
#
# A row: lit, shade, then (kind, mark lit, mark shade) and what else stage.material takes.
import stage

EVERYWHERE = {
    "iron": ("#6d7284", "#34364a", dict(kind="metal", mark="#5d6072", mark_shade="#2b2c3e", gloss=0.55)),
    "iron-dark": ("#4d4f60", "#26273a", dict(kind="metal", mark="#434453", mark_shade="#1f1f30", gloss=0.35)),
    "steel": ("#dfe6ee", "#8f9db3", dict(kind="metal", mark="#ccd5e0", mark_shade="#8290a8", gloss=1.0, strength=0.5)),
    "brass": ("#f0c75e", "#b07a35", dict(gloss=1.0)),
    "copper": ("#d98a55", "#8a4a3a", dict(kind="metal", mark="#c57746", mark_shade="#7b4034", gloss=0.8, strength=0.6)),
    "leather": ("#9a6242", "#5c3530", dict(kind="stone", mark="#8b5539", mark_shade="#52302c", strength=0.6)),
    "leather-dark": ("#6b4032", "#3f2425", dict(kind="stone", mark="#5e372c", mark_shade="#371f21", strength=0.6)),
    "rope": ("#d8b981", "#8f6c50", {}),
    "straw": ("#edcf7f", "#a87c4a", {}),
    "straw-old": ("#cfae6b", "#8a6446", {}),
    "herb": ("#7f9a4e", "#46603f", {}),
    "herb-dry": ("#a08a4c", "#665039", {}),
    "herb-flower": ("#b98ac2", "#6f4e80", {}),
    "bark": ("#8b6547", "#523634", dict(kind="wood", mark="#6f4d38", mark_shade="#422a2b", grain=0.5)),
    "cut": ("#e8c48c", "#a47a58", dict(kind="stone", mark="#d6ac74", mark_shade="#94694c", strength=0.7)),
    "coal": ("#3a3340", "#1d1a28", {}),
    "ash": ("#b7a99c", "#6d6066", dict(kind="stone")),
    "water": ("#8fb6c0", "#3f5c74", dict(gloss=1.0)),
    "clay": ("#c9794f", "#7d443a", dict(kind="stone", mark="#b96c45", mark_shade="#6f3b34", strength=0.5)),
    "glaze": ("#4f8a86", "#2c4f5b", dict(gloss=0.8)),
    "linen": ("#f1e4c8", "#b8a2a4", {}),
    "red": ("#c8463a", "#7f2733", {}),
    "blue": ("#3f69ab", "#26407a", {}),
    "white": ("#fbf2e2", "#cdbfcf", {}),
    # What glows: its own light, the same by day and by night.
    "flame-out": ("#ff7a2a", "#ff7a2a", dict(glow=1.0)),
    "flame-mid": ("#ffae35", "#ffae35", dict(glow=1.0)),
    "flame-in": ("#ffe48a", "#ffe48a", dict(glow=1.0)),
    "ember": ("#ff6a24", "#ff6a24", dict(glow=1.0)),
    "hot": ("#ffd76a", "#ffd76a", dict(glow=1.0)),
    "spark": ("#fff0b4", "#fff0b4", dict(glow=1.0)),
    "lantern-glass": ("#ffd98a", "#ffd98a", dict(glow=1.0)),
    # Out of doors (figure 0.5: the painter lights it by its own sun).
    "far-hill": ("#a9c7c4", "#8fb0b8", dict(figure=0.5)),
    "hill": ("#9cc27c", "#6f9f78", dict(figure=0.5)),
    "meadow": ("#a9cb62", "#6d9b57", dict(figure=0.5, kind="earth", mark="#93b954", mark_shade="#5d8a50")),
    "path": ("#e2c990", "#ab8f72", dict(figure=0.5, kind="earth", mark="#cfb37c", mark_shade="#9a7e68")),
    "leaves": ("#8fbf52", "#4d8650", dict(figure=0.5)),
    "leaves-deep": ("#6fa048", "#3b6d49", dict(figure=0.5)),
    "trunk": ("#93694c", "#5b3f3f", dict(figure=0.5)),
    "fence": ("#c09a70", "#7c5b52", dict(figure=0.5)),
    "roof-far": ("#c8694a", "#8c4543", dict(figure=0.5)),
    "wall-far": ("#f0dfbc", "#b9a29c", dict(figure=0.5)),
}

REGIONS = {
    # The oak lands (Alder Vale, Verdant Reach, Stormwake): brown field stones, warm lime, red cloth.
    "oak": {
        "stone": ("#bba68c", "#776460", dict(kind="stone", mark="#a48e76", mark_shade="#68554f")),
        "mortar": ("#6f5b50", "#43342f", dict(kind="plaster", mark="#604d44", mark_shade="#392c2a")),
        "brick": ("#bd6d48", "#713834", dict(kind="stone", mark="#a85c3d", mark_shade="#62302f", strength=0.8)),
        "wood": ("#b07a48", "#6b4433", dict(kind="wood", mark="#93613a", mark_shade="#58362b")),
        "beam": ("#83553a", "#482c2b", dict(kind="wood", mark="#6b422f", mark_shade="#3a2224")),
        "plaster": ("#ecd8b2", "#a88a7e", dict(kind="plaster", mark="#dcc198", mark_shade="#997a70")),
        "floor": ("#ae8c67", "#66504a", dict(kind="earth", mark="#99784f", mark_shade="#584340")),
        "flag": ("#b3a38f", "#6f605f", dict(kind="stone", mark="#9f8e7b", mark_shade="#615252")),
        "cloth": ("#b8433a", "#752733", {}),
        "trim": ("#e6bd5c", "#a87438", dict(gloss=0.8)),
        "board": ("#ead9b6", "#a6909a", dict(kind="wood", mark="#dcc79f", mark_shade="#968089", strength=0.6)),
        "paint": ("#73947f", "#41595b", dict(kind="wood", mark="#658672", mark_shade="#384e51", strength=0.6)),
    },
    # The dry lands (Saffron Expanse, Deep Desert): dressed yellow sandstone, pale acacia, burnt orange cloth.
    "sandstone": {
        "stone": ("#e3bf86", "#a07459", dict(kind="stone", mark="#d2aa70", mark_shade="#90664f")),
        "mortar": ("#a98458", "#694b3c", dict(kind="plaster", mark="#99754c", mark_shade="#5d4236")),
        "brick": ("#d08a52", "#864c38", dict(kind="stone", mark="#bd7845", mark_shade="#754032", strength=0.8)),
        "wood": ("#cb9a5e", "#7f573e", dict(kind="wood", mark="#b0804a", mark_shade="#6b4734")),
        "beam": ("#a06c42", "#5d3a30", dict(kind="wood", mark="#885936", mark_shade="#4d2f29")),
        "plaster": ("#f6e1b4", "#bd9678", dict(kind="plaster", mark="#ebcf9a", mark_shade="#ad8569")),
        "floor": ("#dcb67d", "#8f6a52", dict(kind="earth", mark="#cba268", mark_shade="#7f5c48")),
        "flag": ("#dcbd8c", "#94705a", dict(kind="stone", mark="#caa876", mark_shade="#84624f")),
        "cloth": ("#d6702f", "#8c3c2c", {}),
        "trim": ("#f0c451", "#b57b32", dict(gloss=0.8)),
        "board": ("#f5e4bb", "#bd9d8a", dict(kind="wood", mark="#e9d2a2", mark_shade="#ad8c7c", strength=0.6)),
        "paint": ("#5ea8a0", "#396972", dict(kind="wood", mark="#51988f", mark_shade="#305b66", strength=0.6)),
        "far-hill": ("#e7c79a", "#d0a88c", dict(figure=0.5)),
        "hill": ("#eac78a", "#c89a72", dict(figure=0.5)),
        "meadow": ("#efd294", "#caa070", dict(figure=0.5, kind="earth", mark="#e3c180", mark_shade="#ba9064")),
        "path": ("#f6e2ae", "#d0ad82", dict(figure=0.5, kind="earth", mark="#e9cf94", mark_shade="#bf9a74")),
        "leaves": ("#b3b65a", "#74804a", dict(figure=0.5)),
        "leaves-deep": ("#93994c", "#5d6a42", dict(figure=0.5)),
    },
    # The mountains (the three Stoneveil regions): blue granite, dark fir, grey lime, blue cloth.
    "granite": {
        "stone": ("#a7b0bd", "#626880", dict(kind="stone", mark="#929cab", mark_shade="#555a72")),
        "mortar": ("#626776", "#393c4e", dict(kind="plaster", mark="#555a68", mark_shade="#313344")),
        "brick": ("#a06a5c", "#5f3a42", dict(kind="stone", mark="#8d5a4f", mark_shade="#52313a", strength=0.8)),
        "wood": ("#a27a56", "#5f463f", dict(kind="wood", mark="#876345", mark_shade="#4f3936")),
        "beam": ("#6e4f40", "#3d2b32", dict(kind="wood", mark="#5a3f34", mark_shade="#31222a")),
        "plaster": ("#e0dccf", "#9a92a0", dict(kind="plaster", mark="#cdc7ba", mark_shade="#8a8293")),
        "floor": ("#98949a", "#575468", dict(kind="earth", mark="#858188", mark_shade="#4a475b")),
        "flag": ("#a9adb6", "#646679", dict(kind="stone", mark="#979ba5", mark_shade="#57596c")),
        "cloth": ("#3f6aa6", "#27406f", {}),
        "trim": ("#d8d5c4", "#8f8a90", dict(gloss=0.8)),
        "board": ("#ddd9cd", "#928ca0", dict(kind="wood", mark="#cbc6b9", mark_shade="#827c91", strength=0.6)),
        "paint": ("#7b92b0", "#495875", dict(kind="wood", mark="#6b829f", mark_shade="#3f4d68", strength=0.6)),
        "far-hill": ("#dfe8f0", "#9fb2cf", dict(figure=0.5)),
        "hill": ("#93ab9a", "#61808a", dict(figure=0.5)),
        "meadow": ("#a4b68a", "#66836f", dict(figure=0.5, kind="earth", mark="#90a479", mark_shade="#587463")),
        "path": ("#cfc9bd", "#908a94", dict(figure=0.5, kind="earth", mark="#bbb5aa", mark_shade="#7f7a85")),
        "leaves": ("#5f8f6c", "#335c5a", dict(figure=0.5)),
        "leaves-deep": ("#4a7560", "#284b50", dict(figure=0.5)),
    },
}

NAMES = list(EVERYWHERE) + [name for name in REGIONS["oak"]]
NUMBER = {name: index for index, name in enumerate(NAMES)}
made = {}


def mixed(a, b, t):
    """A hex colour the share `t` of the way from one to another."""
    return "#" + "".join(f"{round(int(a[i:i + 2], 16) * (1 - t) + int(b[i:i + 2], 16) * t):02x}" for i in (1, 3, 5))


def add(name, lit, shade, **more):
    """A material of one room's or one person's own; gives its number."""
    if name not in NUMBER:
        NUMBER[name] = len(NAMES)
        NAMES.append(name)
    made[name] = (lit, shade, more)
    return NUMBER[name]


def material(number, region):
    """The Blender material of a number in a region (made once)."""
    import bpy
    name = NAMES[number]
    known = bpy.data.materials.get(name)
    if known:
        return known
    lit, shade, more = made.get(name) or REGIONS[region].get(name) or EVERYWHERE[name]
    return stage.material(name, lit, shade, number=number, **more)


class _Mats:
    """`M.iron`, `M["iron-dark"]`: a material's number."""

    def __getitem__(self, name):
        return NUMBER[name]

    def __getattr__(self, name):
        return NUMBER[name.replace("_", "-")]


M = _Mats()
