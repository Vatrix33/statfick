/* The old continent's routes (GM4 step A1; Docs/Game/World.md, "How it works", "A1";
   old-game/scripts/world-engine.js: continentRoadGraph, continentTravelMinutes, continentRoute with landPath,
   continentRouteDistance, continentRouteMinutes). A route is [points, km, minutes, digest] or null for no way
   (shared/world-cases.cjs); a travel bonus is the map's: all, river, carriage.
     { part: "graph" }      the road graph: its nodes and edges counted, and for each region in order how many nodes it
                            added, the digest of their points and of their edges (to, length, in the order the search
                            meets them)
     { part: "straight", bonus, entered, lines }   the minutes along straight lines [x0, y0, x1, y1]; "Infinity" over
                            ground that can't be crossed (with `entered`: also in a region not named there)
     { part: "places", from, to }   between two of the 30 places, every way round:
                              foot, footEnds             on foot with every region entered, and with only the two ends'
                              carriageAsOldGame          the old planner with the carriage, every region entered: often not
                                                         the fastest, as its bound counts on 7 km/h at most
                              carriageRepaired, …Ends    the same planner with the bound the carriage needs, (7 + the flat
                                                         bonus) × 2 (W30, W34)
     { part: "wild", from, to, bonus, entered }   between points of the open country, `entered` the regions entered (null:
                            all): `route` on foot; with the carriage `asOldGame` and `repaired`
     { part: "edge", what, … }   as "wild", for the planner's edges, each named
     { part: "whole", … }   some of them again with every point (the carriage's: the repaired way)
   The port plans faster ways than this planner finds (GM4-53): a route here is the most minutes the port's may take over
   the same land, not the way it has to take.
   Every search starts from an empty table of edge times (`route` in shared/world-cases.cjs says why). */
const { SOURCES, load, digest, pointsDigest, generator, places, route, repairedRoute, summary, xy, at } = require("../shared/world-cases.cjs");

const FOOT = { all: 0, river: 0, carriage: 0 }, CARRIAGE = { all: 0, river: 0, carriage: 1 };
const options = entered => entered ? { entered } : {};

function openCountry(W, C, g) {
  const s = C.field(), any = () => ({ x: g.between(s.x0, s.x0 + s.cols * s.step), y: g.between(s.y0, s.y0 + s.rows * s.step) });
  const drivable = p => { const { regionId, position } = W.fromContinent(p); return W.carriageGround(position, regionId).ok; };
  const point = (drive = false) => { for (;;) { const p = any(); if (W.passableAt(p) && (!drive || drivable(p))) return p; } };
  const near = (p, reach, drive = false) => { for (;;) { const q = { x: Number((p.x + g.between(-reach, reach)).toFixed(2)), y: Number((p.y + g.between(-reach, reach)).toFixed(2)) }; if (W.passableAt(q) && (!drive || drivable(q))) return q; } };
  return { point, near };
}
const BONUSES = [FOOT, FOOT, FOOT, { all: 1, river: 0, carriage: 0 }, { all: 4, river: 0, carriage: 0 }, { all: 0, river: 2, carriage: 0 }, { all: 1, river: 4, carriage: 0 }];
const DRIVES = [CARRIAGE, CARRIAGE, { all: 1, river: 0, carriage: 1 }, { all: 2, river: 0, carriage: 1 }, { all: 4, river: 4, carriage: 1 }];

function wild(W, C) {
  const g = generator(4201), country = openCountry(W, C, g), ids = Object.keys(W.regions), list = [];
  const entered = () => g.pick([null, null, [], ids.filter(() => g.chance(0.5)), ids.filter(() => g.chance(0.75))]);
  const add = (from, to, bonus) => list.push({ part: "wild", from: xy(from), to: xy(to), bonus, entered: entered() });
  // Anywhere to anywhere, and a few thousand units apart, where a click usually goes.
  for (let i = 0; i < 70; i++) add(country.point(), country.point(), g.pick(BONUSES));
  for (let i = 0; i < 70; i++) { const from = country.point(); add(from, country.near(from, 1800), g.pick(BONUSES)); }
  // Water between the two ends (the search across country).
  for (let i = 0; i < 60;) {
    const from = country.point(), to = country.near(from, 1500);
    if (Number.isFinite(W.continentTravelMinutes(from, to, 0))) continue;
    add(from, to, g.pick(BONUSES)); i++;
  }
  // The carriage: from ground it can stand on, to such ground and sometimes to rough ground.
  for (let i = 0; i < 50; i++) add(country.point(true), country.point(g.chance(0.8)), g.pick(DRIVES));
  for (let i = 0; i < 50; i++) { const from = country.point(true); add(from, country.near(from, 1800, g.chance(0.8)), g.pick(DRIVES)); }
  return list;
}

