/* Whole fights the old battle's own judgement plays on both sides (combat.js's aiCandidates and runAiCandidate over
   combat-ai.js; GM5 step A1, for A10): fighters without spells or classes, some with potions and poisons, wounded or
   fresh, one against one up to three against four, until one side is down or after 60 actions; each step with what was
   chosen, its target and score. The port judges with the real numbers (GM5-12), so its choices may differ where the old
   forecast left something out; these fights are where they should mostly agree, and show it where they don't. */
const fighters = require("../shared/battle/fighters.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/battle/sources.cjs")(),
  cases(old) {
    const kit = fighters(old), { scene, generator } = kit;
    const useful = kit.consumables.filter(item => /potion-of|vial|flask|powder|draught|elixir/.test(item.id)).map(item => item.id);
    return Array.from({ length: 60 }, (_, index) => {
      const name = "ai-fight-" + (index + 1), make = generator(name), { int, pick, chance } = make, level = int(1, 100);
      const side = count => Array.from({ length: count }, () => {
        const fighter = make.fighter({ level, artifact: index % 3 === 0 ? 0.4 : 0 });
        fighter.attributes.vitality = fighter.attributes.vitality * 2 + 20;
        if (chance(0.4)) fighter.items = Array.from({ length: int(1, 3) }, () => pick(useful));
        if (chance(0.3)) fighter.hp = int(1, 60);
        return fighter;
      });
      return scene(name, { party: side(int(1, 3)), enemies: side(int(1, 4)), actions: Array.from({ length: 60 }, () => ({ do: "ai" })) });
    });
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
