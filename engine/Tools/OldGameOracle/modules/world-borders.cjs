/* Whose ground the old continent's pictures show (GM4 step B5; Docs/Game/World.md, "How it works", "B5";
   old-game/scripts/continent-engine.js, `cover` with `bent`, `wander` and `noise`):
     { part: "row", row }  every fourth point of a row of the land's own grid, every twelfth row: `most`, a run-length text with the
                           letter of the region with the most weight at each (its place in ContinentRules.IDS, a = the first;
                           the first where two have as much), and `shares`, for each point where a region has a weight between 0
                           and 1: the point's number, then letter and weight (5 decimals) of each region that has any
   The weights are `cover`'s with no region drawn over another, on the points of the grid, where its rounded distances to the
   roads and places are the places' own. */
const { SOURCES, load, runs, letter } = require("../shared/world-cases.cjs");
const ROWS = 12, COLUMNS = 4;

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const s = load(old).C.field();
    return Array.from({ length: Math.ceil(s.rows / ROWS) }, (_, i) => ({ part: "row", row: i * ROWS }));
  },
  run(input, old) {
    const { C } = load(old), s = C.field(), most = [], shares = [];
    for (let i = 0; i * COLUMNS < s.cols; i++) {
      const c = { x: s.x0 + i * COLUMNS * s.step, y: s.y0 + input.row * s.step }, weights = C.IDS.map(id => C.cover(c, id, () => false));
      most.push(letter(weights.indexOf(Math.max(...weights))));
      if (weights.some(w => w > 0 && w < 1)) shares.push([i, ...weights.flatMap((w, k) => w > 0 ? [letter(k), Number(w.toFixed(5))] : [])]);
    }
    return { most: runs(most), shares };
  },
};
