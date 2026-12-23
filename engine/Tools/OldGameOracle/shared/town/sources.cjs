"use strict";
/* The old game's files a town module's results depend on (GM6 step A1): the battle modules' (the scripts load.cjs runs and
   the data they read) and the towns' screens; a module adds the classes it wears and, for a region's own ingredients, the
   enemies. The scripts that only draw the map aren't among them. */
const fs = require("node:fs");
const path = require("node:path");
const SCREENS = ["map", "shop", "reforge", "apothecary", "companions"].map(name => "scripts/" + name + ".js");
module.exports = (extra = []) => require("../battle/sources.cjs")([...SCREENS, ...extra]);
module.exports.enemies = fs.readdirSync(path.resolve(__dirname, "../../../../../old-game/enemies")).filter(file => file.endsWith(".json")).sort().map(file => "enemies/" + file);
