"""The parts and the texts of the 45 Ice spells (GM7 step A6), in their drafts' order: Batch-07-Ice.md, then New-07-Ice.md.

The third stack of Chill makes Frozen by itself, which lasts one turn and then keeps new Chill off for one (Element-Statuses.md); a Frozen one takes no Chill. A part puts Frozen on somebody only
where the rule freezes at once. Whether somebody is Chilled or Frozen is asked as they were before the spell, so what a spell freezes itself it neither shatters nor lengthens.
A number that no rank raises stays the word the approved text has (GM7-49).
"""
from words import ALL, Whole, answered, barrier, effect, hit, lasting, of_level, part, said, status_record, stun, summon, trigger

WEAPONS = ["melee", "ranged"]
CHILLED, FROZEN = {"status": "chilled"}, {"status": "frozen"}


def less_fire(to, less, turns):
    """Less Fire damage of every kind: spells, weapons, statuses."""
    return lasting(to, effect("incoming-element-damage-percent", amount=-less, elements=["fire"]), turns)


def armor(to, amount, turns):
    return lasting(to, effect("defense-percent", target="armor", amount=amount), turns)


def freeze(to, **fields):
    return part("status", to, status="frozen", **fields)


def shatter(to):
    """A Frozen one's ice is gone."""
    return part("end-statuses", to, statuses=["frozen"], when=FROZEN)


