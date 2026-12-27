"use strict";
/* What stands on a region's land (GM4 step B4): the old map's features, 430,588 of 49 kinds, as scatter (how many of a kind on
   each cover) and as single things at their own places. A strewn kind's density on a cover is its number there over the
   cover's cells it may stand on: those the region's picture holds at least half of, farther than FROM from the roads' and
   places' middles (from a river's middle half its width more). The old game keeps trees and small growth off roads and
   towns by those distances; what it strews without looking keeps the least of them here. The picture's rim counts for
   nothing: the old slopes ran into nothing there, so the mountains' foot has a strip of rock that is none, with rocks on it. */
const { SEA, WATER } = require("./covers.cjs");
const { rim } = require("./painter.cjs");

// From roads, from places (a castle city's walls stand 21 units from its middle, map-terrain.js settlementPlan).
const FROM = { tree: [3.2, 23], house: [4, 29], farmfield: [5, 35], hedge: [6, 31] }, LEAST = [2.5, 22];
const fromOf = feature => FROM[feature.split("-")[0]] || LEAST;
const nameOf = feature => feature.type + (feature.kind ? "-" + feature.kind : "");
// What belongs on water, beside a kind that stands in a region's own water more often than on its land (Gloamfen's sunken
// ruins); what else the old random numbers put there is spread over the kind's covers on land.
const AFLOAT = new Set(["boat", "wreck"]);
// Fewer than this share of a kind on a cover is the covers' line running past it, not a rule.
const FEW = 0.005;

function strewnOf(old, id, world, covers) {
  const { GW, GH, OX, OY, grid, placed, features } = world, { names, cells, land } = covers, region = old.WorldRules.getRegion(id);
  const riverWidth = world.spec.river?.width || 7, owned = i => grid.mask[i] >= 0.5;
  const inside = Uint8Array.from(land, (_, i) => grid.mask[i] > 0 && !rim(world, i) ? 1 : 0);
  const coverAt = i => !inside[i] ? "" : land[i] <= 0 ? SEA : names[cells[i]];
  // The cells each pair of distances leaves, by cover.
  const free = new Map();
  function freeOf([road, place]) {
    const key = road + " " + place;
    if (free.has(key)) return free.get(key);
    const taken = new Uint8Array(GW * GH), take = (a, z, radius) => {
      const dx = z.x - a.x, dy = z.y - a.y, length = dx * dx + dy * dy;
      for (let y = Math.max(0, Math.ceil((Math.min(a.y, z.y) - radius - OY) / 2)); y <= Math.min(GH - 1, Math.floor((Math.max(a.y, z.y) + radius - OY) / 2)); y++)
        for (let x = Math.max(0, Math.ceil((Math.min(a.x, z.x) - radius - OX) / 2)); x <= Math.min(GW - 1, Math.floor((Math.max(a.x, z.x) + radius - OX) / 2)); x++) {
          const px = OX + x * 2, py = OY + y * 2, t = length ? Math.max(0, Math.min(1, ((px - a.x) * dx + (py - a.y) * dy) / length)) : 0;
          if ((px - a.x - dx * t) ** 2 + (py - a.y - dy * t) ** 2 < radius * radius) taken[y * GW + x] = 1;
        }
    };
    for (const path of region.roads || []) for (let k = 1; k < path.length; k++) take(path[k - 1], path[k], road);
    for (let k = 1; k < (region.river || []).length; k++) take(region.river[k - 1], region.river[k], road + riverWidth / 2);
    for (const town of [...(region.settlements || []), ...(region.sites || [])]) take(town, town, place);
    const count = {};
    for (let i = 0; i < taken.length; i++) if (!taken[i] && inside[i] && owned(i)) { const name = coverAt(i); count[name] = (count[name] || 0) + 1; }
    free.set(key, count);
    return count;
  }
  const groups = new Map(), single = [];
  for (const f of features.list) {
    const name = nameOf(f), size = f.type === "pier" ? (f.len || 8) / 8 : f.s || 1;
    if (placed.has(f)) { single.push({ feature: name, x: f.x, y: f.y, size, turn: (f.angle || 0) * 180 / Math.PI, ...(f.color ? { colour: f.color } : {}) }); continue; }
    if (!groups.has(name)) groups.set(name, { feature: name, count: 0, off: 0, covers: {}, colours: {}, smallest: Infinity, largest: 0 });
    const group = groups.get(name), x = Math.floor((f.x - OX) / 2), y = Math.floor((f.y - OY) / 2), i = y * GW + x;
    group.count++; group.smallest = Math.min(group.smallest, size); group.largest = Math.max(group.largest, size);
    const cover = x >= 0 && y >= 0 && x < GW && y < GH ? coverAt(i) : "";
    if (f.color) { const by = group.colours[f.color] ||= {}; by[cover] = (by[cover] || 0) + 1; }
    if (!cover) group.off++; else group.covers[cover] = (group.covers[cover] || 0) + 1;
  }
  const scatter = [...groups.values()].sort((a, b) => b.count - a.count || (a.feature < b.feature ? -1 : 1)).map(group => {
    if (!AFLOAT.has(group.feature.split("-")[0])) for (const wet of [SEA, WATER]) if (group.covers[wet] && (wet === SEA || group.covers[wet] * 2 < group.count)) { group.off += group.covers[wet]; delete group.covers[wet]; }
    const from = fromOf(group.feature), cellsOf = freeOf(from);
    return { ...group, from, on: Object.entries(group.covers).filter(([cover, n]) => n >= group.count * FEW && cellsOf[cover] > 0).sort((a, b) => b[1] - a[1] || (a[0] < b[0] ? -1 : 1)).map(([cover, n]) => ({ cover, count: n, cells: cellsOf[cover] })) };
  });
  return { scatter, single };
}

/** The tones of what stands there, as the old map shows them: a thing's name; its name and a cover's where what is strewn on
    that cover has another; its name and 2, 3 … where a cover has several. */
function featureTones(old, { scatter, single }) {
  const tones = [], seen = colour => "#" + old.MapTerrain.tone(colour).map(v => Math.round(v).toString(16).padStart(2, "0")).join("");
  for (const feature of new Set([...single, ...scatter].map(f => f.feature))) {
    const own = [...new Set(single.filter(f => f.feature === feature && f.colour).map(f => f.colour))], group = scatter.find(g => g.feature === feature);
    if (own.length > 1) throw new Error(`the single ${feature}s have ${own.length} colours`);
    const by = Object.entries(group?.colours || {}).sort((a, b) => sum(b[1]) - sum(a[1]) || (a[0] < b[0] ? -1 : 1)), first = own[0] || by[0]?.[0];
    if (!first) continue;
    tones.push([feature, first]);
    const one = (group?.on || []).map(({ cover }) => [cover, by.find(([, n]) => (n[cover] || 0) >= 0.9 * by.reduce((all, [, m]) => all + (m[cover] || 0), 0))?.[0]]);
    if (one.every(([, colour]) => colour)) { for (const [cover, colour] of one) if (colour !== first) tones.push([feature + "." + cover, colour]); }
    else by.filter(([colour]) => colour !== first).forEach(([colour], k) => tones.push([feature + "." + (k + 2), colour]));
  }
  return tones.map(([name, colour]) => ({ name, colour: seen(colour) }));
}
const sum = by => Object.values(by).reduce((a, b) => a + b, 0);

module.exports = { strewnOf, featureTones };
