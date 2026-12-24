#!/usr/bin/env python3
"""Puts the chosen sounds of GM5 step D5 into a checkout, and brings the tests that count them up to date. All thirty-three, as the page's answer says them:

    choose.py <checkout>/engine 1a 2c 3a 4a … 33a        ("17none" or "17 none": silent; "all=a" for the rest)

Works whether the towns' six (GM6 step C7) are in already or not. Afterwards choose.sh makes the packs, the renders and runs the tests.
A candidate changed after the user's word ("like 2b but softer") is changed in candidates/<sound>-<letter>.json first."""
import json, os, re, sys
here = os.path.dirname(os.path.abspath(__file__))
engine, words = sys.argv[1], ' '.join(sys.argv[2:]).lower()
reactions = ['resonance', 'melt', 'steam', 'topple', 'wildfire', 'electrocute', 'flash-freeze', 'purify', 'devour', 'overgrowth', 'exsanguinate', 'blood-harvest']
order = ['hit-blade', 'hit-blunt', 'hit-point', 'hit-fist', 'critical-hit', 'miss', 'bow-release', 'guard', 'evade', 'fall', 'potion-drunk', 'flask-broken', 'trap-laid', 'trap-sprung',
         'battle-begun', 'hero-turn', 'step', 'meditate', 'flight', 'victory', 'defeat', *('reaction-' + r for r in reactions)]
rest = re.search(r'all=([abc])', words); words = re.sub(r'all=[abc]', '', words)
picks = {}
for number, letter in re.findall(r'(\d+)\s*(none|[abc])\b', words):
    name = order[int(number) - 1]; assert name not in picks, f'{number} twice'; picks[name] = letter
if rest: picks = {n: picks.get(n, rest[1]) for n in order}
assert list(sorted(picks)) == sorted(order), 'missing: ' + ' '.join(str(i + 1) for i, n in enumerate(order) if n not in picks)
assert not re.sub(r'(\d+)\s*(none|[abc])\b', '', words).strip(), 'not understood: ' + words
silent, chosen = [n for n in order if picks[n] == 'none'], [n for n in order if picks[n] != 'none']
sources = {n: open(f'{here}/candidates/{n}-{picks[n]}.json', newline='').read() for n in chosen}
def ends(patch): return max(l.get('delay', 0) + l.get('attack', .002) + l['length'] + .05 for l in json.loads(patch)['layers'])
# The longest each may last: the shortest round time that holds what was chosen.
longest = {n: next(t for t in [.3, .4, .5, .6, .75, .9, 1.2] if ends(sources[n]) <= t + 1e-9) for n in chosen}
edits = {}
def text_of(file): path = f'{engine}/{file}'; return edits.get(path) or open(path).read()
def sub(file, old, new):
    text = text_of(file); assert text.count(old) == 1, (file, text.count(old), old)
    edits[f'{engine}/{file}'] = text.replace(old, new)
def resub(file, pattern, new, count=1):
    text, n = re.subn(pattern, new, text_of(file), flags=re.S); assert n == count, (file, n, pattern)
    edits[f'{engine}/{file}'] = text
quote = lambda names: ', '.join(f'"{n}"' for n in names)
def wrapped(names, indent):
    lines, line = [], ''
    for n in names:
        if len(line) > 130: lines.append(line.rstrip()); line = ''
        line += f'"{n}", '
    return (',\n' + indent).join(l.rstrip(', ') for l in [*lines, line] if l.strip())
