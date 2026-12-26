"""The parts and the texts of the 47 Basic spells (GM7 step A5), in their drafts' order: Batch-01-Basic.md, then New-01-Basic.md.

Asked, and written as recommended: a number that no rank raises stays the word the approved text has, `<five|strikes>`. "Told, not asked" in
Magic.md says "always digits". make.py names the spells it is about.
"""
from drafts import ELEMENTS
from words import ALL, Whole, answered, barrier, effect, hit, lasting, of_level, part, reaction, said, summon, trigger

# GM7-47: the reworked spells that don't cost 3 Action Points say so like all others.
ITS_COST = " This spell costs {actionPoints} AP."

SPELLS = {
    "Spell Bolt": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "A bolt of raw Mana that deals {power} Basic damage, with a {chance} chance to Expose the target for {turns} turns."),

    "Magic Shield": Whole(
        "A **barrier** of [X] on yourself for {turns} turns: it absorbs damage from weapons and spells until it breaks or fades (barriers exist on artifacts; new on spells).",
        lambda turns: [barrier("self", turns)],
        "Wrap yourself in a shield of Mana that absorbs the next {power} damage you take within {turns} turns."),

    "Reinforce": Whole(
        "Strength and Dexterity +{amount}% for {turns} turns on yourself or an ally.",
        lambda amount, turns: [lasting("ally", effect("stat-percent", target=attribute, amount=amount), turns) for attribute in ("strength", "dexterity")],
        "Reinforce yourself or an ally with Mana, raising Strength and Dexterity by {amount} for {turns} turns."),

    "Overcharge Cannon": Whole(
        "Takes your whole turn ({spell.actionPoints} AP) instead of stunning you for the next one.",
        lambda: [hit()],
        "Pour your whole turn into a mighty shot of Mana that deals {power} Basic damage.",
        added=ITS_COST),

    "Mana Needle": Whole(
        "Siphons Mana: you regain {mana}% of the damage dealt as Mana.",
        lambda mana: [hit(), part("drain", manaPercent=mana)],
        "Pierce one enemy with Mana for {power} Basic damage and regain Mana equal to {mana} of the damage dealt."),

    "Power Shot": Whole(
        "Your next spell within {turns} turns gains {more}% power.",
        lambda turns, more: [hit(), part("next-spell", "self", turns=turns, powerPercent=more)],
        "Fire a strengthening bolt of Mana for {power} Basic damage; your next spell within {turns} turns gains {2.power} power."),

    "Manastrike": Whole(
        "Your next weapon attack (melee or ranged) deals [X] more Basic damage and has {status}.",
        lambda status: [part("charge", "self", percent=ALL, attacks=said(1, "Your next weapon attack"), then=[status.on("other")])],
        "Charge your weapon with Mana: your next attack deals {power} more Basic damage, with a {chance} chance to Expose the target for {turns} turns.",
        added=ITS_COST),

    "Elemental Screen": Whole(
        "Yourself or an ally takes {less}% less damage from the spells of every element but Basic for {turns} turns.",
        lambda less, turns: [lasting("ally", effect(
            "incoming-element-damage-percent", amount=-less, attackKinds=["spell"], elements=[element for element in ELEMENTS if element != "basic"]), turns)],
        "Screen yourself or an ally from elemental magic: {amount} less damage from Fire, Water, Earth, Wind, Lightning, Ice, Holy, Dark, Nature, Death and Blood spells for {turns} turns."),

    "Mana Fracture": Whole(
        "**Burns Mana**: the target loses Mana equal to {burned}% of the damage dealt.",
        lambda burned: [hit(), part("mana-burn", "target", percent=burned)],
        "Fracture one enemy's Mana flow for {power} Basic damage; it loses Mana equal to half of the damage.",
        changed={"half of the damage": "{2.percent} of the damage"}),

    "Arcane Lance": Whole(
        "The target's resistance counts {points} points lower against it (never below {least}); {status}.",
        lambda points, status: [hit(penetration=points), status.on("target")],
        "Condense raw Mana into a piercing lance for {power} Basic damage that cuts through {penetration} points of resistance, with a {chance} chance to Expose the target for {turns} turns.",
        left_out={"least": "so it is with every penetration"}),

    "Mana Ward": Whole(
        "A **barrier** of [X] on yourself or an ally for {turns} turns.",
        lambda turns: [barrier("ally", turns)],
        "Wrap yourself or an ally in condensed Mana that absorbs the next {power} damage they take within {turns} turns."),

    "Arcane Infusion": Whole(
        "Your next {attacks} weapon attacks each deal [X] more Basic damage and have {status}.",
        lambda attacks, status: [part("charge", "self", percent=ALL, attacks=attacks, then=[status.on("other")])],
        "Infuse your weapon with raw Mana: your next <two|attacks> attacks each deal {power} more Basic damage, with a {chance} chance to Expose the target for {turns} turns."),

    "Arcane Intercept": Whole(
        "The next enemy spell that targets them deals {less}% less; lasts {turns} turns or until it intercepts one.",
        lambda less, turns: [lasting("ally", effect("incoming-attack-damage-percent", amount=-less, attackKinds=["spell"], hits=said(1, "The next enemy spell")), turns)],
        "Set a Mana intercept on yourself or an ally: the next enemy spell aimed at them within {turns} turns deals {amount} less.",
        added=ITS_COST),

    "Arcane Barrage": Whole(
        "Fires {bolts} bolts at random enemies, each for [X] and each with {status}.",
        lambda bolts, status: [hit("random-enemy", strikes=bolts), status.on("random-enemy")],
        "Rain <five|strikes> bolts of Mana on random enemies, each dealing {power} Basic damage with a {chance} chance to Expose its target for {turns} turns.",
        reference=", per bolt; {bolts} bolts, {all}% in all", follows={"all": lambda tier_share, bolts: tier_share * bolts}),

    "Grand Mana Ward": Whole(
        "A **barrier** of [X] on every ally for {turns} turns.",
        lambda turns: [barrier("all-allies", turns)],
        "Raise a broad Mana barrier that absorbs the next {power} damage each ally takes within {turns} turns."),

    "Aether Rupture": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Rupture the Mana around one enemy for {power} Basic damage and Expose it <twice|stacks> over for {turns} turns."),

    "Arcane Shrapnel": Whole(
        "Siphons Mana: you regain {mana}% of all the damage dealt as Mana; each enemy struck has {status}.",
        lambda mana, status: [hit("all-enemies"), status.on("all-enemies"), part("drain", manaPercent=mana)],
        "Shatter Mana over all enemies for {power} Basic damage each; regain Mana equal to {mana} of the damage dealt, and each enemy has a {chance} chance to be Exposed for {turns} turns."),

    "Aether Cascade": Whole(
        "**Burns Mana:** each enemy struck loses Mana equal to {burned}% of the damage it took.",
        lambda burned: [hit("all-enemies"), part("mana-burn", "all-enemies", percent=burned)],
        "Flood the enemy line with unstable Mana for {power} Basic damage; each enemy loses Mana equal to {2.percent} of the damage it took."),

    "Spellbreaker Lance": Whole(
        "Ends the target's newest buff; if it had none, the lance deals {more}% more.",
        # The hit asks first whether it has one.
        lambda more: [hit(more=[{"percent": more, "when": {"noBuff": True}}]), part("dispel", "target", amount=said(1, "newest buff"))],
        "Drive a spellbreaking lance through one enemy for {power} Basic damage, ending its newest buff; an enemy without one takes {more} more."),

    "Mana Bastion": Whole(
        "Every ally takes {spells}% less spell damage and {weapons}% less weapon damage for {turns} turns.",
        lambda spells, weapons, turns: [
            lasting("all-allies", effect("incoming-spell-damage-percent", amount=-spells), turns), lasting("all-allies", effect("incoming-weapon-damage-percent", amount=-weapons), turns)],
        "Raise a bastion of Mana around the party: for {turns} turns every ally takes {amount} less spell damage and {2.amount} less weapon damage."),

    "Dragonbreath - Aether Storm": Whole(
        "Its weakening effect stays (Evasion −{amount}% for {turns} turns, which the Dragonkin's Dragon's Breath lengthens); each enemy also has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("defense-percent", target="evasion", amount=-amount), turns, weakening=True)],
        "Exhale raw aether across all enemies for {power} Basic damage, reducing their Evasion by {amount} for {3.turns} turns, with a {chance} chance to Expose each for {2.turns} turns."),

    "Aether Nova": Whole(
        "{status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Detonate Mana across all enemies for {power} Basic damage and Expose every one of them for {turns} turns."),

    "Arcane Cataclysm": Whole(
        "A second wave strikes every enemy at the start of your next turn for {share} of [X].",
        lambda share: [hit("all-enemies"), trigger("self", "turn-start", [hit("all-enemies", percent=share * 100)], turns=said(1, "the start of your next turn"))],
        "Unleash unstable Mana across all enemies for {power} Basic damage; it strikes them again at the start of your next turn for <half|2.1.percent> of that.",
        reference=", now, and {later}% more at the start of your next turn", follows={"later": lambda tier_share, share: tier_share * share}),

    "Aether Severance": Whole(
        "A {chance}% chance to **Sever** the target: it can't cast spells on its next turn.",
        lambda chance: [hit(), lasting("target", effect("spellcasting-disabled"), said(1, "its next turn"), chance=chance)],
        "Sever one enemy's Mana flow for {power} Basic damage, with a {chance} chance that it can't cast spells on its next turn."),

    "Arcane Reversal": Whole(
        "The next enemy spell that targets you within {turns} turns is turned back on its caster with {share}% of its power (Ur-Mat's Rebounding Words, on a spell).",
        lambda turns, share: [part("spell-guard", "self", turns=turns, reflectPercent=share)],
        "Weave a reversal around yourself: the next enemy spell aimed at you within {turns} turns rebounds on its caster with {reflect} of its power."),

    "Arcane Sundering": Whole(
        "Ends the newest buff on every enemy struck.",
        lambda: [hit("all-enemies"), part("dispel", "all-enemies", amount=said(1, "the newest buff"))],
        "Rend all enemies for {power} Basic damage and tear away each one's newest buff."),

    "Aether Verdict": Whole(
        "Its **Resonance** counts {strength}: +{each}% for each different status on the target, up to +{most}%.",
        lambda strength: [hit(reactionStrength=strength)],
        "Pass judgement on one enemy for {power} Basic damage; it deals <each>% more for each different status the target carries, up to <most>%.",
        follows={"each": lambda strength: strength * reaction("resonance")["damagePercent"], "most": lambda strength: strength * reaction("resonance")["mostDamagePercent"]}),

    "Prism Aegis": Whole(
        "A **barrier** of [X] on yourself or an ally for {turns} turns; while it holds they take {less}% less spell damage, and when it breaks or fades it bursts on every enemy "
        "for {share} of [X] Basic damage.",
        lambda turns, less, share: [barrier("ally", turns, while_=[
            lasting("bearer", effect("incoming-spell-damage-percent", amount=-less)), trigger("bearer", "ends", [hit("all-enemies", percent=share * 100)])])],
        "Raise a prismatic aegis on yourself or an ally that absorbs the next {power} damage within {turns} turns and cuts spell damage by {amount} while it holds; when it ends, it bursts on "
        "all enemies for <half|1.2.1.percent> of {power} Basic damage.",
        fixed={"half": "it is a share of the power at once, and Effect strength raises none of those"}),

    "Null Star": Whole(
        "The star hangs over the enemies: at the start of each of your next {times} turns it strikes every enemy for {share}% of [X], each strike always **Exposing** them ({stacks} stack) for {turns} turns.",
        lambda times, share, stacks, turns: [hit("all-enemies"), trigger("self", "turn-start", [
            hit("all-enemies", percent=share), part("status", "all-enemies", status="exposed", stacks=stacks.unless(1), turns=turns)], turns=times)],
        "Raise a null star over all enemies for {power} Basic damage; at the start of each of your next {turns} turns it strikes them again for {2.1.percent} of that and Exposes them.",
        reference=", now; each later strike {share}% of [X], about {later}% of the reference", follows={"later": lambda tier_share, share: round(tier_share * share / 100)}),

    "Absolute Aether": Whole(
        "Ignores all resistance and barriers.",
        lambda: [hit(ignores=["resistance", "barriers"])],
        "Blast one enemy with absolute aether for {power} Basic damage that no resistance or barrier can lessen."),

    "Fracture the Law": Whole(
        "Ends every buff on every enemy struck, and {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies"), part("dispel", "all-enemies")],
        "Unravel the laws that hold all enemies for {power} Basic damage, ending all of their buffs and Exposing each <three|stacks> times over for {turns} turns."),

    "Axiom Lance": Whole(
        "An enemy left below {below}% of its maximum HP is unmade (defeated; new); bosses can't be unmade.",
        lambda below: [hit(), part("defeat", "target", hpBelowPercent=below)],
        "Pierce one enemy with an axiom for {power} Basic damage; if it is left below {hpBelow} of its maximum HP, it is unmade. Bosses can't be."),

    "Axiom Unbound": Whole(
        "All of every enemy's basic stats −{amount}% for {turns} turns, and {status}.",
        lambda amount, turns, status: [hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("all-stats-percent", amount=-amount), turns)],
        "Unmake the laws governing all enemies for {power} Basic damage, reducing all their basic stats by {amount} and Exposing each <three|stacks> times over for {turns} turns."),

    "Mana Dart": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Flick a dart of raw Mana at one enemy for {power} Basic damage, with a {chance} chance to Expose it for {turns} turns. This spell costs {actionPoints} AP."),

    "Mana Focus": Whole(
        "Your next spell within {turns} turns costs {less}% less Mana.",
        lambda turns, less: [part("next-spell", "self", turns=turns, manaPercent=-less)],
        "Gather your Mana: your next spell within {turns} turns costs {mana} less Mana. This spell costs {actionPoints} AP."),

    "Mana Scatter": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Scatter raw Mana over all enemies for {power} Basic damage; each has a {chance} chance to be Exposed for {turns} turns."),

    "Dispel Magic": Whole(
        "On an enemy, ends its newest buff; on an ally (or yourself), ends their newest debuff.",
        lambda: [part("dispel", "target", amount=said(1, "its newest buff")), part("cure", "ally", amount=said(1, "their newest debuff"), newest=True)],
        "Unravel one spell: an enemy loses its newest buff, or an ally is freed of their newest debuff. This spell costs {actionPoints} AP."),

    "Glyph of Exposure": Whole(
        "Places a glyph: the target is **Exposed** ({stacks} stack) at the start of each of its next {times} turns, so it reaches {reached} stacks.",
        lambda stacks, times: [hit(), trigger("target", "turn-start", [
            part("status", "bearer", status="exposed", stacks=stacks.unless(1), turns=answered(2, "GM7-8, row N7: each lasts 2 turns, and the next one renews it"))], turns=times)],
        "Burn a glyph into one enemy for {power} Basic damage; at the start of each of its next {turns} turns it is Exposed <once|=stacks> more.",
        follows={"reached": lambda stacks, times: stacks * times}),

    "Mana Transfer": Whole(
        "You give an ally up to [X] of your Mana; they gain it plus {more}%.",
        lambda more: [part("give-mana", "ally", percent=ALL, gainPercent=more.plus(100))],
        "Pour your own Mana into an ally: you give up to {power} Mana, and they gain it plus a <fifth|=more> more.",
        reference=", as the Mana you give"),

    "Summon - Mana Golem": Whole(
        "Summons a Mana Golem (a new creature for the port: Level {level}, built like the game's Level {level} spirits, about {hp} HP); {grows}. "
        "Its hits have {status}; when it falls, its summoner regains Mana equal to {mana}% of the golem's maximum HP. One at a time.",
        lambda level, grows, status, mana: [summon(of_level("mana-golem", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]), trigger("summon", "falls", [part("mana", "self", bearerMaxHpPercent=mana)])])],
        "Summon a friendly Mana Golem whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, each with a {chance} chance to Expose; "
        "when it falls, you regain Mana equal to a <tenth|bearerMaxHp> of its maximum HP. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)"}),

    "Arcane Missiles": Whole(
        "{missiles} missiles each strike the target for [X], each with {status}.",
        lambda missiles, status: [hit(strikes=missiles), status.on("target")],
        "Loose <three|strikes> missiles of raw Mana at one enemy, each dealing {power} Basic damage with a {chance} chance to Expose it for {turns} turns.",
        reference=", per missile; {missiles}, {all}% in all", follows={"all": lambda tier_share, missiles: tier_share * missiles}),

    "Arcane Empowerment": Whole(
        "Every ally's spells gain {more}% power for {turns} turns.",
        lambda more, turns: [lasting("all-allies", effect("spell-power-percent", amount=more), turns)],
        "Empower the whole party with raw Mana: for {turns} turns, every ally's spells gain {amount} power."),

    "Prismatic Bolt": Whole(
        "Deals the damage of whichever element the target resists least, and counts as that element for reactions. "
        "A {chance}% chance to apply that element's status for {turns} turns (Basic's Exposed if it strikes as Basic; borrowed, SP61).",
        lambda chance, turns: [hit(element="least-resisted"), part("status", "target", ofElement=True, chance=chance, turns=turns, sharePercent=answered(15, "GM7-46: what Burning takes when it strikes as Fire"))],
        "Split a bolt of Mana through a prism at one enemy for {power} damage of whichever element it resists least. It has a {chance} chance to leave that element's status for {turns} turns.",
        # Holy's own, Blessed, would heal the enemy: as Holy it leaves Exposed (GM7-48). The record's `ofElement` means that, so the parts needn't say it; the text must.
        changed={"that element's status": "that element's status (Exposed for Holy)"}),

    "Spellward Dome": Whole(
        "For {turns} turns, the next enemy spell that targets each ally deals {less}% less (Arcane Intercept for the whole party).",
        lambda turns, less: [lasting("all-allies", effect("incoming-attack-damage-percent", amount=-less, attackKinds=["spell"], hits=said(1, "the next enemy spell")), turns)],
        "Raise a dome of wards over the party: for {turns} turns, the next enemy spell aimed at each of them deals half damage.",
        changed={"half damage": "{amount} less damage"}),

    "Arcane Overload": Whole(
        "Takes your whole turn ({spell.actionPoints} AP) for one great blast; {status}.",
        lambda status: [hit(), status.on("target")],
        "Pour your whole turn into an arcane overload that blasts one enemy for {power} Basic damage, with a {chance} chance to Expose it. This spell costs {actionPoints} AP."),

    "Recursion": Whole(
        "Your next spell within {turns} turns is cast a second time at once, with {share}% of its power, at no cost (Ur-Mat's Echoing Spells law, on a spell).",
        lambda turns, share: [part("next-spell", "self", turns=turns, repeatPercent=share)],
        "Fold your next spell back on itself: within {turns} turns, it is cast a second time for free with {repeat} of its power. This spell costs {actionPoints} AP."),

    "Grand Resonance": Whole(
        "Its **Resonance** counts {strength} times: +{each}% for each different status on each enemy, up to +{most}%.",
        lambda strength: [hit("all-enemies", reactionStrength=strength)],
        "Ring every status on the enemy line into one grand resonance for {power} Basic damage to all, <each>% more against each for every different status it carries (up to <most>%).",
        follows={"each": lambda strength: strength * reaction("resonance")["damagePercent"], "most": lambda strength: strength * reaction("resonance")["mostDamagePercent"]}),
}
