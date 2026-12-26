#!/usr/bin/env python3
# Paints a room's picture from its passes (GM6 step C1; Tools/Scripts/make-room.sh runs it after make.py):
#   paint.py <passes folder> <out folder> [--hours day,dusk,night] [--size 1.0] [--name smithy]
#
# Blender has only measured the room: which two tones each thing has, how much light of every lamp group falls on every point, where the
# point lies, which way it looks, and whose edge is where. Here an hour is laid over it as a painter would: each light in its own colour,
# its shadows cut clean and its fading in soft steps, the shadow tone where no light comes; then the sky, the shafts of light, the ink,
# what shines and what glows. So an hour costs seconds and no new rendering, and all of them fit each other to the pixel.
import argparse
import json
import math
import os
import time

import numpy as np
from PIL import Image
from scipy import ndimage

WIDTH, HEIGHT, LONG, EYE, VANISH = 1280, 900, 1460, 1.42, (690, 232)              # stage.py's camera
UNINKED = 5000                                                                    # room.py's: numbers from here on have no line
INK = "#43282a"                                                                   # the family's ink (Docs/Game/Style.md)


def linear(colour):
    """A hex colour as linear light."""
    c = np.array([int(colour[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4).astype(np.float32)


def shown(c):
    """Linear light as screen values, 0 to 1."""
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(np.maximum(c, 1e-6), 1 / 2.4) - 0.055)


def step(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a + (b - a) * t


def noise(shape, cell, seed, octaves=3, rough=0.5, stretch=1.0):
    """Soft noise from -1 to 1 over a picture: `cell` the size of its blots in pixels, `stretch` how much wider than high."""
    rng = np.random.default_rng(seed)
    out, weight = np.zeros(shape, np.float32), 1.0
    for _ in range(octaves):
        rows, cols = max(2, int(shape[0] / cell) + 3), max(2, int(shape[1] / (cell * stretch)) + 3)
        small = rng.uniform(-1, 1, (rows, cols)).astype(np.float32)
        ys = np.linspace(0.5, 0.5 + shape[0] / cell, shape[0], dtype=np.float32)
        xs = np.linspace(0.5, 0.5 + shape[1] / (cell * stretch), shape[1], dtype=np.float32)
        out += weight * bend(small, ys, xs)
        cell, weight = max(cell / 2.1, 1.0), weight * rough
    return out * 1.35 / (1 + rough + rough * rough)


def bend(small, ys, xs):
    """A coarse grid read smoothly along rows ys and columns xs."""
    ys, xs = np.clip(ys, 0, small.shape[0] - 1.001), np.clip(xs, 0, small.shape[1] - 1.001)
    y, x = ys.astype(int), xs.astype(int)
    fy, fx = ys - y, xs - x
    fy, fx = (fy * fy * (3 - 2 * fy))[:, None], (fx * fx * (3 - 2 * fx))[None]
    top = small[y][:, x] * (1 - fx) + small[y][:, x + 1] * fx
    low = small[y + 1][:, x] * (1 - fx) + small[y + 1][:, x + 1] * fx
    return top * (1 - fy) + low * fy


def blur(a, size):
    """A soft wide blur, made on a small copy."""
    k = max(1, int(size / 5))
    if k > 1:
        h, w = a.shape[0] // k * k, a.shape[1] // k * k
        rest = [(0, k - (a.shape[0] - h) if h < a.shape[0] else 0), (0, k - (a.shape[1] - w) if w < a.shape[1] else 0)] + [(0, 0)] * (a.ndim - 2)
        full = np.pad(a, rest, "edge")
        small = full.reshape(full.shape[0] // k, k, full.shape[1] // k, k, *a.shape[2:]).mean((1, 3))
    else:
        small = a
    small = ndimage.gaussian_filter(small, [size / k, size / k] + [0] * (a.ndim - 2), mode="nearest")
    return grown(small, a.shape, k) if k > 1 else small


def grown(small, shape, k):
    """A small copy back at full size, smoothly."""
    out = []
    ys = (np.arange(shape[0], dtype=np.float32) + 0.5) / k - 0.5
    xs = (np.arange(shape[1], dtype=np.float32) + 0.5) / k - 0.5
    planes = [small] if small.ndim == 2 else [small[..., i] for i in range(small.shape[2])]
    for plane in planes:
        ys_, xs_ = np.clip(ys, 0, plane.shape[0] - 1.001), np.clip(xs, 0, plane.shape[1] - 1.001)
        y, x = ys_.astype(int), xs_.astype(int)
        fy, fx = (ys_ - y)[:, None], (xs_ - x)[None]
        top, low = plane[y], plane[np.minimum(y + 1, plane.shape[0] - 1)]
        x1 = np.minimum(x + 1, plane.shape[1] - 1)
        out.append((top[:, x] * (1 - fx) + top[:, x1] * fx) * (1 - fy) + (low[:, x] * (1 - fx) + low[:, x1] * fx) * fy)
    return out[0] if small.ndim == 2 else np.stack(out, -1)


# ---- The hours ------------------------------------------------------------------------------------------------------------------------
# light: each lamp group's colour and strength; soft: how much of it stays without a hard edge; amb: what is everywhere; shadow: what the
# shadow tones are drawn toward; out: the country's sun and shadow; sky: from the horizon up; air: the shafts' colour and strength.
HOURS = {
    "day": dict(
        light={"sky": ("#f1f3f6", 1.05), "day": ("#ffeeb8", 1.70), "fire": ("#ff9a45", 0.50), "iron": ("#ffb052", 0.32), "lamp": ("#ffc66e", 0.12),
            "fill": ("#ffefd2", 0.58)},
        amb=("#cdbfc4", 0.40), dim=1.0,
        out=dict(sun="day", **{"from": (-0.62, -0.42, 0.66)}, light=("#fff6da", 1.12), shade=("#b6c6ee", 0.78), haze=("#d5ecf4", 0.72)),
        sky=["#d9f2f5", "#a5dcf2", "#6cbdec", "#4aa0e0"], cloud=("#ffffff", "#c9dff2", 0.50), air=("#ffe6b8",
            0.95), beam=0.55, glow=0.62, vignette=0.16, faint=0.35),
    "dusk": dict(
        light={"sky": ("#ffb07c", 0.62), "dusk": ("#ff9a4a", 1.75), "fire": ("#ff8a3a", 0.86), "iron": ("#ffa748", 0.45), "lamp": ("#ffbf62", 0.50),
            "fill": ("#c993a8", 0.36)},
        amb=("#8f7bb0", 0.36), dim=0.96,
        out=dict(sun="dusk", light=("#ffb268", 1.10), shade=("#8f76b8", 0.66), haze=("#ffc08a", 0.80)),
        sky=["#ffd08a", "#ff9d6c", "#d9708c", "#7a5aa6"], cloud=("#ffd9a0", "#c0688c", 0.60), air=("#ff9d50",
            0.80), beam=0.20, glow=0.95, vignette=0.26, faint=0.80),
    "night": dict(
        light={"sky": ("#7f9ae6", 0.34), "moon": ("#9db8ff", 0.72), "fire": ("#ff8432", 1.20), "iron": ("#ffa040", 0.62), "lamp": ("#ffb856", 1.10),
            "fill": ("#6d74b8", 0.13)},
        amb=("#4a4f9a", 0.26), dim=0.92,
        out=dict(sun="moon", light=("#8fa9ea", 0.44), shade=("#4a5aa8", 0.26), haze=("#3e5596", 0.72), pale=0.55, panes="#ffbe62"),
        sky=["#4c66ac", "#32488c", "#1f2e68", "#141d4a"], cloud=("#6f86c4", "#354a88", 0.35), air=("#a9c0ff",
            0.30), beam=0.05, glow=1.25, vignette=0.40, faint=1.10),
}

# What a region's air and sky are like where they aren't the green lands' (a row's entries go over HOURS', the room's own facts over both).
SKIES = {
    "sandstone": {
        "day": dict(out=dict(haze=("#f1e2c0", 0.62)), sky=["#f4ecd2", "#c4e2e6", "#7cc0e6", "#4f9fdc"]),
        "dusk": dict(out=dict(haze=("#ffbe80", 0.80))),
        "night": dict(out=dict(haze=("#4c5688", 0.66))),
    },
    # Ash hangs over the dark lands: a pale rosy day, a red evening, and by night the glow of far fires under a violet sky.
    "basalt": {
        "day": dict(out=dict(light=("#fff2dc", 1.14), shade=("#bdb8de", 0.84), haze=("#ead6cf", 0.66)),
            sky=["#fde4cf", "#e8d2d0", "#bcbcd4", "#8c9dc8"], cloud=("#fff1e4", "#b79fb0", 0.55)),
        "dusk": dict(out=dict(light=("#ff9455", 1.10), shade=("#8a6aa6", 0.66), haze=("#e5805c", 0.74)),
            sky=["#ffb066", "#f0704e", "#ac3f58", "#54305c"], cloud=("#ffb47c", "#8f3752", 0.60), air=("#ff8f4c", 0.80)),
        "night": dict(amb=("#544f98", 0.32), out=dict(light=("#9a9fdc", 0.44), shade=("#54508f", 0.27), haze=("#33294c", 0.74)),
            sky=["#84485c", "#4a3a68", "#28254e", "#171838"], cloud=("#86688a", "#40304f", 0.35)),
    },
}


class Room:
    """A room's passes, and what every hour shares: where each pixel looks, how far it lies, the ink."""

    def __init__(self, folder):
        self.folder = folder
        load = lambda name: np.load(os.path.join(folder, name + ".npy")).astype(np.float32)                                          # noqa: E731
        with open(os.path.join(folder, "facts.json")) as file:
            self.facts = json.load(file)
        self.lit, self.shade = load("lit")[..., :3], load("shade")[..., :3]
        self.cover = np.clip(load("alpha")[..., 0], 0, 1)
        inside = np.maximum(self.cover, 1e-3)[..., None]                          # edges against the sky: their own colour, not darkened
        self.lit, self.shade = self.lit / inside, self.shade / inside
        aux = load("aux") / inside
        self.glow, self.figure, self.gloss = np.clip(aux[..., 0], 0, 1), aux[..., 1], np.clip(aux[..., 2], 0, 1)
        self.place, self.turn = load("place"), load("turn")
        self.turn /= np.maximum(np.linalg.norm(self.turn, axis=-1, keepdims=True), 1e-4)
        self.shape = self.cover.shape
        self.size = self.shape[1] / WIDTH
        self.outdoors = self.abroad()
        self.people = self.figure > 0.8
        self.lights = {name[6:-4]: np.maximum(load(name[:-4]), 0) for name in sorted(os.listdir(folder)) if name.startswith("light-")}
        h, w = self.shape
        y, x = np.mgrid[0:h, 0:w].astype(np.float32)
        self.x, self.y = (x + 0.5) / self.size, (y + 0.5) / self.size              # in the 1280 x 900 picture's points
        self.ray = np.stack([(self.x - VANISH[0]) / LONG, np.ones_like(self.x), -(self.y - VANISH[1]) / LONG], -1)
        self.far = np.where(self.cover > 0.02, self.place[..., 1] / np.maximum(self.cover, 0.02), 1e4)
        self.forms = {}

    def abroad(self):
        """How much of each pixel stands out of doors, from the finer pass, so that a door post's edge against the meadow is smooth."""
        mats = np.rint(np.load(os.path.join(self.folder, "line-numbers.npy"))[..., 2]).astype(int)
        k = mats.shape[0] // self.shape[0]
        x0, x1 = self.facts.get("sides", (-99, 99))
        without = (self.place[..., 1] > self.facts["wall"]) | (self.place[..., 0] < x0) | (self.place[..., 0] > x1)
        sure = (np.abs(self.figure - 0.5) < 0.02) & (self.cover > 0.99) & without
        values, counts = np.unique(mats[::k, ::k][sure], return_counts=True)
        out = np.isin(mats, values[counts > 40]).astype(np.float32)
        return out.reshape(self.shape[0], k, self.shape[1], k).mean((1, 3))

    def opening(self, hole):
        """An opening's middle, the way into the room from it, and its frame: a point of its plane and the plane's two axes, along which
        its `rect` is measured. A hole in the back wall or a side wall says only which; one in a sloping roof brings its own frame."""
        a0, z0, a1, z1 = hole["rect"]
        side = hole.get("side", "back")
        if "frame" in hole:
            origin, u, v, into = (np.array(hole["frame"][k], np.float32) for k in ("at", "u", "v", "into"))
        elif side == "back":
            origin, u, v, into = (np.array(q, np.float32) for q in ((0, self.facts["wall"], 0), (1, 0, 0), (0, 0, 1), (0, -1, 0)))
        else:
            x = self.facts["sides"][0 if side == "left" else 1]
            origin, u, v, into = (np.array(q, np.float32) for q in ((x, 0, 0), (0, 1, 0), (0, 0, 1), (1 if side == "left" else -1, 0, 0)))
        return origin + u * (a0 + a1) / 2 + v * (z0 + z1) / 2, into, (origin, u, v)

    # -- how a light falls ------------------------------------------------------------------------------------------------------------
    def reach(self, name):
        """How strong a group's light would be at each point if it met the surface squarely, by distance alone, 1 near the lamp."""
        p, f = self.place, self.facts
        near = lambda at, a: 1 / (((p - np.array(at, np.float32)) ** 2).sum(-1) + a * a)                                             # noqa: E731
        if name in f["lights"]:                                 # lamps: where they hang, each with its share; how large; how strong
            lamps = f["lights"][name]
            return sum(near(at[:3], lamps["size"]) * at[3] for at in lamps["at"]) * lamps["size"] ** 2 * lamps["power"]
        if name == "sky":
            total = 0
            for hole in f["openings"]:
                at, way, _ = self.opening(hole)
                d = p - at
                away = np.sqrt((d ** 2).sum(-1)) + 1e-3
                total = total + hole["sky"] * (0.35 + 0.65 * np.clip((d * way).sum(-1) / away, 0, 1)) / (away ** 2 * 0.30 + 1)
            return total
        return np.ones(self.shape, np.float32)

    def form(self, name):
        """(how far the light reaches, how squarely it falls, 0 to 1), the second free of the first: what a painter cuts his shadows by."""
        if name not in self.forms:
            light, reach = self.lights[name], self.reach(name)
            r = light / np.maximum(reach, 1e-4)
            inner = (self.cover > 0.99) & (self.outdoors < 0.5) & (self.glow < 0.5) & (light > 1e-4)
            if name in ("day", "dusk", "moon"):
                inner = (self.cover > 0.99) & (light > 0.05)
                top = np.percentile(r[inner], 90) if inner.sum() > 50 else 1.0
            else:
                top = np.percentile(r[inner], 90)
            self.forms[name] = (reach, np.clip(r / max(top, 1e-5), 0, 1.6))
        return self.forms[name]

    def fallen(self, name, brush):
        """A group's light as it is painted: clean where it stops, stepping softly where it fades."""
        reach, form = self.form(name)
        soft = np.clip(form, 0, 1)
        if name == "fill":
            return 0.45 * soft + 0.55 * step(form + 0.03 * brush, 0.34, 0.60)
        if name in ("day", "dusk", "moon"):
            # The smithy's moon lights the doorstep: what comes in by the window would lie about as two white scraps.
            here = 1.0 if name != "moon" else (self.place[..., 0] > self.facts.get("moon_from", -99)) | (self.far > self.facts["wall"])
            return step(form, 0.22, 0.40) * (0.80 + 0.20 * soft) * here
        cut = np.where(self.people, step(form, 0.24, 0.34), step(form + 0.025 * brush, 0.20, 0.40))
        lying = 0.38 * soft + 0.50 * cut + 0.12 * step(form, 0.70, 0.85)
        level = np.log2(np.maximum(reach, 1e-4) * 32 + 1) / 5 + 0.030 * brush      # about 1 at the lamp, 0 far away
        level = np.where(self.people, np.minimum(level, 0.86), level)    # a face beside a lamp keeps its colours
        steps = 4.0
        whole = np.floor(level * steps)
        part = level * steps - whole
        stepped = (whole + step(part, 0.25, 0.75)) / steps
        return lying * np.maximum(mix(level, stepped, 0.55), 0) ** 1.35

    def stain(self, name):
        """The colours the sun takes on in coloured glass, where it falls: an opening's `stain` is a grid of colours, its foot last."""
        tint = np.ones((*self.shape, 3), np.float32)
        way = np.array(self.facts["suns"][name], np.float32)
        for hole in self.facts["openings"]:
            if "stain" not in hole:
                continue
            _, into, (origin, along, up) = self.opening(hole)
            back = ((self.place - origin) * into).sum(-1) / float((way * into).sum())
            there = self.place - origin - way * back[..., None]
            (u0, v0, u1, v1), grid = hole["rect"], np.array([[linear(c) for c in row] for row in hole["stain"]], np.float32)
            rows, cols = grid.shape[:2]
            u, v = (there @ along - u0) / (u1 - u0) * cols, (v1 - there @ up) / (v1 - v0) * rows
            inside = (back > 0) & (u > -0.1) & (u < cols + 0.1) & (v > -0.1) & (v < rows + 0.1)
            colour = grid[np.clip(v, 0, rows - 1).astype(int), np.clip(u, 0, cols - 1).astype(int)]
            tint = np.where(inside[..., None], mix(1.0, colour * 1.2, hole.get("much", 0.6)), tint)
        return ndimage.gaussian_filter(tint, [1.2 * self.size, 1.2 * self.size, 0]) if (tint != 1).any() else tint

    # -- the ink ----------------------------------------------------------------------------------------------------------------------
    def ink(self):
        """How much ink lies on every pixel: things' outlines, thinner lines inside them, thinnest where a surface bends; all of them
        thinner with distance. Found at twice the picture's size, so a line's edge is smooth."""
        kept = os.path.join(self.folder, "ink.npy")
        if os.path.exists(kept):
            return np.load(kept).astype(np.float32)
        load = lambda name: np.load(os.path.join(self.folder, name + ".npy")).astype(np.float32)                                     # noqa: E731
        numbers, place, turn = load("line-numbers"), load("line-place"), load("line-turn")
        thing, part = numbers[..., 0], numbers[..., 1]
        far = np.where(thing > 0, place[..., 1], 1e4)
        mats = np.rint(numbers[..., 2]).astype(int)
        glowing = np.isin(mats, self.glow_numbers(mats))
        scale = far.shape[1] / WIDTH                                                # ink pixels in a point of the 1280 picture
        strong, thin = np.zeros(far.shape, bool), np.zeros(far.shape, bool)
        weight = np.zeros(far.shape, np.float32)
        for axis in (0, 1):
            a = (slice(None, -1), slice(None)) if axis == 0 else (slice(None), slice(None, -1))
            b = (slice(1, None), slice(None)) if axis == 0 else (slice(None), slice(1, None))
            other = np.rint(thing[a]) != np.rint(thing[b])
            bare = (np.maximum(thing[a], thing[b]) > UNINKED) | (~other & (np.minimum(part[a], part[b]) < 0))
            inner = ~other & (np.abs(part[a] - part[b]) > 0.5)
            gap = np.abs(far[a] - far[b])
            nearest = np.minimum(far[a], far[b])
            fold = ~other & ((turn[a] * turn[b]).sum(-1) < 0.55) & (nearest < 20)
            jump = ~other & (gap > 0.035 * nearest) & (nearest < 30)
            shine = glowing[a] | glowing[b] | bare
            deep = np.clip(gap / 0.5, 0, 1)
            for edge, target, power in ((other & ~shine, strong, 0.72 + 0.28 * deep), ((inner | fold) & ~shine, thin,
                    np.full(gap.shape, 0.55, np.float32)), (jump & ~shine, thin, np.full(gap.shape, 0.9, np.float32))):
                front = far[a] <= far[b]
                for side, cut in ((a, edge & front), (b, edge & ~front)):
                    target[side] |= cut
                    weight[side] = np.where(cut, np.maximum(weight[side], power), weight[side])
        total = np.zeros(far.shape, np.float32)
        wobble = 1 + 0.16 * noise(far.shape, 46 * scale, 5, 2)
        for edges, wide in ((strong, 1.75), (thin, 1.15)):
            away, at = ndimage.distance_transform_edt(~edges, return_indices=True)
            away = away.astype(np.float32)
            of = far[at[0], at[1]]
            w = weight[at[0], at[1]]
            size = wide * scale * w * np.clip((8.5 / np.maximum(of, 1.0)) ** 0.55, 0.0, 1.45) * wobble
            size = np.where(of > 12.5, size * np.clip(1.15 - (of - 12) / 28, 0.0, 1), size)      # out of doors it thins to nothing
            for x, y, z, r, share in self.facts.get("fine", ()):       # a child's hand: a line as thick as its fingers would eat them
                there = ((place - np.array((x, y, z), np.float32)) ** 2).sum(-1)[at[0], at[1]] < r * r
                size = np.where(there, size * share, size)
            full = np.clip(size / 0.9, 0, 1)
            total = np.maximum(total, np.clip(size / 2 - away + 0.5, 0, 1) * full * np.clip(0.65 + 0.35 * w / 0.7, 0, 1))
        k = far.shape[0] // self.shape[0]
        out = total.reshape(self.shape[0], k, self.shape[1], k).mean((1, 3))
        np.save(kept, out.astype(np.float16))
        return out

    def glow_numbers(self, mats):
        """The numbers of the materials that glow, read off the picture itself."""
        k = mats.shape[0] // self.shape[0]
        return np.unique(mats[::k, ::k][self.glow > 0.9])

    # -- an hour ----------------------------------------------------------------------------------------------------------------------
    def hour(self, name):
        h = self.said(name)
        brush = noise(self.shape, 34 * self.size, 3, 3, 0.55, 1.6)                 # the hand's unevenness
        light = np.zeros((*self.shape, 3), np.float32)
        beam = 0.0                                                                  # where the sun itself lies: brighter than any lamp
        for group, (colour, power) in h["light"].items():
            if power and group in self.lights:
                fallen = self.fallen(group, brush)[..., None] * linear(colour)
                if group == h["out"]["sun"]:
                    fallen = fallen * self.stain(name)
                light += fallen * power
                if group == h["out"]["sun"]:
                    beam = fallen * h["beam"]
        value = light @ np.array([0.30, 0.55, 0.15], np.float32)
        key = step(value, 0.04, 0.56)[..., None]
        amb = linear(h["amb"][0]) * h["amb"][1] * 1.6
        full = light * 1.10 + amb
        full = np.where(full > 0.8, 0.8 + (full - 0.8) / (1 + 0.55 * (full - 0.8)), full)      # strong light bends over, it does not burn out
        picture = mix(self.shade * full, self.lit * (full + beam), key) * h["dim"]
        picture = self.shine(picture, h, light)
        picture = mix(picture, self.country(name, h), self.outdoors[..., None])
        if "floor" in h:                                        # a pale floor by night would outshine the goods
            ground = (self.turn[..., 2] > 0.9) & (self.place[..., 2] < 0.04) & (self.figure < 0.3) & (self.outdoors < 0.5)
            picture = picture * np.where(ground, h["floor"], 1.0)[..., None]
        glowing = self.lit * (1.05 if name == "day" else 1.18)
        faint = np.where(self.glow > 0.9, self.glow, self.glow * h["faint"])          # a potion's own light tells only in the dark
        picture = mix(picture, glowing, faint[..., None])
        # The ink takes the colour of what it is drawn on, darkened to the family's.
        ink = self.ink()[..., None]
        under = picture * 0.16 + linear(INK) * mix(0.35, 1.0, np.clip(value, 0, 1))[..., None] * (0.9 if name == "day" else 0.7)
        picture = mix(picture, np.where(self.outdoors[..., None] > 0.5, picture * 0.35, under), ink * 0.94)
        picture = mix(self.heaven(name, h), picture, self.cover[..., None])
        picture = self.air(picture, name, h)
        picture = self.sparks(picture, name, h)
        picture = self.bloom(picture, h)
        # The corners fall away a little; the top, where the window's title stands, stays calm.
        dx, dy = (self.x / WIDTH - 0.5) * 2, (self.y / HEIGHT - 0.42) * 2
        edge = step(dx * dx * 0.75 + dy * dy * 0.62, 0.35, 1.7)
        picture = picture * (1 - h["vignette"] * edge)[..., None]
        grain = noise(self.shape, 2.2 * self.size, 8, 2) * 0.006
        return np.clip(shown(picture) + grain[..., None], 0, 1)

    def said(self, name):
        """An hour as the room would have it: HOURS, and what its region's sky and the room's facts say otherwise."""
        h = dict(HOURS[name])
        for said in (SKIES.get(self.facts.get("region"), {}), self.facts.get("hours", {})):
            for key, value in said.get(name, {}).items():
                h[key] = {**h[key], **value} if isinstance(value, dict) else value
        return h

    def shine(self, picture, h, light):
        """Bright marks where metal and glaze throw a lamp back at the eye."""
        if self.gloss.max() <= 0:
            return picture
        eye = np.array([0, 0, EYE], np.float32) - self.place
        eye /= np.maximum(np.linalg.norm(eye, axis=-1, keepdims=True), 1e-4)
        f = self.facts
        hard = {"fire": 18, "lamp": 40, "iron": 24}
        lamps = [(group, at[:3], hard.get(group, 26)) for group, lamps in f["lights"].items() for at in lamps["at"] if at[3] > 0.5]
        lamps += [("sky", [*self.opening(f["openings"][0])[0][:2], 1.3], 9), ("fill", [-1.6, 0.4, 2.5], 26)]
        for group, at, hard in lamps:
            if group not in h["light"] or group not in self.lights:
                continue
            colour, power = h["light"][group]
            way = np.array(at, np.float32) - self.place
            away = np.linalg.norm(way, axis=-1, keepdims=True)
            half = way / np.maximum(away, 1e-3) + eye
            half /= np.maximum(np.linalg.norm(half, axis=-1, keepdims=True), 1e-4)
            spot = np.clip((half * self.turn).sum(-1), 0, 1) ** hard
            reached = step(self.form(group)[1], 0.05, 0.2)
            mark = step(spot, 0.55, 0.72) * reached * self.gloss * np.clip(power * 1.3 / (0.4 + 0.12 * away[..., 0] ** 2), 0, 1)
            picture = picture + (linear(colour) * 0.75 + 0.15) * mark[..., None] * 0.62
        return picture

    def country(self, name, h):
        """What stands out of doors: the hour's sun and shadow, and the air between."""
        out = h["out"]
        if "from" in out:                                       # a painter's sun of its own: the true one stands behind all this
            way = np.array(out["from"], np.float32)
            sun = step((self.turn * way).sum(-1) / np.linalg.norm(way) + 0.05 * noise(self.shape, 9 * self.size, 12, 2), 0.18, 0.34)[..., None]
        else:
            sun = step(self.form(out["sun"])[1], 0.25, 0.45)[..., None]
        picture = mix(self.shade * linear(out["shade"][0]) * out["shade"][1] * 1.25, self.lit * linear(out["light"][0]) * out["light"][1], sun)
        if "pale" in out:                                       # by moonlight the eye sees little colour
            grey = (picture @ np.array([0.25, 0.60, 0.15], np.float32))[..., None] * linear(out["light"][0]) * 1.9
            picture = mix(picture, grey, out["pale"])
        if "panes" in out:                                      # someone is at home over there
            for x, y, z, wide, high in self.facts.get("panes", ()):
                there = (np.hypot(self.place[..., 0] - x, self.place[..., 1] - y) < wide) & (np.abs(self.place[..., 2] - z) < high)
                picture = mix(picture, linear(out["panes"]), there[..., None] * 1.0)
        haze = (1 - np.exp(-np.maximum(self.far - 14, 0) / 190))[..., None] * out["haze"][1]
        return mix(picture, linear(out["haze"][0]), haze)

    def heaven(self, name, h):
        """The sky: its colours from the hills up, clouds with a light and a shadow side, stars and the moon by night."""
        up = np.clip((VANISH[1] - self.y) / 118, -0.05, 1.6)
        stops = [linear(c) for c in h["sky"]]
        picture = np.zeros((*self.shape, 3), np.float32) + stops[0]
        for i, at in enumerate((0.12, 0.45, 0.85)):
            picture = mix(picture, stops[i + 1], step(up, at, at + 0.42)[..., None])
        if name == "night":
            rng = np.random.default_rng(11)
            x0, y0, x1, y1 = self.facts["stars"]
            for _ in range(150):
                x, y, r, b = rng.uniform(x0, x1), rng.uniform(y0, y1), rng.uniform(0.35, 0.95), rng.uniform(0.35, 1.0)
                picture = self.dot(picture, x, y, r, linear("#eaf0ff"), b)
            mx, my, mr = self.facts["moon"]
            away = np.hypot(self.x - mx, self.y - my)
            picture = picture + linear("#8fa8f0") * (np.exp(-(away / 34) ** 1.3) * 0.55)[..., None]
            disc = step(mr + 0.6 - away, 0, 1.2)
            sea = step(noise(self.shape, 9 * self.size, 21, 2), 0.05, 0.35) * 0.22
            picture = mix(picture, linear("#fff6d8")[None] * (1 - sea)[..., None], disc[..., None])
        light, dark, much = h["cloud"]
        shape = np.zeros(self.shape, np.float32)
        low = np.zeros(self.shape, np.float32)
        for x, y, wide, seed in self.facts["clouds"]:
            rng = np.random.default_rng(seed)
            for i in range(9):
                u = (i / 8 - 0.5) * 2
                r = wide * 0.24 * (1 - 0.62 * u * u) * rng.uniform(0.75, 1.2)
                d = np.hypot((self.x - x - u * wide * 0.8), (self.y - y + r * 0.55) * 1.12)
                puff = step(r - d, -0.6, 0.6) * (self.y < y)
                shape = np.maximum(shape, puff)
                low = np.maximum(low, puff * step(np.hypot(self.x - x - u * wide * 0.8 + r * 0.30, (self.y - y + r * 0.95)) / r, 0.80, 0.95))
        cloud = mix(linear(light), linear(dark), low[..., None] * 0.8)
        return mix(picture, cloud, (shape * (0.55 + much * 0.6))[..., None])

    def dot(self, picture, x, y, radius, colour, bright):
        """A small round light laid onto the picture (added where it is)."""
        s = self.size
        r = int(radius * 5 * s) + 2
        cx, cy = int(x * s), int(y * s)
        x0, x1, y0, y1 = max(cx - r, 0), min(cx + r + 1, self.shape[1]), max(cy - r, 0), min(cy + r + 1, self.shape[0])
        if x0 >= x1 or y0 >= y1:
            return picture
        away = np.hypot(self.x[y0:y1, x0:x1] - x, self.y[y0:y1, x0:x1] - y)
        k = np.clip((radius - away) * s + 0.5, 0, 1) + 0.35 * np.exp(-(away / (radius * 1.7)) ** 2)
        picture[y0:y1, x0:x1] = mix(picture[y0:y1, x0:x1], colour * bright, np.clip(k * bright, 0, 1)[..., None])
        return picture

    # -- the air ----------------------------------------------------------------------------------------------------------------------
    def air(self, picture, name, h):
        """The shafts of light that stand in the smoky air between door, window and floor: at each point of the way from the eye it is
        asked whether the sun sees it through an opening."""
        f = self.facts
        colour, power = h["air"]
        k = max(1, round(self.size * 2))                                            # on a small copy: the shafts are soft
        ray, far = self.ray[k // 2::k, k // 2::k], np.minimum(self.far[k // 2::k, k // 2::k], f["wall"])
        way = np.array(f["suns"][name], np.float32)
        eye = np.array([0, 0, EYE], np.float32)
        count = 72
        total = np.zeros(far.shape, np.float32)
        rng = np.random.default_rng(4)
        start = 2.5
        jitter = rng.uniform(0, 1, far.shape).astype(np.float32)
        length = np.maximum(far - start, 0)
        for i in range(count):
            d = start + length * (i + jitter) / count
            p = eye + ray * d[..., None]
            for hole in f["openings"]:
                _, into, (origin, along, up) = self.opening(hole)
                across = float((way * into).sum())
                if abs(across) < 1e-3 or not hole.get("air", 1.0):
                    continue
                back = ((p - origin) * into).sum(-1) / across                       # how far toward the sun to the opening
                there = p - origin - way * back[..., None]
                u, v = (there * along).sum(-1), (there * up).sum(-1)
                (u0, v0, u1, v1), soft = hole["rect"], 0.015 + 0.012 * np.maximum(back, 0)
                inside = step(u, u0 - soft, u0 + soft) * step(-u, -u1 - soft, -u1 + soft) * step(v, v0 - soft, v0 + soft) * step(-v, -v1 - soft,
                    -v1 + soft)
                bars = hole.get("bars")
                if bars:
                    for t in bars["x"]:
                        inside = inside * step(np.abs(u - (u0 + (u1 - u0) * t)), bars["wide"] * 0.3, bars["wide"] * 0.8 + soft)
                    for t in bars["z"]:
                        inside = inside * step(np.abs(v - (v0 + (v1 - v0) * t)), bars["wide"] * 0.3, bars["wide"] * 0.8 + soft)
                total += inside * (back > 0) * hole.get("air", 1.0) * np.exp(-np.maximum(back, 0) / 5.5)
        total *= length / count
        smoke = 1 + 0.35 * noise(far.shape, 60 / 2, 9, 3, 0.5, 2.2)
        total = ndimage.gaussian_filter(total * smoke, 1.6)
        shaft = grown(total, self.shape, k)
        shaft = 1 - np.exp(-shaft * 0.62 * power)
        shaft = shaft * np.where((self.outdoors > 0.5) | (self.cover < 0.5), 0.25, 1.0)
        tint = linear(colour)
        picture = picture * (1 - 0.30 * shaft[..., None]) + tint * (shaft * 0.40)[..., None]
        # Dust hanging in it.
        rng = np.random.default_rng(6)
        x0, y0, x1, y1 = f.get("dust", (300, 140, 1200, 760))
        for _ in range(260):
            x, y = rng.uniform(x0, x1), rng.uniform(y0, y1)
            s = shaft[min(int(y * self.size), self.shape[0] - 1), min(int(x * self.size), self.shape[1] - 1)]
            if s > 0.10:
                picture = self.dot(picture, x, y, rng.uniform(0.45, 1.15), mix(tint, np.ones(3, np.float32), 0.4),
                    min(0.9, s * 1.6) * rng.uniform(0.4, 1.0))
        return picture

    def sparks(self, picture, name, h):
        """What the fire and the hammer throw into the air, and the steam over a trough, a kettle or a pot."""
        f = self.facts
        rng = np.random.default_rng(31)
        at = lambda p: (VANISH[0] + LONG * p[0] / p[1], VANISH[1] - LONG * (p[2] - EYE) / p[1])                                       # noqa: E731
        for steam in f.get("steam", ()):
            sx, sy = at(steam["at"])
            high, wide = steam["high"], steam["wide"]
            rise = np.zeros(self.shape, np.float32)
            for i in range(9):
                t = i / 8
                cx, cy, r = sx + wide * 0.9 * math.sin(1.6 * i + steam.get("turn", 0)) * (0.4 + t), sy - 4 - high * t, wide * (1 + 1.3 * t)
                rise = np.maximum(rise, np.exp(-(((self.x - cx) / r) ** 2 + ((self.y - cy) / (r * 1.15)) ** 2) * 1.4) * (1 - t) ** 0.8)
            wisps = step(noise(self.shape, 2.6 * wide * self.size, 17, 3, 0.55, 0.7), -0.35, 0.45)
            rise = rise * (0.35 + 0.65 * wisps) * (self.far > steam["at"][1] - 0.32) * steam.get("much", 0.42)
            light = 0.95 if name == "day" else 0.62 if name == "dusk" else 0.36
            tint = linear(steam.get("tint", "#fff4e4")) if name != "night" else linear(steam.get("night", steam.get("tint", "#fff4e4")))
            picture = mix(picture, tint * light * (steam.get("glow", 1.0) if name == "night" else 1.0), rise[..., None])
        hot, warm = linear("#fff0b4"), linear("#ff8a2c")
        if "work" in f:
            wx, wy = at(f["work"])
            for i in range(46):                                                     # off the iron, low arcs
                a = math.radians(rng.uniform(12, 168))
                far = rng.uniform(8, 74) * (0.6 + 0.4 * abs(math.cos(a)))
                x, y = wx + far * math.cos(a), wy - far * math.sin(a) * 0.72 + 0.0058 * far * far
                tail = rng.uniform(1.5, 6.5)
                dx, dy = math.cos(a), -math.sin(a) * 0.72 + 0.0116 * far
                size = rng.uniform(0.55, 1.15)
                for j in range(6):
                    picture = self.dot(picture, x - dx * tail * j / 5, y - dy * tail * j / 5, size * (1 - 0.13 * j), mix(hot, warm, j / 6), 1.0)
        for x, y, z, wide, high, count, colour in f.get("motes", ()):               # up from the coals, or out of a brew
            fx, fy = at((x, y, z))
            cold = linear(colour) if colour else warm
            for _ in range(count):
                x, y = fx + rng.normal(0, wide), fy - rng.uniform(4, high)
                if self.y[0, 0] < y:
                    picture = self.dot(picture, x, y, rng.uniform(0.45, 1.0), mix(hot, cold, rng.random()), rng.uniform(0.6, 1.0))
        return picture

    def bloom(self, picture, h):
        """The glow about flames, lamps and hot iron."""
        source = np.clip(self.lit, 0, 1) * (self.glow * self.cover)[..., None]
        s = self.size
        small = blur(source, 5 * s) * 0.42 + blur(source, 20 * s) * 0.62 + blur(source, 62 * s) * 0.85
        halo = np.zeros((*self.shape, 3), np.float32)
        for x, y, z, size, power, colour in self.facts["halos"]:
            x, y = VANISH[0] + LONG * x / y, VANISH[1] - LONG * (z - EYE) / y
            away = np.hypot(self.x - x, self.y - y) / size
            halo += (power * (0.40 * np.exp(-(away / 26) ** 1.2) + 0.20 * np.exp(-(away / 85) ** 1.4)))[..., None] * linear(colour)
        # Fire's light is reddened by the smoky air; what glows in another colour keeps it.
        red = small.max(-1, keepdims=True)
        cold = step(np.maximum(small[..., 1:2] - small[..., 0:1], small[..., 2:] - small[..., 1:2] * 0.9) / np.maximum(red, 1e-4), 0.0, 0.25)
        add = small * mix(linear("#ffb468"), np.ones(3, np.float32), cold) * 1.15 + halo * 0.75
        add = add * h["glow"]
        return picture + add * (1 - 0.6 * np.clip(picture, 0, 1))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("passes")
    parser.add_argument("out")
    parser.add_argument("--hours", default="day,dusk,night")
    parser.add_argument("--name", default="smithy")
    given = parser.parse_args()
    os.makedirs(given.out, exist_ok=True)
    room = Room(given.passes)
    for hour in given.hours.split(","):
        begun = time.time()
        picture = room.hour(hour)
        path = os.path.join(given.out, f"{given.name}-{hour}.png")
        Image.fromarray((picture * 255 + 0.5).astype(np.uint8)).save(path)
        print(f"wrote {path} in {time.time() - begun:.0f} s")


if __name__ == "__main__":
    main()
