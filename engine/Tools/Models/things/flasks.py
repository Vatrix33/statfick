# The flasks (GM6 step C4): 50 potions and 12 poisons from one system, so that each tells what it is without its colour:
#   the shape     what it does: life, mana, might, magic, guard, ward, speed, cure; poisons have one of their own
#   the sign      on the label, exactly what: a wave, an anchor, a snail (none on the ten Health and Mana Potions)
#   the finish    its rarity: twine and cork; wax and copper; silver and a glass ball; gold, scrolls and a cut stone; a crown of
#                 rays, a glowing stone. Each step adds a piece to the outline
#   the glass     a potion's is pale with a pale label, a poison's dark with horns and a black label
#   the colour    of what is in it, on top of all that
import math

from mathutils import Matrix, Vector

import emblems
import kit as W
from kit import GOLD, SILVER, COPPER, IRON, Blown, Puffed, Revolved, Thing, around, bright, disc, glint, lay, lerp, mix, plate, shade, star, stroke

K = W.K
RARITIES = ["common", "uncommon", "rare", "epic", "legendary"]
SCALE = 0.05                    # metres to a unit: a body is about two units wide

# id (without `consumable-`): shape, rarity step, what is in it (its colour), sign, and what is special about the content.
FLASKS = {
    "potion-of-lesser-health": ("life", 0, "#e2343c", None, {}),
    "potion-of-health": ("life", 1, "#e2343c", None, {}),
    "potion-of-greater-health": ("life", 2, "#e2343c", None, {}),
    "potion-of-superior-health": ("life", 3, "#e2343c", None, {}),
    "potion-of-ultimate-health": ("life", 4, "#e2343c", None, {}),
    "mending-draught": ("life", 0, "#f0869a", "leaf", {}),
    "bloodroot-tonic": ("life", 1, "#a8283a", "drop", {}),
    "elixir-of-renewal": ("life", 2, "#ff7a8c", "sprout", {"swirl": True}),
    "phoenix-tonic": ("life", 3, "#ff8a2c", "phoenix", {"swirl": True}),
    "undying-draught": ("life", 4, "#f6d9ea", "infinity", {"swirl": True}),

    "potion-of-lesser-mana": ("mana", 0, "#3f74ea", None, {}),
    "potion-of-mana": ("mana", 1, "#3f74ea", None, {}),
    "potion-of-greater-mana": ("mana", 2, "#3f74ea", None, {}),
    "potion-of-superior-mana": ("mana", 3, "#3f74ea", None, {}),
    "potion-of-ultimate-mana": ("mana", 4, "#3f74ea", None, {}),
    "manaflow-tonic": ("mana", 1, "#4fc0ec", "spiral", {}),

    "draught-of-vigor": ("might", 0, "#e8963c", "hammer", {}),
    "elixir-of-might": ("might", 1, "#e06c2c", "bull", {}),
    "berserkers-brew": ("might", 2, "#c43a24", "axe", {"foam": True}),
    "piercing-draught": ("might", 2, "#a8743a", "pierce", {}),
    "duelists-draught": ("might", 2, "#ecc53e", "swords", {}),
    "potion-of-precision": ("might", 1, "#f0d872", "target", {}),
    "hawkeye-drops": ("might", 0, "#e6d9a2", "eye", {}),
    "titans-draught": ("might", 3, "#c05a30", "mountain", {}),
    "giantsbane-draught": ("might", 3, "#742442", "sword", {}),
    "elixir-of-ascendance": ("might", 4, "#ffc83c", "crown", {"swirl": True}),

    "mindspark-tonic": ("magic", 0, "#b58cf0", "spark", {}),
    "arcane-draught": ("magic", 1, "#9458e8", "wand", {}),
    "sorcerers-philtre": ("magic", 2, "#c048d8", "orbit", {"swirl": True}),
    "archmages-elixir": ("magic", 3, "#5a48d0", "hat", {"stars": True}),

    "barkskin-tonic": ("guard", 0, "#96793e", "tree", {}),
    "stoneskin-potion": ("guard", 1, "#98a0ae", "bricks", {}),
    "spellward-potion": ("guard", 1, "#7488dc", "barred", {}),
    "potion-of-steadfastness": ("guard", 2, "#33608e", "anchor", {}),
    "bulwark-potion": ("guard", 2, "#8ccbe6", "tower", {}),
    "elixir-of-the-unbroken": ("guard", 3, "#d4e4ec", "diamond", {}),

    "emberward-tonic": ("ward", 0, "#f0602c", "flame", {}),
    "tidal-ward": ("ward", 1, "#46b4e0", "wave", {}),
    "storm-ward": ("ward", 1, "#f2dc4a", "bolt", {}),
    "grave-ward": ("ward", 1, "#7f8f7a", "tomb", {}),
    "prismatic-ward": ("ward", 2, "#5ac8a0", "prism", {"bands": ["#8a5ae0", "#4a8cf0", "#4cc48a", "#f2d848", "#f08a3a", "#e84a52"]}),

    "swiftwind-draught": ("speed", 0, "#9ee6c6", "whirl", {}),
    "catseye-potion": ("speed", 1, "#c4d638", "cat", {}),
    "wraithstep-elixir": ("speed", 2, "#c2cce8", "ghost", {"swirl": True}),
    "draught-of-haste": ("speed", 3, "#36d2ba", "haste", {"swirl": True}),

    "antidote": ("cure", 0, "#cfe8b4", "plus", {}),
    "clarity-draught": ("cure", 1, "#e4f2fa", "sun", {}),
    "purging-elixir": ("cure", 2, "#f6efd2", "chalice", {}),
    "panacea": ("cure", 4, "#fff0a4", "flower", {"stars": True}),
    "elixir-of-kinship": ("cure", 4, "#f0709c", "kin", {"swirl": True}),

    "toxic-vial": ("poison", 0, "#86cc3c", "skull", {}),
    "blinding-powder": ("poison", 0, "#e0d2a4", "blind", {"powder": True}),
    "corrosive-flask": ("poison", 1, "#d6e034", "corrode", {}),
    "enfeebling-vial": ("poison", 1, "#a08a62", "broken", {}),
    "viper-flask": ("poison", 1, "#4cb848", "snake", {}),
    "sluggards-dust": ("poison", 1, "#9aa8b0", "snail", {"powder": True}),
    "paralytic-toxin": ("poison", 2, "#86ecdc", "spider", {}),
    "hexing-vial": ("poison", 2, "#b45ae0", "hex", {}),
    "wyrmbane-venom": ("poison", 2, "#b02c38", "claws", {}),
    "mindrot-toxin": ("poison", 2, "#e08cb4", "mind", {"swirl": True}),
    "plague-bomb": ("poison", 3, "#a8b43a", "fly", {}),
    "deathcap-essence": ("poison", 3, "#dcd2ee", "deathcap", {}),
}


