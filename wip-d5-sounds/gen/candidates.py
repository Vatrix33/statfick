"""The candidates of GM5 step D5 as effect patches (audio.effect JSON forms), levelled to the game's loudness.
Writes ../candidates/<sound>-<letter>.json (with their per-play ranges) and ../neutral/ (without: what is measured and heard on the page);
render/ (the engine) renders both, measure.py measures the neutral ones."""
import json, os, random, subprocess, sys
import measure
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
ms = 0.001

def tone(f, length, level=1, delay=0, attack=1, to=None, sweep=None, wave='sine', flt=None, harmonics=None):
    d = dict(source=wave, frequency=round(f, 1), delay=round(delay * ms, 6), attack=round(attack * ms, 6), level=round(level, 4), length=round(length * ms, 6))
    if to: d['frequencyTo'] = round(to, 1)
    if sweep: d['sweepTime'] = round(sweep * ms, 6)
    if harmonics: d['harmonics'] = harmonics
    if flt: d['filter'] = flt
    return d

def flt(kind, f, q=1, to=None, sweep=None):
    d = dict(type=kind, frequency=round(f, 1), q=q)
    if to: d['frequencyTo'] = round(to, 1)
    if sweep: d['sweepTime'] = round(sweep * ms, 6)
    return d

def noise(kind, f, length, level=1, delay=0, attack=0.5, q=1, to=None, sweep=None):
    return dict(source='noise', filter=flt(kind, f, q, to, sweep), delay=round(delay * ms, 6), attack=round(attack * ms, 6), level=round(level, 4), length=round(length * ms, 6))

def modes(parts, level=1, at=0, attack=.5, stretch=1):
    # Struck metal, glass or wood: (Hz, level, how long) of each of its partials.
    return [tone(f, d * stretch, l * level, at, attack) for f, l, d in parts]

def thud(f, to, length, level=1, at=0, attack=1, soft=500, puff=.7, mid=.55):
    # Something heavy lands: a falling low tone and the dull noise with it, and what small loudspeakers have of it.
    return [tone(f, length, .8 * level, at, attack, to=to), tone(f * 2.8, length * .34, .3 * mid * level, at, attack, to=to * 3.2), noise('lowpass', soft, length * .5, puff * level, at, attack + .5),
            noise('bandpass', 780, min(45, length * .4), mid * level, at, attack, .8)]

def grains(seed, n, start, end, low, high, level, length=6, q=3, fade=1, kind='bandpass', bend=1):
    # Crackles, pebbles, a tear: n short bursts between start and end, from low to high, the last one at `fade` of the first's level.
    r = random.Random(seed); out = []
    for i in range(n):
        s = i / max(1, n - 1)
        at = start + (end - start) * s ** bend + r.uniform(-.35, .35) * (end - start) / n
        f = low * (high / low) ** min(1, max(0, s + r.uniform(-.3, .3)))
        out.append(noise(kind, f, length * r.uniform(.7, 1.3), level * r.uniform(.55, 1) * (1 + (fade - 1) * s), max(0, at), .5, q))
    return out

def pings(seed, n, start, end, low, high, level, short, long, fade=1, bend=1, climb=False):
    # Shards, frost, sparks: short high tones, no two in tune.
    r = random.Random(seed); out = []
    for i in range(n):
        s = i / max(1, n - 1)
        at = start + (end - start) * s ** bend + r.uniform(-.3, .3) * (end - start) / n
        f = low * (high / low) ** (min(1, max(0, s + r.uniform(-.12, .12))) if climb else r.random())
        out.append(tone(f, r.uniform(short, long), level * r.uniform(.5, 1) * (1 + (fade - 1) * s), max(0, at), .5))
    return out

S = {}
def sound(name, layers, target, limit=300, voices=4, pitch=None, volume=None):
    S[name] = (layers, target, limit, voices, pitch, volume)

# Loudness, dB (the mean of K and A weighted over the loudest 100 ms, effects 60 %): the interface is at -31.5, its often heard ones at -34.5.
BLOW, ACT, SOFT, STEP, GREAT = -28.5, -31.5, -33.5, -39.5, -28.5
PEAK = -12.0
HIT = dict(pitch=(.95, 1.05), volume=(.9, 1.1))

# ---------- Blows ----------
sound('hit-blade-a', [noise('bandpass', 2900, 70, 1, 0, 5, .9, to=1300), noise('highpass', 4500, 9, .5, 0, .5, 0)]
      + modes([(2140, .17, 105), (3470, .13, 85), (5230, .08, 65), (7410, .05, 40)], at=3) + thud(165, 70, 95, .6, 2, 1, 700, .8), BLOW, **HIT)
sound('hit-blade-b', [noise('highpass', 3000, 6, .9, 0, .5, 0)] + modes([(790, .26, 170), (2177, .34, 190), (4269, .2, 120), (7057, .08, 60), (1015, .16, 120), (2797, .24, 160), (5485, .12, 90)])
      + thud(190, 90, 60, .45, 0, 1, 900), BLOW, **HIT)
