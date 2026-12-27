"""The parts and the texts of the 46 Wind spells (GM7 step A5), in their drafts' order: Batch-05-Wind.md, then New-05-Wind.md.

"Their next turn comes 40% sooner": the turn meter goes on by 40% of a whole turn (Tempest's draft calls it "its turn gauge").
A number that no rank raises stays the word the approved text has (GM7-49).
"""
from words import ALL, Whole, answered, effect, hit, lasting, of_level, part, said, stun, summon, trigger

SPELLS = {
    "Wind Bolt": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "A bolt of wind that deals {power} Wind damage, with a {chance} chance to put the target Off-Balance for {turns} turns."),

    "Minor Boost": Whole(
        "Speed +{amount}% for {turns} turns on yourself.",
        lambda amount, turns: [lasting("self", effect("stat-percent", target="speed", amount=amount), turns)],
        "Lighten your step with the wind, increasing your Speed by {amount} for {turns} turns."),

    "Quick Gust": Whole(
        "Stays a {spell.actionPoints} AP spell (now {spell.mana} Mana, from {old}); {status}.",
        lambda status: [hit(), status.on("target")],
        "A fast gust of wind that deals {power} Wind damage, with a {chance} chance to put the target Off-Balance for {turns} turns. This spell costs {actionPoints} AP.",
        left_out={"old": "the old game's Mana"}),

    "Tailwind": Whole(
        "Every ally's Speed +{amount}% for {turns} turns.",
        lambda amount, turns: [lasting("all-allies", effect("stat-percent", target="speed", amount=amount), turns)],
        "Send a tailwind behind the party, increasing every ally's Speed by {amount} for {turns} turns."),

    "Backwind": Whole(
        "Their next turn comes sooner: their turn gauge fills {sooner}% at once.",
        lambda sooner: [part("turn-meter", "ally", percent=sooner)],
        "Push yourself or an ally forward on the wind: their next turn comes {percent} sooner."),

    "Allgust": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "A striking gust that deals {power} Wind damage to all enemies, each with a {chance} chance to be put Off-Balance for {turns} turns."),

    "Deflect Missiles": Whole(
        "Enemy ranged attacks against your side have {less}% less hit chance for {turns} turns.",
        # It lies on those behind the wall, as Smoke Screen on those behind the smoke.
        lambda less, turns: [lasting("all-allies", effect("incoming-weapon-hit-percent", amount=-less, weaponType="ranged"), turns)],
        "Raise a wall of wind around the party: for {turns} turns, enemy ranged attacks have {amount} less chance to hit.",
        # It takes 30% off what the attacker has of it, not 30 points off the chance; the texts call that Accuracy (GM6-64).
        changed={"less chance to hit": "less Accuracy"}),

    "Crosswind": Whole(
        "Each enemy struck has {status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Buffet all enemies with crosswinds for {power} Wind damage; each has a {chance} chance to be put Off-Balance for {turns} turns."),

    "Razor Squall": Whole(
        "{gusts} gusts each strike every enemy for [X], each with {status} and {status_2}.",
        lambda gusts, status, status_2: [hit("all-enemies", strikes=gusts), status.on("all-enemies"), status_2.on("all-enemies")],
        "Fill the battlefield with <two|strikes> cutting gusts, each dealing {power} Wind damage to all enemies with a {chance} chance to put each Off-Balance "
        "and a {3.chance} chance to make it Bleed.",
        reference=", per gust; {gusts} gusts, {all}% in all",
        left_out={"all": "a round number: twice 33% is 66%, and the power is the 33% (SpellDraftTests)"}),

    "Gale Step": Whole(
        "Evasion +{evasion}% for {turns} turns and your next turn comes {sooner}% sooner.",
        lambda evasion, turns, sooner: [lasting("self", effect("defense-percent", target="evasion", amount=evasion), turns), part("turn-meter", "self", percent=sooner)],
        "Ride a circling current: your Evasion rises by {amount} for {turns} turns and your next turn comes {percent} sooner."),

    "Sky Cutter": Whole(
        "Your Speed +{amount}% for {turns} turns.",
        lambda amount, turns: [hit(), lasting("self", effect("stat-percent", target="speed", amount=amount), turns)],
        "Hurl a focused crescent of wind for {power} Wind damage and increase your Speed by {amount} for {turns} turns."),

    "Wind Shear": Whole(
        "{status}.",
        lambda status: [hit(), status.on("target")],
        "Slice one enemy with shearing wind for {power} Wind damage and put it Off-Balance for {turns} turns."),

    "Tempest": Whole(
        "Every enemy's next turn comes {later}% later (its turn gauge drops by {later}%; new).",
        lambda later: [hit("all-enemies"), part("turn-meter", "all-enemies", percent=-later)],
        "Engulf all enemies in a violent tempest for {power} Wind damage, pushing back each one's next turn by {2.percent}."),

    "Skyward Rush": Whole(
        "Your next turn comes {sooner}% sooner.",
        lambda sooner: [hit(), part("turn-meter", "self", percent=sooner)],
        "Ride a violent updraft into one enemy for {power} Wind damage; your next turn comes {2.percent} sooner."),

    "Cyclone Guard": Whole(
        "Every ally's Evasion +{amount}% for {turns} turns.",
        lambda amount, turns: [lasting("all-allies", effect("defense-percent", target="evasion", amount=amount), turns)],
        "Surround every ally with a defensive cyclone, increasing their Evasion by {amount} for {turns} turns."),

    "Eye of the Gale": Whole(
        "For {turns} turns every ally's Speed +{amount}% and no effect can lower their Speed (Soaked, Chilled and others; new).",
        lambda turns, amount: [
            lasting("all-allies", effect("stat-percent", target="speed", amount=amount), turns), lasting("all-allies", effect("speed-loss-immune"), turns)],
        "Gather the party in the eye of the gale for {turns} turns: their Speed rises by {amount} and nothing can slow them."),

    "Sky Scythe": Whole(
        "Each enemy struck has {status}. Each enemy also has {status_2}: the scythe cuts.",
        lambda status, status_2: [hit("all-enemies"), status.on("all-enemies"), status_2.on("all-enemies")],
        "Sweep all enemies with cutting wind for {power} Wind damage; each has a {chance} chance to be put Off-Balance for {turns} turns. Each also has a {3.chance} chance to Bleed."),

    "Pressure Vortex": Whole(
        "Its next turn comes {later}% later and it can't flee for {turns} turns.",
        lambda later, turns: [hit(), part("turn-meter", "target", percent=-later), lasting("target", effect("flee-disabled"), turns)],
        "Crush one enemy in a vortex for {power} Wind damage; its next turn comes {2.percent} later and it can't flee for {turns} turns."),

    "Gale Lance": Whole(
        "Deals {more}% more for every point of Speed you have over the target, up to +{most}%.",
        lambda more, most: [hit(more=[{"percent": more, "per": "speed-ahead", "most": most}])],
        "Hurl a focused gust for {power} Wind damage, {more} more for every point of Speed you have over your target (up to {most})."),

    "Dragonbreath - Razor Gale": Whole(
        "Its weakening effect stays (a {chance}% chance to stun each for {turns} turn); each enemy struck has {status}.",
        lambda chance, turns, status: [hit("all-enemies"), status.on("all-enemies"), stun("all-enemies", chance, turns, weakening=True)],
        "Sweep all enemies with a cutting gale for {power} Wind damage; each has a {3.chance} chance to be stunned for {3.turns} turn and a {2.chance} chance to be put Off-Balance for {2.turns} turns."),

    "Summon - Wind Elemental": Whole(
        "Summons a Wind Elemental (Level {level}, {hp} HP today); {grows}. Its hits have {status}; while it stands, its side's Speed is {more}% higher. One at a time.",
        lambda level, grows, status, more: [summon(of_level("wind-elemental", level), grows, while_=[
            trigger("summon", "hits", [status.on("other")]), lasting("all-allies", effect("stat-percent", target="speed", amount=more))])],
        "Summon a friendly Wind Elemental whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more, "
        "each with a {chance} chance to put its target Off-Balance; while it stands, your side's Speed is {amount} higher. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)"}),

    "Hurricane Choir": Whole(
        "{status}.",
        lambda status: [hit("all-enemies"), status.on("all-enemies")],
        "Sweep all enemies with a roaring gale for {power} Wind damage and put every one of them Off-Balance for {turns} turns."),

    "Zephyr Execution": Whole(
        "If it defeats its target, you regain {ap} AP at once.",
        # Up to what a turn starts with, as Second Chance (Magic.md, "Told, not asked"; A24's rule).
        lambda ap: [hit(), part("action-points", "self", when={"defeated": True}, amount=ap)],
        "Strike one enemy with compressed wind for {power} Wind damage; if it falls, you regain {amount} AP."),

    "Aerial Riposte": Whole(
        "For {turns} turns: Evasion +{evasion}%, and every enemy attack that misses you is answered with [X] Wind damage to the attacker.",
        # Every one, not one a turn (Magic.md, "Told, not asked").
        lambda turns, evasion: [lasting("self", effect("defense-percent", target="evasion", amount=evasion), turns), trigger("self", "missed", [hit("other")], turns=turns)],
        "Take to the air for {turns} turns: your Evasion rises by {amount}, and every attack that misses you is answered with {power} Wind damage.",
        reference=", per riposte",
        open=("asked by step A5 (GM7-80): does it answer an enemy's spell that misses its caster too (recommended: yes, \"every attack\"), or only a weapon's attack?",)),

    "Control Weather": Whole(
        "",
        # The caster picks one of them. Its rule line and its text have five weathers and no map; of them only the Action Points and the Mana still stand.
        lambda turns: [part("weather", turns=turns)],
        "Choose any weather. In battle it lasts {turns} turns or until replaced; on the map it holds for <hours> hours, <km> km around the place where you cast it.",
        later="the weathers are now the world's shared set: their definitions are retuned to the weather rules (rain powering up water and weakening fire, heat powering up fire and weakening ice, "
        "and so on), and Control Weather offers every event of `15_Weather/weather-list.md`, overriding the natural weather for its {turns} turns; and it is castable outside battle on the map, "
        "setting the weather around the hero for a few game hours before the natural fronts take over again (WX10). Its in-game description is rewritten for the {weathers} events and the map cast, "
        "and the \"Reworked\" line above stands only for its AP and Mana. Its weathers' effects, the {old} above included, are designed properly when the weather is built (WX12).",
        left_out={"weathers": "all there are (world.weather), and a mod may add one", "old": "those of the rule line that no longer holds"},
        answers={"hours": answered(4, "GM7-13"), "km": answered(30, "GM7-13")}),

    "Skyfall Chorus": Whole(
        "Every ally's next turn comes {sooner}% sooner.",
        lambda sooner: [hit("all-enemies"), part("turn-meter", "all-allies", percent=sooner)],
        "Lash all enemies with a chorus of falling winds for {power} Wind damage; every ally's next turn comes {2.percent} sooner."),

    "Tempest Needle": Whole(
        "Becomes a {spell.actionPoints} AP spell; Speed −{amount}% for {turns} turns.",
        lambda amount, turns: [hit(), lasting("target", effect("stat-percent", target="speed", amount=-amount), turns)],
        "Drive a compressed gale through one enemy for {power} Wind damage and lower its Speed by {amount} for {turns} turns. This spell costs {actionPoints} AP."),

    "Dragonbreath - Sky Rupture": Whole(
        "Its weakening effect stays (Evasion −{amount}% for {turns} turns); each enemy struck has {status}.",
        lambda amount, turns, status: [
            hit("all-enemies"), status.on("all-enemies"), lasting("all-enemies", effect("defense-percent", target="evasion", amount=-amount), turns, weakening=True)],
        "Tear through all enemies for {power} Wind damage, reducing their Evasion by {amount} for {3.turns} turns, with a {chance} chance to put each Off-Balance."),

    "Tempest Lancer": Whole(
        "Speed −{amount}% for {turns} turns.",
        lambda amount, turns: [hit(), lasting("target", effect("stat-percent", target="speed", amount=-amount), turns)],
        "Strike one enemy with a tempest lance for {power} Wind damage and lower its Speed by {amount} for {turns} turns."),

    "Tempest Veil": Whole(
        "For {turns} turns, enemy spells and ranged attacks against your side have a {miss}% chance to miss (the spell-miss effect exists on races and items).",
        # Beside Accuracy and Evasion: one that would hit misses all the same.
        lambda turns, miss: [
            hit("all-enemies"), lasting("all-allies", effect("incoming-spell-miss-chance", amount=miss), turns),
            lasting("all-allies", effect("incoming-attack-miss-chance", amount=miss, attackKinds=["ranged"]), turns)],
        "Rake all enemies for {power} Wind damage and draw a veil of storms over the party: for {turns} turns, enemy spells and ranged attacks have a {amount} chance to miss them."),

    "Skyglass Spear": Whole(
        "{status}; its {chance}% chance to stun for {turns} turn stays.",
        lambda status, chance, turns: [hit(), status.on("target"), stun("target", chance, turns)],
        "Pierce one enemy with a skyglass spear for {power} Wind damage, putting it Off-Balance for {2.turns} turns, with a {chance} chance to stun it."),

    "Crown of the Open Sky": Whole(
        "Evasion −{evasion}% and Speed −{speed}% for {turns} turns on every enemy, and every ally's next turn comes {sooner}% sooner.",
        lambda evasion, speed, turns, sooner: [
            hit("all-enemies"), lasting("all-enemies", effect("defense-percent", target="evasion", amount=-evasion), turns),
            lasting("all-enemies", effect("stat-percent", target="speed", amount=-speed), turns), part("turn-meter", "all-allies", percent=sooner)],
        "Open the sky over all enemies for {power} Wind damage, lowering their Evasion by {2.amount} and their Speed by {3.amount} for {2.turns} turns; "
        "every ally's next turn comes {4.percent} sooner."),

    "Zephyr Touch": Whole(
        "Heals [X] and raises their Speed by {amount}% for {turns} turns.",
        lambda amount, turns: [part("heal", "ally", percent=ALL), lasting("ally", effect("stat-percent", target="speed", amount=amount), turns)],
        "Touch yourself or an ally with a gentle zephyr: {power} HP restored and Speed +{amount} for {turns} turns."),

    "Whistling Wind": Whole(
        "Each enemy has {status}.",
        lambda status: [status.on("all-enemies")],
        "Send a whistling wind through the enemy line; each enemy has a {chance} chance to be put Off-Balance for {turns} turns."),

    "Fresh Breeze": Whole(
        "Ends Soaked, Chilled and every Speed loss on every ally, and raises their Speed by {amount}% for {turns} turns.",
        lambda amount, turns: [
            part("end-statuses", "all-allies", statuses=["soaked", "chilled"]), part("cure", "all-allies", lowers="speed"),
            lasting("all-allies", effect("stat-percent", target="speed", amount=amount), turns)],
        "Let a fresh breeze through the party: every Soak, Chill and slow on them blows away, and their Speed rises by {amount} for {turns} turns."),

    "Air Blade": Whole(
        "Deals {more}% more to a target that is **Off-Balance**.",
        lambda more: [hit(more=[{"percent": more, "when": {"status": "off-balance"}}])],
        "Cut one enemy with a blade of air for {power} Wind damage, {more} more if it is Off-Balance."),

    "Twister": Whole(
        "{strikes} strikes at the target, each for [X] with {status}.",
        lambda strikes, status: [hit(strikes=strikes), status.on("target")],
        "Catch one enemy in a twister that strikes it <three|strikes> times for {power} Wind damage, each with a {chance} chance to put it Off-Balance.",
        reference=", per strike; {strikes}, {all}% in all", follows={"all": lambda tier_share, strikes: tier_share * strikes}),

    "Suffocate": Whole(
        "The air is drawn from its lungs: at the start of each of its next {turns} turns it takes {share}% of [X] again.",
        lambda turns, share: [hit(), trigger("target", "turn-start", [hit("bearer", percent=share)], turns=turns)],
        "Draw the air from one enemy's lungs for {power} Wind damage; at the start of each of its next {turns} turns it chokes for {2.1.percent} of that again.",
        reference=", now; {later}% of the reference again at each of its next {turns} turns", follows={"later": lambda tier_share, share: tier_share * share / 100}),

    "Gale Rush": Whole(
        "Every ally's next turn comes {sooner}% sooner.",
        lambda sooner: [part("turn-meter", "all-allies", percent=sooner)],
        "Send a rushing gale behind the party: every ally's next turn comes {percent} sooner."),

    "Tornado": Whole(
        "{strikes} strikes at random enemies, each for [X] with {status}.",
        lambda strikes, status: [hit("random-enemy", strikes=strikes), status.on("random-enemy")],
        "Loose a tornado through the enemy line: <four|strikes> strikes at random enemies, each dealing {power} Wind damage with a {chance} chance to put its target Off-Balance.",
        reference=", per strike; {strikes}, {all}% in all", follows={"all": lambda tier_share, strikes: tier_share * strikes}),

    "Whirlwind": Whole(
        "Every enemy struck is {status}, and its next turn comes {later}% later.",
        lambda status, later: [hit("all-enemies"), status.on("all-enemies"), part("turn-meter", "all-enemies", percent=-later)],
        "Sweep all enemies into a whirlwind for {power} Wind damage: every one of them is put Off-Balance and its next turn comes {3.percent} later."),

    "Windwalk": Whole(
        "Evasion +{evasion}% for {turns} turns, and your next turn comes {sooner}% sooner.",
        lambda evasion, turns, sooner: [lasting("self", effect("defense-percent", target="evasion", amount=evasion), turns), part("turn-meter", "self", percent=sooner)],
        "Walk on the wind: your Evasion rises by {amount} for {turns} turns and your next turn comes {percent} sooner. This spell costs {actionPoints} AP."),

    "Calm Within": Whole(
        "For {turns} turns, enemy attacks against them have {less}% less Accuracy, and they can't be put Off-Balance or slowed.",
        lambda turns, less: [
            lasting("ally", effect("incoming-weapon-hit-percent", amount=-less), turns), lasting("ally", effect("status-immune", statuses=["off-balance"]), turns),
            lasting("ally", effect("speed-loss-immune"), turns)],
        "Give yourself or an ally the calm within the storm for {turns} turns: enemy attacks against them lose {amount} Accuracy, and nothing can unbalance or slow them."),

    "Summon - Storm Roc": Whole(
        "Summons a Storm Roc (a new creature for the port: Level {level}, built like the game's Level {level} beasts, about {hp} HP); {grows}. It flies (Evasion +{evasion}%); "
        "each of its hits pushes the target's next turn {later}% later and has {status}. One at a time.",
        lambda level, grows, evasion, later, status: [summon(of_level("storm-roc", level), grows, while_=[
            lasting("summon", effect("defense-percent", target="evasion", amount=evasion)),
            trigger("summon", "hits", [status.on("other"), part("turn-meter", "other", percent=-later)])])],
        "Summon a friendly Storm Roc whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more; "
        "it flies, and each of its blows pushes its target's next turn back and has a {chance} chance to put it Off-Balance. Only one may be active at a time.",
        left_out={"hp": "the creature's own (GM9)"}),

    "Gale Spear": Whole(
        "A {spell.actionPoints} AP spell; it {status} and pushes its next turn {later}% later.",
        lambda status, later: [hit(), status.on("target"), part("turn-meter", "target", percent=-later)],
        "Hurl a spear of gale at one enemy for {power} Wind damage, putting it Off-Balance and pushing its next turn {3.percent} later. This spell costs {actionPoints} AP."),

    "Storm Front": Whole(
        "Takes your whole turn ({spell.actionPoints} AP); every enemy struck is {status} and its next turn comes {later}% later.",
        lambda status, later: [hit("all-enemies"), status.on("all-enemies"), part("turn-meter", "all-enemies", percent=-later)],
        "Pour your whole turn into a storm front over all enemies for {power} Wind damage: every one is put Off-Balance and its next turn comes {3.percent} later. This spell costs {actionPoints} AP."),
}
