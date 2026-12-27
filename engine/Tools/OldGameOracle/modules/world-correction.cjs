/* A saved world corrected on opening (GM4 step A1; Docs/Game/World.md, "How it works", "A1";
   old-game/scripts/world-engine.js: normalize with point, regionalPoint, nearestPassable and noteVisit). A case is a world as
   a save of the old continent holds it (`saved`; null: a new game), broken in one way or several; the numbers JSON has no
   form for are given as strings, `line` stands for a route of that many points between two. The output: what GM4 keeps of the
   corrected world, the kilometres at the last rest (GM6) and the travel minutes since the last encounter roll (GM10). Left out:
   the guild's part (GM11), and the correction of saves from before the continent (continentVersion 1), which are never
   imported.
   A hero standing in the sea or a lake is put on the first ground found on rings of 10 to 1,200 units round them, by
   Math.cos and Math.sin; where there is none, at their region's start. */
const { SOURCES, load, generator, number } = require("../shared/world-cases.cjs");

const HOME = { regionId: "alder-vale", position: { x: 420, y: 490 } };
const decode = value => Array.isArray(value) ? value.map(decode)
  : value && typeof value === "object" ? value.line ? line(value.line) : Object.fromEntries(Object.entries(value).map(([key, entry]) => [key, decode(entry)]))
  : number(value);
const line = ([x0, y0, x1, y1, count]) => Array.from({ length: count }, (_, i) => ({ x: x0 + (x1 - x0) * i / (count - 1), y: y0 + (y1 - y0) * i / (count - 1) }));