sound('hit-blade-c', [noise('bandpass', 3400, 70, .9, 0, 25, .7, to=6000, sweep=80)] + grains(3, 11, 2, 92, 2400, 6200, 2.2, 5, 2.5) + thud(145, 64, 85, .6, 62, 1.5, 600, .8), BLOW, **HIT)

sound('hit-blunt-a', thud(150, 48, 150, 1, 0, 1, 420, .8) + [tone(330, 42, .4, 0, .5, to=268, wave='triangle'), noise('bandpass', 1100, 14, .8, 0, .5, 1), tone(880, 20, .14, 0, .5)], BLOW, **HIT)
sound('hit-blunt-b', thud(130, 54, 105, .75, 0, 1, 600, .6) + [noise('bandpass', 750, 42, 1, 0, 1, .8)] + grains(11, 7, 5, 62, 1700, 3300, .75, 7, 3) + modes([(1480, .08, 50), (2350, .06, 40)], at=4), BLOW, **HIT)
sound('hit-blunt-c', modes([(236, .7, 85), (408, .55, 75), (655, .4, 55), (1010, .28, 38), (1620, .14, 22)]) + [noise('bandpass', 1500, 9, .9, 0, .5, .9), noise('lowpass', 500, 26, .45, 0, 1), tone(120, 70, .3, 0, 1, to=80)], BLOW, **HIT)

quiver = [tone(286, 15, .3 * .74 ** i, 26 + 23 * i, 4) for i in range(8)]
sound('hit-point-b', [noise('bandpass', 1800, 9, 1, 0, .5, 1.2), tone(470, 40, .75, 0, .5, to=330, wave='triangle'), tone(205, 48, .55, 0, 1, to=130)] + quiver, BLOW, **HIT)
sound('hit-point-a', [noise('bandpass', 2400, 11, 1, 0, .5, 1), noise('bandpass', 800, 85, 2.4, 20, 45, 3.5, to=2000, sweep=100)] + thud(158, 82, 78, .5, 3, 1, 600), BLOW, **HIT)

sound('hit-point-c', [noise('highpass', 3500, 5, 1, 0, .5, 0), tone(820, 34, .65, 0, .5, to=430), noise('bandpass', 1500, 13, .7, 0, .5, 2), noise('bandpass', 4200, 6, .4, 27, .5, 2.5),
                      noise('bandpass', 5300, 6, .3, 52, .5, 2.5), tone(185, 45, .4, 0, 1, to=110)], BLOW, **HIT)

sound('hit-fist-a', [tone(215, 58, .7, 0, 1, to=95), noise('bandpass', 880, 30, 1, 0, 1, .8), noise('bandpass', 2000, 12, .7, 0, 1, .8), tone(480, 24, .25, 0, 1, to=260)], BLOW - 1.5, **HIT)
sound('hit-fist-b', [noise('bandpass', 1900, 20, 1, 0, .5, .55), noise('bandpass', 1150, 34, .45, 6, 2, .8), tone(290, 30, .3, 0, 1, to=170), noise('highpass', 4200, 6, .3, 0, .5, 0)], BLOW - 1.5, **HIT)
sound('hit-fist-c', [tone(215, 38, .45, 0, 1, to=100), noise('bandpass', 1500, 13, .8, 0, 1, .8), tone(150, 85, .8, 55, 1.5, to=58), noise('lowpass', 700, 32, .7, 55, 1.5), noise('bandpass', 680, 38, .85, 55, 1.5, .8)], BLOW - 1.5, **HIT)

# Laid over the blow it belongs to, in the same moment.
sound('critical-hit-a', [noise('highpass', 2500, 9, .9, 0, .5, 0), noise('bandpass', 1100, 60, .9, 0, 1, .7), tone(112, 195, .72, 14, 6, to=42), tone(232, 105, .42, 14, 4, to=88), tone(470, 60, .22, 12, 3, to=190), noise('lowpass', 320, 130, .45, 12, 6)], BLOW, pitch=(.97, 1.03))
sound('critical-hit-b', [noise('highpass', 4000, 5, .6, 0, .5, 0)] + modes([(1730, .4, 235), (1741, .26, 235), (2768, .28, 200), (4120, .2, 160), (6080, .1, 100)]), BLOW, pitch=(.97, 1.03))
sound('critical-hit-c', [noise('bandpass', 2000, 115, .55, 0, 85, .8, to=6200, sweep=170)] + grains(5, 16, 4, 188, 2000, 6500, 1, 5, 2.5, 1.2) + [noise('bandpass', 4800, 9, 1.2, 205, .5, 1.5)], BLOW, pitch=(.97, 1.03))

sound('bow-release-a', [noise('highpass', 3000, 5, .5, 0, .5, 0), tone(196, 58, .7, 0, 1, to=180, wave='triangle'), tone(588, 48, .3, 0, 1, to=540, wave='sawtooth', flt=flt('lowpass', 2200, 1, to=700)),
                        noise('bandpass', 3400, 130, .8, 26, 26, 1.1, to=1500, sweep=130)], ACT, pitch=(.96, 1.04))
