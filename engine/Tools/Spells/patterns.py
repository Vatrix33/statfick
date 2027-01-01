"""The phrases that many rule lines have, and how the drafts write numbers and name the statuses."""

# The number words of the drafts. "One" is none of them (it says whom: "one enemy", "each one"), nor is "at once"; "second" says which.
WORDS = {
    "half": 0.5, "halved": 0.5, "quarter": 0.25, "third": 1 / 3, "fifth": 0.2, "tenth": 0.1, "twice": 2, "double": 2, "doubled": 2, "tripled": 3, "once": 1,
    "two": 2, "three": 3, "four": 4, "five": 5, "six": 6, "seven": 7, "eight": 8, "nine": 9, "ten": 10,
}
WORD = rf"(?<![\w-])(?<!\bat )(?:{'|'.join(WORDS)})(?![\w-])"
DIGITS = r"\d+(?:,\d{3})*(?:\.\d+)?(?![\w.,]*\d)"
# "SP29", "GM7-8", "task 10", "`15_Weather/weather-list.md`": a decision's name, a port task's or a file's, not a number.
LABEL = r"\b(?:[A-Z]+\d+(?:-\d+)?|task \d+)\b|`[^`]*`"

STATUSES = {
    word: status for status, words in {
        "exposed": "Expose Exposes Exposed", "burning": "Burn Burns Burning", "soaked": "Soak Soaks Soaked", "cracked": "Crack Cracks Cracked",
        "off-balance": "Off-Balance", "shocked": "Shock Shocks Shocked", "chilled": "Chill Chills Chilled", "blessed": "Bless Blesses Blessed",
        "hexed": "Hex Hexes Hexed", "rooted": "Root Roots Rooted", "withered": "Wither Withers Withered", "bleeding": "Bleed Bleeds Bleeding",
    }.items() for word in words.split()
}
_STATUS = rf"(?:\*\*)?(?P<status>{'|'.join(STATUSES)})\b(?:\*\*)?"
_WHOM = r"(?:the target|its target|their target|it|them|you|every enemy struck|each)"
_STACKS = r"(?P<stacks>\d+) stacks?"
_TURNS = r"(?P<turns>\d+) turns?"
_BORROWED = r"[A-Z][a-z]+'s status, borrowed, SP\d+"
_WHOSE = rf"(?: \({_BORROWED}\))?"
_HOW_LONG = rf"(?: (?:\((?:{_BORROWED}; )?|with ){_STACKS}\)?)?(?: for {_TURNS}(?:,? (?:\(|for )(?P<share>\d+)% of the hit each turn\)?)?)?"

PHRASES = {
    # "A 15% chance to **Expose** the target (1 stack) for 2 turns", "a 40% chance to be **Chilled** (1 stack, 2 turns)", "each enemy struck has a 25% chance to be **Exposed** …" (from "a" on),
    # "a 30% chance to set the target **Burning** for 2 turns (15% of the hit each turn)", "always **Exposes** the target with 2 stacks for 3 turns",
    # "a 30% chance to be **Hexed** (Dark's status, borrowed, SP60; 1 stack) for 3 turns". A few lines have the status without its stars.
    "status": [
        rf"[Aa]n? (?P<chance>\d+)% chance to (?:be )?{_STATUS}(?: {_WHOM})? \({_STACKS}, {_TURNS}\)",
        rf"[Aa]n? (?P<chance>\d+)% chance to (?:be (?:set |put |knocked |staggered )?|(?:set|put|make|brand|drag|knock) {_WHOM} )?{_STATUS}(?: {_WHOM})?{_WHOSE}{_HOW_LONG}",
        rf"[Aa]lways (?:set |put |(?:sets|puts|makes) {_WHOM} )?{_STATUS}(?: {_WHOM})?{_WHOSE}{_HOW_LONG}",
    ],
    # What a summon gains of its summoner's power, all of them the same way (SP29); its spells do too where only its attacks are named (L7).
    "grows": [r"its maximum HP rises by (?P<maxHpOfPower>\d+)% of \[X\] and every attack(?: and spell)? it makes by (?P<hitsOfPower>\d+)% of \[X\](?: \(SP29[^()]*\))?"],
}
