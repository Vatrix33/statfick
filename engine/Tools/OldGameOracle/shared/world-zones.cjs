"use strict";
/* The old regions' zones as data (GM4 step A1). In the old game a zone's place, speed and carriage ground are code
   (world-engine.js's zoneAt, speedAt, carriageGround: a chain of conditions by region id); the frozen regions need them as
   data. The lists here are that code written down: a region's zones in the order they are asked, the first that holds the
   point wins, the last has no shape and holds the rest. `check` proves them against the old code at every point of the
   continent's land grid and beside every line between two zones; the oracle stops when one point differs.

   A shape is { ellipse: [x, y, rx, ry] } (its edge included), { box: { x0, y0, x1, y1 } } (a side left out is open; its
   edges included) or { river: true } (within the river's reach). Points outside the region's 1600 × 1000 are asked at the
   nearest point of its edge. A zone with `nearTown` is called "<name> - near Town" within the region's nearTown distance of
   a settlement. Exactly on a straight line the old code mixes < and ≤, which this form doesn't copy: the oracle's points
   keep off the lines. */
const ellipse = (x, y, rx, ry) => ({ ellipse: [x, y, rx, ry] });
const of = area => ellipse(area.x, area.y, area.rx, area.ry);
const box = sides => ({ box: sides });
const river = { river: true };
const zone = (name, shapes, speed = 5, carriage = false, nearTown = false) => ({ name, speed, carriage, nearTown, shapes });

