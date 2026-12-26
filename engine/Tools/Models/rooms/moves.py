#!/usr/bin/env python3
# What moves in a room's picture (GM6-115; Tools/Scripts/make-room.sh runs it after paint.py):
#   moves.py <passes folder> <out folder> [--hours day,dusk,night] [--name smithy]
#
# From the same passes and facts as the picture it cuts the cels a drawn film is made of, so a new scene brings its own places along:
#   still    the picture as it is without what moves there: no flame, no steam, no spark
#   flame    a painted flame by itself, whole behind what stands before it; the game bends it
#   still    again, what stands before that flame: coals, an arm
#   steam    where it stands: the game draws it; and a still over it again, what paint.py leaves free of it because it stands nearer
#   rising, struck    where sparks climb or fly off the iron: the game draws them
# and a small map of light: how much of every point's light the fire gives, how much these lamps, how much those.
# It writes <name>-<hour>-moves.png (one sheet with all of that) and <name>-<hour>-moves.json (the record ui.picture-moves, in the picture's
# pixels). The picture itself stays as paint.py made it: whoever wants no movement sees it whole.
import argparse
import copy
import json
import math
import os
import sys
import time

import numpy as np
from PIL import Image
from scipy import ndimage

import paint
from paint import LONG, VANISH, EYE, linear, shown
from pictures import SIZE

LIGHT = (320, 225)                # the map of light
SHEET = 1024                      # the sheet's width
REACH = (0.16, 0.62)              # how far beside and above itself a flame may lick, by its height
SOFT = 0.35                       # how far a lamp is turned down to see what its light does


class Still(paint.Room):
    """The room without steam and sparks."""

    def sparks(self, picture, name, h):
        return picture


class Dimmed(Still):
    """The room with some of its flames and lamps turned down: `held` says for every point and group how much of the light is theirs."""

    held, glowing, lamps = {}, 0.0, ()

    def fallen(self, name, brush):
        return super().fallen(name, brush) * (1 - SOFT * self.held.get(name, 0.0))

    def bloom(self, picture, h):
        bright = copy.copy(self)
        bright.glow = self.glow * (1 - SOFT * self.glowing)
        bright.facts = {**self.facts, "halos": [[*halo[:4], halo[4] * (1 - SOFT * near(halo, self.lamps)), halo[5]] for halo in self.facts["halos"]]}
        return paint.Room.bloom(bright, picture, h)


def near(halo, lamps):
    """1 where a halo is one of these lamps' or flames'."""
    return float(any(math.dist(halo[:3], lamp[:3]) < 0.45 for lamp in lamps))