sound('bow-release-b', [tone(118, 185, .8, 0, 1, to=111, wave='sawtooth', flt=flt('lowpass', 1600, 2, to=340, sweep=120)), tone(236, 90, .35, 0, 1), noise('bandpass', 900, 13, .7, 0, .5, 1)], ACT, pitch=(.96, 1.04))
sound('bow-release-c', [noise('bandpass', 1900, 8, 1, 0, .5, 2.5), tone(640, 20, .45, 0, .5, to=500, wave='triangle'), noise('lowpass', 900, 26, .95, 17, .5), tone(190, 52, .65, 17, 1, to=110),
                        noise('bandpass', 2600, 60, .2, 25, 12, 1, to=1500)], ACT, pitch=(.96, 1.04))

sound('miss-a', [noise('bandpass', 430, 105, 1, 0, 70, 1.3, to=1250, sweep=110), noise('bandpass', 1500, 100, .4, 62, 38, 1, to=700)], SOFT, pitch=(.92, 1.08))
sound('miss-b', [noise('bandpass', 1900, 70, 1, 0, 42, 2.2, to=5200, sweep=75), noise('bandpass', 3800, 60, .4, 55, 20, 1.6, to=2300)], SOFT, pitch=(.92, 1.08))
sound('miss-c', [noise('bandpass', 1400, 42, 1, 0, 12, .6), noise('bandpass', 1950, 36, .75, 58, 10, .7), noise('lowpass', 520, 36, .95, 138, 1), tone(135, 42, .45, 138, 1, to=82)], SOFT, pitch=(.95, 1.05))

# ---------- Defence ----------
sound('guard-a', [noise('bandpass', 1950, 48, .5, 0, 18, 2.4, to=1300), tone(245, 62, .75, 46, 1, to=190, wave='triangle'), noise('lowpass', 1000, 28, 1, 46, 1), tone(122, 72, .55, 46, 1.5, to=85), tone(612, 32, .22, 46, .5)], ACT, pitch=(.96, 1.04))
sound('guard-b', [noise('bandpass', 2400, 8, .9, 0, .5, 1.5)] + modes([(870, .36, 85), (1590, .24, 65), (2710, .16, 48), (4350, .07, 30)]) + thud(145, 85, 62, .65, 0, 1, 700), ACT, pitch=(.96, 1.04))
sound('guard-c', [tone(62, 135, 1, 0, 30, to=97, sweep=130, wave='sawtooth', flt=flt('bandpass', 780, 4, to=1250, sweep=130)), noise('lowpass', 700, 32, .5, 148, 1.5), tone(130, 45, .3, 148, 1.5, to=88)], ACT, pitch=(.96, 1.04))

sound('evade-a', [noise('bandpass', 600, 90, 1, 0, 85, .9, to=1700, sweep=130), noise('lowpass', 620, 40, 1, 245, 1.5), tone(128, 50, .6, 245, 1, to=76), noise('bandpass', 2600, 28, .2, 250, 4, 1)], ACT, 380, pitch=(.96, 1.04))
sound('evade-b', [noise('bandpass', 1500, 150, .45, 40, 60, .8, to=900)] + grains(17, 17, 45, 262, 4300, 1700, 1, 6, 2.2, .5), ACT, 380, pitch=(.96, 1.04))
sound('evade-c', [noise('bandpass', 2500, 34, 1, 50, 14, .8), noise('bandpass', 3200, 32, .75, 108, 13, .8), noise('bandpass', 3900, 28, .5, 162, 11, .8)], ACT, 380, pitch=(.96, 1.04))

sound('fall-a', thud(140, 82, 62, .7, 0, 2, 560, 1) + [noise('bandpass', 1000, 22, .4, 0, 2, .7)] + thud(112, 52, 130, 1, 133, 2, 440, 1) + [noise('bandpass', 850, 34, .6, 133, 2, .7), noise('bandpass', 1400, 150, .2, 150, 45, .6)], -30.0, 450, pitch=(.94, 1.06))
sound('fall-b', thud(118, 48, 130, 1, 0, 1.5, 620, 1, .8)
      + [l for at, a, b, v in [(64, 1240, 2010, 1), (128, 1530, 2480, .8), (176, 1130, 1830, .6), (212, 1390, 2250, .42), (240, 1610, 2590, .3)] for l in [noise('bandpass', 2700, 7, 1.5 * v, at, .5, 2.5), tone(a, 60, .42 * v, at, .5), tone(b, 44, .3 * v, at, .5)]], -30.0, 450, pitch=(.94, 1.06))
sound('fall-c', [noise('bandpass', 1900, 150, .55, 0, 75, .7, to=750, sweep=200), noise('lowpass', 1500, 30, 1, 215, 1.5), tone(142, 48, .55, 215, 1.5, to=90), noise('bandpass', 2400, 40, .12, 245, 12, .8)], -30.0, 450, pitch=(.94, 1.06))

# ---------- Items ----------
def gulp(at, f, level=1):
    return [tone(f, 85, .8 * level, at, 12, to=f * 1.6, sweep=60), tone(f * 2.05, 55, .3 * level, at, 10, to=f * 3.1, sweep=50), noise('bandpass', f * 4, 42, .35 * level, at + 4, 12, 2.5)]
