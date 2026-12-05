/* The staffs and wands as built items (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7): forge-engine.js's item()
   for caster ids, in the forms the port's tests make (shared/forge-cases.cjs). Per type: each stone by each maker of its
   jewel or gem (the tier cycling 1–3; all three tiers by the first maker), each handle by each handle maker, each ink by
   each inscription maker, the other parts the type's plain ones (short form: texts, price, own effects, the part's
   details); the plain piece whole at Levels 1, 100 and 200 and with a Vampiric jewel or gem; the five caster masterworks
   whole at Levels 1, 50, 100 and 200 and with other handles and inks. */
const SOURCES = ["scripts/forge-engine.js"];
const { itemOutput, short, seedOf, LEVELS } = require("../shared/forge-cases.cjs");

function cases(FE) {
  const list = [];
  const makes = role => Object.keys(FE.CASTER_MAKERS).filter(id => FE.CASTER_MAKERS[id].parts.includes(role));
  const id = (type, level, [main, handle, ink], prefix = "weapon-forged-" + type) =>
    `${prefix}-${level}-${FE.MAKERS[main.maker].code}${FE.STONES[main.material].code}${main.tier}-${FE.MAKERS[handle.maker].code}${FE.CASTER_HANDLES[handle.material].code}`
    + `-${FE.MAKERS[ink.maker].code}${FE.INKS[ink.material].code}`;
  let count = 0;
  const level = () => LEVELS[count++ % LEVELS.length];
  for (const type of FE.CASTER_IDS) {
    const role = FE.WEAPONS[type].caster;
    const plain = [
      { maker: makes(role)[0], material: Object.keys(FE.STONES)[0], tier: 1 },
      { maker: makes("handle")[0], material: Object.keys(FE.CASTER_HANDLES)[0] },
      { maker: makes("inscription")[0], material: Object.keys(FE.INKS)[0] },
    ];
    const with_ = (slot, part) => plain.map((p, index) => index === slot ? part : p);
    Object.keys(FE.STONES).forEach((stone, s) => makes(role).forEach((maker, m) => {
      const tiers = m === 0 ? [1, 2, 3] : [1 + (s + m) % 3];
      for (const tier of tiers) list.push({ id: id(type, level(), with_(0, { maker, material: stone, tier })), lean: "caster", slot: 0 });
    }));
    for (const handle of Object.keys(FE.CASTER_HANDLES)) for (const maker of makes("handle"))
      list.push({ id: id(type, level(), with_(1, { maker, material: handle })), lean: "caster", slot: 1 });
    for (const ink of Object.keys(FE.INKS)) for (const maker of makes("inscription"))
      list.push({ id: id(type, level(), with_(2, { maker, material: ink })), lean: "caster", slot: 2 });
    for (const at of [1, 100, 200]) list.push({ id: id(type, at, plain) });
    list.push({ id: id(type, 70, with_(0, { maker: "vampiric", material: "cinnabar", tier: 3 })) });
  }
  // The caster masterworks, as their generator makes them, then with other handles and inks.
  for (const key of FE.MASTERWORK_IDS.filter(key => FE.CASTER_IDS.includes(FE.MASTERWORKS[key].type))) {
    for (const at of [1, 50, 100, 200]) list.push({ id: FE.encode(FE.generateMasterwork({ key, level: at, random: short(seedOf("casters", key, at)) })) });
    const spec = FE.generateMasterwork({ key, level: 75, random: short(seedOf("casters", key)) });
    const parts = spec.parts.map(({ shape, ...part }) => part);
    list.push({ id: id(spec.type, 75, [parts[0], { maker: "dwarven", material: "star-metal" }, parts[2]], "weapon-masterwork-" + key) });
    list.push({ id: id(spec.type, 75, [{ ...parts[0], tier: 1 }, parts[1], { maker: "vampiric", material: "dark-red-ink" }], "weapon-masterwork-" + key) });
  }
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
