/* Walking the old continent (GM4 step A1; Docs/Game/World.md, "How it works", "A1";
   old-game/scripts/world-engine.js: step with prepareRoute, stepToward, placeAt and noteVisit). A case is a journey:
     what          what it shows
     from          the region and the point in its own units where the hero stands; `km` walked so far; `entered` the regions
                   entered and `caravans` the caravans open before it; `vampire`: whether the hero has the Vampire class
     to, route     the destination and the way's points on the continent (the old planner's ways, the carriage's repaired,
                   written with two decimals; hand-made ones for the edges); no `to` for no destination
     bonus, steps  the travel bonus and the minutes given one after another; [minutes, bonus] changes the bonus from there on
   The output: `steps`, after each: [minutes used, arrived, blocked, region, x, y, km walked, points of the way left]; then the
   regions entered, the caravans open, the last charted region stood in (its music plays on in the uncharted ones) and
   whether a destination is left. */
const { SOURCES, load, number, generator, places, route, repairedRoute, xy, at } = require("../shared/world-cases.cjs");

const FOOT = { all: 0, river: 0, carriage: 0 }, CARRIAGE = { all: 0, river: 0, carriage: 1 };
const round = p => [Number(p.x.toFixed(2)), Number(p.y.toFixed(2))];

function journeys(W) {
  const g = generator(4301), all = places(W), list = [];
  const stand = (region, x, y) => ({ region, x, y });
  const standAt = id => { const place = all.find(entry => entry.id === id); return stand(place.regionId, place.place.x, place.place.y); };
  const point = from => W.toContinent(from.region, from), local = (region, x, y) => round(W.toContinent(region, { x, y }));
  // The minutes of a journey: a mix of a frame's few, a long frame's and hours, uneven, and last more than is left.
  const minutes = (count, scale) => [...Array.from({ length: count }, () => Number((g.pick([0.3, 0.6, 1, 3.6, 7.2, 14.4]) * scale * g.between(0.2, 1.8)).toFixed(3))), 1e6];
  const add = (what, from, to, way, steps, more = {}) => list.push({ what, from, to, route: way, bonus: FOOT, steps, km: 0, entered: [from.region], caravans: [], vampire: false, ...more });
  // The old planner's way (the carriage's repaired), from a place to a place or a point.
  const journey = (what, from, to, count, scale, bonus = FOOT, more = {}) => {
    const end = Array.isArray(to) ? at(to) : point(to), start = point(from), entered = more.entered || [from.region];
    const way = (bonus.carriage ? repairedRoute : route)(W, start, end, bonus, { entered }).map(round);
    if (!way.length) throw new Error("no way: " + what);
    add(what, from, way.at(-1), way, minutes(count, scale), { bonus, ...more });
  };
  journey("along the Alder Vale's road", standAt("alderkeep"), standAt("millhaven"), 40, 3);
  journey("home again, hours at a time", standAt("millhaven"), standAt("alderkeep"), 12, 30, FOOT, { km: 70.25, caravans: ["alderkeep"] });
  journey("over the border to Greenwatch", standAt("alderkeep"), standAt("greenwatch"), 40, 8, FOOT, { caravans: ["alderkeep"] });
  journey("frame by frame", standAt("alderkeep"), local("alder-vale", 470, 470), 60, 0.4);
  journey("down the coast road", standAt("westport"), standAt("seabridge"), 25, 8);
  journey("through the fen", standAt("reedcross"), standAt("mirewatch"), 25, 8);
  journey("up the mountain", standAt("crownspire"), standAt("cairnrest"), 30, 10);
  journey("over the bridge", standAt("lakespire"), standAt("institute-of-magic"), 20, 8);
  journey("on Cinder Isle", standAt("emberhaven"), standAt("hearth-home"), 20, 8);
  journey("across the Battlefield's gaps", stand("ancient-battlefield", 1532, 565), local("ancient-battlefield", 350, 420), 30, 10);
  journey("to Lakespire by three regions' roads", standAt("alderkeep"), standAt("lakespire"), 40, 25);
  journey("straight over three borders", standAt("alderkeep"), standAt("lakespire"), 40, 25, FOOT, { entered: ["alder-vale", "uncharted-steppe", "stormwake-hills", "mirrormere-basin"] });
  journey("round the lake", stand("mirrormere-basin", 740, 60), local("mirrormere-basin", 500, 800), 30, 10);
  journey("a Traveler's step", standAt("briarfield"), standAt("alderkeep"), 20, 5, { all: 1, river: 0, carriage: 0 });
  journey("a Riverstrider's over the river", stand("alder-vale", 700, 600), local("alder-vale", 1100, 620), 30, 5, { all: 1, river: 4, carriage: 0 }, { entered: ["alder-vale"] });
  journey("the same on foot", stand("alder-vale", 700, 600), local("alder-vale", 1100, 620), 30, 5);
  journey("by carriage to Greenwatch", standAt("alderkeep"), standAt("greenwatch"), 30, 6, CARRIAGE);
  journey("by carriage with a flat bonus", standAt("miragehold"), standAt("dunecross"), 20, 4, { all: 2, river: 0, carriage: 1 });
  journey("into Nocturne Keep's walls", stand("bloodstone-coast", 820, 480), standAt("nocturne-keep"), 25, 10);
  journey("into Nocturne Keep as a Vampire", stand("bloodstone-coast", 820, 480), standAt("nocturne-keep"), 25, 10, FOOT, { vampire: true });
  journey("under the black pines", stand("duskpine-forest", 500, 932), standAt("ravenwatch"), 20, 8);
  journey("down the jungle's road", stand("verdigris-jungle", 790, 68), standAt("canopyhold"), 20, 8);
  // From anywhere to anywhere near, over all the kinds of ground.
  for (let i = 0; i < 40; i++) {
    const [name, bonus] = g.pick([["on foot", FOOT], ["on foot", FOOT], ["with a flat bonus", { all: g.pick([1, 2, 4]), river: 0, carriage: 0 }], ["with a river bonus", { all: 0, river: 2, carriage: 0 }]]);
    for (;;) {
      const region = g.pick(Object.keys(W.regions)), from = stand(region, g.between(0, 1600, 1), g.between(0, 1000, 1)), start = point(from), end = { x: start.x + g.between(-900, 900), y: start.y + g.between(-900, 900) };
      if (!W.passableAt(start) || W.fromContinent(start).regionId !== region || !W.passableAt(end)) continue;
      const way = route(W, start, end, bonus);
      if (!way.length || way.length > 40) continue;
      add(`open country ${name}`, from, round(end), way.map(round), minutes(g.int(12, 24), 12), { bonus, km: g.between(0, 900) });
      break;
    }
  }
  // The edges.
  const home = standAt("alderkeep"), near = local("alder-vale", 520, 500), far = local("alder-vale", 700, 420);
  add("no destination", home, null, [near], [5, 0]);
  add("no way given: straight there", home, near, [], [30, 200, 5]);
  add("a way that ends elsewhere: straight there", home, near, [local("alder-vale", 500, 700)], [30, 200]);
  add("a way that starts where the hero stands", home, near, [[588, 686], [588, 686], near], [30, 200]);
  add("already there", home, [588, 686], [[588, 686]], [5]);
  add("nothing, less than nothing and no number", home, near, [near], [0, -5, "NaN", 1e-9, 2]);
  add("no end of minutes", home, near, [near], ["Infinity", 10]);
  add("an odd number of minutes to a point, exactly", stand("alder-vale", 420, 490), [593, 686], [[593, 686]], [5 / (40 / 3) / 7 * 60, 1]);
  add("into the sea", standAt("seabridge"), local("sunward-coast", 1590, 690), [local("sunward-coast", 1590, 690)], [60, 600, 600, 600, 5]);
  add("into the lake", standAt("lakespire"), local("mirrormere-basin", 740, 200), [local("mirrormere-basin", 1240, 380), local("mirrormere-basin", 740, 200)], [100, 200, 300, 400, 5]);
  add("from the sea", stand("alder-vale", 1687.1, 542.9), near, [near], [10, 10]);
  add("one long step over a region's corner", stand("alder-vale", 300, 980), local("stormwake-hills", 300, 30), [local("stormwake-hills", 300, 30)], [1e6]);
  add("the same in two", stand("alder-vale", 300, 980), local("stormwake-hills", 300, 30), [local("stormwake-hills", 300, 30)], [900, 1e6]);
  add("past a castle city between two points", stand("alder-vale", 330, 490), local("alder-vale", 520, 490), [local("alder-vale", 520, 490)], [1e6]);
  add("stopping in the castle city on the way", stand("alder-vale", 330, 490), local("alder-vale", 520, 490), [local("alder-vale", 520, 490)], [100, 1e6]);
  add("a point of the way in the castle city", stand("alder-vale", 330, 490), local("alder-vale", 520, 490), [[588, 686], local("alder-vale", 520, 490)], [1e6]);
  add("the carriage taken and left on the way", home, far, [near, far], [30, [30, CARRIAGE], 30, [30, FOOT], 1e6]);
  add("an entered region again", standAt("greenwatch"), local("verdant-reach", 1500, 520), [local("verdant-reach", 1500, 520)], [100, 1e6], { entered: ["alder-vale", "verdant-reach"], caravans: ["alderkeep", "greenwatch"] });
  return list;
}