# What the page's questions show beside them: the shape by rarity as the old game had it (`@tier`), no label (`@bare`), and an
# ingredient's liquid in a flask.
TIERS = ["cure", "might", "magic", "ward", "guard"]
OTHERS = {"troll-blood@flask": ("cure", 0, "#338054", None, {})}


def described(name):
    if name in OTHERS:
        return OTHERS[name]
    name, _, other = name.partition("@")
    shape, step, colour, sign, special = FLASKS[name]
    if other == "tier":
        shape = TIERS[step]
    if other == "bare":
        sign = None
    return shape, step, colour, sign, special


# ------------------------------------------------------------------------------------------------- the shapes

def heart():
    """A puffed heart (the well-known surface of the sixth degree), a little stouter than the formula's, its point blunted."""
    def inside(x, y, z):
        a = x * x + 2.6 * y * y + z * z - 1
        return a * a * a - 2.3 * x * x * z ** 3 - 0.11 * y * y * z ** 3 < 0
    memory = {}

    def reach(d):
        key = (round(abs(d.x), 5), round(abs(d.y), 5), round(d.z, 5))
        if key not in memory:
            lo, hi = 0.0, 1.9
            for _ in range(30):
                mid = (lo + hi) / 2
                lo, hi = (mid, hi) if inside(d.x * mid, d.y * mid, d.z * mid) else (lo, mid)
            memory[key] = lo * 0.90
        return memory[key]
    return Puffed(reach, centre=(0, 0.90))


