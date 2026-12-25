"use strict";
/* The kinds of ground of the 17 old regions (GM4 step B4): each region's covers (Assets/World/world/covers/<id>.json) in the
   order they are asked for, the first that holds has the cell, the last takes the rest. A rule reads the cell's finished
   channels (map-terrain.js, CHANNELS), whose meaning is the region's own: "pine" is glass in the Saffron Expanse and obsidian
   in the Deep Desert (map-regions.js). The limits are the ones the old painter and its strewing change at, or the middle of
   the step it eases over. Where no channel tells a ground apart its colour does, or the area it was painted by. */

// Trees standing apart: a few from .04 on (the old strewing's own limit), a wood above .3.
const WOODS = [["woodland", c => c.forest > 0.3], ["open-woodland", c => c.forest > 0.04]];
// Where the old map has no canopy but its trees stand so thick that they hide the ground (one on every third cell or more), the wood is closed (step D4).
const THICK = 0.55;
const FOREST = ["forest", c => c.forest > THICK];
const PINES = [["pine-forest", c => c.forest > THICK], ["pine-woodland", c => c.forest > 0.3], ["open-pine-woodland", c => c.forest > 0.04]];
// A field is ploughed where the farm channel beats .3 to .75, by the field (cropAt): half of them at .525.
const FARMLAND = ["farmland", c => c.farm > 0.525];
// The great mountain (mountainColors): the steps between its colours are eased; ice is snow with the blue above the red.
const PEAKS = [["ice", c => c.snow > 0.9 && c.b - c.r > 4], ["snow", c => c.snow > 0.6], ["rock", c => c.rock > 0.45]];
const HIGH = [["scree", c => c.h > 2750], ["alpine-meadow", c => c.h > 1700]];
// Closed crowns, painted from the middle of the step the canopy comes in over.
const closed = (from, kinds) => kinds.map(([id, when]) => [id, c => c.forest > from && (!when || when(c))]);

const COVERS = {
  "alder-vale": [...closed(0.7, [["old-forest", c => c.pine > 0.5], ["forest"]]), FARMLAND, ...WOODS, ["riverbank", c => c.wet > 0.5], ["grass"]],
  "stoneveil-foothills": [...PEAKS, ...PINES.map(([id, when]) => [id, c => c.pine > 0.5 && when(c)]), FARMLAND, FOREST, ...WOODS, ["riverbank", c => c.wet > 0.5], ...HIGH, ["grass"]],
  "high-stoneveil": [...PEAKS, ...PINES, ...HIGH, ["grass"]],
  "stoneveil-summit": [...PEAKS, ...PINES, ...HIGH, ["grass"]],
  "verdant-reach": [...closed(0.64, [["old-forest", c => c.pine > 0.5], ["forest"]]), FARMLAND, ...WOODS, ["grass"]],
  // The dunes' crests are as sandy as the beach; the beach is the paler.
  "sunward-coast": [["salt-marsh", c => c.wet > 0.5], ["beach", c => c.sand > 0.95 && c.b > 160], ["dunes", c => c.sand > 0.3], FARMLAND, ...WOODS, ["grass"]],
  "cinder-isle": [["lava-lake", c => c.glow > 0.86], ["lava", c => c.glow > 0.5], ["lava-field", c => c.rock > 0.6], ["black-sand", c => c.sand > 0.5], ["ash", c => c.rock > 0.25], ...WOODS, ["scrub"]],
  // Bracken is the only brown of the downs.
  "stormwake-hills": [["rock", c => c.rock > 0.4], ["marsh", c => c.wet > 0.4], FARMLAND, FOREST, ...WOODS, ["bracken", c => c.r > c.g], ["grass"]],
  // The rise is the dry part of the fen; the Rift has no channel.
  "gloamfen-marsh": [["rift", c => c.area("rift", 40, 30) > 0.5], ["rock", c => c.rock > 0.4], ["heath", c => c.wet < 0.15], ["reedbed", c => c.wet > 0.6], ["mire", c => c.pine > 0.4], ...WOODS, ["peat"]],
  "verdigris-jungle": [...closed(0.6, [["old-jungle", c => c.pine > 0.5], ["high-jungle", c => c.rock > 0.5], ["jungle"]]), ...WOODS, ["grass"]],
  // The steppe and the bluffs' tops are told by how far their red is above their green.
  "mirrormere-basin": [["marsh", c => c.wet > 0.5], ["rock", c => c.rock > 0.4], ["sand", c => c.sand > 0.5], FARMLAND, ...WOODS, ["steppe", c => c.r - c.g > 12], ["stony-ground", c => c.r > c.g], ["grass"]],
  "saffron-expanse": [["salt", c => c.snow > 0.5], ["glass-sand", c => c.pine > 0.5], ...WOODS, ["grass", c => c.area("oasis", 50, 30) > 0.5], ["hardpan", c => c.rock > 0.4], ["sand"]],
  "deep-desert": [["obsidian", c => c.pine > 0.5], ["paving", c => c.wet > 0.5], ["gravel", c => c.rock > 0.35], ["sand", c => c.sand > 0.5], ["buried-ground"]],
  "crimson-divide": [["bloodglass", c => c.pine > 0.5], ["rock", c => c.rock > 0.5], ["mesa", c => c.sand < 0.5], ["red-sand", c => c.snow > 0.5], ["sand"]],
  "bloodstone-coast": [["rock", c => c.rock > 0.4], ["red-shore", c => c.wet > 0.5], ["stony-ground", c => c.sand < 0.5], ["red-sand"]],
  // The war's share of the ground is .35 of the rock channel; half of that is where it ends. The dead groves stand in it.
  "ancient-battlefield": [["bone-pit", c => c.pine > 0.4], ["trenches", c => c.wet > 0.5], ["graves", c => c.snow > 0.5], ...WOODS, ["battleground", c => c.rock > 0.175], ["grass"]],
  // Where snow lies there, trees stand too: no cell of it is bare.
  "duskpine-forest": [["frozen-bog", c => c.wet > 0.5], ...closed(0.6, [["frosted-forest", c => c.snow > 0.5], ["old-forest", c => c.pine > 0.5], ["forest"]]), ["hollow", c => c.rock > 0.5],
    ["frosted-woodland", c => c.snow > 0.5], ...WOODS, ["grass"]],
};

