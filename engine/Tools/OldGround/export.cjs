"use strict";
/* The ground of the old game's regions as sources (GM4 step B4; Docs/Assets.md, "The regions' ground"): from a region's finished
   grids (createWorld) the pictures and the description in Assets/Ground/:
     <id>.heights.png   16-bit grey: metres = value / perMetre + lowest
     <id>.ground.png    a colour a cell: black where there is no ground, else one of the description's `grounds`, each a cover
                        and the name of its tone in the region's record
     <id>.water.png     8-bit grey, only where the region has lakes or pools: 128 and more is water, the lighter the deeper
     <id>.ground.json   where the grid lies (x0, y0, step: the region's own units) and what the pictures mean; `lies` where the
                        pictures lie stretched on the region's map
     node export.cjs <old-game> <folder> [--check] <id>
   --check writes nothing: it makes the files again and compares every byte, and holds what the files say against the old
   game's own finished grid, cell by cell. */
const fs = require("node:fs");
const path = require("node:path");
const { load, build, rim, check } = require("./painter.cjs");
const { WATER, ownWater, coversOf } = require("./covers.cjs");
const { tonesOf, nearest } = require("./tones.cjs");
const { hexOf } = require("./look.cjs");
const png = require("./png.cjs");

// A seventh of a metre: whole metres turn a lowland's slopes by degrees when they are drawn up; 65,535 of these hold the peak.
const PER_METRE = 7;
/* How far past the painted line the ground goes on, in the measure of the old blend (70): the bake blends heights over about
   300 (World.md, "The land and the bake"), and the slopes at the end need a little more. */
const WIDE = 320;
/* The Stoneveil as one mountain (the user, 2026-12-24, GM4-76: "Joined"): the old game painted its three regions each for itself,
   and between their maps lie 300 of the continent's units, 214 of theirs, that no picture has. So the two upper ones' pictures lie
   stretched over half the gap to each side, and the Foothills' only in their northern third, where the climb begins: [a place down
   the map, the pictures' place that lies there], the northern one first. Coast, roads and towns are the records' and don't move. */
const HALF_GAP = 150 / 1.4, WHOLE = [[-HALF_GAP, 0], [1000 + HALF_GAP, 1000]];
const LIES = { "stoneveil-summit": WHOLE, "high-stoneveil": WHOLE, "stoneveil-foothills": [[-HALF_GAP, 0], [330, 330]] };

function groundOf(old, id) {
  const world = build(old, id), { grid, GW, GH, OX, OY } = world, n = GW * GH, { names, cells, water, land } = coversOf(old, id, world);
  // Each cover's colours over the land that shows; a cover that only lies past the line or under the sea takes all its cells.
  const shown = names.map(() => new Map()), all = names.map(() => new Map()), colourAt = i => Math.round(grid.r[i]) << 16 | Math.round(grid.g[i]) << 8 | Math.round(grid.b[i]);
  let low = Infinity;
  for (let i = 0; i < n; i++) {
    if (!cells[i]) continue;
    low = Math.min(low, grid.h[i]);
    if (names[cells[i]] === WATER) continue;
    const key = colourAt(i);
    all[cells[i]].set(key, (all[cells[i]].get(key) || 0) + 1);
    if (land[i] > 0 && grid.mask[i] > 1e-9) shown[cells[i]].set(key, (shown[cells[i]].get(key) || 0) + 1);
  }
  const listed = names.map((_, k) => [...(shown[k].size ? shown[k] : all[k])].sort((a, b) => a[0] - b[0]).map(([key, count]) => [key >> 16, key >> 8 & 255, key & 255, count]));
  const tones = tonesOf(listed), lowest = Math.min(0, Math.floor(low)), grounds = [], first = [];
  if (water) grounds.push({ colour: hexOf(old.MapTerrain.tone({ shallow: "#7f9c98", ...world.spec.water }.shallow)), cover: WATER, tone: "water.shallow" });
  names.forEach((cover, k) => { first[k] = grounds.length + 1; tones[k].forEach((tone, j) => grounds.push({ colour: hexOf(tone), cover, tone: `${cover}.${j + 1}` })); });
  if (new Set(grounds.map(ground => ground.colour)).size !== grounds.length) throw new Error(id + ": two grounds of one colour");
  const heights = new Uint16Array(n), ground = new Uint8Array(n), error = { cells: 0, sum: 0, worst: 0 };
  for (let i = 0; i < n; i++) {
    if (!cells[i]) continue;
    const value = Math.round(grid.h[i] * PER_METRE) - lowest * PER_METRE;
    if (value > 65535) throw new Error(`${id}: ${grid.h[i]} m is past the 16 bits`);
    heights[i] = value;
    if (names[cells[i]] === WATER) { ground[i] = 1; continue; }
    const colour = [grid.r[i], grid.g[i], grid.b[i]], k = nearest(tones[cells[i]], colour);
    ground[i] = first[cells[i]] + k;
    if (land[i] > 0 && grid.mask[i] > 1e-9) { const off = tones[cells[i]][k].reduce((a, v, c) => a + Math.abs(v - colour[c]), 0) / 3; error.cells++; error.sum += off; error.worst = Math.max(error.worst, off); }
  }
  const palette = [[0, 0, 0], ...grounds.map(({ colour }) => [1, 3, 5].map(k => parseInt(colour.slice(k, k + 2), 16)))];
  const lines = ["{", `  "x0": ${OX},`, `  "y0": ${OY},`, `  "step": 2,`, ...(LIES[id] ? [`  "lies": ${JSON.stringify(LIES[id]).replaceAll(",", ", ")},`] : []), `  "heights": "${id}.heights.png",`, `  "perMetre": ${PER_METRE},`, `  "lowest": ${lowest},`, ...(water ? [`  "water": "${id}.water.png",`] : []),
    `  "ground": "${id}.ground.png",`, `  "grounds": [`, grounds.map(g => `    { "colour": "${g.colour}", "cover": "${g.cover}", "tone": "${g.tone}" }`).join(",\n"), "  ]", "}", ""];
  const files = { [id + ".heights.png"]: png.encode(GW, GH, heights, { bits: 16 }), [id + ".ground.png"]: png.encode(GW, GH, ground, { palette }),
    ...(water ? { [id + ".water.png"]: png.encode(GW, GH, water) } : {}), [id + ".ground.json"]: Buffer.from(lines.join("\n")) };
  return { files, error, world, cells: cells.reduce((a, v) => a + (v ? 1 : 0), 0) };
}