SHAPES = {
    # body, neck (its foot's height), label (its middle's height, its half size), the fill's height
    "life": (heart, 1.66, (0.98, 0.47), 1.66),
    "mana": (lambda: Revolved([(0.46, 0.0), (0.80, 0.06), (1.08, 0.40), (1.04, 0.78), (0.72, 1.14), (0.44, 1.42), (0.30, 1.64)]), 1.58, (0.62, 0.52), 1.00),
    "might": (lambda: Revolved([(0.80, 0.0, True), (0.92, 0.10), (0.96, 0.30), (0.96, 1.02), (0.88, 1.26), (0.52, 1.42), (0.30, 1.50)], power=5.0, deep=0.72), 1.46, (0.68, 0.54), 1.10),
    "magic": (lambda: Revolved([(0.98, 0.0, True), (1.20, 0.10), (1.18, 0.26), (0.86, 0.72), (0.54, 1.16), (0.33, 1.46), (0.30, 1.60)]), 1.54, (0.62, 0.42), 0.96),
    "guard": (lambda: Blown([(0.0, 1.56), (0.52, 1.54), (0.98, 1.62, True), (1.02, 1.0), (0.78, 0.42), (0.34, 0.03), (0.0, -0.02), (-0.34, 0.03), (-0.78, 0.42), (-1.02, 1.0),
                             (-0.98, 1.62, True), (-0.52, 1.54)], centre=(0, 0.92), depth=0.50, flat=4.0, rings=8), 1.50, (0.94, 0.54), 1.30),
    "ward": (lambda: Revolved([(0.52, 0.0, True), (0.98, 0.44, True), (0.98, 1.14, True), (0.60, 1.52, True), (0.30, 1.66, True)], sides=6, per=1), 1.62, (0.79, 0.46), 1.16),
    "speed": (lambda: Leaning([(0.44, 0.0), (0.80, 0.06), (1.04, 0.42), (0.98, 0.80), (0.66, 1.14), (0.42, 1.42), (0.30, 1.64)], 0.62), 1.58, (0.60, 0.50), 1.00),
    "cure": (lambda: Revolved([(0.46, 0.0), (0.76, 0.10), (1.00, 0.48), (1.06, 0.88), (0.92, 1.30), (0.60, 1.60), (0.30, 1.74)]), 1.70, (0.84, 0.54), 1.16),
    "poison": (lambda: Revolved([(0.50, 0.0), (0.84, 0.08), (1.10, 0.42), (1.08, 0.74), (0.78, 1.06), (0.44, 1.26), (0.30, 1.42)], deep=0.9), 1.38, (0.62, 0.50), 0.90),
}


class Leaning(Revolved):
    """A flask that leans as if it ran: its upper part swept to the right."""

    def __init__(self, profile, sweep):
        super().__init__(profile)
        self.sweep = sweep

    def shift(self, z):
        u = max(0.0, (z - 0.35) / 1.30)
        return self.sweep * u ** 1.7 - 0.16

    def ring(self, r, z):
        return [p + Vector((self.shift(z), 0, 0)) for p in super().ring(r, z)]

    def front(self, x, z, lift=0.0):
        return super().front(x - self.shift(z), z, lift) + Vector((self.shift(z), 0, 0))

    def skin(self, im, mat, inset=0.0, grow=0.0):
        curve = W.thinned(self.offset(inset - grow))
        rings = [im.add(self.ring(max(r, 1e-4), z)) for r, z in curve]
        for a, b in zip(rings, rings[1:]):
            im.bridge(a, b, mat)
        im.fan(rings[0], Vector((self.shift(curve[0][1]), 0, curve[0][1])), mat, flip=True)
        im.fan(rings[-1], Vector((self.shift(curve[-1][1]), 0, curve[-1][1])), mat)

    def polar(self, a, s):
        x, z = super().polar(a, s)
        return x + self.shift(z), z