const ZONES = {
  "alder-vale": r => [zone("River", [river], 2), zone("Deep Forest", [ellipse(r.forests[0].x, r.forests[0].y, r.forests[0].deep.rx, r.forests[0].deep.ry)]), zone("Forest", r.forests.map(of)), zone("Plains", [], 5, true, true)],
  "stoneveil-foothills": r => [zone("River", [river], 2, false, true), zone("Mountainfoot", [box({ y1: r.mountainfoot.y })], 5, false, true), zone("Hill-Plains", r.hillAreas.map(of), 5, true, true), zone("Plains", [], 5, true, true)],
  "high-stoneveil": () => [zone("Lower Slopes", [box({ y0: 745 })], 4), zone("Dragonspine", [box({ x0: 1190, y1: 335 })], 4), zone("Cliffside", [box({ x1: 430 }), box({ x0: 1190 })], 4), zone("Frozen Heights", [box({ y1: 295 })], 4), zone("High Pass", [], 4)],
  "stoneveil-summit": () => [zone("Windcut Ascent", [box({ y0: 735 })], 3), zone("Giant Steps", [box({ x1: 440 })], 3), zone("Dragon Eyries", [box({ x0: 1160 })], 3), zone("Frozen Crown", [box({ y1: 330 })], 3), zone("Cloudbreak Ridge", [], 3)],
  "verdant-reach": r => [zone("Deep Forest", [of(r.forestLayers.deep)]), zone("Forest", [of(r.forestLayers.forest)]), zone("Outer Forest", [of(r.forestLayers.outer)]), zone("Plains", [], 5, true)],
  "sunward-coast": r => [zone("Salt Marsh", [of(r.saltMarsh)], 3), zone("Beach", [box({ x0: 1150 })], 4, true), zone("Dunes", [box({ x0: 950 })], 4), zone("Windswept Plains", [box({ x0: 590 })], 5, true), zone("Coastal Plains", [], 5, true)],
  "cinder-isle": r => [zone("Caldera", [ellipse(r.volcano.x, r.volcano.y, 100, 85)], 2), zone("Lava Fields", [ellipse(r.volcano.x, r.volcano.y, 225, 180)], 3), zone("Ashen Slope", [of(r.volcano)], 4),
    // The old code asks for more than 0.65 of the island's ellipse, squared: the ellipse smaller by its root.
    zone("Ember Scrub", [ellipse(r.landShape.x, r.landShape.y, r.landShape.rx * Math.sqrt(0.65), r.landShape.ry * Math.sqrt(0.65))]), zone("Black Sand Shore", [])],
  "stormwake-hills": r => [zone("Floodplain", [ellipse(1160, 680, 230, 145)], 3), zone("Stormcrest", [of(r.stormcrest)], 3), zone("Thunder Hills", r.hillAreas.map(of), 4, true), zone("Rainwashed Downs", [], 5, true)],
  "gloamfen-marsh": r => [zone("Abyssal Rift", [of(r.abyssalRift)], 3), zone("Rocky Rise", [of(r.rockyRise)], 4), zone("Deep Mire", [of(r.deepMire)], 2), zone("Reedwater", [of(r.reedwater)], 2), zone("Open Mire", [], 3)],
  "verdigris-jungle": r => [zone("Old Growth", [of(r.oldGrowth)], 2), zone("High Canopy", [of(r.highCanopy)], 3), zone("Dense Jungle", [of(r.denseCanopy)], 3), zone("Outer Jungle", [of(r.outerCanopy)], 4), zone("Jungle Verge", [], 4)],
  "mirrormere-basin": r => [zone("Desert Fringe", [box({ y0: 820 })], 4), zone("Reed Marsh", [of(r.marsh)], 3), zone("Dry Steppe", [box({ y0: 680 })], 4, true), zone("Windcut Bluffs", [box({ x1: 425 })], 4), zone("Lake Shore", [], 5, true)],
  "saffron-expanse": r => [zone("Oasis Grove", [of(r.oasis)]), zone("Salt Pans", [of(r.saltPans)], 3, true), zone("Glass Dunes", [of(r.glassDunes)], 4), zone("Shifting Dunes", [box({ y0: 590 }), box({ x0: 1080 })], 4), zone("Sunburnt Flats", [], 5, true)],
  "deep-desert": r => [zone("Pyramid Sanctum", [of(r.pyramid)], 3), zone("Buried Necropolis", [of(r.necropolis)], 4), zone("Obsidian Flats", [of(r.obsidianFlats)], 3, true), zone("Howling Dunes", [box({ x0: 600 }), box({ y0: 630 })], 4), zone("Outer Wastes", [], 5, true)],
  "crimson-divide": r => [zone("Sunscorched Escarpment", [of(r.escarpment)], 3), zone("Bloodglass Flats", [of(r.bloodglass)], 3, true), zone("Caravan Dunes", [box({ y1: 250 })], 4), zone("Open Desert", [box({ y1: r.crimsonBoundary })], 5, true), zone("Heart of the Red Waste", [box({ y0: 820 })], 4), zone("Crimson Dunes", [], 4)],
  "bloodstone-coast": r => [zone("Blood Coast", [of(r.bloodShore)], 5, true), zone("Western Crags", [of(r.rockFields[0])], 3), zone("Giant Rock Spires", [of(r.rockFields[1])], 3), zone("Redwind Dunes", [box({ y1: 430 })]), zone("Sanguine Wastes", [], 5, true)],
  "ancient-battlefield": r => [zone("Bloodied Trenches", [of(r.trenches)], 3), zone("Bone Pits", [of(r.bonePits)], 4), zone("Mass Graves", [of(r.massGraves)], 4), zone("Scavenger Verge", [box({ x0: 1170 })]), zone("Silent Westfield", [box({ x1: 420 })]), zone("Shattered Causeway", [])],
  "duskpine-forest": r => [zone("Frostbound Bog", [of(r.frostBog)], 3), zone("Shadowroot Hollow", [of(r.shadowHollow)], 4), zone("Deep Boreal", [of(r.deepBoreal)], 4), zone("Frostpine Fringe", [box({ x0: 1130 })]), zone("Blackpine Woods", [])],
};
const UNCHARTED = () => [zone("Uncharted land", [], 5, true)];

/* What the old code keeps by region id beside the zones: how near a road counts as on it, the speed on a settlement's or a
   site's ground off the road, how near a settlement a zone is "near Town", where the carriage may go ("open": its roads and
   open zones; "none": nowhere, with the reason). */
function regionRules(region) {
  const id = region.id;
  return {
    roadReach: id === "alder-vale" ? 13 : 16,
    riverReach: 27,
    placeSpeed: { "stoneveil-summit": 3, "high-stoneveil": 4, "gloamfen-marsh": 3, "verdigris-jungle": 4 }[id] ?? 5,
    nearTown: { "alder-vale": 110, "stoneveil-foothills": 120 }[id] ?? null,
    carriage: id === "cinder-isle" ? "The carriage stays on the mainland." : ["high-stoneveil", "stoneveil-summit"].includes(id) ? "The carriage cannot climb the Stoneveil's steep mountain roads." : null,
    zones: (region.uncharted ? UNCHARTED : ZONES[id])(region),
  };
}

