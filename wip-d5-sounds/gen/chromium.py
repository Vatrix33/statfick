"""Renders the candidates in Chromium's OfflineAudioContext from the effect fixtures' own script, and compares the engine's renders with them."""
import json, os, glob, gzip, subprocess, sys, numpy as np, measure
W = '/tmp/claude-0/s/554588943032/scratchpad/wt/b2/engine'
folder = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else '../candidates')
script = [f for f in json.load(open(W + '/Tests/Statventure.Tests/Reference/audio-fixtures.json')) if f['name'] == 'item-forged'][0]['script']
head = script[:script.index('const patch0 = ')]
fixtures = []
for p in sorted(glob.glob(folder + '/*.json')):
    name, text = os.path.basename(p)[:-5], open(p).read()
    frames = measure.load(f'{folder}-r/{name}.f32').shape[1]
    fixtures.append(dict(name=name, channels=2, length=frames, rate=48000, script=head + f'const patch0 = {text.strip()};\nfxPlay("{name}", patch0, 1, 0, 1);\n', quanta=True))
json.dump(fixtures, open(folder + '-fixtures.json', 'w'))
subprocess.run([W + '/Tools/Scripts/chromium.sh', W + '/Tools/AudioReference', f'--fixtures={folder}-fixtures.json', f'--out={folder}-c'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
worst = 0
for f in fixtures:
    c = np.frombuffer(gzip.open(f'{folder}-c/{f["name"]}.f32.gz').read(), '<f4').astype(float).reshape(2, -1); e = measure.load(f'{folder}-r/{f["name"]}.f32')
    assert c.shape == e.shape and np.abs(c).max() > .01
    d = np.abs(c - e).max(); worst = max(worst, d)
    print(f"{f['name']:22} largest difference {d:.2e} of a peak {np.abs(c).max():.3f}, exact {np.mean(c == e) * 100:.1f} %")
print('worst', worst)
