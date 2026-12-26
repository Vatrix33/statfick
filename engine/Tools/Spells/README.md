# The spells' generator

It reads the 24 approved drafts of the spells (`Docs/Port-Tasks/12_Spell_Rework/`, `Batch-*.md` and `New-*.md`) and writes what the game's
records (`spell`, `Docs/Game/Magic.md`) take from them, so that no number is copied by hand. Nothing in the build or the packaging runs this
folder. It needs Python 3, nothing else.

    Tools/Scripts/make-spells.sh               # writes the files
    Tools/Scripts/make-spells.sh --check       # says which committed file isn't what it writes, and changes nothing
    Tools/Scripts/make-spells.sh --self-test   # breaks a copy of the drafts in one place at a time: each time it must stop and say where

- `drafts.py` reads. It takes a line whole: a number that nothing uses, a word it doesn't know, or two places that don't say the same stop
  it, with the file, the line and what is wrong. Its beginning says what it doesn't read.
- `settled.py`: what the user's answers changed in the drafts' numbers, each by its row in `Magic.md`.
- `make.py` makes a head of each draft and writes the files.
- `self_test.py`: the cases of `--self-test`.

**A head** is a spell's record without its `parts` and its `description`. A spell like that would do nothing, and the game's checks refuse it,
so no head is in `Assets/Data/`. The heads wait in `heads/<element>.json`, by id, in the game's order. Each has:

- `draft`: the file its spell is described in;
- `reference`: the bracket behind its power, `rule`: the rest of its rule line, `description`: its text, `weakening`: what a Dragonbreath
  weakens. They are the draft's own words, as far as the head doesn't have them yet; every number in them still has to get into the parts;
- `spell`: the record, as the engine writes one.

Steps A5 and A6 give a spell its parts. It is then written whole into `Assets/Data/data/spells/<id>.json` and leaves its element's file, and
that file goes with its last one.

The committed files must be exactly what `make.py` writes: run `--check` after any change here or in the drafts. The game's tests
(`SpellDraftTests`) don't trust this folder: they read the drafts by code of their own and compare every spell.
