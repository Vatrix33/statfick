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
    if f.get("closed"):
        lid = curve([at(-wide, 0.0), at(-wide * 0.5, -high * 0.9), at(wide * 0.5, -high * 0.9), at(wide * 1.1, 0.001)])
        stroke(draw, lid, 0.0034, line)
        for k in (0.55, 0.85):
            x, z = lid[int(len(lid) * k)]
            stroke(draw, [(x, z), (x + side * 0.0030, z - 0.0036)], 0.0018, line, (0.0, 0.8))
    else:
        top = curve([at(-wide, -high * 0.15), at(-wide * 0.55, high * 1.15), at(wide * 0.55, high * 1.25 + tilt),
            at(wide * 1.05, high * 0.10 + tilt)])
        low = curve([at(-wide, -high * 0.15), at(-wide * 0.5, -high * 1.05), at(wide * 0.6, -high * 1.10), at(wide * 1.05, high * 0.10 + tilt)])
        shape = Image.new("L", face.size, 0)
        ImageDraw.Draw(shape).polygon([px(*p) for p in top + low[::-1]], fill=255)
        inside = Image.new("RGB", face.size, rgb("#fffaf4"))
        d = ImageDraw.Draw(inside)
        look = f.get("look", 0.0)                                                       # where the eyes look: along x, both alike
        ix, iz, irx, irz = side * ex + look, ez + high * 0.06, wide * f.get("iris", 0.60), high * 1.02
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
}


def main(out):
    os.makedirs(out, exist_ok=True)
    for name, f in FACES.items():
        face(f).resize((1024, 1024), Image.LANCZOS).save(os.path.join(out, f"face-{name}.png"))
        print("wrote", os.path.join(out, f"face-{name}.png"))


if __name__ == "__main__":
    main(sys.argv[1])
