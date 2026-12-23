/* The ground of the old map's 17 regions (GM4 step B4; Docs/Assets.md, "The regions' ground"; old-game/scripts/map-terrain.js,
   map-regions.js, map-ink.js), from each region's finished world (createWorld): the grid its painter draws from, not the
   functions that fill it. One case a region:
     grid        where the grid lies (x0, y0, columns, rows; 2 of the region's units a step)
     pictured    the cells with ground, row by row: a text of pairs "cells without, cells with", a row's end a ";"
     owned, dry  those the region's picture holds at least half of (the painted line to its neighbours), and those of them on
                 land
     sha256      over the pictured cells, in rows: the heights as whole sevenths of a metre (32-bit little-endian); the covers,
                 a byte each by `covers`' list, without the picture's rim, where the old slopes ran into nothing; the region's
                 own water (a byte each)
     covers      the names the covers' bytes stand for, and of the dry cells of each, the rim left out, how many there are and
                 their mean colour
     samples     cells with what the grid holds there, for the covers' and the water's rules, by themselves: column, row, land
                 (the continent's, above 0 dry), area (the rift's or the oasis's), then the channels in `channels`' order
     look        the tones, patterns and banks (Tools/OldGround/look.cjs), whose patterns the old paint functions give too
     scatter, single   what stands there (Tools/OldGround/strew.cjs), and what each has for a colour
     reads       what the painter reads of the region: the names in its spec */
const crypto = require("node:crypto");
const { SOURCES, CHANNELS, load, build, rim } = require("../../OldGround/painter.cjs");
const { WATER, coversOf } = require("../../OldGround/covers.cjs");
const { lookOf, checkPaint } = require("../../OldGround/look.cjs");
const { strewnOf, featureTones } = require("../../OldGround/strew.cjs");

const SHAPES = { "gloamfen-marsh": ["rift", 40, 30], "saffron-expanse": ["oasis", 50, 30] };
const SPREAD = 360, BORDER = 100, EACH = 10;
let context = null;

const short = v => Number(v.toPrecision(7));
function runs(columns, rows, holds) {
  let text = "";
  for (let y = 0; y < rows; y++) {
    let at = 0;
    const row = [];
    for (let x = 0; x < columns;) {
      if (!holds(y * columns + x)) { x++; continue; }
      let end = x + 1;
      while (end < columns && holds(y * columns + end)) end++;
      row.push(x - at, end - x);
      at = x = end;
    }
    text += row.join(" ") + ";";
  }
  return text;
}

function ground(id, old) {
  context ||= load(old.folder);
  const world = build(context, id), covers = coversOf(context, id, world), { grid, GW, GH, OX, OY, T } = world, { names, cells, water, land } = covers;
  const edge = new Uint8Array(GW * GH), pictured = [], heights = [], waters = [], coverBytes = [], sums = names.map(() => [0, 0, 0, 0]), byCover = names.map(() => []), border = [];
  for (let i = 0; i < GW * GH; i++) {
    if (!(grid.mask[i] > 0)) continue;
    edge[i] = rim(world, i) ? 1 : 0;
    pictured.push(i);
    heights.push(Math.round(grid.h[i] * 7));
    waters.push(water ? water[i] : 0);
    if (edge[i]) continue;
    coverBytes.push(cells[i]);
    byCover[cells[i]].push(i);
    if (grid.mask[i] < 0.5) border.push(i);
    else if (land[i] > 0) { const sum = sums[cells[i]]; sum[0]++; sum[1] += grid.r[i]; sum[2] += grid.g[i]; sum[3] += grid.b[i]; }
  }
  const digest = bytes => crypto.createHash("sha256").update(bytes).digest("hex"), random = context.MapTerrain.rng(world.GW * 7919 + world.GH), pick = (list, n) => { for (let k = 0; k < n && list.length; k++) chosen.add(list[Math.floor(random() * list.length)]); }, chosen = new Set();
  pick(pictured.filter(i => !edge[i]), SPREAD); pick(border, BORDER); for (const list of byCover) pick(list, EACH);
  const shape = SHAPES[id], shapes = world.context.r || world.context;
  const samples = [...chosen].sort((a, b) => a - b).map(i => {
    const column = i % GW, row = (i - column) / GW;
    return [column, row, short(land[i]), shape ? short(T.area(OX + column * 2, OY + row * 2, shapes[shape[0]], shape[1], shape[2])) : 0, ...CHANNELS.map(k => short(grid[k][i]))];
  });
  const look = lookOf(context, id), painted = checkPaint(context, id, world, look, 40000), strewn = strewnOf(context, id, world, covers);
  if (painted.different) throw new Error(`${id}: ${painted.different} of ${painted.points} points painted by the patterns' numbers aren't the old paint's`);
  return {
    grid: { x0: OX, y0: OY, columns: GW, rows: GH }, cells: pictured.length, pictured: runs(GW, GH, i => grid.mask[i] > 0), owned: runs(GW, GH, i => grid.mask[i] >= 0.5), dry: runs(GW, GH, i => grid.mask[i] >= 0.5 && land[i] > 0),
    sha256: { heights: digest(Buffer.from(Int32Array.from(heights).buffer)), covers: digest(Buffer.from(coverBytes)), water: digest(Buffer.from(waters)) },
    covers: names.slice(1).map((name, k) => ({ name, cells: sums[k + 1][0], colour: name !== WATER && sums[k + 1][0] ? sums[k + 1].slice(1).map(v => Number((v / sums[k + 1][0]).toFixed(3))) : null })),
    channels: CHANNELS, samples, look, scatter: strewn.scatter.map(({ feature, count, smallest, largest, from, on }) => ({ feature, count, smallest: short(smallest), largest: short(largest), from, on })),
    single: strewn.single, featureTones: featureTones(context, strewn), reads: Object.keys(world.spec).sort(),
  };
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases: old => (context ||= load(old.folder)).MapRegions.ids().map(region => ({ region })),
  run: ({ region }, old) => ground(region, old),
};
