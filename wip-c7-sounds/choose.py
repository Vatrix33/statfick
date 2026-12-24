#!/usr/bin/env python3
"""Puts the chosen sounds of GM6 step C7 into a checkout, and brings the tests that count them up to date. All six at once:

    choose.py <checkout>/engine coins=a item-reforged=a piece-laid=a ingredient-added=a potion-brewed=a shop-entered=a

Afterwards, by hand (each says why in step.md): make-music-data.sh, make-data-pack.sh, the tests once, make-audio-references.sh <the six>.
A candidate changed after the user's word ("like B but softer") is changed in candidates/<sound>-<letter>.json first."""
import os, re, sys
here = os.path.dirname(os.path.abspath(__file__))
engine, picks = sys.argv[1], dict(a.split('=') for a in sys.argv[2:])
order = ['coins', 'piece-laid', 'item-reforged', 'ingredient-added', 'potion-brewed', 'shop-entered']
assert sorted(picks) == sorted(order), 'name all six: ' + ' '.join(order)
sources = {n: open(f'{here}/candidates/{n}-{picks[n]}.json', newline='').read() for n in order}
edits = {}
def sub(file, old, new, count=1):
    path = f'{engine}/{file}'; text = edits.get(path) or open(path).read()
    assert text.count(old) == count, (file, text.count(old), old)
    edits[path] = text.replace(old, new)
names = 'Game/Statventure.Game/Sounds/SoundNames.cs'
sub(names, """are asked for by the shops' windows but have no patches until the user has
/// chosen them by ear: until then they are skipped as any name without one.""", """are asked for by the shops' windows.""")
sub(names, "The twenty that have patches: GM1's eight in its design's order, GM2's seven in Q38's, then GM3's five.", "All twenty-six: GM1's eight in its design's order, GM2's seven in Q38's, GM3's five, then GM6's six.")
sub(names, '.. Hero, .. Gear];', '.. Hero, .. Gear, .. Towns];')
t = 'Tests/Statventure.Game.Tests/'
sub(t + 'Sounds/SoundNamesTests.cs', "C7; Docs/Game/Towns.md), which have no patches yet.", "C7; Docs/Game/Towns.md).")
sub(t + 'Sounds/SoundNamesTests.cs', "All that have patches: GM1's eight in its design's order, then GM2's seven, then GM3's five; no name twice. GM6's six come when the user has chosen them.", "All of them: GM1's eight in its design's order, then GM2's seven, GM3's five and GM6's six; no name twice.")
sub(t + 'Sounds/SoundNamesTests.cs', 'void AllIsTheTwenty()', 'void AllIsTheTwentySix()')
quoted = ', '.join(f'"{n}"' for n in order)
sub(t + 'Sounds/SoundNamesTests.cs', '"item-unequipped", "item-forged"],\n            SoundNames.All', f'"item-unequipped", "item-forged",\n             {quoted}],\n            SoundNames.All')
path = f'{engine}/{t}Ui/GameSoundsTests.cs'; text = open(path).read()
text, n = re.subn(r"    /// <summary>Until the user has chosen them, GM6's six.*?\n    }\n\n", '', text, flags=re.S); assert n == 1
edits[path] = text
a = 'Tests/Statventure.Tests/Audio/'
sub(a + 'TestMusic.cs', '"item-unequipped", "item-forged"];', f'"item-unequipped", "item-forged",\n        {quoted}];')
sub(a + 'TestMusic.cs', "then GM3's five (Q151–Q155) in theirs (the game", "then GM3's five (Q151–Q155) and GM6's six (step C7) in theirs (the game")
sub(a + 'TestMusic.cs', """GM2's seven keep it).</summary>
    public const double MaxSeconds = 0.3;""", """GM2's seven keep it), the brew as long as the pot bubbles (GM6 step C7).</summary>
    public static double MaxSeconds(string name) => name == "potion-brewed" ? 1.2 : 0.3;""")
g = a + 'GameSoundsTests.cs'
sub(g, '0, GameSounds.MaxSeconds);', '0, GameSounds.MaxSeconds(name));')
sub(g, '(int)(GameSounds.MaxSeconds * Rate);', '(int)(GameSounds.MaxSeconds(name) * Rate);')
sub(g, 'frame < Rate / 2;', 'frame < end + Rate / 5;')
sub(g, 'are the twenty,', 'are the twenty-six,', 2)
sub(g, 'layers all stop within 0.3 s (', 'layers all stop within 0.3 s, the brew\'s within 1.2 (')
sub(g, 'is over (its last sample, its voice released) within 0.3 s.', 'is over (its last sample, its voice released) within 0.3 s, the brew within 1.2.')
sub(g, "works\", step 17): their sources", "works\", step 17), GM6 step C7's six for the towns (Docs/Game/Towns.md): their sources")
f = a + 'EffectFixtures.cs'
sub(f, '0.35 s, past the\n    /// 0.3 s each may last.', '0.05 s past the\n    /// 0.3 s each may last (the brew 1.2 s).')
sub(f, 'return F(name, 2, Rate * 35 / 100, Rate,', 'return F(name, 2, (int)Math.Round(Rate * (GameSounds.MaxSeconds(name) + 0.05)), Rate,')
m = a + 'MusicLibraryTests.cs'
sub(m, "the game's 20 sound effects (GM1 step 4's 8, GM2 step 12's 7, GM3 step 17's 5;", "the game's 26 sound effects (GM1 step 4's 8, GM2 step 12's 7, GM3 step 17's 5, GM6 step C7's 6;")
sub(m, '55 + 34 + 21 + 7 + 1 + 20,', '55 + 34 + 21 + 7 + 1 + 26,')
k = a + 'AudioMarksTests.cs'
sub(k, "the game's 20 sound effects (GM1 step 4's eight, GM2 step 12's seven, GM3 step 17's five)", "the game's 26 sound effects (GM1 step 4's eight, GM2 step 12's seven, GM3 step 17's five, GM6 step C7's six)")
sub(k, 'Assert.Equal(138, pack', 'Assert.Equal(144, pack')
for path, text in edits.items(): open(path, 'w').write(text)
for name, text in sources.items(): open(f'{engine}/Assets/Audio/effects/{name}.json', 'w', newline='').write(text)
print(f'{len(sources)} patches, {len(edits)} files changed')
