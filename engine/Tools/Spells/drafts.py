"""Reads the approved drafts of the spells (Docs/Port-Tasks/12_Spell_Rework/: twelve Batch-*.md with the reworked spells, twelve New-*.md
with the new ones), a Draft for each spell.

A heading, a line of the table "At a glance" and the attributes are used to the last word, and a rule line up to its power's bracket: a number
there that nothing uses stops the reading, with the file, the line and what is wrong (Stop). What a rule line says from there on is about the
parts and is not understood here: it waits word by word in `reference` (the bracket) and `rule`, whatever numbers it has, for the files in
parts/ (whole.py). Only what else belongs to the head is looked for in it: a price in HP, the Mana of casts in a row, a fallen enemy that is
used up, the Action Points named again. A share of the caster's maximum HP, or casts in a row, in words that aren't known here stop it too.

Not read: the parts of a file beside "At a glance" and "The spells", which sum up what the spells say themselves; the last column of the table, a
remark (but what a Dragonbreath weakens is compared); a spell's lines "Now", the old game's numbers, and "Why". Its line "[X]", the power's
values at two levels, is held by the game's tests (SpellDraftTests), as is all that is read here.
"""
import re
from dataclasses import dataclass
from pathlib import Path

ENGINE = Path(__file__).resolve().parents[2]
FOLDER = ENGINE / "Docs" / "Port-Tasks" / "12_Spell_Rework"

ELEMENTS = ["basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood"]
ATTRIBUTES = {"Str": "strength", "Vit": "vitality", "Mind": "mind", "Int": "intelligence", "Wis": "wisdom", "Speed": "speed"}
# Spell-Augmentation.md, 5: the attributes in the order of its list, by the words `spell` has for them.
AUGMENTS = {
    "Power": "power", "Resistance penetration": "penetration", "Effect strength": "strength", "Effect duration": "duration", "Effect chance": "chance",
    "Mana cost": "mana", "Summon Vitality": "vitality", "Summon Might": "might", "Summon Speed": "speed",
}
# Whom a spell is for, in the drafts' words, and whom the caster picks then. "An ally" is never the caster: the drafts say "yourself or an
# ally" where it may be, and their tables shorten "an ally (not yourself)" to "an ally".
PICKED = {
    "one target": "enemy", "one target and the others": "enemy", "one target and every Soaked enemy": "enemy", "one target, spreading": "enemy",
    "up to three enemies": "enemy", "all enemies (arcing)": "enemy",
    "all enemies": "nobody", "all enemies (needs a fallen enemy)": "nobody", "random enemies": "nobody", "random enemies over 3 turns": "nobody",
    "yourself": "nobody", "yourself (your next weapon attack)": "nobody", "yourself (your next two weapon attacks)": "nobody",
    "yourself (your next three weapon attacks)": "nobody",
    "yourself or an ally": "ally", "yourself or an ally, fallen or not": "any-ally", "an ally": "other-ally", "an ally (not yourself)": "other-ally",
    "a fallen ally": "fallen-ally", "all allies": "nobody", "all allies but you": "nobody",
    "all enemies; defensive, all allies": "nobody", "all allies; offensive, all enemies": "nobody",
    "an enemy or an ally": "enemy-or-ally", "the whole field": "nobody",
}
# The marks a heading may have behind those words; its line in the table has none of them.
MARKS = [" (new spell)", " (no damage)", " (Dragonbreath)", " (Dragonbreath, no damage)"]
# The one line that a later decision of the user put under a spell (Control Weather). It overrules the lines above it, so its words go along.
CHANGED = "Changed by port task 15 (the user, 2026-11-20, WX4 in `Engine-Plan.md`)"
# A share of your maximum HP that isn't paid for the cast: it heals, it measures something, or it is taken at each of your turns (Immolate).
NO_PRICE = r"(?:plus|regain|hit for) \d+% of your maximum HP|you lose \d+% of your maximum HP at the start of each"


