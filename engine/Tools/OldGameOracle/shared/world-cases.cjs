"use strict";
/* The world modules' shared helpers (GM4 step A1; Docs/Game/World.md, "How it works", "A1"), over the old game's pure
   world rules in Node: they are loaded in index.html's order, which matters (continent-engine.js reads the regions
   world-engine.js gives it). Random spreads come from mulberry32 with fixed seeds (sheet-cases.cjs), so
   the lists are the same on every run.

   Where the results are kept small, the form is one of these, read back by the port's tests (World/WorldOracle.cs):
     a run-length text   "a12bA3": the letter, then how often it stands there (nothing for once)
     a digest            the first 16 hex digits of the SHA-256 of the numbers as 8-byte little-endian doubles, −0 as 0
     a route             [points, km, minutes, digest of x0, y0, x1, y1 …], or null where the old planner finds no way
   Numbers are the old game's own doubles, none rounded. */
const crypto = require("node:crypto");
const { mulberry32 } = require("./sheet-cases.cjs");

const SOURCES = ["scripts/world-engine.js", "scripts/continent-engine.js", "scripts/continent-shape.js", "scripts/world-region-data.js"];

function load(old) {
  old.require("scripts/world-region-data.js");
  const Shape = old.require("scripts/continent-shape.js");
  const C = old.require("scripts/continent-engine.js");
  const W = old.require("scripts/world-engine.js");
  return { W, C, Shape };
}

const bytesDigest = (bytes, length = 16) => crypto.createHash("sha256").update(bytes).digest("hex").slice(0, length);
// The machine's doubles are little-endian on every platform the oracle runs on.
const digest = numbers => bytesDigest(Buffer.from(Float64Array.from(numbers, n => n + 0).buffer));
const pointsDigest = points => digest(points.flatMap(p => [p.x, p.y]));

// A list of letters as a run-length text.
function runs(letters) {
  let text = "";
  for (let i = 0; i < letters.length;) {
    let j = i + 1;
    while (j < letters.length && letters[j] === letters[i]) j++;
    text += letters[i] + (j - i > 1 ? j - i : "");
    i = j;
  }
  return text;
}
const letter = index => { if (index >= 26) throw new Error("more than 26 letters"); return String.fromCharCode(97 + index); };

// Values given as strings where JSON has no form for them (a case list goes through JSON).
const number = value => value === "NaN" ? NaN : value === "Infinity" ? Infinity : value === "-Infinity" ? -Infinity : value;

function generator(seed) {
  const random = mulberry32(seed);
  const between = (low, high, digits = 2) => Number((low + random() * (high - low)).toFixed(digits));
  const int = (low, high) => low + Math.floor(random() * (high - low + 1));
  const pick = list => list[Math.floor(random() * list.length)];
  return { random, between, int, pick, chance: p => random() < p };
}

// The 30 places (settlements, then sites, region by region in the old order) with their continent points.
const places = W => Object.values(W.regions).flatMap(region => [...region.settlements, ...(region.sites || [])]
  .map(place => ({ id: place.id, regionId: region.id, place, at: W.toContinent(region.id, place) })));

/* A route of the old planner, each search from an empty table of edge times. The planner keeps an edge's minutes per
   travel bonus and per pair of nodes, whichever way it met it first, so its answer could depend on what was planned before.
   `carriageRoad` is a field of the bonus nothing in the old game sets: below 0 it changes no number and gives the search a
   table of its own, so every edge is timed in the direction the search goes. */
let searches = 0;
function route(W, from, to, bonus, options = {}) {
  const own = typeof bonus === "object" ? bonus : { all: bonus };
  return W.continentRoute(from, to, { ...own, carriageRoad: -(++searches) }, options);
}
/* The carriage's repaired planner (W30, W34): the old one with the bound its speed needs, (7 + the flat bonus) × 2 km/h,
   in place of 7 + the flat bonus (+ the river's), which throws good roads away. `maxSpeed` is what the old code adds the
   bonuses to. */
const repairedSpeed = bonus => 14 + Math.max(0, bonus.all || 0) - Math.max(0, bonus.river || 0);
const repairedRoute = (W, from, to, bonus, options = {}) => route(W, from, to, bonus, { ...options, maxSpeed: repairedSpeed(bonus) });

const summary = (W, from, points, bonus = 0) => points.length
  ? [points.length, W.continentRouteDistance(from, points) / W.UNITS_PER_KM, W.continentRouteMinutes(from, points, bonus), pointsDigest(points)]
  : null;

const xy = p => [p.x, p.y];
const at = ([x, y]) => ({ x, y });

module.exports = { SOURCES, load, bytesDigest, digest, pointsDigest, runs, letter, number, generator, places, route, repairedRoute, repairedSpeed, summary, xy, at };
