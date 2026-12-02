# compose_man.py <renders folder> <sheets folder> : the man's sheets from the renders (man-<view>.png) into the sheets
# folder, and the pair with the elf (elf-front.png, elf-three-quarter.png from the same renders folder) at one scale
import os
import sys

from PIL import Image, ImageDraw, ImageFilter
RENDERS, SHEETS = sys.argv[1], sys.argv[2]
GROUND = {"man": 0.5 + 0.90998 / 1.98995, "elf": 0.5 + 0.866 / 1.94}


def backdrop(width, height):
    top, bottom = (132, 156, 164), (66, 88, 98)
    column = Image.new("RGB", (1, height))
    for y in range(height):
        t = y / (height - 1)
        column.putpixel((0, y), tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    return column.resize((width, height)).convert("RGBA")


def grounded(im, who):
    shade = Image.new("L", im.size, 0)
    cx, cy = im.width / 2, im.height * GROUND[who] - im.height * 0.004
    ImageDraw.Draw(shade).ellipse([cx - im.width * 0.22, cy - im.height * 0.009, cx + im.width * 0.22, cy + im.height * 0.011], fill=150)
    shade = shade.filter(ImageFilter.GaussianBlur(im.height * 0.006))
    under = Image.new("RGBA", im.size, (30, 44, 52, 0))
    under.putalpha(shade)
    under.alpha_composite(im)
    return under


def figure(who, name, high=None, ground=True):
    im = Image.open(os.path.join(RENDERS, f"{who}-{name}.png")).convert("RGBA")
    if high:
        im = im.resize((round(im.width * high / im.height), high), Image.LANCZOS)
    return grounded(im, who) if ground else im


def sheet(path, names, high, gap=30, ground=True):
    figures = [figure("man", n, high, ground) for n in names]
    width = sum(f.width for f in figures) + gap * (len(figures) + 1)
    out = backdrop(width, high + 2 * gap)
    x = gap
    for f in figures:
        out.alpha_composite(f, (x, gap))
        x += f.width + gap
    out.convert("RGB").save(os.path.join(SHEETS, path))
    print("wrote", os.path.join(SHEETS, path), out.size)


def pair(path, views):
    """Both figures at one scale (the renders are 1000 pixels to the metre), standing on one line."""
    order = [(who, view) for view in views for who in ("elf", "man")]
    figures = [figure(who, view) for who, view in order]
    lines = [round(f.height * GROUND[who]) for f, (who, view) in zip(figures, order)]
    line = max(lines) + 40
    below = max(f.height - g for f, g in zip(figures, lines))
    gap = 10
    out = backdrop(sum(f.width for f in figures) + gap * (len(figures) + 1), line + below + 20)
    x = gap
    for f, g in zip(figures, lines):
        out.alpha_composite(f, (x, line - g))
        x += f.width + gap
    out = out.resize((round(out.width * 1600 / out.height), 1600), Image.LANCZOS)
    out.convert("RGB").save(os.path.join(SHEETS, path))
    print("wrote", os.path.join(SHEETS, path), out.size)


os.makedirs(SHEETS, exist_ok=True)
sheet("anime-man-turnaround.png", ["front", "three-quarter", "side", "back"], 1500, gap=10)
sheet("anime-man-closeups.png", ["face", "face-quarter", "face-side", "bust"], 1200, ground=False)
sheet("anime-man-hero.png", ["three-quarter", "back-quarter"], 1700, gap=10)
pair("anime-pair.png", ["front", "three-quarter"])
