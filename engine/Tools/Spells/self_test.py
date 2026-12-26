"""make-spells.sh --self-test: breaks a scratch copy of the drafts in one place at a time. Each time the script must stop, and name the
file, the line and what is wrong there. Then it breaks the files it has written, which --check must see. Prints each case as ok or
FAILED; ends with 1 if any failed."""
import contextlib
import io
import shutil
import sys
import tempfile
from pathlib import Path

import make
from drafts import FOLDER, Stop

BASIC, WATER, WIND, BLOOD = "Batch-01-Basic.md", "Batch-03-Water.md", "Batch-05-Wind.md", "Batch-12-Blood.md"
NEW_BASIC, NEW_FIRE, NEW_DEATH = "New-01-Basic.md", "New-02-Fire.md", "New-11-Death.md"
CURVE = "Spell-Augmentation.md"
BOLT = "3 AP, 10 Mana; power 6 + Int ×0.33 + Wis ×0.1 (95% of the tier's reference). A 15%"  # Spell Bolt's rule line
CANNON = "5 AP, 17 Mana; power 10 + Int ×0.56 + Wis ×0.16 (160% of the tier's reference, the 5 AP rule). Takes"  # Overcharge Cannon's
CASCADE = "(70% of the tier's reference, 75% for all enemies, less the Mana burn)"  # Aether Cascade's
NEEDLE = "### Mana Needle: Tier 1, offensive, one target"
ROW = "| 1 | Spell Bolt | offensive, one target | 3 | 10 |"


def but(text, old, new):
    assert text.count(old) == 1, (text, old)
    return text.replace(old, new)


