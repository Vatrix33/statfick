/* The forge's ids (GM3 step 7, GM3-P27; Docs/Game/Arms.md, "How it works", step 7): forge-engine.js's grammars read and
   written. Each case is an id (or a spec to encode, or a rune's or masterwork's key): what decode makes of it (the spec,
   null, or what it threw), encode of that spec, whether it is a forged id, a placeholder's reading, a rune item's rune and
   a masterwork template's key. The ids: pieces the four generators make at each slot level (every grammar round-tripped),
   and the refusals and edges of each grammar made by hand. */
const SOURCES = ["scripts/forge-engine.js"];
const { attempt, short, seedOf, LEVELS } = require("../shared/forge-cases.cjs");

// Part tokens and ids by hand: a maker's code and a material's (weapon, armour, handle, stone or ink).
function codes(FE) {
  const m = id => FE.MAKERS[id].code;
  return {
    w: (maker, material) => m(maker) + FE.MATERIALS[material].code,
    a: (maker, material) => m(maker) + FE.ARMOR_MATERIALS[material].code,
    h: (maker, material) => m(maker) + FE.CASTER_HANDLES[material].code,
    s: (maker, stone, tier) => m(maker) + FE.STONES[stone].code + tier,
    i: (maker, ink) => m(maker) + FE.INKS[ink].code,
    r: (...runes) => runes.map(id => FE.RUNES[id].code).join(""),
  };
}

// The pieces the generators make: every weapon type, armour type and masterwork at the slot levels, the source alternating.
function generated(FE) {
  const ids = [];
  FE.WEAPON_IDS.forEach((type, t) => LEVELS.forEach((level, l) => {
    const source = (t + l) % 2 ? "loot" : "shop";
    ids.push(FE.encode(FE.generate({ type, level, source, runeFillChance: 0.6, random: short(seedOf("ids", type, level)) })));
  }));
  FE.ARMOR_IDS.forEach((type, t) => LEVELS.forEach((level, l) => {
    const source = (t + l) % 2 ? "loot" : "shop";
    ids.push(FE.encode(FE.generateArmor({ type, level, source, runeFillChance: 0.6, random: short(seedOf("ids", type, level)) })));
  }));
  FE.MASTERWORK_IDS.forEach((key, k) => [1, 200].forEach(level =>
    ids.push(FE.encode(FE.generateMasterwork({ key, level: level === 1 ? 1 + k : level, random: short(seedOf("ids", key, level)) })))));
  return ids;
}

