"use strict";
/* What the old painter reads of a region besides its grid, as data (GM4 step B4): named tones, patterns with their numbers,
   the painted banks. The tones are those the old map shows: the ones it passes through its ink grading (MapTerrain.tone:
   water, roads, rivers and what stands on the land) are given graded, the ground's own as they are. The patterns' numbers
   stood in code (each region's paint, map-regions.js; canopy and cropAt, map-terrain.js); PATTERNS holds them, and checkPaint
   paints points by them and by the old functions and finds no difference. `closer` is from how many pixels a unit on the old
   map draws a pattern (not set: always).
   Left out, by the user's word (GM4-33, "Bright and clear", 2026-12-22): height lines, hatching and grain, so contours and
   micro of the old specs. */

// A pattern: { kind, tones, numbers }. A kind followed by "." and a cover's id holds on that cover alone, before the plain one.
const crowns = (cover, style, more) => ({ kind: "crowns." + cover, tones: [...style.colors.map((_, k) => `crowns.${cover}.${k + 1}`), `crowns.${cover}.gap`], colours: [...style.colors, style.gap],
  numbers: { size: style.size, seed: style.seed || 11, pine: style.pine ? 1 : 0, ...more } });
const edged = (cover, numbers, colour) => ({ kind: "plates." + cover, tones: [`plates.${cover}.edge`], colours: [colour], numbers });
const ripples = (x, y, bend) => ({ kind: "ripples", tones: [], numbers: { x, y, bend, bendBy: 2, strength: 0.025, closer: 4 } });
const glints = (cover, numbers, colour) => ({ kind: "glints." + cover, tones: [`glints.${cover}`], colours: [colour], numbers });

