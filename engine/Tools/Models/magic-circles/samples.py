#!/usr/bin/env python3
"""Makes the samples of the Augmentation menu's circles (GM7 step D4; README.md beside this) into a folder outside the repo.

    samples.py --check            the drawings hold only what the interface's painter reads; makes nothing
    samples.py --svg <folder>     every drawing as a file of its own
    samples.py --out <folder>     the sheets, mock-ups and films (Chromium, through Tools/Scripts/chromium.sh; Pillow)
                [--only <part of a name>] [--scale 1.65]
"""
import argparse, json, os, re, subprocess, sys, tempfile

import elements, pages, parts

SCRIPTS = os.path.join(pages.ENGINE, "Tools", "Scripts")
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


def check():
    count, bad = 0, 0
    for name, svg in drawings():
        count += 1
        for fault in sorted(set(faults(svg))):
            bad += 1
            print(f"{name}: {fault}")
    print(f"{count} drawings, {bad} faults")
    return bad == 0


def shoot(out, only, scale):
    from PIL import Image
    os.makedirs(out, exist_ok=True)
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
                job(name, make(), out=os.path.join(out, name + suffix))
        films = {name: film for name, film in pages.FILMS.items() if only in name}
        for name, (make, seconds) in films.items():
            job(name, make(), out=os.path.join(work, name), times=[i / FRAMES for i in range(round(seconds * FRAMES))])
        with open(os.path.join(work, "jobs.json"), "w", encoding="utf-8") as file:
            json.dump(jobs, file)
        subprocess.run([os.path.join(SCRIPTS, "chromium.sh"), os.path.join(pages.HERE, "camera"), "--jobs=" + os.path.join(work, "jobs.json"), f"--scale={scale:g}"], check=True)
        for name in films:
            frames = [Image.open(os.path.join(work, file)).convert("RGB") for file in sorted(os.listdir(work)) if re.fullmatch(re.escape(name) + r"-\d+\.png", file)]
            frames[0].save(os.path.join(out, name + suffix + ".avif"), save_all=True, append_images=frames[1:], duration=1000 // FRAMES, loop=0, quality=72, speed=6)
            print(name, len(frames), "frames")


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
        shoot(os.path.abspath(asked.out), asked.only, asked.scale)


main()
