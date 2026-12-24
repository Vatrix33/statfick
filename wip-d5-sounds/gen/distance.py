"""How far apart the sounds are, by octave bands and envelope (dB, floored 30 under each one's top), against today's closest pair."""
import glob, os, sys, numpy as np, measure
def features(p):
    r = measure.measure(measure.load(p))
    b = np.array(r['bands']); b = np.maximum(b - b.max(), -30)
    e = np.array(r['env'][:30] + [-99] * max(0, 30 - len(r['env']))); e = np.maximum(e, -30)
    return b, e
F = {os.path.basename(p)[:-4]: features(p) for p in glob.glob('../today-r/*.f32') + glob.glob(sys.argv[1] if len(sys.argv) > 1 else '../neutral-r/*.f32')}
d = lambda a, b: np.sqrt(((F[a][0] - F[b][0]) ** 2).mean() + ((F[a][1] - F[b][1]) ** 2).mean())
today = sorted(os.path.basename(p)[:-4] for p in glob.glob('../today-r/*.f32')); new = sorted(set(F) - set(today))
print("today's closest:", ', '.join(f'{x:.1f} {a}/{b}' for x, a, b in sorted((d(a, b), a, b) for i, a in enumerate(today) for b in today[i + 1:])[:4]))
for a in new:
    near = sorted((d(a, b), b) for b in F if b != a and b.rsplit('-', 1)[0] != a.rsplit('-', 1)[0])[:3]
    own = sorted((d(a, b), b[-1]) for b in new if b != a and b[:-2] == a[:-2])
    print(f"{a:20} nearest others: " + ', '.join(f'{x:.1f} {b}' for x, b in near) + '  | its own: ' + ', '.join(f'{x:.1f} {b}' for x, b in own))
