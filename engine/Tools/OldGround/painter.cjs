"use strict";
/* The old map's painter in Node (GM4 step B4; Docs/Assets.md, "The regions' ground"): its modules loaded as they are into a
   context of their own, one region's world built to its end (createWorld, its second pass over the slopes included). The
   old files are only read; what is changed is changed in memory, at a place that has to be there:
     wide     the picture goes on so far past the painted line, in the measure of ContinentRules.BLEND (70, the old map's
              own): more cells, none of the old ones different (check() below), so heights can be blended over a wider band
   The painted banks (clouds) come out as the numbers they were written as. */
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const SOURCES = ["world-region-data.js", "continent-shape.js", "continent-engine.js", "guild-information-engine.js", "world-engine.js", "map-ink.js", "map-terrain.js", "map-regions.js"]
  .map(file => "scripts/" + file);
const CHANNELS = ["r", "g", "b", "h", "water", "forest", "pine", "rock", "wet", "sand", "snow", "farm", "glow", "mask"];

function put(text, from, to, what) {
  if (text.split(from).length !== 2) throw new Error("the old game's " + what + " isn't where it was");
  return text.replace(from, () => to);
}

function load(folder, { wide = 0 } = {}) {
  const context = vm.createContext({ console, performance });
  context.window = context.globalThis = vm.runInContext("globalThis", context);
  for (const file of SOURCES) {
    let text = fs.readFileSync(path.join(folder, file), "utf8");
    if (file.endsWith("continent-engine.js") && wide)
      text = put(text, "    if (weight <= 0) return 0;\n", `    if (weight <= 0) return other - own > -${wide} ? 1e-30 : 0;\n`, "cover");
    if (file.endsWith("map-regions.js"))
      text = put(text, `  function clouds(banks, color = "246,244,236", alpha = 0.55) {\n`,
        `  function clouds(banks, color = "246,244,236", alpha = 0.55) { return Object.assign(cloudsOf(banks, color, alpha), { banks, color, alpha }); }\n  function cloudsOf(banks, color, alpha) {\n`, "banks");
    vm.runInContext(text, context, { filename: file });
  }
  return context;
}

/** A region's finished world, `placed` its decorations that have a place of their own; the one before it in this context is let go. */
function build(old, id) {
  old.MapTerrain.keepOnly("");
  const region = old.WorldRules.getRegion(id), spec = old.MapRegions.spec(id), decorate = spec.decorate, decorated = [], again = [];
  // The decorations run twice, the second time apart, with other random numbers: what comes out at the same place both times
  // is placed there, the rest is strewn.
  if (decorate) spec.decorate = (world, add, T, util) => {
    decorate(world, feature => { decorated.push(feature); add(feature); }, T, util);
    decorate(world, feature => again.push(feature), T, { ...util, rng: old.MapTerrain.rng(20261222) });
  };
  const world = old.MapTerrain.world(region);
  try { while (!world.build(Infinity)); } finally { if (decorate) spec.decorate = decorate; }
  const at = feature => [feature.type, feature.x, feature.y].join(" "), both = new Set(again.map(at));
  return Object.assign(world, { placed: new Set([...decorated.filter(feature => both.has(at(feature))), ...world.features.list.filter(feature => feature.type === "bridge")]) });
}

/** Whether cell i of a world is at the rim of its picture: beside a cell without ground, where the old slopes ran into nothing. */
function rim({ grid, GW, GH }, i) {
  const x = i % GW, y = (i - x) / GW, mask = grid.mask;
  return x === 0 || y === 0 || x === GW - 1 || y === GH - 1 || !(mask[i - 1] > 0) || !(mask[i + 1] > 0) || !(mask[i - GW] > 0) || !(mask[i + GW] > 0);
}

/** The wide world's cells against the old map's own: how many, and how many differ, inside and at the rim. */
function check(plain, wide) {
  const dx = (plain.OX - wide.OX) / 2, dy = (plain.OY - wide.OY) / 2, found = { cells: 0, rim: 0, inside: 0, atTheRim: 0, heights: 0 };
  for (let i = 0; i < plain.GW * plain.GH; i++) {
    if (!(plain.grid.mask[i] > 0)) continue;
    const x = i % plain.GW, j = ((i - x) / plain.GW + dy) * wide.GW + x + dx, edge = rim(plain, i);
    found.cells++;
    if (edge) found.rim++;
    // (The mask is the coverage of the old picture, not the ground's.)
    if (CHANNELS.some(k => k !== "mask" && !Object.is(plain.grid[k][i], wide.grid[k][j]))) found[edge ? "atTheRim" : "inside"]++;
    if (!Object.is(plain.grid.h[i], wide.grid.h[j]) || !Object.is(plain.grid.water[i], wide.grid.water[j])) found.heights++;
  }
  return found;
}

module.exports = { SOURCES, CHANNELS, load, build, rim, check };