const PATTERNS = {
  // Closed crowns: from the forest channel's `from` they come in to `to`; where two kinds of crown meet, the line is broken in
  // squares of `square` by up to `ragged` of the channel that tells them apart.
  "alder-vale": () => [
    crowns("forest", { size: 2.5, colors: ["#55744a", "#5f7c4c", "#4b6a44", "#688450"], gap: "#1f2c1c" }, { from: 0.6, to: 0.8, square: 6, squareSeed: 4, ragged: 0.2 }),
    crowns("old-forest", { size: 2.2, pine: true, colors: ["#3f5a44", "#46624a", "#36503e"], gap: "#141e16", seed: 9 }, { from: 0.6, to: 0.8, square: 6, squareSeed: 4, ragged: 0.2 })],
  "verdant-reach": () => [
    crowns("forest", { size: 2.6, colors: ["#4f7144", "#5a7b48", "#466a40", "#62804c", "#56763f"], gap: "#1f2c1c" }, { from: 0.5, to: 0.78, square: 7, squareSeed: 5, ragged: 0.15 }),
    crowns("old-forest", { size: 4.4, colors: ["#3c5e3c", "#456840", "#355636", "#4a6a3c"], gap: "#141e14", seed: 23 }, { from: 0.5, to: 0.78, square: 7, squareSeed: 5, ragged: 0.15 })],
  "cinder-isle": () => [
    // Black plates float on the lava, which glows full only in the seams between them.
    { kind: "lava-crust", tones: ["glow"], colours: ["#ff7828"], numbers: { size: 5, seed: 31, seam: 0.45, plateGlow: 0.25, plateVaries: 0.2, plateLight: 0.6 } },
    { kind: "cracks.lava-field", tones: [], numbers: { size: 3.2, seed: 37, width: 0.16, light: 0.72, closer: 2 } },
    { kind: "grains.black-sand", tones: [], numbers: { fine: 2.5, seed: 13, lightFrom: 0.88, light: 0.35, darkTo: 0.1, dark: 0.25 } }],
  "verdigris-jungle": () => [
    crowns("jungle", { size: 3.4, colors: ["#3f6a3c", "#4a7a42", "#356034", "#568446", "#2f5a32"], gap: "#122016", seed: 13 }, { from: 0.45, to: 0.75, square: 9, squareSeed: 7, ragged: 0.15 }),
    crowns("old-jungle", { size: 6, colors: ["#335a34", "#2c5030", "#3c6238", "#46683a"], gap: "#0c160e", seed: 17 }, { from: 0.45, to: 0.75, square: 9, squareSeed: 7, ragged: 0.15 }),
    crowns("high-jungle", { size: 4.4, colors: ["#5a8a4a", "#6a9650", "#4e7e44", "#78a058"], gap: "#1a2a1a", seed: 19 }, { from: 0.45, to: 0.75, square: 9, squareSeed: 7, ragged: 0.15 })],
  "saffron-expanse": () => [
    edged("salt", { size: 6, seed: 41, seam: 0.34, edge: 0.8, varies: 0.06 }, "#c8bca2"),
    { kind: "cracks.hardpan", tones: [], numbers: { size: 3.4, seed: 43, width: 0.14, light: 0.8, closer: 2 } },
    glints("glass-sand", { fine: 2, seed: 9, from: 0.975, strength: 0.9 }, "#fbfbf4"),
    ripples(2.2, 1.1, 0.3)],
  "deep-desert": () => [
    edged("obsidian", { size: 5, seed: 51, seam: 0.25, edge: 0.8, varies: 0.35 }, "#9a92b4"),
    { kind: "grains.gravel", tones: [], numbers: { fine: 3, seed: 3, lightFrom: 0.8, light: -0.15, closer: 2 } },
    { kind: "paving", tones: [], numbers: { size: 3, joint: 0.08, dark: 0.16 } },
    ripples(2.1, 0.8, 0.27)],
  "crimson-divide": () => [edged("bloodglass", { size: 4.5, seed: 71, seam: 0.22, edge: 0.7, varies: 0.4 }, "#c04a54"), ripples(2.3, 0.9, 0.31)],
  "bloodstone-coast": () => [ripples(2.2, 1.2, 0.29)],
  "ancient-battlefield": () => [
    // One place in `size` holds a crater when its own number is under share + shareByWar × how torn the ground is.
    { kind: "craters", tones: [], numbers: { size: 12, seed: 61, smallest: 2, varies: 4.5, share: 0.3, shareByWar: 0.6, bowl: 0.78, dark: 0.32, rim: 0.16 } },
    { kind: "trenches", tones: [], numbers: { apart: 26, turn: 5, reach: 4, width: 0.8, parapet: 1.5, dark: 0.5, light: 0.12 } }],
  "duskpine-forest": () => [
    { ...glints("", { fine: 2, seed: 7, from: 0.72, strength: 0.45 }, "#dfe7e6"), kind: "glints", tones: ["rime"] },
    crowns("forest", { size: 2.3, pine: true, colors: ["#2a4640", "#30504a", "#25403b", "#36564e"], gap: "#0c1412", seed: 29 }, { from: 0.45, to: 0.75, square: 8, squareSeed: 3, ragged: 0.15 }),
    crowns("old-forest", { size: 2.6, pine: true, colors: ["#1e322e", "#243a34", "#1a2c28"], gap: "#060a09", seed: 31 }, { from: 0.45, to: 0.75, square: 8, squareSeed: 3, ragged: 0.15 }),
    crowns("frosted-forest", { size: 2.2, pine: true, colors: ["#6a8480", "#7a9490", "#5c7672", "#8aa4a0"], gap: "#2a3634", seed: 33 }, { from: 0.45, to: 0.75, square: 8, squareSeed: 3, ragged: 0.15 })],
};
// Every field's colours (map-terrain.js, fieldStyle: what a spec leaves out).
const FIELDS = { block: 70, size: [7, 5], colors: ["#c4b06a", "#a3ad66", "#b7b87c", "#9c8658", "#b0a272"], hedge: "#5f7448", alpha: 0.7 };
const WATER = { shallow: "#7f9c98", deep: "#3d5a60", foam: "#d9d4b8" }, RIVER = { width: 7, color: "#6f9eaa", light: "#c8dccf" }, ROAD = { width: 2.6, casing: "#5c4a32", fill: "#d8c79a" };

