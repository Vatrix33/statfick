# GM3 step 9: what every maker's parts of a weapon type agree on, so parts by different makers join: where the hand is,
# where the guard sits, how long the grip is, how thick the blade's root and the haft are. Metres, the builders' frame.
#
# Blades: the hilt's frame has z = 0 at the guard's upper face (the blade begins at `root`, inside the guard); `gz` the
# guard's middle line, `grip_top` where the grip begins, `grip` its length, `hand` the main hand's middle (the item's
# origin), `hand2` the second hand's middle (two-handed types; the clips put it 0.14 m below the first).
BLADES = {
    "longsword": dict(shape="long-blade", handle="short-handle", blade=0.80, half=(0.0325, 0.0250), thick=(0.0150, 0.0105),
                      gz=-0.016, grip_top=-0.026, grip=0.118, rx=0.0142, ry=0.0118, span=0.108, orn=1.0, pommel=1.0),
    "dagger": dict(shape="short-blade", handle="short-handle", blade=0.30, half=(0.0215, 0.0170), thick=(0.0115, 0.0085),
                   gz=-0.012, grip_top=-0.020, grip=0.094, rx=0.0128, ry=0.0108, span=0.060, orn=0.62, pommel=0.78),
    "greatsword": dict(shape="heavy-blade", handle="short-handle", blade=1.10, half=(0.0480, 0.0390), thick=(0.0185, 0.0125),
                       gz=-0.019, grip_top=-0.031, grip=0.270, rx=0.0155, ry=0.0130, span=0.165, orn=1.30, pommel=1.25,
                       two=True),
    "zweihander": dict(shape="heavy-blade", handle="medium-handle", blade=1.20, half=(0.0400, 0.0310), thick=(0.0185, 0.0115),
                       gz=-0.018, grip_top=-0.030, grip=0.340, rx=0.0152, ry=0.0128, span=0.200, orn=1.30, pommel=1.25,
                       two=True, ring=1.06),
    "rapier": dict(shape="thin-blade", handle="short-handle", blade=0.92, half=(0.0155, 0.0100), thick=(0.0110, 0.0064),
                   gz=-0.010, grip_top=-0.018, grip=0.098, rx=0.0120, ry=0.0104, span=0.088, orn=0.72, pommel=0.82),
}
for _spec in BLADES.values():
    _spec["hand"] = _spec["grip_top"] - (0.062 if _spec.get("two") else _spec["grip"] / 2)
    if _spec.get("two"):
        _spec["hand2"] = _spec["hand"] - 0.14

# Hafted weapons: the haft runs from `butt` to `top` (z in the item's frame, the main hand at 0), `r` its radius; the
# head sits on its top and covers its last `socket`; the cap closes its butt. `head` scales the head.
HAFTED = {
    "axe": dict(shape="axe-head", handle="medium-handle", top=0.46, butt=-0.16, r=0.0150, socket=0.085, head=1.0, family="axe"),
    "greataxe": dict(shape="axe-head", handle="long-handle", top=1.00, butt=-0.30, r=0.0175, socket=0.115, head=1.35, family="axe",
                     two=True),
    "mace": dict(shape="blunt-head", handle="medium-handle", top=0.40, butt=-0.14, r=0.0150, socket=0.050, head=1.0, family="mace"),
    "greathammer": dict(shape="blunt-head", handle="long-handle", top=0.98, butt=-0.30, r=0.0180, socket=0.130, head=1.0,
                        family="hammer", two=True),
    "greatclub": dict(shape="blunt-head", handle="short-handle", top=0.36, butt=-0.13, r=0.0160, socket=0.045, head=1.0,
                      family="knob"),
    "flail": dict(shape="blunt-head", handle="short-handle", top=0.30, butt=-0.13, r=0.0150, socket=0.035, head=1.0, family="flail"),
    "spear": dict(shape="spearhead", handle="medium-handle", top=0.95, butt=-0.80, r=0.0140, socket=0.105, head=1.0, family="spear",
                  small=True, seat=0.045),
    "lance": dict(shape="spearhead", handle="long-handle", top=1.45, butt=-0.45, r=0.0165, socket=0.140, head=1.0, family="spear",
                  lance=True, two=True, seat=0.050),
}
for _spec in HAFTED.values():
    _spec["hand"] = 0.0
    if _spec.get("two"):
        _spec["hand2"] = -0.14

# The quarterstaff: its shaft is the main part, its reinforcement (caps and the strap under the hands) the guard; no
# third part.
STAVES = {
    "quarterstaff": dict(shape="staff-shaft", top=1.22, butt=-0.55, r=0.0165, two=True, hand=0.0, hand2=-0.14, cap=0.085),
}

# The club (Outlaw's only, Q56/Q57): one knotty length of wood, 0.60 m, the hand's middle at 0; `grip` the rag-wound
# span; its pommel a crude cap on the butt.
CLUBS = {
    "club": dict(shape="staff-shaft", handle="short-handle", top=0.46, butt=-0.14, r=0.0150, grip=(-0.096, 0.075), hand=0.0),
}

# Bows: the stave along Z, the arrow's way +X. The clips hold every bow alike: the stave passes `grip_x` ahead of the
# hand's middle (the item's origin) and the string runs `string_x` behind it, so the string hand finds it; `half` is
# half the bow's length, `grip` half the strap under the hand, `wide` and `deep` the limb's half width (Y) and half
# thickness (X) at the grip and at the tip.
BOWS = {
    "shortbow": dict(shape="small-limb", string="light-string", half=0.50, wide=(0.0165, 0.0085), deep=(0.0100, 0.0052)),
    "compoundbow": dict(shape="short-limb", string="strong-string", half=0.47, wide=(0.0180, 0.0120), deep=(0.0110, 0.0070),
                        compound=True),
    "longbow": dict(shape="long-limb", string="light-string", half=0.80, wide=(0.0170, 0.0080), deep=(0.0110, 0.0052)),
    "warbow": dict(shape="long-limb", string="strong-string", half=0.84, wide=(0.0200, 0.0095), deep=(0.0130, 0.0062), heavy=True),
    "ballistabow": dict(shape="long-limb", string="strong-string", half=0.90, wide=(0.0235, 0.0110), deep=(0.0150, 0.0072),
                        heavy=True),
}
for _spec in BOWS.values():
    _spec.update(grip_x=0.045, string_x=-0.16, grip=0.062, hand=0.0)

# The crossbow: held by a grip under its stock. The fist's line Z up through the grip, the bolt's way +X, the prod across
# Y. The clips' measures: the grip from `grip[0]` to `grip[1]` about the hand's middle (the item's origin), `grip_r` its
# radius; the stock's middle line `stock_z` above the hand, from `butt` to `front`; the other hand closes round the stock
# at `hand2_x`; the prod crosses at `prod_x`, `prod_half` to a side unspanned; the drawn string sits on the nut at `nut_x`.
CROSSBOWS = {
    "crossbow": dict(shape="heft", string="strong-string", butt=-0.24, front=0.42, stock_z=0.040, grip=(-0.055, 0.035), grip_r=0.0135,
                     hand=0.0, hand2_x=0.18, prod_x=0.38, prod_half=0.33, nut_x=0.085, two=True),
}
