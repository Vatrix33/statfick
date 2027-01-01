#!/usr/bin/env python3
"""A quick likeness of the stage: draws the spells' effects of a samples folder over a base frame, as the game's player does
(StageEffects.Playing.Picture), to look at shapes and times before the real films. Not the game."""
import json, math, os, re, sys
from PIL import Image, ImageDraw, ImageChops, ImageFont

W = "/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b"
E = "/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/eng"
FOLDERS = [f"{E}/Tools/Models/stage-drawings/samples/data/battle", f"{E}/Assets/Data/data/battle"]
S = 3  # supersampling
COS = math.cos(math.radians(16)); SIN = math.sin(math.radians(16))


def flatten(d, fine=5):
    out, cur, toks, i, cmd = [], [], re.findall(r"[MLCAZ]|-?\d+\.?\d*(?:e-?\d+)?", d), 0, None
    def num(n):
        nonlocal i
        v = [float(t) for t in toks[i:i + n]]; i += n
        return v
    while i < len(toks):
        if toks[i] in "MLCAZ":
            cmd = toks[i]; i += 1
            if cmd == "Z":
                out.append(cur); cur = []
                continue
        if cmd == "M":
            cur = [tuple(num(2))]; cmd = "L"
        elif cmd == "L":
            cur.append(tuple(num(2)))
        elif cmd == "C":
            a, (bx, by, cx, cy, dx, dy) = cur[-1], num(6)
            for k in range(1, fine + 1):
                t = k / fine; u = 1 - t
                cur.append((u**3 * a[0] + 3*u*u*t*bx + 3*u*t*t*cx + t**3*dx, u**3 * a[1] + 3*u*u*t*by + 3*u*t*t*cy + t**3*dy))
        elif cmd == "A":
            r, _, _, large, sweep, x, y = num(7)
            x0, y0 = cur[-1]; dx, dy = x - x0, y - y0; q = math.hypot(dx, dy) or 1e-6
            r = max(r, q / 2); h = math.sqrt(max(0, r * r - q * q / 4))
            s = 1 if (large != sweep) else -1
            mx, my = (x0 + x) / 2 + s * -dy / q * h * -1, (y0 + y) / 2 + s * dx / q * h * -1
            a0, a1 = math.atan2(y0 - my, x0 - mx), math.atan2(y - my, x - mx)
            if sweep and a1 < a0: a1 += math.tau
            if not sweep and a1 > a0: a1 -= math.tau
            for k in range(1, 7):
                t = a0 + (a1 - a0) * k / 6
                cur.append((mx + math.cos(t) * r, my + math.sin(t) * r))
        else:
            raise ValueError(d[:60])
    return out


_d, _e = {}, {}
def load(kind, name, cache):
    if name not in cache:
        cache[name] = None
        for f in FOLDERS:
            p = f"{f}/{kind}/{name}.json"
            if os.path.exists(p):
                cache[name] = json.load(open(p)); break
    return cache[name]
def drawing(name):
    d = load("stage-drawings", name, _d)
    if d is not None and "flat" not in d:
        d["flat"] = [[(s["colour"], flatten(s["outline"])) for s in p["shapes"]] for p in d["pictures"]]
    return d
def effect(name): return load("stage-effects", name, _e)


class Base:
    def __init__(self, folder, frame):
        self.empty = Image.open(f"{W}/tmp/{folder}/empty.png").convert("RGB")
        self.places = {l.split()[0]: [float(v) for v in l.split()[1:]] for l in open(f"{W}/tmp/{folder}/places.txt")}
        self.folder = folder
        self.frames = {}
    def at(self, frame):
        n = max(3, min(57, round(frame / 3) * 3))
        if not os.path.exists(f"{W}/tmp/{self.folder}/{n:03d}.png"): n = 3
        if n not in self.frames:
            im = Image.open(f"{W}/tmp/{self.folder}/{n:03d}.png").convert("RGB")
            mask = ImageChops.difference(im, self.empty).convert("L").point(lambda v: 255 if v > 24 else 0)
            self.frames[n] = (im, mask)
        return self.frames[n]


def parts(name, t, foot, m, side, over, still=False, way=None):
    """The parts seen now: (behind?, z, polygons)."""
    e = effect(name)
    if e is None: raise SystemExit("no effect " + name)
    for p in e["parts"]:
        if not p["$type"].endswith("drawn"): continue
        d = drawing(p["drawing"])
        if d is None: raise SystemExit("no drawing " + p["drawing"])
        since, every, rounds = t - p.get("at", 0), p.get("every", .05), p.get("rounds", 1)
        n = len(d["flat"])
        now = math.floor(since / every + 1e-6)
        if now < 0 or now >= n * rounds: continue
        share = since / (every * rounds * n)
        size = p.get("size", 1) * (1 + (p.get("grows", 1) - 1) * share)
        place, moves = p.get("place", [0, 0, 0]), p.get("moves", [0, 0, 0])
        x, y, z = (place[k] + moves[k] * since for k in range(3))
        a = math.radians(p.get("angle", 0)); c, s = math.cos(a), math.sin(a)
        polys = []
        for colour, outlines in d["flat"][now % n]:
            rgb = p.get("colours", {}).get(colour, "#000000")
            for o in outlines:
                pts = []
                for px, py in o:
                    u, v = px / 100 * size, -py / 100 * size
                    u, v = u * c - v * s, u * s + v * c
                    if p.get("lies"):
                        wx, sy = x + u, y * COS + v * SIN
                    else:
                        wx, sy = x + u, y * COS + v
                    pts.append((foot[0] + side * wx * m, foot[1] - sy * m))
                polys.append((rgb, pts))
        depth = z if not p.get("lies") else z - 5
        over.append((depth, polys, p.get("ink", True)))