// The journey as it was given, but for the steps after the one that follows the arrival.
function trimmed(W, input) {
  const arrival = walk(W, input).steps.findIndex(step => step[1]);
  return arrival < 0 ? input : { ...input, steps: input.steps.slice(0, arrival + 2) };
}

function walk(W, input) {
  W.setSettlementAccessResolver(classId => input.vampire && classId === "vampire");
  try {
    const state = {
      regionId: input.from.region, position: { x: input.from.x, y: input.from.y }, destination: input.to && at(input.to), route: input.route.map(at),
      visitedRegions: [...input.entered], caravans: [...input.caravans], distanceTraveledKm: input.km,
    };
    let bonus = input.bonus;
    const steps = input.steps.map(given => {
      if (Array.isArray(given)) bonus = given[1];
      const result = W.step(state, number(Array.isArray(given) ? given[0] : given), bonus);
      return [result.elapsed, result.arrived, result.blocked === true, state.regionId, ...xy(state.position), state.distanceTraveledKm, state.route.length];
    });
    return { steps, entered: state.visitedRegions, caravans: state.caravans, lastCharted: state.lastChartedRegionId ?? null, travelling: Boolean(state.destination) };
  } finally { W.setSettlementAccessResolver(null); }
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const { W } = load(old);
    return journeys(W).map(input => trimmed(W, input));
  },
  run: (input, old) => walk(load(old).W, input),
};