class Stop(Exception):
    """What can't be read or doesn't fit, and where."""

    def __init__(self, file, line, problem):
        super().__init__(f"{file}:{line}: {problem}")


@dataclass
class Power:
    base: int
    primary: str
    primary_ratio: float
    secondary: str
    secondary_ratio: float


@dataclass
class Draft:
    file: str
    line: int  # of its rule line, the one with its cost
    name: str
    element: str
    tier: int
    new: bool
    side: str  # "offensive", "defensive", "summon" …
    target: str
    strikes: bool  # its heading calls it offensive and names enemies as those it is for, without "no damage"
    dragonbreath: bool
    action_points: int
    mana: int
    silver: int | None  # a reworked spell keeps the old game's price
    power: Power | None
    hp_percent: int | None
    repeat_mana_percent: int | None
    uses_fallen: int | None
    augments: list[str]
    weakening: str | None  # of a Dragonbreath, in the draft's words
    reference: str | None  # the bracket behind its power
    rule: str  # its rule line from there on
    description: str
    description_line: int
    changed: str | None  # a later decision, which overrules the rule line and the text where they differ
    changed_line: int | None


def whole(text):
    return int(text.replace(",", ""))


class Line:
    """One line of a draft, read from its start: `take` a pattern, then the next. What is left is for others to say."""

    def __init__(self, file, number, text):
        self.file, self.number, self.left = file, number, text

    def stop(self, problem):
        return Stop(self.file, self.number, problem)

    def take(self, pattern, expected=None):
        """The pattern's groups if the line goes on with it; else None, or a stop if it had to be there."""
        found = re.match(pattern, self.left)
        if found is None and expected is not None:
            raise self.stop(f"expected {expected}, found \"{self.left[:60]}\"")
        if found is not None:
            self.left = self.left[found.end():]
        return found and found.groups()


def read_curve(folder=FOLDER):
    """Spell-Augmentation.md, 8: each tier's reference spell (base, share of the first attribute, share of the second)."""
    file, curve = "Spell-Augmentation.md", {}
    for number, text in enumerate((folder / file).read_text("utf-8").splitlines(), 1):
        if found := re.match(r"\| (\d+) \| (?:Level )?(\d+) \| \d+ \| (\d+) \| (\d\.\d\d) \| (\d\.\d\d) \|", text):
            curve[int(found[1])] = (int(found[3]), float(found[4]), float(found[5]))
    if sorted(curve) != list(range(1, 11)):
        raise Stop(file, number, f"the table of the reference spells has the tiers {sorted(curve)}, not 1 to 10")
    return curve


def read_all(folder=FOLDER):
    """Every spell of the 24 files, the reworked ones first, in the files' order."""
    curve, drafts, seen = read_curve(folder), [], {}
    files = [f"{kind}-{number:02}-{element.capitalize()}.md" for kind in ("Batch", "New") for number, element in enumerate(ELEMENTS, 1)]
    if strange := {path.name for kind in ("Batch", "New") for path in folder.glob(f"{kind}-*.md")} - set(files):
        raise Stop(min(strange), 1, "none of the 24 files of the twelve elements")
    for file in files:
        for draft in read_file(folder, file, curve):
            if draft.name in seen:
                raise Stop(file, draft.line, f"{draft.name} is there already, in {seen[draft.name]}")
            seen[draft.name] = file
            drafts.append(draft)
    return drafts