SPELLS = {
    "Frost Shard": Whole(
        "{shards} shards each strike the target for [X], each with {status}.",
        lambda shards, status: [hit(strikes=shards), status.on("target")],
        "Cut one enemy with <two|strikes> shards of ice, each dealing {power} Ice damage with a {chance} chance to Chill it for {turns} turns.",
        reference=", per shard; {shards} shards, {all}% in all", follows={"all": lambda tier_share, shards: tier_share * shards}),

    "Ice Bolt": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "A bolt of ice that deals {power} Ice damage, with a {chance} chance to Chill the target for {turns} turns."),

    "Minor Cold": Whole(
        "Each enemy has {status}.",
        lambda status: [status.on("all-enemies")],
        "Send a small wind of frost over all enemies; each has a {chance} chance to be Chilled for {turns} turns."),

    "Ice Shield": Whole(
        "For {turns} turns, the next {hits} weapon attacks that hit you deal {less}% less, and each melee attacker among them has {status}.",
        # Both parts are for the same attacks. A ranged one is one of them too, but Chills nobody.
        lambda turns, hits, less, status: [
            lasting("self", effect("incoming-attack-damage-percent", amount=-less, attackKinds=WEAPONS, hits=hits), turns),
            trigger("self", "struck", [status.on("other", when={"attackKinds": ["melee"]})], attackKinds=WEAPONS, turns=turns, uses=hits)],
        "Raise a shield of ice for {turns} turns: the next <two|hits> weapon attacks that hit you deal {amount} less, and melee attackers have a {chance} chance to be Chilled."),

    "Icy Burst": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "An explosion of ice that deals {power} Ice damage to all enemies, each with a {chance} chance to be Chilled for {turns} turns."),

    "Dragonbreath - Frost Form": Whole(
        "Its weakening effect stays (a {stunning}% chance to stun for {stunned} turn); {status}.",
        lambda stunning, stunned, status: [hit(), status.on("target"), stun("target", stunning, stunned, weakening=True)],
        "Exhale a gust of ice at one enemy for {power} Ice damage, with a {3.chance} chance to stun it and a {2.chance} chance to Chill it."),

    "Sudden Spike": Whole(
        "Stays a {spell.actionPoints} AP spell; {status}.",
        lambda status: [hit(), status.on("target")],
        "A sudden icy spike that deals {power} Ice damage, with a {chance} chance to Chill the target. This spell costs {actionPoints} AP."),

    "Freezing Spray": Whole(
        "Each enemy struck has {status}, and then {status_2}, setting up the next Ice or Lightning spell.",
        # The water comes after the Chill, so it isn't used up by this very spell's Flash Freeze.
        lambda status, status_2: [hit("all-enemies"), status.on("all-enemies"), status_2.on("all-enemies")],
        "Spray all enemies with freezing water for {power} Ice damage; each has a {chance} chance to be Chilled and then a {3.chance} chance to be Soaked for {3.turns} turns.",
        reference=", less its likely Chill"),

    "Dragonbreath - Rimefang": Whole(
        "Its weakening effect stays (a {stunning}% chance to stun for {stunned} turn); {status}.",
        lambda stunning, stunned, status: [hit(), status.on("target"), stun("target", stunning, stunned, weakening=True)],
        "Exhale a cone of killing frost at one enemy for {power} Ice damage, with a {3.chance} chance to stun it and a {2.chance} chance to Chill it."),

    "Glacial Prison": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Encase one enemy in cracking ice for {power} Ice damage, Chilling it <twice|stacks> over for {turns} turns."),

    "Icebound Aegis": Whole(
        "For {turns} turns: Armor +{more}%, {less}% less Fire damage, and melee attackers have {status}.",
        lambda turns, more, less, status: [
            armor("self", more, turns), less_fire("self", less, turns), trigger("self", "struck", [status.on("other")], attackKinds=["melee"], turns=turns)],
        "Create a frozen aegis for {turns} turns: your Armor rises by {amount}, Fire damage against you drops by {2.amount}, and melee attackers have a {chance} chance to be Chilled."),

    "Hail Curtain": Whole(
        "{storms} hailstorms each strike every enemy for [X], each with {status}.",
        lambda storms, status: [hit("all-enemies", strikes=storms), status.on("all-enemies")],
        "Rake all enemies with <three|strikes> hailstorms, each dealing {power} Ice damage with a {chance} chance to Chill each enemy for {turns} turns.",
        reference=", per hailstorm; {storms}, {all}% in all", follows={"all": lambda tier_share, storms: tier_share * storms}),

    "Absolute Zero": Whole(
        "{status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Flash-freeze the enemy ranks for {power} Ice damage, Chilling every one of them for {turns} turns.",
        reference=", less its sure Chill"),

    "Glacial Spear": Whole(
        "Its {stunning}% chance to stun for {stunned} turn stays; {status}.",
        lambda stunning, stunned, status: [hit(), status.on("target"), stun("target", stunning, stunned)],
        "Impale one enemy with ancient ice for {power} Ice damage, with a {3.chance} chance to stun it and a {2.chance} chance to Chill it <twice|stacks> over."),

    "Frozen Sanctuary": Whole(
        "A **barrier** of [X] for {turns} turns, and {less}% less Fire damage for {turns} turns.",
        # Less Fire damage for its turns, whether the barrier breaks before or not.
        lambda turns, less: [barrier("ally", turns), less_fire("ally", less, turns)],
        "Shelter yourself or an ally in enchanted ice: a barrier that absorbs {power} damage and {amount} less Fire damage for {turns} turns.",
        reference=", as a barrier"),

    "Shatterstorm": Whole(
        "Frozen enemies **shatter**: they take {more}% more and their Frozen ends; Chilled ones take {each}% more per stack.",
        lambda more, each: [
            hit("all-enemies", more=[{"percent": more, "when": FROZEN}, {"percent": each, "per": "stacks", "status": "chilled"}]), shatter("all-enemies")],
        "Shatter ice over all enemies for {power} Ice damage; Frozen ones shatter for {more} more, Chilled ones take {more2} more for each stack of Chill.",
        reference=", less the bonus"),

    "Dragonbreath - Winter Dominion": Whole(
        "Its weakening effect stays (Speed −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("stat-percent", target="speed", amount=-amount), turns, weakening=True)],
        "Exhale killing frost across all enemies for {power} Ice damage, reducing their Speed by {amount} for {3.turns} turns, with a {chance} chance to Chill each.",
        reference=", less its effects"),

    "Frost Prison": Whole(
        "A target that is already **Chilled** is Frozen at once; any other is Chilled with {stacks} stacks for {turns} turns.",
        lambda stacks, turns: [
            hit(), freeze("target", when=CHILLED), part("status", "target", status="chilled", stacks=stacks, turns=turns, when={"without": "chilled"})],
        "Lock one enemy in crushing ice for {power} Ice damage: if it is Chilled, it freezes; if not, it is Chilled <twice|stacks> over."),

    "Crystal Bulwark": Whole(
        "Every ally's Armor +{more}% and {less}% less Fire damage for {turns} turns.",
        lambda more, less, turns: [armor("all-allies", more, turns), less_fire("all-allies", less, turns)],
        "Raise a crystal bulwark around the party for {turns} turns: every ally's Armor rises by {amount} and Fire damage against them drops by {2.amount}."),

    "Summon - Ice Elemental": Whole(
        "Summons an Ice Elemental (Level {level}, {hp} HP today); {grows}. Its hits have {status}; while it stands, enemies freeze at {sooner} stacks of Chill instead of {usual}. One at a time.",
        lambda level, grows, status, sooner: [summon(of_level("ice-elemental", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]), lasting("all-enemies", effect("status-full-at", status="chilled", stacks=sooner))])],
        "Summon a friendly Ice Elemental whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to Chill; while it stands, enemies freeze at <two|1.2.stacks> stacks of Chill instead of <three|=usual>. Only one may be active at a time.",
        reference=", as a summon",
        follows={"usual": lambda: status_record("chilled")["mostStacks"]},
        left_out={"hp": "the creature's own (GM9)"},
        # The record is the same with each answer (a rule for A14, Battle.Summons.cs).
        open=("asked by step A6 (A6-Q1): an enemy that has two stacks as the elemental comes: does it freeze at once (recommended, since \"enemies freeze at two stacks\" while it stands), or only with its next Chill (so the battle plays it today)?",)),

    "Glacial Eclipse": Whole(
        "{status}, with a {second}% chance of a second stack.",
        lambda status, second: [hit("all-enemies"), status.on("all-enemies"), part("status", "all-enemies", status="chilled", chance=second, turns=status.turns)],
        "Blanket all enemies in black ice for {power} Ice damage, Chilling each for {turns} turns, with a {chance} chance to Chill it <twice|2.stacks+3.stacks>.",
        reference=", less its Chills"),

    "Absolute Spear": Whole(
        "Its {stunning}% chance to stun for {stunned} turn stays; {status}.",
        lambda stunning, stunned, status: [hit(), status.on("target"), stun("target", stunning, stunned)],
        "Skewer one enemy with absolute frost for {power} Ice damage, with a {3.chance} chance to stun it and a {2.chance} chance to Chill it."),

    "Frozen Mercy": Whole(
        "Heals [X] plus {hp}% of maximum HP, ends their Burning and Fire damage against them −{less}% for {turns} turns.",
        lambda hp, less, turns: [
            part("heal", "ally", percent=ALL, maxHpPercent=hp), part("end-statuses", "ally", statuses=["burning"]), less_fire("ally", less, turns)],
        "Restore {power} HP plus {maxHp} of maximum HP to yourself or an ally, put out any Burning and reduce the Fire damage they take by {amount} for {turns} turns."),

    "Permafrost Torrent": Whole(
        "{status}, and every enemy's Chill lasts {longer} turns longer.",
        # Its own Chill comes with the hit, so it is made longer too.
        lambda status, longer: [
            hit("all-enemies"), status.on("all-enemies", turns=answered(2, "GM7-8, row N6: 2 turns, before every Chill gets 2 more")),
            part("change-status", "all-enemies", status="chilled", moreTurns=longer)],
        "Bury all enemies under a permafrost torrent for {power} Ice damage, Chilling each and making every Chill on them last {moreTurns} turns longer.",
        reference=", less its effects"),

    "Glacial Lance": Whole(
        "A Frozen target **shatters**: it takes {more}% more and its Frozen ends; any other has {status}.",
        lambda more, status: [hit(more=[{"percent": more, "when": FROZEN}]), status.on("target", when={"without": "frozen"}), shatter("target")],
        "Pierce one enemy with a glacial lance for {power} Ice damage; a Frozen one shatters for {more} more, any other has a {chance} chance to be Chilled."),

    "Whiteout Veil": Whole(
        "For {turns} turns: Evasion +{evasion}% and {less}% less weapon damage.",
        lambda turns, evasion, less: [
            lasting("ally", effect("defense-percent", target="evasion", amount=evasion), turns), lasting("ally", effect("incoming-weapon-damage-percent", amount=-less), turns)],
        "Hide yourself or an ally in a whiteout for {turns} turns: Evasion rises by {amount} and weapon damage against them drops by {2.amount}."),

    "Zero Horizon": Whole(
        "{status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Freeze the horizon over all enemies for {power} Ice damage, Chilling each <twice|stacks> over for {turns} turns.",
        reference=", less its sure Chills"),

    "Everfrost Spike": Whole(
        "{status}; a Frozen target stays Frozen {longer} turn longer instead.",
        # One that only this Chill freezes isn't lengthened.
        lambda status, longer: [hit(), status.on("target", when={"without": "frozen"}), part("change-status", "target", status="frozen", moreTurns=longer, when=FROZEN)],
        "Pierce one enemy with an everfrost spike for {power} Ice damage, Chilling it for {turns} turns; a Frozen one stays Frozen a turn longer."),

    "Glacial Silence": Whole(
        "Every enemy that is already **Chilled** is Frozen at once.",
        lambda: [hit("all-enemies"), freeze("all-enemies", when=CHILLED)],
        "Bring a glacial silence over all enemies for {power} Ice damage; every one that is Chilled freezes.",
        reference=", less the freezes"),

    "Winter's Needle": Whole(
        "Deals {more}% more for each **Chill** stack on the target (up to +{most}%), then Chills it ({stacks} stack) for {turns} turns.",
        lambda more, most, stacks, turns: [
            hit(more=[{"percent": more, "per": "stacks", "status": "chilled", "most": most}]), part("status", "target", status="chilled", stacks=stacks.unless(1), turns=turns)],
        "Skewer one enemy with winter's needle for {power} Ice damage, {more} more for each stack of Chill on it; it is then Chilled for {turns} turns."),

    "The Unending Winter": Whole(
        "Every enemy struck is Frozen, even one that has just thawed, and its Speed −{amount}% for {turns} turns stays (its {stunning}% stun chance becomes the sure freeze).",
        # Who has just thawed can't be Chilled, and no more: a Frozen that a spell lays itself comes all the same. So it has to pass by nothing.
        lambda amount, turns: [hit("all-enemies"), freeze("all-enemies"), lasting("all-enemies", effect("stat-percent", target="speed", amount=-amount), turns)],
        "Bring the unending winter on all enemies for {power} Ice damage: every one of them freezes, and their Speed drops by {amount} for {turns} turns.",
        reference=", less its effects",
        left_out={"stunning": "the old game's"}),

    "Frost Nip": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Nip one enemy with frost for {power} Ice damage, with a {chance} chance to Chill it. This spell costs {actionPoints} AP."),

    "Frost Weapon": Whole(
        "For {turns} turns, the weapon attacks of yourself or an ally each deal [X] more Ice damage and have {status}.",
        lambda turns, status: [part("charge", "ally", percent=ALL, turns=turns, then=[status.on("other")])],
        "Rime the weapon of yourself or an ally for {turns} turns: each attack deals {power} more Ice damage, with a {chance} chance to Chill.",
        reference=", per weapon attack"),

    "Icicle Volley": Whole(
        "{icicles} icicles each strike a random enemy for [X], each with {status}. Each icicle also has {status_2}.",
        lambda icicles, status, status_2: [hit("random-enemy", strikes=icicles), status.on("random-enemy"), status_2.on("random-enemy")],
        "Loose <three|strikes> icicles at random enemies, each dealing {power} Ice damage with a {chance} chance to Chill its target. Each icicle also has a {3.chance} chance to make its target Bleed.",
        reference=", per icicle; {icicles}, {all}% in all",
        left_out={"all": "a round number: three times 28% is 84%, and the power is the 28% (SpellDraftTests)"}),

    "Frost Armor": Whole(
        "For {turns} turns: Armor +{more}%, and melee attackers have {status}.",
        lambda turns, more, status: [armor("ally", more, turns), trigger("ally", "struck", [status.on("other")], attackKinds=["melee"], turns=turns)],
        "Coat yourself or an ally in frost armor for {turns} turns: Armor +{amount}, and melee attackers have a {chance} chance to be Chilled."),

    "Ice Block": Whole(
        "You encase yourself in ice: you take no damage until the end of your next turn, but you can't act on it; your debuffs don't count down meanwhile.",
        lambda: [part("hold", "self", as_="ice", turns=said(1, "until the end of your next turn"), while_=[lasting("bearer", effect("damage-immune")), lasting("bearer", effect("debuffs-wait"))])],
        "Encase yourself in a block of ice: you take no damage until the end of your next turn, but you can't act on it. This spell costs {actionPoints} AP."),

    "Numbing Frost": Whole(
        "{status}, and its Accuracy −{amount}% for {turns} turns (numbed fingers).",
        lambda status, amount, turns: [hit(), status.on("target"), lasting("target", effect("weapon-hit-percent", amount=-amount), turns)],
        "Numb one enemy with frost for {power} Ice damage: it is Chilled for {turns} turns and its Accuracy drops by {amount} for {3.turns} turns."),

    "Ice Mirror": Whole(
        "Raises a mirror of ice: the next {uses} single-target attacks or spells aimed at you within {turns} turns each have a {catch}% chance to strike the mirror instead.",
        lambda uses, turns, catch: [part("images", "self", turns=turns, uses=uses, catchPercent=catch)],
        "Raise a mirror of ice beside you: within {turns} turns, the next <two|uses> attacks or spells aimed at you each have an even chance to strike the mirror instead."),

    "Frozen Ground": Whole(
        "For {turns} turns the ground freezes: at the start of each of its turns, every enemy has {status}.",
        lambda turns, status: [part("field", turns=turns, while_=[trigger("all-enemies", "turn-start", [status.on("bearer")])])],
        "Freeze the ground under the enemies for {turns} turns: at the start of each of their turns, each has a {chance} chance to be Chilled."),

    "Cryostasis": Whole(
        "Freezes an ally in stasis: they take no damage until the end of their next turn and can't act on it; when it ends they regain {hp}% of their maximum HP and all their debuffs end.",
        lambda hp: [part("hold", "ally", as_="ice", turns=said(1, "until the end of their next turn"), while_=[
            lasting("bearer", effect("damage-immune")), trigger("bearer", "ends", [part("heal", "bearer", maxHpPercent=hp), part("cure", "bearer")])])],
        "Freeze an ally in stasis: until the end of their next turn they take no damage and can't act; then they thaw with {maxHp} of their maximum HP restored and every debuff gone."),

    "Glacier Crash": Whole(
        "A heavy {spell.actionPoints} AP strike; it {status}.",
        lambda status: [hit(), status.on("target")],
        "Drop a glacier on one enemy for {power} Ice damage, Chilling it <twice|stacks> over. This spell costs {actionPoints} AP."),

    "Winter's Embrace": Whole(
        "Heals every ally for [X]; for {turns} turns they can't be Chilled and take {less}% less Fire damage.",
        # A Chill that is there already stays, as with Calm Within and Grounding.
        lambda turns, less: [
            part("heal", "all-allies", percent=ALL), lasting("all-allies", effect("status-immune", statuses=["chilled"]), turns), less_fire("all-allies", less, turns)],
        "Wrap the party in winter's embrace: every ally regains {power} HP, can't be Chilled, and takes {amount} less Fire damage for {turns} turns.",
        reference=", less its wards"),

    "Frost Nova": Whole(
        "Every enemy struck is always **Chilled** with one more stack for {turns} turns, so any at {full} stacks freezes.",
        lambda turns: [hit("all-enemies"), part("status", "all-enemies", status="chilled", turns=turns)],
        "Burst frost from you across all enemies for {power} Ice damage, Chilling every one of them <once|2.stacks> more.",
        reference=", less its Chills",
        follows={"full": lambda: status_record("chilled")["mostStacks"] - 1}),

    "Rime Spike": Whole(
        "A {spell.actionPoints} AP spell; it {status}, and a Frozen target **shatters** (+{more}%, its Frozen ends).",
        # The Chill comes with the hit, and then it is still Frozen and takes none. One that only this Chill freezes doesn't shatter.
        lambda status, more: [hit(more=[{"percent": more, "when": FROZEN}]), status.on("target"), shatter("target")],
        "Drive a rime spike into one enemy for {power} Ice damage, Chilling it; a Frozen one shatters for {more} more. This spell costs {actionPoints} AP.",
        open=("asked by step A6 (A6-Q2): is a Frozen one that shatters Chilled too? Recommended: no, as with Glacial Lance (built so: nobody Frozen takes a Chill). Or yes, with one stack as the ice is gone, since it \"always\" Chills (a rule more)",)),

    "Frozen Tomb": Whole(
        "The target is entombed: Frozen for {turns} turns instead of {usual}, and when it thaws it takes {again} of [X] again. A boss resists {resists} the time (then it is Chilled {stacks} over instead).",
        lambda turns, again, resists, stacks: [
            hit(),
            # It thaws when its turns are over or when something else ends its Frozen.
            freeze("target", turns=turns, bossResistsPercent=resists * 100, while_=[trigger("bearer", "ends", [hit("bearer", percent=again * 100)])]),
            part("status", "target", status="chilled", stacks=stacks, turns=answered(2, "GM7-8, row N8: 2 turns"), when={"resisted": True})],
        "Seal one enemy in a frozen tomb for {power} Ice damage: it stays Frozen for {turns} turns and takes <half|2.1.1.percent> of that again as it thaws. "
        "A boss resists <half|bossResists> the time and is Chilled <twice|stacks> over instead.",
        reference=", now, and {again} of [X] again when it thaws",
        follows={"usual": lambda: status_record("frozen")["fixedTurns"]}),
}
