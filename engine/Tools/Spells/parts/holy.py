"""The parts and the texts of the 46 Holy spells (GM7 step A6), in their drafts' order: Batch-08-Holy.md, then New-08-Holy.md.

Any Holy spell on an ally ends their Hexed and Withered before it heals (Purify, Element-Statuses.md). A part of a spell's own says so only where its rule has it beside that.
A Blessed that heals a share of [X] or of maximum HP has the number itself; one that heals a share of the damage has `sharePercent`, and no healing of the same one before it, or it would be a share of that.
What a spell does more to Devils, Demons and Undead no rank raises, but for what it adds to a weapon's blows and what a Burning takes each turn.
"""
from words import ALL, Whole, barrier, effect, hit, lasting, of_level, part, said, stun, summon, trigger

WEAPONS = ["melee", "ranged"]
EVIL = {"races": ["devil", "demon", "undead"]}


def more_to_evil(more):
    """More to Devils, Demons and Undead."""
    return [{"percent": more, "when": EVIL}]


def blessed(to, turns=None, **amount):
    return part("status", to, status="blessed", turns=turns, **amount)


def less_from_evil(less, turns):
    """Less damage from Devils, Demons and Undead for every ally, whatever it comes by."""
    return lasting("all-allies", effect("incoming-race-damage-percent", amount=-less, raceIds=EVIL["races"]), turns)


def less_spell_damage(less, turns):
    return lasting("all-allies", effect("incoming-spell-damage-percent", amount=-less), turns)


def armor(more, turns):
    return lasting("all-allies", effect("defense-percent", target="armor", amount=more), turns)


def accuracy(less, turns):
    return lasting("target", effect("weapon-hit-percent", amount=-less), turns)


NO_RANK = "what a hit does more to some races is done at once with it, and Effect strength raises none of that"

