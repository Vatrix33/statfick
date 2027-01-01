/* The old continent's land (GM4 step A1; Docs/Game/World.md, "How it works", "A1";
   old-game/scripts/continent-engine.js, continent-shape.js, world-engine.js):
     { part: "shape" }     the land frozen: continent-shape.js's export whole (the grid's place and size, its unit, and the
                           cells as the old file keeps them: base64 of one byte a cell, the value byte − 127 in units, 255
                           followed by a value byte and a count for a run), with the digest of the decoded cells
     { part: "stamped" }   the land the rules read, after ContinentRules.build's stamping (the ground kept under every road,
                           crossing, gap, place, site, exit and start): how many cells it raised, how many are land before
                           and after, the digest of the cells as 4-byte little-endian floats and one (8 digits) of each row
     { part: "row", row }  the point's region and whether it can be stood on, every 64 units from west to east at the row's
                           y, over the whole land grid and one step past it: a run-length text, the letter the region's
                           place in ContinentRules.IDS (a = the first), a capital where it can be stood on. The points are
                           0.37 and 0.41 units off whole ones, so none is on a line between two regions or zones
     { part: "border", points }   the region at points exactly as far from two regions' rectangles, and a unit to either side
                           (the first in IDS wins the tie), and at the rectangles' own edges and corners
     { part: "points", points }   the land's value (interpolated), the region, the point in the region's own units and whether
                           it can be stood on: spread over the grid and past it, beside the shore, on both sides of
                           Mirrormere's lake, its island and its bridge, and at the box's edge past which a lake counts no more */
const { SOURCES, load, bytesDigest, runs, letter, generator, xy, at } = require("../shared/world-cases.cjs");

const GRID = { step: 64, x: 0.37, y: 0.41 };
let raw = null;
// The land before the stamping: the old decoder with no regions to stamp, then the world as world-engine.js built it.
function rawLand(W, C) {
  if (!raw) {
    C.build({});
    raw = C.field().land.slice();
    C.build(W.regions);
  }
  return raw;
}
const floats = (land, length) => bytesDigest(Buffer.from(land.buffer, land.byteOffset, land.byteLength), length);

function borderPoints(C) {
  const points = [], ids = C.IDS, distance = (id, p) => C.rectDistance(C.RECTS[id], p);
  // Between each two regions facing each other, with no third as near: the line halfway, at three places along it.
  for (let i = 0; i < ids.length; i++) for (let j = i + 1; j < ids.length; j++) {
    const a = C.RECTS[ids[i]], b = C.RECTS[ids[j]];
    for (const [low, high, lowSide, highSide, along] of [["x0", "x1", "y0", "y1", true], ["y0", "y1", "x0", "x1", false]]) {
      const [first, second] = a[high] <= b[low] ? [a, b] : [b, a];
      if (first[high] > second[low]) continue;
      const from = Math.max(a[lowSide], b[lowSide]), to = Math.min(a[highSide], b[highSide]);
      if (from >= to) continue;
      const middle = (first[high] + second[low]) / 2;
      for (const share of [0.25, 0.5, 0.75]) {
        const side = from + (to - from) * share, point = m => along ? { x: m, y: side } : { x: side, y: m }, tie = point(middle);
        const near = Math.min(...ids.map(id => distance(id, tie)));
        if (distance(ids[i], tie) !== near || distance(ids[j], tie) !== near) continue;
        points.push(point(middle - 1), tie, point(middle + 1));
      }
    }
  }
  const rect = C.RECTS["alder-vale"];
  for (const x of [rect.x0, rect.x1]) for (const y of [rect.y0, rect.y1]) points.push({ x, y }, { x: x + 100, y: y + 100 }, { x: x - 100, y: y - 100 });
  return points;
}

