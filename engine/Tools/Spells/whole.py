"""Joins a head with its parts and its text (parts/<element>.py) to the whole record of the spell.

Nothing of the draft gets lost on the way, and nothing is added: the quoted rule must be the draft's word by word; each number in it, in digits or
as a word, gets into a part, follows from others or is named as left out with the reason; each number of a part is from the rule, from words of
the draft or from an answer; the text with the parts' numbers in its places is the approved one. Where a later decision of the user, which the
draft has under the spell, overrules the rule and the text, that decision is quoted instead, and each number of the new text is from somewhere.
"""
import inspect
import re

import patterns
from drafts import CHANGED, Stop
from patterns import DIGITS, LABEL, WORD
from records import Unwritable, written
from words import Id, Number, Whole, number_of, read_phrase

# What drafts.py and the head have used of the bracket behind the power.
REFERENCE = r"(?P<share>\d+)% of the tier's reference(?:, the \d AP rule)?(?: on an all-enemies spell)?(?:, \d+% for all (?:enemies|allies))?"
# What counts things, and what a summon gains of the power: no rank raises it.
COUNTS = {"strikes", "stacks", "uses", "usesEachTurn", "attacks", "hits", "count", "mostActive", "every", "actionPoints", "reactionStrength", "maxHpOfPower", "hitsOfPower"}
COUNT_THEIR_AMOUNT = {"spell.dispel", "spell.cure"}


def without_the_old(rule):
    """The rule without what the old game had and without the marks of what is new or kept."""
    rule = re.sub(r"\s*\((?:(?:new|kept)[;:,]? )?[Ww]as:? [^()]*\)", "", rule)
    rule = re.sub(r"\s*\((?:new|kept)\)", "", rule)
    rule = re.sub(r"(?<=\.) Was [^().]*\.$", "", rule)
    return re.sub(r"[,;] was [^()]*(?=\))", "", rule)


def bare_numbers(text):
    """The numbers in digits and the number words of a text, as they stand there."""
    return [found[0] for found in re.finditer(rf"{DIGITS}|{WORD}", re.sub(LABEL, "", text), re.IGNORECASE)]


def join(draft, spell, whole, where):
    """The record of `draft`: its head `spell` with the parts and the text of `whole`, which stands at `where` (file, line)."""
    joined = Joined(draft, spell, whole, where)
    joined.read()
    joined.build()
    joined.write_text()
    return joined.record


