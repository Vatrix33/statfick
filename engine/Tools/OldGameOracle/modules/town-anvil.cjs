/* Reforging at the Blacksmith's and the Tailor's anvils as visits (shared/town/visit.cjs, old-game/scripts/reforge.js; GM6
   step A1): laying a piece on the anvil, choosing parts, paying; the piece replaced in the pack, where it is worn, among
   the favourites or on a companion; two copies of one piece; not enough coin; what may not lie there; how the anvil and the
   lists of pieces and parts read; then anvils at random. The Institute's and Hearth Home's anvils are the same code with
   their own rules (town-reforge), and the 15% Hearth Home gives comes with it (GM13). */
const goods = require("../shared/town/goods.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(),
  cases(old) {
    const kit = goods(old), { visit, shelves, FE } = kit, list = [], look = { do: "look" };
    const PLACE = ["alder-vale", "millhaven"], stock = shelves("anvil");
    const add = (name, hero, actions, rest = {}) => list.push(visit(name, { hero: { level: 20, purse: [0, 0, 9], ...hero }, place: PLACE, stock, ...rest, actions }));
    const at = shop => [{ do: "open", shop }, { do: "menu", to: "reforge" }], lay = (id, owner) => ({ do: "lay", id, ...(owner ? { owner } : {}) }), reforge = { do: "reforge" }, lift = { do: "lift" };
    const part = (index, option) => ({ do: "part", index, ...(option ? { maker: option.maker, material: option.material } : {}) });
    const by = (id, parts) => FE.reforge(id, [null, ...parts], FE.reforgeKind(FE.decode(id)) === "clothing" ? "tailor" : "smith").id;
    const { random } = kit.generator("anvil", "pieces"), make = type => kit.forged([type], 20, random);
    const sword = make("longsword"), axe = make("greataxe"), plate = make("full-plate"), robe = make("robe"), shield = make("buckler"), staff = make("staff"), mary = kit.masterwork("bloody-mary", 20);
    // Two parts of each that aren't the ones it has.
    const other = (id, index, which = 0) => FE.reforgeOptions(FE.decode(id), index).filter(option => option.maker !== FE.decode(id).parts[index].maker || option.material !== FE.decode(id).parts[index].material)[which];

    add("an empty anvil", { items: [sword, sword, axe, plate, robe, staff, mary, "consumable-tripwire"], equipment: { primaryHand: axe, offHand: axe } }, [...at("blacksmith"), look, reforge, part(1), lay(), look]);
    add("one part, then the other", { items: [sword] }, [...at("blacksmith"), lay(sword), look, part(1), look, part(1), look, part(1, other(sword, 1)), look, reforge, look, part(2, other(sword, 2)), reforge]);
    add("both parts at once", { items: [axe, plate], favourites: [axe] }, [...at("blacksmith"), lay(axe), part(1, other(axe, 1)), part(2, other(axe, 2)), look, reforge]);
    add("the part it has already", { items: [sword] }, [...at("blacksmith"), lay(sword), reforge, part(1, FE.decode(sword).parts[1]), look, reforge]);
    add("a part chosen, then another", { items: [plate] }, [...at("blacksmith"), lay(plate), part(1, other(plate, 1)), part(1, other(plate, 1, 3)), part(2, other(plate, 2, 2)), part(2, FE.decode(plate).parts[2]), look, reforge]);
    add("off the anvil again", { items: [sword, axe] }, [...at("blacksmith"), lay(sword), part(1, other(sword, 1)), lift, look, reforge, lay(axe), lay(sword), look]);
    add("the main part stays", { items: [sword] }, [...at("blacksmith"), lay(sword), part(0), look, part(0, other(sword, 1)), reforge]);
    add("a part that may not go there", { items: [sword] }, [...at("blacksmith"), lay(sword), part(1, { maker: "outlaw", material: "iron" }), part(2, { maker: "roundtable", material: "mythilium" }), reforge]);
    add("what the Blacksmith's anvil won't take", { items: [robe, staff, mary, plate, shield, "consumable-tripwire"] }, [...at("blacksmith"), lay(), look, lay(robe), lay(staff), lay(mary), lay(shield), look]);
    add("the Tailor's anvil", { items: [sword, robe, robe, staff, plate] }, [...at("tailor"), lay(), look, lay(sword), lay(robe), part(1), look, part(2, other(robe, 2)), look, reforge]);
    add("nothing an anvil takes", { items: [staff, sword] }, [...at("tailor"), lay(), look]);
    add("no anvil at the General Store", { items: [sword] }, [...at("general"), lay(), lay(sword), look]);
    // Both shops' anvils in one game: each is made at its first use and goes on hearing the other's clicks.
    const both = { items: [sword, robe] };
    add("the Tailor's anvil, then the Blacksmith's, then the Tailor's", both, [...at("tailor"), lay(), look, lay(robe), part(1, other(robe, 1)), reforge, ...at("blacksmith"), lay(), look, lay(sword), part(1, other(sword, 1)), reforge, ...at("tailor"), lay(), look, lay(by(robe, [other(robe, 1), null])), lay(by(sword, [other(sword, 1), null])), look]);
    add("the Blacksmith's anvil, then the Tailor's, then the Blacksmith's", both, [...at("blacksmith"), lay(sword), part(1, other(sword, 1)), reforge, ...at("tailor"), lay(robe), part(1, other(robe, 1)), reforge, ...at("blacksmith"), lay(), look, lay(by(sword, [other(sword, 1), null])), lay(by(robe, [other(robe, 1), null])), part(2, other(robe, 2)), look, reforge]);
    add("both anvils, the game opened again", both, [...at("tailor"), ...at("blacksmith"), { do: "close" }, { do: "load" }, ...at("tailor"), lay(), look, lay(robe), look]);
    // Coin: the price, a silver less.
    const price = FE.reforge(sword, [null, other(sword, 1), null], "smith").cost;
    add("exactly enough", { items: [sword], purse: [price] }, [...at("blacksmith"), lay(sword), part(1, other(sword, 1)), reforge]);
    add("a silver short", { items: [sword], purse: [price - 1] }, [...at("blacksmith"), lay(sword), part(1, other(sword, 1)), look, reforge, { do: "spend", silver: price }, reforge]);
    // Where the piece is.
    const once = (id, owner) => [...at("blacksmith"), lay(id, owner), part(1, other(id, 1)), reforge];
    add("worn", { items: [plate, sword], equipment: { armor: plate, primaryHand: sword } }, [...once(plate), look]);
    add("worn, a two-handed weapon", { items: [axe], equipment: { primaryHand: axe, offHand: axe } }, once(axe));
    add("one worn, one in the pack", { items: [sword, axe, sword], equipment: { primaryHand: sword } }, [...once(sword), look, lift, ...once(sword).slice(2)]);
    add("a copy in each hand", { items: [sword, sword], equipment: { primaryHand: sword, offHand: sword } }, [...once(sword), { do: "close" }, { do: "open", shop: "blacksmith" }, { do: "menu", to: "sell" }, look, { do: "sell", id: by(sword, [other(sword, 1), null]) }]);
    add("a copy in each hand and one in the pack", { items: [sword, sword, sword], equipment: { primaryHand: sword, offHand: sword } }, once(sword));
    add("two copies, both favourites", { items: [sword, sword], favourites: [axe, sword] }, [...once(sword), lift, ...once(sword).slice(2)]);
    add("into a piece that is there already", { items: [sword, by(sword, [other(sword, 1), null])], favourites: [sword, by(sword, [other(sword, 1), null])] }, once(sword));
    // A companion's.
    const Alda = { name: "Alda", level: 20, equipment: { primaryHand: sword, armor: plate, offHand: shield }, items: [sword, plate, shield, axe] };
    add("a companion's", { items: [axe] }, [...at("blacksmith"), lay(), look, lay(plate, "companion-1"), look, part(1, other(plate, 1)), reforge, look, lay(axe, "companion-1"), lay(sword, "companion-1"), part(2, other(sword, 2)), reforge], { companions: [Alda] });
    add("a companion's copy in each hand", {}, once(sword, "companion-1"), { companions: [{ name: "Alda", level: 20, equipment: { primaryHand: sword, offHand: sword }, items: [sword, sword] }] });
    add("a companion's two-handed weapon", {}, once(axe, "companion-1"), { companions: [{ name: "Alda", level: 20, equipment: { primaryHand: axe, offHand: axe }, items: [axe] }] });
    add("the same piece, the hero's and a companion's", { items: [sword], equipment: { primaryHand: sword } }, [...at("blacksmith"), lay(), look, ...once(sword, "companion-1").slice(2)], { companions: [Alda] });
    add("a companion's piece, the second companion", {}, once(plate, "companion-2"), { companions: [{ level: 5 }, { ...Alda, name: "Berta" }] });
    // Leaving with a piece on the anvil.
    add("sold from under the hammer", { items: [sword] }, [...at("blacksmith"), lay(sword), part(1, other(sword, 1)), { do: "menu", to: "sell" }, { do: "sell", id: sword }, { do: "menu", to: "reforge" }, look, reforge]);
    add("gone with a piece on the anvil", { items: [sword] }, [...at("blacksmith"), lay(sword), part(1, other(sword, 1)), { do: "go", region: "alder-vale", settlement: "willowford" }, reforge]);

    for (let round = 1; round <= 40; round++) {
      const name = "random-" + round, { random, int, pick, chance } = kit.generator("anvil", name), shop = pick(["blacksmith", "blacksmith", "tailor"]), types = shop === "tailor" ? kit.CLOTHES : [...kit.WEAPONS, ...kit.HEAVY];
      const some = () => Array.from({ length: int(2, 4) }, () => kit.forged(types, int(1, 100), random));
      const items = some(), theirs = some(), actions = at(shop), slot = id => kit.HEAVY.includes(FE.decode(id).type) && !kit.SHIELDS.includes(FE.decode(id).type) || kit.CLOTHES.includes(FE.decode(id).type) ? "armor" : "primaryHand";
      const wear = ids => { const worn = {}; for (const id of ids) if (!worn[slot(id)] && chance(0.6)) { worn[slot(id)] = id; if (FE.WEAPONS[FE.decode(id).type]?.handed === 2) worn.offHand = id; } return worn; };
      const equipment = wear(items), hers = wear(theirs);
      if (chance(0.4)) items.push(items[0]);
      for (let turn = int(2, 4); turn > 0; turn--) {
        const companion = Object.keys(hers).length && chance(0.4), id = companion ? pick(Object.values(hers)) : pick(items);
        actions.push(lay(id, companion ? "companion-1" : undefined));
        for (const index of [1, 2]) { const options = FE.reforgeOptions(FE.decode(id), index); if (options.length && chance(0.7)) actions.push(part(index, pick(options))); }
        actions.push(reforge);
        if (chance(0.3)) actions.push(look);
      }
      add(name, { level: int(1, 100), items, equipment, favourites: items.filter((id, at) => items.indexOf(id) === at && chance(0.3)), purse: [int(0, 99), int(0, 99), int(0, 12)] }, actions, { companions: [{ name: "Alda", level: int(1, 100), items: theirs, equipment: hers }] });
    }
    return list;
  },
  run: input => require("../shared/town/visit.cjs").play(input),
};