// The refusals and edges, each grammar's.
function edges(FE) {
  const { w, a, h, s, i, r } = codes(FE);
  const sword = [w("roundtable", "steel"), w("roundtable", "iron"), w("roundtable", "oakwood")];
  const weapon = (parts = sword, tail = "s0", level = 50, type = "longsword") => `weapon-forged-${type}-${level}-${parts.join("-")}-${tail}`;
  const staff = [s("elven", "emerald", 2), h("church-of-talos", "elven-birch"), i("elven", "green-ink")];
  const caster = (parts = staff, level = 40, type = "staff") => `weapon-forged-${type}-${level}-${parts.join("-")}`;
  const mail = [a("dwarven", "damascus-steel"), a("dwarven", "wool"), a("dwarven", "steel")];
  const armor = (parts = mail, tail = "s1", level = 40, type = "chainmail") => `armor-forged-${type}-${level}-${parts.join("-")}-${tail}`;
  const plate = [a("hearthforge", "mythilium"), a("dwarven", "linen"), a("roundtable", "mythilium")];
  const godforged = (parts = plate, tail = "s1", level = 60) => `armor-masterwork-godforged-plate-${level}-${parts.join("-")}-${tail}`;
  const giant = [w("roundtable", "mythilium"), w("dwarven", "mythilium"), w("elven", "oakwood")];
  const giantslayer = (parts = giant, tail = "s2", level = 70, key = "giantslayer") => `weapon-masterwork-${key}-${level}-${parts.join("-")}-${tail}`;
  const cherubimParts = [w("church-of-talos", "exium"), w("roundtable", "exium"), w("dwarven", "oakwood")];
  const apex = [s("institute-of-magic", "diamond", 3), h("elven", "lifetree-branch"), i("hellmade", "white-ink")];
  const ids = [
    // Weapons: the plain piece, then each check.
    weapon(), weapon(undefined, "s0", 1), weapon(undefined, "s0", 200), weapon(undefined, "s0", 0), weapon(undefined, "s0", 201), weapon(undefined, "s0", "007"),
    weapon(undefined, "s0", 1000), weapon(undefined, "s0", -5), weapon(undefined, "s0", "05"),
    weapon([sword[0].replace("rt", "zz"), sword[1], sword[2]]), weapon([sword[0].replace("ste", "zzz"), sword[1], sword[2]]),
    weapon([w("roundtable", "exium"), sword[1], sword[2]]), weapon([w("roundtable", "mythilium"), sword[1], sword[2]]),
    weapon([sword[0], w("roundtable", "mythilium"), sword[2]]), weapon([sword[0], sword[1], w("roundtable", "mythilium")]),
    weapon([w("roundtable", "oakwood"), sword[1], sword[2]]), weapon([sword[0], sword[1], w("roundtable", "steel")]),
    weapon([sword[0], w("church-of-talos", "iron"), w("institute-of-magic", "oakwood")]), weapon([w("vampiric", "steel"), sword[1], sword[2]]),
    weapon([sword[0], sword[1], "x"]), weapon(["x", sword[1], sword[2]]), weapon(undefined, "s0", 50, "sword"),
    weapon([w("roundtable", "oakwood"), w("roundtable", "iron"), "x"], "s0", 50, "quarterstaff"),
    weapon([w("roundtable", "oakwood"), w("roundtable", "iron"), w("roundtable", "oakwood")], "s0", 50, "quarterstaff"),
    weapon(undefined, "s4"), weapon(undefined, "s3" + r("muscle", "heft", "precision")), weapon(undefined, "s1" + r("muscle", "heft")),
    weapon(undefined, "s2" + r("muscle", "brain")), weapon(undefined, "s2" + r("tarot", "cinder")), weapon(undefined, "s2" + r("precision", "muscle")),
    weapon(undefined, "s3" + r("empower", "cinder", "heart")), weapon(undefined, "s1zzz"), weapon(undefined, "s1mu"), weapon(undefined, "s2" + r("heft", "heft")),
    weapon(undefined, "s0").toUpperCase(), weapon(undefined, "s0") + "\n", " " + weapon(undefined, "s0"), weapon(undefined, "s0") + "-",
    "", "weapon-forged-", "weapon-forged-longsword", "weapon-iron-sword-meele", "weapon-forged-staffs-40-" + staff.join("-"),
    // Staffs and wands.
    caster(), caster(undefined, 1), caster(undefined, 200), caster(undefined, 0), caster(undefined, 201),
    caster([s("elven", "emerald", 0), staff[1], staff[2]]), caster([s("elven", "emerald", 4), staff[1], staff[2]]),
    caster([staff[0].replace("eme", "zzz"), staff[1], staff[2]]), caster([staff[0], staff[1].replace("bir", "zzz"), staff[2]]),
    caster([staff[0], staff[1], staff[2].replace("grn", "zzz")]), caster([s("dwarven", "emerald", 2), staff[1], staff[2]]),
    caster([s("abyss", "obsidian", 1), staff[1], staff[2]]), caster([s("institute-of-magic", "ruby", 3), staff[1], staff[2]]),
    caster([staff[0], h("abyss", "elven-birch"), staff[2]]), caster([staff[0], h("roundtable", "elven-birch"), staff[2]]),
    caster([staff[0], h("dwarven", "mythilium"), staff[2]]), caster([staff[0], staff[1], i("dwarven", "green-ink")]),
    caster([staff[0], staff[1], i("hearthforge", "dark-red-ink")]), caster([s("vampiric", "cinnabar", 3), staff[1], i("vampiric", "dark-red-ink")]),
    caster([s("elven", "ruby", 1), h("elven", "oakwood"), i("elven", "red-ink")], 30, "wand"), caster() + "-s0", caster([s("elven", "ruby", 1), staff[1], staff[2]]).replace("rub1", "rub"),
    // Armour.
    armor(), armor(undefined, "s0", 1), armor(undefined, "s0", 200), armor(undefined, "s0", 0), armor(undefined, "s0", 201),
    armor([a("elven", "damascus-steel"), mail[1], mail[2]]), armor([a("dwarven", "wool"), mail[1], mail[2]]),
    armor([a("dwarven", "mythilium"), mail[1], mail[2]]), armor([a("roundtable", "scrap-metal"), a("roundtable", "linen"), a("roundtable", "iron")], "s0", 20, "full-plate"),
    armor([a("outlaw", "rawhide"), a("outlaw", "linen"), a("outlaw", "driftwood")], "s0", 20, "leather-armor"),
    armor([a("vampiric", "shadowhide"), a("vampiric", "velvet"), a("vampiric", "iron")], "s0", 20, "leather-armor"),
    armor([a("hellmade", "steel"), a("hellmade", "linen"), a("hellmade", "oakwood")], "s0", 20, "buckler"),
    armor(undefined, "s3"), armor(undefined, "s2" + r("tarot", "cinder")), armor(undefined, "s2" + r("muscle", "brain")),
    armor(undefined, "s2" + r("tarot", "tarot")), armor(undefined, "s1" + r("tarot", "cinder")), armor(undefined, "s2" + r("heft", "muscle")),
    armor(undefined, "s1zzz"), armor(undefined, "s0", 40, "plate"), armor([mail[0].replace("dw", "zz"), mail[1], mail[2]]),
    armor([mail[0], a("dwarven", "steel-thread"), a("dwarven", "oakwood")]),
    // Armour masterworks.
    godforged(), godforged([a("hearthforge", "steel"), plate[1], plate[2]]), godforged([a("roundtable", "mythilium"), plate[1], plate[2]]),
    godforged([plate[0], a("outlaw", "linen"), plate[2]]), godforged([plate[0], a("vampiric", "linen"), plate[2]]), godforged([plate[0], a("elven", "linen"), plate[2]]),
    godforged([plate[0], a("dwarven", "steel"), plate[2]]), godforged([plate[0], a("dwarven", "mythilium"), plate[2]]), godforged(undefined, "s3"),
    godforged(undefined, "s2" + r("tarot", "night")), godforged(undefined, "s2" + r("heft", "heft")), godforged(undefined, "s1", 0), godforged(undefined, "s1", 201),
    `weapon-masterwork-godforged-plate-60-${plate.join("-")}-s1`, `armor-masterwork-giantslayer-70-${giant.join("-")}-s1`, `armor-masterwork-nothing-60-${plate.join("-")}-s1`,
    // Weapon masterworks.
    giantslayer(), giantslayer([w("dwarven", "mythilium"), giant[1], giant[2]]), giantslayer([w("roundtable", "steel"), giant[1], giant[2]]),
    giantslayer([giant[0], w("roundtable", "iron"), giant[2]]), giantslayer([giant[0], w("outlaw", "iron"), giant[2]]),
    giantslayer([giant[0], w("institute-of-magic", "iron"), giant[2]]), giantslayer([giant[0], w("roundtable", "exium"), giant[2]]),
    giantslayer([giant[0], giant[1], "x"]), giantslayer(undefined, "s3" + r("muscle", "heft", "cinder")), giantslayer(undefined, "s4"),
    giantslayer(undefined, "s2" + r("muscle", "brain")), giantslayer(undefined, "s1" + r("muscle", "heft")), giantslayer(undefined, "s2", 0),
    giantslayer(undefined, "s2", 201), giantslayer(undefined, "s2", 70, "giant"),
    giantslayer(cherubimParts, "s4", 90, "cherubim"), giantslayer(cherubimParts, "s4" + r("muscle", "heft", "precision", "tarot"), 90, "cherubim"),
    giantslayer(cherubimParts, "s3", 90, "cherubim"), giantslayer(cherubimParts, "s0", 90, "cherubim"),
    giantslayer([w("church-of-talos", "mythilium"), cherubimParts[1], cherubimParts[2]], "s4", 90, "cherubim"),
    giantslayer([w("church-of-talos", "exium"), w("roundtable", "mythilium"), cherubimParts[2]], "s4", 90, "cherubim"),
    giantslayer([w("abyss", "exium"), w("abyss", "exium"), w("abyss", "exium")], "s1", 30, "fletcher"),
    giantslayer([w("elven", "mythilium"), w("elven", "oakwood"), "x"], "s1", 30, "peace-and-balance"),
    giantslayer([w("elven", "mythilium"), w("elven", "oakwood"), w("elven", "oakwood")], "s1", 30, "peace-and-balance"),
    // Staffs' and wands' masterworks, in their grammar and in the weapons'.
    `weapon-masterwork-golden-apex-80-${apex.join("-")}`, `weapon-masterwork-golden-apex-80-${[s("elven", "diamond", 3), apex[1], apex[2]].join("-")}`,
    `weapon-masterwork-golden-apex-80-${[s("institute-of-magic", "ruby", 1), apex[1], apex[2]].join("-")}`,
    `weapon-masterwork-hellish-rebuke-80-${[s("hellmade", "ruby", 2), apex[1], apex[2]].join("-")}`,
    `weapon-masterwork-hellish-rebuke-80-${[s("hellmade", "aquamarine", 2), apex[1], apex[2]].join("-")}`,
    `weapon-masterwork-golden-apex-80-${[apex[0], h("abyss", "oakwood"), apex[2]].join("-")}`, `weapon-masterwork-golden-apex-0-${apex.join("-")}`,
    `weapon-masterwork-golden-apex-80-${giant.join("-")}-s0`, `weapon-masterwork-golden-apex-80-${giant.join("-")}-s3`,
    `weapon-masterwork-golden-apex-80-${giant.join("-")}-s4`, `weapon-masterwork-giantslayer-80-${apex.join("-")}`,
    // Not forged: artifacts at a level, catalogue items, near misses of each prefix.
    "artifact-amulet-of-the-guild-lv50", "artifact-amulet-of-the-guild-lv1", "weapon-masterwork", "armor-forged", "armor-masterwork-", "weapon-forgedlongsword",
    // Placeholders.
    "forge-weapon-1-longsword", "forge-weapon-2-longsword+greatsword~rare", "forge-weapon-longsword", "forge-armor-1-chainmail", "forge-armor-chainmail",
    "forge-armor-full-plate+splint-mail~epic", "forge-weapon-1-longsword~masterwork", "forge-weapon-1-longsword~exotic", "forge-weapon-1-longsword~bogus",
    "forge-weapon-2-staff@fire", "forge-weapon-2-staff+wand@ice", "forge-weapon-1-longsword@fire", "forge-weapon-2-staff@bogus", "forge-weapon-2-staff@basic",
    "forge-armor-robe@fire", "forge-weapon-2-staff~rare@holy", "forge-weapon-2-staff@holy~rare", "forge-weapon-3-longsword", "forge-weapon-1-sword",
    "forge-weapon-1-longsword+", "forge-weapon-1-", "forge-armor-chainmail+longsword", "forge-weapon-1-longsword+chainmail",
    // Rune items and masterwork templates.
    ...FE.RUNE_IDS.map(id => "rune-" + id), "rune-bogus", "rune-", "runes-muscle",
    ...FE.MASTERWORK_IDS.map(key => "masterwork-" + key), "masterwork-bogus", "masterwork-",
  ];
  return ids;
}

