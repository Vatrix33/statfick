"use strict";
// The old game's music-composer.js, with the port's one difference from it (the user's GM4-78, 2026-12-24;
// Docs/Audio.md, "The old themes' chords"): the pads' chords lie on the theme's own key. The old script lays a chord's
// tones on the C below the key, so in every theme that isn't in C its pads play a different key from everything else.
// The file in old-game/ stays as it is; every reference that plays the old composer reads it here, so the port is held to
// the old composer's own output with this one place put right. If that place ever reads differently, this stops.
const fs = require("fs");
const path = require("path");

const OLD = `        for (const pc of order) {
          let pitch = compiled.tonic - (compiled.tonic % 12) + octave * 12 + pc - 12;
          while (pitch <= last) pitch += 12;
`;
const NEW = `        for (const pc of order) {
          let pitch = compiled.tonic + octave * 12 + pc - 12;
          while (pitch <= last) pitch += 12;
`;

function read(scripts) {
  const file = path.join(scripts, "music-composer.js");
  const parts = fs.readFileSync(file, "utf8").split(OLD);
  if (parts.length !== 2)
    throw new Error(`${file}: the pads' chords are expected once as\n${OLD}and are there ${parts.length - 1} times; ` +
      "put old-composer.cjs right before making any reference again");
  return parts.join(NEW);
}

module.exports = { read };