def read_file(folder, file, curve):
    """The spells of one file. Its table "At a glance" and its part "The spells" must have the same ones."""
    element = file.removesuffix(".md").split("-")[2].lower()
    lines = (folder / file).read_text("utf-8").splitlines()
    part, table, spells, spell, label = None, {}, [], None, None
    for number, text in enumerate(lines, 1):
        if text.startswith("## "):
            part, spell, label = text[3:], None, None
        elif not text.strip():
            continue
        elif part == "At a glance":
            if not text.startswith("| Tier |") and not text.startswith("|---"):
                cells = [cell.strip() for cell in text.strip().strip("|").split("|")]
                if len(cells) != 6:
                    raise Stop(file, number, f"{len(cells)} columns in the table, not 6")
                if cells[1] in table:
                    raise Stop(file, number, f"{cells[1]} is twice in the table")
                table[cells[1]] = (number, cells)
        elif part == "The spells":
            if text.startswith("### "):
                spell, label = (number, text, {}), None
                spells.append(spell)
            elif spell is not None and (found := re.match(r"- \*\*(.+?):\*\* (.+)$", text)):
                label = found[1]
                if label in spell[2]:
                    raise Stop(file, number, f"\"{label}\" is there twice")
                spell[2][label] = (number, found[2])
            elif label is not None and text.startswith("  "):
                spell[2][label] = (spell[2][label][0], spell[2][label][1] + " " + text.strip())
            else:
                raise Stop(file, number, f"no line of a spell: \"{text[:60]}\"")
    if not table or not spells:
        raise Stop(file, len(lines), "no table \"At a glance\" or no part \"The spells\"")
    drafts = []
    for number, heading, labels in spells:
        draft, whom = read_spell(file, element, number, heading, labels, curve)
        if draft.name not in table:
            raise Stop(file, number, f"{draft.name} isn't in the table \"At a glance\"")
        compare_with_table(draft, whom, Line(file, *table.pop(draft.name)))
        drafts.append(draft)
    for name, (number, _) in table.items():
        raise Stop(file, number, f"{name} is in the table and nowhere else")
    return drafts


def read_spell(file, element, number, heading, labels, curve):
    line = Line(file, number, heading)
    name, tier = line.take(r"### (.+): Tier (\d+), ", "\"### <name>: Tier <n>, <whom it is for>\"")
    whom, new = line.left, line.left.endswith(MARKS[0])
    for mark in MARKS:
        whom = whom.removesuffix(mark)
    side, words, target = read_whom(line, whom)

    values = "[X]" if new else "[X], now → reworked"
    said = {"The spell"} if new else {"Now", "Reworked"}
    said |= {"Description", "Augments", "Why"}
    there = set(labels) - {values, CHANGED}
    if there != said:
        raise line.stop(f"{name} has the lines {', '.join(sorted(there))}; expected {', '.join(sorted(said))}")

    rule = Line(file, *labels["The spell" if new else "Reworked"])
    action_points, mana = map(whole, rule.take(r"(\d+) AP, ([\d,]+) Mana", "\"<n> AP, <n> Mana\""))
    silver = whole(rule.take(r", ([\d,]+) silver", "\", <n> silver\"")[0]) if new else None
    power = reference = None
    if (found := rule.take(r"; power ")) is not None:
        power, reference = read_power(rule, curve, int(tier), action_points)
    rule.take(r"\. (?=\S)", "a full stop and what the spell does")
    if found := re.search(r"×|\bpower \d|\d silver|tier's reference", rule.left):
        raise rule.stop(f"\"{rule.left[max(0, found.start() - 20):found.end() + 20]}\" belongs before the full stop: nothing reads it here")

    if (power is None) != (values not in labels):
        raise rule.stop(f"{name} has {'no power' if power is None else 'a power'}, but {'a' if values in labels else 'no'} line \"{values}\"")

    augments = Line(file, *labels["Augments"])
    offered = [augments.take(rf"({'|'.join(AUGMENTS)})(?:, |\.$)", "one of the nine attributes")[0]]
    while augments.left:
        offered.append(augments.take(rf"({'|'.join(AUGMENTS)})(?:, |\.$)", "one of the nine attributes")[0])
    if [one for one in AUGMENTS if one in offered] != offered:
        raise augments.stop("not in the order of the list, or one twice")

    description, = Line(file, *labels["Description"]).take(r'"(.+)"$', "the text between quotation marks")
    # Sudden Heart Attack's "[X] in 1000" is a tenth of the caster's Luck.
    if "[X]" in description.replace("[X] in 1000", "") and power is None:
        raise Stop(file, labels["Description"][0], f"[X] is a spell's power, and {name} has none")

    for again in re.finditer(r"This spell costs (\d) AP|whole turn \((\d) AP\)|\b[Aa] (?:\w+ )?(\d) AP \w", f"{rule.left} {description}"):
        if int(again[1] or again[2] or again[3]) != action_points:
            raise rule.stop(f"\"{again[0]}\", but it costs {action_points} AP")
    changed = at = None
    if CHANGED in labels:
        at, decision = labels[CHANGED]
        if found := re.search(r"\d (AP|Mana|silver)\b|×", decision):
            raise Stop(file, at, f"\"{found[0]}\": a later decision about its head, and nothing reads it here")
        changed = f"{CHANGED}: {decision}"

    dragonbreath = name.startswith("Dragonbreath - ")
    if dragonbreath != (line.left.endswith(MARKS[2]) or line.left.endswith(MARKS[3])):
        raise line.stop("a Dragonbreath says so in its name and behind whom it is for")
    draft = Draft(
        file=file, line=rule.number, name=name, element=element, tier=int(tier), new=new, side=side, target=target,
        strikes=side == "offensive" and re.search("target|enem", words) is not None and "no damage" not in line.left,
        dragonbreath=dragonbreath, action_points=action_points, mana=mana, silver=silver, power=power,
        hp_percent=read_hp_price(rule, mana), repeat_mana_percent=read_repeat(rule), uses_fallen=read_fallen(rule, words),
        augments=[AUGMENTS[one] for one in offered], weakening=read_weakening(rule) if dragonbreath else None,
        reference=reference, rule=rule.left, description=description, description_line=labels["Description"][0], changed=changed, changed_line=at)
    return draft, whom


