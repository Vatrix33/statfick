/* The masterworks as built items (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7): forge-engine.js's item() for
   masterwork ids and templates, whole, in the form the port's tests make (shared/forge-cases.cjs: the masterwork's own
   effects stay step 8's, GM3-P54). The 37 as their generator makes them at Levels 1, 50, 100, 150 and 200 (their fixed
   runes counted, never in the id); the 37 templates (masterwork-<key>); Cherubim's per-rune bonus with 0–4 runes; Exium
   and Mythilium on an Exotic's other parts; a rune of a fixed rune's group beside it (decode lets it). And the other
   templates: placeholders' items (forge-weapon-…, forge-armor-…) and the rune items (rune-<id>). */
const SOURCES = ["scripts/forge-engine.js"];
const { itemOutput, short, seedOf } = require("../shared/forge-cases.cjs");

function cases(FE) {
  const list = [];
  for (const key of FE.MASTERWORK_IDS) for (const level of [1, 50, 100, 150, 200])
    list.push({ id: FE.encode(FE.generateMasterwork({ key, level, random: short(seedOf("masterworks", key, level)) })) });
  for (const key of FE.MASTERWORK_IDS) list.push({ id: FE.masterworkTemplateId(key) });
  const token = (maker, material) => FE.MAKERS[maker].code + FE.MATERIALS[material].code;
  const runes = (...ids) => ids.map(id => FE.RUNES[id].code).join("");
  const cherubim = [token("church-of-talos", "exium"), token("roundtable", "exium"), token("dwarven", "oakwood")].join("-");
  for (const filled of [[], ["muscle"], ["muscle", "tarot"], ["muscle", "tarot", "heft"], ["muscle", "tarot", "heft", "precision"]])
    list.push({ id: `weapon-masterwork-cherubim-120-${cherubim}-s4${runes(...filled)}` });
  for (const [key, parts] of [
    ["fletcher", [["abyss", "exium"], ["abyss", "exium"], ["abyss", "exium"]]], ["fletcher", [["abyss", "exium"], ["roundtable", "iron"], ["dwarven", "oakwood"]]],
    ["winged-hussar", [["roundtable", "exium"], ["elven", "exium"], ["hellmade", "hellstone"]]], ["cherubim", [["church-of-talos", "exium"], ["boreal-bolt", "exium"], ["elven", "exium"]]],
    ["giantslayer", [["roundtable", "mythilium"], ["roundtable", "mythilium"], ["roundtable", "mythilium"]]],
  ]) list.push({ id: `weapon-masterwork-${key}-90-${parts.map(([maker, material]) => token(maker, material)).join("-")}-s${key === "cherubim" ? 4 : 1}` });
  // A rune of the group of a masterwork's fixed rune, beside it.
  for (const key of ["tidepiercer", "first-comet", "peace-and-balance", "kugelblitz", "avalanche"]) {
    const spec = FE.generateMasterwork({ key, level: 66, random: short(seedOf("masterworks", key, "rune")) });
    list.push({ id: FE.encode({ ...spec, slots: Math.max(1, spec.slots), runes: ["day"] }) });
  }
  // Armour pierce past 100 (Tidepiercer's 50 with Heft and Mythilium), held to 100.
  list.push({ id: "weapon-masterwork-tidepiercer-200-dwmyt-hmmyt-hmbir-s3mustarhef" });
  // The other templates: the placeholders' items and the rune items.
  for (const id of ["forge-weapon-1-longsword+rapier", "forge-weapon-2-greatsword+zweihander~epic", "forge-weapon-1-shortbow", "forge-weapon-2-staff@fire",
    "forge-weapon-1-wand+staff~rare@ice", "forge-weapon-1-longsword~exotic", "forge-armor-chainmail", "forge-armor-robe+coat~legendary", "forge-armor-tower-shield",
    "forge-weapon-1-longsword~masterwork", "forge-armor-1-robe"]) list.push({ id });
  for (const rune of FE.RUNE_IDS) list.push({ id: FE.runeItemId(rune) });
  return list;
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    return cases(old.require("scripts/forge-engine.js"));
  },
  run(input, old) {
    return itemOutput(old.require("scripts/forge-engine.js"), input);
  },
};
