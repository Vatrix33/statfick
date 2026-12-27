/* The old game's clock (GM4 step A1; Docs/Game/World.md, "How it works", "A1";
   old-game/scripts/world-engine.js: day, time, lighting, realTimeMinutes, normalizeTimeSpeed):
     { part: "hour", hour }     each minute of an hour of the first day: the time's text at its first and last minute, and
                                the light: its label, darkness and warmth at each of the 60 minutes (one number when all
                                are alike)
     { part: "at", minutes }    the day, the time and the light at a moment: between two minutes, at the edges of dawn, dusk
                                and midnight, days later, and for moments out of range
     { part: "real", seconds, speed, travelling }   the game minutes that pass in real seconds at a time speed
     { part: "speed", value }   the time speed a value stands for */
const { SOURCES, load, number } = require("../shared/world-cases.cjs");

const alike = list => list.every(value => value === list[0]) ? list[0] : list;

module.exports = {
  where: "node",
  sources: SOURCES,
  cases() {
    const edges = [0, 299, 299.999, 300, 300.5, 330, 359, 359.99, 360, 480, 1079, 1079.999, 1080, 1080.25, 1140, 1199, 1199.999, 1200, 1439, 1439.5, 1439.999999, 1440, 1440.5, 1441];
    return [
      ...Array.from({ length: 24 }, (_, hour) => ({ part: "hour", hour })),
      ...[...edges, 2879.75, 2880, 14399, 14400 + 1110.3, 525600, 1e6 + 0.1, 1e9 - 0.5, 1e9, -1, -0.5, -60, -1440, -1441, "NaN", "Infinity", "-Infinity", null, "480"].map(minutes => ({ part: "at", minutes })),
      ...[0.5, 1, 1.5, 2].flatMap(speed => [0, 1 / 60, 0.016, 0.2, 0.25, 1, 41.7].flatMap(seconds => [false, true].map(travelling => ({ part: "real", seconds, speed, travelling })))),
      ...[[-1, 1, true], ["NaN", 1, true], ["Infinity", 1, true], [1, 3, true], [1, 0, false], [1, null, true], [1, "2", true], [2, 1, false], [1.999, 1, false]].map(([seconds, speed, travelling]) => ({ part: "real", seconds, speed, travelling })),
      ...[0.5, 1, 1.5, 2, 0, 3, -1, 0.75, "NaN", "1.5", null, true].map(value => ({ part: "speed", value })),
    ];
  },
  run(input, old) {
    const { W } = load(old);
    if (input.part === "hour") {
      const minutes = Array.from({ length: 60 }, (_, i) => input.hour * 60 + i), lights = minutes.map(W.lighting);
      minutes.forEach((minute, i) => { if (W.day(minute) !== 1 || W.time(minute) !== W.time(minutes[0]).slice(0, 3) + String(i).padStart(2, "0")) throw new Error("the time's text isn't the hour and the minute at " + minute); });
      return { first: W.time(minutes[0]), last: W.time(minutes[59]), label: alike(lights.map(light => light.label)), darkness: alike(lights.map(light => light.darkness)), warmth: alike(lights.map(light => light.warmth)) };
    }
    if (input.part === "at") { const minutes = number(input.minutes); return { day: W.day(minutes), time: W.time(minutes), light: W.lighting(minutes) }; }
    if (input.part === "real") return W.realTimeMinutes(number(input.seconds), number(input.speed), input.travelling);
    return W.normalizeTimeSpeed(number(input.value));
  },
};