# What is broken; the file; each text (there once) and what replaces it; a part of what must be said; a text of the line that must be named
# (not given: the first line that was changed).
CASES = [
    # A number that nothing uses.
    ("a second price", BASIC, {BOLT: but(BOLT, "10 Mana", "10 Mana, 5 gold")}, "expected a full stop and what the spell does, found \", 5 gold"),
    ("a price for a reworked spell", BASIC, {BOLT: but(BOLT, "10 Mana", "10 Mana, 700 silver")}, "found \", 700 silver"),
    ("a third attribute", BASIC, {BOLT: but(BOLT, "Wis ×0.1", "Wis ×0.1 + Str ×0.2")}, "expected \"<n> + <attribute>"),
    ("a power without its share", BASIC, {BOLT: but(BOLT, "95% of the", "95% more than the")}, "expected \"<n>% of the tier's reference\""),
    ("a power behind the full stop", BASIC, {BOLT: but(BOLT, "Mana; power", "Mana. Its power")}, "nothing reads it here"),
    ("a price behind the full stop", BASIC, {BOLT: but(BOLT, "A 15%", "It costs 700 silver. A 15%")}, "nothing reads it here"),
    ("a number among the attributes", BASIC, {"- **Augments:** Effect strength, Effect duration, Mana cost.\n- **Why:** Today's spell": "- **Augments:** Effect strength 5, Mana cost.\n- **Why:** Today's spell"},
     "expected one of the nine attributes"),
    ("a number behind whom it is for", BASIC, {NEEDLE: NEEDLE + " 7"}, "whom is it for? \"offensive, one target 7\""),
    ("one column more in the table", BASIC, {ROW: ROW + " 4 |"}, "7 columns in the table, not 6"),
    # Two places that don't say the same.
    ("another Mana cost in the table", BASIC, {ROW: but(ROW, "10", "11")}, "Spell Bolt: Mana 11 here, 10 below"),
    ("other Action Points in the table", BASIC, {ROW: but(ROW, "3", "2")}, "Spell Bolt: AP 2 here, 3 below"),
    ("another tier in the table", BASIC, {ROW: but(ROW, "| 1 |", "| 2 |")}, "Spell Bolt: Tier 2 here, 1 below"),
    ("another target in the table", BASIC, {ROW: but(ROW, "one target", "all enemies")}, "is for \"offensive, all enemies\" here, for \"offensive, one target\" below"),
    ("a power that isn't its share", BASIC, {BOLT: but(BOLT, "×0.33", "×0.34")}, "95% of Tier 1's reference is 6, 0.33 and 0.1, not 6, 0.34 and 0.1"),
    ("the rule of other Action Points", BASIC, {CANNON: but(CANNON, "the 5 AP", "the 4 AP")}, "\"the 4 AP rule\", but it costs 5 AP"),
    ("another share for all enemies", BASIC, {CASCADE: but(CASCADE, "75%", "60%")}, "\"60% for all enemies\": it is 75% (SP18)"),
    ("another Mana in a blood price", BLOOD, {"costs 11 Mana and 5% of": "costs 12 Mana and 5% of"}, "12 Mana here, 11 at its start"),
    ("other Action Points in the text", NEW_BASIC, {"chance to Expose it for 2 turns. This spell costs 2 AP": "chance to Expose it for 2 turns. This spell costs 4 AP"}, "\"This spell costs 4 AP\", but it costs 2 AP", "- **The spell:** 2 AP, 8 Mana"),
    ("other Action Points behind the full stop", BASIC, {"Takes your whole turn (5 AP)": "Takes your whole turn (4 AP)"}, "\"whole turn (4 AP)\", but it costs 5 AP"),
    ("other Action Points of a heavy spell", NEW_FIRE, {"A heavy 4 AP strike": "A heavy 3 AP strike"}, "\"A heavy 3 AP s\", but it costs 4 AP"),
    ("a fallen enemy the heading doesn't name", NEW_DEATH, {"all enemies (needs a fallen enemy) (new spell)": "all enemies (new spell)"}, "the other doesn't", "- **The spell:** 3 AP, 35 Mana, 3,300 silver; power 10 + Wis ×0.62 + Mind"),
    ("another weakening in the table", BASIC, {"Evasion −15% kept": "Evasion −25% kept"}, "weakens by \"Evasion −25%\" here, by \"Evasion −15% for 2 turns\" below"),
    ("a weakening of something else in the table", BASIC, {"Evasion −15% kept": "Armor −15% kept"}, "weakens by \"Armor −15%\" here, by \"Evasion −15% for 2 turns\" below"),
    ("a stun in the table that is none below", WIND, {"10% stun kept": "10% sleep kept"}, "weakens by \"10% sleep\" here, by \"a 10% chance to stun each for 1 turn\" below"),
    ("a weakening the table doesn't name", BASIC, {"Evasion −15% kept (Dragonbreath)": "Evasion −15%"}, "weakens by \"None\" here"),
    ("a Dragonbreath that names no weakening", BASIC, {"Its weakening effect stays (Evasion": "It weakens (Evasion"}, "names its weakening, or says that it has none"),
    ("a Dragonbreath without its mark", BASIC, {"### Dragonbreath - Aether Storm: Tier 5, offensive, all enemies (Dragonbreath)": "### Dragonbreath - Aether Storm: Tier 5, offensive, all enemies"},
     "a Dragonbreath says so in its name and behind whom it is for"),
    ("a power without its values", BASIC, {"- **[X], now → reworked:** Level 1: 10 → 10; Level 100: 159 → 147.\n": ""}, "Spell Bolt has a power, but no line \"[X], now → reworked\"", BOLT),
    ("[X] without a power", BASIC, {"raising Strength and Dexterity by 8% for": "raising Strength and Dexterity by [X] for"}, "Reinforce has none"),
    ("attributes in another order", BASIC, {"- **Augments:** Power, Resistance penetration, Mana cost.\n- **Why:** With Mana as": "- **Augments:** Power, Mana cost, Resistance penetration.\n- **Why:** With Mana as"}, "not in the order of the list"),
    # What belongs to the head behind the full stop, in words that aren't known; a later decision.
    ("a price in HP turned round", BLOOD, {"costs 11 Mana and 5% of your maximum HP": "costs 5% of your maximum HP and 11 Mana"}, "\"5% of your maximum HP\": is it a price?"),
    ("a price in HP in other words", BLOOD, {"you lose 5% of your maximum HP; the ally": "you pay 5% of your maximum HP; the ally"}, "\"5% of your maximum HP\": is it a price?"),
    ("a second price in HP", BLOOD, {"you lose 5% of your maximum HP; the ally": "you lose 5% of your maximum HP, you pay 3% of your maximum HP; the ally"}, "\"3% of your maximum HP\": is it a price?"),
    ("casts in a row in other words", WATER, {"adds 15% damage and 10% Mana (was": "adds 15% damage, and its Mana grows by 10% (was"}, "casts in a row, said in no way known here"),
    ("another later decision", WIND, {"**Changed by port task 15 (": "**Changed by port task 16 ("}, "Control Weather has the lines Augments, Changed by port task 16", "### Control Weather: Tier 7"),
    ("a later decision about a cost", WIND, {"Control Weather offers every event": "Control Weather costs 5 AP and offers every event"}, "\"5 AP\": a later decision about its head", "- **Changed by port task 15"),
    # Lines nobody knows; spells that are missing or there twice.
    ("a line nobody knows", BASIC, {NEEDLE + "\n": NEEDLE + "\n- **Range:** 7.\n"}, "Mana Needle has the lines Augments, Description, Now, Range", NEEDLE),
    ("a line of no spell", BASIC, {NEEDLE + "\n": NEEDLE + "\nIt has 3 needles.\n"}, "no line of a spell: \"It has 3 needles.\""),
    ("a line there twice", BASIC, {NEEDLE + "\n": NEEDLE + "\n\n- **Why:** It pierces.\n"}, "\"Why\" is there twice", "- **Why:** With Mana as"),
    ("a file without its spells", BASIC, {"## The spells": "## All spells"}, "no table \"At a glance\" or no part \"The spells\"", None),
    ("a new spell without a price", NEW_FIRE, {"2 AP, 8 Mana, 700 silver": "2 AP, 8 Mana"}, "expected \", <n> silver\""),
    ("a spell missing in the table", BASIC, {NEEDLE: but(NEEDLE, "Needle", "Pin")}, "Mana Pin isn't in the table"),
    ("a spell missing below the table", BASIC, {ROW: ROW + " one |\n" + but(ROW, "Bolt", "Dart")}, "Spell Dart is in the table and nowhere else", "Spell Dart"),
    ("a power of a tier without a reference", BASIC, {"| 1 | Mana Needle |": "| 11 | Mana Needle |", NEEDLE: but(NEEDLE, "Tier 1", "Tier 11")}, "no reference spell of Tier 11", "- **Reworked:** 3 AP, 11 Mana; power 5"),
    ("a spell twice in the table", BASIC, {"| 1 | Mana Needle |": "| 1 | Spell Bolt |"}, "Spell Bolt is twice in the table"),
    ("a spell in two files", NEW_FIRE, {"| 1 | Cinder Flick |": "| 1 | Spell Bolt |", "### Cinder Flick:": "### Spell Bolt:"}, "Spell Bolt is there already, in Batch-01-Basic.md", "- **The spell:** 2 AP, 8 Mana"),
    ("a reference spell less", CURVE, {"| 9 | 80 | 250 | 45 |": "| 9 | 80 | 250 | many |"}, "has the tiers [1, 2, 3, 4, 5, 6, 7, 8, 10], not 1 to 10", None),
    # What doesn't fit the old game's spells.
    ("a reworked spell the old game doesn't have", BASIC, {"| 1 | Mana Needle |": "| 1 | Mana Pin |", NEEDLE: but(NEEDLE, "Needle", "Pin")}, "Mana Pin isn't among the old game's spells", "- **Reworked:** 3 AP, 11 Mana; power 5"),
    ("a new spell the old game has", NEW_FIRE, {"| 1 | Cinder Flick |": "| 1 | War Horn |", "### Cinder Flick:": "### War Horn:"}, "War Horn is no new spell", "- **The spell:** 2 AP, 8 Mana"),
    ("a new spell with an old one's id", NEW_FIRE, {"| 1 | Cinder Flick |": "| 1 | Fire' Bolt |", "### Cinder Flick:": "### Fire' Bolt:"}, "the id fire-bolt-fire-damage is there already", "- **The spell:** 2 AP, 8 Mana"),
    ("a new spell of a tier no old one has", NEW_FIRE, {"| 5 | Immolate |": "| 11 | Immolate |", "### Immolate: Tier 5": "### Immolate: Tier 11"}, "Immolate has no place", "- **The spell:** 2 AP, 50 Mana"),
    ("a reworked spell of another tier", BASIC, {"| 1 | Reinforce |": "| 2 | Reinforce |", "### Reinforce: Tier 1": "### Reinforce: Tier 2"}, "Reinforce was basic, Tier 1, in the old game", "- **Reworked:** 3 AP, 12 Mana. Strength"),
]


