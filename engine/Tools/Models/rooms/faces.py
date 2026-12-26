#!/usr/bin/env python3
# The faces of the people in the rooms (GM6 step C1), as pictures laid on their heads from the front, in the manner of the look study's
# (Tools/Models/anime-study/face_tex.py and man_face_tex.py: x -0.14 to 0.14 m, z 1.36 to 1.64 m of the head as modelled). A person in a
# room stands eight metres off, their head forty points high: so every line is bolder than the study's and what would only be a speck at
# that size is left out. System Python with Pillow:
#   faces.py <out folder>
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

SIZE, X0, Z0, EXTENT = 2048, -0.14, 1.36, 0.28
CHIN = 1.392


def px(x, z):
    return ((x - X0) / EXTENT * SIZE, (1 - (z - Z0) / EXTENT) * SIZE)


def rgb(colour):
    return tuple(int(colour[i:i + 2], 16) for i in (1, 3, 5))


def curve(points, n=48):
    """A cubic through four control points."""
    out = []
    for i in range(n + 1):
        t = i / n
        k = ((1 - t) ** 3, 3 * (1 - t) ** 2 * t, 3 * (1 - t) * t * t, t ** 3)
        out.append((sum(a * p[0] for a, p in zip(k, points)), sum(a * p[1] for a, p in zip(k, points))))
    return out


def stroke(draw, points, wide, colour, ends=(0.25, 0.25)):
    """A brush line: full in its middle, thinning to its ends."""
    left, right = [], []
    for i, (x, z) in enumerate(points):
        a, b = points[max(i - 1, 0)], points[min(i + 1, len(points) - 1)]
        dx, dz = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dz) or 1
        t = i / (len(points) - 1)
        k = min(1, (t + 0.02) / max(ends[0], 1e-3), (1.02 - t) / max(ends[1], 1e-3)) ** 0.7 * wide / 2
        left.append(px(x - dz / length * k, z + dx / length * k))
        right.append(px(x + dz / length * k, z - dx / length * k))
    draw.polygon(left + right[::-1], fill=colour)


def ellipse(draw, x, z, rx, rz, colour):
    (x0, y0), (x1, y1) = px(x - rx, z + rz), px(x + rx, z - rz)
    draw.ellipse([x0, y0, x1, y1], fill=colour)


def soft(face, shapes, colour, radius, strength):
    """Soft patches of a colour (cheeks, a stubble's shade)."""
    mask = Image.new("L", face.size, 0)
    draw = ImageDraw.Draw(mask)
    for x, z, rx, rz in shapes:
        ellipse(draw, x, z, rx, rz, 255)
    mask = mask.filter(ImageFilter.GaussianBlur(radius / EXTENT * SIZE)).point(lambda v: int(v * strength))
    face.paste(rgb(colour), (0, 0), mask)


