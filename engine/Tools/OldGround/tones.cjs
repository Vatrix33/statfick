"use strict";
/* The tones of a region's ground (GM4 step B4): the old painter gives every cell a colour of its own; here each cover gets a
   few tones of its own, at most MOST in all, and a cell the nearest of its cover's. They are found by dividing: from one
   tone a cover, the group that is farthest off in all (its colours' squared distances from their mean) is parted in two along
   the way it spreads most, until there are MOST; then every colour goes to its nearest tone and the tones to their colours'
   means, a few times over. No random numbers: the same colours give the same tones. */
const MOST = 32, ROUNDS = 12;

// colours: [r, g, b, count] in whole steps of 0 to 255.
function measure(colours) {
  let n = 0, r = 0, g = 0, b = 0;
  for (const c of colours) { n += c[3]; r += c[0] * c[3]; g += c[1] * c[3]; b += c[2] * c[3]; }
  const mean = [r / n, g / n, b / n];
  let off = 0;
  for (const c of colours) off += ((c[0] - mean[0]) ** 2 + (c[1] - mean[1]) ** 2 + (c[2] - mean[2]) ** 2) * c[3];
  return { colours, n, mean, off };
}
function nearest(tones, c) {
  let best = 0, least = Infinity;
  for (let k = 0; k < tones.length; k++) { const d = (c[0] - tones[k][0]) ** 2 + (c[1] - tones[k][1]) ** 2 + (c[2] - tones[k][2]) ** 2; if (d < least) { least = d; best = k; } }
  return best;
}
// The direction a group spreads most in: the largest of its covariance's own directions, by repeated multiplying.
function spread({ colours, mean }) {
  const m = [[0, 0, 0], [0, 0, 0], [0, 0, 0]];
  for (const c of colours) { const d = [c[0] - mean[0], c[1] - mean[1], c[2] - mean[2]]; for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) m[i][j] += d[i] * d[j] * c[3]; }
  let v = [1, 1.01, 0.99];
  for (let k = 0; k < 40; k++) { const w = m.map(row => row[0] * v[0] + row[1] * v[1] + row[2] * v[2]), l = Math.sqrt(w[0] ** 2 + w[1] ** 2 + w[2] ** 2); if (!(l > 0)) return null; v = w.map(x => x / l); }
  return v;
}
function settle(colours, tones, rounds) {
  let groups = [];
  for (let k = 0; k < rounds; k++) {
    groups = tones.map(() => []);
    for (const c of colours) groups[nearest(tones, c)].push(c);
    groups = groups.filter(group => group.length).map(measure);
    tones = groups.map(group => group.mean);
  }
  return groups;
}
function part(group) {
  const v = spread(group);
  if (!v) return null;
  const at = c => (c[0] - group.mean[0]) * v[0] + (c[1] - group.mean[1]) * v[1] + (c[2] - group.mean[2]) * v[2];
  const low = group.colours.filter(c => at(c) < 0), high = group.colours.filter(c => at(c) >= 0);
  if (!low.length || !high.length) return null;
  const parts = settle(group.colours, [measure(low).mean, measure(high).mean], 6);
  return parts.length === 2 ? parts : null;
}

/** Tones for covers' colours: byCover, a list a cover of [r, g, b, count]; gives a list a cover of [r, g, b], whole steps, dark to light, no two alike. */
function tonesOf(byCover, most = MOST) {
  let groups = byCover.flatMap((colours, cover) => colours.length ? [Object.assign(measure(colours), { cover })] : []);
  if (groups.length > most) throw new Error(groups.length + " covers for " + most + " tones");
  while (groups.length < most) {
    const order = groups.map((group, k) => k).sort((a, b) => groups[b].off - groups[a].off || a - b);
    let done = false;
    for (const k of order) {
      const parts = groups[k].off > 0 && part(groups[k]);
      if (!parts) continue;
      groups.splice(k, 1, ...parts.map(p => Object.assign(p, { cover: groups[k].cover })));
      done = true;
      break;
    }
    if (!done) break;
  }
  const taken = new Set(["0,0,0"]);
  return byCover.map((colours, cover) => {
    const own = groups.filter(group => group.cover === cover).map(group => group.mean);
    if (!own.length) return [];
    const light = t => t[0] * 0.299 + t[1] * 0.587 + t[2] * 0.114;
    return settle(colours, own, ROUNDS).map(group => group.mean.map(Math.round)).sort((a, b) => light(a) - light(b)).map(tone => {
      // The picture's colours tell the tones apart, so two alike differ by a step of blue.
      while (taken.has(String(tone))) tone = [tone[0], tone[1], tone[2] < 255 ? tone[2] + 1 : 0];
      taken.add(String(tone));
      return tone;
    });
  });
}

module.exports = { MOST, tonesOf, nearest };