/* Water. The sea is the land's (ContinentRules.landAt at most 0) and no region's; a region's own water is its lakes and pools,
   what the old finish() leaves of the field's water: none in a region with a coast of its own but in its lake. Nearer than
   24 units to the shore the old picture also darkens toward the sea (.5 - land / 48), which is the land's too. */
const SEA = "sea", WATER = "water";
function ownWater(land, water) {
  if (land <= 0) return 0;
  const shore = 0.5 - land / 48;
  return water > shore ? water : 0;
}

/** Each cell's cover of a built world: the names (0: none), a byte a cell, the region's own water a byte a cell (128 and more is water). */
function coversOf(old, id, world) {
  const { grid, GW, GH, OX, OY, T, context, region } = world, rules = COVERS[id], n = GW * GH;
  const names = ["", WATER, ...new Set(rules.map(rule => rule[0]))], cells = new Uint8Array(n), water = new Uint8Array(n), land = new Float32Array(n);
  const shapes = context.r || context, C = old.ContinentRules, { r, g, b, h, forest, pine, rock, wet, sand, snow, farm, glow, mask } = grid;
  const c = { x: 0, y: 0, area: (name, feather, warp) => T.area(c.x, c.y, shapes[name], feather, warp) };
  let watery = false;
  for (let i = 0; i < n; i++) {
    if (!(mask[i] > 0)) continue;
    const column = i % GW;
    c.x = OX + column * 2; c.y = OY + (i - column) / GW * 2;
    land[i] = C.landAt(C.toC(region.id, c));
    const own = ownWater(land[i], grid.water[i]);
    water[i] = Math.max(0, Math.ceil(own * 255 - 0.5));
    if (own > 0.5) { cells[i] = 1; watery = true; continue; }
    c.r = r[i]; c.g = g[i]; c.b = b[i]; c.h = h[i]; c.forest = forest[i]; c.pine = pine[i]; c.rock = rock[i]; c.wet = wet[i]; c.sand = sand[i]; c.snow = snow[i]; c.farm = farm[i]; c.glow = glow[i];
    cells[i] = names.indexOf(rules.find(rule => !rule[1] || rule[1](c))[0]);
  }
  return { names, cells, water: watery ? water : null, land };
}

module.exports = { COVERS, SEA, WATER, ownWater, coversOf };
