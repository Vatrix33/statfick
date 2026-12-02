# The anime elf's face as a picture, laid on the head from the front: x from -0.14 to 0.14 m, z from 1.36 to 1.64 m.
# Run with the system's Python (PIL): python3 face_tex.py <out.png>
import math
import sys
from PIL import Image, ImageDraw, ImageFilter

S = 4096                      # drawn at twice the size it is saved at
X0, Z0, EXT = -0.14, 1.36, 0.28
SKIN = (255, 233, 220)
EYE_X, EYE_Z = 0.0368, 1.4760


def px(x, z):
    return ((x - X0) / EXT * S, (1 - (z - Z0) / EXT) * S)


def mm(v):
    return v / EXT * S


def bezier(p0, p1, p2, p3, n=80):
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, c, d = (1 - t) ** 3, 3 * (1 - t) ** 2 * t, 3 * (1 - t) * t * t, t ** 3
        out.append((a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1]))
    return out


def stroke(draw, pts, widths, fill):
    """A line through pts (metres) whose half width (metres) varies along it, as one polygon."""
    left, right = [], []
    for i, (x, z) in enumerate(pts):
        a = pts[max(i - 1, 0)]
        b = pts[min(i + 1, len(pts) - 1)]
        dx, dz = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dz) or 1
        nx, nz = -dz / length, dx / length
        w = widths[i] if isinstance(widths, (list, tuple)) else widths
        left.append(px(x + nx * w, z + nz * w))
        right.append(px(x - nx * w, z - nz * w))
    draw.polygon(left + right[::-1], fill=fill)


def ellipse(draw, cx, cz, rx, rz, fill):
    (x0, y0), (x1, y1) = px(cx - rx, cz + rz), px(cx + rx, cz - rz)
    draw.ellipse([x0, y0, x1, y1], fill=fill)


def gradient(colours, height):
    """A column of colours: (position 0..1 from the top, rgb)."""
    column = Image.new("RGB", (1, height))
    for y in range(height):
        t = y / max(height - 1, 1)
        for (t0, c0), (t1, c1) in zip(colours, colours[1:]):
            if t0 <= t <= t1:
                u = (t - t0) / (t1 - t0) if t1 > t0 else 0
                column.putpixel((0, y), tuple(round(c0[k] + (c1[k] - c0[k]) * u) for k in range(3)))
                break
    return column


