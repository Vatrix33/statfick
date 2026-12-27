"""The parts and the texts of the 45 Earth spells (GM7 step A5), in their drafts' order: Batch-04-Earth.md, then New-04-Earth.md.

A number that no rank raises stays the word the approved text has (GM7-49).
"""
from words import ALL, Whole, barrier, effect, hit, lasting, of_level, part, said, stun, summon, trigger

# GM7-47: the reworked spells that don't cost 3 Action Points say so like all others.
ITS_COST = " This spell costs {actionPoints} AP."

SPELLS = {
    "Minor Fortify": Whole(
        "Armor +{amount}% for {turns} turns on yourself.",
        lambda amount, turns: [lasting("self", effect("defense-percent", target="armor", amount=amount), turns)],
        "Fortify yourself with earth, increasing your Armor by {amount} for {turns} turns."),

    "Rock Bolt": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "A bolt of rocks that deals {power} Earth damage, with a {chance} chance to Crack the target for {turns} turns."),

    "Knocked": Whole(
        "Your next weapon attack (melee or ranged) deals [X] more Earth damage, has {status} and keeps its {stunning}% chance to stun.",
        # One turn, as in the old game: "keeps its".
        lambda status, stunning: [part("charge", "self", percent=ALL, attacks=said(1, "Your next weapon attack"), then=[
            status.on("other"), stun("other", stunning, said(1, "chance to stun"))])],
        "Weigh your weapon with stone: your next attack deals {power} more Earth damage, with a {chance} chance to Crack the target and a {1.2.chance} chance to stun it.",
        added=ITS_COST),

    "Pebble Spray": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Spray all enemies with sharp stones for {power} Earth damage; each has a {chance} chance to be Cracked for {turns} turns."),

    "Rock Body": Whole(
        "For {turns} turns: Armor +{armor}%, your unarmed attacks deal [X] more Earth damage and have {status}.",
        lambda turns, armor, status: [
            lasting("self", effect("defense-percent", target="armor", amount=armor), turns),
            part("charge", "self", percent=ALL, turns=turns, weaponType="unarmed", then=[status.on("other")])],
        "Turn your skin to rock for {turns} turns: Armor +{amount}, and your unarmed blows deal {power} more Earth damage, each with a {chance} chance to Crack."),

    "Dragonbreath - Erode": Whole(
        "Its weakening effect stays (Armor −{amount}% for {turns} turns, which Dragon's Breath lengthens).",
        lambda amount, turns: [hit(), lasting("target", effect("defense-percent", target="armor", amount=-amount), turns, weakening=True)],
        "Breathe a gust of eroding dust on one enemy for {power} Earth damage and reduce its Armor by {amount} for {turns} turns."),

    "Quick Drill": Whole(
        "Stays a {spell.actionPoints} AP spell; {status}.",
        lambda status: [hit(), status.on("target")],
        "Shoot out a small earthen drill for {power} Earth damage, with a {chance} chance to Crack the target for {turns} turns. This spell costs {actionPoints} AP."),

    "Stone Spike": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Drive stone into one enemy for {power} Earth damage and Crack it for {turns} turns."),

    "Faultline": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Split the ground beneath all enemies for {power} Earth damage; each has a {chance} chance to be Cracked for {turns} turns."),

    "Stone Bastion": Whole(
        "Armor +{armor}% and Evasion −{evasion}% for {turns} turns on yourself or an ally.",
        lambda armor, evasion, turns: [
            lasting("ally", effect("defense-percent", target="armor", amount=armor), turns), lasting("ally", effect("defense-percent", target="evasion", amount=-evasion), turns)],
        "Encircle yourself or an ally with stone for {turns} turns, increasing Armor by {amount} but decreasing Evasion by {2.amount}."),

    "Petrifying Grasp": Whole(
        "Speed −{amount}% for {turns} turns; {status}.",
        lambda amount, turns, status: [hit(), status.on("target"), lasting("target", effect("stat-percent", target="speed", amount=-amount), turns)],
        "Stone creeps over one enemy for {power} Earth damage, decreasing its Speed by {amount} for {3.turns} turns, with a {chance} chance to Crack it."),

    "Fault Breaker": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Crack one enemy's guard for {power} Earth damage, Cracking it <twice|stacks> over for {turns} turns."),

    "Summon - Greater Earth Spirit": Whole(
        "Summons a Greater Earth Spirit (Level {level}, {hp} HP today, summoned with +{more_hp}% HP and +{more_damage}% damage); {grows}. "
        "Its hits have {status}; it has a {steps_in}% chance to intercept a weapon attack aimed at its summoner (task 10's reworked Overprotective, on a spell). One at a time.",
        # The spirit steps in, for nobody but its summoner, and not before a spell.
        lambda level, grows, status, steps_in: [summon(of_level("greater-earth-spirit", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]),
            lasting("summon", effect("intercept-ally-attack-chance", amount=steps_in, attackKinds=["melee", "ranged"], onlySummoner=True))])],
        "Summon a friendly Greater Earth Spirit whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to Crack; it has a {amount} chance to step in front of a weapon attack aimed at you. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)", "more_hp": "the old game's", "more_damage": "the old game's"}),

    "Mountain Crusher": Whole(
        "Deals {more}% more for each **Cracked** stack the target already has (up to +{most}%), then Cracks it with {stacks} stacks for {turns} turns.",
        lambda more, most, stacks, turns: [
            hit(more=[{"percent": more, "per": "stacks", "status": "cracked", "most": most}]), part("status", "target", status="cracked", stacks=stacks, turns=turns)],
        "Drop crushing stone on one enemy for {power} Earth damage, {more} more for each Crack it already has; it is Cracked <twice|stacks> over for {turns} turns."),

    "Fortress of Stone": Whole(
        "Every ally's Armor +{armor}% and Evasion −{evasion}% for {turns} turns.",
        lambda armor, evasion, turns: [
            lasting("all-allies", effect("defense-percent", target="armor", amount=armor), turns), lasting("all-allies", effect("defense-percent", target="evasion", amount=-evasion), turns)],
        "Raise protective stone around all allies, increasing their Armor by {amount} and decreasing their Evasion by {2.amount} for {turns} turns."),

    "Quake Hammer": Whole(
        "A {stunning}% chance to stun the target for {stunned} turn; {status}.",
        lambda stunning, stunned, status: [hit(), status.on("target"), stun("target", stunning, stunned)],
        "Crush one enemy with a quaking hammer for {power} Earth damage, with a {3.chance} chance to stun it and a {chance} chance to Crack it."),

    "Sundering Rift": Whole(
        "{status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Split the ground beneath all enemies for {power} Earth damage and Crack every one of them for {turns} turns."),

    "Obsidian Spire": Whole(
        "A {stunning}% chance to stun the target for {stunned} turn.",
        lambda stunning, stunned: [hit(), stun("target", stunning, stunned)],
        "Impale one enemy with jagged obsidian for {power} Earth damage, with a {chance} chance to stun it for {turns} turn."),

    "Mountain Shelter": Whole(
        "Every ally takes {less}% less weapon damage for {turns} turns.",
        lambda less, turns: [lasting("all-allies", effect("incoming-weapon-damage-percent", amount=-less), turns)],
        "Raise the mountain around all allies: for {turns} turns they take {amount} less weapon damage."),

    "Avalanche": Whole(
        "Each enemy struck has a {buried}% chance to be buried: it loses {ap} AP at its next turn. Each enemy also has {status}: snow and ice.",
        lambda buried, ap, status: [hit("all-enemies"), status.on("all-enemies"), part("action-points", "all-enemies", amount=-ap, chance=buried)],
        "Bury all enemies under an avalanche for {power} Earth damage; each has a {3.chance} chance to lose {amount} AP on its next turn. Each also has a {chance} chance to be Chilled."),

    "Summon - Earth Elemental": Whole(
        "Summons an Earth Elemental (Level {level}, {hp} HP today, summoned with +{more_hp}% HP); {grows}. "
        "Its hits have {status}; while it stands, its side's Armor is {more}% higher. One at a time.",
        lambda level, grows, status, more: [summon(of_level("earth-elemental", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]), lasting("all-allies", effect("defense-percent", target="armor", amount=more))])],
        "Summon a friendly Earth Elemental whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to Crack; while it stands, your side's Armor is {amount} higher. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)", "more_hp": "the old game's"}),

    "Seismic Crown": Whole(
        "{status}, with a {second}% chance of a second stack.",
        lambda status, second: [hit("all-enemies"), status.on("all-enemies"), part("status", "all-enemies", status="cracked", chance=second, turns=status.turns)],
        "Fracture the ground under all enemies for {power} Earth damage, Cracking each for {turns} turns, with a {chance} chance to Crack it <twice|2.stacks+3.stacks>."),

    "Meteor Spire": Whole(
        "The falling spire splashes every other enemy for {splash}% of [X]; a {stunning}% chance to stun the target for {stunned} turn. {status}: a falling meteor.",
        lambda splash, stunning, stunned, status: [hit(), hit("other-enemies", percent=splash), status.on("target"), stun("target", stunning, stunned)],
        "Bring a stone spire down on one enemy for {power} Earth damage, splashing every other enemy for {2.percent} of that, with a {4.chance} chance to stun the target. "
        "The target has a {chance} chance to catch fire for {turns} turns."),

    "Summon - Stone Giant": Whole(
        "As approved in the sample (SP31, SP32): the Level {level} Stone Giant; {grows}; each of its hits has {status}. One at a time.",
        lambda level, grows, status: [summon(of_level("stone-giant", level), grows, while_=[trigger("summon", "hits", [status.on("other")])])],
        "Summon a friendly Stone Giant whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more. "
        "Each of its blows has a {chance} chance to Crack its target for {turns} turns. Only one may be active at a time."),

    "Faultline Burst": Whole(
        "Each enemy takes {more}% more for each **Cracked** stack it has (up to +{most}%).",
        lambda more, most: [hit("all-enemies", more=[{"percent": more, "per": "stacks", "status": "cracked", "most": most}])],
        "Burst the fault lines beneath all enemies for {power} Earth damage, {more} more against each for every Crack it carries."),

    "Obsidian Pillar": Whole(
        "The pillar stays between you: you gain a **barrier** of {share}% of the damage dealt for {turns} turns.",
        lambda share, turns: [hit(), part("barrier", "self", damagePercent=share, turns=turns)],
        "Raise an obsidian pillar through one enemy for {power} Earth damage; it shields you with a barrier of {damage} of the damage dealt for {turns} turns."),

    "Continental Break": Whole(
        "{status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Break the continent beneath all enemies for {power} Earth damage, Cracking each <twice|stacks> over for {turns} turns."),

    "World's Weight": Whole(
        "Deals {more}% more for every {every} Armor the target has, up to +{most}%; a {stunning}% chance to stun it for {stunned} turn.",
        lambda more, every, most, stunning, stunned: [hit(more=[{"percent": more, "per": "target-armor", "every": every, "most": most}]), stun("target", stunning, stunned)],
        "Crush one enemy under the world's weight for {power} Earth damage, more the heavier its Armor (up to <half|most> again), with a {chance} chance to stun it."),

    "Seismic Cathedral": Whole(
        "The ground heaves: every enemy struck loses {ap} AP at its next turn.",
        lambda ap: [hit("all-enemies"), part("action-points", "all-enemies", amount=-ap)],
        "Shake the ground beneath all enemies for {power} Earth damage; every one of them loses {amount} AP on its next turn."),

    "Mantlebreaker": Whole(
        "**Cracks** the target to the full {stacks} stacks for {turns} turns.",
        lambda stacks, turns: [hit(), part("status", "target", status="cracked", stacks=stacks, turns=turns)],
        "Break one enemy's mantle for {power} Earth damage and Crack it <three|stacks> times over for {turns} turns."),

    "Worldheart Bastion": Whole(
        "Heals every ally for [X] plus {hp}% of maximum HP, and for {turns} turns their Armor is {armor}% higher and they take {less}% less spell damage.",
        lambda hp, turns, armor, less: [
            part("heal", "all-allies", percent=ALL, maxHpPercent=hp), lasting("all-allies", effect("defense-percent", target="armor", amount=armor), turns),
            lasting("all-allies", effect("incoming-spell-damage-percent", amount=-less), turns)],
        "Call on the world's heart: every ally regains {power} HP plus {maxHp} of maximum HP and, for {turns} turns, has {amount} more Armor and takes {3.amount} less spell damage."),

    "Pebble Shot": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Shoot a pebble at one enemy for {power} Earth damage, with a {chance} chance to Crack it for {turns} turns. This spell costs {actionPoints} AP."),

    "Stoneskin": Whole(
        "They take {less}% less weapon damage for {turns} turns.",
        lambda less, turns: [lasting("ally", effect("incoming-weapon-damage-percent", amount=-less), turns)],
        "Harden the skin of yourself or an ally to stone: {amount} less weapon damage for {turns} turns."),

    "Sandblast": Whole(
        "Each enemy struck has {status}. Each enemy also has {status_2}: blinding sand.",
        lambda status, status_2: [hit("all-enemies"), status.on("all-enemies"), status_2.on("all-enemies")],
        "Scour all enemies with blasting sand for {power} Earth damage; each has a {chance} chance to be Cracked. Each also has a {3.chance} chance to be blinded Off-Balance."),

    "Earthen Wall": Whole(
        "Ranged weapon attacks against your side deal {less}% less for {turns} turns.",
        # It lies on those behind the wall, as the smoke of Smoke Screen does.
        lambda less, turns: [lasting("all-allies", effect("incoming-attack-damage-percent", amount=-less, attackKinds=["ranged"]), turns)],
        "Raise an earthen wall before the party: for {turns} turns, ranged attacks against them deal {amount} less."),

    "Taunting Stone": Whole(
        "For {turns} turns, every enemy's single-target attack has a {drawn}% chance to aim at them instead of its chosen target, and they take {less}% less damage (new: a taunt).",
        # Of every attack, a weapon's or a spell's, and of what spreads from one or comes back. The battle doesn't lower by it what a status takes at a turn's start, a Burning or a Bleeding.
        lambda turns, drawn, less: [lasting("ally", effect("taunt-chance", amount=drawn), turns), lasting("ally", effect("incoming-attack-damage-percent", amount=-less), turns)],
        "Mark yourself or an ally with a taunting stone for {turns} turns: enemies' attacks are drawn to them half of the time, and they take {2.amount} less damage.",
        # Ranks of Effect strength raise it, and "half" couldn't follow them.
        changed={"half of the time": "{amount} of the time"},
        # The record is the same with each answer (a rule for A9).
        open=("asked by step A5 (GM7-77, with Water Prison): is it 15% less of what a status takes at a turn's start too (recommended: yes, of all damage, as the text says; today only of attacks)",)),

    "Boulder": Whole(
        "{status}, ready for Earth's Topple, and {status_2} (the knock-down's AP loss becomes the Off-Balance).",
        lambda status, status_2: [hit(), status.on("target"), status_2.on("target")],
        "Roll a boulder into one enemy for {power} Earth damage, with a {chance} chance to knock it Off-Balance and a {3.chance} chance to Crack it."),

    "Mudslide": Whole(
        "Each enemy struck has a {mired}% chance to lose {ap} AP at its next turn, a **Soaked** one for certain; then each has {status} (mud is earth and water).",
        # Who is Soaked is asked as it was before the spell, so its own Soaked, which comes last, makes nobody's loss certain.
        lambda mired, ap, status: [
            hit("all-enemies"), part("action-points", "all-enemies", amount=-ap, chance=mired, when={"without": "soaked"}),
            part("action-points", "all-enemies", amount=-ap, when={"status": "soaked"}), status.on("all-enemies")],
        "Bring a mudslide down on all enemies for {power} Earth damage; each has a {chance} chance to lose {amount} AP on its next turn (every Soaked one does), and then a {4.chance} chance to be Soaked."),

    "Crystal Shards": Whole(
        "{shards} shards each strike a random enemy for [X], each with {status} and {status_2}.",
        lambda shards, status, status_2: [hit("random-enemy", strikes=shards), status.on("random-enemy"), status_2.on("random-enemy")],
        "Hurl <four|strikes> crystal shards at random enemies, each dealing {power} Earth damage with a {chance} chance to Crack and a {3.chance} chance to make its target Bleed.",
        reference=", per shard; {shards}, {all}% in all", follows={"all": lambda tier_share, shards: tier_share * shards}),

    "Turn to Stone": Whole(
        "The target is turned to stone: it can't act on its next turn; when it wakes it is **Cracked** with {stacks} stacks for {turns} turns. "
        "The same enemy can't be turned to stone again for {rest} turns; a boss resists {resists} the time.",
        lambda stacks, turns, rest, resists: [
            hit(),
            part("hold", "target", as_="stone", turns=said(1, "its next turn"), bossResistsPercent=resists * 100, restTurns=rest, while_=[
                trigger("bearer", "ends", [part("status", "bearer", status="cracked", stacks=stacks, turns=turns)])]),
            # A boss that resists is Cracked at once (GM7-71).
            part("status", "target", status="cracked", stacks=stacks, turns=turns, when={"resisted": True})],
        "Turn one enemy to stone for {power} Earth damage: it can't act on its next turn and wakes Cracked <twice|stacks> over. "
        "It can't be petrified again for {restTurns} turns, and a boss resists <half|bossResists> the time.",
        # The record is the same with each answer (A13's rules).
        open=(
            "asked by step A5 (GM7-74): what does it do to an enemy that can't be petrified again yet (recommended: only the damage, for it is Cracked as it wakes; not Cracked at once as a boss that resists)",
            "asked by step A5 (GM7-75): from when do the 3 turns count (recommended: from the moment it turns to stone, so the lost turn is the first of them; not from its waking)")),

    "Seismic Charge": Whole(
        "For {turns} turns, the weapon attacks of yourself or an ally each deal [X] more Earth damage and have {status}.",
        lambda turns, status: [part("charge", "ally", percent=ALL, turns=turns, then=[status.on("other")])],
        "Charge the weapon of yourself or an ally with seismic force for {turns} turns: each attack deals {power} more Earth damage, with a {chance} chance to Crack."),

    "Earthquake": Whole(
        "A heavy {spell.actionPoints} AP quake; every enemy struck is {status} and has a {shaken}% chance to lose {ap} AP at its next turn.",
        lambda status, shaken, ap: [hit("all-enemies"), status.on("all-enemies"), part("action-points", "all-enemies", amount=-ap, chance=shaken)],
        "Shake the earth under all enemies for {power} Earth damage, Cracking every one of them; each has a {chance} chance to lose {amount} AP on its next turn. This spell costs {actionPoints} AP."),

    "Granite Bulwark": Whole(
        "A **barrier** of [X] on every ally for {turns} turns, and their Armor +{armor}% for {turns} turns.",
        # The Armor stays for its turns, whether the barrier breaks before or not.
        lambda turns, armor: [barrier("all-allies", turns), lasting("all-allies", effect("defense-percent", target="armor", amount=armor), turns)],
        "Raise a granite bulwark around the party: every ally gains a barrier that absorbs {power} damage and {amount} more Armor for {turns} turns."),

    "Tectonic Spike": Whole(
        "A {spell.actionPoints} AP spell; it {status}.",
        lambda status: [hit(), status.on("target")],
        "Drive a tectonic spike into one enemy for {power} Earth damage and Crack it <twice|stacks> over. This spell costs {actionPoints} AP."),

    "Shattered Earth": Whole(
        "Every enemy struck is **Cracked** to the full {stacks} stacks for {turns} turns.",
        lambda stacks, turns: [hit("all-enemies"), part("status", "all-enemies", status="cracked", stacks=stacks, turns=turns)],
        "Shatter the earth under all enemies for {power} Earth damage, Cracking every one of them <three|stacks> times over for {turns} turns."),
}