class Joined:
    def __init__(self, draft, spell, whole, where):
        self.draft, self.spell, self.whole, self.where = draft, spell, whole, where
        self.numbers = {}  # by name, a phrase's by "status.turns"
        self.values = {}  # what `parts` is called with
        self.record = None

    def stop(self, problem):
        """Something is wrong in the file of the parts."""
        return Stop(*self.where, f"{self.draft.name}: {problem}")

    def broken(self, problem, line=None):
        """Something in the draft isn't what the parts say."""
        file, number = self.where
        return Stop(self.draft.file, line or self.draft.changed_line or self.draft.line, f"{self.draft.name}: {problem} ({file}:{number})")

    # The rule.

    def read(self):
        if self.draft.changed is None:
            if self.whole.later or self.whole.answers:
                raise self.stop("a later decision is quoted, and its draft has none")
            self.quoted("rule", self.whole.rule, without_the_old(self.draft.rule))
        elif not self.whole.later or self.whole.rule or self.whole.changed or self.whole.added:
            raise self.stop("a later decision overrules its rule and its text: that one is quoted, and the text is a new one")
        else:
            self.quoted("later decision", self.whole.later, self.draft.changed.removeprefix(f"{CHANGED}: "))
        if self.draft.reference is not None:
            found = re.match(REFERENCE, self.draft.reference)
            self.numbers["tier_share"] = Number(float(found["share"]))
            left = self.draft.reference[found.end():]
            if self.whole.reference or bare_numbers(left):
                self.quoted("reference", self.whole.reference, left)
        elif self.whole.reference:
            raise self.stop("a reference is quoted, and its draft has no power")

    def quoted(self, what, quote, left):
        """Reads the draft's words by the quote: they are the same, and each name in it takes a number."""
        for literal, name in re.findall(r"([^{}]*)(?:\{([\w.]+)\}|$)", quote):
            if not left.startswith(literal):
                same = next(i for i in range(len(literal)) if literal[i:i + 1] != left[i:i + 1])
                raise self.broken(f"its {what} goes on with \"{left[max(0, same - 20):same + 40]}\", the parts with \"{literal[max(0, same - 20):same + 40]}\"")
            if bare := bare_numbers(literal):
                raise self.stop(f"nothing uses the \"{bare[0]}\" of its {what}, \"{literal.strip()}\": give it a name")
            left = left[len(literal):]
            if not name:
                continue
            if re.sub(r"_\d$", "", name) in patterns.PHRASES:
                read = read_phrase(name, left)
                if read is None:
                    raise self.broken(f"\"{left[:80]}\" is no phrase that {{{name}}} knows")
                self.values[name], numbers, taken = read
                self.numbers |= numbers
            else:
                found = re.match(rf"{DIGITS}|{WORD}", left, re.IGNORECASE)
                if found is None:
                    raise self.broken(f"a number is expected for {{{name}}}, and its {what} has \"{left[:40]}\"")
                taken, number = found[0], Number(number_of(found[0]), frozenset([name]))
                before = self.spell.get(name.removeprefix("spell.")) if name.startswith("spell.") else self.numbers[name].value if name in self.numbers else number.value
                if before != number.value:
                    raise self.broken(f"{{{name}}} is {before or 0:g} before, and {taken} in \"{literal[-20:]}{left[:20]}\"")
                if not name.startswith("spell."):
                    self.values[name] = self.numbers[name] = number
            left = left[len(taken):]
        if left:
            raise self.broken(f"its {what} goes on with \"{left[:60]}\", and the parts don't")

    # The parts.

    def build(self):
        asked = inspect.signature(self.whole.parts).parameters
        if strange := [name for name in asked if name not in self.values]:
            raise self.stop(f"its parts ask for {strange[0]}, which its rule doesn't name")
        used = set()
        parts = self.plain(self.whole.parts(**{name: self.values[name] for name in asked}), "parts", used)
        for name, how in self.whole.follows.items():
            if name not in self.numbers:
                raise self.stop(f"{name} follows from others, and its rule doesn't name it")
            asked = inspect.signature(how).parameters
            follows = how(**{one: self.numbers[one].value for one in asked})
            if follows != self.numbers[name].value:
                raise self.broken(f"{{{name}}} is {self.numbers[name].value:g}, but {follows:g} follows from {', '.join(f'{one} {self.numbers[one].value:g}' for one in asked) or 'the data'}")
        for name in [*self.numbers]:
            places = [name in used, name in self.whole.follows, name in self.whole.left_out]
            if not any(places) and name != "tier_share":
                raise self.broken(f"the {self.numbers[name].value:g} ({name}) of its rule is in no part, and nothing says why")
            if sum(places) > 1:
                raise self.stop(f"{name} is more than one of: in a part, following from others, left out")
        if strange := self.whole.left_out.keys() - self.numbers.keys():
            raise self.stop(f"{min(strange)} is left out, and its rule doesn't name it")
        try:
            # The text's places are looked up in the parts, so it comes after them.
            self.record = {**self.spell, "parts": parts, "description": ""}
            self.record.pop("$types")
            self.check_fields()
        except Unwritable as problem:
            raise self.stop(str(problem)) from None

    def check_fields(self):
        types = {}
        record = written("spell", self.record, types)
        self.record = {"$types": types, **record}

    def plain(self, value, path, used):
        """The parts with plain numbers in them. Each must be from somewhere; the names they had in the rule go into `used`."""
        if isinstance(value, dict):
            made = {name: self.plain(one, f"{path}.{name}", used) for name, one in value.items() if one is not None}
            return {name: one for name, one in made.items() if one is not None}
        if isinstance(value, list):
            return [self.plain(one, f"{path}[{i}]", used) for i, one in enumerate(value)]
        if isinstance(value, Id):
            used |= value.names
            return value.value
        if isinstance(value, Number):
            used |= value.names
            if value.words is not None and value.words not in f"{self.draft.rule}\n{self.draft.description}":
                raise self.broken(f"the {value.value:g} at {path} is there for \"{value.words}\", and its draft doesn't say that")
            return None if value.silent else value.value
        if isinstance(value, bool | str):
            return value
        raise self.stop(f"the {value!r} at {path} is from nowhere: take it from the rule, or name the words or the answer it is from")

    # The text.

    def write_text(self):
        """The approved text with the parts' numbers in its places; then the words that can't stay are changed, and what an answer added comes behind it."""
        if self.whole.later:
            self.write_new_text()
            return
        text, left, line = self.whole.text, self.draft.description, self.draft.description_line
        for literal, place, word, of, name in re.findall(r"([^{}<>]*)(?:\{([\w.]+)\}|<([\w-]+)\|(=?[\w.+]+)>|<(\w+)>|$)", text):
            if not left.startswith(literal):
                same = next(i for i in range(len(literal)) if literal[i:i + 1] != left[i:i + 1])
                raise self.broken(f"its text goes on with \"{left[max(0, same - 20):same + 40]}\", the parts' with \"{literal[max(0, same - 20):same + 40]}\"", line)
            open_words = literal
            for change in self.whole.changed:
                open_words = open_words.replace(change, "")
            if bare := bare_numbers(open_words):
                raise self.stop(f"the \"{bare[0]}\" of its text, \"{literal.strip()}\", is no place and is bound to none")
            left = left[len(literal):]
            if place == "power":
                taken = "[X]"
                if not left.startswith(taken):
                    raise self.broken(f"its text has \"{left[:30]}\" where the parts have {{power}}", line)
            elif place or word:
                found = re.match(rf"{DIGITS}|{WORD}", left, re.IGNORECASE)
                taken = found[0] if found else ""
                ranks, value = self.worded(of) if word else self.number_at(place)
                if word and taken.lower() != word.lower() or not self.says(taken, value, word):
                    raise self.broken(f"its text has \"{taken or left[:20]}\" where the parts have {abs(value):g}, {{{place or of}}}", line)
                if word and ranks and word not in self.whole.fixed:
                    raise self.stop(f"\"{word}\" can't stay a word: ranks of {ranks} raise its number ({of})")
            elif name:
                taken = f"{self.named(name):g}"
                if not re.match(rf"{re.escape(taken)}(?![\d.,]*\d)", left):
                    raise self.broken(f"its text has \"{left[:20]}\" where its rule has {taken}, <{name}>", line)
            else:
                taken = ""
            left = left[len(taken):]
            # The unit is behind the number in the draft; a place shows it by itself.
            if place and place != "power" and left.startswith("%"):
                left = left[1:]
        if left:
            raise self.broken(f"its text goes on with \"{left[:60]}\", and the parts' doesn't", line)
        for old, new in self.whole.changed.items():
            if text.count(old) != 1:
                raise self.stop(f"\"{old}\" is to be changed, and is {text.count(old)} times in its text")
            text = text.replace(old, new)
        text += self.whole.added
        for new in [*self.whole.changed.values(), self.whole.added]:
            for place in re.findall(r"\{([\w.]+)\}", new):
                self.number_at(place)
        text = re.sub(r"<([\w-]+)\|=?[\w.+]+>", r"\1", text)
        self.record["description"] = re.sub(r"<(\w+)>", lambda found: f"{self.numbers[found[1]].value:g}", text)

    def write_new_text(self):
        """The text of a spell whose approved one no longer holds. There is none to compare it with, but no number in it is from nowhere."""
        text, named = self.whole.text, {*re.findall(r"<(\w+)>", self.whole.text)}
        if bare := bare_numbers(re.sub(r"\{[\w.]+\}|<\w+>", "", text)):
            raise self.stop(f"the \"{bare[0]}\" of its new text is no place, and nothing says where it is from")
        if unused := self.whole.answers.keys() - named:
            raise self.stop(f"an answer gave {min(unused)}, and its new text doesn't have it")
        for place in re.findall(r"\{([\w.]+)\}", text):
            self.number_at(place)
        self.record["description"] = re.sub(r"<(\w+)>", lambda found: f"{self.named(found[1]):g}", text)

    def named(self, name):
        number = self.numbers.get(name) or self.whole.answers.get(name)
        if number is None:
            raise self.stop(f"{name} is in its text, and its rule doesn't name it")
        return number.value

    @staticmethod
    def says(taken, value, word):
        """Whether the draft's number is the record's. The record has no sign in a text, and a share as a word is one of 1, not of 100."""
        if not taken:
            return False
        said = number_of(taken)
        return said == abs(value) or bool(word) and round(said * 100, 9) == abs(value)

    def worded(self, of):
        """What a word of the text stands for: a number of the rule by its name, or that of a place, or of several places together."""
        if of.startswith("="):
            return None, self.named(of[1:])
        found = [self.number_at(place, a_word=True) for place in of.split("+")]
        return next((ranks for ranks, _ in found if ranks), None), sum(value for _, value in found)

    def number_at(self, place, a_word=False):
        """The ranks that raise the number a place of the text stands for, if the spell offers such, and the number. It is looked up as the game does (SpellPlaces.Of)."""
        *way, name = place.split(".")
        parts, one = self.record["parts"], None
        for step in way:
            if not step.isdecimal() or not 0 < int(step) <= len(parts):
                raise self.stop(f"no part of it is {{{place}}}")
            one = parts[int(step) - 1]
            parts = inside(one)
        found = in_part(one, name) if one else next(filter(None, (in_part(part, name) for part in parts)), None)
        if found is None and not way:
            found = in_fields(self.record, name)
        if found is None and a_word and name == "stacks" and one and one["$type"] == "spell.status":
            # One stack, which the record doesn't write; so a place in braces finds none.
            return None, 1
        if found is None:
            raise self.stop(f"no part has a number for {{{place}}}")
        kind, field, value = found
        counts = field in COUNTS or field == "amount" and kind in COUNT_THEIR_AMOUNT
        ranks = None if counts else {"turns": "duration", "chance": "chance", "mana": "mana", "penetration": "penetration"}.get(field, "strength")
        return ranks if ranks in self.spell["augments"] else None, value


def inside(part):
    return part.get("while") or part.get("then") or []


def in_fields(record, name):
    for field, value in record.items():
        if (field.removesuffix("Percent") if field != "Percent" else field) == name and isinstance(value, int | float) and not isinstance(value, bool):
            return record.get("$type"), field, value
    return None


def in_part(part, name):
    # The second thing it adds has the same names with a 2 behind.
    more, of_more = [*(part.get("more") or []), {}, {}][name.endswith("2")], name.removesuffix("2")
    return (in_fields(part, name) or in_fields(part.get("effect") or {}, name) or in_fields(part.get("when") or {}, name)
            or in_fields(more, {"more": "percent", "most": "most"}.get(of_more, "")) or in_fields(more.get("when") or {}, of_more)
            or next(filter(None, (in_part(one, name) for one in inside(part))), None))