def eye(face, side):
    """One eye; side +1 is her left (the viewer's right). Local x runs toward the outer corner."""
    def w(p):
        return (side * (EYE_X + p[0]), EYE_Z + p[1])

    inner, outer = (-0.0178, -0.0040), (0.0198, 0.0042)
    upper = bezier(inner, (-0.0125, 0.0165), (0.0085, 0.0215), outer)
    lower = bezier(inner, (-0.0100, -0.0162), (0.0105, -0.0178), outer)
    opening = [px(*w(p)) for p in upper] + [px(*w(p)) for p in lower[::-1]]

    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).polygon(opening, fill=255)
    layer = Image.new("RGB", (S, S), (255, 255, 255))
    draw = ImageDraw.Draw(layer)

    # The white, shaded under the lid.
    shade = [px(*w(p)) for p in upper] + [px(*w((p[0], p[1] - 0.0052))) for p in upper[::-1]]
    draw.polygon(shade, fill=(206, 212, 234))

    # The iris: a tall oval, dark at the top, bright at the bottom.
    cx, cz = side * (EYE_X + 0.0006), EYE_Z + 0.0014
    rx, rz = 0.0124, 0.0142
    (x0, y0), (x1, y1) = px(cx - rx, cz + rz), px(cx + rx, cz - rz)
    box = [round(x0), round(y0), round(x1), round(y1)]
    width, height = box[2] - box[0], box[3] - box[1]
    iris = gradient([(0.0, (9, 58, 56)), (0.30, (14, 104, 84)), (0.58, (30, 160, 112)), (0.82, (96, 222, 150)),
                     (1.0, (176, 244, 178))], height).resize((width, height))
    iris_mask = Image.new("L", (width, height), 0)
    ImageDraw.Draw(iris_mask).ellipse([0, 0, width - 1, height - 1], fill=255)
    layer.paste(iris, (box[0], box[1]), iris_mask)
    # Its dark rim.
    rim = Image.new("L", (S, S), 0)
    rim_draw = ImageDraw.Draw(rim)
    rim_draw.ellipse(box, fill=255)
    inset = round(mm(0.0013))
    rim_draw.ellipse([box[0] + inset, box[1] + inset, box[2] - inset, box[3] - inset], fill=0)
    layer.paste((7, 44, 48), (0, 0), rim)
    # The lid's shadow across its top.
    lid = Image.new("L", (S, S), 0)
    lid_shade = [px(*w(p)) for p in upper] + [px(*w((p[0], p[1] - 0.0082))) for p in upper[::-1]]
    ImageDraw.Draw(lid).polygon(lid_shade, fill=150)
    iris_area = Image.new("L", (S, S), 0)
    ImageDraw.Draw(iris_area).ellipse(box, fill=255)
    lid = Image.composite(lid, Image.new("L", (S, S), 0), iris_area)
    layer.paste((6, 34, 40), (0, 0), lid)
    # The pupil, and a ring of rays around it.
    ellipse(draw, cx, cz + 0.0006, 0.0044, 0.0060, (6, 26, 32))
    # The glow at the bottom.
    glow = Image.new("L", (S, S), 0)
    (gx0, gy0), (gx1, gy1) = px(cx - 0.0078, cz - 0.0058), px(cx + 0.0078, cz - 0.0128)
    ImageDraw.Draw(glow).ellipse([gx0, gy0, gx1, gy1], fill=170)
    glow = glow.filter(ImageFilter.GaussianBlur(mm(0.0012)))
    glow = Image.composite(glow, Image.new("L", (S, S), 0), iris_area)
    layer.paste((214, 255, 200), (0, 0), glow)
    # The lights in it: the big one toward the light (the viewer's left on both eyes), a small one across.
    ellipse(draw, cx - 0.0046, cz + 0.0066, 0.0036, 0.0046, (255, 255, 255))
    ellipse(draw, cx + 0.0050, cz - 0.0064, 0.0017, 0.0020, (255, 255, 255))
    ellipse(draw, cx + 0.0028, cz - 0.0092, 0.0009, 0.0010, (240, 255, 236))

    face.paste(layer, (0, 0), mask)
    draw = ImageDraw.Draw(face)

    # The upper lash: thin at the nose, heavy toward the outer corner, ending in a wing.
    lash_colour = (44, 26, 32)
    n = len(upper)
    top = []
    for i, p in enumerate(upper):
        u = i / (n - 1)
        thick = 0.0009 + 0.0023 * math.sin(math.pi * min(u * 0.62 + 0.08, 1.0)) ** 1.4 + 0.0006 * u
        a, b = upper[max(i - 1, 0)], upper[min(i + 1, n - 1)]
        dx, dz = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dz)
        top.append((p[0] - dz / length * thick, p[1] + dx / length * thick))
    wing = (outer[0] + 0.0050, outer[1] + 0.0056)
    under = [(p[0], p[1] - 0.0004) for p in upper]
    keep = round(0.90 * (n - 1))
    shape = [px(*w(p)) for p in under] + [px(*w(wing))] + [px(*w(p)) for p in top[:keep + 1][::-1]]
    draw.polygon(shape, fill=lash_colour)
    i = round(0.70 * (n - 1))
    tip = (top[i][0] + 0.0030, top[i][1] + 0.0034)
    draw.polygon([px(*w(top[i - 4])), px(*w(tip)), px(*w(top[i + 4]))], fill=lash_colour)
    # The lid's fold above it.
    fold = [(p[0], p[1] + 0.0046) for p in bezier(inner, (-0.0125, 0.0165), (0.0085, 0.0215), outer)][22:72]
    stroke(draw, [w(p) for p in fold], [0.00016 + 0.00032 * math.sin(math.pi * i / (len(fold) - 1)) for i in range(len(fold))],
           (214, 138, 128))
    # The lower lash, the outer part only.
    low = lower[38:78]
    stroke(draw, [w(p) for p in low], [0.00022 + 0.00050 * (i / (len(low) - 1)) for i in range(len(low))], (104, 62, 62))
    # The brow.
    brow = bezier((-0.0150, 0.0300), (-0.0040, 0.0368), (0.0100, 0.0372), (0.0220, 0.0318))
    stroke(draw, [w(p) for p in brow], [0.00028 + 0.00072 * math.sin(math.pi * (0.12 + 0.88 * i / (len(brow) - 1))) ** 0.8
                                         for i in range(len(brow))], (176, 132, 84))