function worlds(W, C) {
  const list = [], add = (what, saved) => list.push({ what, saved: saved && { continentVersion: 1, mapScale: 3, ...HOME, ...saved } });
  const c = (region, x, y) => W.toContinent(region, { x, y });
  list.push({ what: "a new game", saved: null }, { what: "an empty world", saved: {} }, { what: "a list for a world", saved: [] }, { what: "a text for a world", saved: "world" });
  add("as it was saved", { minutes: 12345.75, timeSpeed: 1.5, distanceTraveledKm: 321.5, lastRestKm: 300, encounterTravelMinutes: 40, visitedRegions: ["alder-vale", "verdant-reach"], caravans: ["alderkeep", "greenwatch"], carriage: { owned: true, active: true, parkedAt: null } });
  // The clock, the time speed, the counts.
  for (const minutes of [0, 480, -5, 1e9, 1e9 + 1, 1e300, "NaN", "Infinity", "600", null, true]) add("minutes " + minutes, { minutes });
  for (const timeSpeed of [0.5, 2, 3, 0, -1, "2", null]) add("time speed " + timeSpeed, { timeSpeed });
  for (const km of [-3, "NaN", "12"]) add("kilometres " + km, { distanceTraveledKm: km, lastRestKm: km });
  for (const minutes of [-1, 125.9, 126, 5000]) add("minutes since the last roll " + minutes, { encounterTravelMinutes: minutes });
  // The region and the place in it.
  for (const regionId of ["no-such-region", null, 7, "Alder-Vale"]) add("region " + regionId, { regionId, position: { x: 800, y: 500 } });
  for (const position of [null, {}, { x: "NaN", y: 500 }, { x: 800 }, { x: "800", y: "500" }, [800, 500], { x: 420, y: 490, z: 3 }]) add("a place without its numbers", { regionId: "verdant-reach", position });
  add("past what a region's points can be", { regionId: "alder-vale", position: { x: -5000, y: 500 } });
  add("past it both ways", { regionId: "saffron-expanse", position: { x: 5000, y: -5000 } });
  add("on another region's ground", { regionId: "alder-vale", position: { x: 500, y: 1400 } });
  add("in a castle city not opened yet", { regionId: "verdant-reach", position: { x: 1300, y: 520 }, visitedRegions: ["alder-vale"], caravans: ["alderkeep"] });
  add("in Nocturne Keep", { regionId: "bloodstone-coast", position: { x: 1240, y: 794 }, caravans: [] });
  add("in the steppe", { regionId: "uncharted-steppe", position: { x: 800, y: 500 }, visitedRegions: ["alder-vale"] });
  // In the water: the lake (its island and its bridge are ground), the sea near a coast and far from any.
  for (const [what, x, y] of [["in the lake", 740, 300], ["in the lake's middle, on the island", 740, 420], ["in the lake beside the island", 740, 480], ["in the lake beside the bridge", 1000, 440], ["on the bridge", 1000, 425]]) add(what, { regionId: "mirrormere-basin", position: { x, y } });
  add("in the sea between two regions", W.fromContinent({ x: 2362, y: 760 }));
  add("in the sea far from land", { regionId: "cinder-isle", position: { x: -600, y: -600 } });
  add("in the sea far from land, west", { regionId: "gloamfen-marsh", position: { x: -600, y: -600 } });
  const g = generator(4401), ids = Object.keys(W.regions);
  for (let i = 0; i < 24;) {
    const regionId = g.pick(ids), position = { x: g.between(-550, 2150), y: g.between(-550, 1550) }, at = W.toContinent(regionId, position);
    if (W.passableAt(at) || C.regionAt(at) !== regionId) continue;
    add("in the water", { regionId, position, visitedRegions: [regionId] }); i++;
  }
  // The regions entered and the caravans open.
  for (const visitedRegions of [[], null, "alder-vale", ["no-such-region", 3, null, "verdant-reach", "verdant-reach"], ["verdant-reach", "alder-vale"]]) add("regions entered", { visitedRegions });
  for (const caravans of [[], null, "greenwatch", ["millhaven", "no-such-city", 3, null, "greenwatch", "greenwatch"], ["ravenwatch", "nocturne-keep", "alderkeep"]]) add("caravans open", { caravans });
  // The region whose music plays on in the uncharted ones: the last charted one, or the one a region names to retreat to.
  for (const lastChartedRegionId of ["verdant-reach", "uncharted-delta", "no-such-region", null]) add("the last charted region", { regionId: "uncharted-steppe", position: { x: 800, y: 500 }, lastChartedRegionId });
  for (const [regionId, x, y] of [["uncharted-highlands", 800, 500], ["uncharted-delta", 800, 500], ["verdant-reach", 800, 500]]) add("no last charted region", { regionId, position: { x, y } });
  // The carriage: on only when it is owned and not left at a port.
  for (const carriage of [null, {}, { owned: true, active: false }, { owned: false, active: true, parkedAt: "seabridge" }, { owned: true, active: true, parkedAt: "seabridge" }, { owned: true, active: true, parkedAt: 5 }, { owned: 1, active: "yes" }, { owned: true, active: true, parkedAt: "no-such-port" }, { owned: true, active: true, parkedAt: "" }]) add("the carriage", { carriage });
  // The destination and its way.
  const near = c("alder-vale", 700, 420), way = [c("alder-vale", 500, 470), c("alder-vale", 600, 440)];
  add("a journey", { destination: near, route: [...way, near] });
  add("a way that stops short", { destination: near, route: way });
  add("a way of nothing", { destination: near, route: [] });
  add("no way", { destination: near });
  add("a way without a destination", { route: [...way, near] });
  add("broken points in the way", { destination: near, route: [way[0], null, { x: "NaN", y: 5 }, { x: 5 }, "a", way[1], near] });
  add("a destination without its numbers", { destination: { x: near.x, y: "NaN" }, route: [near] });
  add("a way that ends less than 0.0000001 away", { destination: near, route: [{ x: near.x + 5e-8, y: near.y }] });
  add("a way of 2,049 points: the first 2,048 and the destination", { destination: { x: 980, y: 588 }, route: { line: [588, 686, 980, 588, 2049] } });
  add("a destination in the sea and a way over it are kept", { destination: { x: 588, y: -7000 }, route: [{ x: 588, y: -7000 }] });
  add("a journey from the water", { ...W.fromContinent({ x: 2362, y: 760 }), destination: near, route: [near] });
  return list;
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const { W, C } = load(old);
    return worlds(W, C);
  },
  run(input, old) {
    const { W } = load(old), state = W.normalize(input.saved === null ? undefined : decode(input.saved));
    // A long way is told by its ends.
    const route = state.route.length > 12 ? { points: state.route.length, first: state.route[0], beforeLast: state.route.at(-2), last: state.route.at(-1) } : state.route;
    return {
      minutes: state.minutes, timeSpeed: state.timeSpeed, regionId: state.regionId, position: state.position, destination: state.destination, route, visitedRegions: state.visitedRegions, lastChartedRegionId: state.lastChartedRegionId, caravans: state.caravans,
      carriage: state.carriage, distanceTraveledKm: state.distanceTraveledKm, lastRestKm: state.lastRestKm, encounterTravelMinutes: state.encounterTravelMinutes,
    };
  },
};
