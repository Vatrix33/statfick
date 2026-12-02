# The anime human man's face as a picture, laid on the head from the front: x from -0.14 to 0.14 m, z from 1.36 to
# 1.64 m (the head as modelled: the chin at 1.392, the mouth 0.030 over it, the nose's tip 0.050, the eyes 0.090).
# Run with the system's Python (PIL): python3 man_face_tex.py <out.png>
import math
import sys
from PIL import Image, ImageDraw, ImageFilter

from face_tex import S, bezier, ellipse, gradient, mm, px, stroke

SKIN = (251, 222, 198)
EYE_X, EYE_Z = 0.0345, 1.4820


def eye(face, side):
    """One eye; side +1 is his left (the viewer's right). Local x runs toward the outer corner. Narrower than a
    woman's, the lid a straight heavy line, no lashes."""
    def w(p):
        return (side * (EYE_X + p[0]), EYE_Z + p[1])

    inner, outer = (-0.0160, -0.0022), (0.0176, 0.0016)
    upper = bezier(inner, (-0.0105, 0.0098), (0.0085, 0.0124), outer)
    lower = bezier(inner, (-0.0090, -0.0086), (0.0095, -0.0094), outer)
    opening = [px(*w(p)) for p in upper] + [px(*w(p)) for p in lower[::-1]]
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).polygon(opening, fill=255)
    layer = Image.new("RGB", (S, S), (255, 255, 255))
    draw = ImageDraw.Draw(layer)
    shade = [px(*w(p)) for p in upper] + [px(*w((p[0], p[1] - 0.0036))) for p in upper[::-1]]
    draw.polygon(shade, fill=(206, 212, 232))

    cx, cz = side * (EYE_X + 0.0006), EYE_Z + 0.0012
    rx, rz = 0.0088, 0.0098
    (x0, y0), (x1, y1) = px(cx - rx, cz + rz), px(cx + rx, cz - rz)
    box = [round(x0), round(y0), round(x1), round(y1)]
    width, height = box[2] - box[0], box[3] - box[1]
    iris = gradient([(0.0, (14, 36, 84)), (0.35, (26, 74, 146)), (0.65, (48, 120, 196)), (1.0, (140, 204, 244))],
                    height).resize((width, height))
    iris_mask = Image.new("L", (width, height), 0)
    ImageDraw.Draw(iris_mask).ellipse([0, 0, width - 1, height - 1], fill=255)
    layer.paste(iris, (box[0], box[1]), iris_mask)
    rim = Image.new("L", (S, S), 0)
    rim_draw = ImageDraw.Draw(rim)
    rim_draw.ellipse(box, fill=255)
    inset = round(mm(0.0011))
    rim_draw.ellipse([box[0] + inset, box[1] + inset, box[2] - inset, box[3] - inset], fill=0)
    layer.paste((10, 26, 62), (0, 0), rim)
    lid = Image.new("L", (S, S), 0)
    lid_shade = [px(*w(p)) for p in upper] + [px(*w((p[0], p[1] - 0.0058))) for p in upper[::-1]]
    ImageDraw.Draw(lid).polygon(lid_shade, fill=150)
    iris_area = Image.new("L", (S, S), 0)
    ImageDraw.Draw(iris_area).ellipse(box, fill=255)
    lid = Image.composite(lid, Image.new("L", (S, S), 0), iris_area)
    layer.paste((8, 22, 58), (0, 0), lid)
    ellipse(draw, cx, cz + 0.0004, 0.0032, 0.0040, (6, 14, 36))
    ellipse(draw, cx - 0.0034, cz + 0.0042, 0.0024, 0.0028, (255, 255, 255))
    ellipse(draw, cx + 0.0034, cz - 0.0044, 0.0011, 0.0012, (236, 246, 255))
    face.paste(layer, (0, 0), mask)
    draw = ImageDraw.Draw(face)

    # The upper lid: a heavy line, thickest in the middle, a short straight end.
    colour = (40, 26, 30)
    n = len(upper)
    top = []
    for i, p in enumerate(upper):
        u = i / (n - 1)
        thick = 0.0008 + 0.0015 * math.sin(math.pi * min(u * 0.80 + 0.10, 1.0)) ** 1.2
        a, b = upper[max(i - 1, 0)], upper[min(i + 1, n - 1)]
        dx, dz = b[0] - a[0], b[1] - a[1]
        length = math.hypot(dx, dz)
        top.append((p[0] - dz / length * thick, p[1] + dx / length * thick))
    under = [(p[0], p[1] - 0.0003) for p in upper]
    end = (outer[0] + 0.0022, outer[1] + 0.0002)
    draw.polygon([px(*w(p)) for p in under] + [px(*w(end))] + [px(*w(p)) for p in top[::-1]], fill=colour)
    low = lower[44:78]
    stroke(draw, [w(p) for p in low], [0.00018 + 0.00030 * (i / (len(low) - 1)) for i in range(len(low))], (112, 72, 66))
    # The brow: thick, low over the eye, falling toward the nose.
    brow = bezier((-0.0165, 0.0142), (-0.0050, 0.0196), (0.0080, 0.0226), (0.0215, 0.0200))
    stroke(draw, [w(p) for p in brow], [0.00050 + 0.00110 * math.sin(math.pi * (0.30 + 0.70 * (1 - i / (len(brow) - 1)))) ** 0.9
                                         for i in range(len(brow))], (78, 50, 38))


def main(out):
    face = Image.new("RGB", (S, S), SKIN)
    for side in (-1, 1):
        eye(face, side)
    # The nose (its tip at z 1.442): the line of its side on the shadow's side, a wedge of shadow under the tip.
    wedge = Image.new("L", (S, S), 0)
    ImageDraw.Draw(wedge).polygon([px(-0.0030, 1.4406), px(-0.0004, 1.4432), px(0.0036, 1.4430), px(0.0056, 1.4410),
                                   px(0.0032, 1.4384), px(-0.0006, 1.4382)], fill=255)
    wedge = wedge.filter(ImageFilter.GaussianBlur(mm(0.00035)))
    face.paste((226, 164, 142), (0, 0), wedge)
    draw = ImageDraw.Draw(face)
    side_line = bezier((0.0040, 1.4640), (0.0052, 1.4570), (0.0066, 1.4490), (0.0060, 1.4426), 40)
    stroke(draw, side_line, [0.00014 + 0.00040 * math.sin(math.pi * (0.15 + 0.85 * i / (len(side_line) - 1))) for i in range(len(side_line))],
           (196, 128, 110))
    # The mouth: a wider, flatter line with a slight smile to one side; the lower lip's shadow.
    mouth = bezier((-0.0140, 1.4226), (-0.0050, 1.4204), (0.0060, 1.4202), (0.0146, 1.4236))
    stroke(draw, mouth, [0.00014 + 0.00042 * math.sin(math.pi * i / (len(mouth) - 1)) ** 0.7 for i in range(len(mouth))],
           (150, 84, 74))
    under_lip = bezier((-0.0048, 1.4150), (-0.0016, 1.4140), (0.0016, 1.4140), (0.0048, 1.4150), 30)
    stroke(draw, under_lip, [0.00010 + 0.00026 * math.sin(math.pi * i / (len(under_lip) - 1)) for i in range(len(under_lip))],
           (222, 166, 146))
    face.resize((S // 2, S // 2), Image.LANCZOS).save(out)
    print("wrote", out)


if __name__ == "__main__":
    main(sys.argv[1])