def main(out):
    face = Image.new("RGB", (S, S), SKIN)

    # The cheeks' blush, soft.
    blush = Image.new("L", (S, S), 0)
    blush_draw = ImageDraw.Draw(blush)
    for side in (-1, 1):
        (x0, y0), (x1, y1) = px(side * 0.0385 - 0.0150, 1.4520), px(side * 0.0385 + 0.0150, 1.4365)
        blush_draw.ellipse([x0, y0, x1, y1], fill=92)
    blush = blush.filter(ImageFilter.GaussianBlur(mm(0.0042)))
    face.paste((255, 150, 150), (0, 0), blush)

    for side in (-1, 1):
        eye(face, side)
    draw = ImageDraw.Draw(face)

    # The nose (its tip at z 1.439): a wedge of shadow under the tip, leaning away from the light, and the line of
    # its side on the shadow's side.
    wedge = Image.new("L", (S, S), 0)
    ImageDraw.Draw(wedge).polygon([px(-0.0024, 1.4380), px(-0.0002, 1.4403), px(0.0029, 1.4400), px(0.0046, 1.4384),
                                   px(0.0025, 1.4362), px(-0.0005, 1.4360)], fill=255)
    wedge = wedge.filter(ImageFilter.GaussianBlur(mm(0.00035)))
    face.paste((240, 170, 158), (0, 0), wedge)
    draw = ImageDraw.Draw(face)
    side_line = bezier((0.0036, 1.4530), (0.0046, 1.4490), (0.0056, 1.4440), (0.0050, 1.4396), 40)
    stroke(draw, side_line, [0.00012 + 0.00034 * math.sin(math.pi * (0.15 + 0.85 * i / (len(side_line) - 1))) for i in range(len(side_line))],
           (214, 140, 128))
    # The mouth: a small smile, a touch of colour, the lower lip's shadow.
    lips = Image.new("L", (S, S), 0)
    (x0, y0), (x1, y1) = px(-0.0085, 1.4206), px(0.0085, 1.4150)
    ImageDraw.Draw(lips).ellipse([x0, y0, x1, y1], fill=120)
    lips = lips.filter(ImageFilter.GaussianBlur(mm(0.0011)))
    face.paste((244, 150, 150), (0, 0), lips)
    mouth = bezier((-0.0118, 1.4212), (-0.0050, 1.4176), (0.0050, 1.4176), (0.0118, 1.4212))
    stroke(draw, mouth, [0.00014 + 0.00044 * math.sin(math.pi * i / (len(mouth) - 1)) ** 0.7 for i in range(len(mouth))],
           (170, 78, 76))
    under_lip = bezier((-0.0042, 1.4132), (-0.0014, 1.4120), (0.0014, 1.4120), (0.0042, 1.4132), 30)
    stroke(draw, under_lip, [0.00010 + 0.00026 * math.sin(math.pi * i / (len(under_lip) - 1)) for i in range(len(under_lip))],
           (232, 164, 152))

    face.resize((S // 2, S // 2), Image.LANCZOS).save(out)
    print("wrote", out)


if __name__ == "__main__":
    main(sys.argv[1])
