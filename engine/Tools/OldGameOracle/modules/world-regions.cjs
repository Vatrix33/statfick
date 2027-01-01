/* The old world frozen (GM4 step A1; Docs/Game/World.md, "How it works", "A1"): the 20 regions, the 15
   road links and the continent's constants as the old modules export them, points as they are, so the port's rules can be
   held to the old answers when the live world has new roads and regions (and the world's records can be compared with the
   old data). One case a part:
     { part: "continent" }         the constants, the regions' order (WorldRules.regions, which numbers the road graph and
                                   the links) and the order that settles a point between two regions (ContinentRules.IDS)
     { part: "region", id }        origin on the continent; `region`: the old module's object whole; `levels`: the encounter
                                   tables' level bands by zone; `rules`: what the old code keeps by region id, written down
                                   as data (shared/world-zones.cjs), with the zones in their order; `checkedAt`: at how many
                                   points of its land that data was compared with the old code (every one alike, else this
                                   run fails)
     { part: "link", index }       a link as ContinentRules.build makes it: its two regions and exits, the crossing on the
                                   continent, its middle and each region's half in its own units
   The land is world-land's. */
const { SOURCES, load } = require("../shared/world-cases.cjs");
const { regionRules, check } = require("../shared/world-zones.cjs");

module.exports = {
  where: "node",
  sources: [...SOURCES, "scripts/encounter-engine.js"],
  cases(old) {
    const { W, C } = load(old);
    return [{ part: "continent" }, ...Object.keys(W.regions).map(id => ({ part: "region", id })), ...C.built.links.map((link, index) => ({ part: "link", index }))];
  },
  run({ part, id, index }, old) {
    const { W, C } = load(old);
    if (part === "continent") {
      const start = W.normalize(undefined);
      return {
        regions: Object.keys(W.regions), tieOrder: C.IDS, scale: C.SCALE, unitsPerKm: W.UNITS_PER_KM, width: C.LW, height: C.LH, reach: C.REACH, roadGap: C.ROAD_GAP, keep: C.KEEP,
        timeSpeeds: W.timeSpeeds, caravan: W.CARAVAN,
        carriage: { price: W.CARRIAGE.PRICE_SILVER, road: W.CARRIAGE.ROAD, offRoad: W.CARRIAGE.OFF_ROAD, mountainRoads: W.CARRIAGE.MOUNTAIN_ROADS, islands: W.CARRIAGE.ISLANDS, openZones: [...W.CARRIAGE.OPEN_ZONES] },
        castleCities: W.castleCityIds(),
        start: { regionId: start.regionId, position: start.position, minutes: start.minutes, timeSpeed: start.timeSpeed, visitedRegions: start.visitedRegions, caravans: start.caravans },
      };
    }
    if (part === "region") {
      const E = old.require("scripts/encounter-engine.js"), region = W.regions[id];
      return { origin: C.ORIGINS[id], region, levels: E.regionRules(id).profiles, rules: regionRules(region), checkedAt: check(W, C)[id] };
    }
    const { regions, exits, path, middle, halves } = C.built.links[index];
    return { regions, exits, path, middle, halves };
  },
};