def read_whom(line, whom):
    """ "offensive, one target": the side, whom it is for, and whom of them the caster picks."""
    if re.fullmatch(r"summon( \(needs (a fallen enemy|fallen enemies)\))?", whom):
        return "summon", "", "nobody"
    side, words = re.fullmatch(r"(?:(offensive|defensive|defensive and offensive|summon-like), )?(.*)", whom).groups()
    if words not in PICKED:
        raise line.stop(f"whom is it for? \"{whom}\"")
    return side or "", words, PICKED[words]


def read_power(rule, curve, tier, action_points):
    """ "6 + Int ×0.33 + Wis ×0.1 (95% of the tier's reference, …)". The three numbers must be that share of the tier's reference spell."""
    attributes = "|".join(ATTRIBUTES)
    base, primary, primary_ratio, secondary, secondary_ratio, bracket = rule.take(
        rf"(\d+) \+ ({attributes}) ×(\d+(?:\.\d+)?) \+ ({attributes}) ×(\d+(?:\.\d+)?) \(([^()]*)\)", "\"<n> + <attribute> ×<n> + <attribute> ×<n> (<n>% of the tier's reference …)\"")
    inside = Line(rule.file, rule.number, bracket)
    share = int(inside.take(r"(\d+)% of the tier's reference", "\"<n>% of the tier's reference\"")[0])
    if tier not in curve:
        raise rule.stop(f"no reference spell of Tier {tier}")
    power = Power(int(base), ATTRIBUTES[primary], float(primary_ratio), ATTRIBUTES[secondary], float(secondary_ratio))
    # As the drafts worked them out: the share times the reference's number, rounded to a whole and to hundredths.
    wanted = tuple(round(number * (share / 100), places) for number, places in zip(curve[tier], (0, 2, 2)))
    if (power.base, power.primary_ratio, power.secondary_ratio) != wanted:
        raise rule.stop(f"{share}% of Tier {tier}'s reference is {wanted[0]:g}, {wanted[1]:g} and {wanted[2]:g}, not {base}, {primary_ratio} and {secondary_ratio}")
    if (found := re.search(r"the (\d) AP rule", bracket)) and int(found[1]) != action_points:
        raise rule.stop(f"\"{found[0]}\", but it costs {action_points} AP")
    if (found := re.search(r"(\d+)% for all (enemies|allies)", bracket)) and found[1] != "75":
        raise rule.stop(f"\"{found[0]}\": it is 75% (SP18)")
    return power, bracket


