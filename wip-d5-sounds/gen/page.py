"""The page to hear the candidates on: ../battle-sounds.html, one file."""
import base64, json, os, sys, numpy as np, measure, phone
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + '/'
LOUDER = 10                      # dB over the game's first start (effects 60 %, master 100 %), the same for all
GAIN = .6 * 10 ** (LOUDER / 20)
clips = {}
def clip(key, path):
    m = measure.load(R + path)[0] * GAIN
    assert np.abs(m).max() < .99, (key, np.abs(m).max())
    # past its end there is nothing to send
    last = np.nonzero(np.abs(m) > 1e-4)[0][-1]; m = m[:last + 480]
    n = 44; e = np.array([np.sqrt((c * c).mean()) for c in np.array_split(m, n)]); e = np.maximum(0, 1 + 20 * np.log10(e / e.max() + 1e-9) / 36)
    clips[key] = dict(pcm=base64.b64encode(np.round(m * 32767).astype('<i2').tobytes()).decode(), bars=[round(float(x), 2) for x in e], peak=float(np.abs(m).max()))
    return key

today = [('ui-press', 'A button pressed'), ('ui-refused', 'Refused'), ('item-forged', 'One hammer strike (Dev Mode’s forge)')]
AGAIN = 'Eight in a row'
groups = [
 ('Blows', 'What strikes decides the sound, whoever strikes with it. A blow is about 3 dB louder than the interface: louder than a button, still softer than the music.', [
  ('hit-blade', 'A blade hits', 'Swords, daggers, axes, claws.', ['A cut through cloth and mail: a slash with a short ring', 'Steel on steel: a bright, clear clang', 'A tear through paper with a thud under it'], AGAIN),
  ('hit-blunt', 'Something blunt hits', 'Maces, clubs, hammers, flails, staffs, wands, ram’s horns.', ['A heavy thump with a little wood in it', 'A dull crunch: mail driven into padding', 'A hollow knock, wood on wood'], AGAIN),
  ('hit-point', 'A point hits', 'Spears, lances, rapiers, antlers, arrows and bolts.', ['Pierced: a short puncture, and the point goes in', 'A dry thock, and the shaft quivers', 'A nib stabbed through paper: a small, sharp pop'], AGAIN),
  ('hit-fist', 'A fist hits', 'Bare hands.', ['A dull punch', 'A slap on leather', 'Two quick thuds, the fist and then the body'], AGAIN),
  ('critical-hit', 'A critical hit', 'Laid over the blow’s own sound, in the same moment. Heard here over your pick for 1.', ['A deep beat under the blow and a crack over it', 'Steel rings out bright for a quarter of a second', 'The sheet is torn through: a long rip over the blow'], None),
  ('miss', 'A miss', 'In place of the hit, for every weapon.', ['The weapon cuts the air: one dull whoosh', 'A quick, thin swish', 'A cloak flicked aside, and a soft step'], AGAIN),
  ('bow-release', 'A shot', 'A bow or crossbow lets go. The arrow’s hit follows about a third of a second later.', ['The string snaps, and the arrow hisses away', 'The deep twang of a long bow', 'A lock lets go: a click and a dry clack'], None)]),
 ('Guard, Evade, a fall', '', [
  ('guard', 'Guard', 'Somebody takes guard.', ['The shield comes up and the arm is braced: leather and wood', 'A short clank of metal', 'Leather creaks as the grip tightens'], None),
  ('evade', 'Evade', 'Somebody leaps back, ready to dodge.', ['A leap: cloth rushes, and a soft landing', 'Boots skid back over gravel', 'A page whisked aside: a quick, light flutter'], None),
  ('fall', 'Somebody falls', 'Hero or enemy, as the body reaches the ground.', ['Two soft thuds, knees and then body, and the cloth settles', 'One heavy fall, the gear clattering after it', 'A sheet of paper sinks down and settles'], None)]),
 ('Items and traps', '', [
  ('potion-drunk', 'A potion', 'Drunk, or handed to an ally.', ['Two gulps', 'The cork is pulled, and one gulp', 'The flask runs empty: quick rising glugs, and a touch of glass'], None),
  ('flask-broken', 'A poison', 'Any poison, flask or powder thrown at an enemy.', ['Glass shatters, and the shards tinkle down', 'An earthen pot bursts', 'Glass breaks, and what was in it hisses'], None),
  ('trap-laid', 'A trap laid', '', ['Wound up: four quiet clicks and a catch', 'Covered with leaves: two brushing strokes', 'A cord drawn tight until it creaks'], None),
  ('trap-sprung', 'A trap goes off', 'All eight kinds of trap.', ['An iron jaw snaps shut', 'A spring lets go: a whirring rattle', 'A rope whips, and a net drops'], None)]),
 ('The battle’s course', '', [
  ('battle-begun', 'The battle begins', 'It also stands for the first turn.', ['Two drum beats, the second heavier', 'Swords drawn on both sides: a long hiss of steel', 'A horn far off, one low call'], None),
  ('hero-turn', 'Your turn', 'As the banner shows, each time a hero’s turn begins. Heard often, so soft.', ['One soft stroke on a small drum', 'A quill tapped at the inkwell’s rim: a tiny ring', 'A banner snaps once in the wind'], None),
  ('step', 'A step', 'Two for each attack from near: one on the way in, one landing back. Very soft. “None” is a good answer too.', ['A soft boot on earth', 'A boot on gravel', 'A leather sole on boards'], AGAIN),
  ('meditate', 'Meditate', 'Somebody kneels, and the Mana comes back.', ['One slow breath, in and out', 'A small singing bowl, struck once', 'A drop falls into still water, and again, softer'], None),
  ('flight', 'You flee', 'The party runs. A try that fails has only the stumbling step.', ['Hurried steps, further and further away', 'One gust: the cloaks sweep away', 'The book’s pages riffled to the end'], None),
  ('victory', 'Victory', '', ['A short drum roll, a firm beat, and steel rings out', 'Four rising notes, plucked', 'The last line sealed: a page turned, and the seal’s thump'], None),
  ('defeat', 'Defeat', '', ['One deep drum beat, and once more, softer', 'Three falling notes, muffled', 'The quill falls from the hand and rolls to rest'], None)]),
 ('The twelve reactions', 'When a spell’s element meets another’s status. Two proposals each. You will hear them in the game only once there are spells (GM7).', [
  ('reaction-resonance', 'Resonance', 'Basic on somebody with other statuses: more damage for each.', ['A struck fork hums, two tones beating', 'Three quick ticks, climbing'], None),
  ('reaction-melt', 'Melt', 'Fire on ice.', ['Ice cracks, then hisses away', 'Drops falling fast from melting ice'], None),
  ('reaction-steam', 'Steam', 'Water on fire.', ['Quenched: one long hiss', 'Two puffs of steam'], None),
  ('reaction-topple', 'Topple', 'Earth on somebody off balance.', ['A boulder drops, and pebbles run after it', 'The ground cracks open and rumbles'], None),
  ('reaction-wildfire', 'Wildfire', 'Wind on fire: it spreads.', ['Flames leap over: a rising roar with crackles', 'First the gust, then sparks fly'], None),
  ('reaction-electrocute', 'Electrocute', 'Lightning on somebody soaked.', ['A dry, crackling buzz', 'One whip crack, humming after'], None),
  ('reaction-flash-freeze', 'Flash Freeze', 'Ice on somebody soaked.', ['Frost shoots across: a glassy crackle, climbing', 'Ice closes with two thick cracks'], None),
  ('reaction-purify', 'Purify', 'Holy on a curse.', ['One small, clear bell', 'Two notes opening, one after the other'], None),
  ('reaction-devour', 'Devour', 'Dark on somebody exposed.', ['The air is sucked in and gone', 'Two bites, snap and snap'], None),
  ('reaction-overgrowth', 'Overgrowth', 'Nature on cracked armour: roots hold the target.', ['Roots creak up out of the earth', 'Leaves shoot up, and a twig snaps'], None),
  ('reaction-exsanguinate', 'Exsanguinate', 'Death on somebody bleeding: all of it at once.', ['Four dull beats, faster and faster', 'A long, low sigh, falling'], None),
  ('reaction-blood-harvest', 'Blood Harvest', 'Blood on somebody withered: the caster heals.', ['A scythe sweeps through dry stalks', 'Two warm pulses, the second stronger'], None)]),
]
def button(key, big, text, note='', extra=''):
    c = clips[key]; bars = ''.join(f'<rect x="{i * 3}" y="{(1 - b) * 12:.1f}" width="2" height="{max(1, b * 24):.1f}" rx="1"/>' for i, b in enumerate(c['bars']))
    return (f'<button type="button" class="play" data-play="{key}"{extra}><span class="big">{big}</span><span class="words">{text}{note}</span>'
            f'<svg viewBox="0 0 132 24" preserveAspectRatio="none" aria-hidden="true">{bars}</svg></button>')