const hexOf = rgb => "#" + rgb.map(v => Math.round(v).toString(16).padStart(2, "0")).join("");
const smooth = (a, b, v) => { const t = Math.max(0, Math.min(1, (v - a) / (b - a))); return t * t * (3 - 2 * t); };

function lookOf(old, id) {
  const spec = old.MapRegions.spec(id), region = old.WorldRules.getRegion(id), seen = colour => hexOf(old.MapTerrain.tone(colour)), tones = [], add = (name, colour) => tones.push({ name, colour });
  const water = { ...WATER, ...spec.water }, road = { ...ROAD, ...spec.road };
  for (const key of ["shallow", "deep", "foam"]) add("water." + key, seen(water[key]));
  add("road", seen(road.fill)); add("road.casing", seen(road.casing));
  if (region.river) { const river = { ...RIVER, ...spec.river }; add("river", seen(river.color)); add("river.light", seen(river.light)); }
  const patterns = [hillshade(id, spec.relief)];
  if (spec.fields) {
    const fields = { ...FIELDS, ...spec.fields };
    fields.colors.forEach((colour, k) => add("crops." + (k + 1), colour)); add("crops.hedge", fields.hedge);
    patterns.push({ kind: "crops", tones: [...fields.colors.map((_, k) => "crops." + (k + 1)), "crops.hedge"], numbers: { block: fields.block, width: fields.size[0], depth: fields.size[1], strength: fields.alpha } });
  }
  for (const { colours = [], ...pattern } of (PATTERNS[id] || (() => []))()) { colours.forEach((colour, k) => add(pattern.tones[k], colour)); patterns.push(pattern); }
  const over = spec.over, banks = over ? over.banks.map(bank => ({ x: bank.x, y: bank.y, radius: bank.r, colour: hexOf(over.color.split(",").map(Number)), strength: over.alpha })) : [];
  return { tones, patterns, banks, roadWidth: road.width, riverWidth: spec.river?.width || RIVER.width };
}

/* How strongly the slopes are shaded: one strength, or one that eases from `low` to `high` between two heights (metres), as the
   mountain's and the volcano's functions of the height do. */
const EASED = { mountain: { low: 0.8 + 3.7, high: 0.8, from: 900, to: 2300 }, volcano: { low: 1.3 + 4, high: 1.3, from: 300, to: 1800 } };
function hillshade(id, relief) {
  if (typeof relief !== "function") return { kind: "hillshade", tones: [], numbers: { low: relief ?? 1, high: relief ?? 1, from: 0, to: 0 } };
  const numbers = EASED[id === "cinder-isle" ? "volcano" : "mountain"];
  for (let h = 0; h < 9400; h += 7) { const eased = numbers.low + (numbers.high - numbers.low) * smooth(numbers.from, numbers.to, h); if (Math.abs(eased - relief(h)) > 1e-9) throw new Error(`${id}: the hillshade at ${h} m is ${relief(h)}, not ${eased}`); }
  return { kind: "hillshade", tones: [], numbers };
}

// ---------------- The check: the patterns by their numbers against the old functions ----------------

const rgb = hex => [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16));
/* Paints a point as the numbers say; `on` gives how much of the point a pattern has (the channel the old function reads, so
   that both can be compared; the map has a cover or not). */