function landPoints(W, C) {
  const g = generator(4101), s = C.field(), points = [];
  const x1 = s.x0 + (s.cols - 1) * s.step, y1 = s.y0 + (s.rows - 1) * s.step;
  for (let i = 0; i < 120; i++) points.push({ x: g.between(s.x0, x1), y: g.between(s.y0, y1) });
  // Past the grid's edges the old reader holds the last cells.
  points.push({ x: s.x0 - 500, y: 0 }, { x: x1 + 500, y: 0 }, { x: 0, y: s.y0 - 500 }, { x: 0, y: y1 + 500 }, { x: x1, y: y1 }, { x: s.x0, y: s.y0 });
  // Exactly on cells, and beside the shore (both sides of a change between neighbouring cells).
  for (let i = 0; i < 10; i++) points.push({ x: s.x0 + g.int(200, 900) * s.step, y: s.y0 + g.int(200, 900) * s.step });
  for (let found = 0; found < 60;) {
    const col = g.int(1, s.cols - 2), row = g.int(1, s.rows - 2), cell = row * s.cols + col;
    if (s.land[cell] > 0 === s.land[cell + 1] > 0) continue;
    const y = s.y0 + row * s.step + g.between(-7, 7);
    let a = { x: s.x0 + col * s.step, y }, b = { x: s.x0 + (col + 1) * s.step, y };
    const side = p => C.landAt(p) > 0;
    if (side(a) === side(b)) continue;
    const first = side(a);
    while (b.x - a.x > 0.01) { const m = { x: (a.x + b.x) / 2, y }; if (side(m) === first) a = m; else b = m; }
    points.push(a, b); found += 2;
  }
  // Mirrormere: the lake's, the island's and the bridge's edges from both sides, in the region's own units.
  const region = W.regions["mirrormere-basin"], local = (x, y) => points.push(W.toContinent(region.id, { x, y }));
  for (const area of [region.lake, region.island]) for (let k = 0; k < 12; k++) for (const part of [0.999, 1.001]) {
    const angle = (k + 0.3) / 12 * 2 * Math.PI;
    local(Number((area.x + area.rx * part * Math.cos(angle)).toFixed(3)), Number((area.y + area.ry * part * Math.sin(angle)).toFixed(3)));
  }
  for (const [x, y] of [[1000, 425], [1100, 423], [900, 424]]) for (const off of [-12.6, -11, 0, 11, 12.6]) local(x, y + off);
  for (const [x, y] of [[-0.5, 420], [0.5, 420], [1600.5, 420], [1599.5, 420], [800, -0.5], [800, 1000.5]]) local(x, y);
  return points;
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const { W, C } = load(old), s = C.field(), rows = Math.ceil(s.rows * s.step / GRID.step) + 2, groups = list => Array.from({ length: Math.ceil(list.length / 12) }, (_, i) => list.slice(i * 12, i * 12 + 12).map(xy));
    return [
      { part: "shape" }, { part: "stamped" },
      ...Array.from({ length: rows }, (_, row) => ({ part: "row", row, y: s.y0 + (row - 1) * GRID.step + GRID.y })),
      ...groups(borderPoints(C)).map(points => ({ part: "border", points })),
      ...groups(landPoints(W, C)).map(points => ({ part: "points", points })),
    ];
  },
  run(input, old) {
    const { W, C, Shape } = load(old);
    if (input.part === "shape") return { ...Shape, digest: bytesDigest(Buffer.from(Uint8Array.from(rawLand(W, C), value => value / Shape.UNIT + 127)), 64) };
    if (input.part === "stamped") {
      const before = rawLand(W, C), { land, cols, rows } = C.field(), count = test => land.reduce((n, _, i) => n + (test(i) ? 1 : 0), 0);
      return {
        raised: count(i => land[i] !== before[i]), landBefore: count(i => before[i] > 0), landAfter: count(i => land[i] > 0), digest: floats(land, 64),
        rows: Array.from({ length: rows }, (_, row) => floats(land.subarray(row * cols, (row + 1) * cols), 8)).join(" "),
      };
    }
    if (input.part === "row") {
      const s = C.field(), count = Math.ceil(s.cols * s.step / GRID.step) + 2;
      return runs(Array.from({ length: count }, (_, col) => {
        const c = { x: s.x0 + (col - 1) * GRID.step + GRID.x, y: input.y }, name = letter(C.IDS.indexOf(C.regionAt(c)));
        return W.passableAt(c) ? name.toUpperCase() : name;
      }));
    }
    if (input.part === "border") return input.points.map(point => C.regionAt(at(point)));
    return input.points.map(point => {
      const c = at(point), { regionId, position } = W.fromContinent(c);
      return { land: C.landAt(c), region: regionId, local: xy(position), passable: W.passableAt(c) };
    });
  },
};
