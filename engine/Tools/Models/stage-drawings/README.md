# The stage's drawings

What the battle's stage shows of blows, statuses, reactions, traps and spells is drawn by script: flat shapes with an ink line, three or four pictures one after another (GM5-105). No library is needed, only Python.

| File | What it makes |
| --- | --- |
| `draw.py` | the game's drawings, `Assets/Data/data/battle/stage-drawings/` (`Docs/Game/Combat.md`, steps D1 and D2). The entries that show them (`stage-effects/`) are written by hand |
| `spells.py` | how spells look, drawings and entries (`Docs/Game/Magic.md`, steps D1 and D2): writes and checks them. **Samples:** they lie in `samples/`, not in the game |
| `pattern.py` | what all elements share: the pen, the drawings made of an element's tooth and bit, every moment |
| `fire.py`, `basic.py`, `water.py`, `earth.py`, `wind.py` | an element each: its table and its own drawings |

```
draw.py             writes the drawings        draw.py --check      says which file isn't what it draws
spells.py           writes samples/            spells.py --check    the same, and what couldn't be seen well
                                               spells.py --times    until when each moment is seen
```

## The spells' samples

`samples/` is laid out as the game's data is, so it lies over it exactly as a mod's folder does. Once the looks are chosen, `FOLDER` in `spells.py` becomes the game's folder, and `samples/` goes.

- `data/battle/stage-drawings/<element>-*.json`: the drawings.
- `data/battle/stage-effects/`: one entry a moment, named `<moment>-<element>-<kind>[-many][-high]`. The moments: `cast` (the caster), `flies` (the way to one enemy, or along the ground to each), `falls`
  (from above on each), `impact` (whoever is struck, helped or called), `miss`. The game is to look for the particular name first and take the next plainer one where there is none.
- `data/battle/stage-effects-other/`: the other way of a moment, for the questions asked.