towns = 'Towns];' in text_of('Game/Statventure.Game/Sounds/SoundNames.cs')
before, now = (26 if towns else 20), (26 if towns else 20) + len(chosen)
# ---------- The game ----------
names = 'Game/Statventure.Game/Sounds/SoundNames.cs'
resub(names, r"Their patches wait for the user's ear: until\s+(?:/// )?then the battle is silent\.", 'Chosen by the user by ear.')
sub(names, '.. Gear, .. Towns];' if towns else '.. Hero, .. Gear];', '.. Gear, .. Towns, .. Battle.Except(BattleSilent)];' if towns else '.. Hero, .. Gear, .. Battle.Except(BattleSilent)];')
sub(names, 'BattleSilent { get; } = [];', f'BattleSilent {{ get; }} = [{quote(silent)}];')
sub(names, 'the ones the user wants to be silent, and all of them until their patches are chosen.', 'the ones the user wants to be silent.')
# (Static properties are made in the order they are written: All reads Battle and BattleSilent, so it comes after them.)
text = text_of(names); m = re.search(r'    /// <summary>[^\n]*\n    public static IReadOnlyList<string> All \{[^\n]*\n\n', text); assert m, 'All'
line = re.sub(r'<summary>[^:]*:', '<summary>All of them:', m[0]).replace(', then GM', ', GM').replace(".</summary>", f", then GM5's {len(chosen)} for the battle.</summary>")
text = text.replace(m[0], ''); at = text.index("    /// <summary>Where a sound's patch is in the game's data.</summary>")
edits[f'{engine}/{names}'] = text[:at] + line + text[at:]
t = 'Tests/Statventure.Game.Tests/'
n = t + 'Sounds/SoundNamesTests.cs'
if silent: sub(n, 'Assert.Empty(SoundNames.BattleSilent);', f'Assert.Equal([{quote(silent)}], SoundNames.BattleSilent);')
sub(n, "They aren't among <see cref=\"SoundNames.All\"/> until their patches are chosen.", 'Those the user wants to hear are among <see cref="SoundNames.All"/>.')
sub(n, '(33, 0), (SoundNames.Battle.Distinct(StringComparer.Ordinal).Count(), SoundNames.Battle.Intersect(SoundNames.All).Count())', f'(33, {len(chosen)}), (SoundNames.Battle.Distinct(StringComparer.Ordinal).Count(), SoundNames.Battle.Intersect(SoundNames.All).Count())')
resub(n, r'(\],\n            SoundNames\.All\);)', lambda m: ',\n             ' + wrapped(chosen, '             ') + m[1])
resub(n, r'void AllIs\w+\(\)', 'void AllIsEverySound()')
# Without a patch the battle is silent: shown from now on on a game without them.
b = t + 'Screens/BattleSoundsTests.cs'
resub(b, r'    \[Fact\]\n    public void UntilTheirPatchesAreChosenABattleIsSilentAndNothingIsMissed\(\).*?\n    }\n', lambda m: '''    [Fact]
    public void ABattlePlaysItsPatches()
    {
        using var h = new GameUiHarness(1440, 960, sound: true);
        var log = GameTesting.CaptureLog(() =>
        {
            foreach (var name in SoundNames.Battle.Except(SoundNames.BattleSilent))
                h.Ui.SoundNow(name, .8);
        });
        Assert.Equal(SoundNames.Battle.Except(SoundNames.BattleSilent), h.Sounds);
        Assert.DoesNotContain(log, line => line.Contains("[Ui] sound"));
        // And a battle asks for them.
        h.Sounds.Clear();
        using var s = new BattleScenes(h, played: true);
        s.Open(s.Hero(strength: 60));
        s.Fight([Enemy(1, "Bandit", vitality: 200)]);
        s.Until("player");
        h.Wait(1);
        Assert.Contains(h.Sounds, sound => SoundNames.Battle.Contains(sound));
    }
''')
sub(b, 'The patches wait for the user\'s ear, so\n/// without them the battle goes on silent.', 'Its patches are the\n/// user\'s choice.')
# ---------- The engine's tests ----------
a = 'Tests/Statventure.Tests/Audio/'
m = a + 'TestMusic.cs'
resub(m, r'("item-forged"(?:,\n        "coins"[^\]]*)?)\];', lambda x: x[1] + ',\n        ' + wrapped(chosen, '        ') + '];')
cases = ''.join(f'\n        {" or ".join(quote([n]) for n in longest if longest[n] == s)} => {s},' for s in sorted({v for v in longest.values() if v > .3}))
if towns:
    resub(m, r'MaxSeconds\(string name\) => name == "potion-brewed" \? 1\.2 : 0\.3;', lambda x: f'MaxSeconds(string name) => name switch\n    {{\n        "potion-brewed" => 1.2,{cases}\n        _ => 0.3,\n    }};')
else:
    resub(m, r'public const double MaxSeconds = 0\.3;', lambda x: f'public static double MaxSeconds(string name) => name switch\n    {{{cases}\n        _ => 0.3,\n    }};')
    g = a + 'GameSoundsTests.cs'
    sub(g, '0, GameSounds.MaxSeconds);', '0, GameSounds.MaxSeconds(name));')
    sub(g, '(int)(GameSounds.MaxSeconds * Rate);', '(int)(GameSounds.MaxSeconds(name) * Rate);')
    sub(g, 'frame < Rate / 2;', 'frame < end + Rate / 5;')
    sub(a + 'EffectFixtures.cs', 'return F(name, 2, Rate * 35 / 100, Rate,', 'return F(name, 2, (int)Math.Round(Rate * (GameSounds.MaxSeconds(name) + 0.05)), Rate,')
    sub(a + 'EffectFixtures.cs', '0.35 s, past the\n    /// 0.3 s each may last.', '0.05 s past the\n    /// time each may last.')
g = a + 'GameSoundsTests.cs'
resub(g, r'are the (?:twenty-six|twenty),', "are the game's,", 2)
sub(g, 'for GM2\'s and GM3\'s)', 'for GM2\'s and GM3\'s; some of the battle\'s take longer, GameSounds.MaxSeconds)') if "for GM2's and GM3's)" in text_of(g) else None
l = a + 'MusicLibraryTests.cs'
sub(l, f"the game's {before} sound effects", f"the game's {now} sound effects"); sub(l, f'+ 1 + {before},', f'+ 1 + {now},')
k = a + 'AudioMarksTests.cs'
sub(k, f"the game's {before} sound effects", f"the game's {now} sound effects"); sub(k, f'Assert.Equal({118 + before}, pack', f'Assert.Equal({118 + now}, pack')
for path, text in edits.items(): open(path, 'w').write(text)
for name, text in sources.items(): open(f'{engine}/Assets/Audio/effects/{name}.json', 'w', newline='').write(text)
open(here + '/chosen.txt', 'w').write(' '.join(chosen) + '\n')
print(f'{len(sources)} patches, {len(silent)} silent, {len(edits)} files changed; {before} -> {now} sounds')
