"""make-spells.sh --self-test: breaks a scratch copy of the drafts in one place at a time, then the parts of a spell in one thing at a time.
Each time the script must stop, and name the file, the line and what is wrong there. Then it breaks the files it has written, which --check
must see. Prints each case as ok or FAILED; ends with 1 if any failed."""
import contextlib
import dataclasses
import io
import itertools
import shutil
import sys
import tempfile
from pathlib import Path

import make
from drafts import FOLDER, Stop
from parts.wind import SPELLS
from words import Whole, answered, barrier, effect, hit, lasting, part, said

BASIC, FIRE, WATER, EARTH = "Batch-01-Basic.md", "Batch-02-Fire.md", "Batch-03-Water.md", "Batch-04-Earth.md"
WIND, ICE, BLOOD = "Batch-05-Wind.md", "Batch-07-Ice.md", "Batch-12-Blood.md"
NEW_BASIC, NEW_FIRE, NEW_ICE, NEW_DEATH = "New-01-Basic.md", "New-02-Fire.md", "New-07-Ice.md", "New-11-Death.md"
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
    ("other words in a later decision", WIND, {"for its 15 turns; and it is": "for its 15 rounds; and it is"}, "Control Weather: its later decision goes on with \"", "- **Changed by port task 15"),
    ("a later decision that goes on", WIND, {"when the weather is built (WX12).": "when the weather is built (WX12). It lasts 3 days."},
     "Control Weather: its later decision goes on with \" It lasts 3 days.\", and the parts don't", "- **Changed by port task 15"),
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
    # A draft that says something else than the parts of its spell.
    ("other words in a rule", BASIC, {"Ignores all resistance and barriers": "Ignores all resistance and shields"}, "Absolute Aether: its rule goes on with \" all resistance and shields.\", the parts with \" all resistance and barriers.\" (parts/basic.py:"),
    ("a rule that goes on", BASIC, {"Always **Exposes** every enemy struck (1 stack) for 2 turns (was": "Always **Exposes** every enemy struck (1 stack) for 2 turns. It takes 3 AP from each (was"},
     "Aether Nova: its rule goes on with \" It takes 3 AP from each.\", and the parts don't"),
    ("what a spell was, in a sentence that says more", FIRE, {"on a spell). Was a heal": "on a spell). Also a heal"}, "Flame Rebirth: its rule goes on with \" Also a heal and +15% Fire"),
    ("a phrase in other words", BASIC, {BOLT + " chance to **Expose** the target": BOLT + " chance of **Exposing** the target"}, "is no phrase that {status} knows"),
    ("a bracket of a phrase in another order", NEW_ICE, {"melee attackers have a 40% chance to be **Chilled** (1 stack, 2 turns)": "melee attackers have a 40% chance to be **Chilled** (2 turns, 1 stack)"},
     "Frost Armor: its rule goes on with \" (2 turns, 1 stack).\""),
    ("a number that is none any more", BASIC, {"+8% for 3 turns": "+8% for some turns"}, "Reinforce: a number is expected for {turns}, and its rule has \"some turns"),
    ("another number in a rule than in its text", BASIC, {BOLT: but(BOLT, "A 15%", "A 25%")}, "Spell Bolt: its text has \"15\" where the parts have 25, {chance}", '- **Description:** "A bolt of raw Mana'),
    ("another limit of HP in a rule than in its text", WATER, {"more on a target below 30% of its HP": "more on a target below 35% of its HP"}, "Surging Cure: its text has \"30\" where the parts have 35, {hpBelow}",
     '- **Description:** "Restore [X] HP plus 5%'),
    ("another number in a text than a part adds second", ICE, {"Chilled ones take 10% more for each stack": "Chilled ones take 15% more for each stack"}, "Shatterstorm: its text has \"15\" where the parts have 10, {more2}"),
    ("another number word in a text", BASIC, {'"Rain five bolts': '"Rain six bolts'}, "its text has \"six\" where the parts have 5, {strikes}"),
    ("a stack more in a text than two parts have together", EARTH, {"a 40% chance to Crack it twice": "a 40% chance to Crack it three times"}, "Seismic Crown: its text has \"three\" where the parts have 2, {2.stacks+3.stacks}",
     '- **Description:** "Fracture the ground'),
    ("another growth of a summon, without a decision's name", EARTH, {"every attack it makes by 25% of [X]; each of its hits": "every attack it makes by 30% of [X]; each of its hits"},
     "Summon - Stone Giant: its text has \"quarter\" where the parts have 30, {hitsOfPower}", '- **Description:** "Summon a friendly Stone Giant'),
    ("half as a word where it is a third", BASIC, {"your next turn for half of [X]": "your next turn for a third of [X]"}, "a number is expected for {share}, and its rule has \"a third of [X]", "- **Reworked:** 3 AP, 96 Mana"),
    ("a number the text leaves open", BASIC, {"it deals 20% more for each different": "it deals 25% more for each different"}, "its text has \"25% more"),
    ("other words in a text", BASIC, {'"Rend all enemies for': '"Rend every enemy for'}, "Arcane Sundering: its text goes on with \"Rend every enemy"),
    ("a text that goes on", BASIC, {"tear away each one's newest buff.": "tear away each one's newest buff. It costs 3 AP."}, "its text goes on with \" It costs 3 AP.\", and the parts' doesn't"),
    ("a text without its power", BASIC, {"absorbs the next [X] damage you take": "absorbs the next 90 damage you take"}, "its text has \"90 damage you take within 2 tu\" where the parts have {power}"),
    ("one number said in two ways", BASIC, {"per bolt; five bolts": "per bolt; four bolts"}, "{bolts} is 5 before, and four in"),
    ("a number that doesn't follow", BASIC, {"five bolts, 110% in all": "five bolts, 100% in all"}, "{all} is 100, but 110 follows from tier_share 22, bolts 5"),
    ("a number that doesn't follow from the game's data", BASIC, {"counts double: +20% for": "counts double: +25% for"}, "{each} is 25, but 20 follows from strength 2"),
    ("a number in a bracket nobody quotes", BASIC, {BOLT: but(BOLT, "95% of the tier's reference", "95% of the tier's reference, 3 times")}, "its reference goes on with \", 3 times\", and the parts don't"),
    ("other Action Points than the head's", NEW_BASIC, {"to Expose it for 2 turns. This spell costs 2 AP.": "to Expose it for 3 turns. This spell costs 2 AP."}, "its text has \"3\" where the parts have 2, {turns}"),
]