sound('potion-drunk-a', gulp(0, 215) + [tone(700, 22, .2, 98, 3, to=1010, sweep=16)] + gulp(170, 262, .9), ACT, 400, pitch=(.96, 1.04))
sound('potion-drunk-b', [noise('bandpass', 950, 11, 1, 0, .5, 1.8), tone(420, 32, .7, 0, 1, to=980, sweep=24), noise('bandpass', 2600, 5, .35, 0, .5, 2)] + gulp(165, 225, .85), ACT, 400, pitch=(.96, 1.04))
rising = [l for at, f, v in [(0, 330, 1), (82, 408, .95), (155, 515, .85), (218, 655, .7)] for l in [tone(f, 62, .7 * v, at, 7, to=f * 1.35, sweep=44), tone(f * 2.1, 32, .16 * v, at, 5, to=f * 2.8, sweep=24)]]
sound('potion-drunk-c', rising + [noise('bandpass', 2300, 210, .14, 0, 40, 1.6, to=3500, sweep=240), noise('highpass', 5000, 3, .25, 305, .5, 0), tone(2640, 85, .22, 305, .5), tone(5960, 50, .09, 305, .5)], ACT, 480, pitch=(.96, 1.04))

sound('flask-broken-a', [noise('highpass', 2800, 17, 1, 0, .5, 0), noise('bandpass', 1600, 11, .8, 0, .5, 1), tone(1850, 28, .22, 0, .5)] + pings(8, 11, 10, 205, 2700, 8300, .34, 20, 55, .4, 1.2), BLOW - 1, 330, pitch=(.96, 1.04))
sound('flask-broken-b', [noise('bandpass', 1000, 21, 1, 0, .5, .8), tone(520, 26, .55, 0, .5, to=380, wave='triangle'), noise('highpass', 3200, 5, .4, 0, .5, 0)]
      + [l for at, f, v in [(28, 1500, .8), (61, 2100, .6), (83, 1250, .7), (118, 2450, .45), (152, 1700, .4), (196, 1350, .25)] for l in [noise('bandpass', f, 8, .9 * v, at, .5, 4), tone(f * .52, 18, .3 * v, at, .5, wave='triangle')]], BLOW - 1, 330, pitch=(.96, 1.04))
sound('flask-broken-c', [noise('highpass', 2800, 14, 1, 0, .5, 0), noise('bandpass', 1600, 10, .7, 0, .5, 1)] + pings(4, 4, 10, 70, 3000, 7000, .3, 18, 40, .6) + [noise('bandpass', 5400, 225, .55, 25, 25, .8, to=2300, sweep=230)], BLOW - 1, 330, pitch=(.96, 1.04))

clicks = [l for at, f, v in [(0, 2300, .6), (44, 2500, .7), (83, 2700, .8), (118, 2950, .9)] for l in [noise('bandpass', f, 7, v, at, .5, 3), tone(f * .5, 11, .2 * v, at, .5)]]
sound('trap-laid-a', clicks + [noise('bandpass', 1450, 11, 1.2, 176, .5, 1.6), tone(345, 34, .55, 176, .5, to=262, wave='triangle')], ACT, pitch=(.97, 1.03))
sound('trap-laid-b', [noise('bandpass', 3300, 52, .8, 0, 28, .7, to=2300), noise('bandpass', 2500, 58, 1, 118, 30, .7, to=1500), noise('lowpass', 650, 60, .5, 122, 22)] + grains(21, 9, 8, 205, 3000, 4800, .5, 5, 3, .8), ACT, pitch=(.97, 1.03))
sound('trap-laid-c', [tone(128, 140, 1, 0, 38, to=208, sweep=155, wave='sawtooth', flt=flt('bandpass', 1450, 5, to=2300, sweep=155)), noise('bandpass', 2600, 8, 1.3, 192, .5, 2), tone(760, 18, .3, 192, .5)], ACT, pitch=(.97, 1.03))

jaw = [(930, .42, 95), (1510, .3, 72), (2480, .24, 60), (3960, .13, 40)]
sound('trap-sprung-a', [noise('bandpass', 2600, 7, .6, 0, .5, 1.5)] + modes(jaw, .28) + [noise('highpass', 2500, 7, 1, 58, .5, 0)] + modes(jaw, 1, 58, stretch=1.5) + thud(172, 80, 75, .85, 58, 1, 900), BLOW, pitch=(.97, 1.03))
sound('trap-sprung-b', [noise('bandpass', 2200, 8, 1, 0, .5, 1.5), tone(1900, 60, .35, 0, .5, to=310, sweep=45)] + [tone(268, 17, .8 * .78 ** i, 14 + 19 * i, 3, to=250, wave='sawtooth', flt=flt('lowpass', 1700, 1.5)) for i in range(9)], BLOW, pitch=(.97, 1.03))
sound('trap-sprung-c', [noise('bandpass', 900, 45, .8, 0, 42, 1.4, to=3000, sweep=60), noise('highpass', 2600, 7, 1.3, 64, .5, 0), noise('bandpass', 1500, 12, .8, 64, .5, 1), noise('lowpass', 850, 55, .9, 138, 4), noise('bandpass', 2400, 55, .25, 150, 18, .7)], BLOW, pitch=(.97, 1.03))

