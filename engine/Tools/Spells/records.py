"""Records as the engine writes them: the fields in its order, those that must be there with their usual value, the versions in `$types`. All of it
is read from the engine's own layouts (Tests/Statventure.Game.Tests/Data/Records/Layouts/), which its tests hold to the code.
"""
import functools
import json
import re
from dataclasses import dataclass

from drafts import ENGINE

LAYOUTS = ENGINE / "Tests" / "Statventure.Game.Tests" / "Data" / "Records" / "Layouts"


class Unwritable(Exception):
    """What no record of the engine is."""


@dataclass(frozen=True)
class Field:
    name: str
    type: str
    needed: bool  # it has no usual value
    usual: object  # None: it is left out when nothing is said


@dataclass(frozen=True)
class Layout:
    version: int
    fields: tuple[Field, ...]
    kinds: frozenset[str] | None  # of a union


@functools.cache
def layout(name):
    # A blank line between two versions; the last one counts.
    head, *lines = (LAYOUTS / f"{name}.txt").read_text("utf-8").strip().split("\n\n")[-1].splitlines()
    version, union = re.fullmatch(rf"{re.escape(name)} (\d+)( union)?", head).groups()
    if union:
        return Layout(int(version), (), frozenset(line.split()[1] for line in lines))
    fields = [re.fullmatch(r"  \d+ (\w+): (.+?)(?: \((required)\)| = (.+))", line).groups() for line in lines]
    return Layout(int(version), tuple(Field(field, type, needed is not None, None if needed else json.loads(usual)) for field, type, needed, usual in fields), None)


def written(name, said, types):
    """The record `said` (field by field, in any order) as the engine writes it. The versions of all that is in it go into `types`, as they come up."""
    shape, kind = layout(name), name
    types.setdefault(name, shape.version)
    if shape.kinds is not None:
        kind, said = said.get("$type"), {field: value for field, value in said.items() if field != "$type"}
        if kind not in shape.kinds:
            raise Unwritable(f"\"{kind}\" is no {name}")
        shape = layout(kind)
        types.setdefault(kind, shape.version)
    if strange := sorted(said.keys() - {field.name for field in shape.fields}):
        raise Unwritable(f"{kind} has no field \"{strange[0]}\"")
    record = {"$type": kind} if kind != name else {}
    for field in shape.fields:
        value = said.get(field.name, field.usual)
        if value is None:
            if field.needed:
                raise Unwritable(f"{kind} needs \"{field.name}\"")
        else:
            record[field.name] = written_value(field.type.removesuffix("?"), value, types)
    return record


def written_value(type, value, types):
    if found := re.fullmatch(r"list<(.+)>", type):
        return [written_value(found[1], one, types) for one in value]
    if isinstance(value, dict):
        return written(type, value, types)
    # 1, not 1.0.
    return int(value) if isinstance(value, float) and value == int(value) else value
