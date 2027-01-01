# The spells' generator

It reads the 24 approved drafts of the spells (`Docs/Port-Tasks/12_Spell_Rework/`, `Batch-*.md` and `New-*.md`) and writes what the game's
records (`spell`, `Docs/Game/Magic.md`) take from them, so that no number is copied by hand. Nothing in the build or the packaging runs this
folder. It needs Python 3, nothing else.

More files are read. The ids, kinds, prices and places of the 381 reworked spells are the old game's, from `old-game/objects/spells.json`.
Each tier's reference spell, of which every power is a share, is in a table of `Spell-Augmentation.md`, 8, beside the drafts. The form of a
record is the engine's, from the layouts its tests keep (`Tests/Statventure.Game.Tests/Data/Records/Layouts/`); what a draft says of a reaction
or a status is held to the game's (`Assets/Data/data/battle/reactions/`, `battle/statuses/`).

    Tools/Scripts/make-spells.sh               # writes the files
    Tools/Scripts/make-spells.sh --check       # says which committed file isn't what it writes, and changes nothing
    Tools/Scripts/make-spells.sh --self-test   # breaks a copy of the drafts, or the parts, in one place at a time: each time it must stop and say where

- `drafts.py` reads. Headings, the table "At a glance" but for its remarks, the attributes, and a rule line up to its power's bracket are used
  to the last word: a number that nothing uses, or a word it doesn't know, stops it, with the file, the line and what is wrong. So does a table
  that says something else than the spell below it, a power that isn't its share of the reference, or a price in HP in words it doesn't know.
  The bracket and the rest of the rule line are about the parts: they are kept word by word, and the next three use them up. The file's
  beginning says what isn't read.
- `parts/<element>.py`: for each spell its rule line quoted with a name for each number, the parts made of those numbers, and its text with places
  for them. `words.py` has what they are written with, `patterns.py` the phrases many rule lines share.
- `whole.py` joins a head with its parts and its text; `records.py` writes a record as the engine does.
- `settled.py`: what the user's answers changed in the drafts' numbers, each by its row in `Magic.md`.
- `make.py` makes a head of each draft, has it joined with its parts where there are some, and writes the files.
- `self_test.py`: the cases of `--self-test`.

**A head** is a spell's record without its `parts` and its `description`. A spell like that would do nothing, and the game's checks refuse it,
so no head is in `Assets/Data/`. The heads wait in `heads/<element>.json`, by id, in the game's order. Each has:

- `draft`: the file its spell is described in;
- `changed`: a later decision of the user, put under the spell in its draft. Where it says something else than `rule` and `description`, it
  counts and they don't. Only Control Weather has one: of its rule line, only Action Points and Mana still stand (below, `later`);
- `reference`: the bracket behind its power, `rule`: the rest of its rule line, `description`: its text, `weakening`: what a Dragonbreath
  weakens. They are the draft's own words, as far as the head doesn't have them yet; every number in them still has to get into the parts;
- `spell`: the record, as the engine writes one.

The kind (`spell.kind`) is part of the id. A reworked spell keeps the old game's. A new one is a summon if its heading says "summon", damage if
the heading calls it offensive and names enemies as those it is for ("one target", "all enemies", "random enemies"), without "(no damage)", and
support otherwise.

**A whole spell** has its parts in `parts/<element>.py` (steps A5 and A6, an element at a time). It is written into
`Assets/Data/data/spells/<id>.json` and leaves its element's file of heads, and that file goes with its last one. An entry looks like this:

    "Null Star": Whole(
        "The star hangs over the enemies: at the start of each of your next {times} turns it strikes every enemy for {share}% of [X], …",
        lambda times, share, stacks, turns: [hit("all-enemies"), trigger("self", "turn-start", [hit("all-enemies", percent=share), …], turns=times)],
        "Raise a null star over all enemies for {power} Basic damage; at the start of each of your next {turns} turns …",
        reference=", now; each later strike {share}% of [X], about {later}% of the reference", follows={"later": …}),

- **The rule** is the draft's to the letter, without what the old game had (`(new; was …)`, or a last sentence `Was …`) and the marks `(new)` and `(kept)`. So the numbers
  come from the draft; nobody copies them. `{name}` takes a number, in digits or as a word; the same name twice must be the same number twice.
  `{status}` and `{grows}` take a whole phrase; to whom a status goes is said in the parts: `status.on("target")`. So is what the phrase leaves open:
  `status.on("other", sharePercent=answered(15, "GM7-8, row N1 …"))`.
- **Each number of the rule and of the bracket** must get into a part. If it doesn't, `follows` says how it follows from others, which is
  worked out and compared, or `left_out` says why no part has it. A number quoted as it is stops the script. So does a number word: half, a quarter,
  twice, double, three … ("one" is not among them, nor "second": they say whom and which.)
- **Each number of a part** must be from the rule, from words of the draft that say it without a number (`said(1, "your next turn")`), or
  from an answer (`answered(2, "GM7-8, row N7 …")`). A plain number in the parts stops the script.
- **The text** is the approved one to the letter; its places (`SpellPlaces` in the game) must have the numbers that stand there. A number may
  stay a word only bound to its place, `<twice|stacks>`, or to several whose numbers it adds up, `<twice|2.stacks+3.stacks>` (there a status
  that says no stacks counts one), and only if no rank the spell offers can raise it (GM7-49). If one can, `fixed` says why it doesn't raise
  this one, or `changed` replaces the words by a place. The user approves the changed texts as one list; a test holds it. `added` is what an
  answer put behind the approved text.
- **A later decision** (Control Weather's alone): `later` quotes it in the rule's place, with a name for each number. The approved text no longer holds
  then, so `text` is a new one, which stands on the user's list with the changed ones. No draft has it to compare with, but each number in it is a
  place, or `<name>`: one of the decision's, or in `answers` one that an answer gave and no part has (`<hours>`).
- `open` names a question the user hasn't answered yet. The script lists them each time it runs.

The committed files must be exactly what `make.py` writes: run `--check` after any change here, in the drafts, in `Spell-Augmentation.md`, in
the old game's `spells.json`, or in the game's reactions and statuses. Three texts have digits from one of those (Resonance's percentages in Aether
Verdict and Grand Resonance, Shocked's Action Points in Static Cage). No place follows them; a test (`DigitsThatNoPlaceFillsAreTheGamesOwn`) holds
them to the records.

**What the script can't see.** It holds the numbers and the words of a draft. It doesn't know what a part means: a wave that strikes one enemy
instead of all, or a guard against arrows instead of spells, is as good to it. The game's tests hold that, and don't trust this folder:

- `SpellDraftTests` and `SpellPartsTests` read the drafts by code of their own: the heads, each number of a rule line in the record and in the
  text, whom the first part is for, the text letter by letter.
- What a part does, to whom, when, with which element or kinds of attack and on which condition, they compare with the survey of the drafts
  (`Docs/Game/Survey/magic-content.md`, 6 and 7), which other scripts and hands made. `SpellFindings.cs` says a record in the survey's words. The first
  spell with a new kind of part, or with a known one in a new place, fails there until it has words for it; `NothingInARecordGoesUnseen` changes
  every field of every part and fails if the words don't tell it. Don't take the words from the record: they are the survey's.
- A place of a text may lead to another number of the spell that is as large (a weakening's 2 turns, a Burning's 2 turns). The text reads right then until a rank or a
  class raises one of the two. `APlaceLeadsToWhatItsWordsAreAbout` names each such place with its clause and with what it leads to: read both before you add a line there.
