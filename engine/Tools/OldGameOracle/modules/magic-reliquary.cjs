/* The one old fault of magic that is a shop's (GM7 step A1; R 27 of Docs/Game/Survey/magic-rules.md): the Storm Reliquary (church-of-talos.js's
   makeStoreStock) puts a spell of tier 10 on its shelf by the one draw for "a spell above your level" (one in ten), a Magic Tower (shop.js's
   generateStock) asks for three in a hundred besides. Each case fills both shelves with every draw the same number, so only the draws' number differs:
   "spells" are the ids on the shelf, the last of them the one that may be above. GM7 and GM13 read it; the shelves with real draws are theirs. */
const json = JSON.stringify;

module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["scripts/church-of-talos.js"]),
  cases: () => [[85, 0.2], [85, 0.0999], [85, 0.03], [85, 0.0299], [79, 0.0299], [80, 0.0999], [89, 0.0999], [90, 0.0999]].map(([level, draw]) => ({ name: "r-27-level-" + level + "-draw-" + draw, level, draw })),
  run: async ({ level, draw }) => {
    const town = require("../shared/town/kit.cjs");
    if (!module.exports.loaded) { town.add("church-of-talos"); module.exports.loaded = true; }
    await town.ready();
    town.hero({ level });
    town.source(() => draw);
    const castle = "Object.values(WorldRules.regions).flatMap(region => WorldRules.settlementsForRegion(region.id)).find(place => place.kind === 'Castle city' && !place.requiresClass)";
    town.run(`globalThis.__castle = ${castle}; shopState.locations = {}`);
    const tiers = ids => ids.map(id => [id, town.run(`getSpell(${json(id)}).tier`)]);
    const reliquary = tiers(town.inside("church-of-talos", "makeStoreStock().spells")), tower = tiers((town.inside("shop", "generateStock(__castle)"), town.json("shopState.locations[__castle.id].spells")));
    town.traced(); town.draws();
    return { reliquary, tower };
  },
};
