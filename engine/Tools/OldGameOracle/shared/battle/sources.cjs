"use strict";
/* The old game's files a battle module's results depend on: the scripts load.cjs runs and the data they read, without
   the enemies' and classes' files (most scenes use none of them). For the modules that do:
     of(folder, ids)    the files of these enemies or classes        data(folder, id)    one of them, read
     creatures(ids)     these enemies' files and their classes'      called(spells)      the ids of the creatures these spells
                                                                                         summon (every spell's without a list) */
const fs = require("node:fs");
const path = require("node:path");
const DATA = ["spells", "races", "artifacts", "consumables", "key-items"];
module.exports = extra => ["settings", "world-region-data", "continent-shape", "continent-engine", "guild-information-engine", "world-engine",
  "encounter-engine", "guild-quest-engine", "shop-engine", "alchemy-data", "alchemy-engine", "forge-engine", "combat-engine", "combat-ai",
  "limitless-engine", "app", "combat"].map(name => "scripts/" + name + ".js").concat(DATA.map(name => "objects/" + name + ".json"), extra || []);

const OLD = path.resolve(__dirname, "../../../../../old-game"), folders = {};
const files = folder => folders[folder] ||= new Map(fs.readdirSync(path.join(OLD, folder)).filter(name => name.endsWith(".json")).sort()
  .map(name => [name, JSON.parse(fs.readFileSync(path.join(OLD, folder, name), "utf8"))]).filter(([, one]) => one.id).map(([name, one]) => [one.id, { file: folder + "/" + name, one }]));
const found = (folder, id) => { const entry = files(folder).get(id); if (!entry) throw new Error("no " + id + " in " + folder); return entry; };
module.exports.of = (folder, ids) => [...new Set(ids)].map(id => found(folder, id).file).sort();
module.exports.data = (folder, id) => found(folder, id).one;
module.exports.creatures = ids => [...module.exports.of("enemies", ids), ...module.exports.of("classes", ids.flatMap(id => Object.keys(found("enemies", id).one.classLevels || {})))];
module.exports.called = ids => [...new Set(JSON.parse(fs.readFileSync(path.join(OLD, "objects/spells.json"), "utf8")).filter(spell => !ids || ids.includes(spell.id))
  .flatMap(spell => spell.effects || []).filter(effect => effect.type === "summon-friendly").map(effect => effect.enemyId))];
