#!/usr/bin/env python3
"""Makes the samples of the Augmentation menu's circles (GM7 step D4; README.md beside this) into a folder outside the repo.

    samples.py --check            the drawings hold only what the interface's painter reads, a spot's lines and beads can be seen, and the
                                  mock-ups' spells are the approved ones; makes nothing
    samples.py --svg <folder>     every drawing as a file of its own
    samples.py --out <folder>     the sheets, mock-ups and films (Chromium, through Tools/Scripts/chromium.sh; Pillow)
                [--only <part of a name>] [--scale 1.65]
"""
import argparse, contextlib, glob, json, os, re, subprocess, sys, tempfile

import draw, elements, pages, parts

SCRIPTS = os.path.join(pages.ENGINE, "Tools", "Scripts")
DRAFTS = os.path.join(pages.ENGINE, "Docs", "Port-Tasks", "12_Spell_Rework")
FRAMES = 20          # a second

# What Engine/UI/Paint/UiPainter.Svg.cs draws, of what is used here.
TAGS = {"svg", "g", "defs", "radialGradient", "stop", "path", "circle"}
ATTRIBUTES = {"xmlns", "viewBox", "aria-hidden", "class", "d", "r", "fill", "stroke", "stroke-width", "stroke-linecap", "stroke-linejoin", "stroke-dasharray", "fill-rule", "opacity", "transform",
              "id", "gradientUnits", "cx", "cy", "offset", "stop-color", "stop-opacity"}


def drawings():
    """Every drawing by name."""
    for manner in ("ink", "light"):
        for element in elements.TONES:
            for name, _, _, layer in elements.circle(element, manner):
                yield f"{manner}/{element}-{name}", layer.svg()
            for kind in parts.KINDS:
                yield f"{manner}/{element}-sign-{kind}", parts.medallion(element, kind, manner).svg()
            yield f"{manner}/{element}-ties", parts.ties(element, [(72 * i, i) for i in range(5)] + [(36, 5)], manner).svg()
    with elements.stage_tones():
        for element in elements.STAGE_TONES:
            for name, _, _, layer in elements.circle(element):
                yield f"stage-tones/{element}-{name}", layer.svg()
    yield "empty", parts.empty_circle().svg()
    yield "slot", parts.slot().svg()
    for element in elements.TONES:
        yield f"seals/{element}", parts.seal(element).svg((-19, -19, 38, 38))
    for title, _, (name, ranks, most, state, chosen) in pages.STATES:
        yield f"spots/fire-{ranks}-of-{most}-{state}{'-chosen' if chosen else ''}", parts.spot("fire", name, ranks, most, state, chosen).svg(pages.SPOT_BOX)
    for name in parts.ATTRIBUTES:
        yield f"spots/water-{name}", parts.spot("water", name, 1, 3 if name == "duration" else 5, "rest").svg(pages.SPOT_BOX)


def faults(svg):
    """What the interface wouldn't draw, or would draw outside of the drawing's box."""
    found = [f"<{tag}>" for tag in set(re.findall(r"<([A-Za-z]+)", svg)) - TAGS]
    found += [f"{name}=" for name in set(re.findall(r"\s([A-Za-z:-]+)=", svg)) - ATTRIBUTES]
    left, top, wide, high = (float(v) for v in re.search(r'viewBox="([^"]*)"', svg).group(1).split(" "))
    ids = set(re.findall(r'id="([^"]*)"', svg))
    found += [f"url(#{name})" for name in re.findall(r"url\(#([^)]*)\)", svg) if name not in ids]
    if "nan" in svg or "inf" in svg:
        found.append("a place that is no number")
    for d in re.findall(r' d="([^"]*)"', re.sub(r"<g .*?</g>", "", svg)):
        places = re.findall(r"[MLC]([^MLCAHVZ]*)", d)
        for numbers in places:
            values = [float(v) for v in numbers.split()][-2:]
            if not (left - .5 <= values[0] <= left + wide + .5 and top - .5 <= values[1] <= top + high + .5):
                found.append(f"{values[0]:.0f} {values[1]:.0f} lies outside")
                break
    return found