def small(room, k):
    """The room at a k-th of its size, for what is soft anyway."""
    out = copy.copy(room)
    for name in ("lit", "shade", "cover", "glow", "figure", "gloss", "place", "turn", "outdoors", "people", "x", "y", "ray", "far"):
        setattr(out, name, getattr(room, name)[k // 2::k, k // 2::k])
    out.lights = {name: light[k // 2::k, k // 2::k] for name, light in room.lights.items()}
    ink = room.ink()[k // 2::k, k // 2::k]
    out.ink = lambda: ink
    out.shape, out.size, out.forms = out.cover.shape, room.size / k, {}
    return out


def share(place, lamps, size, of):
    """How much of the light that `lamps` throw on every point comes from those of them in `of`, by distance."""
    total, theirs = 0.0, 0.0
    for lamp in lamps:
        at = lamp[3] / (((place - np.array(lamp[:3], np.float32)) ** 2).sum(-1) + size * size)
        total, theirs = total + at, theirs + (at if any(lamp is one for one in of) else 0.0)
    return theirs / np.maximum(total, 1e-9)


def map_of_light(room, hour):
    """(the map, what wavers in each of its three colours): the fire by itself, the lamps in turn from left to right, so that two beside
    each other don't waver alike."""
    f = room.facts
    k = max(1, room.shape[1] // (2 * LIGHT[0]))
    low = small(room, k)
    low.__class__ = Dimmed
    low.lamps, low.held, low.glowing = (), {}, 0.0
    fires = f["lights"].get("fire", {"at": []})["at"]
    lamps = sorted(f["lights"].get("lamp", {"at": []})["at"], key=lambda at: at[0] / at[1])
    kept = [[("fire", fires)]] if fires else []
    ways = 3 - len(kept)
    kept += [[("lamp", lamps[i::ways])] for i in range(ways) if lamps[i::ways]]
    whole = low.hour(hour)
    burning = [at for group in ("fire", "lamp", "iron", "brew", "flasks") for at in f["lights"].get(group, {"at": []})["at"]]
    out, sources = np.zeros((*low.shape, 3), np.float32), []
    for channel, ((group, theirs),) in enumerate(kept):
        lights = f["lights"][group]
        low.held = {group: share(low.place, lights["at"], lights["size"], theirs)}
        low.lamps = theirs
        low.glowing = share(low.place, [[*at[:3], 1.0] if at not in theirs else at for at in burning], 0.05, [at for at in burning if at in theirs])
        dim = low.hour(hour)
        out[..., channel] = np.clip((whole - dim).sum(-1) / np.maximum(whole.sum(-1), 0.02) / SOFT, 0, 1)
        sources.append(group)
    out = ndimage.gaussian_filter(out, (0.6 * low.shape[0] / LIGHT[1], 0.6 * low.shape[1] / LIGHT[0], 0))
    made = np.stack([np.asarray(Image.fromarray(out[..., i]).resize(LIGHT, Image.BOX)) for i in range(3)], -1)
    return made, sources


def fitted(a, size, soft=True):
    """An array at the picture's size in the game, as pictures.py makes the picture itself smaller."""
    if (a.shape[1], a.shape[0]) == size:
        return a.astype(np.float32)
    planes = [a] if a.ndim == 2 else [a[..., i] for i in range(a.shape[2])]
    made = [np.asarray(Image.fromarray(p.astype(np.float32)).resize(size, Image.LANCZOS if soft else Image.NEAREST)) for p in planes]
    return made[0] if a.ndim == 2 else np.stack(made, -1)


def filled(picture, hole):
    """The picture with its holes painted over from their edges, softly: what one would see there without the flame."""
    if not hole.any():
        return picture
    out, known, left = picture.copy(), (~hole).astype(np.float32), hole.copy()
    for s in (1.5, 3, 6, 12, 24, 48, 96):
        weight = ndimage.gaussian_filter(known, s)
        now = left & (weight > (0.05 if s < 96 else 0))
        if now.any():
            soft = np.stack([ndimage.gaussian_filter(np.where(hole, 0, picture[..., i]), s) for i in range(3)], -1)
            out[now] = soft[now] / np.maximum(weight[now], 1e-9)[:, None]
            left &= ~now
        if not left.any():
            break
    smooth = np.stack([ndimage.gaussian_filter(out[..., i], 1.5) for i in range(3)], -1)
    out[hole] = smooth[hole]
    return out


class Sheet:
    """The cut-outs side by side on one picture, a point apart."""

    def __init__(self, map_):
        self.pieces = [(map_, 0, 0)]
        self.x, self.y, self.row = map_.shape[1] + 2, 0, map_.shape[0] + 2

    def lay(self, piece):
        """Where its left upper corner lies now."""
        h, w = piece.shape[:2]
        if self.x + w > SHEET:
            self.x, self.y, self.row = 0, self.y + self.row, 0
        at = (self.x, self.y)
        self.pieces.append((piece, *at))
        self.x, self.row = self.x + w + 2, max(self.row, h + 2)
        return at

    def picture(self):
        wide = max(x + p.shape[1] for p, x, _ in self.pieces)
        high = max(y + p.shape[0] for p, _, y in self.pieces)
        out = np.zeros((high, wide, 4), np.uint8)
        for piece, x, y in self.pieces:
            full = np.clip(piece * 255 + 0.5, 0, 255).astype(np.uint8)
            full[full[..., 3] == 0] = 0
            out[y:y + piece.shape[0], x:x + piece.shape[1]] = full
        return Image.fromarray(out)


def boxes(mask, grow, shape):
    """The boxes round what lies together in a mask (pieces nearer to each other than `grow` do)."""
    labels, _ = ndimage.label(ndimage.binary_dilation(mask, iterations=grow) if grow else mask)
    for rows, cols in ndimage.find_objects(labels):
        yield max(cols.start, 0), max(rows.start, 0), min(cols.stop, shape[1]), min(rows.stop, shape[0])


class Cels:
    """One hour's layers in the order the game lays them down."""

    def __init__(self, room, hour):
        self.room, self.hour, self.facts = room, hour, room.facts
        self.size = SIZE if room.shape[1] >= SIZE[0] else (room.shape[1], room.shape[0])
        self.scale = self.size[0] / paint.WIDTH
        self.map, self.sources = map_of_light(room, hour)
        self.sheet = Sheet(np.concatenate([self.map, np.ones((*self.map.shape[:2], 1), np.float32)], -1))
        self.layers = []
        self.cut()

    def at(self, p):
        """Where a point of the room stands in the picture, in its pixels."""
        return ((VANISH[0] + LONG * p[0] / p[1]) * self.scale, (VANISH[1] - LONG * (p[2] - EYE) / p[1]) * self.scale)

    def piece(self, colour, alpha, box):
        """A cut-out on the sheet; its place in the picture and on the sheet."""
        x0, y0, x1, y1 = box
        at = self.sheet.lay(np.concatenate([colour[y0:y1, x0:x1], alpha[y0:y1, x0:x1, None]], -1))
        return {"place": [x0, y0, x1, y1], "sheet": list(at)}

    def fires(self):
        """(how much of each pixel burns, how near it stands), from the fine pass."""
        numbers = np.load(os.path.join(self.room.folder, "line-numbers.npy"))
        place = np.load(os.path.join(self.room.folder, "line-place.npy"))[..., 1].astype(np.float32)
        mask = np.zeros(numbers.shape[:2], np.float32)
        for thing, paint_ in self.facts.get("burning", ()):
            mask[(np.rint(numbers[..., 0]) == thing) & (np.rint(numbers[..., 2]) == paint_)] = 1
        place[place == 0] = 1e4
        return np.clip(fitted(mask, self.size), 0, 1), fitted(place, self.size, soft=False)

    def cut(self):
        room, size, k = self.room, self.size, self.scale / 1.5
        picture = fitted(room.hour(self.hour), size)
        calm = copy.copy(room)
        calm.__class__ = Still
        calm = fitted(calm.hour(self.hour), size)
        burns, far = self.fires()
        self.unseen(calm, burns, k)
        fire = burns > 0.02
        moved = np.abs(picture - calm).max(-1) > 1.6 / 255                          # where steam and sparks are painted
        moved = ndimage.binary_dilation(ndimage.binary_opening(moved) | (np.abs(picture - calm).max(-1) > 0.03), iterations=2)
        gone = ndimage.binary_dilation(fire, iterations=2)
        behind = filled(calm, gone)
        alpha = np.clip(ndimage.gaussian_filter(ndimage.binary_dilation(moved | gone, iterations=1).astype(np.float32), 0.8) * 1.25, 0, 1)
        for box in boxes(alpha > 0, round(5 * k), alpha.shape):
            self.layers.append(({"$type": "ui.picture-layer.still"}, self.piece(behind, alpha, box)))
        # Steam behind a flame comes before it, the rest over everything.
        self.steams(behind, burns, far, before=True)
        self.flames(calm, burns, fire, far, k)
        self.steams(behind, burns, far, before=False)
        self.sparks()

    def unseen(self, calm, burns, k):
        """Takes out of `burns` what isn't seen as a flame: a few points of one, and one in the colour of what is round it, as in a bright
        lantern's glass."""
        for x0, y0, x1, y1 in boxes(burns > 0.02, 1, burns.shape):
            m = round(4 * k)
            area = (slice(max(y0 - m, 0), y1 + m), slice(max(x0 - m, 0), x1 + m))
            own, colour = burns[area] > 0.98, calm[area]
            round_ = colour[~ndimage.binary_dilation(burns[area] > 0.02, iterations=2)]
            if (burns[area] > 0.02).sum() < 20 or own.sum() < 6:
                burns[y0:y1, x0:x1] = 0
                continue
            if not len(round_):
                continue
            bright = round_[round_.sum(-1) >= np.median(round_.sum(-1))]
            if np.abs(np.median(colour[own], 0) - np.median(bright, 0)).max() < 0.10:
                burns[y0:y1, x0:x1] = 0

    def flames(self, calm, burns, fire, far, k):
        """Each flame by itself: its colours as painted, whole where something stands before it, and that thing over it again."""
        shape = fire.shape
        away, at = ndimage.distance_transform_edt(burns < 0.98, return_distances=True, return_indices=True)
        whole = np.where((burns < 0.98)[..., None], calm[at[0], at[1]], calm)
        front = np.zeros(shape, bool)
        for box in sorted(boxes(fire, round(3 * k), shape), key=lambda b: b[3]):
            x0, y0, x1, y1 = box
            own = np.zeros(shape, bool)
            own[y0:y1, x0:x1] = fire[y0:y1, x0:x1]
            rows = np.nonzero(own.any(1))[0]
            if own.sum() < 12 or not len(rows):
                continue
            foot, high = float(rows[-1] + 1), float(rows[-1] + 1 - rows[0])
            side, up = int(REACH[0] * high + 3), int(REACH[1] * high + 3)
            wide = (max(x0 - side, 0), max(int(rows[0]) - up, 0), min(x1 + side, shape[1]), min(int(foot) + 3, shape[0]))
            cut = (slice(wide[1], wide[3]), slice(wide[0], wide[2]))
            # What stands before it: nearer than the flame it is beside; what is round a large fire's bed only if it clearly is, for the wall
            # the fire leans on is now a little before, now a little behind it.
            core = own[cut] & (ndimage.minimum_filter(burns[cut], 3) > 0.98)       # at its edge the depth is now its own, now the wall's
            near_ = ndimage.distance_transform_edt(~(core if core.any() else own[cut]), return_distances=False, return_indices=True)
            nearer = far[cut][near_[0], near_[1]] - far[cut]
            large = high > 60 * k
            bed = (np.arange(wide[1], wide[3])[:, None] > foot - 0.3 * high) if large else True
            reach = max(2, round(0.06 * high))
            between = ndimage.binary_closing(np.pad(own[cut], reach), iterations=reach)[reach:-reach, reach:-reach] & ~fire[cut]
            before, hidden = np.zeros(shape, bool), np.zeros(shape, bool)
            stands = (nearer > np.where(bed, 0.004, 0.03)) & ~fire[cut]
            if large:                                                               # the far side of a coal, its ink
                stands |= between & bed & ndimage.binary_dilation(stands & between, iterations=round(4 * k))
            before[cut] = stands
            # Between two parts of the flame it goes on behind that, and above one that is cut off it has a tip.
            hidden[cut] = stands & between
            hidden |= fire & ndimage.binary_dilation(hidden, iterations=2)
            tip = self.tips(whole, own, before, high)
            solid = np.maximum(np.where(hidden, 1.0, np.where(ndimage.binary_dilation(own, iterations=2), burns, 0.0)), tip).astype(np.float32)
            box = next(iter(boxes(solid > 0, max(shape), shape)))
            box = (max(box[0], x0 - side), max(box[1], y0 - 3), min(box[2], x1 + side), min(box[3], int(foot) + 3))
            tight = np.nonzero(solid[box[1]:box[3], box[0]:box[2]] > 0)
            box = (box[0] + int(tight[1].min()), box[1] + int(tight[0].min()), box[0] + int(tight[1].max()) + 1, box[1] + int(tight[0].max()) + 1)
            self.layers.append(({"$type": "ui.picture-layer.flame"}, {**self.piece(whole, solid, box), "foot": round(foot, 1), "high": round(high, 1),
                "strength": round(min(1.0, 0.35 + high / (130 * self.scale / 1.5)), 2)}))
            front |= before
        if front.any():
            alpha = np.clip(ndimage.gaussian_filter(front.astype(np.float32), 0.6), 0, 1) * (burns < 0.6)
            reach = np.zeros(shape, bool)
            for kind, layer in self.layers:
                if kind["$type"].endswith("flame"):
                    x0, y0, x1, y1 = layer["place"]
                    side, up = int(REACH[0] * layer["high"] + 3), int(REACH[1] * layer["high"] + 3)
                    reach[max(y0 - up, 0):y1 + 3, max(x0 - side, 0):x1 + side] = True
            alpha = np.where(reach, alpha, 0).astype(np.float32)
            for box in boxes(alpha > 0.02, round(8 * k), shape):
                self.layers.append(({"$type": "ui.picture-layer.still"}, self.piece(calm, alpha, box)))

    def tips(self, whole, own, before, high):
        """How much of each pixel a tip fills that a flame has behind what cuts it off above (a kettle's belly); its colours go into `whole`."""
        tip = np.zeros(own.shape, np.float32)
        tops = {int(x): int(np.argmax(own[:, x])) for x in np.nonzero(own.any(0))[0]}
        cut = [x for x, y in tops.items() if y > 5 and before[y - 5:y - 2, x].all()]
        runs = []
        for x in cut:
            if runs and x - runs[-1][-1] <= 2 and abs(tops[x] - tops[runs[-1][-1]]) <= 4:
                runs[-1].append(x)
            else:
                runs.append([x])
        for run in runs:
            wide = run[-1] - run[0] + 1
            if wide < 4:
                continue
            tall, middle = min(1.6 * wide, 0.4 * high), (run[0] + run[-1]) / 2
            foot = max(tops[x] for x in run)
            for x in run:                                                           # no seam where it was cut off
                tip[tops[x]:tops[x] + 4, x] = 1
            for y in range(max(int(foot - tall), 0), foot + 1):
                half = wide / 2 * max(1 - (foot - y) / tall, 0) ** 0.75
                for x in range(int(middle - half) - 1, int(middle + half) + 3):
                    if not (0 <= x < own.shape[1]) or own[y, x] or not before[max(y - 2, 0):y + 3, x].any():
                        continue
                    from_ = min(max(int(round(middle + (x - middle) / max(half, 0.5) * wide / 2)), run[0]), run[-1])
                    whole[y, x] = whole[min(tops.get(from_, foot) + 2, own.shape[0] - 1), from_]
                    tip[y, x] = max(tip[y, x], min(max(half + 0.5 - abs(x - middle), 0), 1))
        return tip

    def steams(self, behind, burns, far, before):
        """The steam a flame stands before, or the other, as paint.py has it from the facts; and over it what stands nearer than it."""
        name, k = self.hour, self.scale
        hexed = lambda c: "#" + "".join(f"{int(v * 255 + 0.5):02x}" for v in shown(np.asarray(c, np.float32)))                            # noqa: E731
        ys, xs = np.mgrid[0:burns.shape[0], 0:burns.shape[1]].astype(np.float32) + 0.5
        for steam in self.facts.get("steam", ()):
            x, y = self.at(steam["at"])
            up = np.maximum((y - 4 * k - ys) / (steam["high"] * k), 0)
            wide = steam["wide"] * k * (0.9 * 1.2 * (0.4 + up) + 1.7 * (1 + 1.3 * up))
            nearer = (up < 1) & (ys < y + 2 * steam["wide"] * k) & (np.abs(xs - x) < wide) & (far <= steam["at"][1] - 0.32)
            if bool((nearer & (burns > 0.5)).any()) != before:
                continue
            light = 0.95 if name == "day" else 0.62 if name == "dusk" else 0.36
            tint = linear(steam.get("tint", "#fff4e4")) if name != "night" else linear(steam.get("night", steam.get("tint", "#fff4e4")))
            tint = tint * light * (steam.get("glow", 1.0) if name == "night" else 1.0)
            self.layers.append(({"$type": "ui.picture-layer.steam"}, {"at": [round(x, 1), round(y - 4 * k, 1)], "wide": round(steam["wide"] * k, 1),
                "high": round(steam["high"] * k, 1), "colour": hexed(tint), "much": min(1.0, steam.get("much", 0.42))}))
            alpha = np.clip(ndimage.gaussian_filter(nearer.astype(np.float32), 0.6), 0, 1)
            for box in boxes(alpha > 0.02, round(8 * k), alpha.shape):
                self.layers.append(({"$type": "ui.picture-layer.still"}, self.piece(behind, alpha, box)))

    def sparks(self):
        """Up from the coals or out of a brew, and off the iron."""
        k = self.scale
        for x, y, z, wide, high, count, colour in self.facts.get("motes", ()):
            px, py = self.at((x, y, z))
            self.layers.append(({"$type": "ui.picture-layer.rising"}, {"at": [round(px, 1), round(py - 4 * k, 1)], "wide": round(wide * k, 1),
                "high": round(high * k, 1), "count": max(1, round(count * 0.55)), "colour": colour or "#ff8a2c"}))
        if "work" in self.facts:
            px, py = self.at(self.facts["work"])
            self.layers.append(({"$type": "ui.picture-layer.struck"}, {"at": [round(px, 1), round(py, 1)], "reach": round(74 * k, 1)}))

    def write(self, stem):
        self.sheet.picture().save(stem + ".png", optimize=True)
        kinds = {"ui.picture-moves": 1, "ui.picture-layer": 1} | {kind["$type"]: 1 for kind, _ in self.layers} | {"ui.picture-light": 1}
        steady = {"fire": 0.24, "lamp": 0.22}
        record = {"$types": kinds, "size": list(self.size), "layers": [kind | layer for kind, layer in self.layers],
            "lights": [{"strength": steady[group], "quick": 1.0 if group == "fire" else 0.6} for group in self.sources],
            "map": list(LIGHT)}
        with open(stem + ".json", "w") as file:
            json.dump(record, file, indent=2)
            file.write("\n")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("passes")
    parser.add_argument("out")
    parser.add_argument("--hours", default="day,dusk,night")
    parser.add_argument("--name", default="smithy")
    given = parser.parse_args()
    os.makedirs(given.out, exist_ok=True)
    room = paint.Room(given.passes)
    if "burning" not in room.facts:
        print(f"{given.passes} was measured before make.py wrote down what burns: no flame is cut out; measure the room again", file=sys.stderr)
    for hour in given.hours.split(","):
        begun = time.time()
        stem = os.path.join(given.out, f"{given.name}-{hour}-moves")
        cels = Cels(room, hour)
        cels.write(stem)
        print(f"wrote {stem}.png and .json, {len(cels.layers)} layers, in {time.time() - begun:.0f} s")


if __name__ == "__main__":
    main()
