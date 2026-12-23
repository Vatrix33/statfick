/* The enemies' ranking of what they could do (old-game/scripts/combat-ai.js, a pure module; GM5 step A1, for A10): random
   lists of candidates with their forecasts and random situations, given to intent (what the fighter is after), rank (the
   order with the new scores, the reasons) and remember (what it keeps of the last sixteen actions); and ties. */
const { mulberry32 } = require("../shared/sheet-cases.cjs");
module.exports = {
  where: "node",
  sources: ["scripts/combat-ai.js"],
  cases() {
    const random = mulberry32(5110), int = (low, high) => low + Math.floor(random() * (high - low + 1)), pick = list => list[int(0, list.length - 1)];
    const chance = p => random() < p, real = high => Math.round(random() * high * 100) / 100;
    const targets = ["player", "ally-1", "ally-2"], friends = ["enemy-1", "enemy-2"];
    const KEYS = { skill: ["cleave", "charge"], spell: ["ember", "frost-lance", "mend", "hex"], item: ["potion-of-health", "toxic-vial"] };
    function candidate() {
      const kind = pick(["attack", "attack", "spell", "spell", "spell", "skill", "item", "stance", "meditate"]), healing = ["spell", "item"].includes(kind) && chance(0.3);
      const hostile = ["attack", "spell", "skill", "item"].includes(kind) && !healing, tactics = { ap: kind === "meditate" ? 4 : int(1, 3), mana: kind === "spell" ? int(0, 40) : 0 };
      if (hostile) Object.assign(tactics, { hostileTarget: true, damage: chance(0.8) ? real(200) : 0, killChance: pick([0, 0, 0.4, 0.8, 1]) });
      if (healing) Object.assign(tactics, { healing: real(120), recipientHealth: real(1), recipientMaxHp: int(40, 300), selfHeal: chance(0.5) });
      for (const flag of ["control", "freshControl", "support", "targetActingSoon", "healerTarget", "manaRecovery"]) if (chance(0.15)) tactics[flag] = true;
      if (chance(0.15)) Object.assign(tactics, { setup: true, followupKey: pick(["attack", "ember", "cleave"]) }, chance(0.5) ? { followup: { key: pick(["attack", "ember"]), ap: int(1, 4), mana: int(0, 30) } } : {});
      if (chance(0.1)) tactics.risk = real(40);
      const name = KEYS[kind] && pick(KEYS[kind]);
      return { kind, score: chance(0.05) ? pick([0, -3]) : real(260), ...(hostile ? { target: { id: pick(targets) } } : healing ? { target: { id: pick(friends) } } : {}),
        ...(kind === "spell" ? { spell: { id: name } } : kind === "item" ? { item: { id: name } } : kind === "skill" ? { key: name } : kind === "stance" ? { stance: pick(["Guard", "Evade"]) } : {}), tactics };
    }
    const key = entry => entry.key || entry.spell?.id || entry.item?.id || entry.stance || entry.kind;
    const cases = Array.from({ length: 400 }, () => {
      const candidates = Array.from({ length: int(1, 9) }, candidate), maxHp = int(30, 600), maxMana = int(0, 400), turn = int(1, 9), phase = int(0, 1);
      const history = Array.from({ length: int(0, 18) }, () => { const entry = pick(candidates); return { key: key(entry), kind: entry.kind, turn: turn - int(0, 3), phase: chance(0.9) ? phase : 0, targetId: entry.target?.id || null, damage: real(90) }; });
      return { candidates, context: { hp: int(1, maxHp), maxHp, mana: int(0, maxMana), maxMana, pressure: real(maxHp * 1.5), ap: int(1, 6), turn, phase,
        role: pick(["bruiser", "battlemage", "support", "skirmisher"]), enemyCount: int(1, 4), spellCount: int(0, 3), allyEmergency: chance(0.2), teamFocus: pick([null, ...targets]),
        memory: { focusId: pick([null, ...targets]), planKey: pick([null, null, "attack", "ember", "cleave"]), history } } };
    });
    // Ties: the kind decides, then the action's and the target's names.
    const same = (kind, rest) => ({ kind, score: 50, tactics: { ap: 5, mana: 0, damage: 0, control: false }, ...rest });
    const calm = { hp: 100, maxHp: 100, mana: 100, maxMana: 100, pressure: 0, ap: 5, turn: 1, phase: 0, role: "bruiser", enemyCount: 1, spellCount: 0, allyEmergency: false, teamFocus: null, memory: null };
    cases.push({ context: calm, candidates: [same("attack", { target: { id: "ally-1" } }), same("spell", { spell: { id: "ember" } }), same("attack", { target: { id: "player" } }), same("item", { item: { id: "b" } }), same("item", { item: { id: "a" } }), same("skill", { key: "z" })] });
    return cases;
  },
  run({ candidates, context }, old) {
    const AI = old.require("scripts/combat-ai.js"), ranked = AI.rank(candidates, context);
    // Each as its place in the list, so the results stay short.
    const place = entry => candidates.findIndex(other => other.kind === entry.kind && other.tactics === entry.tactics);
    return { intent: AI.intent(context, candidates), ranked: ranked.map(entry => ({ candidate: place(entry), score: entry.score, reason: entry.reason })),
      remembered: AI.remember(context.memory, ranked[0] || candidates[0], context, 12.5) };
  },
};