def unseen():
    """What on a spot, or on its line to the middle, can't be told from what is round it."""
    for tones in (contextlib.nullcontext, elements.stage_tones):
        with tones():
            for element, t in elements.TONES.items():
                for state, least in (("open", parts.CLEAR), ("shut", parts.DULL)):
                    empty_rim, full_rim, missing, written = parts.lines(t, state == "shut")
                    none, some = (parts.spot(element, "power", ranks, 5, state).svg(pages.SPOT_BOX) for ranks in (0, 3))
                    for what, tone, ground, drawn in (("the rim without a rank", empty_rim, "ground", none), ("the rim", full_rim, "ground", some), ("a missing rank's gem", missing, "ink", some), ("the sign", written, "ground", none)):
                        far = draw.contrast(tone, t[ground])
                        if far < least or tone not in drawn:
                            yield f"{element}, {state}: {what} stands {far:.1f} to 1 from its ground, not {least}" if far < least else f"{element}, {state}: {what} isn't drawn in its tone"
    # The beads as they are drawn on the line to the top: as many as there are ranks, apart, and clear of the medallion and of the mark round a chosen spot.
    for ranks in range(1, 6):
        tie = parts.ties("fire", [(0, ranks)]).svg()
        drawn = re.search(rf'<path d="([^"]*)" fill="{elements.TONES["fire"]["white"]}"', tie).group(1)
        middles = sorted(-float(y) for y in re.findall(r"M[-\d.]+ ([-\d.]+)A", drawn))
        edge = parts.BEAD + parts.BEAD_INK
        if len(middles) != ranks:
            yield f"{len(middles)} beads for {ranks} ranks"
        elif middles[0] - edge < parts.MEDAL + 5.5 or middles[-1] + edge > parts.RING - parts.MARK_EDGE:
            yield f"{ranks} ranks: the beads reach from {middles[0] - edge:.1f} to {middles[-1] + edge:.1f}, under the medallion or a chosen spot's mark"
        elif any(b - a < parts.BEAD * 2 + 1.5 for a, b in zip(middles, middles[1:])):
            yield f"{ranks} ranks: the beads run together"


def approved():
    """The drafts' spells: {name: (element, tier, kind, its attributes)}."""
    kinds, found = {"offensive": "damage", "defensive": "support", "summon": "summon"}, {}
    for file in glob.glob(os.path.join(DRAFTS, "Batch-*.md")) + glob.glob(os.path.join(DRAFTS, "New-*.md")):
        element = os.path.basename(file)[:-3].split("-")[-1].lower()
        for name, tier, kind, text in re.findall(r"^### (.+?): Tier (\d+), (\w+)(.*?)(?=^#|\Z)", pages.sheet(file), re.M | re.S):
            augments = re.search(r"\*\*Augments:\*\* ([^.\n]*)", text)
            found[name] = (element, int(tier), kinds.get(kind, kind), augments.group(1).split(", ") if augments else [])
    return found


def untrue():
    """Where the mock-ups say something else of a spell than its approved draft."""
    spells = approved()
    shown = [(name, element, tier, kind.lower(), None) for name, element, tier, kind, *_ in pages.KNOWN + pages.THEIRS]
    shown += [(name, element, None, kind, spots) for name, element, kind, spots in pages.COUNTS] + [("Fire Bolt", "fire", 1, "damage", pages.MENU)]
    for name, element, tier, kind, spots in shown:
        if name not in spells:
            yield f"{name}: no draft has it"
            continue
        said = (element, tier or spells[name][1], kind, [parts.ATTRIBUTES[s[0]] for s in spots] if spots else spells[name][3])
        if said != spells[name]:
            yield f"{name}: shown as {said}, approved as {spells[name]}"
        if spots and any(most != (3 if what == "duration" else 5) or ranks > most for what, ranks, most, *_ in spots) or spots and sum(s[1] for s in spots) > 10:
            yield f"{name}: more ranks than there are"
    if sum(s[1] for s in pages.MENU) != pages.KNOWN[0][4]:
        yield "Fire Bolt has other ranks in the list than on its circle"