// Specs encoded directly: the level held to 1–200, the runes put in order, each grammar.
function encodings(FE) {
  const part = (shape, maker, material, tier) => tier ? { shape, maker, material, tier } : { shape, maker, material };
  const sword = [part("long-blade", "roundtable", "steel"), part("crossguard", "roundtable", "iron"), part("short-handle", "roundtable", "oakwood")];
  const spec = (level, runes = [], slots = 2) => ({ type: "longsword", level, parts: sword, slots, runes });
  return [
    spec(0), spec(250), spec(-3), spec(50, ["precision", "muscle"]), spec(50, ["empower", "tarot"]),
    { type: "quarterstaff", level: 30, parts: [part("staff-shaft", "elven", "oakwood"), part("reinforcement", "elven", "iron"), null], slots: 0, runes: [] },
    { type: "wand", level: 300, parts: [part("gem", "elven", "ruby", 3), part("wand-handle", "elven", "oakwood"), part("inscription", "elven", "red-ink")], slots: 0, runes: [] },
    { type: "chainmail", level: -1, parts: [part("plates", "dwarven", "steel"), part("lining", "dwarven", "wool"), part("fittings", "dwarven", "steel")], slots: 2, runes: ["cinder", "tarot"] },
    { type: "lance", masterwork: "cherubim", level: 90, parts: [part("spearhead", "church-of-talos", "exium"), part("pommel", "roundtable", "exium"), part("long-handle", "dwarven", "oakwood")], slots: 4, runes: ["tarot", "muscle"] },
    { type: "full-plate", masterwork: "godforged-plate", level: 500, parts: [part("plates", "hearthforge", "mythilium"), part("lining", "dwarven", "linen"), part("fittings", "roundtable", "mythilium")], slots: 1, runes: [] },
    { type: "staff", masterwork: "golden-apex", level: 0, parts: [part("jewel", "institute-of-magic", "diamond", 3), part("staff-handle", "elven", "lifetree-branch"), part("inscription", "hellmade", "white-ink")], slots: 0, runes: [] },
  ];
}

module.exports = {
  where: "node",
  sources: SOURCES,
  cases(old) {
    const FE = old.require("scripts/forge-engine.js");
    return [
      ...generated(FE).map(id => ({ id })), ...edges(FE).map(id => ({ id })), { id: null },
      ...encodings(FE).map(spec => ({ encode: spec })),
      ...[...FE.RUNE_IDS, "bogus"].map(rune => ({ runeItemId: rune })), ...[...FE.MASTERWORK_IDS.slice(0, 3), "bogus"].map(key => ({ masterworkTemplateId: key })),
    ];
  },
  run(input, old) {
    const FE = old.require("scripts/forge-engine.js");
    if ("encode" in input) return FE.encode(input.encode);
    if ("runeItemId" in input) return FE.runeItemId(input.runeItemId);
    if ("masterworkTemplateId" in input) return FE.masterworkTemplateId(input.masterworkTemplateId);
    const decoded = attempt(() => FE.decode(input.id));
    return {
      decoded, encoded: decoded && !decoded.throws ? FE.encode(decoded) : null, forged: FE.isForgedId(input.id), template: FE.templateSpec(input.id),
      rune: FE.runeOfItem(input.id), masterworkTemplate: FE.masterworkTemplateKey(input.id),
    };
  },
};
