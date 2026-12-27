"""What the files in parts/ are written with: a Whole for each spell, the numbers on their way from its draft into its record, and the parts."""
import json
import re
from collections.abc import Callable
from dataclasses import dataclass, field

import patterns
from drafts import ENGINE


@dataclass(frozen=True)
class Whole:
    """
    What makes a spell of a head: its draft's rule word by word with a name for each number, the parts made of those numbers, and its text.

    The rule is quoted as the draft has it, but without what the old game had: "(was 20%)", "(new; was …)", "(new)", "(kept)" are left out.
    `{turns}` stands for a number, in digits or as a word (half, twice, three), and the function `parts` gets it under that name. A name twice
    is the same number twice. `{spell.actionPoints}` is one the head has already. `{status}` (`{status_2}` …) and `{grows}` stand for a whole phrase that many spells have (patterns.py).

    The text is the approved one, with a place for each number a part has, as `spell.description` writes them (`{power}` for [X], `{2.turns}`).
    A number that stays a word is written `<twice|stacks>`: the word, and the place whose number it says, or the places whose numbers it adds up
    (`<twice|2.stacks+3.stacks>`); `<once|=stacks>`, a number the rule names so and no part writes down. `<each>` is such a number in digits, written
    into the text as it is.
    """
    rule: str
    parts: Callable[..., list]
    text: str
    # What the bracket behind the power says after the tier's share and the rules many spells have, quoted in the same way.
    reference: str = ""
    # Numbers that follow from others: the name, and how. `tier_share` is the share of the tier's reference.
    follows: dict[str, Callable[..., float]] = field(default_factory=dict)
    # Numbers no part has: the name, and why.
    left_out: dict[str, str] = field(default_factory=dict)
    # Words of the approved text that can't stay, and what stands there instead. The user approves them as one list.
    changed: dict[str, str] = field(default_factory=dict)
    # What an answer of the user put behind the approved text.
    added: str = ""
    # What the user decided later about the spell, as its draft has it under the spell, quoted in the same way. It overrules the rule and the approved text: `rule` is empty then, and the text a new one.
    later: str = ""
    # Numbers of such a new text that an answer gave and no part has: `<hours>`.
    answers: dict[str, "Number"] = field(default_factory=dict)
    # A number word of a spell that offers ranks of just such a number: why they don't raise this one.
    fixed: dict[str, str] = field(default_factory=dict)
    # Questions the user hasn't answered yet; the record is written as recommended.
    open: tuple[str, ...] = ()


@dataclass(frozen=True)
class Number:
    """A number with where it is from: the names it had in the rule, or the words of the draft that say it, or the answer that gave it."""
    value: float
    names: frozenset[str] = frozenset()
    words: str | None = None
    answer: str | None = None
    silent: bool = False  # it is what the engine takes when nothing is said, so it isn't written

    def __neg__(self):
        return self * -1

    def __mul__(self, factor):
        return Number(round(self.value * factor, 9), self.names, self.words, self.answer)

    def plus(self, more):
        return Number(self.value + more, self.names, self.words, self.answer)

    def unless(self, usual):
        return Number(self.value, self.names, self.words, self.answer, self.value == usual)


@dataclass(frozen=True)
class Id:
    """An id with a number of the rule in it."""
    value: str
    names: frozenset[str]


def said(value, words):
    """A number the draft says without a digit or a number word: "your next attack" is one."""
    return Number(value, words=words)


def answered(value, answer):
    """A number that no draft has and an answer gave."""
    return Number(value, answer=answer)


ALL = said(100, "[X]")


def part(kind, to=None, **fields):
    """A part of a spell. `while_` is its `while`."""
    return {"$type": f"spell.{kind}", "to": to} | {name.rstrip("_"): value for name, value in fields.items()}


def effect(kind, **fields):
    return {"$type": f"effect.{kind}"} | fields


def hit(to="target", **fields):
    return part("damage", to, **{"percent": ALL} | fields)


def barrier(to, turns, **fields):
    return part("barrier", to, **{"percent": ALL, "turns": turns} | fields)


def lasting(to, lasts, turns=None, **fields):
    return part("lasting", to, effect=lasts, turns=turns, **fields)


def stun(to, chance, turns, **fields):
    return part("hold", to, as_="stunned", chance=chance, turns=turns, **fields)


def trigger(to, at, then, **fields):
    return part("trigger", to, at=at, then=then, **fields)


def summon(creature, grows, **fields):
    return part("summon", creature=creature, mostActive=said(1, "One at a time"), **grows, **fields)


def of_level(creature, level):
    """The id of a creature by its level, as the old game's are."""
    return Id(f"{creature}-level-{level.value:g}", level.names)


def reaction(name):
    """A reaction of the statuses as the game has it."""
    return json.loads((ENGINE / "Assets" / "Data" / "data" / "battle" / "reactions" / f"{name}.json").read_text("utf-8"))


def status_record(name):
    """A status as the game has it."""
    return json.loads((ENGINE / "Assets" / "Data" / "data" / "battle" / "statuses" / f"{name}.json").read_text("utf-8"))


def number_of(word):
    """What a number says that stands in a draft, in digits or as a word."""
    return patterns.WORDS[word.lower()] if word.lower() in patterns.WORDS else float(word.replace(",", ""))


@dataclass(frozen=True)
class Status:
    """A status as a phrase of the rule gives it. To whom, the part says."""
    status: str
    chance: Number | None
    stacks: Number | None
    turns: Number | None
    share: Number | None

    def on(self, to, **fields):
        """The part that puts it on somebody. What the phrase leaves open is given here (`sharePercent=answered(…)`)."""
        said = {"chance": self.chance, "stacks": self.stacks and self.stacks.unless(1), "turns": self.turns, "sharePercent": self.share}
        return part("status", to, status=self.status, **{name: value for name, value in said.items() if value is not None}, **fields)


def read_phrase(name, text):
    """What a phrase many spells have (patterns.py) says at the beginning of `text`: the thing itself, its numbers by name, the words it took; or None."""
    kind = re.sub(r"_\d$", "", name)
    found = next(filter(None, (re.match(pattern, text) for pattern in patterns.PHRASES[kind])), None)
    if found is None:
        return None
    groups = found.groupdict()
    numbers = {group: Number(number_of(value), frozenset([f"{name}.{group}"])) for group, value in groups.items() if value is not None and group != "status"}
    named = {f"{name}.{group}": number for group, number in numbers.items()}
    if kind == "status":
        return Status(patterns.STATUSES[groups["status"]], *(numbers.get(group) for group in ("chance", "stacks", "turns", "share"))), named, found[0]
    return numbers, named, found[0]