def check():
    count, bad = 0, []
    for name, svg in drawings():
        count += 1
        bad += [f"{name}: {fault}" for fault in sorted(set(faults(svg)))]
    bad += [*unseen(), *untrue()]
    print("\n".join([*bad, f"{count} drawings, {len(bad)} faults"]))
    return not bad


def round_film(frames, over):
    """A film that can start over without a jump: its last `over` frames fade into those just before the first one shown. As many frames
    fewer."""
    from PIL import Image
    length = len(frames) - over
    return [Image.blend(frames[over + i], frames[over + i - length], max(0, i - (length - over) + 1) / (over + 1)) if i >= length - over else frames[over + i] for i in range(length)]


def steps(frames):
    """How much a film's neighbouring frames differ at the most, and its last frame from its first (the mean of all pixels, of 255)."""
    from PIL import ImageChops, ImageStat
    differ = [sum(ImageStat.Stat(ImageChops.difference(one, other)).mean) / 3 for one, other in zip(frames, frames[1:] + frames[:1])]
    return max(differ[:-1]), differ[-1]


def shoot(out, only, scale):
    from PIL import Image
    os.makedirs(out, exist_ok=True)
    whole = True
    with tempfile.TemporaryDirectory() as work:
        jobs = []

        def job(name, made, **more):
            html, width, height = made
            file = os.path.join(work, name + ".html")
            with open(file, "w", encoding="utf-8") as page:
                page.write(html)
            jobs.append(dict(page=file, width=width, height=height, **more))
        suffix = "" if scale == 1 else f"@{scale:g}"
        for name, make in pages.STILLS.items():
            if only in name:
                job(name, make(), out=os.path.join(out, name + suffix), circle=pages.MEASURED.get(name))
        films = {name: film for name, film in pages.FILMS.items() if only in name}
        for name, (make, seconds, over) in films.items():
            job(name, make(), out=os.path.join(work, name), times=[i / FRAMES for i in range(round((seconds + over) * FRAMES))])
        with open(os.path.join(work, "jobs.json"), "w", encoding="utf-8") as file:
            json.dump(jobs, file)
        subprocess.run([os.path.join(SCRIPTS, "chromium.sh"), os.path.join(pages.HERE, "camera"), "--jobs=" + os.path.join(work, "jobs.json"), f"--scale={scale:g}"], check=True)
        for name, (_, _, over) in films.items():
            frames = [Image.open(os.path.join(work, file)).convert("RGB") for file in sorted(os.listdir(work)) if re.fullmatch(re.escape(name) + r"-\d+\.png", file)]
            film = round_film(frames, round(over * FRAMES))
            film[0].save(os.path.join(out, name + suffix + ".avif"), save_all=True, append_images=film[1:], duration=1000 // FRAMES, loop=0, quality=85, speed=6)
            most, jump = steps(film)
            print(f"{name}: {len(film)} frames; two neighbours differ by {most:.2f} at the most, the last and the first by {jump:.2f}{': IT JUMPS' if jump > most else ''}")
            whole &= jump <= most
    return whole


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--svg")
    parser.add_argument("--out")
    parser.add_argument("--only", default="")
    parser.add_argument("--scale", type=float, default=1)
    asked = parser.parse_args()
    if not check():
        sys.exit(1)
    if asked.svg:
        for name, svg in drawings():
            file = os.path.join(asked.svg, name + ".svg")
            os.makedirs(os.path.dirname(file), exist_ok=True)
            with open(file, "w", encoding="utf-8") as target:
                target.write(svg)
    if asked.out:
        sys.exit(0 if shoot(os.path.abspath(asked.out), asked.only, asked.scale) else 1)


main()
