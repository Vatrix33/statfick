# How finely the anime family's figures are made: every count of rings and of points around them the builders use, by
# piece. FULL is the fit bodies as the user approved them (GP-11j, 2026-12-02: the manager's builders' own numbers), the
# level the family builds. GM3-P24 sets the budgets of a lighter level after GM3 step 2's lighten trial: until then
# there is no other level here (the trial's numbers stay in its scratch). A builder reads the numbers in use through
# `count` and `share`; `use` sets them for one build (figure.py does, from the manifest's level).
FULL = {
    "head": {"around": 176, "rows": 62, "crown": 26, "rows.man": 64},   # rows over the chin to the widest ring, then the crown's
    "ear": {"around": 20, "rows": 12, "inner.around": 16, "inner.rows": 8},
    "neck": {"rings": 14, "around": 28},
    "torso": {"around": 128, "rows": 90},                               # the bare trunk under the top and the shorts
    "top": {"around": 128, "rows": 78},
    "shorts": {"around": 96, "rows": 26, "band": 4},
    "arm": {"rings": 44, "around": 20},
    "palm": {"rings": 10, "around": 16},
    "finger": {"rings": 14, "around": 10},
    "leg": {"rings": 110, "around": 24},                                # the rings along the whole leg's path, of which each piece takes its share
    "foot": {"rings": 30, "around": 24},
    "cap": {"around": 144, "rows": 44},                                 # the hair's ground coat
    "lock": {"rings": 1.0, "around": 10},                               # a lock's rings: this share of its own count
}

LEVELS = {"full": FULL}

_now = FULL


def use(level):
    """The numbers of `level` (a name in LEVELS, or a table of FULL's form) for the builds that follow."""
    global _now
    _now = LEVELS[level] if isinstance(level, str) else level


def count(piece, what):
    return _now[piece][what]


def share(piece, what, full_count):
    """A count given as a share of a piece's own number (a lock's rings): the full count as it is at 1."""
    factor = _now[piece][what]
    return full_count if factor == 1.0 else max(4, round(full_count * factor))