function edgeCases(W, C) {
  const place = id => places(W).find(entry => entry.id === id).at, local = (region, x, y) => W.toContinent(region, { x, y });
  const node = W.continentRoadGraph().nodes[10];
  const edge = (what, from, to, bonus = FOOT, entered = null) => ({ part: "edge", what, from: xy(from), to: xy(to), bonus, entered });
  const alderkeep = place("alderkeep"), lakespire = place("lakespire"), institute = place("institute-of-magic");
  return [
    edge("already there", alderkeep, alderkeep), edge("less than 0.0000001 away", alderkeep, { x: alderkeep.x + 5e-8, y: alderkeep.y }),
    edge("one unit away", alderkeep, { x: alderkeep.x + 1, y: alderkeep.y }),
    edge("from a point of the road graph", node, place("millhaven")), edge("to a point of the road graph", place("millhaven"), node),
    edge("to the sea", alderkeep, { x: 588, y: -7000 }), edge("from the sea", { x: 588, y: -7000 }, alderkeep), edge("from the sea near the coast", { x: 2362, y: 760 }, alderkeep),
    edge("to the lake", lakespire, local("mirrormere-basin", 740, 200)), edge("to the island over its bridge", lakespire, institute), edge("round the lake", local("mirrormere-basin", 740, 60), local("mirrormere-basin", 740, 780)),
    edge("to Cinder Isle: no way", alderkeep, place("emberhaven")), edge("on Cinder Isle", place("emberhaven"), place("hearth-home")),
    edge("across Cinder Isle off the road", local("cinder-isle", 200, 300), local("cinder-isle", 1300, 700)),
    edge("with the carriage on Cinder Isle: no way", place("emberhaven"), place("hearth-home"), CARRIAGE),
    edge("only the start's region entered", alderkeep, lakespire, FOOT, ["alder-vale"]), edge("the steppe and Stormwake entered", alderkeep, lakespire, FOOT, ["alder-vale", "uncharted-steppe", "stormwake-hills", "mirrormere-basin"]),
    edge("the steppe alone changes nothing", alderkeep, lakespire, FOOT, ["alder-vale", "uncharted-steppe", "mirrormere-basin"]),
    edge("an unknown region among the entered", alderkeep, lakespire, FOOT, ["alder-vale", "no-such-region"]),
    edge("across the Battlefield's broken roads", place("nocturne-keep"), place("ravenwatch")), edge("the carriage at the Battlefield's gaps: no way", place("amberpost"), place("ravenwatch"), CARRIAGE),
    edge("the carriage to a mountain road: no way", place("crownspire"), place("cairnrest"), CARRIAGE), edge("the carriage from a mountain road: no way", place("cairnrest"), place("crownspire"), CARRIAGE),
    edge("the carriage on a road", alderkeep, place("greenwatch"), CARRIAGE), edge("the carriage from rough ground", local("alder-vale", 365, 213), place("millhaven"), CARRIAGE),
    edge("the carriage to rough ground", place("millhaven"), local("alder-vale", 365, 213), CARRIAGE), edge("the carriage across a river's ford", local("alder-vale", 700, 500), local("alder-vale", 950, 500), CARRIAGE),
    edge("the farthest walk", place("seabridge"), place("ravenwatch")), edge("the fastest walker's", place("seabridge"), place("ravenwatch"), { all: 4, river: 4, carriage: 0 }),
    edge("the carriage's worst old answer", place("stormhold"), place("brackenrise"), CARRIAGE), edge("the same with a flat bonus", place("stormhold"), place("brackenrise"), { all: 2, river: 0, carriage: 1 }),
    edge("from a town to its road", place("briarfield"), local("alder-vale", 360, 640)), edge("over a region's border off the roads", local("alder-vale", 300, 980), local("stormwake-hills", 300, 30)),
    edge("from an islet: no way", { x: 5040, y: 70 }, alderkeep), edge("on an islet", { x: 5040, y: 70 }, { x: 5080, y: 40 }),
  ];
}

