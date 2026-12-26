# The stage's drawings

What the battle's stage shows of blows, statuses, reactions, traps and spells is drawn by script: flat shapes with an ink line, three or four pictures one after another (GM5-105). No library is needed, only Python.

| File | What it makes |
| --- | --- |
| `draw.py` | the game's drawings, `Assets/Data/data/battle/stage-drawings/` (`Docs/Game/Combat.md`, steps D1 and D2). The entries that show them (`stage-effects/`) are written by hand |
| `spells.py` | how spells look, drawings and entries (`Docs/Game/Magic.md`, step D1). **Samples:** they lie in `samples/`, not in the game |

```
draw.py             writes the drawings        draw.py --check      says which file isn't what it draws
spells.py           writes samples/            spells.py --check    the same, and what couldn't be seen well
```

## The spells' samples

`samples/` is laid out as the game's data is, so it lies over it exactly as a mod's folder does. Once the looks are chosen, `FOLDER` in `spells.py` becomes the game's folder, and `samples/` goes.

- `data/battle/stage-drawings/fire-*.json`: the drawings.
- `data/battle/stage-effects/`: one entry a moment, named `<moment>-<element>-<kind>[-many][-high]`. The moments: `cast` (the caster), `flies` (the way to one enemy, or along the ground to each), `falls`
  (from above on each), `impact` (whoever is struck, helped or called), `miss`. The game is to look for the particular name first and take the next plainer one where there is none.
- `data/battle/stage-effects-other/`: the other way of a moment, for the questions asked.

**`--check`** also says: an outline that goes over itself or leaves its square of 100, an empty picture, a colour that is missing or too many, a drawing that isn't there or that nothing shows, a drawing's name the game
has already, a moment that is seen longer than 1.05 s, a flight that is gone before the longest way ends, a name that is no moment's.

**The films:** `BattleLooksFilms.Spells` in `Tests/Statventure.Game.Tests` plays the samples on the game's own stage with a made-up cast. `STATVENTURE_BATTLE_LOOKS=<folder>`, `STATVENTURE_BATTLE_LOOKS_ONLY=<pattern of
names>` ("." for all), `STATVENTURE_BATTLE_LOOKS_STEP=3` for a quick look at twenty pictures a second. They come as PNGs, a folder a film, with `times.txt`: when what happens. The samples are read from this folder:
a change needs no build.

## Drawing another element

`spells.py` holds the pen (tongues, wheels, beads), then for each element its colours, `<element>()` with the drawings and `<element>_moments()` with the entries. What the moments share, and what each element brings of its
own, is said in `Docs/Game/Magic.md`, step D1.

- X points to whoever did it, Y down in a drawing and up in an entry. An entry's places are metres of an average man, from the feet.
- A figure hides what is behind it: a burst lies behind (`z` below 0) and is larger than the body, before it is only what stays below the chest or is gone in a seventh of a second.
- The ground hides what an entry's place brings below it, in a straight cut: a column or a flame has its round foot above it.
- The ink line is equally thick on small drawings. What is smaller than a third of a metre has `ink: false` and a dark edge of its own, or is of one colour.
- Outlines have no holes: a ring is two halves.
