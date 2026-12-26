"""Writes the spells that are made from the drafts (GM7 step A4; Docs/Game/Magic.md, "How it works", step A4; the README here).

    make.py            writes them
    make.py --check    says which file isn't what this writes, and changes nothing

Each spell's head is written: all of its record (`spell`) but its parts and its text. It waits in heads/<element>.json, with the draft's words
for what is missing, until step A5 or A6 gives it its parts: a spell without them must not be among the game's.
"""
import json
import re
import sys

import settled
from drafts import AUGMENTS, ELEMENTS, ENGINE, FOLDER, Stop, read_all

OLD_SPELLS = ENGINE.parent / "old-game" / "objects" / "spells.json"
HEADS = ENGINE / "Tools" / "Spells" / "heads"
DATA = ENGINE / "Assets" / "Data" / "data" / "spells"


def make(folder=FOLDER, old_file=OLD_SPELLS):
    """The heads by id, in the game's order, and the ids of the old spells no draft has: the seven that stay as they were."""
    drafts, old = read_all(folder), json.loads(old_file.read_text("utf-8"))
    places = {spell["name"]: place for place, spell in enumerate(old, 1)}
    ends, heads, kept = {}, {}, {spell["name"]: spell["id"] for spell in old}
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
    return dict(sorted(heads.items(), key=lambda entry: entry[1]["spell"]["order"])), set(kept.values())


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


def files(heads):
    """Every file this writes, by its path, with its bytes: a file of heads for each element that has some."""
    by_element = {element: {id: head for id, head in heads.items() if head["spell"]["element"] == element} for element in ELEMENTS}
    return {HEADS / f"{element}.json": (json.dumps(some, ensure_ascii=False, indent=2) + "\n").encode() for element, some in by_element.items() if some}


def main(arguments):
    if arguments not in ([], ["--check"]):
        sys.exit("usage: make.py [--check]")
    try:
        heads, kept = make()
    except Stop as stop:
        sys.exit(f"make.py: {stop}")
    wanted, wrong = files(heads), []
    if arguments:
        found = {path: path.read_bytes() for path in HEADS.glob("*")}
        wrong += [f"heads/{path.name} isn't what this writes: run Tools/Scripts/make-spells.sh" for path in sorted({*wanted, *found}) if wanted.get(path) != found.get(path)]
    else:
        HEADS.mkdir(exist_ok=True)
        for path in HEADS.glob("*.json"):
            path.unlink()
        for path, content in wanted.items():
            path.write_bytes(content)
    # The seven are the converter's of the game's tests (OldSpells); any other one there would be a spell without its parts, or nobody's.
    wrong += [f"data/spells/{path.name} is none of the {len(kept)} spells kept as they were, and this doesn't write it" for path in sorted(DATA.glob("*")) if path.stem not in kept]
    if wrong:
        sys.exit("\n".join(wrong))
    print(f"{len(heads)} spells wait in Tools/Spells/heads/ for their parts")


if __name__ == "__main__":
    main(sys.argv[1:])