function straightLines(W, C) {
  const g = generator(4202), country = openCountry(W, C, g), lines = (count, reach) => Array.from({ length: count }, () => { const a = country.point(), b = country.near(a, reach); return [a.x, a.y, b.x, b.y]; });
  const sets = [];
  for (const [bonus, entered] of [[FOOT, null], [{ all: 1, river: 4, carriage: 0 }, null], [CARRIAGE, null], [{ all: 2, river: 0, carriage: 1 }, null], [FOOT, ["alder-vale", "stormwake-hills", "verdant-reach", "mirrormere-basin", "uncharted-steppe"]]])
    sets.push({ part: "straight", bonus, entered, lines: [...lines(10, 1500), ...lines(14, 200), ...lines(4, 3)] });
  sets.push({ part: "straight", bonus: FOOT, entered: null, lines: [[588, 686, 588, 686], [588, 686, 593, 686], [588, 686, 592.99, 686], [588, 686, 598, 686], [588, 686, 598.000000001, 686], [588, 686, 588, -7000]] });
  return sets;
}

// The ways given whole: some of each kind (the longest hundreds of points are left to their digests).
function wholes(list, W) {
  const kept = [];
  for (const test of [entry => entry.part === "edge", entry => entry.part === "wild" && !entry.bonus.carriage, entry => entry.part === "wild" && entry.bonus.carriage]) {
    let count = 0;
    for (const entry of list.filter(test)) {
      const way = planned(W, entry);
      if (way.length < 3 || way.length > 60) continue;
      kept.push({ ...entry, part: "whole" });
      if (++count === 12) break;
    }
  }
  return kept;
}
const planned = (W, { from, to, bonus, entered }) => (bonus.carriage ? repairedRoute : route)(W, at(from), at(to), bonus, options(entered));

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const { W, C } = load(old), all = places(W), list = [...edgeCases(W, C), ...wild(W, C)];
    return [{ part: "graph" }, ...straightLines(W, C), ...list, ...wholes(list, W), ...all.flatMap(from => all.filter(to => to !== from).map(to => ({ part: "places", from: from.id, to: to.id })))];
  },
  run(input, old) {
    const { W } = load(old);
    if (input.part === "graph") {
      const { nodes, regionOf, edges } = W.continentRoadGraph();
      return {
        nodes: nodes.length, edges: edges.reduce((sum, list) => sum + list.length, 0) / 2,
        regions: Object.keys(W.regions).map(id => {
          const own = nodes.map((_, index) => index).filter(index => regionOf[index] === id);
          return [id, own.length, pointsDigest(own.map(index => nodes[index])), digest(own.flatMap(index => edges[index].flatMap(edge => [edge.to, edge.length])))];
        }),
      };
    }
    if (input.part === "straight") {
      const allowed = input.entered ? id => input.entered.includes(id) : null;
      return input.lines.map(([x0, y0, x1, y1]) => W.continentTravelMinutes({ x: x0, y: y0 }, { x: x1, y: y1 }, input.bonus, allowed));
    }
    if (input.part === "places") {
      const all = places(W), from = all.find(place => place.id === input.from), to = all.find(place => place.id === input.to), ends = { entered: [from.regionId, to.regionId] };
      const way = (plan, bonus, how) => summary(W, from.at, plan(W, from.at, to.at, bonus, how), bonus);
      return {
        foot: way(route, FOOT, {}), footEnds: way(route, FOOT, ends),
        carriageAsOldGame: way(route, CARRIAGE, {}), carriageRepaired: way(repairedRoute, CARRIAGE, {}), carriageRepairedEnds: way(repairedRoute, CARRIAGE, ends),
      };
    }
    const from = at(input.from), to = at(input.to);
    if (input.part === "whole") return planned(W, input).map(xy);
    if (!input.bonus.carriage) return { route: summary(W, from, route(W, from, to, input.bonus, options(input.entered)), input.bonus) };
    return {
      asOldGame: summary(W, from, route(W, from, to, input.bonus, options(input.entered)), input.bonus),
      repaired: summary(W, from, repairedRoute(W, from, to, input.bonus, options(input.entered)), input.bonus),
    };
  },
};
