# show.py <out.png> <max height> <in.png>...   : the renders side by side over a backdrop
import sys
from PIL import Image
out, high = sys.argv[1], int(sys.argv[2])
ims = [Image.open(p).convert("RGBA") for p in sys.argv[3:]]
ims = [im.resize((round(im.width * high / im.height), high), Image.LANCZOS) for im in ims]
sheet = Image.new("RGBA", (sum(im.width for im in ims) + 12 * (len(ims) + 1), high + 24), (92, 116, 124, 255))
x = 12
for im in ims:
    sheet.alpha_composite(im, (x, 12))
    x += im.width + 12
sheet.convert("RGB").save(out)
