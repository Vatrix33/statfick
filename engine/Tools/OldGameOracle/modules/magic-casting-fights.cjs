/* Whole fights with the old spells (GM7 step A1, for A8, A9 and A16): scenes as magic-casting's, fighters of random races, gear and artifacts without
   classes, each with some of the catalogue's spells up to its level's tier, dealt out in the catalogue's order, so that every spell but the creatures' own
   is somebody's.
     magic-free-…    everybody casts spells by number, on whom comes, strikes a blow and ends the turn: what the rules make of it, whoever would choose so
     magic-ai-…      the old game's own judgement on both sides (combat.js's aiCandidates over combat-ai.js): what it chose, on whom, with what score */
const fighters = require("../shared/battle/fighters.cjs"), spells = require("../shared/battle/spells.cjs"), sources = require("../shared/battle/sources.cjs");

module.exports = {
  where: "node",
  sources: sources(sources.creatures(sources.called())),
  cases(old) {
    const kit = fighters(old), magic = spells(old, kit), { scene, generator } = kit;
    const common = magic.catalogue.filter(spell => !magic.casterOf(spell)), tiers = Array.from({ length: 10 }, (_, tier) => common.filter(spell => spell.tier === tier + 1));
    // The next spells nobody has been dealt yet, among the tiers up to this one, the highest first; round again when all are out.
    const dealt = tiers.map(() => 0);
    const deal = (tier, count) => {
      const known = [];
      for (let at = tier; known.length < count; at = at > 1 ? at - 1 : tier) known.push(tiers[at - 1][dealt[at - 1]++ % tiers[at - 1].length].id);
      return [...new Set(known)];
    };
    const fight = (name, tier, sides, actions, count) => {
      const make = generator(name), { int } = make, level = Math.min(100, tier * 10 + int(-2, 4));
      const somebody = () => {
        const fighter = make.fighter({ level, artifact: 0.4 });
        for (const key of ["vitality", "mind", "intelligence", "wisdom"]) fighter.attributes[key] = Math.round(fighter.attributes[key] * (key === "vitality" ? 2.5 : 1.5)) + 20;
        // The Undead can't cast: every second one has the old art.
        return { ...fighter, spells: deal(tier, count), ...(fighter.race === "undead" && make.chance(0.5) ? { state: { unlivingCaster: true } } : {}) };
      };
      return scene(name, { magic: true, party: Array.from({ length: sides[0] }, somebody), enemies: Array.from({ length: sides[1] }, somebody), actions: actions(make) });
    };
    const free = ({ int }) => Array.from({ length: 12 }, () => [{ do: "cast", any: int(0, 30), pick: int(0, 9), friend: int(0, 9) }, { do: "cast", any: int(0, 30), pick: int(0, 9), friend: int(0, 9) }, { do: "attack", pick: int(0, 9) }, { do: "end" }]).flat();
    const ai = () => Array.from({ length: 50 }, () => ({ do: "ai" }));
    return [
      ...Array.from({ length: 30 }, (_, index) => fight("magic-free-" + (index + 1), 1 + index % 10, [1 + index % 3, 2 + index % 2], free, 4)),
      ...Array.from({ length: 20 }, (_, index) => fight("magic-ai-" + (index + 1), 1 + index % 10, [1 + index % 3, 1 + index % 4], ai, 4)),
    ];
  },
  run: input => require("../shared/battle/scene.cjs").play(input),
};