const holds = (shape, p, terrain) => shape.river ? terrain === "river"
  : shape.ellipse ? ((p.x - shape.ellipse[0]) / shape.ellipse[2]) ** 2 + ((p.y - shape.ellipse[1]) / shape.ellipse[3]) ** 2 <= 1
  : p.x >= (shape.box.x0 ?? -Infinity) && p.x <= (shape.box.x1 ?? Infinity) && p.y >= (shape.box.y0 ?? -Infinity) && p.y <= (shape.box.y1 ?? Infinity);

// The data's answer for a point of a region that is land: [zone, speed on foot, whether the carriage may go there].
function read(W, region, rules, p, terrain) {
  const near = (place, reach, q = p) => W.distance(place, q) <= reach;
  let name, speed = rules.placeSpeed, open = false;
  const settlement = region.settlements.find(place => near(place, 32)), site = (region.sites || []).find(place => near(place, place.radius || 32));
  if (settlement) { name = settlement.requiresClass ? "Vampire Citadel" : "Town"; open = !settlement.requiresClass; }
  else if (site) { name = site.name; open = true; }
  else if (terrain === "road") name = "Road";
  else {
    const q = { x: Math.min(1600, Math.max(0, p.x)), y: Math.min(1000, Math.max(0, p.y)) };
    const found = rules.zones.find(entry => !entry.shapes.length || entry.shapes.some(shape => holds(shape, q, terrain)));
    name = found.name + (found.nearTown && region.settlements.some(place => near(place, rules.nearTown, q)) ? " - near Town" : "");
    speed = found.speed; open = found.carriage;
  }
  if (terrain === "road") speed = 7; else if (terrain === "river") speed = 2;
  return [name, speed, !rules.carriage && terrain !== "river" && (terrain === "road" || open)];
}
const oldAnswer = (W, id, p) => [W.zoneAt(p, id), W.speedAt(p, 0, id), W.carriageGround(p, id).ok];

/* Pairs of points on the two sides of every line where a region's answer changes, less than 0.002 units apart: found by
   halving between neighbours of a grid of 20 units, kept off whole and half units (where the straight lines are). At most
   `most` for each pair of answers in each direction. */
function edges(W, id, most, answer) {
  const found = [], seen = new Map(), key = p => answer(p).join("|");
  for (const across of [true, false]) for (let row = -190.37; row < 1190; row += 20) for (let col = -190.41; col < 1790; col += 20) {
    const p = (a, b) => across ? { x: a, y: b } : { x: b, y: a };
    if (!across && (row > 1790 || col > 1190)) continue;
    let a = p(col, row), b = p(col + 20, row);
    const first = key(a), last = key(b);
    if (first === last) continue;
    let one = first, two = last;
    while (Math.abs(b.x - a.x) + Math.abs(b.y - a.y) > 0.002) {
      const middle = { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 }, now = key(middle);
      if (now === one) a = middle; else { b = middle; two = now; }
    }
    const pair = one + ">" + two + across, count = seen.get(pair) || 0;
    if (count >= most) continue;
    seen.set(pair, count + 1);
    found.push([a, b]);
  }
  return found;
}

/* The whole proof: every land point of the continent's grid (offset from whole units) and both sides of the lines. Gives
   how many points of each region were asked; throws at the first difference. */
let proof = null;
function check(W, C) {
  if (proof) return proof;
  const counts = Object.fromEntries(Object.keys(W.regions).map(id => [id, 0]));
  const rules = Object.fromEntries(Object.values(W.regions).map(region => [region.id, regionRules(region)]));
  const compare = (id, p) => {
    const terrain = W.terrainAt(p, id);
    if (terrain === "sea") return;
    const now = read(W, W.regions[id], rules[id], p, terrain), old = oldAnswer(W, id, p);
    if (now.join() !== old.join()) throw new Error(`the zones as data differ from the old code in ${id} at ${p.x}, ${p.y}: ${now.join()} for ${old.join()}`);
    counts[id]++;
  };
  const s = C.field();
  for (let row = 0; row < s.rows; row++) for (let col = 0; col < s.cols; col++) {
    if (s.land[row * s.cols + col] <= 0) continue;
    const c = { x: s.x0 + col * s.step + 0.37, y: s.y0 + row * s.step + 0.41 }, id = C.regionAt(c);
    compare(id, C.toLocal(id, c));
  }
  for (const id of Object.keys(W.regions)) for (const pair of edges(W, id, 40, p => oldAnswer(W, id, p))) for (const p of pair) compare(id, p);
  proof = counts;
  return counts;
}

module.exports = { regionRules, check, edges, oldAnswer };
