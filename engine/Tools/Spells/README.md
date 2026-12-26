# The spells' generator

It reads the 24 approved drafts of the spells (`Docs/Port-Tasks/12_Spell_Rework/`, `Batch-*.md` and `New-*.md`) and writes what the game's
records (`spell`, `Docs/Game/Magic.md`) take from them, so that no number is copied by hand. Nothing in the build or the packaging runs this
folder. It needs Python 3, nothing else.

Two more files are read. The ids, kinds, prices and places of the 381 reworked spells are the old game's, from `old-game/objects/spells.json`.
Each tier's reference spell, of which every power is a share, is in a table of `Spell-Augmentation.md`, 8, beside the drafts.

    Tools/Scripts/make-spells.sh               # writes the files
    Tools/Scripts/make-spells.sh --check       # says which committed file isn't what it writes, and changes nothing
    Tools/Scripts/make-spells.sh --self-test   # breaks a copy of the drafts in one place at a time: each time it must stop and say where

- `drafts.py` reads. Headings, the table "At a glance" but for its remarks, the attributes, and a rule line up to its power's bracket are used
  to the last word: a number that nothing uses, or a word it doesn't know, stops it, with the file, the line and what is wrong. So does a table
  that says something else than the spell below it, a power that isn't its share of the reference, or a price in HP in words it doesn't know.
  The bracket and the rest of the rule line are about the parts: they are kept word by word and not understood, so a number too many there
  stops nothing. The file's beginning says what isn't read.
- `settled.py`: what the user's answers changed in the drafts' numbers, each by its row in `Magic.md`.
- `make.py` makes a head of each draft and writes the files.
- `self_test.py`: the cases of `--self-test`.

**A head** is a spell's record without its `parts` and its `description`. A spell like that would do nothing, and the game's checks refuse it,
so no head is in `Assets/Data/`. The heads wait in `heads/<element>.json`, by id, in the game's order. Each has:

- `draft`: the file its spell is described in;
- `changed`: a later decision of the user, put under the spell in its draft. Where it says something else than `rule` and `description`, it
  counts and they don't. Only Control Weather has one: of its rule line, only Action Points and Mana still stand;
- `reference`: the bracket behind its power, `rule`: the rest of its rule line, `description`: its text, `weakening`: what a Dragonbreath
  weakens. They are the draft's own words, as far as the head doesn't have them yet; every number in them still has to get into the parts;
- `spell`: the record, as the engine writes one.

The kind (`spell.kind`) is part of the id. A reworked spell keeps the old game's. A new one is a summon if its heading says "summon", damage if
the heading calls it offensive and names enemies as those it is for ("one target", "all enemies", "random enemies"), without "(no damage)", and
support otherwise.

Steps A5 and A6 give a spell its parts. It is then written whole into `Assets/Data/data/spells/<id>.json` and leaves its element's file, and
that file goes with its last one.

The committed files must be exactly what `make.py` writes: run `--check` after any change here, in the drafts, in `Spell-Augmentation.md` or in
the old game's `spells.json`. The game's tests (`SpellDraftTests`) don't trust this folder: they read the drafts by code of their own and
compare every spell.
