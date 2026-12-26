"""Writes the spells that are made from the drafts (GM7 steps A4 to A6; Docs/Game/Magic.md, "How it works", steps A4 and A5; the README here).

    make.py            writes them
    make.py --check    says which file isn't what this writes, and changes nothing

A spell's head is all of its record (`spell`) but its parts and its text. Where parts/<element>.py has those, the whole spell is written into the
game's data. Every other head waits in heads/<element>.json, with the draft's words for what is missing: a spell without its parts must not be
among the game's.
"""
import importlib
import json
import re
import sys
from pathlib import Path

import settled
from drafts import AUGMENTS, ELEMENTS, ENGINE, FOLDER, Stop, read_all
from whole import join

OLD_SPELLS = ENGINE.parent / "old-game" / "objects" / "spells.json"
HEADS = ENGINE / "Tools" / "Spells" / "heads"
DATA = ENGINE / "Assets" / "Data" / "data" / "spells"


def read_parts():
    """What parts/ has: for each spell its element, its Whole and where that stands."""
    wholes = {}
    for element in ELEMENTS:
        if (Path(__file__).parent / "parts" / f"{element}.py").exists():
            module = importlib.import_module(f"parts.{element}")
            lines = Path(module.__file__).read_text("utf-8").splitlines()
            for name, whole in module.SPELLS.items():
                wholes[name] = element, whole, (f"parts/{element}.py", next(number for number, line in enumerate(lines, 1) if line.startswith(f'    "{name}": ')))
    return wholes


def make(folder=FOLDER, old_file=OLD_SPELLS, wholes=None):
    """The heads that wait and the whole spells, each by id in the game's order, and the ids of the old spells no draft has: the seven that stay as they were."""
    drafts, old = read_all(folder), json.loads(old_file.read_text("utf-8"))
    wholes = read_parts() if wholes is None else wholes
    places = {spell["name"]: place for place, spell in enumerate(old, 1)}
    ends, heads, ids, kept = {}, {}, {}, {spell["name"]: spell["id"] for spell in old}
    for draft in drafts:
        where = (draft.element, draft.tier)
        if draft.new:
            if draft.name in places:
                raise Stop(draft.file, draft.line, f"{draft.name} is no new spell: the old game has it")
            if where not in ends:
                raise Stop(draft.file, draft.line, f"{draft.name} has no place: no reworked spell is of its element and tier")
            kind = "summon" if draft.side == "summon" else "damage" if draft.strikes else "support"
            # After the last old one of its element and tier: 51, 52 between 50 and 60.
            ends[where] = order = ends[where] + 1
            id = f"{re.sub('[^a-z0-9]+', '-', draft.name.lower().replace(chr(39), ''))}-{draft.element}-{kind}"
            silver = draft.silver
        else:
            if draft.name not in places:
                raise Stop(draft.file, draft.line, f"{draft.name} isn't among the old game's spells")
            place = places[draft.name]
            before = old[place - 1]
            if (before["element"], before["tier"]) != where:
                raise Stop(draft.file, draft.line, f"{draft.name} was {before['element']}, Tier {before['tier']}, in the old game")
            id, silver, order = before["id"], before["priceSilver"], place * 10
            kind = id.rsplit("-", 1)[1]
            ends[where] = max(ends.get(where, 0), order)
            del kept[draft.name]
        if id in heads:
            raise Stop(draft.file, draft.line, f"the id {id} is there already")
        heads[id] = head(draft, kind, silver, order)
        ids[draft.name] = id, draft
    heads, spells = dict(sorted(heads.items(), key=lambda entry: entry[1]["spell"]["order"])), {}
    for name, (element, whole, where) in wholes.items():
        id, draft = ids.get(name, (None, None))
        if draft is None or draft.element != element:
            raise Stop(*where, f"{element.capitalize()} has no draft of a spell {name}")
        spells[id] = join(draft, heads.pop(id)["spell"], whole, where)
    return heads, spells, set(kept.values())