# ------------------------------------------------------------------------------------------------- the pieces

def turned(im, start, matrix):
    """The points added since `start` carried by a matrix (the neck and all on it, on a flask that leans)."""
    for i in range(start, len(im.v)):
        im.v[i] = matrix @ im.v[i]


class Flask:
    def __init__(self, name):
        self.family, self.step, self.colour, self.sign, self.special = described(name)
        self.t = Thing(name, SCALE)
        make, self.neck, self.label, self.level = SHAPES[self.family]
        self.body = make()
        self.poison = self.family == "poison"
        lean = isinstance(self.body, Leaning)
        # What stands on the neck stands on this: straight up, or along the lean.
        self.up = Matrix.Translation((self.body.shift(self.neck) if lean else 0.0, 0, self.neck)) @ Matrix.Rotation(math.radians(24 if lean else 0), 4, "Y") @ Matrix.Diagonal((1, 1, 1, 1) if self.step < 3 else (0.84, 0.84, 0.76, 1))
        self.lip = 0.29         # the neck's height over its foot
        self.tones()
        self.glass()
        self.content()
        self.dress()
        self.stopper()
        if self.sign:
            self.write()

    # ---------------------------------------------------------------------------- tones
    def tones(self):
        tone, flat = self.t.tones.tone, self.t.tones.flat
        glow = [0, 0, 0.16, 0.26, 0.36][self.step]
        c = self.colour
        if self.special.get("powder"):
            tone("liquid", c, shade(c, 0.74))
            tone("liquid.top", bright(c, 0.35), c)
        else:
            tone("liquid", c, shade(c, 0.60), band=0.26, glow=(c, glow))
            tone("liquid.top", bright(c, 0.40), mix(c, bright(c), 0.4), glow=(c, glow))
        flat("liquid.light", bright(c, 0.46), glow=(c, glow))
        if self.poison:
            tone("glass.far", "#8d7f9e", "#5d5272")
            tone("glass", "#a595b4", "#5f5474", shine=("#ffffff", 0.3, 0.9))
            flat("glint", "#efe6ff")
            tone("thorn", "#54476a", "#322a47", shine=("#d9c8ff", 0.34, 0.8))
            tone("label", "#33293e", "#221b2d")
            tone("wax", "#3a3046", "#241d30", shine=("#a996c4", 0.36, 0.7))
            flat("sign", "#dff27c", glow=("#b8e84a", [0, 0, 0.18, 0.32, 0.5][self.step]))
        else:
            tone("glass.far", "#d3e8ea", "#a3c3cf")
            tone("glass", "#e9f5f4", "#a9c6d0", shine=("#ffffff", 0.3, 0.9))
            flat("glint", "#ffffff")
            tone("label", "#f6ead0", "#d0b796")
            wax = "#9c2c48"
            tone("wax", wax, shade(wax), shine=("#ffd2c4", 0.36, 0.7))
            flat("sign", "#4a2a38")
        tone("cork", "#cda072", "#94644a")
        tone("twine", "#d9bd8c", "#a07c54")
        for metal in (GOLD, SILVER, COPPER, IRON):
            self.t.metal(metal)
        tone("silver.deep", "#9aa6ba", "#6a7490")
        tone("gold.deep", "#c08a3a", "#8a5a30")
        gem = self.colour if self.step >= 3 else mix(self.colour, "#ffffff", 0.1)
        tone("gem", gem, shade(gem, 0.62), band=0.22, shine=("#ffffff", 0.30, 0.55), glow=(gem, [0, 0, 0.2, 0.6, 1.0][self.step]))
        tone("gem.light", bright(gem, 0.5), gem, band=0.22, glow=(gem, [0, 0, 0.2, 0.6, 1.0][self.step]))

    # ---------------------------------------------------------------------------- glass and what is in it
    def glass(self):
        shell = self.t.far_side()
        self.body.skin(shell, "glass.far")
        neck = self.t.far_side()
        K.lathe(neck, [(0.30, -0.12), (0.29, 0.1), (0.30, self.lip)], seg=around(0.3), mat="glass.far", axis_matrix=self.up)
        lip = self.t.piece()
        K.torus(lip, 0.33, 0.065, "glass", seg=around(0.4), around=8, matrix=self.up @ K.MOVE(0, 0, self.lip))
        marks = self.t.marks()
        b = self.body
        if self.family == "guard":
            glint(marks, b, "glint", 152, 190, 0.86, 0.036)
            glint(marks, b, "glint", 196, 203, 0.86, 0.030)
        elif self.family == "ward":
            pass                # its facets
        elif self.family == "life":
            glint(marks, b, "glint", 118, 165, 0.82, 0.045)
            glint(marks, b, "glint", 174, 182, 0.82, 0.036)
        else:
            glint(marks, b, "glint", 140, 186, 0.83, 0.045)
            glint(marks, b, "glint", 196, 205, 0.83, 0.036)

    def content(self):
        body, special = self.body, self.special
        inset = 0.105
        im = self.t.piece()
        if special.get("powder"):
            W.filled(im, body, inset, self.level - 0.12, "liquid", "liquid.top", wave=-0.10)
            grains = self.t.marks()
            for x, z, r in ((-0.52, 0.34, 0.05), (0.46, 0.26, 0.04), (0.62, 0.52, 0.05), (-0.66, 0.60, 0.04), (0.30, 0.13, 0.04), (-0.24, 0.12, 0.05)):
                lay(grains, body, [disc(x, z, r, 8)], "liquid.light", lift=-inset + 0.012)
            return
        bands = special.get("bands")
        if bands:
            # Six colours that never mix, the lowest first.
            lo, hi = body.bottom + inset, self.level
            for k, c in enumerate(bands):
                self.t.tones.tone(f"liquid.{k}", c, shade(c, 0.62), band=0.26, glow=(c, 0.22))
                self.t.tones.tone(f"liquid.{k}.top", bright(c, 0.4), c)
            for k in range(len(bands)):
                z0, z1 = lerp(lo, hi, k / len(bands)), lerp(lo, hi, (k + 1) / len(bands))
                layer = K.IM("layer")
                W.filled(layer, body, inset, z1, f"liquid.{k}", f"liquid.{k}.top")
                keep = [i for i, f in enumerate(layer.f) if max(layer.v[j].z for j in f) > z0 + 1e-4]
                # The skin below this layer belongs to the one before.
                start = im.add(layer.v)[0]
                for i in keep:
                    im.face([start + j for j in layer.f[i]], layer.m[i])
            return
        W.filled(im, body, inset, self.level, "liquid", "liquid.top")
        marks = self.t.marks()
        under = -inset + 0.010
        # The light that comes through gathers low on the far side from the sun, as drawn flasks have it.
        if self.family not in ("ward",):
            points = [body.polar(a, 0.74) for a in (-62, -48, -34, -20, -8)]
            lay(marks, body, [stroke(points, 0.055)], "liquid.light", lift=under)
        if special.get("swirl"):
            for z0, z1, w in ((0.30, 0.52, 0.045), (0.62, 0.86, 0.040)):
                line = []
                for k in range(9):
                    u = k / 8
                    z = lerp(z0, z1, u) + 0.05 * math.sin(u * math.pi * 2)
                    x = lerp(-0.78, 0.78, u) * body.half(z)
                    line.append((x + (body.shift(z) if isinstance(body, Leaning) else 0), z))
                lay(marks, body, [stroke(line, w)], "liquid.light", lift=under)
        if special.get("stars"):
            for x, z, r in ((-0.70, 0.40, 0.10), (0.72, 0.66, 0.12), (-0.60, 0.96, 0.08), (0.52, 0.24, 0.07)):
                lay(marks, body, [star(x, z, r)], "liquid.light", lift=under)
        # Bubbles under the surface.
        shift = body.shift(self.level) if isinstance(body, Leaning) else 0
        for x, dz, r in ((0.44, 0.12, 0.055), (0.60, 0.26, 0.036), (-0.36, 0.10, 0.036)):
            z = self.level - dz
            lay(marks, body, [disc(x * body.half(z) + shift, z, r, 12)], "liquid.light", lift=under)
        if special.get("foam"):
            foam = self.t.piece()
            self.t.tones.tone("foam", "#fff1e0", "#e8b8a0")
            for k in range(14):
                a = 2 * math.pi * k / 14 + 0.2
                r = (body.half(self.level) - inset - 0.08) * (1.0 if k % 2 else 0.62)
                W.bead(foam, (math.cos(a) * r, math.sin(a) * r * 0.7, self.level + 0.02), 0.13 if k % 2 else 0.10, "foam")

    # ---------------------------------------------------------------------------- the finish
    def foot(self, metal, r, h):
        im = self.t.piece()
        base = self.body.half(self.body.bottom + 0.1)
        x = self.body.shift(0) if isinstance(self.body, Leaning) else 0.0
        r = max(min(r, base * 1.02), 0.34)
        K.lathe(im, [(0.0, -h), (r + 0.13, -h), (r + 0.15, -h + 0.05), (r + 0.05, -h + 0.075), (r + 0.03, -h + 0.10), (r + 0.02, 0.03), (r - 0.01, 0.07), (r - 0.06, 0.095), (0.0, 0.10)], seg=around(r), mat=metal,
                axis_matrix=Matrix.Translation((x, 0, 0)))

    def dress(self):
        t, step, up = self.t, self.step, self.up
        if self.poison:
            self.thorns()
        if step == 0:
            tie = t.piece()
            for z in (0.02, 0.10):
                K.torus(tie, 0.325, 0.045, "twine", seg=around(0.37), around=6, matrix=up @ K.MOVE(0, 0, z))
            # The bow's two ends.
            start = len(tie.v)
            K.tube(tie, [(0.20, -0.26, 0.06), (0.34, -0.40, -0.02), (0.38, -0.44, -0.20)], [0.035, 0.035, 0.028], seg=6, mat="twine")
            K.tube(tie, [(0.18, -0.28, 0.05), (0.20, -0.42, -0.08), (0.14, -0.46, -0.24)], [0.035, 0.035, 0.028], seg=6, mat="twine")
            turned(tie, start, up)
            return
        metal = {1: COPPER, 2: SILVER, 3: GOLD, 4: GOLD}[step]
        if self.poison and step == 1:
            metal = IRON
        collar = t.piece()
        K.lathe(collar, [(0.31, -0.06), (0.39, -0.055), (0.415, -0.03), (0.425, 0.01), (0.415, 0.05), (0.385, 0.10), (0.365, 0.15), (0.375, 0.185), (0.395, 0.205), (0.31, 0.225)], seg=around(0.42), mat=metal, axis_matrix=up)
        if step >= 2:
            self.foot(metal, 0.52, 0.08 if step == 2 else 0.11)
        if step == 3:
            self.scrolls(metal, 1.0)
        if step == 4:
            self.scrolls(metal, 1.18)
            self.rays(metal)

    def scrolls(self, metal, size):
        """A scroll at each shoulder, from the collar out and back to the body."""
        im = self.t.piece()
        start = len(im.v)
        for side in (-1, 1):
            line = []
            for k in range(24):
                u = k / 23
                a = math.radians(lerp(200, -250, u))
                r = lerp(0.36, 0.09, u ** 0.8) * size
                line.append((side * (0.40 + 0.33 * size + r * math.cos(a)), -0.02, 0.10 + 0.05 * size + r * math.sin(a)))
            K.tube(im, line, [lerp(0.045, 0.075, math.sin(math.pi * min(k / 17, 1))) for k in range(24)], seg=8, mat=metal, reference=(0, 1, 0))
            W.bead(im, line[-1], 0.10, metal)
        turned(im, start, self.up)

    def rays(self, metal):
        """The legendary crown of rays behind the stopper."""
        im = self.t.piece(sharp=30)
        cz = self.lip + 0.30
        outline = []
        count = 12
        for k in range(count):
            a = 2 * math.pi * k / count + math.pi / 2
            long = 0.72 if k % 2 == 0 else 0.58
            half = math.pi / count
            outline.append((0.44 * math.cos(a - half), cz + 0.44 * math.sin(a - half)))
            outline.append((long * math.cos(a), cz + long * math.sin(a)))
        start = len(im.v)
        K.slab(im, outline, 0.07, 0.022, mat=metal, y=0.10)
        turned(im, start, self.up)

    def thorns(self):
        """A poison's horns: dark glass, out of its shoulders."""
        im = self.t.piece()
        for side in (-1, 1):
            line = W.smooth([(0.60, 0.70), (0.96, 0.76), (1.20, 0.90), (1.34, 1.18), (1.30, 1.54)], 3)
            wide = W.smooth([(0, 0.10), (1, 0.21), (2, 0.16), (3, 0.095), (4, 0.004)], 3)
            K.tube(im, [(side * x, -0.03 * k / len(line), z) for k, (x, z) in enumerate(line)], [max(w, 0.003) for _, w in wide], seg=12, mat="thorn")

    # ---------------------------------------------------------------------------- the stopper
    def stopper(self):
        t, step, up, lip = self.t, self.step, self.up, self.lip
        if step <= 1:
            cork = t.piece(sharp=40)
            K.lathe(cork, [(0.0, -0.04), (0.235, -0.04), (0.265, lip), (0.31, lip + 0.22), (0.27, lip + 0.26), (0.0, lip + 0.26)], seg=around(0.3), mat="cork", axis_matrix=up)
            if step == 0:
                specks = t.marks()
                self.t.tones.flat("cork.dark", "#8a5a44")
                for x, z, r in ((-0.12, 0.12, 0.028), (0.10, 0.19, 0.024), (0.02, 0.07, 0.02), (0.17, 0.08, 0.02)):
                    points, faces = W.sheet([disc(x, z, r, 8)], 1)
                    ids = specks.add([up @ Vector((px, -math.sqrt(max(0.30 ** 2 - px * px, 0)) - 0.004, lip + pz)) for px, pz in points])
                    for f in faces:
                        specks.face([ids[i] for i in f], "cork.dark")
                return
            wax = t.piece(sharp=60)
            K.lathe(wax, [(0.385, lip - 0.03), (0.40, lip + 0.02), (0.375, lip + 0.10), (0.36, lip + 0.25), (0.30, lip + 0.32), (0.0, lip + 0.34)], seg=around(0.4), mat="wax", axis_matrix=up)
            start = len(wax.v)
            for a, down in ((-150, 0.20), (-112, 0.10), (-78, 0.26), (-40, 0.13), (30, 0.2), (100, 0.16)):
                c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
                K.tube(wax, [(0.36 * c, 0.36 * s, lip + 0.06), (0.375 * c, 0.375 * s, lip - 0.02), (0.36 * c, 0.36 * s, lip - down)], [0.075, 0.07, 0.055], seg=8, mat="wax")
                W.bead(wax, (0.36 * c, 0.36 * s, lip - down), 0.065, "wax")
            turned(wax, start, up)
            return
        metal = SILVER if step == 2 else GOLD
        cup = t.piece()
        K.lathe(cup, [(0.0, lip - 0.05), (0.34, lip - 0.02), (0.41, lip + 0.05), (0.37, lip + 0.11), (0.20, lip + 0.14), (0.0, lip + 0.14)], seg=around(0.4), mat=metal, axis_matrix=up)
        if step == 2:
            ball = t.piece()
            K.lathe(ball, [(0.27 * math.sin(math.pi * k / 12), lip + 0.33 - 0.27 * math.cos(math.pi * k / 12)) for k in range(13)], seg=24, mat="gem", axis_matrix=up)
            return
        big = 1.0 if step == 3 else 1.12
        stone = t.piece(sharp=8)
        r, z = 0.34 * big, lip + 0.12
        profile = [(0.0, z), (r, z + 0.26 * big), (r * 0.62, z + 0.52 * big), (0.0, z + 0.62 * big)]
        K.lathe(stone, profile[:3], seg=8, mat="gem", axis_matrix=up @ Matrix.Rotation(math.pi / 8, 4, "Z"))
        K.lathe(stone, profile[2:], seg=8, mat="gem.light", axis_matrix=up @ Matrix.Rotation(math.pi / 8, 4, "Z"))
        claws = t.piece()
        start = len(claws.v)
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2
            c, s = math.cos(a), math.sin(a)
            K.tube(claws, [(0.22 * c, 0.22 * s, lip + 0.10), ((r + 0.02) * c, (r + 0.02) * s, z + 0.12), ((r + 0.03) * c, (r + 0.03) * s, z + 0.32 * big)], [0.06, 0.05, 0.03], seg=8, mat=metal)
        turned(claws, start, up)

    # ---------------------------------------------------------------------------- the label and its sign
    def write(self):
        t, body, step = self.t, self.body, self.step
        z, r = self.label
        x = body.shift(z) if isinstance(body, Leaning) else 0.0
        im = t.piece(sharp=50)
        if step == 0:
            # A slip of paper, cut by hand, its string round the body.
            w, h = r * 0.98, r * 0.94
            outline = [(-w, -h * 0.94), (-w * 0.3, -h), (w * 0.96, -h * 0.95), (w, h * 0.4), (w * 0.95, h * 0.96), (w * 0.2, h), (-w * 0.94, h * 0.93), (-w * 0.97, 0)]
            plate(im, body, [[(x + px, z + pz) for px, pz in outline]], "label", lift=0.020)
        elif step == 1:
            plate(im, body, [disc(x, z, r * 1.04, 32)], "label", lift=0.020)
            self.frame(x, z, r * 1.04, 0.035, COPPER if not self.poison else IRON, None)
        else:
            metal = SILVER if step == 2 else GOLD
            r *= 1.08
            plate(im, body, [disc(x, z, r, 32)], "label", lift=0.020)
            self.frame(x, z, r * 1.04, 0.052, metal, {2: None, 3: 8, 4: 12}[step])
        size = r * (0.86 if step == 0 else 0.82)
        marks = t.marks()
        for shape in emblems.shapes(self.sign):
            lay(marks, body, [[(x + px * size, z + pz * size) for px, pz in loop] for loop in shape], "sign", lift=0.030)

    def frame(self, x, z, r, tube, metal, studs):
        """A ring of metal round the label, with studs from epic on."""
        im = self.t.piece()
        n = 32
        W.hoop(im, [self.body.front(x + r * math.cos(2 * math.pi * k / n), z + r * math.sin(2 * math.pi * k / n), 0.012) for k in range(n)], tube, metal, seg=6 if tube < 0.05 else 8)
        for k in range(studs or 0):
            a = 2 * math.pi * (k + 0.5) / studs
            W.bead(im, self.body.front(x + (r + 0.02) * math.cos(a), z + (r + 0.02) * math.sin(a), 0.02), tube * 1.35, metal)


def make(name):
    return Flask(name).t


NAMES = list(FLASKS)
VARIANTS = [name + "@tier" for name in ("potion-of-lesser-health", "potion-of-health", "potion-of-greater-health", "potion-of-superior-health", "potion-of-ultimate-health",
                                        "draught-of-vigor", "storm-ward", "bulwark-potion", "draught-of-haste", "elixir-of-ascendance")] \
    + [name + "@bare" for name in ("draught-of-vigor", "hawkeye-drops", "storm-ward", "tidal-ward", "viper-flask", "toxic-vial")] + list(OTHERS)