**`--check`** also says: an outline that goes over itself, comes straight back from a corner (the game's filling can stick there, and a great part of it stays empty or is filled over) or leaves its square of 100, an empty
picture, a colour that is missing or too many, a drawing that isn't there or that nothing shows, a drawing's name the game has already, a moment that is seen longer than 1.05 s, a flight that is gone before the longest way ends, a name that is no moment's. And:

- a moment that is missing (`MOMENTS`: an element has all 24; one whose harm comes from the sky or out of the ground will need a shorter list),
- what the ground cuts off: a standing part whose lowest corner is more than 3 cm under the ground at any time it is seen,
- what hides chest and face longer than a seventh of a second, all parts before the body together,
- a call's gate that is open longer than 0.72 s: the newcomer stands then and the next beat begins,
- a throw, a flight and a hit at one enemy that don't fit each other: the flight begins more than 5 cm behind the ball in the hand, it lies over whoever throws it, its core passes the body, or the hit's first picture is
  lower than what came,
- something about as bright as the number right behind it for longer than 0.06 s (a hit's is white, a help's a light green; the shells of Basic's and Water's strong helps are let off: an even field all about it),
- a knot of ink: what stands before the legs has an ink line and is less than 6 cm thick, or a picture has more than two outlines under 2 cm, which are line alone (a small sign's strokes),
- drops of a burst that fly tail first,
- something bright that has neither an ink line nor something dark of its own round it (of an element without ink lines: Wind),
- a round torn in two: its lines run from behind the body to before it, and the two drawings don't lie in the same place, as large and at the same time, or the lines before it have none behind it to go on from,
- a strong spell without its light or a weak one with one, a light that sinks between the hand and the hit or before the next spell's comes, a light that leaps, at one enemy or at eight,
- lights of two elements that can't be told apart on the stage, by whoever doesn't tell red from green either: less than 8 in Lab by day, on the ground, in the sky or where the two meet, or less than 5 by night. (A
  help's light is held to the ground and the sky by day alone.)
- a strong spell at all that covers no more of the stage than the weak one (1.1 times as much at its largest, 1.3 times in all),
- what missed in a drawing of its own (`…-past`) and doesn't go on where what flew ends, as large,
- of an element of stone (`heavy=True`: Earth): a stone that is gone while it still stands higher than 42 cm, or while more than half a square metre of it still lies there, one that shrinks as it flies, one that hangs in the air, a crack in the middle of a stone that begins at none
  of its edges,
- of an element of lines (`ink=False`: Wind): a line before the face as a strong one arrives or strikes, and a weak one that is at once 1.4 times as high as it came.

**The films:** `BattleLooksFilms.Spells` in `Tests/Statventure.Game.Tests` plays the samples on the game's own stage with a made-up cast. `STATVENTURE_BATTLE_LOOKS=<folder>`, `STATVENTURE_BATTLE_LOOKS_ONLY=<pattern of
names>` ("." for all), `STATVENTURE_BATTLE_LOOKS_STEP=3` for a quick look at twenty pictures a second. They come as PNGs, a folder a film, with `times.txt`: when what happens. The samples are read from this folder:
a change needs no build.

## Drawing another element

An element is a file of its own (`basic.py`, `water.py`, `earth.py` and `wind.py` are the examples) with three things, and its name in `ELEMENTS` in `spells.py`, in `SpellElements` in the films and in the films' list of what it must stand apart from.

1. **Its letters,** three functions that everything shared is made of. `tooth(x, y, long, wide, angle, curl)`: what stands on its rings, its foot at x, y, upward. `bit(x, y, r)`: its small light. `wheel(count, inner,
   outer, curl, turn, uneven, middle, squeeze)`: a round of teeth in one outline. From them `pattern.drawings()` makes the caster's ring and what stands on it, what gathers before the fist, the ring and the flash of a hit, what
   stands before the legs, what is left of a miss, the lamp and the lights of a help, the hoop and the gate of a call, the round behind a great newcomer. An element with no teeth (Wind: all of it is lines) has none of the three
   and draws every part itself.
2. **Its nine own drawings,** `own()`, by their part in the pattern: `bolt` (weak, flies), `great` and `breaks` (strong, flies, and how it bursts), `run` (along the ground at all), `low` and `high` (the hit, weak: it has a
   direction; and strong), `surge` (stands up at each), `curtain` and `curtain-behind` (round a gate), `strong-help`. More where they differ: `falls` (else `great` falls at all), `fallen` (its hit; else `high`), `thrown`
   (what is thrown to the ground; else `bolt`), `streaks` (before the legs as it runs through, weak at all; else `tongues`), and `high-before`, `fallen-before`, `strong-help-before`: what of that drawing passes before the
   body, in the same place and size (for the first two else `tongues`). And `bolt-past`, `great-past`, `run-past`: what it does where it misses, in the place of `out`. It takes over 0.04 s after the miss began, and all of its
   way on is in the pictures, on a sheet larger than what flew (`on_sheet()`; the table says how large and how far off: `sheet`, `off`). Earth has all three: its rock lands, its slab topples behind the target. A shared part can be drawn anew by the same way: put it into what `own()` returns (Basic has its own `gather`, `tongues`, `gate`, `hoop` and `fingers`;
   Water has all but the caster's ring and what runs out over the ground, Earth all of them).
3. **Its table,** an `Element`: three colours for harm and three for help (`deep`, `main`, `light`; Earth has a fourth, its `dust`: a drawing names the ones it has), what the struck lean toward, the depth of the gate, the sparks, and the light (GM7-56): the colour of the sky above and of the
   ground, the sky's where they meet, how far they turn; for harm and for help. `ink=False`: no ink line round anything of it; `glints=None`: it throws no sparks. `called` gives the parts the names their files have. `measures` says what differs from Fire's sizes, times and places, by the part, or for one
   moment alone (`bolt-thrown`, `ring-high`, `ring-beside`, `tongues-many`, `tongues-beside` (`None`: a miss at all has none), `out-beside`, `breaks` and `breaks-many` (`None`: nothing bursts at the chest), `dust` (`None`: no smoke of the pattern's where it misses), `fallen`, `great-down` or `falls-down`): `by` for "so much larger", or `every`, `place`, `foot`, `ink`, `angle`,
   `grows`, `rounds`, `moves` in the place of Fire's. For what flies: `size`, `grown`, `held` (the X of the drawing that stays in its place on the way: the tip, the core), `begins`, `slows`, `on` for how it goes on when it
   misses and `falls` for how fast it falls the while. With `stands` (how far its foot is below its middle) it comes along the ground as Earth's slab does: it grows and shrinks from its foot, whoever casts it throws to the
   ground first, and the stage must keep it upright. With `joined` the two halves of a round (`rim`, `curtain`) are drawn as high as each other: lines that run from the one into the other. `candles-high: None`: the strong help has
   no small ones at the feet. (`out-beside` has only `at` and `by`.)

`pattern.moments()` makes the 24 entries from it, with Fire's times. Draw, run `spells.py` and `spells.py --check`, then look at the films `<element>-…`: every rule below was a mistake first.

- X points to whoever did it, Y down in a drawing and up in an entry. An entry's places are metres of an average man, from the feet.
- A figure hides what is behind it: a burst lies behind (`z` below 0) and is larger than the body, before it is only what stays below the chest or is gone in a seventh of a second.
- The camera looks down by 16 degrees, so what lies behind the body meets the ground higher up on the picture, and the ground hides what is below in a straight cut. `stood()` gives the height at which a drawing's
  foot just stands there; `--check` says what is still cut.
- What flies is placed by its head (`headed()`), not by its middle: it comes from the hand, and it ends at the chest, not behind it. The hit's first picture is as large as what arrived.
- What will miss goes past its target from the first, not into it. `BESIDE` says how far, the same numbers as `CastTimes` in the films; `goes_on()` takes the drawing over in the same place and size.
- The ink line is equally thick on small drawings. What is smaller than a third of a metre has `ink: false` and a dark edge of its own, or is of one colour.
- Small teeth on a ring that lies, each with its rim, are a wreath of black hooks: such a ring has a wavy edge, or no ink line.
- Smoke is pale, its shade only below, its bumps of unlike size. Small, dark and with a rim all round it was a stone.
- Teeth of one length, evenly round, are a flower or a cogwheel: shards want unlike lengths, and one light and one dark face.
- A sky that turns to a colour takes the paler tones away from what stands before it: an element in the sky's own colour needs its dark tone outside, or its light darker than the sky.
- Signs and strokes are looked at as small as on a phone, and from both sides: an N, an X, a Y or a 7 over somebody's head is read, beside the number most of all. Of a few strokes nearly everything is a letter
  somewhere: Basic's signs are stones joined by lines, and were laid beside a font that has nearly all of them. A small one is three stones in one outline: with all its lines it was a knot, and its stones alone were dice.
- White shards that point up or stand on a ring are ice, whatever else they are blue of. Broken things lie anyhow, dark outside, and show what they were pieces of.
- A plate that stands whole behind somebody is a shield that guards them. What strikes breaks in its second picture, and the pieces fly on.
- What stands open like a gate, with pointed strokes in it, is a gate hung with icicles: a bell of water has a body, and what runs down it has round ends.
- A drop flies with its round end ahead and its tip behind (`thrown()` in `water.py`). Whatever goes up and comes down again turns on the way.
- What flies apart is of unlike length, each its own way: evenly fanned it was a peacock's tail, evenly round a flower, drops of one size in two rows were a sign for rain. Two alike that meet are a heart.
- Hooks round a middle are never three or four: one long turn, or many. A drop with a white core was a pin on a map: it is darker outside and lighter within, not white.
- What stands round a body stands on the ground: its rounds are higher in the middle, as they are seen from above. With a straight foot, or higher up, it hung in the air.
- Stone is thick and never even: six or seven corners, one of them broken off, a lit edge above and a dark one below. With eight it was a nut or a nugget, square all round a crate. The smaller a stone, the fewer its
  faces: three, two (lit to its middle), one colour.
- What is heavy falls: stones that hang in the air are crates. Dust drawn out behind them says where they come from, and in the third or fourth picture they lie.
- A slab has its head broken off aslant: with both corners off it was a coffin. Slim ones that stand upright are crystals: they are thick, and lean.
- Dust on the ground is lumps of unlike size, its edge down to the ground: with soft sides it was a loaf. In the air it isn't drawn round: with chips on it, it was a face.
- An upright square frame is a picture's.
- A jagged crack in the middle of a stone is the sign for high voltage, and Lightning's. A stone is whole until it breaks; then the crack runs from edge to edge.
- Stone keeps its size and its weight to the end. What misses lands behind the target and breaks there, its dust at that moment; what lies sinks into the ground until nearly nothing is left. Gone as it stood, a fallen stone
  was a bench over somebody's hips.
- Lines without an ink line are two, a light one and round it a dark one that is broader below: seen before a bright sky, on the grass and by night. As thin as a hair they are gone on a phone: the thinnest that
  matters is 5 of a drawing's 100.
- A line that runs round somebody is a strip of paper that stands upright: as high wherever it turns, and cut in two where it passes behind (`wound()` in `wind.py`). Both halves must be as high there.
- Rounds that lie level over each other are rings, or loose clips over the head. A whirl's climb as they run, each from where another ends; they are unlike in length, and none closes.
- A whirl that is straight, green and slim above, its rounds evenly smaller, is a fir hung with garlands: it bends over above the chest, away from whoever sent it, and its rounds are of unlike width. So face and number stay
  free too: a near round at the chest is a band across the throat, and one behind the number a part of it.
- What goes through a body grows there. Whole, and at once as high as a man, a crescent was the swish of a miss.
- What misses must look like a miss while it passes: a whirl that stands behind the body whole has struck it. It comes apart on the way.
- A crescent whose horns are as long as the lines behind it is a magnet, one with three lines within a rake, a ring with two lines a hare. Its horns are short, and the lines longer than it is high: a blow's cut has none.
- Curls with a short line over each are fruit with a leaf: as lines end, their heads unwind.
- What circles round a body on one level is a heap on either side, where it is seen from its end: it climbs, and what comes next stands more than a third of a round on.
- A feather has a bare quill, a dark tip as a gull's, and barbs that part: light to its tip, in one outline, it was a leaf.
- Where a strip is cut, its two edges must not overshoot the cut (`onward()` in `wind.py`): the game filled half a round dark there.
- Outlines have no holes: a ring is two halves.
