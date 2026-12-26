/* The old game's runes (old-game/scripts/forge-engine.js, magic-tower.js; GM7 step A2). By the forge's rules alone: which of
   the 24 runes go beside what a piece holds already, on every kind of weapon and armour, staffs, masterworks with and
   without fixed runes; runes fitted one after another and taken out again, with the new piece's id, name, price and numbers
   each time, and what that costs. As visits (shared/town/tower.cjs): the magic circle of the Magic Tower and of the
   Institute of Magic, which of several equal pieces changes, what follows it (hands, favourites), its refusals and
   questions, how it reads, that nothing is done while an encounter waits, in a battle or on a journey; runes bought and
   sold; then circles and trades at random. "W 3" and the like in a name is the fault it shows, as the survey of the towers
   numbers them. How each rune's numbers come out on every type is forge-items-*'s. */
const goods = require("../shared/town/goods.cjs");
const { lean } = require("../shared/forge-cases.cjs");
const INSTITUTE = ["mirrormere-basin", "institute-of-magic"], CASTLE = ["mirrormere-basin", "lakespire"];

module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["scripts/magic-tower.js", "classes/Salesman.json"]),
  cases(old) {
    const kit = goods(old), { FE, visit, shelves, institute } = kit, list = [], { RUNE_IDS, RUNES } = FE;
    const rune = FE.runeItemId, half = () => 0.5;
    /** A piece with this many slots and these runes: a type or a masterwork's key. */
    const piece = (key, level, slots, runes = [], random = half) => {
      const spec = FE.MASTERWORKS[key] ? FE.generateMasterwork({ key, level, random }) : FE.WEAPONS[key] ? FE.generate({ type: key, level, random, source: "loot" }) : FE.generateArmor({ type: key, level, random, source: "loot" });
      return FE.encode({ ...spec, slots, runes });
    };
    const FORGED = [...FE.REGULAR_IDS, ...FE.ARMOR_IDS], CASTERS = FE.CASTER_IDS, WORKS = [...FE.MASTERWORK_IDS, ...FE.EXOTIC_IDS.filter(key => !FE.MASTERWORK_IDS.includes(key))];
    const most = key => FE.MASTERWORKS[key]?.fixedSlots ?? (FE.WEAPONS[FE.MASTERWORKS[key]?.type || key] ? CASTERS.includes(FE.MASTERWORKS[key]?.type || key) ? 0 : 3 : 2);
    const FIXED = WORKS.filter(key => FE.MASTERWORKS[key].fixedRunes);

    /* ---------- Which rune goes beside which ---------- */
    const beside = (name, id) => list.push({ name: "beside: " + name, beside: id });
    for (const key of [...FORGED, ...CASTERS]) beside(key + ", its slots empty", piece(key, 60, most(key)));
    for (const key of ["longsword", "full-plate", "robe", "tower-shield"]) for (const own of RUNE_IDS) beside(key + " with " + own, piece(key, 60, most(key), [own]));
    for (const own of [["muscle", "cinder"], ["heft", "precision"], ["day", "empower"], ["wit", "vital-hit"]]) beside("longsword with " + own.join(", "), piece("longsword", 60, 3, own));
    for (const [key, own, slots] of [["longsword", [], 0], ["full-plate", [], 0], ["longsword", ["heft"], 1], ["full-plate", ["cinder"], 1], ["longsword", ["muscle", "cinder", "heft"], 3], ["full-plate", ["cinder", "day"], 2]]) beside(key + " with every slot filled, " + slots, piece(key, 60, slots, own));
    for (const key of WORKS) beside(key + (FIXED.includes(key) ? " (W 13: its fixed rune counts, in no slot)" : ""), piece(key, 60, most(key)));
    for (const key of FIXED) beside(key + " with heft (W 13)", piece(key, 60, most(key), ["heft"]));
    for (const own of [["muscle"], ["muscle", "tarot"], ["muscle", "tarot", "heft"], ["muscle", "tarot", "heft", "precision"]]) beside("cherubim with " + own.join(", "), piece("cherubim", 60, 4, own));

    /* ---------- Fitted, and taken out again ---------- */
    const fit = (name, id, runes) => list.push({ name: "fit: " + name, fit: id, runes });
    for (const key of [...FORGED, ...WORKS.filter(key => most(key))]) for (let round = 1; round <= (FE.MASTERWORKS[key] && key !== "cherubim" ? 2 : 3); round++) {
      const { random, int, pick } = kit.generator("fit", key, round), runes = [], slots = FE.MASTERWORKS[key]?.fixedSlots ?? int(Math.min(round, most(key)), most(key));
      let id = piece(key, int(1, 100), slots, [], random);
      const bare = id;
      for (let left = Math.min(round === 3 ? 4 : round, slots); left > 0; left--) {
        const next = pick(RUNE_IDS.filter(own => !FE.runeConflict(FE.decode(id), own)));
        runes.push(next); id = FE.withRune(id, next);
      }
      fit(key + "-" + round, bare, runes);
    }
    const orders = ([one, two, three]) => [[one, two, three], [one, three, two], [two, one, three], [two, three, one], [three, one, two], [three, two, one]];
    for (const runes of orders(["muscle", "cinder", "heft"])) fit("in every order (W 14), " + runes.join(", "), piece("longsword", 85, 3), runes);
    for (const runes of [["day", "cinder"], ["cinder", "day"]]) fit("in every order, two elements on armour, " + runes.join(", "), piece("chainmail", 85, 2), runes);
    fit("a second of a kind", piece("longsword", 85, 3), ["cinder", "day", "heft"]); fit("the same twice", piece("chainmail", 85, 2), ["cinder", "cinder", "muscle", "wit"]);
    fit("more than its slots", piece("mace", 85, 1), ["heft", "empower"]); fit("a rune nobody knows", piece("mace", 85, 1), ["nothing", "heft"]);
    for (const id of [piece("staff", 85, 0), kit.artifacts[0].id, kit.consumables[0].id, rune("heft"), "natural-weapon-beast-claws", FE.masterworkTemplateId("giantslayer"), "weapon-forged-longsword", ""]) fit("into what takes none, " + (id || "nothing"), id, ["heft"]);
    for (const [name, id, own] of [["not in it", piece("longsword", 85, 3, ["cinder"]), "heft"], ["a fixed one", piece("tidepiercer", 85, 3, ["heft"]), "humidity"], ["one of three", piece("longsword", 85, 3, ["cinder", "heft", "muscle"]), "cinder"], ["from no piece", rune("heft"), "heft"]]) list.push({ name: "taken out: " + name, take: id, rune: own });

    /* ---------- The magic circle ---------- */
    const shop = shelves("runes", { castle: true, level: 85 }), school = institute("runes", { level: 85 });
    const add = (name, hero, actions, { at = CASTLE, ...rest } = {}) => list.push(visit(name, { hero: { level: 85, purse: [0, 0, 20], ...hero }, place: at, stock: at === INSTITUTE ? school : shop, ...rest, actions }));
    const both = (name, hero, actions, rest) => { add(name, hero, actions, rest); add(name + ", at the Institute", hero, [{ ...actions[0], shop: "institute" }, ...actions.slice(1)], { ...rest, at: INSTITUTE }); };
    const look = { do: "look" }, open = { do: "open", shop: "tower" }, menu = to => ({ do: "menu", to }), circle = [open, menu("fitting")];
    const choose = id => ({ do: "choose", ...(id ? { id } : {}) }), slot = index => ({ do: "slot", index }), place = (id, at = 0) => ({ do: "place", id, slot: at }), fitted = { do: "fit" }, remove = no => ({ do: "remove", ...(no ? { no } : {}) });
    const sword = piece("longsword", 85, 3), axe = piece("greataxe", 85, 3), plate = piece("full-plate", 85, 2), robe = piece("robe", 85, 1), shield = piece("buckler", 85, 2), plain = piece("mace", 85, 0), wand = piece("wand", 85, 0);
    const spear = piece("tidepiercer", 85, 3), lance = piece("cherubim", 85, 4), withRunes = (id, ...runes) => runes.reduce((own, next) => FE.withRune(own, next), id);
    const pack = (...runes) => runes.map(rune);

    both("the circle, step by step", { items: [sword, plate, wand, ...pack("cinder", "heft", "heft", "day")], equipment: { primaryHand: sword } },
      [...circle, look, choose(), look, { do: "point", id: sword }, choose(sword), look, slot(0), look, place("cinder"), look, place("heft", 1), look, fitted, look, choose(), look]);
    add("what can lie in the circle", { items: [sword, sword, withRunes(plate, "still"), robe, plain, wand, spear, lance, piece("staff-of-the-guild", 85, 0), piece("doctors-orders", 85, 1), kit.artifacts[0].id, "consumable-antidote", rune("heft"), "weapon-forged-nothing"], equipment: { armor: withRunes(plate, "still"), primaryHand: sword } },
      [...circle, choose(), look, choose(wand), choose(plain), choose(rune("heft")), { do: "point", id: withRunes(plate, "still") }, { do: "point", id: spear }, look]);
    add("nothing with a slot", { items: [plain, wand] }, [...circle, choose(), look]);
    add("what a companion wears isn't there", { items: [robe] }, [...circle, choose(), look, choose(sword)], { companions: [{ level: 85, equipment: { primaryHand: sword }, items: [sword] }] });
    add("the middle clicked twice", { items: [sword] }, [...circle, choose(), { do: "choose" }, look, choose(sword), slot(1), slot(1), look]);
    // Which runes are offered beside those that are there: the reasons are never shown.
    add("W 13: a fixed rune counts and isn't shown", { items: [spear, ...pack("cinder", "still", "humidity", "heft", "muscle")] }, [...circle, choose(spear), look, slot(0), look, { do: "place", id: "cinder" }, { do: "place", id: "heft" }, slot(1), look]);
    add("W 13: an element placed, the others gone from a weapon's list", { items: [sword, ...pack("cinder", "still", "day", "heft", "muscle", "wit")] }, [...circle, choose(sword), slot(0), look, { do: "place", id: "cinder" }, slot(1), look, place("muscle", 1), slot(2), look]);
    add("two elements side by side on armour", { items: [plate, ...pack("cinder", "cinder", "day", "muscle", "wit")] }, [...circle, choose(plate), place("cinder"), slot(1), look, place("day", 1), look, fitted]);
    add("two of one rune, one used", { items: [axe, plate, ...pack("heft", "heft")] }, [...circle, choose(plate), place("heft"), slot(1), look, fitted, choose(axe), slot(0), look, place("heft"), fitted, look]);
    both("no rune that fits", { items: [plate, sword] }, [...circle, choose(plate), slot(0), look]);
    add("W 14: placed in the third slot, fitted in the first", { items: [sword, ...pack("empower", "muscle")] }, [...circle, choose(sword), place("empower", 2), look, fitted, choose(withRunes(sword, "empower")), look, place("muscle", 1), fitted, choose(withRunes(sword, "empower", "muscle")), look]);
    add("a placed rune taken back", { items: [sword, ...pack("cinder", "heft")] }, [...circle, choose(sword), place("cinder"), slot(0), look, fitted, place("heft"), place("cinder", 1), slot(0), look, fitted]);
    add("another piece instead, the runes placed are free again", { items: [sword, axe, ...pack("cinder")] }, [...circle, choose(sword), place("cinder"), choose(axe), look, place("cinder"), fitted]);
    add("another menu keeps the circle, closing empties it", { items: [sword, ...pack("cinder")] }, [...circle, choose(sword), place("cinder"), menu("runes"), menu("fitting"), look, { do: "close" }, ...circle, look]);
    add("W 12: a placed rune sold under the circle", { items: [sword, ...pack("heft", "cinder")] }, [...circle, choose(sword), place("heft"), place("cinder", 1), menu("sell"), look, { do: "sell", id: rune("heft") }, menu("fitting"), look, fitted, slot(0), look, fitted]);
    add("fit with nothing placed, remove with nothing fitted", { items: [sword, ...pack("heft")] }, [...circle, fitted, remove(), choose(sword), fitted, remove()]);
    add("four runes into Cherubim at once", { items: [lance, ...pack("day", "heft", "precision", "wit", "empower")], purse: [0, 0, 2] }, [...circle, choose(lance), look, place("day"), place("heft", 1), place("precision", 2), place("wit", 3), look, fitted, remove(), choose(withRunes(lance, "day", "heft", "precision", "wit")), remove()]);

    // Coin: a rare rune 3,000 Silver, an epic one 4,500; removal twelve times that; a fifth less at the Institute.
    for (const [at, place_, share] of [["the Tower", CASTLE, 1], ["the Institute", INSTITUTE, 0.8]]) {
      const start = [{ do: "open", shop: at === "the Tower" ? "tower" : "institute" }, menu("fitting")], runes = withRunes(sword, "cinder", "heft"), night = withRunes(plate, "night");
      add("exactly enough to fit, " + at, { items: [sword, ...pack("cinder")], purse: [3000 * share] }, [...start, choose(sword), place("cinder"), look, fitted], { at: place_ });
      add("a silver short to fit, " + at, { items: [sword, ...pack("cinder", "day")], purse: [3000 * share - 1] }, [...start, choose(sword), place("cinder"), look, fitted, { do: "spend", silver: 4500 * share - 1 }, fitted], { at: place_ });
      add("an epic and two rare runes, " + at, { items: [sword, ...pack("night", "heft", "wit")], purse: [0, 0, 5] }, [...start, choose(sword), place("night"), place("heft", 1), place("wit", 2), look, fitted], { at: place_ });
      add("exactly enough to take out, " + at, { items: [runes], purse: [72000 * share] }, [...start, choose(runes), look, remove()], { at: place_ });
      add("a silver short to take out, " + at, { items: [runes], purse: [72000 * share - 1] }, [...start, choose(runes), look, remove(), { do: "spend", silver: 72000 * share }, remove(), look], { at: place_ });
      add("an epic rune taken out, " + at, { items: [night], purse: [0, 0, 6] }, [...start, choose(night), look, remove()], { at: place_ });
    }
    add("W 7: two prices for one fitting at the Institute", { items: [sword, ...pack("day")] }, [{ do: "open", shop: "institute" }, menu("fitting"), choose(sword), slot(0), look, { do: "place", id: "day" }, look, fitted], { at: INSTITUTE });
    add("W 9: the Institute sends for runes to a menu it hasn't", { items: [sword] }, [{ do: "open", shop: "institute" }, menu("runes"), menu("sell"), menu("fitting"), choose(sword), slot(0), look, { do: "buy-rune", id: "heft" }, { do: "sell", id: rune("heft") }], { at: INSTITUTE });

    // Which copy changes, and what follows it.
    const one = (id, own = "heft") => [...circle, choose(id), place(own), fitted];
    add("W 3: one rune, a copy in each hand", { items: [sword, sword, ...pack("cinder", "cinder")], equipment: { primaryHand: sword, offHand: sword } }, [...one(sword, "cinder"), choose(), look, choose(sword), place("cinder"), fitted, choose(), look]);
    add("W 3: a rune out, a copy in each hand", { items: Array(2).fill(withRunes(sword, "cinder")), equipment: { primaryHand: withRunes(sword, "cinder"), offHand: withRunes(sword, "cinder") } }, [...circle, choose(withRunes(sword, "cinder")), remove(), look]);
    add("a copy in each hand and one in the pack", { items: [sword, axe, sword, sword, ...pack("heft")], equipment: { primaryHand: sword, offHand: sword } }, one(sword));
    add("one worn, one in the pack", { items: [sword, axe, sword, ...pack("heft", "heft")], equipment: { primaryHand: sword } }, [...one(sword), ...one(sword).slice(2)]);
    add("one in the off hand, one in the pack", { items: [axe, sword, sword, ...pack("heft")], equipment: { offHand: sword } }, one(sword));
    add("three spare copies", { items: [sword, sword, axe, sword, ...pack("heft")] }, one(sword));
    add("a two-handed weapon worn", { items: [axe, ...pack("heft")], equipment: { primaryHand: axe, offHand: axe } }, one(axe));
    add("a two-handed weapon worn, another in the pack", { items: [axe, axe, ...pack("heft")], equipment: { primaryHand: axe, offHand: axe } }, one(axe));
    add("armour and shield worn", { items: [plate, shield, ...pack("heft", "wit")], equipment: { armor: plate, offHand: shield } }, [...one(plate), ...one(shield, "wit").slice(2)]);
    add("into a piece that is there already", { items: [sword, withRunes(sword, "heft"), ...pack("heft")], equipment: { primaryHand: withRunes(sword, "heft"), offHand: sword } }, [...one(sword), choose(), look]);
    add("out of a piece that is there without", { items: [withRunes(sword, "heft"), sword], equipment: { primaryHand: withRunes(sword, "heft") } }, [...circle, choose(withRunes(sword, "heft")), remove(), look]);
    add("a companion wears the same", { items: [sword, ...pack("heft")], equipment: { primaryHand: sword } }, one(sword), { companions: [{ level: 85, equipment: { primaryHand: sword }, items: [sword] }] });
    add("a favourite piece keeps its star", { items: [sword, ...pack("heft")], favourites: [axe, sword] }, one(sword));
    add("a favourite piece with a second copy, both have it", { items: [sword, sword, ...pack("heft")], favourites: [sword] }, one(sword));
    add("a favourite piece into one that has a star", { items: [sword, withRunes(sword, "heft"), ...pack("heft")], favourites: [withRunes(sword, "heft"), sword] }, one(sword));
    add("a favourite piece, its rune taken out", { items: [withRunes(sword, "heft")], favourites: [withRunes(sword, "heft")] }, [...circle, choose(withRunes(sword, "heft")), remove()]);
    add("W 11: the last of a favourite rune fitted, nothing asked, its star stays", { items: [sword, ...pack("heft")], favourites: [rune("heft")] }, [...circle, choose(sword), slot(0), look, { do: "place", id: "heft" }, fitted, menu("sell"), look, menu("runes"), { do: "buy-rune", id: "heft" }, menu("sell"), look]);

    // Taking out: all at once, with a question.
    add("W 26: one rune taken out, all 1 runes", { items: [withRunes(sword, "heft")] }, [...circle, choose(withRunes(sword, "heft")), look, remove(true), look, remove(), look]);
    add("three runes taken out, then one put back", { items: [axe, withRunes(sword, "muscle", "cinder", "heft")], equipment: { primaryHand: withRunes(sword, "muscle", "cinder", "heft") } }, [...circle, choose(withRunes(sword, "muscle", "cinder", "heft")), slot(0), remove(), look, place("cinder", 1), fitted]);
    add("a fixed rune stays when the others are taken out", { items: [withRunes(spear, "heft", "wit"), ...pack("humidity", "cinder", "muscle")] }, [...circle, choose(withRunes(spear, "heft", "wit")), { do: "point", id: withRunes(spear, "heft", "wit") }, look, slot(0), look, remove(), slot(0), look, { do: "place", id: "humidity" }, { do: "place", id: "cinder" }, { do: "point", id: spear }]);
    add("a rune placed beside a fitted one, then all taken out", { items: [withRunes(sword, "cinder"), ...pack("heft")] }, [...circle, choose(withRunes(sword, "cinder")), place("heft"), look, remove(), look, fitted]);
    const go = settlement => ({ do: "go", region: "alder-vale", settlement });
    add("gone with a piece in the circle", { items: [sword, ...pack("heft")] }, [...circle, choose(sword), place("heft"), go("millhaven"), fitted, go("alderkeep"), fitted, look, ...circle, look]);
    add("gone with a runed piece in the circle", { items: [piece("longsword", 85, 3, ["heft"])] }, [...circle, choose(piece("longsword", 85, 3, ["heft"])), go("millhaven"), remove(), go("alderkeep"), remove(), look]);

    // Shut (blocked), the window left open: runes are still placed, nothing is fitted, taken out, bought or sold.
    const busy = by => ({ do: "busy", ...(by ? { by } : {}) }), runed = withRunes(sword, "heft"), twice = withRunes(sword, "cinder", "heft");
    for (const [name, by] of [["an encounter waits", "encounter"], ["a battle is fought", "battle"], ["on a journey", "journey"]]) for (const at of [CASTLE, INSTITUTE]) {
      const trade = at === CASTLE ? [menu("runes"), { do: "buy-rune", id: "wit" }, menu("sell"), { do: "sell", id: rune("day") }, { do: "sell-all", id: rune("day") }, { do: "sell-rest" }, menu("fitting")] : [];
      add("nothing done while " + name + (at === CASTLE ? "" : ", at the Institute"), { items: [runed, ...pack("cinder", "day", "day")] }, [{ do: "open", shop: at === CASTLE ? "tower" : "institute" }, menu("fitting"), choose(runed), busy(by), place("cinder"), fitted, remove(), look, ...trade, busy(), fitted, choose(twice), remove()], { at });
    }

    /* ---------- Buying and selling runes ---------- */
    const buy = id => ({ do: "buy-rune", id }), sell = id => ({ do: "sell", id: rune(id) }), all = (id, no) => ({ do: "sell-all", id: rune(id), ...(no ? { no } : {}) }), rest = no => ({ do: "sell-rest", ...(no ? { no } : {}) });
    const runes = [open, menu("runes")], selling = [open, menu("sell")];
    add("every rune bought", { purse: [0, 0, 40] }, [...runes, look, ...RUNE_IDS.map(buy), look]);
    add("exactly enough for a rune", { purse: [0, 120] }, [...runes, buy("heft"), look, buy("heft")]);
    add("a silver short for a rune", { purse: [99, 119] }, [...runes, look, buy("heft"), buy("nothing"), { do: "spend", silver: 17999 }, buy("heft"), buy("day")]);
    add("a rune's details", { items: pack("day") }, [...runes, { do: "point", id: rune("day") }, look, { do: "point", id: rune("vital-hit") }, menu("sell"), { do: "point", id: rune("day") }]);
    add("every rune sold", { items: pack(...RUNE_IDS), sold: 200 }, [...selling, ...RUNE_IDS.map(sell), look]);
    add("sold one by one, all of one, the rest", { items: [sword, ...pack("heft", "day", "heft", "wit", "day", "heft", "cinder")], sold: 198 }, [...selling, look, sell("heft"), all("day", true), all("day"), look, rest(true), rest(), look]);
    add("nothing to sell", { items: [sword, plate] }, [...selling, look, sell("heft"), { do: "sell", id: sword }, all("heft"), rest()]);
    add("W 11: a favourite rune sold, asked only for all of them", { items: pack("heft", "heft", "heft", "day"), favourites: [rune("heft")] }, [...selling, look, sell("heft"), rest(), all("heft", true), all("heft"), look, rest()]);
    const dear = pack("heft", "day", "day"), SEEKER = "artifact-treasure-seeker-artifact";
    add("a Salesman's runes", { items: dear, classes: { salesman: 1 } }, [...selling, look, sell("heft"), rest()]);
    for (const [name, id] of [["base", SEEKER], ["level 1", SEEKER + "-lv1"], ["level 100", SEEKER + "-lv100"]]) add("runes with a Treasure Seeker, " + name, { items: [...dear, id], equipment: { artifact1: id } }, [...selling, look, sell("heft"), rest(), menu("runes"), buy("heft")]);
    add("a Salesman's runes with a Treasure Seeker", { items: [...dear, SEEKER + "-lv1"], equipment: { artifact1: SEEKER + "-lv1" }, classes: { salesman: 1 } }, [...selling, sell("heft"), rest()]);

    /* ---------- At random ---------- */
    for (let at = 1; at <= 48; at++) {
      const name = "random circle " + at, { random, int, pick, chance } = kit.generator("circle", name), school_ = chance(0.4);
      const items = Array.from({ length: int(2, 5) }, () => {
        const key = pick(chance(0.25) ? WORKS.filter(most) : FORGED), slots = FE.MASTERWORKS[key]?.fixedSlots ?? int(1, most(key));
        let id = piece(key, int(1, 100), slots, [], random);
        for (let left = chance(0.4) ? int(0, slots) : 0; left > 0; left--) id = FE.withRune(id, pick(RUNE_IDS.filter(own => !FE.runeConflict(FE.decode(id), own)))) || id;
        return id;
      });
      const [first] = items, spec = FE.decode(first), two = FE.WEAPONS[spec.type]?.handed === 2;
      if (chance(0.5)) items.push(first);
      const equipment = !chance(0.7) ? {} : FE.WEAPONS[spec.type] ? { primaryHand: first, ...(two || items.filter(id => id === first).length > 1 && chance(0.6) ? { offHand: first } : {}) } : { [kit.SHIELDS.includes(spec.type) ? "offHand" : "armor"]: first };
      items.push(...pack(...Array.from({ length: int(5, 10) }, () => pick(RUNE_IDS))));
      const actions = [{ do: "open", shop: school_ ? "institute" : "tower" }, menu("fitting")];
      for (let round = int(2, 4); round > 0; round--) {
        actions.push({ do: "choose", pick: chance(0.4) ? 0 : int(0, 9) });
        if (chance(0.3)) actions.push(remove(chance(0.2)));
        for (let turn = int(0, 3), index = 0; turn > 0; turn--) actions.push({ do: "place", slot: index++, pick: int(0, 9) });
        if (chance(0.15)) actions.push(slot(0));
        actions.push(fitted);
      }
      if (chance(0.3)) actions.push(choose(), look);
      add(name, { level: int(40, 100), race: pick(kit.playable), items, equipment, favourites: [...new Set(items)].filter(() => chance(0.25)), purse: [int(0, 99), int(0, 99), int(0, 12)] }, actions, { at: school_ ? INSTITUTE : CASTLE });
    }
    for (let at = 1; at <= 16; at++) {
      const name = "random trade " + at, { int, pick, chance } = kit.generator("rune trade", name), items = pack(...Array.from({ length: int(3, 10) }, () => pick(RUNE_IDS)));
      const actions = [...runes, ...Array.from({ length: int(1, 4) }, () => ({ do: "buy-rune", pick: int(0, 23) })), menu("sell")];
      for (let turn = int(2, 5); turn > 0; turn--) actions.push(chance(0.6) ? { do: "sell", pick: int(0, 9) } : { do: "sell-all", pick: int(0, 9), ...(chance(0.2) ? { no: true } : {}) });
      if (chance(0.4)) actions.push(rest(chance(0.2)));
      add(name, { items, favourites: [...new Set(items)].filter(() => chance(0.3)), purse: [int(0, 99), int(0, 150), int(0, 4)], classes: chance(0.4) ? { salesman: 1 } : {}, sold: int(0, 300) }, actions);
    }
    return list;
  },
  run(input, old) {
    if (!input.beside && input.fit === undefined && !input.take) return require("../shared/town/tower.cjs").play(input);
    const FE = old.require("scripts/forge-engine.js"), { RUNE_IDS } = FE;
    if (input.beside) {
      const spec = FE.decode(input.beside), found = { fits: [] };
      for (const id of RUNE_IDS) (found[FE.runeConflict(spec, id) || "fits"] ||= []).push(id);
      return found;
    }
    const said = id => { const item = id && FE.item(id); return item ? { id, name: item.name, rarity: item.rarity, price: item.priceSilver } : { nothing: true }; };
    const counted = id => { const item = FE.item(id), { name, rarity, priceSilver, ...numbers } = lean(FE, item, { lean: item.category === "armor" ? "armor" : "weapon" }); return numbers; };
    if (input.take) return said(FE.withoutRune(input.take, input.rune));
    let id = input.fit;
    const fitted = [], steps = input.runes.map(rune => {
      const spec = FE.decode(id), next = FE.withRune(id, rune);
      if (!next) return { why: spec ? FE.runeConflict(spec, rune) : null };
      fitted.push(rune); id = next;
      return said(id);
    });
    if (!fitted.length) return { steps };
    const numbers = counted(id), sum = price => fitted.reduce((total, rune) => total + price(rune), 0), out = fitted.map(rune => said(id = FE.withoutRune(id, rune)));
    // Taken out again, a masterwork's fixed rune still counts: the bare piece's numbers have it.
    return { steps, numbers, fitting: sum(FE.runeFitPrice), removal: sum(FE.runeRemovalPrice), out, ...(FE.MASTERWORKS[FE.decode(id).masterwork]?.fixedRunes ? { bare: counted(id) } : {}) };
  },
};
