/* Buying and selling at the Blacksmith, the Tailor and the General Store as visits (shared/town/visit.cjs; GM6 step A1):
   prices to the coin, what each shop takes, copies that are worn or favourites, "sell all" and its question, a Salesman and
   a Treasure Seeker, Bloody Mary for Blood Crystals, the carriage, time and levels passing with the shop open, saved shelves
   read again, how each window reads; then visits made at random. The shelves are given with a visit, so draws are only
   taken where the time or a reading fills them anew. Buying and selling at the Apothecary's is town-brewing's. */
const goods = require("../shared/town/goods.cjs");
module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["classes/Salesman.json", "classes/Vampire.json"]),
  cases(old) {
    const kit = goods(old), { SETTLEMENTS, visit, shelves, weapon, armour, masterwork, FE, artifacts, consumables, ingredients } = kit, list = [];
    const TOWN = ["alder-vale", "millhaven"], CASTLE = ["alder-vale", "alderkeep"], RAVENWATCH = ["duskpine-forest", "ravenwatch"];
    const add = (name, hero, actions, rest = {}) => {
      const place = rest.place || TOWN, castle = SETTLEMENTS.find(entry => entry.id === place[1])?.castle;
      list.push(visit(name, { hero: { level: 20, ...hero }, place, stock: shelves(name, { castle, ...(place === RAVENWATCH ? { offer: "bloody-mary" } : {}) }), ...rest, actions }));
    };
    const open = shop => ({ do: "open", shop }), menu = to => ({ do: "menu", to }), look = { do: "look" }, load = { do: "load" };
    const buy = pick => typeof pick === "string" ? { do: "buy", id: pick } : { do: "buy", pick }, sell = id => ({ do: "sell", id }), all = (id, no) => ({ do: "sell-all", id, ...(no ? { no } : {}) }), rest = no => ({ do: "sell-rest", ...(no ? { no } : {}) });
    const sword = weapon("longsword", 20), axe = weapon("greataxe", 20), staff = weapon("staff", 20), plate = armour("full-plate", 20), robe = armour("robe", 20), buckler = armour("buckler", 20), mary = masterwork("bloody-mary", 20);
    const SUPPLIES = "consumable-camping-supplies", TRIPWIRE = "consumable-tripwire", CRYSTAL = "key-item-blood-crystal", SEEKER = "artifact-treasure-seeker-artifact", ring = artifacts.find(item => item.rarity !== "masterwork").id;
    const general = [[SUPPLIES, 3], [TRIPWIRE, 1], ["consumable-smoke-trap", 2], ["consumable-spring-trap", 0], ["consumable-gravity-well", 4]];
    const WITH = { stock: { ...shelves("trade"), general } }, Salesman = { salesman: 1 };

    // Prices to the coin: Camping Supplies at 80 Silver, a Tripwire at 250.
    add("exactly enough", { purse: [80] }, [open("general"), look, buy(SUPPLIES), look, buy(SUPPLIES)], WITH);
    add("a silver short", { purse: [79] }, [open("general"), look, buy(SUPPLIES)], WITH);
    add("coins changed", { purse: [0, 0, 1] }, [open("general"), buy(SUPPLIES), buy(TRIPWIRE)], WITH);
    add("loose silver counts", { purse: [1000] }, [open("general"), buy(TRIPWIRE)], WITH);
    add("the last one", { purse: [0, 50] }, [open("general"), buy(TRIPWIRE), look, buy(TRIPWIRE), buy("consumable-spring-trap")], WITH);
    add("what isn't there", { purse: [0, 50] }, [open("general"), buy("consumable-frost-glyph"), buy(sword), buy("consumable-antidote")], WITH);
    add("all of one", { purse: [0, 50] }, [open("general"), buy(SUPPLIES), buy(SUPPLIES), buy(SUPPLIES), buy(SUPPLIES), { do: "favourite", id: SUPPLIES }, buy("consumable-smoke-trap")], WITH);
    add("the racks", { purse: [0, 0, 9] }, [open("blacksmith"), look, buy(0), buy(3), look], { place: CASTLE });
    add("the rails", { purse: [0, 0, 9] }, [open("tailor"), look, buy(0), buy(0), buy(1), look], { place: CASTLE });
    add("the shelves of a castle city", { purse: [0, 0, 9] }, [open("general"), look, buy(0), buy(0), buy(0), buy(7)], { place: CASTLE });
    // The Tailor's goods bought at the Blacksmith's and the other way round.
const [rack] = shelves("trade").blacksmith, [rail] = shelves("trade").tailor;
    add("another shop's goods", { purse: [0, 0, 9] }, [open("blacksmith"), buy(rail[0]), open("tailor"), buy(rack[0]), buy(rail[0]), open("general"), buy(rail[0])], WITH);

    // What each shop takes of one of everything.
    const rune = FE.runeItemId(Object.keys(FE.RUNES)[0]);
    const everything = [sword, axe, staff, weapon("wand", 20), plate, robe, buckler, mary, masterwork(FE.MASTERWORK_IDS.find(key => key !== "bloody-mary"), 20), ring, SEEKER, SEEKER + "-lv3", SUPPLIES, TRIPWIRE, "consumable-antidote", "consumable-toxic-vial", ingredients[0].id, CRYSTAL, rune, "consumable-archived-" + old.json("objects/spells.json")[0].id];
    for (const shop of ["blacksmith", "tailor", "general"]) add("what the " + shop + " takes", { items: everything }, [open(shop), menu("sell"), look, rest(), look]);
    for (const shop of ["blacksmith", "tailor", "general"]) add("each thing sold at the " + shop, { items: everything }, [open(shop), menu("sell"), ...everything.map(sell)]);
    add("nothing to sell", {}, [open("blacksmith"), menu("sell"), look, sell(sword), all(sword), rest()]);
    for (const [name, list] of [["artifacts", artifacts.map(item => item.id)], ["traps", kit.traps.map(item => item.id)]]) add("every one of the " + name, { items: list }, [open("general"), menu("sell"), rest()]);

    // Copies worn, favourites, the questions.
    const worn = { primaryHand: sword, armor: plate };
    add("the copy worn is kept", { equipment: worn, items: [sword, plate, axe] }, [open("blacksmith"), menu("sell"), look, sell(sword), all(plate), rest()]);
    add("a second copy goes", { equipment: worn, items: [sword, sword, sword, plate] }, [open("blacksmith"), menu("sell"), look, all(sword), sell(sword)]);
    add("a copy in each hand", { equipment: { primaryHand: sword, offHand: sword }, items: [sword, sword, sword] }, [open("blacksmith"), menu("sell"), all(sword), sell(sword)]);
    add("a two-handed weapon worn", { equipment: { primaryHand: axe, offHand: axe }, items: [axe, axe] }, [open("blacksmith"), menu("sell"), look, all(axe), sell(axe)]);
    add("two artifacts alike", { equipment: { artifact1: ring }, items: [ring, ring] }, [open("general"), menu("sell"), look, sell(ring), sell(ring)]);
    add("favourites stay", { items: [sword, axe, plate, axe], favourites: [axe] }, [open("blacksmith"), menu("sell"), look, rest(true), rest(), look, rest()]);
    add("a favourite sold on purpose", { items: [axe, axe, sword], favourites: [axe] }, [open("blacksmith"), menu("sell"), sell(axe), all(axe, true), all(axe), look]);
    add("a favourite's last copy sold, then bought again", { items: [SUPPLIES], favourites: [SUPPLIES], purse: [80] }, [open("general"), menu("sell"), sell(SUPPLIES), menu("buy"), buy(SUPPLIES), menu("sell"), look], WITH);
    add("the last of what the row showed", { items: [axe, sword] }, [open("blacksmith"), menu("sell"), sell(axe), look, sell(sword), look]);
    add("a companion's things aren't the hero's", { items: [axe] }, [open("blacksmith"), menu("sell"), look, sell(sword)], { companions: [{ level: 20, equipment: { primaryHand: sword }, items: [sword, sword] }] });
    add("buying in the selling menu", { items: [axe], purse: [0, 0, 9] }, [open("blacksmith"), menu("sell"), buy(axe), menu("buy"), sell(axe)]);

    // More for what is sold.
    const dear = [sword, axe, plate, SUPPLIES, "consumable-gravity-well", ring];
    add("a Salesman", { items: dear, classes: Salesman, sold: 200 }, [open("blacksmith"), menu("sell"), look, sell(sword), rest(), open("general"), menu("sell"), look, rest()]);
    for (const [name, artifact] of [["base", SEEKER], ["level 1", SEEKER + "-lv1"], ["level 100", SEEKER + "-lv100"]]) add("a Treasure Seeker, " + name, { items: [...dear, artifact], equipment: { artifact1: artifact } }, [open("blacksmith"), menu("sell"), rest(), open("general"), menu("sell"), look, rest()]);
    add("a Salesman with a Treasure Seeker, level 1", { items: [...dear, SEEKER + "-lv1"], equipment: { artifact2: SEEKER + "-lv1" }, classes: Salesman }, [open("general"), menu("sell"), look, rest(), open("blacksmith"), menu("sell"), rest()]);
    add("a companion's Treasure Seeker", { items: dear }, [open("blacksmith"), menu("sell"), look, rest()], { companions: [{ level: 20 }, { level: 20, equipment: { artifact1: SEEKER }, items: [SEEKER] }] });
    add("a Treasure Seeker doesn't lower what is paid", { items: [SEEKER, SEEKER], equipment: { artifact1: SEEKER }, purse: [0, 0, 3] }, [open("general"), buy(SUPPLIES), menu("sell"), sell(SEEKER)], WITH);
    add("two hundred sold", { items: Array(12).fill(SUPPLIES), sold: 195 }, [open("general"), menu("sell"), sell(SUPPLIES), sell(SUPPLIES), sell(SUPPLIES), sell(SUPPLIES), sell(SUPPLIES), sell(SUPPLIES)]);

    // Bloody Mary, traded for Blood Crystals at Ravenwatch alone.
    const crystals = count => Array(count).fill(CRYSTAL);
    add("Bloody Mary for five crystals", { items: crystals(5), purse: [0, 0, 9], favourites: [CRYSTAL] }, [open("blacksmith"), look, buy(0), look, buy(0)], { place: RAVENWATCH });
    add("Bloody Mary, a crystal over", { items: [sword, ...crystals(6)], favourites: [CRYSTAL] }, [open("blacksmith"), buy(0)], { place: RAVENWATCH });
    add("Bloody Mary, a crystal short", { items: crystals(4), purse: [0, 0, 99] }, [open("blacksmith"), look, buy(0)], { place: RAVENWATCH });
    add("Bloody Mary sold again", { items: [mary] }, [open("blacksmith"), menu("sell"), look, sell(mary)], { place: RAVENWATCH });

    // The carriage: 50,000 Silver, once.
    add("the carriage", { purse: [0, 0, 5] }, [open("general"), look, { do: "buy-carriage" }, look, { do: "buy-carriage" }]);
    add("the carriage, a silver short", { purse: [99, 99, 4] }, [open("general"), { do: "buy-carriage" }]);
    add("the carriage, owned", { purse: [0, 0, 9], carriage: true }, [open("general"), look, { do: "buy-carriage" }]);
    add("no carriage in the selling menu or at the Tailor's", { purse: [0, 0, 9] }, [open("general"), menu("sell"), { do: "buy-carriage" }, open("tailor"), { do: "buy-carriage" }]);

    // Time, levels, places and the save.
    add("the window ends with the shop open", { purse: [0, 0, 9] }, [open("general"), buy(0), { do: "wait", minutes: 119 }, { do: "wait", minutes: 1 }, look, buy(0)], WITH);
    add("the window ends with the shop closed", { purse: [0, 0, 9] }, [open("blacksmith"), buy(0), { do: "close" }, { do: "wait", minutes: 400 }, open("blacksmith")]);
    add("two windows later", { purse: [0, 0, 9] }, [open("tailor"), { do: "close" }, { do: "wait", minutes: 1440 }, open("tailor"), look], { minutes: 0 });
    add("a level up in between", { purse: [0, 0, 9] }, [open("blacksmith"), { do: "close" }, { do: "level", to: 40 }, open("blacksmith"), look, { do: "wait", minutes: 200 }]);
    add("each settlement has its own", { purse: [0, 0, 9] }, [open("general"), buy(0), { do: "close" }, { do: "go", region: "alder-vale", settlement: "willowford" }, open("general"), { do: "close" }, { do: "go", region: "alder-vale", settlement: "millhaven" }, open("general"), look], WITH);
    add("gone with the shop open", { purse: [0, 0, 9] }, [open("general"), { do: "go", region: "alder-vale", settlement: "willowford" }, buy(SUPPLIES), { do: "go", region: "alder-vale", settlement: null }, buy(SUPPLIES)], WITH);
    add("no shop in the country", { purse: [0, 0, 9] }, [open("general"), buy(SUPPLIES), { do: "look", at: "map" }], { place: ["alder-vale", null], stock: undefined });
    add("Nocturne Keep's shops are a vampire's", { purse: [0, 0, 9] }, [{ do: "look", at: "map" }, open("general")], { place: ["bloodstone-coast", "nocturne-keep"], stock: undefined });
    add("a vampire at Nocturne Keep", { purse: [0, 0, 9], classes: { vampire: 1 } }, [{ do: "look", at: "map" }, open("general"), look, buy(0)], { place: ["bloodstone-coast", "nocturne-keep"] });
    // The save, read again within the window: every shelf that isn't written makes the whole settlement's shelves anew.
    add("the save read again", { purse: [0, 0, 9] }, [open("general"), buy(TRIPWIRE), { do: "close" }, load, open("general"), look], WITH);
    add("the save read again, a castle city", { purse: [0, 0, 9] }, [open("blacksmith"), buy(0), { do: "close" }, load, open("blacksmith")], { place: CASTLE });

    // Visits at random: what is there bought and sold, by a hero with a mixed pack, some of it worn or a favourite.
    for (let at = 1; at <= 48; at++) {
      const name = "random-" + at, { random, int, pick, chance } = kit.generator("trade", name), level = int(1, 100), spot = pick(SETTLEMENTS.filter(entry => entry.id !== "nocturne-keep"));
      const items = Array.from({ length: int(4, 14) }, () => {
        const roll = random();
        return roll < 0.3 ? kit.forged(kit.WEAPONS, int(1, 100), random) : roll < 0.45 ? kit.forged(kit.HEAVY, int(1, 100), random) : roll < 0.6 ? kit.forged(kit.CLOTHES, int(1, 100), random) : roll < 0.7 ? kit.forged(FE.CASTER_IDS, int(1, 100), random)
          : roll < 0.8 ? pick(artifacts).id : roll < 0.95 ? pick(consumables).id : pick(ingredients).id;
      });
      if (chance(0.6)) items.push(items[0], items[0]);
      const held = items.find(id => FE.decode(id) && kit.WEAPONS.includes(FE.decode(id).type)), equipment = chance(0.7) && held ? { primaryHand: held, ...(FE.WEAPONS[FE.decode(held).type].handed === 2 ? { offHand: held } : {}) } : {};
      const actions = [], shops = ["blacksmith", "tailor", "general"];
      for (let round = int(2, 4); round > 0; round--) {
        actions.push(open(pick(shops)));
        for (let turn = int(1, 4); turn > 0; turn--) actions.push(buy(int(0, 8)));
        actions.push(menu("sell"), ...Array.from({ length: int(1, 3) }, () => chance(0.7) ? { do: "sell", pick: int(0, 9) } : { do: "sell-all", pick: int(0, 9), ...(chance(0.2) ? { no: true } : {}) }));
        if (chance(0.25)) actions.push(rest(chance(0.2)));
      }
      add(name, { level, race: pick(kit.playable), items, equipment, favourites: items.filter(() => chance(0.15)), purse: [int(0, 150), int(0, 120), int(0, 8)], classes: chance(0.3) ? Salesman : {} }, actions,
        { place: [spot.region, spot.id], stock: shelves(name, { castle: spot.castle, level, offer: spot.id === "ravenwatch" ? "bloody-mary" : null }), minutes: int(0, 3000) });
    }
    return list;
  },
  run: input => require("../shared/town/visit.cjs").play(input),
};