# ---------- The battle's course ----------
WALK = dict(pitch=(.9, 1.1), volume=(.8, 1.2))
sound('step-a', [noise('lowpass', 430, 42, 1, 0, 2), tone(106, 42, .4, 0, 1.5, to=70), noise('bandpass', 1300, 22, .3, 6, 3, .7)], STEP, 150, **WALK)
sound('step-b', grains(31, 6, 0, 48, 1700, 3800, .9, 6, 2.5, .7) + [noise('lowpass', 520, 30, .8, 0, 2)], STEP, 150, **WALK)
sound('step-c', [noise('bandpass', 900, 10, 1, 0, .5, 1.5), tone(232, 28, .65, 0, 1, to=180, wave='triangle'), noise('bandpass', 1250, 8, .45, 40, .5, 1.5), tone(262, 20, .25, 40, 1, to=210, wave='triangle')], STEP, 150, **WALK)

sound('meditate-a', [noise('bandpass', 850, 170, .6, 0, 330, 1.2, to=1700, sweep=420), noise('bandpass', 1350, 420, .8, 470, 130, 1, to=560, sweep=460)], SOFT, 1100, 1)
sound('meditate-b', [noise('bandpass', 800, 14, .4, 0, 2, 1), tone(392, 700, .55, 0, 5), tone(394.6, 700, .4, 0, 5), tone(1064, 480, .2, 0, 4), tone(2010, 240, .08, 0, 3)], SOFT, 1100, 1)
sound('meditate-c', [l for at, v in [(0, 1), (270, .42), (500, .17)] for l in [tone(600, 60, .9 * v, at, 1, to=1180, sweep=30), noise('bandpass', 1800, 6, .2 * v, at, .5, 1), tone(1190, 130, .12 * v, at + 28, 6)]], SOFT, 1100, 1)

def drum(at, f, level, length):
    # A skin's lowest partials (1 : 1.59 : 2.14), its stroke; a little of everything, so that a phone has something of it too.
    return [tone(f * 1.12, length, .62 * level, at, 1.5, to=f, sweep=length * .4), tone(f * 1.59 * 1.05, length * .7, .42 * level, at, 1, to=f * 1.59), tone(f * 2.14, length * .5, .34 * level, at, 1), tone(f * 2.65, length * .4, .26 * level, at, 1),
            tone(f * 3.6, length * .3, .2 * level, at, 1), tone(f * 4.9, length * .2, .13 * level, at, 1), noise('bandpass', 700, 42, .75 * level, at, 1, .7), noise('bandpass', 1900, 12, .5 * level, at, .5, .8)]
sound('hero-turn-a', drum(0, 172, 1, 130), SOFT, 300, 1, pitch=(.98, 1.02))
sound('hero-turn-b', [noise('highpass', 4000, 4, .6, 0, .5, 0), tone(2350, 120, .45, 0, .5), tone(4870, 75, .18, 0, .5), tone(7600, 34, .07, 0, .5), tone(620, 22, .25, 0, .5)], SOFT, 300, 1, pitch=(.98, 1.02))
sound('hero-turn-c', [noise('bandpass', 850, 45, .75, 0, 34, .9, to=1900, sweep=55), noise('bandpass', 2600, 17, 1, 72, .8, .8), noise('lowpass', 720, 42, .8, 72, 2), noise('bandpass', 1700, 40, .3, 130, 14, .8)], SOFT, 300, 1, pitch=(.98, 1.02))

sound('battle-begun-a', drum(0, 112, .65, 170) + drum(200, 88, 1, 330), GREAT, 650, 1)
def drawn(at, f, level):
    return [noise('bandpass', f, 90, level, at, 190, 3.5, to=f * 1.9, sweep=230), noise('bandpass', f * 2.1, 80, .4 * level, at + 20, 170, 2, to=f * 3, sweep=210)] + modes([(f * 1.31, .1, 260), (f * 2.12, .07, 200)], level, at + 185, 12)
sound('battle-begun-b', drawn(0, 2300, .9) + drawn(130, 2750, 1), GREAT, 720, 1)
horn = [0, 1, .62, .5, .3, .19, .11, .06]
sound('battle-begun-c', [tone(146.8, 480, .8, 0, 95, wave='harmonics', harmonics=horn, flt=flt('lowpass', 500, .8, to=1300, sweep=130)), tone(147.9, 480, .5, 0, 110, wave='harmonics', harmonics=horn, flt=flt('lowpass', 500, .8, to=1100, sweep=150)),
                         noise('bandpass', 900, 70, .1, 0, 40, 1)], GREAT, 720, 1)