function paintBy(old, id, look, px) {
  const { hash2, cells, canopy } = old.MapTerrain, colour = name => rgb(look.tones.find(tone => tone.name === name).colour), get = key => px.get(key);
  const by = Object.fromEntries(look.patterns.map(p => [p.kind, p])), n = kind => by[kind]?.numbers;
  const plates = (cover, on, from) => { if (!(on > from)) return; const p = by["plates." + cover], c = cells(px.x, px.y, p.numbers.size, p.numbers.seed), seam = c.d2 - c.d1 < p.numbers.seam; return { p, on, shade: 1 + (c.id - 0.5) * p.numbers.varies * on, seam }; };
  const cracks = (cover, on) => { const p = n("cracks." + cover), c = cells(px.x, px.y, p.size, p.seed); if (c.d2 - c.d1 < p.width) px.scale(on === null ? p.light : 1 - (1 - p.light) * on); };
  const glint = (kind, on) => { const p = by[kind]; if (on > 0.2 && hash2(px.x * p.numbers.fine | 0, px.y * p.numbers.fine | 0, p.numbers.seed) > p.numbers.from) px.tint(colour(p.tones[0]), on * p.numbers.strength); };
  const crown = pick => {
    const kinds = look.patterns.filter(p => p.kind.startsWith("crowns.")), f = get("forest"), { from, to, square, squareSeed, ragged } = kinds[0].numbers;
    if (f < from) return;
    const p = by["crowns." + pick((hash2(px.x / square | 0, px.y / square | 0, squareSeed) - 0.5) * 2 * ragged)];
    canopy(px, smooth(from, to, f), { size: p.numbers.size, seed: p.numbers.seed, pine: p.numbers.pine === 1, colors: p.tones.slice(0, -1).map(colour), gap: colour(p.tones.at(-1)) });
  };
  const ripple = () => { const p = n("ripples"); if (px.level >= p.closer) px.light += Math.sin(px.x * p.x + px.y * p.y + Math.sin(px.y * p.bend) * p.bendBy) * p.strength * get("sand"); };
  switch (id) {
    case "alder-vale": case "verdant-reach": return crown(j => get("pine") + j > 0.5 ? "old-forest" : "forest");
    case "verdigris-jungle": return crown(j => get("pine") + j > 0.5 ? "old-jungle" : get("rock") + j > 0.5 ? "high-jungle" : "jungle");
    case "duskpine-forest": glint("glints", get("snow")); return crown(j => get("snow") + j > 0.5 ? "frosted-forest" : get("pine") + j > 0.5 ? "old-forest" : "forest");
    case "cinder-isle": {
      const glow = get("glow"), sand = get("sand"), p = n("lava-crust"), g = n("grains.black-sand");
      if (glow > 0.5) { const c = cells(px.x, px.y, p.size, p.seed), seam = c.d2 - c.d1 < p.seam; px.glowK = seam ? 1 : p.plateGlow + p.plateVaries * c.id; if (!seam) px.scale(p.plateLight); }
      if (get("rock") > 0.5 && glow < 0.3 && px.level >= n("cracks.lava-field").closer) cracks("lava-field", null);
      if (sand > 0.3) { const k = hash2(px.x * g.fine | 0, px.y * g.fine | 0, g.seed); if (k > g.lightFrom) px.scale(1 + g.light * sand); else if (k < g.darkTo) px.scale(1 - g.dark * sand); }
      return;
    }
    case "saffron-expanse": {
      const salt = plates("salt", get("snow"), 0.15);
      if (salt) if (salt.seam) px.tint(colour(salt.p.tones[0]), salt.on * salt.p.numbers.edge); else px.scale(salt.shade);
      if (get("rock") > 0.2 && px.level >= n("cracks.hardpan").closer) cracks("hardpan", get("rock"));
      glint("glints.glass-sand", get("pine")); return ripple();
    }
    case "deep-desert": {
      const glass = plates("obsidian", get("pine"), 0.15), g = n("grains.gravel"), gravel = get("rock"), plaza = get("wet"), s = n("paving");
      if (glass) { px.scale(glass.shade); if (glass.seam) px.tint(colour(glass.p.tones[0]), glass.on * glass.p.numbers.edge); }
      if (gravel > 0.2 && px.level >= g.closer && hash2(px.x * g.fine | 0, px.y * g.fine | 0, g.seed) > g.lightFrom) px.scale(1 + g.light * gravel);
      if (plaza > 0.3) { const u = px.x / s.size, v = px.y / s.size + (Math.floor(u) & 1) * 0.5; if (u - Math.floor(u) < s.joint || v - Math.floor(v) < s.joint) px.scale(1 - s.dark * plaza); }
      return ripple();
    }
    case "crimson-divide": { const glass = plates("bloodglass", get("pine"), 0.15); if (glass) { px.scale(glass.shade); if (glass.seam) px.tint(colour(glass.p.tones[0]), glass.on * glass.p.numbers.edge); } return ripple(); }
    case "bloodstone-coast": return ripple();
    case "ancient-battlefield": {
      const war = get("rock"), trench = get("wet"), p = n("craters"), t = n("trenches");
      if (war > 0.1) { const c = cells(px.x, px.y, p.size, p.seed), r = p.smallest + c.id * p.varies; if (c.id < p.share + war * p.shareByWar) { const d = c.d1 / r; if (d < p.bowl) px.scale(1 - p.dark * war * (1 - d * 0.5)); else if (d < 1) px.scale(1 + p.rim * war); } }
      if (trench > 0.3) { const z = Math.abs(((px.y + Math.abs(((px.x / t.turn) % 2 + 2) % 2 - 1) * t.reach) % t.apart + t.apart) % t.apart - t.apart / 2); if (z < t.width) px.scale(1 - t.dark * trench); else if (z < t.parapet) px.scale(1 + t.light * trench); }
      return;
    }
    default: throw new Error(id + " has a paint of its own and no patterns here");
  }
}