SPELLS = {
    "Holy Bolt": Whole(
        "{status}, regaining {share}% of the hit at the start of each of your turns.",
        lambda status, share: [hit(), status.on("self", sharePercent=share)],
        "A bolt of holy Mana that deals {power} Holy damage, with a {chance} chance to Bless you: you regain {share} of that at the start of each of your next {turns} turns."),

    "Lesser Heal": Whole(
        "Heals [X]; {status}, for {share}% of [X] each turn.",
        lambda status, share: [part("heal", "ally", percent=ALL), status.on("ally", percent=share)],
        "Heal yourself or an ally by {power} HP, with a {chance} chance to Bless them: they regain {2.percent} of that at the start of each of their next {turns} turns."),

    "Lesser Restoration": Whole(
        "A {spell.actionPoints} AP spell now; removes Hexed or Withered first, otherwise the newest debuff.",
        # Any Holy spell ends an ally's Hexed and Withered, and here that is the one debuff (as Tide Ward's Burning, GM7-66).
        lambda: [part("cure", "ally", amount=said(1, "removing one debuff"), newest=True, first=["hexed", "withered"])],
        "Restore yourself or an ally, removing one debuff: Hexed or Withered first, otherwise the newest. This spell costs {actionPoints} AP."),

    "Blessing of Dawn": Whole(
        "Every ally is **Blessed** for {turns} turns, regaining {hp}% of their maximum HP at the start of each of their turns.",
        lambda turns, hp: [blessed("all-allies", turns, maxHpPercent=hp)],
        "Bless every ally with the dawn: for {turns} turns, each regains {maxHp} of maximum HP at the start of each of their turns."),

    "Hallowed Strike": Whole(
        "Deals {more}% more to Devils, Demons and Undead.",
        lambda more: [hit(more=more_to_evil(more))],
        "Strike one enemy with hallowed light for {power} Holy damage, {more} more against Devils, Demons and Undead. This spell costs {actionPoints} AP."),

    "Bless Weapon": Whole(
        "For {turns} turns, the weapon attacks of yourself or an ally each deal [X] more Holy damage, {more}% more against Devils, Demons and Undead.",
        lambda turns, more: [part("charge", "ally", percent=ALL, turns=turns, more=more_to_evil(more))],
        "Bless the weapon of yourself or an ally for {turns} turns: each attack deals {power} more Holy damage, half again against Devils, Demons and Undead.",
        reference=", per weapon attack",
        changed={"half again against": "{more} more against"}),

    "Minor Ward": Whole(
        "Every ally takes {less}% less damage from Devils, Demons and Undead for {turns} turns.",
        lambda less, turns: [less_from_evil(less, turns)],
        "Ward the party: for {turns} turns, you and your allies take {amount} less damage from Devils, Demons and Undead."),

    "Contempt": Whole(
        "The target deals {less}% less damage to you for {turns} turns.",
        lambda less, turns: [hit(), lasting("target", effect("damage-dealt-percent", amount=-less, againstCaster=True), turns)],
        "Veil a creature in holy light for {power} Holy damage; for {turns} turns it deals {amount} less damage to you."),

    "Holy Target": Whole(
        "Marks the target: the next {hits} weapon attacks against it deal {more}% more.",
        # The mark waits for them as long as the battle lasts.
        lambda hits, more: [hit(), lasting("target", effect("incoming-attack-damage-percent", amount=more, attackKinds=WEAPONS, hits=hits))],
        "Mark one enemy with holy light for {power} Holy damage; the next <two|hits> weapon attacks against it deal {amount} more."),

    "Radiant Seal": Whole(
        "Every ally takes {less}% less spell damage and can't be Hexed for {turns} turns.",
        lambda less, turns: [less_spell_damage(less, turns), lasting("all-allies", effect("status-immune", statuses=["hexed"]), turns)],
        "Seal the party in radiance for {turns} turns: {amount} less spell damage, and no Hex can take hold."),

    "Ward of Light": Whole(
        "A **barrier** of [X] for {turns} turns; while it holds they are **Blessed**, regaining {hp}% of their maximum HP at the start of each of their turns.",
        lambda turns, hp: [barrier("ally", turns, while_=[blessed("bearer", maxHpPercent=hp)])],
        "Ring yourself or an ally with a ward of light: a barrier that absorbs {power} damage within {turns} turns, healing them a little each turn while it holds.",
        reference=", as a barrier"),

    "Reprimand": Whole(
        "The target's next attack or spell against your side deals {less}% less.",
        # It waits for that one as long as the battle lasts; the next that would do damage, hit or miss (GM7-97).
        lambda less: [hit(), lasting("target", effect("damage-dealt-percent", amount=-less, hits=said(1, "next attack or spell")))],
        "Reprimand one enemy with holy light for {power} Holy damage; its next attack or spell against the party deals {amount} less."),

    "Radiant Judgment": Whole(
        "Deals {more}% more to Devils, Demons and Undead.",
        lambda more: [hit(more=more_to_evil(more))],
        "Call down judgment on one enemy for {power} Holy damage, {more} more against Devils, Demons and Undead."),

    "Greater Heal": Whole(
        # Purify is what Holy does to an ally's Hexed and Withered anyway; nothing of it is this spell's own.
        "As approved in the sample (SP31, SP32): heals [X] plus {hp}% of maximum HP and {status}, for {share}% of [X] each turn; ends Hexed and Withered on them (Purify).",
        lambda hp, status, share: [part("heal", "ally", percent=ALL, maxHpPercent=hp), status.on("ally", percent=share)],
        "Restore {power} HP plus {maxHp} of maximum HP to yourself or an ally and Bless them: they regain {2.percent} of {power} at the start of each of their next {turns} turns. Ends Hexed and Withered.",
        reference=", as approved in the sample"),

    "Consecrated Ward": Whole(
        "For {turns} turns, every ally's Armor +{more}% and {less}% less damage from Devils, Demons and Undead.",
        lambda turns, more, less: [armor(more, turns), less_from_evil(less, turns)],
        "Bless all allies for {turns} turns, increasing their Armor by {amount} and reducing damage from Devils, Demons and Undead by {2.amount}."),

    "Luminous Verdict": Whole(
        "Deals {more}% more to Devils, Demons and Undead.",
        lambda more: [hit("all-enemies", more=more_to_evil(more))],
        "Strike all enemies with a luminous verdict for {power} Holy damage, {more} more against Devils, Demons and Undead.",
        reference=", less the bonus"),

    "Sacred Flame": Whole(
        "Holy fire clings to it: the target is {status}, {times} as hot on Devils, Demons and Undead.",
        # Ranks of Effect strength raise both alike, so it stays twice as much.
        lambda status, times: [hit(), status.on("target", more=more_to_evil(times.plus(-1) * 100))],
        "Set one enemy alight with sacred flame for {power} Holy damage; it Burns for {share} of that at the start of each of its next {turns} turns, <twice|=times> as much against Devils, Demons and Undead.",
        reference=", its Burning is the rest"),

    "Mending Vow": Whole(
        "A vow on an ally: the next time they take damage within {turns} turns, they are healed for [X] at once.",
        lambda turns: [trigger("ally", "hurt", [part("heal", "bearer", percent=ALL)], turns=turns, uses=said(1, "the next time they take damage"))],
        "Lay a mending vow on an ally: the next time they are hurt within {turns} turns, they are healed for {power} at once.",
        reference=", as the heal when it triggers"),

    "Solar Verdict": Whole(
        "Your most wounded ally is healed for {share}% of the damage dealt; {more}% more to Devils, Demons and Undead.",
        lambda share, more: [hit(more=more_to_evil(more)), part("heal", "most-wounded-ally", damagePercent=share)],
        "Strike one enemy with concentrated sunlight for {power} Holy damage, {more} more against Devils, Demons and Undead; your most wounded ally is healed for {damage} of the damage dealt."),

    "Divine Restoration": Whole(
        "Heals [X] plus {hp}% of maximum HP, removes Hexed and Withered and one more debuff, and **Blesses** them for {turns} turns for {share}% of [X] each turn.",
        lambda hp, turns, share: [
            part("heal", "ally", percent=ALL, maxHpPercent=hp), part("end-statuses", "ally", statuses=["hexed", "withered"]),
            part("cure", "ally", amount=said(1, "one more debuff")), blessed("ally", turns, percent=share)],
        "Restore {power} HP plus {maxHp} of maximum HP to yourself or an ally, cleanse them of Hex, Withering and one more debuff, and Bless them for {turns} turns."),

    "Hallowed Ground": Whole(
        "For {turns} turns the field is hallowed: every ally is **Blessed**, regaining {hp}% of maximum HP at the start of each of their turns, "
        "and Devils, Demons and Undead take [X] Holy damage at the start of each of theirs.",
        lambda turns, hp: [part("field", turns=turns, while_=[
            blessed("all-allies", maxHpPercent=hp), trigger("all-enemies", "turn-start", [hit("bearer", when=EVIL)])])],
        "Consecrate the battlefield for {turns} turns: every ally regains {maxHp} of maximum HP at the start of each of their turns, and Devils, Demons and Undead take {power} Holy damage at the start of each of theirs.",
        reference=", per turn, on each of the Devils, Demons and Undead",
        open=("A6-Q3: the caster's own Undead (an Undead Thrall it called) take no damage; only enemies do",)),

    "Summon - Radiant Sentinel": Whole(
        "Summons a Radiant Sentinel (Level {level}, {hp} HP today), which fights and heals; {grows}. Its heals also **Bless** their target for {turns} turns, for {share}% of the heal each turn. One at a time.",
        lambda level, grows, turns, share: [summon(of_level("radiant-sentinel", level), grows, while_=[trigger("summon", "heals", [blessed("other", turns, sharePercent=share)])])],
        "Summon a friendly Radiant Sentinel, which fights and heals; its maximum HP rises by <twice|maxHpOfPower> {power}, its attacks and heals by a <quarter|hitsOfPower> of {power}, "
        "and its heals Bless their target. Only one may be active at a time.",
        reference=", as a summon",
        left_out={"hp": "the creature's own (GM9)"}),

    "Devoted Aura": Whole(
        "For {turns} turns, every ally's Armor +{more}% and they are **Blessed**, regaining {hp}% of their maximum HP at the start of each of their turns.",
        lambda turns, more, hp: [armor(more, turns), blessed("all-allies", turns, maxHpPercent=hp)],
        "Raise an aura of devotion around the party for {turns} turns: every ally's Armor rises by {amount} and they regain {maxHp} of maximum HP each turn."),

    "Radiant Burst": Whole(
        "Deals [X] to every enemy and heals every ally for {share}% of [X].",
        lambda share: [hit("all-enemies"), part("heal", "all-allies", percent=share)],
        "Burst with radiance: every enemy takes {power} Holy damage, and every ally regains {2.percent} of that as HP.",
        reference=", to each enemy; {healed}% of the reference healed on each ally", follows={"healed": lambda tier_share, share: tier_share * share / 100}),

    "Dawn's Edict": Whole(
        "Deals {more}% more to Devils, Demons and Undead.",
        lambda more: [hit("all-enemies", more=more_to_evil(more))],
        "Flood all enemies with radiance for {power} Holy damage, {more} more against Devils, Demons and Undead.",
        reference=", less the bonus"),

    "Mercy of the Sun": Whole(
        "Heals [X] plus {hp}% of maximum HP, removes one debuff, and no debuff can take hold on them for {turns} turns.",
        lambda hp, turns: [
            part("heal", "ally", percent=ALL, maxHpPercent=hp), part("cure", "ally", amount=said(1, "removes one debuff")), lasting("ally", effect("debuff-immune"), turns)],
        "Pour the sun's mercy on yourself or an ally: {power} HP plus {maxHp} of maximum HP restored, one debuff removed, and no new debuff can take hold for {turns} turns."),

    "Radiant Spear": Whole(
        "Blinds the target: Accuracy −{less}% for {turns} turns.",
        lambda less, turns: [hit(), accuracy(less, turns)],
        "Pierce one enemy with holy light for {power} Holy damage, blinding it: its Accuracy drops by {amount} for {turns} turns."),

    "Dragonbreath - Dawnfire": Whole(
        "Its self-heal stays ({hp} HP plus {share}% of your maximum HP); {status}, for {blessing}% of the damage dealt each turn. It has no weakening effect for Dragon's Breath to lengthen.",
        # The Blessed stands before the healing: behind it, it would be a share of that.
        lambda hp, share, status, blessing: [hit("all-enemies"), status.on("self", sharePercent=blessing), part("heal", "self", maxHpPercent=share, amount=hp)],
        "Bathe all enemies in dawnfire for {power} Holy damage, then restore {amount} HP plus {maxHp} of your maximum HP, with a {chance} chance to Bless yourself for {turns} turns.",
        reference=", less the self-heal"),

    "Dawn's Shelter": Whole(
        "For {turns} turns, every ally takes {less}% less spell damage and has {more}% more Armor.",
        lambda turns, less, more: [less_spell_damage(less, turns), armor(more, turns)],
        "Shelter the party in the dawn for {turns} turns: {amount} less spell damage and {2.amount} more Armor."),

    "Resurrection": Whole(
        "Raises a fallen ally with [X] plus {hp}% of their maximum HP. A {spell.actionPoints} AP spell.",
        lambda hp: [part("revive", "fallen-ally", percent=ALL, maxHpPercent=hp)],
        "Call a fallen ally back to life with {power} HP plus {maxHp} of their maximum HP. This spell costs {actionPoints} AP.",
        reference=", as the HP they rise with"),

    "Aegis of Faith": Whole(
        "For {turns} turns, the next hit that would deal more than {over}% of their maximum HP deals nothing.",
        # Nothing of such a hit takes hold, no status and no stun either (GM7-103), and its text has to say so.
        lambda turns, over: [part("hit-guard", "ally", turns=turns, overMaxHpPercent=over)],
        "Raise an aegis of faith over yourself or an ally: within {turns} turns, the next blow that would take more than a <fifth|overMaxHp> of their HP is turned aside entirely. This spell costs {actionPoints} AP.",
        changed={"their HP is turned aside entirely": "their maximum HP is turned aside entirely, and nothing of it takes hold"}),

    "Judgment of Noon": Whole(
        "At noon nothing hides: every enemy's Evasion −{less}% for {turns} turns; {more}% more to Devils, Demons and Undead.",
        lambda less, turns, more: [hit("all-enemies", more=more_to_evil(more)), lasting("all-enemies", effect("defense-percent", target="evasion", amount=-less), turns)],
        "Scour all enemies with noon's light for {power} Holy damage, {more} more against Devils, Demons and Undead; for {turns} turns their Evasion drops by {amount}.",
        reference=", less its effects"),

    "Seraphic Lance": Whole(
        "Every ally is **Blessed** for {turns} turns, regaining {share}% of the damage dealt at the start of each of their turns.",
        lambda turns, share: [hit(), blessed("all-allies", turns, sharePercent=share)],
        "Pierce one enemy with a seraphic lance for {power} Holy damage; every ally is Blessed, regaining {share} of the damage dealt at the start of each of their next {turns} turns."),

    "Sanctuary Hymn": Whole(
        "Every ally is **Blessed** for {turns} turns, regaining [X] at the start of each of their turns.",
        lambda turns: [blessed("all-allies", turns, percent=ALL)],
        "Sing a sanctuary hymn: every ally regains {power} HP at the start of each of their next {turns} turns.",
        reference=", per ally, each turn"),

    "Dawnbringer": Whole(
        "A heavy {spell.actionPoints} AP strike; {more}% more to Devils, Demons and Undead, and the target is blinded (Accuracy −{less}% for {turns} turns). {status}: the dawn's fire.",
        lambda more, less, turns, status: [hit(more=more_to_evil(more)), status.on("target"), accuracy(less, turns)],
        "Bring the dawn down on one enemy for {power} Holy damage, <half|more> again against Devils, Demons and Undead, blinding it for {3.turns} turns. "
        "It has a {chance} chance to set the target Burning. This spell costs {actionPoints} AP.",
        fixed={"half": NO_RANK}),

    "Consecrated Wave": Whole(
        "Your side is healed for {share}% of all the damage dealt, shared out among the allies; {more}% more to Devils, Demons and Undead.",
        lambda share, more: [hit("all-enemies", more=more_to_evil(more)), part("heal", "all-allies", damagePercent=share, shared=True)],
        "Scour all enemies with a consecrated wave for {power} Holy damage, {more} more against Devils, Demons and Undead; a <quarter|damage> of all the damage dealt heals your party, shared among them.",
        reference=", less the healing"),

    "Verdict of Light": Whole(
        "Ignores barriers and ends the target's newest buff; {more}% more to Devils, Demons and Undead.",
        lambda more: [hit(more=more_to_evil(more), ignores=["barriers"]), part("dispel", "target", amount=said(1, "the target's newest buff"))],
        "Condemn one enemy with the verdict of light for {power} Holy damage, {more} more against Devils, Demons and Undead; no barrier stops it, and it ends the target's newest buff."),

    "Dawn Shelter": Whole(
        "For {turns} turns, the first blow that would defeat them leaves them at {last} HP instead and heals them for [X]. Its name stays one letter from Tier {other}'s Dawn's Shelter.",
        # Any damage that would is such a blow, a Burning's too (GM7-109).
        lambda turns: [part("death-guard", "ally", turns=turns, percent=ALL)],
        "Shelter yourself or an ally in the dawn for {turns} turns: the first blow that would defeat them leaves them at <last> HP and heals them for {power}.",
        reference=", as the heal when it saves them",
        left_out={"last": "what every such guard leaves", "other": "the other spell's Tier"}),

    "Hallowed Refuge": Whole(
        "For {turns} turns, every ally takes {less}% less damage and is **Blessed**, regaining {hp}% of their maximum HP at the start of each of their turns.",
        # Less of any damage, a Burning's and a poison's too (GM7-77).
        lambda turns, less, hp: [lasting("all-allies", effect("incoming-attack-damage-percent", amount=-less), turns), blessed("all-allies", turns, maxHpPercent=hp)],
        "Open a hallowed refuge for the party for {turns} turns: every ally takes {amount} less damage and regains {maxHp} of maximum HP each turn."),

    "Summon - Golden Dragon": Whole(
        "Summons a Golden Dragon (Level {level}, {hp} HP today); {grows}. While it stands, every heal its side gives is {more}% stronger. One at a time.",
        lambda level, grows, more: [summon(of_level("golden-dragon", level), grows, while_=[lasting("all-allies", effect("healing-given-percent", amount=more))])],
        "Summon a friendly Golden Dragon whose maximum HP rises by <twice|maxHpOfPower> {power} and whose attacks deal a <quarter|hitsOfPower> of {power} more; "
        "while it stands, your side's heals are {amount} stronger. Only one may be active at a time.",
        reference=", as a summon",
        left_out={"hp": "the creature's own (GM9)"}),

    "Celestial Judgment": Whole(
        "Deals {more}% more to Devils, Demons and Undead, and has a {stunning}% chance to stun one of them for {stunned} turn.",
        lambda more, stunning, stunned: [hit(more=more_to_evil(more)), stun("target", stunning, stunned, when=EVIL)],
        "Strike one enemy with celestial judgment for {power} Holy damage; against Devils, Demons and Undead it deals {more} more and has a {chance} chance to stun."),

    "Piercing Radiance": Whole(
        "A {spell.actionPoints} AP spell; {more}% more to Devils, Demons and Undead, and the target is blinded (Accuracy −{less}% for {turns} turns).",
        lambda more, less, turns: [hit(more=more_to_evil(more)), accuracy(less, turns)],
        "Pierce one enemy with radiance for {power} Holy damage, <half|more> again against Devils, Demons and Undead, blinding it for {turns} turns. This spell costs {actionPoints} AP.",
        fixed={"half": NO_RANK}),

    "Seraphic Shelter": Whole(
        "Heals every ally for [X] plus {hp}% of maximum HP, **Blesses** them for {turns} turns for {share}% of [X] each turn, and raises their Armor by {more}% for {armored} turns.",
        lambda hp, turns, share, more, armored: [part("heal", "all-allies", percent=ALL, maxHpPercent=hp), blessed("all-allies", turns, percent=share), armor(more, armored)],
        "Raise a seraphic shelter over the party: every ally regains {power} HP plus {maxHp} of maximum HP, is Blessed for {turns} turns and has {amount} more Armor for {3.turns} turns.",
        reference=", less its effects"),

    "Solar Condemnation": Whole(
        "The target can't be healed for {turns} turns; {more}% more to Devils, Demons and Undead.",
        lambda turns, more: [hit(more=more_to_evil(more)), lasting("target", effect("healing-disabled"), turns)],
        "Condemn one enemy under the sun for {power} Holy damage, {more} more against Devils, Demons and Undead; for {turns} turns nothing can heal it."),

    "Last Grace": Whole(
        "For {turns} turns, no ally can fall below {last} HP.",
        lambda turns: [lasting("all-allies", effect("undying"), turns)],
        "Grant the party a last grace: for {turns} turns, no ally can fall below <last> HP.",
        left_out={"last": "what every such guard leaves"}),

    "Genesis Dawn": Whole(
        "{times} against Devils, Demons and Undead and {hp}% of maximum HP to every ally, and every fallen ally rises with {risen}% of maximum HP.",
        # Who rises isn't healed as well: they rise with what the rule says.
        lambda times, hp, risen: [
            hit("all-enemies", more=more_to_evil(times.plus(-1) * 100)), part("heal", "all-allies", maxHpPercent=hp), part("revive", "all-fallen-allies", maxHpPercent=risen)],
        "Bring the first dawn on all enemies for {power} Holy damage, <doubled|=times> against Devils, Demons and Undead; every ally regains {maxHp} of maximum HP, and every fallen ally rises with {3.maxHp}.",
        reference=", less its effects"),
}