body = '<section aria-labelledby="t0"><h3 id="t0">To compare: three sounds of today’s game</h3><div class="today">' + ''.join(button(clip(n, f'today-r/{n}.f32'), '▶', t) for n, t in today) + '</div></section>'
patches, names, lows, number = {}, [], [], 0
for title, about, sounds in groups:
    body += f'<h2>{title}</h2>' + (f'<p class="when">{about}</p>' if about else '')
    for name, heading, when, texts, run in sounds:
        number += 1; names.append(name)
        body += f'<section aria-labelledby="t{number}" data-sound="{name}"><h3 id="t{number}"><b>{number}</b> {heading}</h3>' + (f'<p class="when">{when}</p>' if when else '')
        letters = 'abc'[:len(texts)]
        for letter, text in zip(letters, texts):
            key = clip(f'{name}-{letter}', f'neutral-r/{name}-{letter}.f32'); patches[key] = json.load(open(R + f'candidates/{key}.json'))
            m = measure.load(R + f'neutral-r/{key}.f32').mean(axis=0) * .6; r = measure.measure(measure.load(R + f'neutral-r/{key}.f32'))
            if phone.phone(m) - r['mean'] < -4: lows.append(f'{number}{letter.upper()}')
            body += button(key, letter.upper(), text, ' <em>recommended</em>' if letter == 'a' else '')
        if run:
            body += f'<div class="run"><span>{run}</span>' + ''.join(f'<button type="button" class="small" data-run="{name}-{l}" aria-label="{l.upper()}, {run.lower()}">{l.upper()}</button>' for l in letters) + '</div>'
        body += (f'<div class="pick" role="radiogroup" aria-label="Your pick for {number}"><span>Your pick</span>'
                 + ''.join(f'<label><input type="radio" name="{name}" value="{l}"{" checked" if l == "a" else ""}><span>{l.upper() if l != "none" else "none"}</span></label>' for l in [*letters, 'none']) + '</div></section>')
fight = json.load(open(R + 'gen/' + ('fight.json' if os.path.exists(R + 'gen/fight.json') else 'fight-draft.json')))
page = open(R + 'gen/page.html').read()
for mark, text in [('@@LOUDER@@', str(LOUDER)), ('@@COUNT@@', str(number)), ('@@LOWS@@', ', '.join(lows[:-1]) + ' and ' + lows[-1]), ('@@BODY@@', body), ('@@PATCHES@@', json.dumps(patches, separators=(',', ':'))),
                   ('@@CLIPS@@', json.dumps({k: v['pcm'] for k, v in clips.items()})), ('@@NAMES@@', json.dumps(names)), ('@@FIGHT@@', json.dumps(fight, separators=(',', ':')))]:
    assert mark in page, mark; page = page.replace(mark, text)
open(R + 'battle-sounds.html', 'w').write(page)
print(round(len(page.encode()) / 1e6, 2), 'MB,', len(clips), 'clips,', number, 'sounds; loudest', round(max(v['peak'] for v in clips.values()), 3), '; low:', ' '.join(lows))