def read_hp_price(rule, mana):
    """The share of the caster's maximum HP that is paid as it is cast ("Blood price", a transfusion, Soul Bargain)."""
    left = re.sub(NO_PRICE, "", rule.left)
    shares = re.findall(r"\d+% of your maximum HP", left)
    if not shares:
        return None
    found = re.search(r"costs (?P<mana>\d+) Mana and (?P<n>\d+)% of your maximum HP|you lose (?P<lost>\d+)% of your maximum HP", left)
    if found is None or len(shares) > 1:
        raise rule.stop(f"\"{shares[-1]}\": is it a price? It is said in no way known here")
    if found["mana"] and int(found["mana"]) != mana:
        raise rule.stop(f"{found['mana']} Mana here, {mana} at its start")
    return int(found["n"] or found["lost"])


def read_repeat(rule):
    """Lesser Cascade: how much dearer each cast in a row is."""
    found = re.search(r"Each cast in a row \([^()]*\) adds \d+% damage and (\d+)% Mana", rule.left)
    if found is None and "in a row" in rule.left:
        raise rule.stop("casts in a row, said in no way known here")
    return int(found[1]) if found else None


def read_fallen(rule, words):
    """Corpse Burst uses up a fallen enemy, and its heading says that it needs one; for a summon its part says so."""
    needs = "needs a fallen enemy" in words
    if needs != rule.left.startswith("Uses up a fallen enemy"):
        raise rule.stop("its heading says that it needs a fallen enemy, or its line that it uses one up, and the other doesn't")
    return 1 if needs else None


def read_weakening(rule):
    found = re.search(r"Its weakening effect stays \(([^()]*)\)", rule.left)
    if (found is None) != ("no weakening effect" in rule.left):
        raise rule.stop("a Dragonbreath names its weakening, or says that it has none")
    # "which Dragon's Breath lengthens" is said of all of them.
    return re.sub(r", which (the Dragonkin's )?Dragon's Breath lengthens$", "", found[1]) if found else None


def in_the_tables_words(weakening):
    """ "a 15% chance to stun for 1 turn" is "15% stun" in the table, and "all basic stats" are "all stats"."""
    return re.sub(r"^a (\d+%) chance to stun( each)?", r"\1 stun", weakening).replace("all basic stats", "all stats")


def compare_with_table(draft, whom, row):
    """The spell's line in "At a glance" says the same; the last column is only a remark, but a Dragonbreath's names its weakening."""
    tier, _, short, action_points, mana, remark = row.left
    if short not in (whom, re.sub(r" \([^()]*\)$", "", whom)):
        raise row.stop(f"{draft.name} is for \"{short}\" here, for \"{whom}\" below")
    for what, here, below in (("Tier", tier, draft.tier), ("AP", action_points, draft.action_points), ("Mana", mana, draft.mana)):
        if here != str(below):
            raise row.stop(f"{draft.name}: {what} {here} here, {below} below")
    named = re.match(r"(.+?) kept \(Dragonbreath\)", remark)
    # The table may leave out for how long.
    if (named is None) != (draft.weakening is None) or named and not re.fullmatch(
            re.escape(named[1]) + r"( for \d turns?)?( on every enemy)?", in_the_tables_words(draft.weakening)):
        raise row.stop(f"{draft.name} weakens by \"{named and named[1]}\" here, by \"{draft.weakening}\" below")