roll = [l for i, at in enumerate([0, 72, 138, 199, 255, 306, 353]) for l in [noise('bandpass', 1500, 16, (.22 + .09 * i), at, 1, .8), tone(215, 34, (.18 + .075 * i), at, 1, to=185)]]
sound('victory-a', roll + drum(410, 96, 1.1, 300) + modes([(1318.5, .16, 560), (1975.5, .1, 440), (2637, .07, 330), (3951, .03, 200)], 1, 410, 2), GREAT, 1200, 1)
def pluck(at, f, level, length):
    return [tone(f, length, .5 * level, at, 1.5, wave='triangle'), tone(f * 2.003, length * .6, .2 * level, at, 1.5), tone(f * 3.01, length * .35, .12 * level, at, 1), tone(f * 1.003, length * .9, .25 * level, at, 2), noise('bandpass', f * 4, 7, .35 * level, at, .5, 1.5)]
sound('victory-b', pluck(0, 523.3, .85, 260) + pluck(125, 659.3, .9, 280) + pluck(250, 784, .95, 320) + pluck(400, 1046.5, 1, 650), GREAT, 1200, 1)
sound('victory-c', [noise('bandpass', 700, 150, 1, 0, 70, .9, to=2500, sweep=150), noise('lowpass', 600, 60, 1.2, 165, 3)] + thud(155, 60, 190, 1.5, 400, 3, 620, .8) + [noise('bandpass', 1200, 14, .8, 400, 1, 1), tone(310, 60, .3, 400, 2, to=140)], GREAT, 1200, 1)

sound('defeat-a', drum(0, 74, 1, 420) + drum(480, 66, .5, 420), GREAT, 1200, 1)
def dull(at, f, level, length):
    return [tone(f, length, .7 * level, at, 6, wave='triangle', flt=flt('lowpass', 1100, .7, to=500, sweep=length * .5)), tone(f * 1.004, length * .9, .4 * level, at, 8), tone(f * 2.005, length * .5, .16 * level, at, 5), noise('bandpass', 700, 14, .3 * level, at, 1, 1)]
sound('defeat-b', dull(0, 392, .9, 300) + dull(210, 311.1, .95, 330) + dull(430, 261.6, 1, 620), GREAT, 1200, 1)
sound('defeat-c', [l for at, v, f in [(0, 1, 2100), (128, .62, 2350), (222, .45, 1950), (292, .34, 2250), (346, .27, 2050), (390, .21, 2300), (428, .16, 2000), (462, .12, 2200)] for l in [noise('bandpass', f, 9, v, at, .5, 2), tone(f * .37, 22, .4 * v, at, .5, wave='triangle')]]
      + [noise('bandpass', 1500, 190, .06, 200, 120, .8)], -30.0, 1200, 1)

run = [l for at, v, f in [(0, 1, 620), (178, .72, 540), (352, .47, 460), (524, .28, 390), (694, .15, 330)] for l in [noise('lowpass', f, 40, v, at, 2), tone(118, 42, .4 * v, at, 1.5, to=78), noise('bandpass', f * 3.2, 34, .35 * v, at + 5, 8, .7)]]
sound('flight-a', run, -30.0, 900, 1)
sound('flight-b', [noise('bandpass', 480, 220, 1, 0, 170, .9, to=1500, sweep=260), noise('bandpass', 1500, 260, .45, 190, 110, .8, to=600, sweep=300)], -31.0, 900, 1)
flicks = [noise('bandpass', 2100 + 230 * i, 20, (1 - .085 * i), round(sum(52 - 3.5 * j for j in range(i))), 7, .9) for i in range(10)]
sound('flight-c', flicks + [noise('lowpass', 800, 36, .5, 400, 3)], -31.0, 900, 1)