/** Paints `points` of a built world by the old function and by the numbers; the number that differ (it has to be 0) and how many either changed. */
function checkPaint(old, id, world, look, points = 200000) {
  const spec = world.spec;
  if (!spec.paint) { if (PATTERNS[id]) throw new Error(id + " has patterns and no paint"); return { points: 0, changed: 0, different: 0 }; }
  const random = old.MapTerrain.rng(4711), { GW, GH, OX, OY, grid } = world, found = { points: 0, changed: 0, different: 0 };
  const PX = { get(channel) { const a = this.grid[channel], i = this.i; return a[i] * this.w00 + a[i + 1] * this.w10 + a[i + GW] * this.w01 + a[i + GW + 1] * this.w11; },
    tint(color, amount) { if (amount <= 0) return; const t = amount > 1 ? 1 : amount; this.r += (color[0] - this.r) * t; this.g += (color[1] - this.g) * t; this.b += (color[2] - this.b) * t; }, scale(k) { this.r *= k; this.g *= k; this.b *= k; } };
  while (found.points < points) {
    const gx = random() * (GW - 1.001), gy = random() * (GH - 1.001), ix = gx | 0, iy = gy | 0, i = iy * GW + ix, fx = gx - ix, fy = gy - iy;
    if (!(grid.mask[i] > 0)) continue;
    const start = { x: OX + gx * 2, y: OY + gy * 2, r: grid.r[i], g: grid.g[i], b: grid.b[i], i, w00: (1 - fx) * (1 - fy), w10: fx * (1 - fy), w01: (1 - fx) * fy, w11: fx * fy, level: [1, 2, 4, 8][found.points % 4], light: 0, glowK: 1, grid, GW };
    const a = Object.assign(Object.create(PX), start), b = Object.assign(Object.create(PX), start), same = (p, q) => ["r", "g", "b", "light", "glowK"].every(k => Math.abs(p[k] - q[k]) < 1e-6);
    spec.paint(a, world); paintBy(old, id, look, b);
    found.points++;
    if (!same(a, start)) found.changed++;
    if (!same(a, b)) found.different++;
  }
  return found;
}

module.exports = { PATTERNS, lookOf, checkPaint, hexOf };
