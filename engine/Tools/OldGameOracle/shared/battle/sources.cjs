"use strict";
/* The old game's files a battle module's results depend on: the scripts load.cjs runs and the data they read, without
   the enemies' and classes' files (no scene of these modules uses one of them; steps A8 and A9's own modules will). */
const DATA = ["spells", "races", "artifacts", "consumables", "key-items"];
module.exports = extra => ["settings", "world-region-data", "continent-shape", "continent-engine", "guild-information-engine", "world-engine",
  "encounter-engine", "guild-quest-engine", "shop-engine", "alchemy-data", "alchemy-engine", "forge-engine", "combat-engine", "combat-ai",
  "limitless-engine", "app", "combat"].map(name => "scripts/" + name + ".js").concat(DATA.map(name => "objects/" + name + ".json"), extra || []);
