/* The old game's world as its records are made from it (GM4 step A5; Docs/Assets.md, "The world's records"): every region
   as its modules hold it, its roads and rivers as the lines and curves they are written as (the helpers line, quadratic,
   cubic and join are wrapped as the scripts load, in memory; a path made otherwise comes as its points), and beside them the
   points themselves, each path's as its doubles' bytes, so the records' points are compared to the last bit; its painted
   names, its zones' levels, and what the old zoneAt, speedAt and carriageGround answer over a grid of its ground; the links
   between regions in their order; the continent's numbers; the land's grid and its cells' SHA-256; the map's sentences that
   stood in code. One case a region, then one each for the links, the continent and the texts. */
const crypto = require("node:crypto");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const SOURCES = ["world-region-data.js", "continent-shape.js", "continent-engine.js", "guild-information-engine.js", "world-engine.js", "encounter-engine.js",
  "map-regions.js", "map.js"].map(file => "scripts/" + file);
// The grid the zones are asked at: every 40 units, off the whole numbers the zones' straight edges lie on.
const GRID = 40, OFFSET = 0.5;

let world = null;
function load(old) {
  if (world) return world;
  const read = file => fs.readFileSync(path.join(old.folder, "scripts", file), "utf8");
  const context = vm.createContext({ console });
  context.window = context.globalThis = vm.runInContext("globalThis", context);
  // Each curve's array remembers what it was made of.
  vm.runInContext(`globalThis.__pieces = new WeakMap();
    globalThis.__curve = (kind, make) => (from, ...rest) => {
      const count = { line: 1, quadratic: 2, cubic: 3 }[kind], ends = rest.slice(0, count), points = make(from, ...rest);
      const at = p => ({ x: p.x, y: p.y });
      __pieces.set(points, [{ kind, from: at(from), through: ends.map(at), steps: points.length - 1 }]);
      return points;
    };
    globalThis.__join = make => (...parts) => {
      const points = make(...parts);
      if (parts.every(part => __pieces.has(part))) __pieces.set(points, parts.flatMap(part => __pieces.get(part)));
      return points;
    };`, context);
  const wrapped = file => read(file).replace(/^(  const (line|quadratic|cubic) = )(\([\s\S]*?\n  \}\)\);|\([\s\S]*?\n  \}\);)/gm, (_, start, kind, body) => `${start}__curve("${kind}", ${body.slice(0, -1)});`)
    .replace(/^(  const join = )(.*);$/m, "$1__join($2);");
  for (const file of ["world-region-data.js", "continent-shape.js", "continent-engine.js", "guild-information-engine.js", "world-engine.js", "encounter-engine.js", "map-regions.js"])
    vm.runInContext(wrapped(file), context, { filename: file });
  world = { context, W: context.WorldRules, C: context.ContinentRules, E: context.EncounterRules, labels: context.MapRegions, shape: context.ContinentShape, map: read("map.js"), pieces: context.__pieces };
  return world;
}

const bytes = points => Buffer.from(new Float64Array(points.flatMap(p => [p.x, p.y])).buffer).toString("base64");

// A path: its pieces, each from the end of the one before, or its points when no helper made it; and its points' bytes.
function pathOf(points) {
  const pieces = world.pieces.get(points);
  if (pieces) for (let i = 1; i < pieces.length; i++) {
    const end = pieces[i - 1].through.at(-1), from = pieces[i].from;
    if (end.x !== from.x || end.y !== from.y) throw new Error("a path's piece doesn't start where the one before ends");
  }
  return { ...(pieces ? { start: pieces[0].from, pieces: pieces.map(({ kind, through, steps }) => ({ kind, through, steps })) } : { points }), count: points.length, bytes: bytes(points) };
}

