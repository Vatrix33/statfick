# tucked13.py (Q343, the user, 2026-12-21): with tucked(): the plates rt13.cuirass builds leave off the top roll of
# every lame trimmed at its foot only. That top lies under the plate above; under a maker's bulk (thicker plates, rolled
# ends: Hearthforge's kettle, Dwarven's) the roll poked through the plate above as thin slivers, which the engine inks as
# broken lines across the waist. Nothing that shows changes; with no roll (Roundtable, Church) it does nothing.
import fitkit as G
import itemkit as K
import rt13

_PLATE = G.plate


def _tucked_plate(im, ring, rows, mat, trim=None, ends=(), thick=0.0036, closed=True, wide=0.10, proud=0.0022):
    if not (G.BULK["roll"] and tuple(ends) == ("end",)):
        return _PLATE(im, ring, rows, mat, trim, ends, thick, closed, wide, proud)
    roll, rivet = G.BULK["roll"], G.BULK["rivet"]
    G.BULK["roll"] = G.BULK["rivet"] = 0.0
    try:
        _PLATE(im, ring, rows, mat, trim, ends, thick, closed, wide, proud)
    finally:
        G.BULK["roll"], G.BULK["rivet"] = roll, rivet
    points = ring(1.0, roll * 0.35 - thick * G.BULK["thick"] * 0.5)[0]          # the foot's roll alone, as plate() lays it
    K.tube(im, points + points[:1] if closed else points, roll, seg=8, mat=G.BULK["roll_mat"] or trim or mat, caps=not closed)
    if rivet:
        for q in ring(1 - wide * 0.55, proud + 0.0006)[0][::G.BULK["rivet_every"]]:
            K.bead(im, q, rivet, G.BULK["rivet_mat"] or trim or mat, seg=8)
    return im


class tucked:
    def __enter__(self):
        self.keep = rt13.plate
        rt13.plate = _tucked_plate
        return self

    def __exit__(self, *exc):
        rt13.plate = self.keep
        return False
