"use strict";
/* What each draw of the old battle was for (GM7 step A1), over kit.cjs: every draw is named by the line of combat.js that asked for it,
   read from the call stack, so a scene says "miss, stun" beside 0.512, 0.07. The old game's code is unchanged.

     const asked = require("./asked.cjs");
     asked.watch();                  // after kit.ready(); from now on
     asked.names();                  // what was asked since the last look, in the draws' order

   What a creature is armed with as it arrives (the forge's draws, 20 to 60 for each) isn't asked of the scene: each of those is a
   half and isn't listed, so a summoned creature is always the same one, magic-casting's "creatures". */
const fs = require("node:fs");
const path = require("node:path");
const battle = require("./kit.cjs");
const LINES = fs.readFileSync(path.resolve(__dirname, "../../../../../old-game/scripts/combat.js"), "utf8").split("\n");

// By what the asking line says; the first that fits. A line nobody has named yet gives "? " and its function, which MagicReferenceTests refuses.
const NAMES = [
  [/spellMissChanceAgainst/, "miss"], [/"free-spell-chance"/, "echo bell"], [/countercast\.amount/, "countercast"], [/others\[Math\.floor/, "fork"],
  [/rules\.roll\(amount\) && !controlImmune/, "stun"], [/random\(\) \* 1000/, "death"], [/allies\[Math\.floor/, "which ally"],
  [/candidates\.length\)\]\] : \[\]/, "whose debuff"], [/debuffs\[Math\.floor/, "which debuff"], [/const spell = candidates\[/, "which spell"],
  [/effect\.stunChance && hp/, "stun"], [/interceptor\.chance/, "steps in"], [/rules\.roll\(hit\)/, "hit"], [/rules\.critRoll/, "critical"],
  [/sort\(\(\) => Math\.random/, "light"], [/consumableRetentionChance\)\) owned/, "kept"], [/rules\.roll\(retentionChance\)/, "kept"],
  [/const chosen = candidates\[/, "which creature"], [/const hero = \(pool/, "which hero"], [/chancePerLuck/, "luck"], [/maximum - minimum/, "how much"], [/effect\.chance, 0\)\)\) amount =/, "discipline"],
  [/effect\.chance, 0\)\)\) continue/, "bonus blow"],
];
// By the function that asked, where its lines look like others.
const FUNCTIONS = {
  rollSpellAbsorption: "impshield", redirectedTauntTarget: "taunt", tryRaceDeathSave: "death save", awardDefeatedEnemyExperience: "purse",
  rollEnemyArtifact: "loot", rollEquipmentDrop: "loot", applyArtifactWeaponHit: "artifact",
};

const FRAME = /at (?:(?:Object\.|Array\.|new )?([\w$.<>]+) )?\(?(?:.*\/)?([\w-]+\.js):(\d+):\d+\)?$/;
let asked = [];
function ask() {
  const frames = new Error().stack.split("\n").map(line => FRAME.exec(line.trim())).filter(Boolean).map(([, name, file, line]) => ({ name, file, line: Number(line) }));
  if (frames.some(frame => frame.name === "armEnemy" || frame.name === "forgeDrop")) return true;
  const at = frames.findIndex(frame => frame.file === "combat.js");
  if (at < 0) { asked.push("? " + (frames[0]?.name || "")); return false; }
  const line = LINES[frames[at].line - 1] || "", within = frames.slice(at).find(frame => frame.file === "combat.js" && frame.name)?.name || "";
  asked.push(FUNCTIONS[within] || NAMES.find(([pattern]) => pattern.test(line))?.[1] || "? " + within);
  return false;
}

function watch() {
  Error.stackTraceLimit = 40;
  battle.context.__ask = ask;
  battle.run("Error.stackTraceLimit = 40; Math.random = () => { if (__ask()) return 0.5; const value = __next.length ? __next.shift() : __source(); __draws.push(value); return value; };");
}

module.exports = { watch, names: () => asked.splice(0) };
