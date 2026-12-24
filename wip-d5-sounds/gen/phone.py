"""How much of each sound a phone's speaker leaves: the mean loudness of what lies above 350 Hz, beside the whole's; and its peak."""
import glob, os, sys, numpy as np
from scipy import signal
import measure
hp = signal.butter(4, 350, 'highpass', fs=measure.RATE, output='sos')
def phone(m): return (measure.db(2 * measure.loudest(measure.k_weight(signal.sosfilt(hp, m)))) + measure.db(2 * measure.loudest(measure.a_weight(signal.sosfilt(hp, m))))) / 2 - .691
def low(m):
    s = np.abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / measure.RATE); return s[f < 350].sum() / s.sum()
if __name__ == '__main__':
    rows = []
    for p in sorted(glob.glob(sys.argv[1] if len(sys.argv) > 1 else '../neutral-r/*.f32')):
        d = measure.load(p); m = d.mean(axis=0) * .6; r = measure.measure(d); rows.append((os.path.basename(p)[:-4], r['mean'], phone(m), low(m), r['peak']))
    for n, a, b, l, k in rows: print(f"{n:26} mean {a:6.1f}  phone {b:6.1f} ({b - a:+5.1f})  under 350 Hz {l * 100:3.0f} %  peak {k:6.1f} {'LOW' if b - a < -9 else ''} {'PEAK' if k > -12 else ''}")
