# Lays the glow's halo into the 3D references (Docs/Renderer-3D.md, "Glow"), as the lizardman's
# compose.py made it: the glowing parts (render_scenes.py's <scene>-glow.png) blurred wide
# (premultiplied, Pillow's GaussianBlur) with the alpha boosted 2.2 times, blurred tight over that,
# all behind the models they belong to (<scene>-mask.png, their coverage) and over everything else.
# Then the new-style glow (<scene>-screen.png, render_new_style_glow: Docs/Renderer-3D.md, "New-style glow"; GM3-P60)
# by GM3 step 9's compose.py: laid over black, blurred wide (the style's newStyleGlow) and tight (0.3 of it), the two
# added at 1.1 and 0.5 times its gain 0.8, and screened over the view. Then the particles (<scene>-particles.png, alone
# over a transparent film) over all of it, blended in linear light as the engine lays its particle layer
# (Docs/Renderer-3D.md, "Particles"). A scene render_scenes.py drew a group at a time (--by-group: its passes in
# <glow folder>/passes/<scene>/) is first laid together from its passes (merge_passes).
#   python3 compose_glow.py <scenes.json> <golden folder> <glow folder>
import json
import os
import shutil
import sys

from PIL import Image, ImageChops, ImageFilter


def decode(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def encode(c):
    return c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


LINEAR = [decode(i / 255) for i in range(256)]


def flat(image):
    return image.get_flattened_data() if hasattr(image, "get_flattened_data") else image.getdata()


def over_in_linear(view, layer):
    """The layer (straight colour, sRGB) over the view, mixed in linear light and encoded again."""
    pixels = []
    for (vr, vg, vb, va), (lr, lg, lb, la) in zip(flat(view), flat(layer)):
        a = la / 255
        pixels.append(tuple(round(255 * encode(min(1.0, LINEAR[l] * a + LINEAR[v] * (1 - a)))) for v, l in ((vr, lr), (vg, lg), (vb, lb))) + (va,))
    result = Image.new("RGBA", view.size)
    result.putdata(pixels)
    return result


def screened(view, screen, radius):
    """GM3 step 9's compose.py (with_glow, on_backdrop): its glow pass over black, blurred, added and screened over the
    view (the view's alpha kept)."""
    black = Image.new("RGBA", screen.size, (0, 0, 0, 255))
    black.alpha_composite(screen)
    g = black.convert("RGB")
    if not g.getbbox():
        return view
    gain = 0.8
    wide = g.filter(ImageFilter.GaussianBlur(radius))
    tight = g.filter(ImageFilter.GaussianBlur(radius * 0.3))
    halo = ImageChops.add(wide.point(lambda v: min(255, int(v * 1.1 * gain))), tight.point(lambda v: min(255, int(v * 0.5 * gain))))
    out = ImageChops.screen(view.convert("RGB"), halo).convert("RGBA")
    out.putalpha(view.getchannel("A"))
    return out


def changed(image, base):
    """Where image differs from base in any channel: 255 there, 0 elsewhere."""
    channels = ImageChops.difference(image, base).split()
    most = channels[0]
    for channel in channels[1:]:
        most = ImageChops.lighter(most, channel)
    return most.point(lambda v: 255 if v else 0)


def merge_passes(spec, golden, folder):
    """The scene's files laid together from the passes render_scenes.py drew it in a group at a time (render_by_group):
    the view over the first pass's (the background alone), the lines and the glow's files over nothing; each pixel from
    the pass that drew something there (that differs from the background, or from nothing). Two passes drawing one
    pixel differently is an error (their groups overlap: the scene isn't the passes laid together). The passes are
    removed after."""
    root = os.path.join(folder, "passes", spec["name"])
    if not os.path.isdir(root):
        return
    passes = [os.path.join(root, p) for p in sorted(os.listdir(root))]
    name = spec["name"]
    background = Image.open(os.path.join(passes[0], f"r3d-{name}.png"))
    background.load()
    for file, into, base in [(f"r3d-{name}.png", golden, background), (f"r3d-{name}-ink.png", golden, None),
                             (f"{name}-glow.png", folder, None), (f"{name}-mask.png", folder, None),
                             (f"{name}-screen.png", folder, None), (f"{name}-particles.png", folder, None)]:
        images = [Image.open(os.path.join(p, file)) for p in passes[1:] if os.path.exists(os.path.join(p, file))]
        if not images:
            continue
        mode, size = images[0].mode, images[0].size
        if base is None:
            base = Image.new(mode, size, 0)
        out, claimed, conflicts = base.copy(), Image.new("L", size, 0), 0
        for image in images:
            if image.mode != mode or image.size != size or base.mode != mode or base.size != size:
                raise SystemExit(f"{name}: {file}: the passes' images aren't alike ({image.mode} {image.size}, {mode} {size})")
            mine = changed(image, base)
            overlap = ImageChops.multiply(mine, claimed)
            if overlap.getbbox():
                conflicts += ImageChops.multiply(changed(image, out), overlap).histogram()[255]
            out.paste(image, mask=mine)
            claimed = ImageChops.lighter(claimed, mine)
        if conflicts:
            raise SystemExit(f"{name}: {file}: {conflicts} pixels drawn differently by two passes")
        out.save(os.path.join(into, file))
        print("wrote", os.path.join(into, file), f"(from {len(images)} passes)")
    shutil.rmtree(root)


def main():
    scenes_path, golden, folder = sys.argv[1:4]
    with open(scenes_path) as f:
        scenes = json.load(f)["scenes"]
    for spec in scenes:
        merge_passes(spec, golden, folder)
        glow_path = os.path.join(folder, f"{spec['name']}-glow.png")
        particles_path = os.path.join(folder, f"{spec['name']}-particles.png")
        screen_path = os.path.join(folder, f"{spec['name']}-screen.png")
        if not os.path.exists(glow_path) and not os.path.exists(particles_path) and not os.path.exists(screen_path):
            continue
        path = os.path.join(golden, f"r3d-{spec['name']}.png")
        view = Image.open(path).convert("RGBA")
        if os.path.exists(glow_path):
            style, scale = spec["style"], spec.get("scale", 1)
            glow = Image.open(glow_path).convert("RGBA")
            mask = Image.open(os.path.join(folder, f"{spec['name']}-mask.png")).convert("RGBA").getchannel("A")
            halo = glow.convert("RGBa").filter(ImageFilter.GaussianBlur(style["glowWide"] * scale)).convert("RGBA")
            halo.putalpha(halo.getchannel("A").point(lambda a: min(255, int(a * style["glowBoost"]))))
            halo.alpha_composite(glow.convert("RGBa").filter(ImageFilter.GaussianBlur(style["glowCore"] * scale)).convert("RGBA"))
            # Behind its models: where they cover a pixel, the halo doesn't show.
            halo.putalpha(ImageChops.multiply(halo.getchannel("A"), ImageChops.invert(mask)))
            view.alpha_composite(halo)
            # Used up: a later run that doesn't render this scene must not lay its halo in again.
            os.remove(glow_path)
            os.remove(os.path.join(folder, f"{spec['name']}-mask.png"))
        if os.path.exists(screen_path):
            view = screened(view, Image.open(screen_path).convert("RGBA"), spec["style"]["newStyleGlow"] * spec.get("scale", 1))
            os.remove(screen_path)
        if os.path.exists(particles_path):
            view = over_in_linear(view, Image.open(particles_path).convert("RGBA"))
            os.remove(particles_path)
        view.convert("RGB").save(path)
        print("wrote", path)


main()
