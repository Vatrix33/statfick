/* The old regions' ground (GM4 step A1; Docs/Game/World.md, "How it works", "A1";
   old-game/scripts/world-engine.js: terrainAt, zoneAt, speedAt, carriageGround, landmarkAt, settlementAt, siteAt,
   nearestSettlement). Every point is in the region's own units and asked of that region, wherever its territory ends:
     { part: "grid", region, x, y, step, columns, rows }   every 20 units, 200 past each edge: `legend` (each different
                         answer: terrain, zone, speed on foot in km/h, whether the carriage may go there) and `rows`, a
                         run-length text a row, its letters the legend's places
     { part: "lines", region, points }   both sides of the lines where the answer changes, less than 0.002 units apart: the
                         legend and one letter a point
     { part: "bonuses", region, points, bonuses }   one point of every kind of ground (terrain and zone) of the region: the
                         speed with each travel bonus (all: a class's flat km/h, river: Riverstrider's on a river, carriage;
                         a plain number is the old short form of `all`), and why the carriage may not go there ("" where it
                         may)
     { part: "places", region, vampire, points }   round every settlement and site (just inside, on and just outside the
                         circle it takes, and where "near Town" ends), between settlements and far off: the landmark, the
                         settlement (none where the hero may not enter), the site, the nearest settlement and the zone;
                         `vampire`: whether the hero has the Vampire class, which Nocturne Keep asks for
   The grid and the lines' points keep off whole and half units: exactly on a straight line between two zones the old code
   mixes < and ≤, and no point here says which. */
const { SOURCES, load, runs, letter, xy, at } = require("../shared/world-cases.cjs");
const { edges, oldAnswer } = require("../shared/world-zones.cjs");

const GRID = { x: -199.63, y: -199.59, step: 20, columns: 101, rows: 71 };
const BONUSES = [0, 1, -3, { all: 1, river: 0, carriage: 0 }, { all: 4, river: 0, carriage: 0 }, { all: 0, river: 2, carriage: 0 }, { all: 1, river: 4, carriage: 0 }, { all: -2, river: -2, carriage: 0 },
  { all: 0, river: 0, carriage: 1 }, { all: 1, river: 0, carriage: 1 }, { all: 3, river: 4, carriage: 1 }];
const gridPoint = (col, row) => ({ x: GRID.x + col * GRID.step, y: GRID.y + row * GRID.step });
const answer = (W, id, p) => [W.terrainAt(p, id), ...oldAnswer(W, id, p)];

// The answers of a list of points as a legend and a letter each.
function lettered(answers) {
  const legend = [], places = new Map();
  const letters = answers.map(entry => {
    const key = JSON.stringify(entry);
    if (!places.has(key)) { places.set(key, legend.length); legend.push(entry); }
    return letter(places.get(key));
  });
  return { legend, letters };
}

// One point of each kind of ground of the region: the first of the grid with its terrain and zone.
function kinds(W, id) {
  const seen = new Map();
  for (let row = 0; row < GRID.rows; row++) for (let col = 0; col < GRID.columns; col++) {
    const p = gridPoint(col, row), key = W.terrainAt(p, id) + "|" + W.zoneAt(p, id);
    if (!seen.has(key)) seen.set(key, xy(p));
  }
  return [...seen.values()];
}

/* Both sides of the lines, written with four decimals: a pair whose sides no longer differ so, or with a side on a whole
   unit (where the straight lines are), is left out. */
function linePoints(W, id) {
  const key = point => answer(W, id, at(point)).join("|");
  return edges(W, id, 3, p => answer(W, id, p)).map(pair => pair.map(p => [Number(p.x.toFixed(4)), Number(p.y.toFixed(4))]))
    .filter(([a, b]) => key(a) !== key(b) && ![...a, ...b].some(Number.isInteger)).flat();
}

function placePoints(W, region) {
  const points = [], add = (x, y) => points.push([Number(x.toFixed(3)), Number(y.toFixed(3))]);
  for (const place of [...region.settlements, ...(region.sites || [])]) {
    const reach = region.settlements.includes(place) ? 32 : place.radius || 32;
    for (const r of [0, reach - 0.01, reach, reach + 0.01]) add(place.x + r, place.y);
    add(place.x, place.y - reach + 0.01); add(place.x - reach * 0.7, place.y + reach * 0.7); add(place.x - reach * 0.72, place.y + reach * 0.72);
    for (const r of [109.9, 110.1, 119.9, 120.1]) { add(place.x + r, place.y); add(place.x, place.y + r); }
  }
  // Halfway between two settlements (as far from one as from the other: the first in the region's list), far off, and
  // past where a region's points are held (600 units outside its map).
  region.settlements.forEach((a, i) => region.settlements.slice(i + 1).forEach(b => add((a.x + b.x) / 2, (a.y + b.y) / 2)));
  for (const [x, y] of [[0, 0], [1600, 0], [0, 1000], [1600, 1000], [800, 500], [-900, -900], [2500, 1700]]) add(x, y);
  return points;
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const { W } = load(old), ids = Object.keys(W.regions), charted = Object.values(W.regions).filter(region => !region.uncharted);
    return [
      ...ids.map(region => ({ part: "grid", region, ...GRID })),
      ...charted.map(({ id }) => ({ part: "lines", region: id, points: linePoints(W, id) })),
      ...ids.map(region => ({ part: "bonuses", region, bonuses: BONUSES, points: kinds(W, region) })),
      ...charted.map(region => ({ part: "places", region: region.id, vampire: false, points: placePoints(W, region) })),
      { part: "places", region: "bloodstone-coast", vampire: true, points: placePoints(W, W.regions["bloodstone-coast"]) },
    ];
  },
  run(input, old) {
    const { W } = load(old), id = input.region;
    if (input.part === "grid") {
      const points = Array.from({ length: GRID.rows * GRID.columns }, (_, i) => gridPoint(i % GRID.columns, Math.floor(i / GRID.columns)));
      const { legend, letters } = lettered(points.map(p => answer(W, id, p)));
      return { legend, rows: Array.from({ length: GRID.rows }, (_, row) => runs(letters.slice(row * GRID.columns, (row + 1) * GRID.columns))) };
    }
    if (input.part === "lines") {
      const { legend, letters } = lettered(input.points.map(p => answer(W, id, at(p))));
      return { legend, points: letters.join("") };
    }
    if (input.part === "bonuses") return input.points.map(point => {
      const p = at(point);
      return { terrain: W.terrainAt(p, id), zone: W.zoneAt(p, id), speeds: input.bonuses.map(bonus => W.speedAt(p, bonus, id)), carriage: W.carriageGround(p, id).reason };
    });
    W.setSettlementAccessResolver(classId => input.vampire && classId === "vampire");
    try {
      return input.points.map(point => {
        const p = at(point), name = place => place?.id ?? null;
        return [name(W.landmarkAt(p, id)), name(W.settlementAt(p, id)), name(W.siteAt(p, id)), name(W.nearestSettlement(p, id)), W.zoneAt(p, id)];
      });
    } finally { W.setSettlementAccessResolver(null); }
  },
};