def line_with(text, part):
    return next(number for number, line in enumerate(text.splitlines(), 1) if part in line)


def first_change(text, broken):
    pairs = zip([*text.splitlines(), None], [*broken.splitlines(), None])
    return next(number for number, (one, other) in enumerate(pairs, 1) if one != other)


def stops(folder, label, file, changes, message, *at):
    """Whether the reading stops at the broken place, and what it said."""
    path, text = folder / file, (FOLDER / file).read_text("utf-8")
    broken = text
    for old, new in changes.items():
        assert broken.count(old) == 1, f"{label}: {broken.count(old)} times in {file}: {old}"
        broken = broken.replace(old, new)
    path.write_text(broken, "utf-8")
    try:
        make.make(folder)
        said = "nothing"
    except Stop as stop:
        said = str(stop)
    finally:
        path.write_text(text, "utf-8")
    line = first_change(text, broken) if not at else line_with(broken, at[0]) if at[0] else len(broken.splitlines())
    return said.startswith(f"{file}:{line}: ") and message in said, said


def run(*arguments):
    """make.py as the script runs it: whether it was content, and what it printed."""
    out = io.StringIO()
    try:
        with contextlib.redirect_stdout(out):
            make.main([*arguments])
        return True, out.getvalue()
    except SystemExit as stop:
        return False, out.getvalue() + str(stop)