/** The files against the old game's own grid (load without `wide`): every cell of its picture. */
function against(folder, old, id, wide) {
  const description = JSON.parse(fs.readFileSync(path.join(folder, id + ".ground.json"), "utf8")), read = name => png.decode(fs.readFileSync(path.join(folder, name)));
  const heights = read(description.heights), ground = read(description.ground), water = description.water ? read(description.water) : null;
  const world = build(old, id), { grid, GW, GH } = world, { names, cells, land } = coversOf(old, id, world), dx = (world.OX - description.x0) / 2, dy = (world.OY - description.y0) / 2;
  const colour = new Map(description.grounds.map(g => [g.colour, g])), wrong = { height: 0, cover: 0, tone: 0, water: 0 }, found = { cells: 0, rim: 0, rimCovers: 0, highest: 0 };
  const own = new Map(); for (const g of description.grounds) own.set(g.cover, [...(own.get(g.cover) || []), [1, 3, 5].map(k => parseInt(g.colour.slice(k, k + 2), 16))]);
  for (let i = 0; i < GW * GH; i++) {
    if (!(grid.mask[i] > 0)) continue;
    const x = i % GW, j = ((i - x) / GW + dy) * ground.width + x + dx, edge = rim(world, i), tone = ground.palette[ground.cells[j]], g = colour.get(hexOf(tone));
    found.cells++;
    const off = Math.abs(heights.cells[j] / description.perMetre + description.lowest - grid.h[i]);
    found.highest = Math.max(found.highest, off);
    if (off > 0.5 / description.perMetre + 1e-3) wrong.height++;
    const b = water ? water.cells[j] / 255 : 0;
    // The old water is the sea's by the land, else the greater of the region's own and the shore's darkening.
    const old = land[i] <= 0 ? null : grid.water[i], shore = 0.5 - land[i] / 48, now = Math.max(b, shore);
    if (old !== null && (Math.abs(Math.max(now, 0) - Math.max(old, 0)) > 1 / 255 || (b > 0.5) !== (ownWater(land[i], old) > 0.5))) wrong.water++;
    if (edge) found.rim++;
    if (g?.cover !== names[cells[i]]) { if (edge) found.rimCovers++; else wrong.cover++; continue; }
    if (g.cover !== WATER && !edge) { const c = [grid.r[i], grid.g[i], grid.b[i]], tones = own.get(g.cover); if (hexOf(tones[nearest(tones, c)]) !== g.colour) wrong.tone++; }
  }
  return { wrong, found, same: check(world, wide) };
}

function main() {
  const [folder, out, ...rest] = process.argv.slice(2), checking = rest.includes("--check"), id = rest.find(arg => !arg.startsWith("--"));
  if (!folder || !out || !id) throw new Error("usage: export.cjs <old-game> <folder> [--check] <region>");
  const { files, error, world, cells } = groundOf(load(folder, { wide: WIDE }), id), size = Object.values(files).reduce((a, file) => a + file.length, 0);
  console.log(`${id}: ${world.GW} × ${world.GH}, ${cells} cells of ground, tones off by ${(error.sum / error.cells).toFixed(2)} on average, ${error.worst.toFixed(1)} at most, ${size} bytes (${Object.entries(files).map(([name, file]) => name.slice(id.length + 1) + " " + file.length).join(", ")})`);
  fs.mkdirSync(out, { recursive: true });
  if (!checking) { for (const [name, file] of Object.entries(files)) fs.writeFileSync(path.join(out, name), file); return; }
  let bad = 0;
  const there = fs.readdirSync(out).filter(name => name.startsWith(id + ".")).sort(), made = Object.keys(files).sort();
  if (there.join() !== made.join()) { console.error(`${id}: the folder holds ${there.join(", ")}, not ${made.join(", ")}`); process.exit(1); }
  for (const [name, file] of Object.entries(files)) if (!file.equals(fs.readFileSync(path.join(out, name)))) {
    const same = name.endsWith(".png") && Buffer.from(png.decode(file).cells.buffer).equals(Buffer.from(png.decode(fs.readFileSync(path.join(out, name))).cells.buffer));
    console.error(`${name} isn't what the old game gives${same ? ": the same cells, packed otherwise (another Node or zlib, or other colours)" : ""}`); bad++;
  }
  const { wrong, found, same } = against(out, load(folder), id, world);
  console.log(`${id}: ${found.cells} cells of the old picture: heights within ${found.highest.toFixed(4)} m; wrong: ${JSON.stringify(wrong)}; at its rim ${found.rimCovers} of ${found.rim} have another cover; the wider run's own cells: ${same.inside} different inside, ${same.atTheRim} of ${same.rim} at the rim, ${same.heights} heights or waters`);
  if (Object.values(wrong).some(n => n) || same.inside || same.heights) bad++;
  if (bad) process.exit(1);
}

if (require.main === module) main();
module.exports = { groundOf, against, PER_METRE, WIDE };