# ---------- The elements' reactions ----------
R = dict(pitch=(.97, 1.03))
sound('reaction-resonance-a', [noise('bandpass', 2400, 6, .5, 0, .5, 1.5), tone(880, 400, .5, 0, 3), tone(887, 400, .45, 0, 3), tone(1766, 220, .14, 0, 3), tone(2655, 120, .08, 0, 2)], BLOW, 480, 2, **R)
sound('reaction-resonance-b', [l for at, f, v in [(0, 620, .7), (62, 835, .85), (124, 1125, 1)] for l in [noise('bandpass', f * 3, 6, .7 * v, at, .5, 1.5), tone(f, 46 + 40 * (at == 124), .55 * v, at, 1, wave='triangle')]], BLOW, 300, 2, **R)
sound('reaction-melt-a', [noise('highpass', 3000, 6, 1, 0, .5, 0), noise('bandpass', 1700, 9, .7, 0, .5, 1.5)] + pings(12, 4, 12, 70, 2600, 5200, .3, 16, 34) + [noise('bandpass', 5200, 250, .6, 40, 45, .7, to=1500, sweep=260)], BLOW, 420, 2, **R)
sound('reaction-melt-b', [l for at, f, v in [(0, 980, 1), (74, 1240, .8), (133, 860, .9), (205, 1100, .6), (262, 1390, .4)] for l in [tone(f, 34, .55 * v, at, 2, to=f * 1.7, sweep=24), noise('bandpass', f * 2.4, 6, .2 * v, at, .5, 1.5)]] + [noise('bandpass', 3400, 210, .22, 0, 60, .7, to=1900)], BLOW, 420, 2, **R)
sound('reaction-steam-a', [noise('highpass', 2600, 330, .55, 0, 14, 0), noise('bandpass', 1300, 170, .6, 0, 20, .8, to=2400, sweep=140)], BLOW, 480, 2, **R)
sound('reaction-steam-b', [noise('bandpass', 1900, 88, 1, 0, 22, .7, to=900), noise('highpass', 4200, 60, .3, 0, 14, 0), noise('bandpass', 1600, 125, .75, 165, 24, .7, to=700), noise('highpass', 4200, 80, .2, 165, 14, 0)], BLOW, 480, 2, **R)
sound('reaction-topple-a', thud(98, 44, 170, 1, 0, 1.5, 520, 1) + [noise('bandpass', 1200, 22, .8, 0, .5, .8)] + grains(41, 10, 85, 345, 2600, 1100, 2.1, 10, 3, .35), BLOW, 480, 2, **R)
sound('reaction-topple-b', [noise('bandpass', 1500, 13, 1.2, 0, .5, 1), noise('highpass', 3500, 6, .6, 0, .5, 0), noise('bandpass', 1900, 9, .7, 52, .5, 1.4), noise('lowpass', 190, 300, 1.6, 10, 30, 1.5), noise('bandpass', 480, 200, .5, 20, 25, 1)], BLOW, 480, 2, **R)
sound('reaction-wildfire-a', [noise('bandpass', 340, 200, 1, 0, 130, .8, to=1300, sweep=230), noise('lowpass', 260, 200, .6, 40, 90)] + grains(51, 11, 50, 340, 1800, 4600, .75, 6, 2.5, .6), BLOW, 480, 2, **R)
sound('reaction-wildfire-b', [noise('bandpass', 1500, 105, .8, 0, 75, 1, to=3700, sweep=130)] + pings(52, 12, 70, 330, 2400, 6400, .28, 7, 16, .4, .8) + grains(53, 8, 80, 300, 3000, 6000, .6, 4, 2, .5), BLOW, 480, 2, **R)
sound('reaction-electrocute-a', [tone(118, 150, .9, 0, 2, to=104, wave='sawtooth', flt=flt('bandpass', 2900, .8)), tone(236, 90, .3, 0, 2, wave='square', flt=flt('highpass', 1500, .7))] + grains(61, 10, 0, 215, 3000, 6500, 1.1, 3.5, 1.2, .5), BLOW, 400, 2, **R)
sound('reaction-electrocute-b', [noise('highpass', 1900, 8, 1.3, 0, .5, 0), noise('bandpass', 850, 24, .9, 0, .5, .8), noise('bandpass', 3000, 40, .4, 4, 1, .8, to=1200), tone(100, 230, .35, 14, 6, wave='square', flt=flt('bandpass', 700, 1.2, to=420))], BLOW, 400, 2, **R)
sound('reaction-flash-freeze-a', pings(71, 15, 0, 225, 1700, 7600, .36, 18, 40, 1.1, .85, climb=True) + [noise('highpass', 5200, 70, .22, 0, 120, 0), noise('bandpass', 2100, 8, .7, 0, .5, 1.5)], BLOW, 400, 2, **R)
sound('reaction-flash-freeze-b', [noise('bandpass', 1800, 13, 1, 0, .5, 1), tone(905, 22, .4, 0, .5, to=620, wave='triangle'), tone(150, 90, .8, 38, 22, to=246, sweep=95, wave='sawtooth', flt=flt('bandpass', 2300, 4, to=3000, sweep=95)),
                                  noise('bandpass', 2500, 10, 1.1, 156, .5, 1.2), noise('highpass', 4500, 6, .5, 156, .5, 0), tone(1240, 26, .3, 156, .5, to=900, wave='triangle')], BLOW, 400, 2, **R)
