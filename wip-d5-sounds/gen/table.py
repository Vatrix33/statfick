"""The candidates' table for step.md, with the page's words."""
import json, re, measure, phone
R = '../'; page = open('page.py').read()
groups = eval(page[page.index('groups = [') + 9:page.index('\ndef button')], {'AGAIN': 0})
n = 0
for _, _, sounds in groups:
    for name, heading, when, texts, _ in sounds:
        n += 1
        for letter, text in zip('abc', texts):
            key = f'{name}-{letter}'; p = json.load(open(f'{R}candidates/{key}.json')); d = measure.load(f'{R}neutral-r/{key}.f32'); m = measure.measure(d); m['low'] = phone.low(d.mean(axis=0))
            ends = max(l.get('delay', 0) + l.get('attack', .002) + l['length'] + .05 for l in p['layers'])
            print(f"| {n}{letter} | `{key}` | {text[0].lower() + text[1:]} | {p['level']:.4f} | {len(p['layers'])} | {ends * 1000:.0f} ms | {m['peak']:.1f}, {m['mean']:.1f} dB | {m['low'] * 100:.0f} % |")
