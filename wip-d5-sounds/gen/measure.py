"""Loudness and character of rendered effects (planar stereo f32, 48 kHz), as GM1 step 4 measured them (Docs/Audio.md)."""
import sys, os, glob
import numpy as np
from scipy import signal
RATE = 48000
BANDS = [63, 125, 250, 500, 1000, 2000, 4000, 8000, 16000]

def load(path):
    d = np.fromfile(path, dtype='<f4').astype(float)
    return d.reshape(2, -1)

def k_weight(x):
    # BS.1770-4's two filters at 48 kHz
    x = signal.lfilter([1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, 0.73248077421585], x)
    return signal.lfilter([1, -2, 1], [1, -1.99004745483398, 0.99007225036621], x)

def a_weight(x):
    # exact A curve in the frequency domain
    n = len(x) * 2
    f = np.fft.rfftfreq(n, 1 / RATE)
    f2 = f * f
    ra = (12194**2 * f2 * f2) / ((f2 + 20.6**2) * np.sqrt((f2 + 107.7**2) * (f2 + 737.9**2)) * (f2 + 12194**2))
    return np.fft.irfft(np.fft.rfft(x, n) * ra * 10**(2.0 / 20), n)[:len(x)]

def loudest(x, ms=100):
    n = int(RATE * ms / 1000)
    p = np.concatenate([np.zeros(n), x * x, np.zeros(n)])
    c = np.concatenate([[0], np.cumsum(p)])
    return (c[n:] - c[:-n]).max() / n

db = lambda p: 10 * np.log10(max(p, 1e-20))

def measure(d, volume=0.6):
    m = d.mean(axis=0) * volume
    r = {}
    r['peak'] = 20 * np.log10(np.abs(m).max())
    r['rms'] = db(loudest(m))
    r['lk'] = db(2 * loudest(k_weight(m))) - 0.691
    r['la'] = db(2 * loudest(a_weight(m))) - 0.691
    r['mean'] = (r['lk'] + r['la']) / 2
    n = max(len(m), 8192)
    s = np.abs(np.fft.rfft(m, n)) ** 2; f = np.fft.rfftfreq(n, 1 / RATE)
    r['centroid'] = (s * f).sum() / s.sum()
    tot = s.sum()
    r['bands'] = [db(s[(f >= b / 2**.5) & (f < b * 2**.5)].sum() / tot) for b in BANDS]
    e = np.sqrt(np.convolve(m * m, np.ones(240) / 240, 'same'))
    top = e.max()
    r['to40'] = np.nonzero(e > top * 0.01)[0][-1] / RATE * 1000
    q = 480
    r['env'] = [20 * np.log10(max(e[i:i + q].max(), 1e-9) / top) for i in range(0, len(e), q)]
    return r

if __name__ == '__main__':
    for p in sorted(sum((glob.glob(a) for a in sys.argv[1:]), [])):
        r = measure(load(p))
        print(f"{os.path.basename(p)[:-4]:22} peak {r['peak']:6.1f} rms {r['rms']:6.1f} LK {r['lk']:6.1f} LA {r['la']:6.1f} mean {r['mean']:6.1f} centroid {r['centroid']:6.0f} to-40 {r['to40']:5.0f} | " + ' '.join(f"{b:4.0f}" for b in r['bands']))