def main():
    results = []

    def case(label, ok, said):
        results.append(ok)
        print(f"ok      {label}" if ok else f"FAILED  {label}: {said.strip()}")

    with tempfile.TemporaryDirectory() as scratch:
        folder = Path(scratch) / "drafts"
        shutil.copytree(FOLDER, folder)
        make.make(folder)  # the copy as it is reads through
        for label, *broken in CASES:
            case(label, *stops(folder, label, *broken))
        (folder / "New-13-Void.md").write_text("", "utf-8")
        try:
            make.make(folder)
            case("a file of no element", False, "nothing")
        except Stop as stop:
            case("a file of no element", str(stop).startswith("New-13-Void.md:1: none of the 24 files"), str(stop))

        # What it writes, in folders of its own beside a copy of the game's spells.
        shutil.copytree(make.DATA, Path(scratch) / "spells")
        make.HEADS, make.DATA = Path(scratch) / "heads", Path(scratch) / "spells"
        case("written", *run())
        case("checked", *run("--check"))
        fire = make.HEADS / "fire.json"
        written = fire.read_bytes()
        fire.write_bytes(written.replace(b'"mana": 12', b'"mana": 13', 1))
        ok, said = run("--check")
        case("a changed head", not ok and "heads/fire.json isn't what this writes" in said, said)
        fire.unlink()
        ok, said = run("--check")
        case("a missing file of heads", not ok and "heads/fire.json isn't what this writes" in said, said)
        fire.write_bytes(written)
        (make.HEADS / "void.json").write_text("{}")
        ok, said = run("--check")
        case("a file of heads too many", not ok and "heads/void.json isn't what this writes" in said, said)
        ok, said = run()
        case("written again without it", ok and not (make.HEADS / "void.json").exists(), said)
        (make.DATA / "fire-bolt-fire-damage.json").write_text("{}")
        ok, said = run("--check")
        case("a spell in the game without its parts", not ok and "data/spells/fire-bolt-fire-damage.json is none of the 7 spells" in said, said)
    print(f"{results.count(True)} of {len(results)} ok")
    sys.exit(0 if all(results) else 1)


if __name__ == "__main__":
    main()