def head(draft, kind, silver, order):
    """What waits for its parts: where it is from, the draft's words that no head has, and its record as the engine writes one, without `parts` and `description`."""
    power = draft.power and {
        "base": draft.power.base, "primary": draft.power.primary, "primaryRatio": number(draft.power.primary_ratio),
        "secondary": draft.power.secondary, "secondaryRatio": number(draft.power.secondary_ratio),
    }
    augments = {*draft.augments, *settled.AUGMENTS_ADDED.get(draft.name, [])} - {*settled.AUGMENTS_LEFT_OUT.get(draft.name, [])}
    record = {
        "$types": {"spell": 1} | ({"effect.skill-power": 1} if power else {}),
        "name": draft.name, "element": draft.element, "tier": draft.tier, "kind": kind, "target": draft.target,
        "actionPoints": draft.action_points, "mana": draft.mana, "hpPercent": draft.hp_percent, "repeatManaPercent": draft.repeat_mana_percent, "usesFallen": draft.uses_fallen,
        "priceSilver": silver, "power": power, "dragonbreath": draft.dragonbreath, "augments": [one for one in AUGMENTS.values() if one in augments],
        "inShops": True, "inCatalogue": True, "order": order,
    }
    waits = {"draft": draft.file, "changed": draft.changed, "reference": draft.reference, "rule": draft.rule, "description": draft.description, "weakening": draft.weakening}
    return without_nothing(waits) | {"spell": without_nothing(record)}


def number(value):
    """1, not 1.0: as the engine writes it."""
    return int(value) if value == int(value) else value


def without_nothing(record):
    return {field: value for field, value in record.items() if value is not None}


def as_file(content):
    return (json.dumps(content, ensure_ascii=False, indent=2) + "\n").encode()


def files(heads, spells):
    """Every file this writes, by its path, with its bytes: one for each whole spell, and one of heads for each element that has some."""
    by_element = {element: {id: head for id, head in heads.items() if head["spell"]["element"] == element} for element in ELEMENTS}
    return ({HEADS / f"{element}.json": as_file(some) for element, some in by_element.items() if some}
            | {DATA / f"{id}.json": as_file(spell) for id, spell in spells.items()})


def main(arguments):
    if arguments not in ([], ["--check"]):
        sys.exit("usage: make.py [--check]")
    try:
        wholes = read_parts()
        heads, spells, kept = make(wholes=wholes)
    except Stop as stop:
        sys.exit(f"make.py: {stop}")
    # The seven in the game's folder are the converter's of the game's tests (OldSpells). All else there is ours or nobody's.
    wanted, found = files(heads, spells), {path: path.read_bytes() for folder in (HEADS, DATA) for path in folder.glob("*") if folder == HEADS or path.stem not in kept}
    strange = [path for path in found if path.parent == DATA and path.stem not in heads.keys() | spells.keys()]
    wrong = [f"data/spells/{path.name} is none of the {len(kept)} spells kept as they were, and this doesn't write it" for path in sorted(strange)]
    if arguments:
        wrong += [f"{'heads' if path.parent == HEADS else 'data/spells'}/{path.name} isn't what this writes: run Tools/Scripts/make-spells.sh"
                  for path in sorted({*wanted, *found} - {*strange}) if wanted.get(path) != found.get(path)]
    else:
        HEADS.mkdir(exist_ok=True)
        for path in found.keys() - wanted.keys() - {*strange}:
            path.unlink()
        for path, content in wanted.items():
            path.write_bytes(content)
    if wrong:
        sys.exit("\n".join(wrong))
    print(f"{len(spells)} spells are whole, {len(heads)} wait in Tools/Spells/heads/ for their parts")
    asked = [f"  {name}: {question}" for name, (_, whole, _) in wholes.items() for question in whole.open]
    if worded := [name for name, (_, whole, _) in wholes.items() if whole.worded]:
        asked.append(f"  {', '.join(worded)}: does a number that no rank raises stay a word (recommended), or are there digits too?")
    if asked:
        print("Written as recommended, and not answered yet:\n" + "\n".join(asked))


if __name__ == "__main__":
    main(sys.argv[1:])