sound('reaction-purify-a', [noise('highpass', 5000, 3, .25, 0, .5, 0), tone(1568, 420, .45, 0, 1), tone(1575, 420, .2, 0, 1), tone(3140, 230, .16, 0, 1), tone(4710, 130, .08, 0, 1), noise('bandpass', 2800, 170, .16, 20, 110, .8)], BLOW, 500, 2, **R)
sound('reaction-purify-b', [tone(784, 330, .45, 0, 14), tone(1568, 170, .1, 0, 14), tone(1174.7, 330, .42, 95, 14), tone(2349, 170, .1, 95, 14), noise('bandpass', 3600, 200, .1, 0, 90, .8)], BLOW, 500, 2, **R)
sound('reaction-devour-a', [noise('bandpass', 2300, 14, 1, 0, 265, 1, to=420, sweep=265), tone(310, 16, .55, 0, 262, to=78, sweep=265), tone(930, 14, .2, 0, 255, to=240, sweep=265), tone(92, 62, .6, 280, 2, to=50), noise('lowpass', 420, 32, .5, 280, 2), noise('bandpass', 700, 30, .6, 280, 2, .8)], BLOW, 420, 2, **R)
sound('reaction-devour-b', [l for at, v in [(0, .8), (128, 1)] for l in [noise('bandpass', 1350, 12, 1.1 * v, at, .5, 1.5), tone(305, 34, .7 * v, at, .5, to=180, wave='triangle'), noise('lowpass', 620, 28, .8 * v, at, 1), noise('bandpass', 3200, 5, .5 * v, at, .5, 2)]], BLOW, 420, 2, **R)
sound('reaction-overgrowth-a', [tone(54, 200, 1.1, 0, 60, to=90, sweep=220, wave='sawtooth', flt=flt('bandpass', 700, 3.5, to=1200, sweep=220)), noise('lowpass', 420, 190, .6, 0, 50)] + grains(81, 9, 30, 300, 900, 2300, .7, 9, 2.5, .8), BLOW, 450, 2, **R)
sound('reaction-overgrowth-b', [noise('bandpass', 3700, 115, .6, 0, 100, .6, to=2600)] + grains(82, 12, 15, 225, 2600, 5200, .6, 7, 2, 1) + [noise('highpass', 2500, 6, 1.2, 238, .5, 0), tone(1320, 14, .5, 238, .5, to=1000, wave='triangle'), noise('bandpass', 1500, 9, .7, 238, .5, 1.5)], BLOW, 450, 2, **R)
beats = [l for at, v in [(0, .75), (172, .85), (292, .95), (372, 1.1)] for l in [tone(125, 62, .75 * v, at, 3, to=66), noise('lowpass', 560, 30, .5 * v, at, 3), noise('bandpass', 620, 36, .7 * v, at, 3, .9), tone(330, 38, .3 * v, at, 3, to=190)]]
sound('reaction-exsanguinate-a', beats, BLOW, 520, 2, **R)
sound('reaction-exsanguinate-b', [noise('bandpass', 1100, 230, .9, 0, 110, 1.3, to=380, sweep=300), tone(230, 230, .5, 0, 95, to=96, sweep=300)], BLOW, 520, 2, **R)
sound('reaction-blood-harvest-a', [noise('bandpass', 700, 80, 1.2, 0, 120, 1.4, to=2300, sweep=160), noise('lowpass', 420, 70, .5, 10, 100), tone(2460, 220, .2, 112, 3), tone(3890, 150, .11, 112, 3)] + grains(91, 9, 105, 285, 1500, 3000, .9, 9, 2.5, .5), BLOW, 520, 2, **R)
sound('reaction-blood-harvest-b', [l for at, v, d in [(0, .6, 110), (185, 1, 190)] for l in [tone(112, d, .7 * v, at, 70, to=126, sweep=90), tone(224, d, .55 * v, at, 65, to=252, sweep=90), tone(336, d * .8, .48 * v, at, 65, to=378, sweep=90), tone(448, d * .7, .34 * v, at, 60, to=504, sweep=90),
      tone(672, d * .5, .16 * v, at, 60, to=756, sweep=90), noise('lowpass', 700, d * .5, .3 * v, at, 60)]], BLOW, 520, 2, **R)

TYPES = {"audio.effect": 1, "audio.effect-layer": 1, "audio.effect-filter": 1, "audio.effect-range": 1}
def write(name, level, folders=('neutral',)):
    layers, _, limit, voices, pitch, volume = S[name]
    ends = max(l['delay'] + l['attack'] + l['length'] for l in layers) * 1000 + 50
    assert ends <= limit, (name, ends)
    for folder in folders:
        d = {'$types': TYPES, 'layers': layers, 'level': level, 'maxVoices': voices}
        if folder == 'candidates':
            if pitch: d['pitch'] = dict(min=pitch[0], max=pitch[1])
            if volume: d['volume'] = dict(min=volume[0], max=volume[1])
        json.dump(d, open(f'{ROOT}/{folder}/{name}.json', 'w'), indent=1)

def render(folder):
    subprocess.run(['dotnet', ROOT + '/render/bin/Release/net10.0/AudioBenchmark.dll', f'{ROOT}/{folder}', f'{ROOT}/{folder}-r'], check=True, stdout=subprocess.DEVNULL)

if __name__ == '__main__':
    for folder in ('neutral', 'candidates'):
        for f in (folder, folder + '-r'):
            os.makedirs(f'{ROOT}/{f}', exist_ok=True)
            for old in os.listdir(f'{ROOT}/{f}'): os.remove(f'{ROOT}/{f}/{old}')
    levels = {n: 0.3 for n in S}
    for _ in range(3):
        for n in S: write(n, levels[n])
        render('neutral')
        for n in S:
            r = measure.measure(measure.load(f'{ROOT}/neutral-r/{n}.f32'))
            levels[n] = round(levels[n] * 10 ** (min(S[n][1] - r['mean'], PEAK - r['peak']) / 20), 4)
    for n in S: write(n, levels[n], ('neutral', 'candidates'))
    render('neutral'); render('candidates')
    print(len(S), 'candidates of', len({n[:-2] for n in S}), 'sounds')