function region(id) {
  const { W, C, E, labels } = world, r = W.regions[id];
  const { settlements, sites, roads, river, exits, bridges, forests, ...rest } = r;
  // What the old zoneAt, speedAt and carriageGround say on the region's own ground, off its roads, places and water.
  const answers = [], rows = [];
  for (let y = OFFSET; y < 1000; y += GRID) {
    let row = "";
    for (let x = OFFSET; x < 1600; x += GRID) {
      const p = { x, y }, terrain = W.terrainAt(p, id);
      if (terrain === "sea" || terrain === "road" || W.landmarkAt(p, id) || W.siteAt(p, id)) { row += "."; continue; }
      const answer = [W.zoneAt(p, id), W.speedAt(p, 0, id), W.carriageGround(p, id).ok, terrain === "river"], key = JSON.stringify(answer);
      let at = answers.findIndex(a => JSON.stringify(a) === key);
      if (at < 0) at = answers.push(answer) - 1;
      row += String.fromCharCode(65 + at);
    }
    rows.push(row);
  }
  const names = new Set([...Object.keys(E.regionRules(id).profiles)]);
  return {
    ...rest, origin: C.ORIGINS[id],
    ...(forests ? { forests } : {}),
    settlements, sites: sites || [], exits: exits || [],
    roads: (roads || []).map(road => ({ ...pathOf(road), bridge: (bridges || []).includes(road) })),
    river: river ? pathOf(river) : null,
    labels: labels.spec(id)?.labels || [],
    levels: Object.fromEntries([...names].map(zone => { const p = E.profileFor(zone, id); return [zone, { minimum: p.minimum, maximum: p.maximum, safe: Boolean(p.safe) }]; })),
    grid: { step: GRID, offset: OFFSET, answers, rows },
  };
}

function text(pattern, what) {
  const found = pattern.exec(world.map);
  if (!found) throw new Error("map.js has no " + what);
  return found[1];
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    return [...Object.keys(load(old).W.regions).map(id => ({ region: id })), { links: true }, { continent: true }, { texts: true }];
  },
  run(input, old) {
    const { W, C, shape } = load(old);
    if (input.region) return region(input.region);
    if (input.links) return W.continent.links.map(link => ({ regions: link.regions, exits: link.exits }));
    if (input.continent) {
      const saved = W.normalize(null);
      return {
        scale: C.SCALE, unitsPerKm: W.UNITS_PER_KM, localUnitsPerKm: W.LOCAL_UNITS_PER_KM, reach: C.REACH, keep: C.KEEP, roadGap: C.ROAD_GAP,
        borders: { blend: C.BLEND, bend: C.BEND, ...ofTheCovers(old) },
        carriage: { road: W.CARRIAGE.ROAD, offRoad: W.CARRIAGE.OFF_ROAD }, caravan: { kmPerHour: W.CARAVAN.KM_PER_HOUR, silverPerKm: W.CARAVAN.SILVER_PER_KM },
        start: { region: saved.regionId, minutes: saved.minutes, position: saved.position },
        regionsAt: Object.keys(C.ORIGINS),
        land: { x0: shape.X0, y0: shape.Y0, step: shape.STEP, columns: shape.COLS, rows: shape.ROWS, unit: shape.UNIT, sha256: crypto.createHash("sha256").update(cells(shape)).digest("hex") },
      };
    }
    return {
      alderVale: text(/\? "(Grassy plains, [^"]+)"/, "description of the Alder Vale"),
      foothills: text(/: "(Hill-ridden plains [^"]+)"/, "description of the Foothills"),
      river: text(/'(Crossing [^']+?) · '/, "river's name"),
      forests: [text(/forests\[0\] \? '([^']+)'/, "first forest's name"), text(/forests\[0\] \? '[^']+' : '([^']+)'/, "second forest's name")],
      plains: text(/: '(Grassy plains) · '/, "plains' name"),
      hostile: text(/ · (Hostile to non-[A-Za-z]+)'/, "citadel's note"),
      lake: text(/"(The lake is impassable[^"]+)"/, "lake's refusal"),
      mountainRoads: W.carriageGround({ x: 800, y: 500 }, "high-stoneveil").reason,
      islands: W.carriageGround({ x: 800, y: 500 }, "cinder-isle").reason,
    };
  },
};

// The two of the painted borders' numbers continent-engine.js keeps to itself.
function ofTheCovers(old) {
  const found = /INSIDE = (\d+), CORRIDOR = (\d+);/.exec(fs.readFileSync(path.join(old.folder, "scripts/continent-engine.js"), "utf8"));
  if (!found) throw new Error("continent-engine.js has no INSIDE and CORRIDOR");
  return { inside: Number(found[1]), corridor: Number(found[2]) };
}

// The land's cells as bytes, value (byte - 127) * UNIT (continent-shape.js's coding: 255, a value, a count for a run).
function cells(shape) {
  const coded = Buffer.from(shape.DATA, "base64"), out = Buffer.alloc(shape.COLS * shape.ROWS);
  let cell = 0;
  for (let i = 0; i < coded.length && cell < out.length;) {
    if (coded[i] === 255) { out.fill(coded[i + 1], cell, cell + coded[i + 2]); cell += coded[i + 2]; i += 3; }
    else out[cell++] = coded[i++];
  }
  if (cell !== out.length) throw new Error("continent-shape.js holds " + cell + " cells, not " + out.length);
  return out;
}