def draw(im, polys, ink, box):
    d = ImageDraw.Draw(im)
    for rgb, pts in polys:
        q = [((x - box[0]) * S, (y - box[1]) * S) for x, y in pts]
        if len(q) < 3: continue
        if ink:
            w = round(2.6 * S)
            d.line(q + [q[0], q[1]], fill="#0c0806", width=w, joint="curve")
        d.polygon(q, fill=rgb)
        if ink:
            d.line(q + [q[0]], fill="#0c0806", width=round(1.1 * S), joint="curve")


FONT = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 21) if os.path.exists("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf") else None


def frame(base, t, playing, box, numbers=(), tints=True):
    """playing: (effect, fighter, begins, side or None, way (from,to,takes) or None, until)."""
    im, mask = base.at(t * 60)
    im, mask = im.crop(box), mask.crop(box)
    behind, before = [], []
    for name, who, begins, side, way, until in playing:
        if t < begins - 1e-9 or until is not None and t >= until - 1e-9: continue
        x, y, m, looks = base.places[who]
        side = looks if side is None else side
        since = t - begins
        if way:
            x0, y0, m0, _ = base.places[way[0]]; takes = way[1]; k = min(1, since / takes)
            a, b = (x0 - side * .7 * m0, y0 - 1.2 * COS * m0), (x + side * .3 * m, y - 1.2 * COS * m)
            m = m0 + (m - m0) * k
            x, y = a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k + 1.2 * COS * m
        over = []
        parts(name, since, (x, y), m, side, over)
        for o in over: (before if o[0] > 0 else behind).append(o)
        e = effect(name)
        for p in e["parts"]:
            if tints and p["$type"].endswith("tint") and 0 <= since - p.get("at", 0) < p["lasts"]:
                share = (since - p.get("at", 0)) / p["lasts"]; ez = p.get("eases", 0)
                k = p["share"] * (1 if ez <= 0 else min(1, min(share, 1 - share) / ez))
                fm = Image.new("L", mask.size, 0); cut = (int(x - box[0] - .62 * m), int(y - box[1] - 2 * m), int(x - box[0] + .75 * m), int(y - box[1] + .1 * m))
                fm.paste(mask.crop(cut), cut[:2]); fm = fm.point(lambda v: int(v * k))
                im = Image.composite(Image.new("RGB", im.size, p["colour"]), im, fm)
    big = Image.composite(im, base.empty.crop(box), mask) if False else base.empty.crop(box)
    # what lies or stands behind, then the figures, then what is before
    canvas = im.copy().resize((im.width * S, im.height * S), Image.BILINEAR)
    if behind:
        back = base.empty.crop(box).resize(canvas.size, Image.BILINEAR)
        shade = ImageChops.multiply(back, Image.new("RGB", back.size, "white"))
        back = im.copy(); back.paste(base.empty.crop(box), (0, 0), mask)
        back = back.resize(canvas.size, Image.BILINEAR)
        for z, polys, ink in sorted(behind, key=lambda o: o[0]): draw(back, polys, ink, box)
        canvas = Image.composite(canvas, back, mask.resize(canvas.size, Image.BILINEAR))
    for z, polys, ink in sorted(before, key=lambda o: o[0]): draw(canvas, polys, ink, box)
    out = canvas.resize(im.size, Image.LANCZOS)
    d = ImageDraw.Draw(out)
    for who, text, begins in numbers:
        if 0 <= t - begins < 1:
            x, y, m, _ = base.places[who]
            d.text((x - box[0] - 14, y - box[1] - 2.05 * m - (t - begins) * 30), text, fill="white", font=FONT, stroke_width=2, stroke_fill="#201008")
    return out


def strip(base, times, playing, box, numbers=(), columns=6):
    ims = [frame(base, t, playing, box, numbers) for t in times]
    for i, t in zip(ims, times): ImageDraw.Draw(i).text((4, 2), f"{t:.2f}", fill="black", font=FONT)
    w, h = ims[0].size; rows = math.ceil(len(ims) / columns)
    o = Image.new("RGB", (w * min(columns, len(ims)), h * rows))
    for k, i in enumerate(ims): o.paste(i, (k % columns * w, k // columns * h))
    return o


def contact(names, cell=150, columns=8, colours=None):
    """The drawings by themselves, each picture in its box."""
    cells = []
    for n in names:
        d = drawing(n)
        cols = {}
        for e in os.listdir(FOLDERS[0] + "/stage-effects"):
            for p in effect(e[:-5])["parts"]:
                if p.get("drawing") == n: cols.update(p["colours"])
        for k, pic in enumerate(d["flat"]):
            im = Image.new("RGB", (cell * S, cell * S), "#a9c98f"); q = ImageDraw.Draw(im); q.rectangle((cell*S*.08, cell*S*.08, cell*S*.92, cell*S*.92), outline="#789")
            f = cell * .84 / 100
            draw(im, [(cols.get(c, "#f0f"), [(cell / 2 + x * f, cell / 2 + y * f) for x, y in o]) for c, os_ in pic for o in os_], True, (0, 0))
            im = im.resize((cell, cell), Image.LANCZOS); ImageDraw.Draw(im).text((3, 1), f"{n[5:]} {k}", fill="black")
            cells.append(im)
        while len(cells) % columns: cells.append(Image.new("RGB", (cell, cell), "white"))
    o = Image.new("RGB", (cell * columns, cell * math.ceil(len(cells) / columns)), "white")
    for k, i in enumerate(cells): o.paste(i, (k % columns * cell, k // columns * cell))
    return o
