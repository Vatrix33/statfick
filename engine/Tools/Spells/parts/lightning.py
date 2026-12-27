"""The parts and the texts of the 45 Lightning spells (GM7 step A5), in their drafts' order: Batch-06-Lightning.md, then New-06-Lightning.md.

Shocked has no turns: it lasts until the next turn of whoever has it, and takes 2 of its Action Points (Element-Statuses.md).
A number that no rank raises stays the word the approved text has (GM7-49).
"""
from words import ALL, Whole, effect, hit, lasting, of_level, part, said, status_record, stun, summon, trigger

# GM7-47: the reworked spells that don't cost 3 Action Points say so like all others.
ITS_COST = " This spell costs {actionPoints} AP."

SPELLS = {
    "Lightning Bolt": Whole(
        "Keeps its high cost ({spell.mana} Mana) for a much bigger hit than other Tier {spell.tier} bolts; {status}.",
        lambda status: [hit(), status.on("target")],
        "A bolt of lightning that deals {power} Lightning damage, with a {chance} chance to Shock the target.",
        reference=", a heavy bolt for its {spell.mana} Mana"),

    "Spark": Whole(
        "Stays a {spell.actionPoints} AP spell; {status}.",
        lambda status: [hit(), status.on("target")],
        "A small spark that deals {power} Lightning damage, with a {chance} chance to Shock the target. This spell costs {actionPoints} AP."),

    "Electrocute": Whole(
        "Your next weapon attack (melee or ranged) deals [X] more Lightning damage and has {status}. Shares its name with the reaction (SP40).",
        lambda status: [part("charge", "self", percent=ALL, attacks=said(1, "Your next weapon attack"), then=[status.on("other")])],
        "Charge your weapon with lightning: your next attack deals {power} more Lightning damage, with a {chance} chance to Shock the target.",
        added=ITS_COST),

    "Static Jolt": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Jolt one enemy with static for {power} Lightning damage, with a {chance} chance to Shock it."),

    "Forecast": Whole(
        "For {turns} turns: Evasion +{evasion}% and enemy spells aimed at you have a {miss}% chance to miss.",
        lambda turns, evasion, miss: [
            lasting("self", effect("defense-percent", target="evasion", amount=evasion), turns), lasting("self", effect("incoming-spell-miss-chance", amount=miss), turns)],
        "Read the coming storm for {turns} turns: your Evasion rises by {amount} and enemy spells aimed at you have a {2.amount} chance to miss."),

    "Lightning Spear": Whole(
        "Deals {more}% more to a **Shocked** target.",
        lambda more: [hit(more=[{"percent": more, "when": {"status": "shocked"}}])],
        "Hurl a spear of lightning at one enemy for {power} Lightning damage, {more} more if it is Shocked."),

    "1000 Seagulls": Whole(
        "Your next {attacks} weapon attacks each deal [X] more Lightning damage, each with {status}.",
        lambda attacks, status: [part("charge", "self", percent=ALL, attacks=attacks, then=[status.on("other")])],
        "A thousand seagulls of lightning follow your weapon: your next <three|attacks> attacks each deal {power} more Lightning damage, with a {chance} chance to Shock.",
        reference=", per attack"),

    "Conduit Pulse": Whole(
        "A {chance}% chance to stun the target for {turns} turn.",
        lambda chance, turns: [hit(), stun("target", chance, turns)],
        "Pulse lightning through one enemy for {power} Lightning damage, with a {chance} chance to stun it for {turns} turn."),

    "Chain Lightning": Whole(
        "Strikes the chosen enemy for [X], then chains to up to {more} more for {second}% and {third}% of [X]; each enemy struck has {status}.",
        # Each jump is for one the spell hasn't struck yet, and Shocks that one alone.
        lambda second, third, status: [
            hit(), status.on("target"), hit("another-enemy", percent=second), status.on("another-enemy"), hit("another-enemy", percent=third), status.on("another-enemy")],
        "Loose lightning that strikes one enemy for {power} Lightning damage and chains to up to <two|=more> more for {3.percent} and then {5.percent} of that, "
        "each with a {chance} chance to be Shocked.",
        reference=", on the first enemy; {second}% and {third}% of that on the next {more}",
        left_out={"more": "a part for each of them"}),

    "Thunderstep": Whole(
        "You flicker away: your Evasion +{amount}% for {turns} turns.",
        lambda amount, turns: [hit(), lasting("self", effect("defense-percent", target="evasion", amount=amount), turns)],
        "Strike in a flash for {power} Lightning damage and flicker away, increasing your Evasion by {amount} for {turns} turns."),

    "Static Veil": Whole(
        "For {turns} turns: Evasion +{evasion}%, and melee attackers take [X] Lightning damage with {status} (kept, with the status).",
        lambda turns, evasion, status: [
            lasting("self", effect("defense-percent", target="evasion", amount=evasion), turns),
            trigger("self", "struck", [hit("other"), status.on("other")], attackKinds=["melee"], turns=turns)],
        "Surround yourself with static for {turns} turns: Evasion +{amount}, and melee attackers take {power} Lightning damage with a {chance} chance to be Shocked.",
        reference=", per retaliation"),

    "Static Cage": Whole(
        "The cage holds for {turns} turns: the target can't flee and is **Shocked** at the start of each of them (loses {ap} AP each, GM5-156; new).",
        # The Shock comes as the turn starts and takes the Action Points of that same turn.
        lambda turns: [
            hit(), lasting("target", effect("flee-disabled"), turns), trigger("target", "turn-start", [part("status", "bearer", status="shocked")], turns=turns)],
        "Trap one enemy in a cage of lightning for {power} Lightning damage; for {turns} turns it can't flee and loses <ap> AP at the start of each of its turns.",
        follows={"ap": lambda: status_record("shocked")["actionPoints"]}),

    "Dragonbreath - Thunder Maw": Whole(
        "Its weakening effect stays (a {chance}% chance to stun for {turns} turn); {status}.",
        lambda chance, turns, status: [hit(), status.on("target"), stun("target", chance, turns, weakening=True)],
        "Exhale concentrated lightning at one enemy for {power} Lightning damage, with a {3.chance} chance to stun it and a {2.chance} chance to Shock it."),

    "Stormchain": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Bind every enemy in linked lightning for {power} Lightning damage; each has a {chance} chance to be Shocked."),

    "Lightning Form": Whole(
        "For {turns} turns: Speed +{speed}%, and your Lightning spells cost {less}% less Mana and gain {more}% power.",
        lambda turns, speed, less, more: [
            lasting("self", effect("stat-percent", target="speed", amount=speed), turns),
            # Above 0 it takes Mana off.
            lasting("self", effect("spell-cost-percent", element="lightning", amount=less), turns),
            lasting("self", effect("spell-power-percent", element="lightning", amount=more), turns)],
        "Become living lightning for {turns} turns: your Speed rises by {amount}, and your Lightning spells cost {2.amount} less Mana and gain {3.amount} power."),

    "Storm Burst": Whole(
        "Each enemy struck keeps its {chance}% chance to be stunned for {turns} turn and has {status}.",
        lambda chance, turns, status: [hit("all-enemies"), status.on("all-enemies"), stun("all-enemies", chance, turns)],
        "Burst over all enemies for {power} Lightning damage; each has a {3.chance} chance to be stunned and a {2.chance} chance to be Shocked."),

    "Thunder Judgment": Whole(
        "A {chance}% chance to stun the target for {turns} turn.",
        lambda chance, turns: [hit(), stun("target", chance, turns)],
        "Call down a precise thunderbolt on one enemy for {power} Lightning damage, with a {chance} chance to stun it."),

    "Chain Resonance": Whole(
        "As approved in the sample (SP31): strikes the chosen enemy for [X] and arcs to every other enemy for {arc}% of [X]; each enemy struck has {status}.",
        lambda arc, status: [hit(), status.on("target"), hit("other-enemies", percent=arc), status.on("other-enemies")],
        "Strike one enemy with lightning for {power} Lightning damage; it arcs on to every other enemy for {3.percent} of that. Each enemy struck has a {chance} chance to be Shocked.",
        reference=", on the chosen enemy; {arc}% of that on every other"),

    "Static Surge": Whole(
        "For {turns} turns, the weapon attacks of yourself or an ally each deal [X] more Lightning damage and have {status}.",
        lambda turns, status: [part("charge", "ally", percent=ALL, turns=turns, then=[status.on("other")])],
        "Surge static into yourself or an ally for {turns} turns: each of their weapon attacks deals {power} more Lightning damage, with a {chance} chance to Shock.",
        reference=", per weapon attack"),

    "Voltage Spike": Whole(
        "Siphons Mana: you regain {mana}% of the damage dealt; {status}.",
        lambda mana, status: [hit(), status.on("target"), part("drain", manaPercent=mana)],
        "Spike one enemy with voltage for {power} Lightning damage, regaining Mana equal to {mana} of the damage dealt, with a {chance} chance to Shock it."),

    "Summon - Lightning Elemental": Whole(
        "Summons a Lightning Elemental (Level {level}, {hp} HP today, summoned with +{damage}% damage); {grows}. Its attacks arc to a second, random enemy for {arc}% of the damage, "
        "and each enemy it strikes has {status}. One at a time.",
        # Its arc strikes the second one, so that one may be Shocked too.
        lambda level, grows, arc, status: [summon(of_level("lightning-elemental", level), grows, while_=[
            trigger("summon", "hits", [status.on("other"), part("damage", "another-enemy", damagePercent=arc), status.on("another-enemy")])])],
        "Summon a friendly Lightning Elemental whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more "
        "and arc to a second enemy for <half|1.1.2.damage>; each enemy it strikes has a {chance} chance to be Shocked. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)", "damage": "the old game's"}),

    "Tempest Circuit": Whole(
        "{status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Close a tempest circuit through all enemies for {power} Lightning damage, Shocking every one of them."),

    "Thunderbrand": Whole(
        "**Brands** the target for {turns} turns: every Lightning spell against it deals {more}% more.",
        lambda turns, more: [hit(), lasting("target", effect("incoming-spell-damage-percent", element="lightning", amount=more), turns)],
        "Brand one enemy with a thunderbolt for {power} Lightning damage; for {turns} turns every Lightning spell against it deals {amount} more."),

    "Summon - Storm Elemental": Whole(
        "Summons a Storm Elemental (Level {level}, {hp} HP today, summoned with +{damage}% damage); {grows}. Each enemy it strikes has {status}; "
        "while it stands, every Lightning spell its side casts also calls a bolt from it on a random enemy for {bolt}% of [X]. One at a time.",
        lambda level, grows, status, bolt: [summon(of_level("storm-elemental", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]), trigger("all-allies", "casts", [hit("random-enemy", percent=bolt)], element="lightning")])],
        "Summon a friendly Storm Elemental whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to Shock; while it stands, every Lightning spell your side casts also calls a bolt from it on a random enemy for a <quarter|1.2.1.percent> of {power}. "
        "Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)", "damage": "the old game's"},
        open=("asked by step A5 (GM7-86): may the bolt it is called for Shock whom it strikes too (recommended: no, the text gives the 40% to its own attacks), or yes, as \"each enemy it strikes\" of the rule line?",)),

    "Dragonbreath - Thunder Crown": Whole(
        "Its weakening effect stays (Mind −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("stat-percent", target="mind", amount=-amount), turns, weakening=True)],
        "Sweep all enemies with a crown of lightning for {power} Lightning damage, lowering their Mind by {amount} for {turns} turns, with a {chance} chance to Shock each."),

    "Volt Pike": Whole(
        "An aftershock strikes the target again at the start of its next turn for {share}% of [X].",
        lambda share: [hit(), trigger("target", "turn-start", [hit("bearer", percent=share)], turns=said(1, "at the start of its next turn"))],
        "Drive a volt pike into one enemy for {power} Lightning damage; it strikes again at the start of the enemy's next turn for {2.1.percent} of that.",
        reference=", and {share}% of [X] again as an aftershock"),

    "Storm Dominion": Whole(
        "Every enemy that is already **Shocked** is stunned for {turns} turn instead (its Shock turns into a stun; new).",
        # Both go by the Shock from before the spell: one that this hit's Electrocute has just put on somebody else stays.
        lambda turns: [
            hit("all-enemies"), stun("all-enemies", None, turns, when={"status": "shocked"}),
            part("end-statuses", "all-enemies", statuses=["shocked"], when={"status": "shocked"})],
        "Strike all enemies with the storm's dominion for {power} Lightning damage; every one that is Shocked is stunned for {turns} turn instead."),

    "Thunderbolt Ascendant": Whole(
        "Deals {more}% more for each Lightning spell you have cast this battle, up to +{most}%.",
        lambda more, most: [hit(more=[{"percent": more, "per": "element-casts", "most": most}])],
        "Call down an ascendant thunderbolt on one enemy for {power} Lightning damage, {more} more for each Lightning spell you have cast this battle (up to <half|most> again)."),

    "Dragonbreath - Storm of Ages": Whole(
        "Its weakening effect stays (Mind −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("stat-percent", target="mind", amount=-amount), turns, weakening=True)],
        "Exhale an ancient storm on all enemies for {power} Lightning damage, lowering their Mind by {amount} for {turns} turns, with a {chance} chance to Shock each."),

    "Thunderhead Verdict": Whole(
        "{status}; its {chance}% chance to stun for {turns} turn stays.",
        lambda status, chance, turns: [hit(), status.on("target"), stun("target", chance, turns)],
        "Call down the thunderhead's verdict on one enemy for {power} Lightning damage, Shocking it, with a {chance} chance to stun it."),

    "Judgment of the Storm King": Whole(
        "Each enemy struck keeps its {chance}% chance to be stunned for {turns} turn and Mind −{mind}% for {lasts} turns, and is {status}.",
        lambda chance, turns, mind, lasts, status: [
            hit("all-enemies"), status.on("all-enemies"), stun("all-enemies", chance, turns), lasting("all-enemies", effect("stat-percent", target="mind", amount=-mind), lasts)],
        "Pass the Storm King's judgment on all enemies for {power} Lightning damage: each is Shocked, has a {chance} chance to be stunned, "
        "and has its Mind lowered by {amount} for {4.turns} turns."),

    "Static Charge": Whole(
        "Your next Lightning spell within {turns} turns gains {more}% power.",
        lambda turns, more: [part("next-spell", "self", turns=turns, powerPercent=more, elements=["lightning"])],
        "Build a static charge: your next Lightning spell within {turns} turns gains {1.power} power. This spell costs {actionPoints} AP."),

    "Crackle": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Let lightning crackle over all enemies for {power} Lightning damage; each has a {chance} chance to be Shocked.",
        reference=", less again at Tier {spell.tier}"),

    "Grounding": Whole(
        "For {turns} turns, every ally takes {less}% less Lightning damage and can't be Shocked.",
        lambda turns, less: [
            lasting("all-allies", effect("incoming-element-damage-percent", amount=-less, elements=["lightning"]), turns),
            lasting("all-allies", effect("status-immune", statuses=["shocked"]), turns)],
        "Ground the whole party for {turns} turns: {amount} less Lightning damage, and no Shock can take hold."),

    "Ball Lightning": Whole(
        "An orb of lightning hovers for {turns} turns: at the start of each of your turns it strikes a random enemy for [X], with {status}.",
        lambda turns, status: [trigger("self", "turn-start", [hit("random-enemy"), status.on("random-enemy")], turns=turns)],
        "Release a ball of lightning that hovers for {turns} turns: at the start of each of your turns it strikes a random enemy for {power} Lightning damage, "
        "with a {chance} chance to Shock.",
        reference=", per strike, one at each of your next {turns} turns"),

    "Magnetize": Whole(
        "Magnetizes the target for {turns} turns: its Evasion −{evasion}% and weapon attacks against it deal {more}% more.",
        lambda turns, evasion, more: [
            hit(), lasting("target", effect("defense-percent", target="evasion", amount=-evasion), turns), lasting("target", effect("incoming-weapon-damage-percent", amount=more), turns)],
        "Magnetize one enemy for {power} Lightning damage: for {turns} turns, its Evasion drops by {amount} and weapons strike it {3.amount} harder."),

    "Arc Flash": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Flash an arc of lightning at one enemy for {power} Lightning damage, with a {chance} chance to Shock it. This spell costs {actionPoints} AP."),

    "Thunderclap": Whole(
        "Each enemy struck has a {chance}% chance to be stunned for {turns} turn and {status}.",
        lambda chance, turns, status: [hit("all-enemies"), status.on("all-enemies"), stun("all-enemies", chance, turns)],
        "Clap thunder over all enemies for {power} Lightning damage; each has a {3.chance} chance to be stunned and a {2.chance} chance to be staggered Off-Balance."),

    "Capacitor": Whole(
        "For {turns} turns, you regain {share}% of your maximum Mana every time your side Shocks an enemy.",
        # It waits on the caster alone, for the caster's turns, whoever of the side does it.
        lambda turns, share: [trigger("self", "side-puts-status", [part("mana", "self", maxManaPercent=share)], status="shocked", turns=turns)],
        "Turn yourself into a capacitor for {turns} turns: every time your side Shocks an enemy, you regain {maxMana} of your maximum Mana. This spell costs {actionPoints} AP."),

    "Static Field": Whole(
        "For {turns} turns the field is charged: every enemy that casts a spell takes [X] Lightning damage and has {status}.",
        # After its spell (GM7-70).
        lambda turns, status: [part("field", turns=turns, while_=[trigger("all-enemies", "casts", [hit("bearer"), status.on("bearer")])])],
        "Charge the battlefield for {turns} turns: every enemy that casts a spell takes {power} Lightning damage, with a {chance} chance to be Shocked.",
        reference=", per spell an enemy casts"),

    "Supercharge": Whole(
        "The next spell of yourself or an ally within {turns} turns gains {more}% power and costs {dearer}% more Mana.",
        lambda turns, more, dearer: [part("next-spell", "ally", turns=turns, powerPercent=more, manaPercent=dearer)],
        "Supercharge yourself or an ally: their next spell within {turns} turns gains {1.power} power but costs {mana} more Mana. This spell costs {actionPoints} AP."),

    "Lightning Rod": Whole(
        "For {turns} turns, enemy Lightning spells aimed at your side strike them instead, for {less}% less, and they regain Mana equal to {mana}% of the damage.",
        lambda turns, less, mana: [part("draw-spells", "ally", turns=turns, elements=["lightning"], percent=-less, manaPercent=mana)],
        "Make yourself or an ally a lightning rod for {turns} turns: enemy Lightning spells at the party strike them instead for half damage, and a fifth of it returns as Mana.",
        # Ranks of Effect strength raise both, and the words couldn't follow them.
        changed={"half damage": "{percent} less damage", "a fifth of it": "{mana} of it"}),

    "Raging Storm": Whole(
        "A heavy {spell.actionPoints} AP storm; every enemy struck is {status}. Each enemy also has {status_2} by the storm's rain, ready for Electrocute.",
        lambda status, status_2: [hit("all-enemies"), status.on("all-enemies"), status_2.on("all-enemies")],
        "Unleash a raging storm on all enemies for {power} Lightning damage, Shocking every one of them. The storm's rain has a {chance} chance to Soak each of them. "
        "This spell costs {actionPoints} AP."),

    "Wrath Bolt": Whole(
        "Takes your whole turn ({spell.actionPoints} AP); a {chance}% chance to stun the target for {turns} turn.",
        lambda chance, turns: [hit(), stun("target", chance, turns)],
        "Pour your whole turn into a bolt of wrath on one enemy for {power} Lightning damage, with a {chance} chance to stun it. This spell costs {actionPoints} AP."),

    "Superconductor": Whole(
        "Links every enemy struck for {turns} turns: whenever one takes Lightning damage, every other linked enemy takes {share}% of it.",
        # After its hit, which isn't shared (GM7-62); every later one is, and what was spread spreads no further (GM7-69).
        lambda turns, share: [hit("all-enemies"), part("link", "all-enemies", onto="other-enemies", turns=turns, percent=share, elements=["lightning"])],
        "Turn the enemy line into a superconductor for {power} Lightning damage: for {turns} turns, Lightning damage to any of them also strikes all the others for {2.percent}."),
}