def eye(face, side, f):
    """One eye, `side` +1 the person's left: the white, a tall iris, a heavy upper lid, a light in it, the brow over it."""
    ex, ez, wide, high = f["eye"]
    draw = ImageDraw.Draw(face)
    at = lambda x, z: (side * (ex + x), ez + z)                                         # noqa: E731
    tilt = f.get("tilt", 0.0)
    line = rgb(f.get("line", "#3a2226"))
    if f.get("closed") or f.get("wink") == side:
        lid = curve([at(-wide, 0.0), at(-wide * 0.5, -high * 0.9), at(wide * 0.5, -high * 0.9), at(wide * 1.1, 0.001)])
        stroke(draw, lid, 0.0034, line)
        for k in (0.55, 0.85):
            x, z = lid[int(len(lid) * k)]
            stroke(draw, [(x, z), (x + side * 0.0030, z - 0.0036)], 0.0018, line, (0.0, 0.8))
    else:
        lid = 1.0 - f.get("low", 0.0)                                                   # how far the upper lid has come down
        top = curve([at(-wide, -high * 0.15), at(-wide * 0.55, high * 1.15 * lid), at(wide * 0.55, high * 1.25 * lid + tilt),
            at(wide * 1.05, high * 0.10 + tilt)])
        low = curve([at(-wide, -high * 0.15), at(-wide * 0.5, -high * 1.05), at(wide * 0.6, -high * 1.10), at(wide * 1.05, high * 0.10 + tilt)])
        shape = Image.new("L", face.size, 0)
        ImageDraw.Draw(shape).polygon([px(*p) for p in top + low[::-1]], fill=255)
        inside = Image.new("RGB", face.size, rgb("#fffaf4"))
        d = ImageDraw.Draw(inside)
        look = f.get("look", 0.0)                                                       # where the eyes look: along x, both alike
        ix, iz, irx, irz = side * ex + look, ez + high * 0.06 - f.get("down", 0.0), wide * f.get("iris", 0.60), high * 1.02
        dark, light = rgb(f["colour"][0]), rgb(f["colour"][1])
        ellipse(d, ix, iz, irx, irz, dark)
        ellipse(d, ix, iz - irz * 0.34, irx * 0.74, irz * 0.56, light)
        ellipse(d, ix, iz + irz * 0.06, irx * 0.42, irz * 0.44, tuple(int(c * 0.35) for c in dark))
        d.polygon([px(*p) for p in top] + [px(x, z - high * 0.42) for x, z in top[::-1]], fill=tuple(int(c * 0.45) for c in dark))
        d.polygon([px(*p) for p in top] + [px(x, z - high * 0.16) for x, z in top[::-1]], fill=line)
        ellipse(d, ix - irx * 0.36, iz + irz * 0.34, irx * 0.34, irz * 0.27, (255, 255, 255))
        ellipse(d, ix + irx * 0.36, iz - irz * 0.42, irx * 0.18, irz * 0.15, (255, 255, 255))
        face.paste(inside, (0, 0), shape)
        draw = ImageDraw.Draw(face)
        stroke(draw, top, f.get("lid", 0.0036), line, (0.35, 0.10))
        if f.get("lashes"):
            x, z = top[-1]
            stroke(draw, [(x - side * 0.004, z + 0.002), (x + side * 0.0045, z + 0.0048)], 0.0030, line, (0.0, 0.9))
        stroke(draw, low[24:46], 0.0014, tuple((a + b) // 2 for a, b in zip(line, rgb(f["skin"]))))
    bx, bz, rise, thick = f["brow"]
    brow = curve([at(-wide * 1.05, bz), at(-wide * 0.3, bz + rise), at(wide * 0.6, bz + rise * 1.15), at(wide * 1.35, bz + rise * 0.35)])
    stroke(draw, brow, thick, rgb(f["hair"]), (0.12, 0.65))


def face(f):
    made = Image.new("RGB", (SIZE, SIZE), rgb(f["skin"]))
    cheek = f.get("cheek", ("#f29c8c", 0.42))
    soft(made, [(s * f.get("cheek_x", 0.041), f["eye"][1] - 0.028, 0.0145, 0.0085) for s in (-1, 1)], cheek[0], 0.0045, cheek[1])
    if "stubble" in f:
        soft(made, [(0, 1.404, 0.050, 0.020), (-0.045, 1.425, 0.016, 0.022), (0.045, 1.425, 0.016, 0.022)], f["stubble"], 0.006, 0.30)
    for side in (-1, 1):
        eye(made, side, f)
    draw = ImageDraw.Draw(made)
    shade = rgb(f["shade"])
    nz = f.get("nose", 1.4425)
    big = f.get("nose_size", 1.0)
    draw.polygon([px(x * big, nz + z * big) for x, z in ((-0.0052, -0.0005), (-0.0010, 0.0028), (0.0046, 0.0026), (0.0074, -0.0006),
        (0.0036, -0.0042), (-0.0020, -0.0040))], fill=shade)
    stroke(draw, curve([(0.0048 * big, nz + 0.022), (0.0062 * big, nz + 0.014), (0.0084 * big, nz + 0.006), (0.0074 * big, nz)]), 0.0020, shade,
        (0.7, 0.2))
    mz = f.get("mouth", 1.4205)
    wide, bend = f.get("smile", (0.0145, 0.0035))
    lips = rgb(f.get("lips", "#a5524a"))
    if f.get("open"):
        d = f["open"]
        upper = curve([(-wide, mz + bend), (-wide * 0.4, mz - bend * 0.1), (wide * 0.4, mz - bend * 0.1), (wide, mz + bend)])
        lower = curve([(-wide, mz + bend), (-wide * 0.6, mz - d * 1.3), (wide * 0.6, mz - d * 1.3), (wide, mz + bend)])
        draw.polygon([px(*p) for p in upper + lower[::-1]], fill=rgb("#7a2c30"))
        ellipse(draw, 0, mz - d * 0.80, wide * 0.5, d * 0.28, rgb("#d9716c"))
        draw.polygon([px(*p) for p in upper[8:41]] + [px(x, z - 0.0026) for x, z in upper[8:41][::-1]], fill=(255, 250, 244))
        stroke(draw, upper, 0.0024, lips, (0.15, 0.15))
    else:
        stroke(draw, curve([(-wide, mz + bend), (-wide * 0.4, mz - bend * 0.4), (wide * 0.4, mz - bend * 0.4), (wide, mz + bend)]), 0.0027, lips,
            (0.2, 0.2))
        stroke(draw, curve([(-0.0050, mz - 0.0082), (-0.0015, mz - 0.0094), (0.0015, mz - 0.0094), (0.0050, mz - 0.0082)]), 0.0018, shade, (0.4, 0.4))
    for x0, z0, x1, z1 in f.get("lines", ()):                                           # an old face's lines, both sides
        for s in (-1, 1):
            stroke(draw, [(s * x0, z0), (s * (x0 + x1) / 2 + s * 0.0008, (z0 + z1) / 2), (s * x1, z1)], 0.0018, shade, (0.5, 0.5))
    for x, z in f.get("freckles", ()):
        for s in (-1, 1):
            ellipse(draw, s * x, z, 0.0013, 0.0012, tuple((a + b) // 2 for a, b in zip(shade, rgb(f["skin"]))))
    return made


FACES = {
    # The smith: weathered, bent on his work, thick brows drawn together.
    "smith": dict(skin="#eebd98", shade="#c67f66", hair="#5a3a2c", eye=(0.0345, 1.4830, 0.0160, 0.0086), colour=("#4a3426", "#9a6a3e"),
        brow=(0, 0.0140, 0.0050, 0.0098), tilt=0.0,
                  lid=0.0042, look=0.0, nose_size=1.35, cheek=("#dc7f66", 0.40), smile=(0.0150, 0.0012), lines=((0.058, 1.492, 0.066, 1.497),
                      (0.058, 1.486, 0.067, 1.485)), cheek_x=0.043),
    # The apprentice: a boy of fourteen, all eyes.
    "apprentice": dict(skin="#fbdcc2", shade="#e2a08a", hair="#a2582c", eye=(0.0355, 1.4790, 0.0178, 0.0142), colour=("#2f5a3a", "#78b45c"),
        brow=(0, 0.0235, 0.0050, 0.0046),
                       lid=0.0042, iris=0.66, open=0.0062, smile=(0.0120, 0.0040), freckles=((0.026, 1.458), (0.033, 1.4545), (0.040, 1.4585),
                           (0.047, 1.4545)), mouth=1.4215),
    # The farmer's wife come for her scythe: a friendly round face.
    "farmer": dict(skin="#fbdcc4", shade="#e3a18e", hair="#8c5a30", eye=(0.0365, 1.4755, 0.0186, 0.0152), colour=("#33507e", "#7fb0dc"),
        brow=(0, 0.0270, 0.0055, 0.0032),
                   lid=0.0042, iris=0.66, look=-0.0028, lashes=True, nose=1.4395, nose_size=0.8, mouth=1.4175, smile=(0.0118,
                       0.0046), lips="#b4544e", cheek=("#f58f86", 0.50)),
    # The storekeeper: old, pink-cheeked, laughing eyes among their lines.
    "keeper": dict(skin="#f8d3b6", shade="#d8957e", hair="#e9e2da", eye=(0.0345, 1.4815, 0.0160, 0.0092), colour=("#3f5a78", "#8ab0cc"),
        brow=(0, 0.0165, 0.0055, 0.0010), lid=0.0042, look=0.0030, nose_size=1.45, cheek=("#ee8574", 0.58), smile=(0.0150, 0.0060), mouth=1.4190,
        lines=((0.056, 1.489, 0.066, 1.496), (0.057, 1.483, 0.068, 1.484), (0.055, 1.477, 0.064, 1.472)), cheek_x=0.043),
    # The traveller: a level look, brows a little up, half a smile.
    "traveller": dict(skin="#f3caa6", shade="#cf8d76", hair="#3a2b3c", eye=(0.0360, 1.4770, 0.0178, 0.0138), colour=("#2f5648", "#7cc09a"),
        brow=(0, 0.0245, 0.0045, 0.0040), lid=0.0044, iris=0.64, tilt=0.0012, look=0.0022, lashes=True, nose=1.4400, nose_size=0.85, mouth=1.4180,
        smile=(0.0122, 0.0044), lips="#a8504a", cheek=("#e98a76", 0.42)),
    # The girl: all delight.
    "girl": dict(skin="#fde0ca", shade="#e8a894", hair="#b86a34", eye=(0.0370, 1.4745, 0.0192, 0.0170), colour=("#5a3a22", "#c08a4a"),
        brow=(0, 0.0300, 0.0060, 0.0036), lid=0.0042, iris=0.70, look=-0.0030, lashes=True, nose=1.4385, nose_size=0.7, mouth=1.4180, open=0.0072,
        smile=(0.0125, 0.0046), cheek=("#f78f86", 0.60), freckles=((0.030, 1.4560), (0.038, 1.4525), (0.046, 1.4560))),
    # The apothecary: a quiet, exact face, her eyes on the brew.
    "apothecary": dict(skin="#f9dcc6", shade="#dfa08e", hair="#6f3a34", eye=(0.0362, 1.4750, 0.0182, 0.0128), colour=("#3d6a34", "#96c860"),
        brow=(0, 0.0250, 0.0050, 0.0036), lid=0.0048, iris=0.66, look=0.0026, lashes=True, nose=1.4395, nose_size=0.8, mouth=1.4175, smile=(0.0112,
            0.0036), lips="#b4544e", cheek=("#f2938a", 0.46)),
    # The one she mends: young, tired, a scratch on the cheek, a brave smile.
    "patient": dict(skin="#f4cfae", shade="#cf907a", hair="#caa04e", eye=(0.0345, 1.4800, 0.0165, 0.0104), colour=("#35507e", "#7ba6d8"),
        brow=(0, 0.0200, 0.0065, 0.0052), lid=0.0042, iris=0.62, tilt=-0.0014, look=-0.0026, nose_size=1.05, cheek=("#e8907a", 0.36), smile=(0.0128,
            0.0034), mouth=1.4200, stubble="#c99a7e"),
    # The tailor: narrow, elderly, one brow up, his eyes on the seam he pins.
    "tailor": dict(skin="#f1c9a8", shade="#cb8a72", hair="#cfc8c4", eye=(0.0345, 1.4815, 0.0160, 0.0084), colour=("#4a3a5a", "#9a86b4"),
        brow=(0, 0.0165, 0.0055, 0.0040), lid=0.0044, look=0.0030, nose_size=1.30, cheek=("#e08a76", 0.38), smile=(0.0110, 0.0016), mouth=1.4185,
        lines=((0.056, 1.489, 0.065, 1.494), (0.057, 1.482, 0.067, 1.482)), cheek_x=0.042),
    # The one he fits: a swordswoman who has never worn such a thing, and likes it.
    "fitted": dict(skin="#b97a57", shade="#84503f", hair="#2b2030", eye=(0.0362, 1.4760, 0.0184, 0.0138), colour=("#5a3418", "#c98d3c"),
        brow=(0, 0.0245, 0.0060, 0.0050), lid=0.0048, iris=0.66, tilt=0.0010, look=0.0026, lashes=True, nose=1.4400, nose_size=0.9, mouth=1.4180,
        open=0.0052, smile=(0.0138, 0.0056), lips="#8c3f40", cheek=("#cf6a58", 0.44)),
    # The apprentice on the table: sixteen, freckled, his tongue nearly out with care.
    "stitcher": dict(skin="#fbdcc4", shade="#e0a08a", hair="#9c5a34", eye=(0.0358, 1.4775, 0.0178, 0.0116), colour=("#2f5a56", "#6cb4a4"),
        brow=(0, 0.0220, 0.0050, 0.0040), lid=0.0044, iris=0.66, look=-0.0030, nose=1.4400, nose_size=0.85, mouth=1.4190, smile=(0.0110, 0.0040),
        cheek=("#f29482", 0.48), freckles=((0.024, 1.4575), (0.031, 1.4540), (0.038, 1.4580), (0.045, 1.4545))),
    # The castle's master smith: broad, tanned, her mouth set, her eyes on the hot iron.
    "master": dict(skin="#d9a07c", shade="#a5644f", hair="#5b4d58", eye=(0.0355, 1.4775, 0.0168, 0.0104), colour=("#3b3050", "#8b7ab0"),
        brow=(0, 0.0195, 0.0045, 0.0060), lid=0.0048, iris=0.64, look=-0.0020, lashes=True, nose=1.4400, nose_size=1.0, mouth=1.4185, smile=(0.0118,
            0.0016), lips="#93463f", cheek=("#cc6c56", 0.42), lines=((0.056, 1.486, 0.064, 1.490),)),
    # The castle's weaponsmith, a dwarf: ruddy, one eye narrowed on the blade.
    "weaponsmith": dict(skin="#f0bb95", shade="#c67a62", hair="#a34f30", eye=(0.0345, 1.4810, 0.0158, 0.0080), colour=("#35506a", "#7fb2c8"),
        brow=(0, 0.0150, 0.0050, 0.0010), lid=0.0044, look=-0.0032, nose_size=1.70, cheek=("#e5735c", 0.60), smile=(0.0140, 0.0036), mouth=1.4190,
        lines=((0.056, 1.488, 0.066, 1.494), (0.057, 1.481, 0.067, 1.480)), cheek_x=0.043),
    # The knight: square, sure of himself, following the edge.
    "knight": dict(skin="#f1c6a2", shade="#c9846c", hair="#93402a", eye=(0.0345, 1.4805, 0.0164, 0.0098), colour=("#2f5a48", "#79b48c"),
        brow=(0, 0.0185, 0.0055, 0.0066), lid=0.0044, iris=0.62, look=-0.0030, nose_size=1.15, cheek=("#e08470", 0.40), smile=(0.0130, 0.0034),
        mouth=1.4195),
    # His page: proud of what she carries.
    "page": dict(skin="#fbdcc4", shade="#e2a28e", hair="#c99a4e", eye=(0.0368, 1.4750, 0.0190, 0.0162), colour=("#33507e", "#82b4e0"),
        brow=(0, 0.0290, 0.0058, 0.0034), lid=0.0042, iris=0.70, look=0.0020, lashes=True, nose=1.4385, nose_size=0.7, mouth=1.4180, smile=(0.0120,
            0.0050), cheek=("#f59086", 0.52), freckles=((0.030, 1.4560), (0.038, 1.4525))),
    # The merchant: broad and beaming.
    "merchant": dict(skin="#f3c6a4", shade="#cf8b72", hair="#8d8288", eye=(0.0345, 1.4815, 0.0162, 0.0090), colour=("#4a3426", "#a0703e"),
        brow=(0, 0.0170, 0.0060, 0.0010), lid=0.0042, look=0.0030, nose_size=1.45, cheek=("#ea7d6a", 0.58), smile=(0.0160, 0.0064), mouth=1.4190,
        lines=((0.056, 1.489, 0.066, 1.496), (0.057, 1.483, 0.068, 1.484)), cheek_x=0.043),
    # The wizard: all attention, lips a little apart.
    "wizard": dict(skin="#f6d3b8", shade="#d69a84", hair="#94432c", eye=(0.0362, 1.4760, 0.0184, 0.0142), colour=("#2f6a58", "#7cd0a4"),
        brow=(0, 0.0255, 0.0055, 0.0040), lid=0.0048, iris=0.66, look=-0.0026, lashes=True, nose=1.4395, nose_size=0.85, mouth=1.4175, open=0.0040,
        smile=(0.0108, 0.0034), lips="#b04e48", cheek=("#ee8f7e", 0.44), freckles=((0.026, 1.4580), (0.033, 1.4545))),
    # The shop's boy: brown, quick, his tongue between his teeth.
    "shopboy": dict(skin="#c98f68", shade="#96634c", hair="#33262e", eye=(0.0358, 1.4780, 0.0180, 0.0142), colour=("#3a2a20", "#8a5c34"),
        brow=(0, 0.0235, 0.0050, 0.0046), lid=0.0044, iris=0.66, look=-0.0020, open=0.0058, smile=(0.0122, 0.0044), mouth=1.4215,
        cheek=("#d5785c", 0.40)),
    # The porter: red in the face, watching his step.
    "porter": dict(skin="#fad7bc", shade="#dd9a84", hair="#7a4e32", eye=(0.0348, 1.4795, 0.0166, 0.0108), colour=("#35507e", "#7ba6d8"),
        brow=(0, 0.0205, 0.0065, 0.0052), lid=0.0042, iris=0.62, look=-0.0032, nose_size=1.15, cheek=("#ee7f6a", 0.60), smile=(0.0124, 0.0022),
        mouth=1.4200, stubble="#c99a7e"),
    # The master of the castle's Apothecary: old, dark, amused at what he sees in the glass.
    "alchemist": dict(skin="#a8765a", shade="#774c44", hair="#d9d4d6", eye=(0.0345, 1.4790, 0.0160, 0.0096), colour=("#4a3426", "#b08a4e"),
        brow=(0, 0.0185, 0.0050, 0.0020), lid=0.0044, look=-0.0032, nose_size=1.10, cheek=("#b86a52", 0.34), smile=(0.0130, 0.0040), mouth=1.4195,
        lines=((0.056, 1.488, 0.066, 1.494), (0.057, 1.481, 0.068, 1.481), (0.030, 1.448, 0.036, 1.430)), cheek_x=0.043),
}

# The same people at another hour (GM6-164): what differs from the face above.
FACES["stitcher-asleep"] = FACES["stitcher"] | dict(closed=True, open=0.0036, smile=(0.0080, 0.0010))
FACES["shopboy-asleep"] = FACES["shopboy"] | dict(closed=True, open=0.0034, smile=(0.0085, 0.0016))
FACES |= {
    # The castle's guards after their watch: the sergeant grim, one eye narrowed; his comrade worn out.
    "sergeant": dict(skin="#e9b48c", shade="#b27260", hair="#4a3632", eye=(0.0345, 1.4805, 0.0162, 0.0088), colour=("#3a3a30", "#8a8a64"),
        brow=(0, 0.0165, 0.0030, 0.0070), lid=0.0046, look=0.0030, nose_size=1.35, cheek=("#d3765c", 0.44), smile=(0.0130, -0.0010), mouth=1.4190,
        lines=((0.056, 1.488, 0.065, 1.492),)),
    "guard": dict(skin="#f3cfae", shade="#cb9078", hair="#3a2e3a", eye=(0.0358, 1.4765, 0.0180, 0.0104), colour=("#3b2c24", "#8a6644"),
        brow=(0, 0.0225, 0.0040, 0.0036), lid=0.0050, iris=0.66, look=0.0030, lashes=True, nose=1.4400, nose_size=0.85, mouth=1.4180,
        smile=(0.0112, 0.0008), lips="#a8504a", cheek=("#e88f78", 0.42)),
    # The captain at the spyglass: burnt by the sun, the eye that doesn't look shut.
    "captain": dict(skin="#dd9f77", shade="#a5654f", hair="#a8763e", eye=(0.0345, 1.4810, 0.0162, 0.0096), colour=("#2f5a78", "#7fc0dc"),
        brow=(0, 0.0175, 0.0055, 0.0040), lid=0.0044, wink=1, look=0.0, nose_size=1.30, cheek=("#cf6d50", 0.50), smile=(0.0145, 0.0044), mouth=1.4190,
        lines=((0.056, 1.489, 0.066, 1.495), (0.057, 1.482, 0.067, 1.482))),
    # The old master's apprentice: pale, all eyes behind her glasses.
    "novice": dict(skin="#fbe0cb", shade="#e0a494", hair="#5c3e36", eye=(0.0368, 1.4745, 0.0184, 0.0150), colour=("#3c4a2c", "#8fae5c"),
        brow=(0, 0.0275, 0.0055, 0.0038), lid=0.0042, iris=0.68, look=0.0, lashes=True, nose=1.4388, nose_size=0.72, mouth=1.4180,
        smile=(0.0112, 0.0026), cheek=("#f29a90", 0.50)),
    # The messenger: wind in his face, a gap of boredom, one brow up.
    "messenger": dict(skin="#efc39c", shade="#c78a70", hair="#a8683a", eye=(0.0350, 1.4790, 0.0172, 0.0122), colour=("#3a5a34", "#86b45c"),
        brow=(0, 0.0230, 0.0050, 0.0040), lid=0.0044, iris=0.64, look=0.0030, nose_size=1.0, cheek=("#e88a72", 0.48), smile=(0.0118, 0.0030),
        mouth=1.4195, freckles=((0.026, 1.4580), (0.033, 1.4545), (0.040, 1.4580))),
}
# The scenes' (GM6-164): the same people otherwise (asleep, looking down), and the guests of the other hours.
FACES |= {
    # A farmer at the smithy: sunburnt, sandy, watching the hammer on his wheel.
    "wheel-farmer": dict(skin="#e9b18a", shade="#bf7a60", hair="#8a5a34", eye=(0.0345, 1.4815, 0.0164, 0.0098), colour=("#35507e", "#7ba6d8"),
        brow=(0, 0.0180, 0.0058, 0.0040), lid=0.0042, iris=0.62, look=0.0034, nose_size=1.35, cheek=("#dc7559", 0.52), smile=(0.0140, 0.0036),
        mouth=1.4195, lines=((0.056, 1.489, 0.066, 1.495), (0.057, 1.482, 0.067, 1.482)), cheek_x=0.043),
    # The smith late in the day, his eyes down on the blade; his apprentice asleep.
    "smith-late": FACES["smith"] | dict(low=0.38, down=0.0028),
    "keeper-lamps": FACES["keeper"] | dict(low=0.20, down=0.0016, look=-0.0022),
    "keeper-coins": FACES["keeper"] | dict(low=0.16, down=0.0012, look=-0.0024),
    # One who has come far on foot: wind-burnt, a red-brown beard, glad of the stove.
    "wayfarer": dict(skin="#eebf9c", shade="#bf7d68", hair="#8a452c", eye=(0.0345, 1.4810, 0.0162, 0.0094), colour=("#2f5a48", "#79b48c"),
        brow=(0, 0.0180, 0.0060, 0.0034), lid=0.0044, iris=0.62, look=0.0026, low=0.14, nose_size=1.30, cheek=("#e2705a", 0.62), smile=(0.0134,
            0.0040), mouth=1.4200, lines=((0.056, 1.489, 0.065, 1.494), (0.057, 1.482, 0.066, 1.482)), cheek_x=0.043),
    "apothecary-down": FACES["apothecary"] | dict(low=0.26, down=0.0020),
    "apothecary-up": FACES["apothecary"] | dict(look=0.0024),
    "patient-asleep": FACES["patient"] | dict(closed=True, brow=(0, 0.0185, 0.0052, 0.0050), smile=(0.0095, 0.0010)),
    # The child with the herbs: eight, brown, all pride.
    "herb-child": dict(skin="#e6b48c", shade="#b87c62", hair="#3d2a2e", eye=(0.0372, 1.4740, 0.0194, 0.0172), colour=("#3a2a20", "#8a5c34"),
        brow=(0, 0.0290, 0.0060, 0.0036), lid=0.0044, iris=0.70, look=0.0020, lashes=False, nose=1.4385, nose_size=0.75, mouth=1.4175, open=0.0050,
        smile=(0.0128, 0.0052), cheek=("#dd7c62", 0.50)),
    "apprentice-asleep": FACES["apprentice"] | dict(closed=True, brow=(0, 0.0190, 0.0050, 0.0046), open=0.0036, smile=(0.0074, 0.0004)),
}

# The Magic Tower's and the Institute's (GM7 step D8).
FACES |= {
    # The archmage: as old as his books, a long nose, kind eyes among their lines, his mouth open over a word.
    "archmage": dict(skin="#f3cfb4", shade="#cc937e", hair="#efeae6", eye=(0.0345, 1.4815, 0.0160, 0.0090), colour=("#2f5a8c", "#86bce6"),
        brow=(0, 0.0170, 0.0055, 0.0016), lid=0.0044, iris=0.62, look=0.0022, low=0.10, down=0.0006, nose_size=1.55, cheek=("#e08a78", 0.42),
        smile=(0.0120, 0.0024), open=0.0050, mouth=1.4190, lines=((0.056, 1.489, 0.066, 1.496), (0.057, 1.483, 0.068, 1.484),
            (0.055, 1.477, 0.064, 1.472), (0.026, 1.4620, 0.034, 1.4560)), cheek_x=0.043),
    # The runecarver: brown and broad, his eyes narrowed on the chisel's edge.
    "runecarver": dict(skin="#d9a37c", shade="#a86c54", hair="#3f3640", eye=(0.0345, 1.4815, 0.0162, 0.0092), colour=("#3a2a20", "#8a5c34"),
        brow=(0, 0.0160, 0.0050, 0.0076), lid=0.0046, iris=0.62, look=0.0, low=0.30, down=0.0034, nose_size=1.45, cheek=("#c8745a", 0.42),
        smile=(0.0130, 0.0016), lines=((0.056, 1.489, 0.066, 1.495), (0.057, 1.482, 0.067, 1.481)), cheek_x=0.043),
    # The young woman from the road: she has waited long for this and misses no word.
    "seeker": dict(skin="#c08a63", shade="#8a5844", hair="#2f2430", eye=(0.0362, 1.4760, 0.0184, 0.0146), colour=("#33502e", "#8cb45a"),
        brow=(0, 0.0260, 0.0058, 0.0040), lid=0.0048, iris=0.66, look=-0.0026, lashes=True, nose=1.4400, nose_size=0.9, mouth=1.4180,
        smile=(0.0122, 0.0038), lips="#93483f", cheek=("#cf6f5a", 0.44)),
    # The boy she brought: nothing but eyes and a mouth.
    "tower-boy": dict(skin="#fbdcc4", shade="#e2a08c", hair="#b98a44", eye=(0.0370, 1.4745, 0.0194, 0.0178), colour=("#2f5a8c", "#7fbce8"),
        brow=(0, 0.0310, 0.0062, 0.0036), lid=0.0042, iris=0.66, look=-0.0026, nose=1.4385, nose_size=0.75, mouth=1.4170, open=0.0078,
        smile=(0.0096, 0.0030), cheek=("#f29482", 0.54), freckles=((0.027, 1.4570), (0.035, 1.4535), (0.043, 1.4575))),
    # The Institute's teacher: dark, calm, a question on her lips.
    "teacher": dict(skin="#96613f", shade="#643e30", hair="#241c26", eye=(0.0362, 1.4755, 0.0182, 0.0132), colour=("#3a2418", "#8a5630"),
        brow=(0, 0.0235, 0.0060, 0.0050), lid=0.0052, iris=0.66, look=0.0024, lashes=True, nose=1.4400, nose_size=1.0, mouth=1.4180, open=0.0040,
        smile=(0.0130, 0.0040), lips="#8f4440", cheek=("#a85a48", 0.36)),
    # The healer: round and warm, crow's feet from much laughing.
    "healer": dict(skin="#f0c3a2", shade="#c98c76", hair="#9a9098", eye=(0.0362, 1.4750, 0.0178, 0.0124), colour=("#3f5f34", "#94bc62"),
        brow=(0, 0.0250, 0.0060, 0.0030), lid=0.0048, iris=0.66, look=-0.0014, lashes=True, nose=1.4395, nose_size=1.05, mouth=1.4175,
        smile=(0.0150, 0.0052), lips="#b8564c", cheek=("#e8826e", 0.52), lines=((0.0575, 1.4840, 0.0655, 1.4875), (0.0575, 1.4790, 0.0655, 1.4780))),
    # The girl with the answer.
    "pupil-girl": dict(skin="#fcdcc6", shade="#e2a08e", hair="#9c4c30", eye=(0.0370, 1.4742, 0.0194, 0.0174), colour=("#2f6a48", "#7cc27a"),
        brow=(0, 0.0310, 0.0060, 0.0032), lid=0.0044, iris=0.66, look=-0.0024, lashes=True, nose=1.4385, nose_size=0.75, mouth=1.4170, open=0.0070,
        smile=(0.0118, 0.0044), cheek=("#f29482", 0.56), freckles=((0.026, 1.4570), (0.034, 1.4535), (0.042, 1.4572))),
    # The quiet boy, all his mind in his hand.
    "pupil-lad": dict(skin="#f2cba4", shade="#c8967a", hair="#2b2432", eye=(0.0370, 1.4745, 0.0190, 0.0142), colour=("#33221c", "#7a5236"),
        brow=(0, 0.0285, 0.0062, 0.0034), lid=0.0046, iris=0.66, look=-0.0010, low=0.10, down=0.0014, nose=1.4385, nose_size=0.75, mouth=1.4175,
        open=0.0030, smile=(0.0090, 0.0024), cheek=("#e08a70", 0.42)),
    # The new one: proud, and a little afraid to breathe.
    "newcomer": dict(skin="#eebf9a", shade="#c48c72", hair="#94623c", eye=(0.0370, 1.4745, 0.0190, 0.0156), colour=("#2f5a7c", "#7ab4d8"),
        brow=(0, 0.0310, 0.0062, 0.0036), lid=0.0044, iris=0.66, look=0.0014, down=0.0010, nose=1.4385, nose_size=0.75, mouth=1.4172,
        smile=(0.0122, 0.0046), cheek=("#ec8a74", 0.56), freckles=((0.027, 1.4568), (0.036, 1.4535))),
}


def main(out):
    os.makedirs(out, exist_ok=True)
    for name, f in FACES.items():
        face(f).resize((1024, 1024), Image.LANCZOS).save(os.path.join(out, f"face-{name}.png"))
        print("wrote", os.path.join(out, f"face-{name}.png"))


if __name__ == "__main__":
    main(sys.argv[1])
