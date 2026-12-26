"""The parts and the texts of the 45 Fire spells (GM7 step A5), in their drafts' order: Batch-02-Fire.md, then New-02-Fire.md.

What Burning takes each turn stands in most rule lines. Six spells left it open, and the answers N1 and N2 gave it (THE_HIT, THE_POWER).
A number that no rank raises stays the word the approved text has (GM7-49).
"""
from words import ALL, Whole, answered, effect, hit, lasting, of_level, part, said, summon, trigger

# GM7-47: the reworked spells that don't cost 3 Action Points say so like all others.
ITS_COST = " This spell costs {actionPoints} AP."
# GM7-8: what Burning takes each turn where the draft doesn't say it.
THE_HIT = answered(15, "GM7-8, row N1: 15 % of the hit, as in most Fire spells")
THE_POWER = answered(15, "GM7-8, row N2: 15 % of [X], as Burning Cloak")

SPELLS = {
    "Fire Bolt": Whole(
        "{status} (the sample's version, approved, SP31–SP32).",
        lambda status: [hit(), status.on("target")],
        "Hurl a bolt of fire at one enemy for {power} Fire damage, with a {chance} chance to set it Burning: it takes {share} of that again at the start of each of its next {turns} turns."),

    "Minor Firewall": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Raise a wall of fire through the enemy line for {power} Fire damage; each enemy has an {chance} chance to be set Burning for {turns} turns."),

    "Dragonbreath - Minor Ignition": Whole(
        "Its weakening effect stays (Vitality −{amount}% for {turns} turns, which Dragon's Breath lengthens); {status}.",
        lambda amount, turns, status: [hit(), status.on("target"), lasting("target", effect("stat-percent", target="vitality", amount=-amount), turns, weakening=True)],
        "Breathe a small flame on one enemy for {power} Fire damage and reduce its Vitality by {amount} for {3.turns} turns, with a {chance} chance to set it Burning for {2.turns} turns."),

    "Ember Brand": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Brand one enemy with embers for {power} Fire damage, with a {chance} chance to leave it Burning for {turns} turns, taking {share} of that each turn."),

    "Fire Whip": Whole(
        "A quick {spell.actionPoints} AP lash; {status}.",
        lambda status: [hit(), status.on("target")],
        "Lash one enemy with a whip of flame for {power} Fire damage, with a {chance} chance to set it Burning for {turns} turns.",
        added=ITS_COST),

    "Summon - Fire Spirit": Whole(
        "Summons a Fire Spirit (Level {level}, {hp} HP today); {grows}. Its attacks and spells have {status}. One at a time.",
        lambda level, grows, status: [summon(of_level("fire-spirit-mage", level), grows, while_=[trigger("summon", "hits", [status.on("other")])])],
        "Summon a friendly Fire Spirit whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks and spells deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to set its target Burning. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)"}),

    "Burning Cloak": Whole(
        "For {turns} turns, every melee attacker takes [X] Fire damage and has {status} ({share}% of [X] each turn).",
        lambda turns, status, share: [trigger("self", "struck", [hit("other"), status.on("other", percent=share)], attackKinds=["melee"], turns=turns)],
        "Wrap yourself in a cloak of flame for {turns} turns: melee attackers take {power} Fire damage, with a {chance} chance to be set Burning for {1.2.turns} turns."),

    "Ashfall": Whole(
        "Each enemy struck has {status}: ash in the eyes.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Bring down burning ash on all enemies for {power} Fire damage; each has a {chance} chance to be put Off-Balance for {turns} turns."),

    "Dragonbreath - Cinderstorm": Whole(
        "Its weakening effect stays (Vitality −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("stat-percent", target="vitality", amount=-amount), turns, weakening=True)],
        "Exhale a storm of cinders across all enemies for {power} Fire damage, reducing their Vitality by {amount} for {3.turns} turns, with a {chance} chance to set each Burning for {2.turns} turns."),

    "Summon - Greater Fire Spirit": Whole(
        "Summons a Greater Fire Spirit (today the same Level {level} spirit with +{hp}% HP and +{damage}% damage); {grows}. "
        "Its attacks and spells have {status}; when it falls, it bursts on every enemy for {share} of [X] Fire damage. One at a time.",
        lambda grows, status, share: [summon(of_level("greater-fire-spirit", answered(13, "GM7-8, row N9: a creature of its own, about Level 13")), grows, while_=[
            trigger("summon", "hits", [status.on("other", sharePercent=THE_HIT)]), trigger("summon", "falls", [hit("all-enemies", percent=share * 100)])])],
        "Summon a friendly Greater Fire Spirit whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks and spells deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to set its target Burning; when it falls, it bursts on all enemies for <half|1.2.1.percent> of {power} Fire damage. Only one may be active at a time.",
        left_out={"level": "the old game's", "hp": "the old game's", "damage": "the old game's"}),

    "Phoenix Mantle": Whole(
        "For {turns} turns: {less}% less Fire damage taken, can't be set Burning, and any Chill or Frozen on them ends at once and can't return.",
        lambda turns, less: [
            part("end-statuses", "ally", statuses=["burning", "chilled", "frozen"]),
            # Fire damage of every kind: spells, weapons, statuses.
            lasting("ally", effect("incoming-element-damage-percent", amount=-less, elements=["fire"]), turns),
            lasting("ally", effect("status-immune", statuses=["burning", "chilled", "frozen"]), turns)],
        "Wrap yourself or an ally in a phoenix's warmth for {turns} turns: {amount} less Fire damage, no Burning, and any Chill or Freeze thawed and kept away.",
        # The rule says "can't be set Burning", the text "no Burning".
        open=("asked by step A5: does it also end a Burning they have already (recommended: yes, as its text says \"no Burning\")",)),

    "Flame Spiral": Whole(
        "Every enemy already **Burning** is struck a second time for {share}% of [X].",
        lambda share: [hit("all-enemies"), hit("all-enemies", percent=share, when={"status": "burning"})],
        "Send a spiral of flame through all enemies for {power} Fire damage; each one already Burning is struck again for {2.percent} of that."),

    "Inferno Orb": Whole(
        "The orb splashes every other enemy for {splash}% of [X]; {status}.",
        lambda splash, status: [hit(), hit("other-enemies", percent=splash), status.on("target")],
        "Hurl an orb of fire at one enemy for {power} Fire damage that splashes every other enemy for {2.percent} of that, with a {chance} chance to set the target Burning for {turns} turns."),

    "Hellfire Wave": Whole(
        "Each enemy struck has {status}, and {status_2}: hellfire is demonic.",
        lambda status, status_2: [hit("all-enemies"), status.on("all-enemies"), status_2.on("all-enemies")],
        "Send a wave of hellfire through all enemies for {power} Fire damage; each has a {chance} chance to burn for {share} of that at the start of each of its next {turns} turns "
        "and a {3.chance} chance to be Hexed."),

    "Flame Rebirth": Whole(
        "For {turns} turns, if they fall they rise again at once with [X] HP ({times}; the Phoenix Plume's rising, on a spell).",
        lambda turns: [part("rise-again", "ally", percent=ALL, turns=turns)],
        "Mark yourself or an ally with the phoenix: if they fall within the next {turns} turns, they rise again with {power} HP.",
        left_out={"times": "so it is with every rising"}),

    "Ember Lance": Whole(
        "Deals {more}% more to a target that is **Burning**.",
        lambda more: [hit(more=[{"percent": more, "when": {"status": "burning"}}])],
        "Drive a lance of embers through one enemy for {power} Fire damage, {more} more if it is Burning."),

    "Dragonbreath - Starfire": Whole(
        "Its weakening effect stays (Vitality −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("stat-percent", target="vitality", amount=-amount), turns, weakening=True)],
        "Exhale starfire across all enemies for {power} Fire damage, reducing their Vitality by {amount} for {3.turns} turns, with a {chance} chance to set each Burning for {2.turns} turns."),

    "Solar Lance": Whole(
        "The target's resistance counts {points} points lower against it; {status}.",
        lambda points, status: [hit(penetration=points), status.on("target")],
        "Pierce one enemy with sunlight for {power} Fire damage that cuts through {penetration} points of resistance, with a {chance} chance to set it Burning for {turns} turns."),

    "Summon - Fire Elemental": Whole(
        "Summons a Fire Elemental (Level {level}, {hp} HP today); {grows}. Its hits have {status}; while it stands, its side's Fire spells gain {more}% power. One at a time.",
        lambda level, grows, status, more: [summon(of_level("fire-elemental", level), grows, while_=[
            trigger("summon", "hits", [status.on("other", sharePercent=THE_HIT)]), lasting("all-allies", effect("spell-power-percent", element="fire", amount=more))])],
        "Summon a friendly Fire Elemental whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to set its target Burning; while it stands, your side's Fire spells gain {amount} power. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)"}),

    "Burning Horizon": Whole(
        "Enemies already **Burning** take {more}% more; each of the others has {status}.",
        lambda more, status: [hit("all-enemies", more=[{"percent": more, "when": {"status": "burning"}}]), status.on("all-enemies", when={"without": "burning"})],
        "Set the whole horizon alight for {power} Fire damage to all enemies, {more} more to those already Burning; each of the others has a {chance} chance to catch fire for {turns} turns."),

    "Dragonbreath - Crown of Embers": Whole(
        "Its weakening effect stays (healing received −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("healing-received-percent", amount=-amount), turns, weakening=True)],
        "Crown all enemies in embers for {power} Fire damage, reducing their healing received by {amount} for {3.turns} turns, with a {chance} chance to set each Burning for {2.turns} turns."),

    "Phoenix Spear": Whole(
        "If it defeats its target, you regain {share} of its Mana cost.",
        lambda share: [hit(), part("mana", "self", when={"defeated": True}, costPercent=share * 100)],
        "Hurl a phoenix spear at one enemy for {power} Fire damage; if it falls, <half|cost> of the spell's Mana returns to you."),

    "Phoenix Ward": Whole(
        "For {turns} turns, every melee attacker of any ally takes [X] Fire damage and has {status}.",
        lambda turns, status: [trigger("all-allies", "struck", [hit("other"), status.on("other", percent=THE_POWER)], attackKinds=["melee"], turns=turns)],
        "Ward the whole party with phoenix fire for {turns} turns: melee attackers take {power} Fire damage, with a {chance} chance to be set Burning for {1.2.turns} turns."),

    "Cinder Flood": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Flood the field with cinders for {power} Fire damage to all enemies; each has a {chance} chance to burn for {share} of that at the start of each of its next {turns} turns."),

    "Sunforge Lance": Whole(
        "Melts the target's Armor by {amount}% for {turns} turns (kept from today's −{today}%, the one Fire lance that still does).",
        lambda amount, turns: [hit(), lasting("target", effect("defense-percent", target="armor", amount=-amount), turns)],
        "Strike one enemy with a sunforged lance for {power} Fire damage and melt its Armor by {amount} for {turns} turns.",
        left_out={"today": "the old game's"}),

    "Phoenix Renewal": Whole(
        "Revives a fallen ally with [X] HP plus {hp}% of their maximum HP; on a living ally, heals [X] and removes all their debuffs.",
        # Whoever has just risen isn't healed too.
        lambda hp: [part("heal", "ally", percent=ALL), part("cure", "ally"), part("revive", "fallen-ally", percent=ALL, maxHpPercent=hp)],
        "Call the phoenix on an ally: a fallen one rises with {power} HP plus {maxHp} of maximum HP; a living one is healed for {power} and cleansed of every debuff."),

    "Dragonbreath - Worldfire": Whole(
        "Its weakening effect stays (healing received −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("healing-received-percent", amount=-amount), turns, weakening=True)],
        "Exhale the world's fire across all enemies for {power} Fire damage, reducing their healing received by {amount} for {3.turns} turns, with a {chance} chance to set each Burning for {2.turns} turns."),

    "Starfire Spear": Whole(
        "Pierces through to a second, random enemy for {share}% of [X].",
        lambda share: [hit(), hit("another-enemy", percent=share)],
        "Hurl a spear of starfire through one enemy for {power} Fire damage and on into another for {2.percent} of that."),

    "Ashfall Crown": Whole(
        "Every enemy struck is {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Crown the enemy line in falling fire for {power} Fire damage; every one of them burns for {share} of that at the start of each of its next {turns} turns."),

    "Solar Pike": Whole(
        "The target is {status}.",
        lambda status: [hit(), status.on("target")],
        "Drive a pike of the sun into one enemy for {power} Fire damage; it burns for {share} of that at the start of each of its next {turns} turns."),

    "The First Flame": Whole(
        "Every enemy struck is {status}, even one immune to Burning; healing received −{less}% for {turns} turns stays (its Armor −{armor}% goes).",
        lambda status, less, turns: [
            hit("all-enemies"), status.on("all-enemies", ignores=["immunity"]), lasting("all-enemies", effect("healing-received-percent", amount=-less), turns)],
        "Call down the first flame on all enemies for {power} Fire damage; they burn for {share} of that at the start of each of their next {2.turns} turns, even those fire can't touch, "
        "and their healing received is halved for {3.turns} turns.",
        changed={"halved": "reduced by {3.amount}"},
        left_out={"armor": "the old game's"},
        # The record is the same with each answer but a share of [X].
        open=("asked by step A5: of what does one burn who resists Fire wholly, whom the hit costs nothing (recommended: of what it would cost without the resistance)",)),

    "Cinder Flick": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Flick a cinder at one enemy for {power} Fire damage, with a {chance} chance to set it Burning for {turns} turns. This spell costs {actionPoints} AP."),

    "Flame Blade": Whole(
        "For {turns} turns, the weapon attacks of yourself or an ally each deal [X] more Fire damage and have {status}.",
        lambda turns, status: [part("charge", "ally", percent=ALL, turns=turns, then=[status.on("other", sharePercent=THE_HIT)])],
        "Wreathe the weapon of yourself or an ally in flame for {turns} turns: each attack deals {power} more Fire damage, with a {chance} chance to set its target Burning.",
        # The record is the same with either answer.
        open=("asked by step A5: of what does its Burning take 15 % (recommended: of the whole attack, the weapon's damage and the Fire damage)",)),

    "Searing Ray": Whole(
        "A target already **Burning** has its Burning renewed to its full length; any other has {status}.",
        lambda status: [hit(), part("change-status", "target", status="burning", renews=True), status.on("target", when={"without": "burning"})],
        "Sear one enemy with a ray of fire for {power} Fire damage; if it is Burning, its fire is renewed, otherwise it has a {chance} chance to catch fire."),

    "Smoke Screen": Whole(
        "Enemy weapon attacks against your side have {less}% less Accuracy for {turns} turns.",
        # It lies on those behind the smoke, so an enemy that comes later is no more accurate.
        lambda less, turns: [lasting("all-allies", effect("incoming-weapon-hit-percent", amount=-less), turns)],
        "Raise a screen of smoke over the party: for {turns} turns, enemies' weapon attacks against them have {amount} less Accuracy."),

    "Fireball": Whole(
        "Explodes on the target and splashes every other enemy for {splash}% of [X]; {status}.",
        lambda splash, status: [hit(), hit("other-enemies", percent=splash), status.on("target", sharePercent=THE_HIT)],
        "Hurl a fireball at one enemy for {power} Fire damage; it explodes over every other enemy for {2.percent} of that, with a {chance} chance to set the target Burning.",
        reference=", on the target; {splash}% of [X] on every other enemy"),

    "Cauterize": Whole(
        "Heals [X] plus {hp}% of maximum HP, ends their **Bleeding** and keeps it away for {turns} turns.",
        lambda hp, turns: [
            part("heal", "ally", percent=ALL, maxHpPercent=hp), part("end-statuses", "ally", statuses=["bleeding"]), lasting("ally", effect("status-immune", statuses=["bleeding"]), turns)],
        "Seal the wounds of yourself or an ally with fire: {power} HP plus {maxHp} of maximum HP restored, any Bleeding stopped and kept away for {turns} turns."),

    "Combustion": Whole(
        "If the target is **Burning**, all of its remaining Burning is dealt at once, {more} again as much, and the Burning ends.",
        lambda more: [hit(), part("spend-status", "target", status="burning", morePercent=more * 100)],
        "Make one enemy's fire combust for {power} Fire damage; if it is Burning, the rest of its burn is dealt at once, half again as much.",
        # Ranks of Effect strength raise it, and "half" couldn't follow them.
        changed={"half again as much": "{2.more} again as much"},
        # The record is the same with either answer.
        open=("asked by step A5: what does a rank of Effect strength raise (recommended: the 50 % it adds, up to 75 %; not the whole 150 %, up to 225 %)",)),

    "Burning Ground": Whole(
        "For {turns} turns the ground burns: every enemy takes [X] Fire damage at the start of each of its turns, with {status}.",
        lambda turns, status: [part("field", turns=turns, while_=[trigger("all-enemies", "turn-start", [hit("bearer"), status.on("bearer", percent=THE_POWER)])])],
        "Set the ground alight for {turns} turns: every enemy takes {power} Fire damage at the start of each of its turns, with a {chance} chance to catch fire."),

    "Immolate": Whole(
        "For {turns} turns your spells gain {more}% power, but you lose {lost}% of your maximum HP at the start of each of your turns.",
        lambda turns, more, lost: [lasting("self", effect("spell-power-percent", amount=more), turns), lasting("self", effect("turn-start-max-hp-loss-percent", amount=lost), turns)],
        "Set yourself alight for {turns} turns: your spells gain {amount} power, but the fire takes {2.amount} of your maximum HP at the start of each of your turns. This spell costs {actionPoints} AP.",
        # The record is the same with either answer.
        open=("asked by step A5: can the fire defeat its own caster (recommended: yes, like every loss at a turn's start; its text promises nothing else)",)),

    "Inferno Strike": Whole(
        "A heavy {spell.actionPoints} AP strike; it splashes every other enemy for {splash}% of [X], and has {status}.",
        lambda splash, status: [hit(), hit("other-enemies", percent=splash), status.on("target")],
        "Call down an inferno on one enemy for {power} Fire damage that splashes every other enemy for <half|2.percent> of that, with a {chance} chance to set the target Burning. "
        "This spell costs {actionPoints} AP.",
        reference="; {splash}% of [X] on every other enemy",
        fixed={"half": "it is a share of the power at once, and Effect strength raises none of those"}),

    "Wings of the Phoenix": Whole(
        "For {turns} turns, every ally who falls rises again at once with [X] HP ({times} each; Flame Rebirth for the whole party).",
        lambda turns: [part("rise-again", "all-allies", percent=ALL, turns=turns)],
        "Spread the phoenix's wings over the party: for {turns} turns, any ally who falls rises again with {power} HP.",
        left_out={"times": "so it is with every rising"}),

    "Hellfire Pillar": Whole(
        "A {spell.actionPoints} AP spell; it {status}.",
        lambda status: [hit(), status.on("target")],
        "Raise a pillar of hellfire under one enemy for {power} Fire damage and set it Burning for {turns} turns. This spell costs {actionPoints} AP."),

    "Starburst": Whole(
        "Takes your whole turn ({spell.actionPoints} AP); every enemy struck is {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Pour your whole turn into a starburst over all enemies for {power} Fire damage, setting every one of them Burning for {turns} turns. This spell costs {actionPoints} AP."),

    "Sunfire Brand": Whole(
        "Brands the target for {turns} turns: whenever it takes Fire damage, every other enemy takes {share}% of it; it is {status}.",
        # The link comes after the hit, as a spell's statuses do (Combat.md, "A spell strikes"): the others take nothing of that one.
        lambda turns, share, status: [hit(), status.on("target"), part("link", "target", onto="other-enemies", turns=turns, percent=share, elements=["fire"])],
        "Brand one enemy with sunfire for {power} Fire damage: for {turns} turns it Burns, and every time it takes Fire damage, every other enemy takes {3.percent} of it.",
        open=("asked by step A5: do the others take their share of its own hit too (recommended: no, only of the Fire damage after it, its Burning's too)",)),
}
