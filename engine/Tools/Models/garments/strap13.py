# strap13.py: the light frame's strap across the leather armour's chest, laid flat (GM3 step 13, the manager's scratch).
# The frame's lt.baldric is a tube flattened across the vest's surface rather than along it: it stands on its edge, a
# thin fin that reads as a line with a dark smear under the bust. The remade light modules leave it out and take this
# one in its place: the same path (the left shoulder to the right hip, front and back) and the same buckle, a flat
# band lying on the vest. light13.py stays as it is (the builds import it).
import light13
import itemkit as K
from itemkit import IM
from arm13 import P
from elt13 import ribbon
from mathutils import Vector

HALF, THICK, ON = 0.0110, 0.0019, 0.0026      # the band's half-width and half-thickness; its middle over the vest
PATH = ((58.0, 1.338, -46.0, 0.930), (122.0, 1.338, 226.0, 0.930))
BUCKLE = 0.66               # the buckle's place along the front (a share from the shoulder)


def flat_strap(m, look, name="lt.chest-strap"):
    """The strap across the chest as the frame's (Q163), lying flat on the leather vest, buckled on the front."""
    at = light13.trunk_surface(lambda d, z: light13.vest_g(d, z))
    im = IM(name)
    for a0, z0, a1, z1 in PATH:
        cs, ns = [], []
        for i in range(48):
            s = i / 47
            a, z = a0 + (a1 - a0) * s, z0 + (z1 - z0) * s
            p = at(z, a, ON)[0]
            cs.append(p)
            ns.append((at(z, a, ON + 0.010)[0] - p).normalized())
        ribbon(im, cs, ns, HALF, THICK, m["strap"], seg=8)
    # the buckle across the band on the front, below the bust where the vest lies flat (at the frame's place, under the
    # bust's edge, the band's curve hid it), lying on the band
    a0, z0, a1, z1 = PATH[0]
    s = BUCKLE
    a, z = a0 + (a1 - a0) * s, z0 + (z1 - z0) * s
    a2, z2 = a0 + (a1 - a0) * (s + 0.01), z0 + (z1 - z0) * (s + 0.01)
    p = at(z, a, ON)[0]
    n = (at(z, a, ON + 0.010)[0] - p).normalized()
    t = (at(z2, a2, ON)[0] - p).normalized()
    t = (t - n * t.dot(n)).normalized()
    w = n.cross(t).normalized()
    c = p + n * (THICK + 0.0016)
    wd, ht = 0.0150, 0.0100
    frame = [c - w * wd - t * ht, c + w * wd - t * ht, c + w * wd + t * ht, c - w * wd + t * ht]
    K.tube(im, frame + frame[:1], 0.0024, seg=8, mat=look.get("buckle", m["metal"]), caps=False)
    K.tube(im, [c - t * ht * 0.9, c + t * ht * 0.9], 0.0016, seg=6, mat=look.get("buckle", m["metal"]), caps=True)
    return P(im, "trunk")

