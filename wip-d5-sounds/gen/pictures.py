import sys, glob, os, numpy as np
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from scipy import signal
import measure
files = sum((sorted(glob.glob(a)) for a in sys.argv[2:]), [])
cols = 3; rows = -(-len(files) // cols)
fig, ax = plt.subplots(rows, cols, figsize=(18, 2.9 * rows), squeeze=False)
for a, p in zip(ax.flat, files):
    m = measure.load(p).mean(axis=0) * .6
    m = np.concatenate([np.zeros(480), m])
    f, t, s = signal.stft(m, measure.RATE, 'hann', 512, 512 - 48, 4096)
    l = 20 * np.log10(np.abs(s) + 1e-9); top = l.max()
    a.pcolormesh(t * 1000 - 10, f, l, vmin=top - 55, vmax=top, cmap='magma', shading='nearest'); a.set_yscale('log'); a.set_ylim(60, 16000)
    b = a.twinx(); e = np.sqrt(np.convolve(m * m, np.ones(144) / 144, 'same')); b.plot(np.arange(len(m)) / 48 - 10, 20 * np.log10(e / e.max() + 1e-9), 'c', lw=.8); b.set_ylim(-60, 60); b.set_yticks([])
    a.set_title(os.path.basename(p)[:-4], fontsize=9)
for a in ax.flat[len(files):]: a.axis('off')
plt.tight_layout(); plt.savefig(sys.argv[1], dpi=60)
