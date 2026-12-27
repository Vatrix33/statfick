# The stage's drawings

What the battle's stage shows of blows, statuses, reactions, traps and spells is drawn by script: flat shapes with an ink line, three or four pictures one after another (GM5-105). No library is needed, only Python.

| File | What it makes |
| --- | --- |
| `draw.py` | the game's drawings, `Assets/Data/data/battle/stage-drawings/` (`Docs/Game/Combat.md`, steps D1 and D2). The entries that show them (`stage-effects/`) are written by hand |
| `spells.py` | how spells look, drawings and entries (`Docs/Game/Magic.md`, step D1). **Samples:** they lie in `samples/`, not in the game |

```
draw.py             writes the drawings        draw.py --check      says which file isn't what it draws
spells.py           writes samples/            spells.py --check    the same, and what couldn't be seen well
                                               spells.py --times    until when each moment is seen
```

## The spells' samples

`samples/` is laid out as the game's data is, so it lies over it exactly as a mod's folder does. Once the looks are chosen, `FOLDER` in `spells.py` becomes the game's folder, and `samples/` goes.

- `data/battle/stage-drawings/fire-*.json`: the drawings.
- `data/battle/stage-effects/`: one entry a moment, named `<moment>-<element>-<kind>[-many][-high]`. The moments: `cast` (the caster), `flies` (the way to one enemy, or along the ground to each), `falls`
  (from above on each), `impact` (whoever is struck, helped or called), `miss`. The game is to look for the particular name first and take the next plainer one where there is none.
- `data/battle/stage-effects-other/`: the other way of a moment, for the questions asked.

**`--check`** also says: an outline that goes over itself or leaves its square of 100, an empty picture, a colour that is missing or too many, a drawing that isn't there or that nothing shows, a drawing's name the game
has already, a moment that is seen longer than 1.05 s, a flight that is gone before the longest way ends, a name that is no moment's. And:

- a moment that is missing (`MOMENTS`: an element has all 24; one whose harm comes from the sky or out of the ground gets a shorter list in `ELEMENTS`),
- what the ground cuts off: a standing part whose lowest corner is more than 3 cm under the ground at any time it is seen,
- what hides chest and face longer than a seventh of a second, all parts before the body together,
- a call's gate that is open longer than 0.72 s: the newcomer stands then and the next beat begins,
- a throw, a flight and a hit at one enemy that don't fit each other: the flight begins more than 5 cm behind the ball in the hand, its core passes the body, or the hit's first picture is lower than what came.

**The films:** `BattleLooksFilms.Spells` in `Tests/Statventure.Game.Tests` plays the samples on the game's own stage with a made-up cast. `STATVENTURE_BATTLE_LOOKS=<folder>`, `STATVENTURE_BATTLE_LOOKS_ONLY=<pattern of
names>` ("." for all), `STATVENTURE_BATTLE_LOOKS_STEP=3` for a quick look at twenty pictures a second. They come as PNGs, a folder a film, with `times.txt`: when what happens. The samples are read from this folder:
a change needs no build.

## Drawing another element

`spells.py` holds the pen (tongues, wheels, beads), then for each element its colours, `<element>()` with the drawings and `<element>_moments()` with the entries. What the moments share, and what each element brings of its
own, is said in `Docs/Game/Magic.md`, step D1.

- X points to whoever did it, Y down in a drawing and up in an entry. An entry's places are metres of an average man, from the feet.
- A figure hides what is behind it: a burst lies behind (`z` below 0) and is larger than the body, before it is only what stays below the chest or is gone in a seventh of a second.
- The camera looks down by 16 degrees, so what lies behind the body meets the ground higher up on the picture, and the ground hides what is below in a straight cut. `stood()` gives the height at which a drawing's
  foot just stands there; `--check` says what is still cut.
- What flies is placed by its head (`headed()`), not by its middle: it comes from the hand, and it ends at the chest, not behind it. The hit's first picture is as large as what arrived.
- What will miss goes past its target from the first, not into it. `BESIDE` says how far, the same numbers as `CastTimes` in the films; `goes_on()` takes the drawing over in the same place and size.
- The ink line is equally thick on small drawings. What is smaller than a third of a metre has `ink: false` and a dark edge of its own, or is of one colour.
- Smoke is pale, its shade only below, its bumps of unlike size. Small, dark and with a rim all round it was a stone.
- Outlines have no holes: a ring is two halves.
