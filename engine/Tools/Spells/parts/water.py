"""The parts and the texts of the 46 Water spells (GM7 step A5), in their drafts' order: Batch-03-Water.md, then New-03-Water.md.

That Water puts out an ally's Burning is the element's own doing (its reaction Steam): a spell has a part for it only where its rule names it.
A number that no rank raises stays the word the approved text has (GM7-49).
"""
from words import ALL, Whole, barrier, effect, hit, lasting, of_level, part, said, summon, trigger

# GM7-47: the reworked spells that don't cost 3 Action Points say so like all others.
ITS_COST = " This spell costs {actionPoints} AP."

SPELLS = {
    "Water Bolt": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "A bolt of water that deals {power} Water damage, with a {chance} chance to Soak the target for {turns} turns."),

    "Mending Spring": Whole(
        "Heals [X]; healing past their maximum HP **overflows** to the most wounded other ally.",
        lambda: [
            part("heal", "ally", percent=ALL),
            part("heal", "most-wounded-other-ally", surplusPercent=said(100, "healing past their maximum HP **overflows**"))],
        "Cover yourself or an ally in healing water, restoring {power} HP; whatever they can't take flows on to your most wounded ally."),

    "Summon - Water Spirit": Whole(
        "Summons a Water Spirit (Level {level}, {hp} HP today); {grows}. Its attacks and spells have {status}. One at a time.",
        lambda level, grows, status: [summon(of_level("water-spirit-mage", level), grows, while_=[trigger("summon", "hits", [status.on("other")])])],
        "Summon a friendly Water Spirit whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks and spells deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to Soak its target. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)"}),

    "Tide Ward": Whole(
        "Removes one debuff (Burning first) and wards them for {turns} turns: the next debuff put on them is washed away at once.",
        # Any Water spell puts out an ally's Burning, and here that is the one debuff (GM7-66; A9's rule).
        lambda turns: [part("cure", "ally", amount=said(1, "Removes one debuff"), first=["burning"]), part("debuff-guard", "ally", turns=turns)],
        "Wrap yourself or an ally in a tide that washes away one debuff and, for {turns} turns, the next one that would take hold."),

    "Seablade": Whole(
        "A quick {spell.actionPoints} AP slice; {status}.",
        lambda status: [hit(), status.on("target")],
        "Shoot out a quick slice of seawater for {power} Water damage, with a {chance} chance to Soak the target for {turns} turns.",
        added=ITS_COST),

    "Soothing Rain": Whole(
        "Ends every Burning on your side, removes one debuff from each ally, and each enemy has {status}.",
        lambda status: [
            part("end-statuses", "all-allies", statuses=["burning"]), part("cure", "all-allies", amount=said(1, "removes one debuff from each ally")), status.on("all-enemies")],
        "Bring a soothing rain over the field: every ally is cleansed of one debuff and any Burning, and each enemy has a {chance} chance to be Soaked for {turns} turns."),

    "Lesser Cascade": Whole(
        "Each cast in a row (yours, without another spell between) adds {more}% damage and {spell.repeatManaPercent}% Mana; {status}.",
        lambda more, status: [hit(more=[{"percent": more, "per": "casts-in-a-row"}]), status.on("target")],
        "A building torrent of water that deals {power} Water damage, with a {chance} chance to Soak the target. "
        "Each cast in a row deals {more} more and costs {repeatMana} more Mana."),

    "Rainveil": Whole(
        "Every ally's Evasion +{amount}% for {turns} turns.",
        lambda amount, turns: [lasting("all-allies", effect("defense-percent", target="evasion", amount=amount), turns)],
        "Veil all allies in rain, increasing their Evasion by {amount} for {turns} turns."),

    "Tidal Spear": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Launch a pressurized spear of water for {power} Water damage, with a {chance} chance to Soak the target for {turns} turns."),

    "Mending Current": Whole(
        "Heals [X] plus {hp}% of maximum HP, then **flows on** to the most wounded other ally for {share}% of [X].",
        lambda hp, share: [part("heal", "ally", percent=ALL, maxHpPercent=hp), part("heal", "most-wounded-other-ally", percent=share)],
        "Wash a restorative current over yourself or an ally for {power} HP plus {maxHp} of maximum HP; it flows on to your most wounded other ally for {2.percent} of {power}."),

    "Mana Spring": Whole(
        "Restores [X] Mana plus {mana}% of maximum Mana to an ally, no longer to yourself.",
        lambda mana: [part("mana", "ally", percent=ALL, maxManaPercent=mana)],
        "Call up a clear spring around an ally, restoring {power} Mana plus {maxMana} of their maximum Mana."),

    "Surging Cure": Whole(
        "Heals [X] plus {hp}% of maximum HP, {more}% more on a target below {below}% of its HP.",
        lambda hp, more, below: [part("heal", "ally", percent=ALL, maxHpPercent=hp, more=[{"percent": more, "when": {"hpBelowPercent": below}}])],
        "Restore {power} HP plus {maxHp} of maximum HP to yourself or an ally, <half|more> again as much if they are below {hpBelow} HP."),

    "Summon - Greater Water Spirit": Whole(
        "Summons a Greater Water Spirit (Level {level}, {hp} HP today, summoned with +{more_hp}% HP and +{more_damage}% damage); {grows}. "
        "Its hits have {status}; when it falls, it heals every ally for {share} of [X]. One at a time.",
        lambda level, grows, status, share: [summon(of_level("greater-water-spirit", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]), trigger("summon", "falls", [part("heal", "all-allies", percent=share * 100)])])],
        "Summon a friendly Greater Water Spirit whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks and spells deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to Soak its target; when it falls, it heals all allies for <half|1.2.1.percent> of {power}. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)", "more_hp": "the old game's", "more_damage": "the old game's"}),

    "Deluge": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Crash a flood over all enemies for {power} Water damage; each has a {chance} chance to be Soaked for {turns} turns."),

    "Restoration Tide": Whole(
        "Heals [X] plus {hp}% of maximum HP and removes {debuffs} debuffs.",
        lambda hp, debuffs: [part("heal", "ally", percent=ALL, maxHpPercent=hp), part("cure", "ally", amount=debuffs)],
        "Surround yourself or an ally with a restoring tide for {power} HP plus {maxHp} of maximum HP, washing away <two|2.amount> debuffs."),

    "Pressure Wave": Whole(
        "Enemies that are **Soaked** take {more}% more.",
        lambda more: [hit("all-enemies", more=[{"percent": more, "when": {"status": "soaked"}}])],
        "Crash a pressure wave through all enemies for {power} Water damage, {more} more to those already Soaked."),

    "Abyssal Torrent": Whole(
        "Every enemy struck is {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Crush all enemies beneath deep water for {power} Water damage and Soak every one of them for {turns} turns."),

    "Life Current": Whole(
        "Heals [X] plus {hp}% of maximum HP; for {turns} turns, the current washes one debuff off them at the start of each of their turns.",
        lambda hp, turns: [
            part("heal", "ally", percent=ALL, maxHpPercent=hp),
            trigger("ally", "turn-start", [part("cure", "bearer", amount=said(1, "washes one debuff off them"))], turns=turns)],
        "Set a living current around yourself or an ally: it heals {power} HP plus {maxHp} of maximum HP and, at the start of each of their next {turns} turns, washes away one debuff."),

    "Undertow Spear": Whole(
        "If the target is **Soaked**, the undertow drags it: it loses {ap} AP at its next turn.",
        lambda ap: [hit(), part("action-points", "target", amount=-ap, when={"status": "soaked"})],
        "Drive a spear of deep water through one enemy for {power} Water damage; if it is Soaked, the undertow costs it {amount} AP on its next turn."),

    "Dragonbreath - Drowning Torrent": Whole(
        "Its weakening effect stays (Wisdom −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("stat-percent", target="wisdom", amount=-amount), turns, weakening=True)],
        "Unleash a crushing torrent across all enemies for {power} Water damage, reducing their Wisdom by {amount} for {3.turns} turns, with a {chance} chance to Soak each for {2.turns} turns."),

    "Tidal Sanctuary": Whole(
        "Heals [X] plus {hp}% of maximum HP, ends their Burning and reduces the spell damage they take by {less}% for {turns} turns.",
        lambda hp, less, turns: [
            part("heal", "ally", percent=ALL, maxHpPercent=hp), part("end-statuses", "ally", statuses=["burning"]),
            lasting("ally", effect("incoming-spell-damage-percent", amount=-less), turns)],
        "Shelter yourself or an ally in a tidal sanctuary: {power} HP plus {maxHp} of maximum HP restored, any Burning put out, and {amount} less spell damage for {turns} turns."),

    "Summon - Water Elemental": Whole(
        "Summons a Water Elemental (Level {level}, {hp} HP today); {grows}. Its hits have {status}; "
        "while it stands, at the start of its turn it washes one debuff off the most afflicted ally. One at a time.",
        lambda level, grows, status: [summon(of_level("water-elemental", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]),
            trigger("summon", "turn-start", [part("cure", "most-afflicted-ally", amount=said(1, "washes one debuff off"))])])],
        "Summon a friendly Water Elemental whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to Soak its target; at the start of each of its turns it washes one debuff off an ally. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)"}),

    "Tidal Rupture": Whole(
        "Every enemy's Evasion −{amount}% for {turns} turns.",
        lambda amount, turns: [hit("all-enemies"), lasting("all-enemies", effect("defense-percent", target="evasion", amount=-amount), turns)],
        "Crush all enemies in a surging tide for {power} Water damage and reduce their Evasion by {amount} for {turns} turns."),

    "Abyssal Pressure": Whole(
        "Siphons Mana: you regain {mana}% of the damage dealt; {status}.",
        lambda mana, status: [hit(), status.on("target"), part("drain", manaPercent=mana)],
        "Compress one enemy beneath deep water for {power} Water damage, regaining Mana equal to {mana} of the damage dealt, with a {chance} chance to Soak it for {turns} turns."),

    "Dragonbreath - Tidal Maw": Whole(
        "Its weakening effect stays (Speed −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("stat-percent", target="speed", amount=-amount), turns, weakening=True)],
        "Crash over all enemies with the tide's maw for {power} Water damage, lowering their Speed by {amount} for {3.turns} turns, with a {chance} chance to Soak each for {2.turns} turns."),

    "Deepcurrent Spear": Whole(
        "The target is {status}.",
        lambda status: [hit(), status.on("target")],
        "Strike one enemy with the deep current for {power} Water damage and Soak it for {turns} turns."),

    "Reservoir Blessing": Whole(
        "Heals every ally for [X] plus {hp}% of maximum HP and ends their Burning.",
        lambda hp: [part("heal", "all-allies", percent=ALL, maxHpPercent=hp), part("end-statuses", "all-allies", statuses=["burning"])],
        "Open a reservoir over the party: every ally regains {power} HP plus {maxHp} of maximum HP and any Burning is put out."),

    "Ocean's Mercy": Whole(
        "Heals every ally for [X] plus {hp}% of maximum HP and removes one debuff from each.",
        lambda hp: [part("heal", "all-allies", percent=ALL, maxHpPercent=hp), part("cure", "all-allies", amount=said(1, "removes one debuff from each"))],
        "Pour the ocean's mercy over the party: every ally regains {power} HP plus {maxHp} of maximum HP and is cleansed of one debuff."),

    "Abyssal Spear": Whole(
        "Evasion −{amount}% for {turns} turns; {status}.",
        lambda amount, turns, status: [hit(), status.on("target"), lasting("target", effect("defense-percent", target="evasion", amount=-amount), turns)],
        "Strike one enemy with an abyssal spear for {power} Water damage, lowering its Evasion by {amount} for {3.turns} turns, with a {chance} chance to Soak it."),

    "Tideborn Refuge": Whole(
        "Heals every ally for [X] plus {hp}% of maximum HP, removes all of their debuffs and reduces the spell damage they take by {less}% for {turns} turns.",
        lambda hp, less, turns: [
            part("heal", "all-allies", percent=ALL, maxHpPercent=hp), part("cure", "all-allies"), lasting("all-allies", effect("incoming-spell-damage-percent", amount=-less), turns)],
        "Raise a tideborn refuge around the party: every ally regains {power} HP plus {maxHp} of maximum HP, is cleansed of every debuff and takes {amount} less spell damage for {turns} turns."),

    "Abyssal Compression": Whole(
        "Deals {more}% more to a **Soaked** target, and its Soaked ends.",
        lambda more: [hit(more=[{"percent": more, "when": {"status": "soaked"}}]), part("end-statuses", "target", statuses=["soaked"])],
        "Crush one enemy under the abyss for {power} Water damage, <half|more> again as much if it is Soaked (which ends it)."),

    "Ocean Without Shores": Whole(
        "Heals every ally for [X] plus {hp}% of maximum HP, restores {mana}% of their maximum Mana and removes all of their debuffs; every enemy is {status}.",
        lambda hp, mana, status: [
            part("heal", "all-allies", percent=ALL, maxHpPercent=hp), part("mana", "all-allies", maxManaPercent=mana), part("cure", "all-allies"), status.on("all-enemies")],
        "Call an ocean without shores: every ally regains {power} HP plus {maxHp} of maximum HP and {maxMana} of maximum Mana and is cleansed of every debuff, "
        "and every enemy is Soaked for {turns} turns."),

    "Splash": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Splash one enemy for {power} Water damage, with a {chance} chance to Soak it for {turns} turns. This spell costs {actionPoints} AP."),

    "Healing Mist": Whole(
        "Heals every ally for [X].",
        lambda: [part("heal", "all-allies", percent=ALL)],
        "Spread a healing mist over the party: every ally regains {power} HP.",
        reference=", per ally; {all}% for all allies, less again for the low tier",
        left_out={"all": "the rule for all spells on all allies (SP18), and in the power already"}),

    "Bubble Shield": Whole(
        "A **barrier** of [X] for {turns} turns; while it holds, they can't be set Burning.",
        lambda turns: [barrier("ally", turns, while_=[lasting("bearer", effect("status-immune", statuses=["burning"]))])],
        "Wrap yourself or an ally in a bubble of water: a barrier that absorbs {power} damage within {turns} turns, and no Burning while it holds."),

    "Riptide": Whole(
        "{status}, and has {status_2}.",
        lambda status, status_2: [hit(), status.on("target"), status_2.on("target")],
        "Drag one enemy into a riptide for {power} Water damage, Soaking it for {turns} turns, with a {chance} chance to drag it Off-Balance."),

    "Purifying Spring": Whole(
        "Removes one debuff from every ally and heals each for [X].",
        lambda: [part("cure", "all-allies", amount=said(1, "Removes one debuff from every ally")), part("heal", "all-allies", percent=ALL)],
        "Raise a purifying spring among the party: every ally is cleansed of one debuff and regains {power} HP."),

    "Tidal Lash": Whole(
        "Also strikes every other **Soaked** enemy for {splash}% of [X].",
        lambda splash: [hit(), hit("other-enemies", percent=splash, when={"status": "soaked"})],
        "Lash one enemy with the tide for {power} Water damage; the water carries on to every other Soaked enemy for {2.percent} of that.",
        reference=", on the target; {splash}% of [X] on every Soaked enemy"),

    "Mana Tide": Whole(
        "Every ally but you regains {mana}% of their maximum Mana.",
        lambda mana: [part("mana", "other-allies", maxManaPercent=mana)],
        "Raise a tide of Mana around your companions: every ally but you regains {maxMana} of their maximum Mana."),

    "Swirling Eddy": Whole(
        "{status}, and none of them can flee for {turns} turns.",
        lambda status, turns: [hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("flee-disabled"), turns)],
        "Catch all enemies in a swirling eddy for {power} Water damage: every one of them is Soaked and can't flee for {3.turns} turns."),

    "Water Prison": Whole(
        "The target is held in water: it can't act on its next turn, but takes {less}% less damage until then; it is **Soaked** for {turns} turns.",
        lambda less, turns: [
            hit(),
            # Of every attack, a weapon's or a spell's; the battle doesn't lower by it what a status takes at a turn's start. It ends with the turn it can't act in.
            part("hold", "target", as_="held", turns=said(1, "its next turn"), while_=[lasting("bearer", effect("incoming-attack-damage-percent", amount=-less))]),
            part("status", "target", status="soaked", turns=turns)],
        "Seal one enemy in a prison of water for {power} Water damage: it can't act on its next turn but takes <half|2.1.amount> damage while held, and it is Soaked for {3.turns} turns.",
        # The record is the same with each answer (a rule for A9).
        open=("asked by step A5 (GM7-77, with Taunting Stone): is it half of what a status takes at a turn's start too (recommended: yes, of all damage, as the text says; today only of attacks)",)),

    "Wellspring": Whole(
        "For {turns} turns, every heal your side gives also restores Mana to the healer equal to {mana}% of the healing.",
        # The HP that came back by a spell, a skill or an item count; what was too much, drains and HP regained each turn don't (GM7-67; A9's rule).
        lambda turns, mana: [lasting("all-allies", effect("healing-mana-percent", amount=mana), turns)],
        "Open a wellspring under the party: for {turns} turns, every heal also returns a tenth of its healing to the healer as Mana.",
        # Ranks of Effect strength raise it, and "a tenth" couldn't follow them.
        changed={"a tenth of its healing": "{amount} of its healing"}),

    "Tsunami": Whole(
        # Steam is what Water does to a Burning enemy anyway; nothing of it is this spell's own.
        "A heavy {spell.actionPoints} AP wave; every enemy struck is {status}, and Burning ones are Steamed (the reaction). Each enemy also has {status_2}.",
        lambda status, status_2: [hit("all-enemies"), status.on("all-enemies"), status_2.on("all-enemies")],
        "Bring a tsunami down on all enemies for {power} Water damage, Soaking every one of them. Each also has a {chance} chance to be knocked Off-Balance. This spell costs {actionPoints} AP."),

    "Ocean's Embrace": Whole(
        "Heals [X] plus {hp}% of maximum HP; any healing beyond full HP becomes a **barrier** for {turns} turns.",
        lambda hp, turns: [
            part("heal", "ally", percent=ALL, maxHpPercent=hp), part("barrier", "ally", surplusPercent=said(100, "any healing beyond full HP becomes a **barrier**"), turns=turns)],
        "Hold yourself or an ally in the ocean's embrace: {power} HP plus {maxHp} of maximum HP restored, and whatever goes past full becomes a barrier for {turns} turns."),

    "Drowning Depths": Whole(
        "Every enemy that is **Soaked** is dragged down: it loses {ap} AP at its next turn.",
        lambda ap: [hit("all-enemies"), part("action-points", "all-enemies", amount=-ap, when={"status": "soaked"})],
        "Pull all enemies into the drowning depths for {power} Water damage; every Soaked one loses {amount} AP on its next turn."),

    "Eternal Spring": Whole(
        "For {turns} turns, every ally regains {hp}% of their maximum HP and {mana}% of their maximum Mana at the start of each of their turns, and can't be set Burning.",
        lambda turns, hp, mana: [
            lasting("all-allies", effect("turn-start-restore-percent", hp=hp, mana=mana), turns), lasting("all-allies", effect("status-immune", statuses=["burning"]), turns)],
        "Let an eternal spring flow through the party for {turns} turns: every ally regains {hp} of maximum HP and {mana} of maximum Mana at the start of each of their turns, and no fire takes hold."),
}