# What is broken; the spell and what of its Whole is something else; a part of what must be said, at the spell's line in its file.
PARTS_CASES = [
    # A number of the rule that gets lost.
    ("a number quoted as it is", "Reinforce", {"rule": "Strength and Dexterity +8% for {turns} turns on yourself or an ally."}, "nothing uses the \"8\" of its rule"),
    ("a number word quoted as it is", "Arcane Cataclysm", {"rule": "A second wave strikes every enemy at the start of your next turn for half of [X]."}, "nothing uses the \"half\" of its rule"),
    ("a number in no part", "Reinforce", {"parts": lambda amount: [lasting("ally", effect("stat-percent", target="strength", amount=amount), said(3, "for 3 turns"))]},
     "Batch-01-Basic.md: the 3 (turns) of its rule is in no part, and nothing says why"),
    ("a number of a phrase in no part", "Spell Bolt", {"parts": lambda: [hit()]}, "Batch-01-Basic.md: the 15 (status.chance) of its rule is in no part"),
    ("a stack in no part", "Null Star", {"parts": lambda times, share, turns: [hit(percent=share), barrier("self", times), barrier("self", turns)]}, "Batch-01-Basic.md: the 1 (stacks) of its rule is in no part"),
    ("a number left out that is in a part", "Reinforce", {"left_out": {"turns": "why not"}}, "turns is more than one of: in a part, following from others, left out"),
    ("a number left out that isn't there", "Reinforce", {"left_out": {"stacks": "why not"}}, "stacks is left out, and its rule doesn't name it"),
    ("a number that follows and isn't there", "Reinforce", {"follows": {"stacks": lambda turns: turns}}, "stacks follows from others, and its rule doesn't name it"),
    ("a bracket that isn't quoted", "Arcane Barrage", {"reference": "", "follows": {}}, "Batch-01-Basic.md: its reference goes on with \", per bolt; five bolts"),
    ("a bracket of a spell without a power", "Reinforce", {"reference": ", per bolt"}, "a reference is quoted, and its draft has no power"),
    # A number of a part that is from nowhere.
    ("a number from nowhere", "Arcane Barrage", {"parts": lambda bolts, status: [hit("random-enemy", strikes=5), status.on("random-enemy")]}, "the 5 at parts[0].strikes is from nowhere"),
    ("words the draft doesn't have", "Arcane Sundering", {"parts": lambda: [hit("all-enemies"), part("dispel", "all-enemies", amount=said(1, "the oldest buff"))]},
     "Batch-01-Basic.md: the 1 at parts[1].amount is there for \"the oldest buff\", and its draft doesn't say that"),
    ("a number its rule doesn't name", "Reinforce", {"parts": lambda amount, stacks: [hit()]}, "its parts ask for stacks, which its rule doesn't name"),
    # Parts that are no records.
    ("a field no part has", "Overcharge Cannon", {"parts": lambda: [hit(stun=True)]}, "spell.damage has no field \"stun\""),
    ("a kind no part has", "Overcharge Cannon", {"parts": lambda: [part("cannon")]}, "\"spell.cannon\" is no spell.part"),
    ("a lasting effect without its effect", "Overcharge Cannon", {"parts": lambda: [part("lasting", "target")]}, "spell.lasting needs \"effect\""),
    # A text that doesn't go by the parts.
    ("a number of a text as it is", "Mana Ward", {"text": "Wrap yourself or an ally in condensed Mana that absorbs the next {power} damage they take within 3 turns."}, "the \"3\" of its text"),
    ("a number word of a text as it is", "Arcane Barrage", {"text": "Rain five bolts of Mana on random enemies, each dealing {power} Basic damage with a {chance} chance to Expose its target for {turns} turns."},
     "the \"five\" of its text, \"Rain five bolts of Mana on random enemies, each dealing\", is no place"),
    ("a number word that isn't changed", "The First Flame", {"changed": {}}, "the \"halved\" of its text"),
    ("a place nothing fills", "Mana Ward", {"text": "Wrap yourself or an ally in condensed Mana that absorbs the next {power} damage they take within {stacks} turns."}, "no part has a number for {stacks}"),
    ("a single stack, which no record writes, as a place", "Seismic Crown", {"text": "Fracture the ground under all enemies for {power} Earth damage, Cracking each for {3.stacks} turns."}, "no part has a number for {3.stacks}"),
    ("another stack than a word says", "Seismic Crown", {"parts": lambda status, second: [hit("all-enemies"), status.on("all-enemies"), part("status", "all-enemies", status="cracked", stacks=said(2, "a second stack"), chance=second)]},
     "Batch-04-Earth.md: its text has \"twice\" where the parts have 3, {2.stacks+3.stacks}"),
    ("a place for what nothing adds second", "Ember Lance", {"text": "Drive a lance of embers through one enemy for {power} Fire damage, {more2} more if it is Burning."}, "no part has a number for {more2}"),
    ("a place in no part", "Mana Ward", {"text": "Wrap yourself or an ally in condensed Mana that absorbs the next {power} damage they take within {2.turns} turns."}, "no part of it is {2.turns}"),
    ("a number in the text the rule doesn't name", "Mana Ward", {"text": "Wrap yourself or an ally in condensed Mana that absorbs the next {power} damage they take within <many> turns."}, "many is in its text, and its rule doesn't name it"),
    ("a power in the text of a spell without one", "Reinforce", {"text": "{power}"}, "Batch-01-Basic.md: its text has"),
    ("a word whose number ranks raise", "Mana Fracture", {"changed": {}, "text": "Fracture one enemy's Mana flow for {power} Basic damage; it loses Mana equal to <half|2.percent> of the damage."},
     "\"half\" can't stay a word: ranks of strength raise its number (2.percent)"),
    ("a word nobody says it stays for", "Prism Aegis", {"fixed": {}}, "\"half\" can't stay a word: ranks of strength raise its number (1.2.1.percent)"),
    ("words to change that aren't there", "Mana Ward", {"changed": {"thirds": "{turns}"}}, "\"thirds\" is to be changed, and is 0 times in its text"),
    ("an added sentence with a place nothing fills", "Overcharge Cannon", {"added": " This spell costs {turns} AP."}, "no part has a number for {turns}"),
    # A later decision, and the new text that goes with it.
    ("a later decision its draft doesn't have", "Reinforce", {"later": "the weathers are now the world's shared set"}, "a later decision is quoted, and its draft has none"),
    ("an answer to a spell without a later decision", "Reinforce", {"answers": {"hours": answered(4, "GM7-13")}}, "a later decision is quoted, and its draft has none"),
    ("a rule that a later decision overrules", "Control Weather", {"rule": "Kept as it is"}, "a later decision overrules its rule and its text"),
    ("words to change in a new text", "Control Weather", {"changed": {"Choose": "Pick"}}, "a later decision overrules its rule and its text"),
    ("a sentence behind a new text", "Control Weather", {"added": " It rains."}, "a later decision overrules its rule and its text"),
    ("a number of a later decision in no part", "Control Weather", {"parts": lambda: [part("weather", turns=said(15, "for 15 turns"))]}, "Batch-05-Wind.md: the 15 (turns) of its rule is in no part"),
    ("a number of a later decision quoted as it is", "Control Weather", {"later": but(SPELLS["Control Weather"].later, "{turns}", "15")}, "nothing uses the \"15\" of its later decision"),
    ("a number of a new text from nowhere", "Control Weather", {"text": "On the map it holds for <hours> hours, <km> km around you, <turns> turns in battle, and costs 160 Mana."}, "the \"160\" of its new text is no place"),
    ("a number word of a new text from nowhere", "Control Weather", {"text": "It lasts {turns} turns, <hours> hours and <km> km, or twice as long."}, "the \"twice\" of its new text is no place"),
    ("an answer the new text doesn't have", "Control Weather", {"text": "It lasts {turns} turns, or <hours> hours."}, "an answer gave km, and its new text doesn't have it"),
    ("a place nothing fills in a new text", "Control Weather", {"text": "It lasts {stacks} turns, or <hours> hours, for <km> km."}, "no part has a number for {stacks}"),
    ("a number of a new text nobody names", "Control Weather", {"text": "It lasts {turns} turns, or <hours> hours, for <km> km and <days> days."}, "days is in its text, and its rule doesn't name it"),
    ("changed words with a place nothing fills", "Mana Fracture", {"changed": {"half of the damage": "{3.percent} of the damage"}}, "no part of it is {3.percent}"),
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


def refuses(wholes, name, message, **other):
    """Whether it stops at a spell whose parts say something else, and what it said. A message that begins with a draft's file is said of its line there."""
    element, whole, where = wholes[name]
    try:
        make.make(wholes={**wholes, name: (element, dataclasses.replace(whole, **other), where)})
        said = "nothing"
    except Stop as stop:
        said = str(stop)
    at, problem = f"{where[0]}:{where[1]}", message
    if message.startswith((BASIC, EARTH, WIND)):
        file, _, problem = message.partition(": ")
        lines = [*enumerate((FOLDER / file).read_text("utf-8").splitlines(), 1)]
        its = lines[next(number for number, line in lines if line.startswith(f"### {name}: ")):]
        said_by = ("- **Changed by",) if whole.later else ("- **Reworked:**", "- **Description:**")
        at = tuple(f"{file}:{number}" for number, line in itertools.takewhile(lambda one: not one[1].startswith("### "), its) if line.startswith(said_by))
    return said.startswith(at) and f"{name}: {problem}" in said, said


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
        wholes = make.read_parts()
        for label, name, other, message in PARTS_CASES:
            case(label, *refuses(wholes, name, message, **other))
        where, some = ("parts/void.py", 7), Whole("", lambda: [], "")
        for label, name, element, message in [
                ("parts of a spell no draft has", "Mana Pin", "basic", "parts/void.py:7: Basic has no draft of a spell Mana Pin"),
                ("parts among those of another element", "Fire Bolt", "basic", "parts/void.py:7: Basic has no draft of a spell Fire Bolt"),
                ("parts of a spell a later decision changed", "Control Weather", "wind", "Control Weather: a later decision overrules its rule and its text")]:
            try:
                make.make(wholes={name: (element, some, where)})
                case(label, False, "nothing")
            except Stop as stop:
                case(label, message in str(stop), str(stop))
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
        # What isn't answered yet is named, whatever is open just now.
        read, answered = make.read_parts, {name: (element, dataclasses.replace(whole, open=()), where) for name, (element, whole, where) in wholes.items()}
        element, whole, where = answered["Spell Bolt"]
        for label, some, told in [("nothing is asked", answered, []),
                                  ("what is asked", {**answered, "Spell Bolt": (element, dataclasses.replace(whole, open=("is it blue?", "or red?")), where)}, ["  Spell Bolt: is it blue?", "  Spell Bolt: or red?"])]:
            make.read_parts = lambda: some
            ok, said = run("--check")
            case(label, ok and said.splitlines()[1:] == (["Written as recommended, and not answered yet:", *told] if told else []), said)
        make.read_parts = read
        # The heads of an element whose parts are among the last to come.
        waits = make.HEADS / "blood.json"
        written = waits.read_bytes()
        waits.write_bytes(written.replace(b'"mana": 1', b'"mana": 2', 1))
        ok, said = run("--check")
        case("a changed head", not ok and "heads/blood.json isn't what this writes" in said, said)
        waits.unlink()
        ok, said = run("--check")
        case("a missing file of heads", not ok and "heads/blood.json isn't what this writes" in said, said)
        waits.write_bytes(written)
        (make.HEADS / "void.json").write_text("{}")
        ok, said = run("--check")
        case("a file of heads too many", not ok and "heads/void.json isn't what this writes" in said, said)
        ok, said = run()
        case("written again without it", ok and not (make.HEADS / "void.json").exists(), said)
        bolt, spell = make.DATA / "spell-bolt-basic-damage.json", b'"chance": 15'
        whole = bolt.read_bytes()
        assert whole.count(spell) == 1
        bolt.write_bytes(whole.replace(spell, b'"chance": 16'))
        ok, said = run("--check")
        case("a changed spell", not ok and "data/spells/spell-bolt-basic-damage.json isn't what this writes" in said, said)
        bolt.unlink()
        ok, said = run("--check")
        case("a missing spell", not ok and "data/spells/spell-bolt-basic-damage.json isn't what this writes" in said, said)
        ok, said = run()
        case("the spell written again", ok and bolt.read_bytes() == whole, said)
        for id in list(make.make()[0])[:1]:
            waiting = make.DATA / f"{id}.json"
            waiting.write_text("{}")
            ok, said = run("--check")
            case("a spell in the game that waits for its parts", not ok and f"data/spells/{waiting.name} isn't what this writes" in said, said)
            ok, said = run()
            case("written again without that one", ok and not waiting.exists(), said)
        (make.DATA / "void-bolt.json").write_text("{}")
        for arguments in ["--check"], []:
            ok, said = run(*arguments)
            case(f"a spell that is nobody's {arguments}", not ok and "data/spells/void-bolt.json is none of the 7 spells" in said, said)
        case("and it is left there", (make.DATA / "void-bolt.json").exists(), "it is gone")
    print(f"{results.count(True)} of {len(results)} ok")
    sys.exit(0 if all(results) else 1)


if __name__ == "__main__":
    main()
