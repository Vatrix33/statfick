/* The old game's Magic Tower and Institute of Magic (old-game/scripts/magic-tower.js, shop.js; GM7 step A2), but for the
   runes (magic-runes.cjs). As visits (shared/town/tower.cjs): the goods of both with the draws they took, a spell learned
   early among them, when they are drawn anew and which saved shelves are kept; what a spell costs with every class's
   discount and the party's, for the hero at both places and for a companion; spells learned and unlearned, staffs, wands,
   robes and clothing and Doctor's Orders bought, the Institute's anvil, companions' spells, Use in the spell book, the map's
   buttons, how each window reads, and that both places are shut while an encounter waits, in a battle and on a journey; then
   visits at random. "W 2" and the like in a name is the fault it shows, as the survey of the towers numbers them. How every
   settlement's shelves are drawn is town-stock's, every rule of the anvils town-reforge's. */
const fs = require("node:fs"), path = require("node:path");
const goods = require("../shared/town/goods.cjs");
const INSTITUTE = ["mirrormere-basin", "institute-of-magic"], CASTLE = ["mirrormere-basin", "lakespire"], KEEP = ["alder-vale", "alderkeep"], TOWN = ["alder-vale", "millhaven"], NOCTURNE = ["bloodstone-coast", "nocturne-keep"];
// Every class level that makes learning cheaper.
const CLASSES = path.resolve(__dirname, "../../../../old-game/classes");
const TEACHERS = fs.readdirSync(CLASSES).filter(file => file.endsWith(".json")).sort().flatMap(file => {
  const { id, levels = [] } = JSON.parse(fs.readFileSync(path.join(CLASSES, file), "utf8"));
  return levels.filter(rank => /spell-learning-cost-percent/.test(JSON.stringify(rank.effects || []))).map(rank => ({ file, id, level: rank.level }));
});
// What these names promise, looked for in the result (else making the results fails).
const VAMPIRIC = "some Vampiric", DROPPED = "gone at the next start", PROMISED = { [VAMPIRIC]: /weapon-forged-(staff|wand)-70-vp/, [DROPPED]: /"spells":\["fire-bolt-fire-damage"\],"companions":\{"companion-1":\{"spells":\["lesser-heal-holy-support"\]\}\}/ };

module.exports = {
  where: "node",
  sources: require("../shared/town/sources.cjs")(["scripts/magic-tower.js", "scripts/shop-engine.js", ...new Set([...TEACHERS.map(teacher => teacher.file), "Vampire.json", "Salesman.json"].map(file => "classes/" + file))].filter((file, at, all) => all.indexOf(file) === at)),
  cases(old) {
    const kit = goods(old), { FE, visit, shelves, institute, spells, generator } = kit, list = [];
    const find = name => spells.find(spell => spell.name === name).id, BOLT = find("Fire Bolt"), HEAL = find("Lesser Heal"), WEATHER = find("Control Weather"), CREATURES = spells.filter(spell => spell.shopAvailable === false).map(spell => spell.id);
    const tier = (number, index = 0) => spells.filter(spell => spell.tier === number && spell.shopAvailable !== false)[index].id;
    const open = shop => ({ do: "open", shop }), menu = to => ({ do: "menu", to }), look = { do: "look" }, book = { do: "look", at: "book" }, theirs = { do: "look", at: "companion-1" }, load = { do: "load" }, wait = minutes => ({ do: "wait", minutes }), at = (what, no) => ({ ...what, ...(no ? { no } : {}) });
    const chosen = what => typeof what === "number" ? { pick: what } : { id: what }, learn = what => ({ do: "learn", ...chosen(what) }), buy = what => ({ do: "buy", ...chosen(what) }), unlearn = (what, no) => at({ do: "unlearn", ...chosen(what) }, no), teach = (id, owner = "companion-1") => ({ do: "teach", id, owner }), use = id => ({ do: "use-spell", id }), spend = silver => ({ do: "spend", silver }), go = ([region, settlement]) => ({ do: "go", region, settlement });
    const tower = [open("tower")], school = [open("institute")], RICH = [0, 0, 200];

    /* ---------- The goods ---------- */
    const drawn = (name, place, level, { hero, ...rest } = {}, actions = []) => list.push(visit(name, { hero: { level, purse: RICH, ...hero }, place, ...rest, actions: [open(place === INSTITUTE ? "institute" : "tower"), ...actions] }));
    for (const level of [1, 9, 10, 15, 16, 30, 31, 60, 61, 89, 90, 91, 100, 101, 200]) drawn("goods: the Institute at level " + level, INSTITUTE, level);
    for (let round = 1; round <= 10; round++) drawn("goods: the Institute, round " + round, INSTITUTE, round * 11 - 8);
    drawn("goods: the Institute's forges repeat a piece", INSTITUTE, 45, { again: [2, 5, 9, 11, 14] });
    // A spell up to ten levels early in the last place: one chance in ten, and once more three in a hundred for a Tier 10.
    for (const [name, level, early] of [["none", 34, [0.1]], ["a Tier 2 at level 1", 1, [0.099]], ["a Tier 3 at level 10", 10, [0.05]], ["a Tier 4 at level 29", 29, [0]], ["a Tier 5 at level 34", 34, [0.099]], ["a Tier 5 at level 34, the last of its tier", 34, [0.02, 0.5, 0.999]], ["a Tier 9 at level 79", 79, [0.05]],
      ["a Tier 10 at level 80, held back", 80, [0.05, 0.4, 0.5, 0.03]], ["a Tier 10 at level 80", 80, [0.05, 0.4, 0.5, 0.029]], ["a Tier 10 at level 89", 89, [0.099, 0, 0, 0]], ["nothing early at level 90", 90, [0.05]], ["nothing early at level 100", 100, [0.05]]]) drawn("goods: early, " + name, CASTLE, level, { early });
    drawn("goods: Nocturne Keep's staffs and wands, " + VAMPIRIC, NOCTURNE, 70, { hero: { classes: { vampire: 1 } } }, [look, buy(3), look]);

    /* ---------- Drawn anew ---------- */
    drawn("W 2: every loading brings other goods, the Tower", CASTLE, 34, {}, [menu("spells"), learn(0), load, ...tower, look]);
    drawn("W 2: every loading brings other goods, the Institute", INSTITUTE, 34, {}, [menu("spells"), learn(0), load, ...school, look]);
    drawn("the Institute after the six hours", INSTITUTE, 34, {}, [look, { do: "close" }, wait(119), ...school, { do: "close" }, wait(1), ...school, look]);
    drawn("the Tower after the six hours", CASTLE, 34, {}, [look, { do: "close" }, wait(119), ...tower, { do: "close" }, wait(1), ...tower, look]);
    drawn("W 17: the goods change under the open window, the Institute", INSTITUTE, 34, {}, [menu("spells"), look, wait(119), look, wait(1), look, learn(0), wait(360), look]);
    drawn("W 17: the goods change under the open window, the Tower", CASTLE, 34, {}, [menu("spells"), look, wait(119), look, wait(1), look, learn(0), wait(360), look]);
    drawn("one clock for both", INSTITUTE, 34, {}, [{ do: "close" }, go(CASTLE), ...tower, { do: "close" }, go(INSTITUTE), ...school, { do: "close" }, wait(120), go(CASTLE), ...tower, { do: "close" }, go(INSTITUTE), ...school]);
    drawn("the goods stay when the level rises", INSTITUTE, 34, {}, [{ do: "level", to: 41 }, look, { do: "close" }, ...school, menu("clothing"), look]);
    drawn("the Tower's goods stay when the level rises", CASTLE, 34, {}, [{ do: "level", to: 41 }, look, { do: "close" }, ...tower]);
    const LOWER = [menu("spells"), { do: "level", to: 10 }, look, learn(0), learn(1), learn(2), learn(3), learn(4), learn(5)];
    drawn("W 23: a lower level leaves the Institute's spells, some can't be learned", INSTITUTE, 34, {}, LOWER);
    drawn("W 23: a lower level draws the Tower's spells anew", CASTLE, 34, {}, LOWER);
    // Saved shelves looked at again: draws where they weren't kept.
    const keep = (name, place, change, level = 34, actions = []) => {
      const stock = place === INSTITUTE ? institute("kept", { level: 34 }) : shelves("kept tower", { castle: true, level: 34 });
      if (place !== INSTITUTE) stock.spells = kit.taught(34, 12, generator("kept spells").pick);
      for (const [shelf, edit] of Object.entries(change)) stock[shelf] = edit(stock[shelf]);
      drawn("saved shelves: " + (place === INSTITUTE ? "the Institute's, " : "the Tower's, ") + name, place, level, { stock }, actions);
    };
    // The Institute hardly looks at them: what stands there then, and what of it can be bought or learned.
    const seen = change => [...(change.tower ? [look, buy(0), buy(1)] : []), ...(change.spells ? [menu("spells"), look, learn(0), learn(1), learn(11)] : []), ...(change.clothing ? [menu("clothing"), look, buy(0), buy(6)] : [])];
    const last = (...ids) => shelf => [...shelf.slice(0, 12 - ids.length), ...ids], swap = (index, id) => shelf => shelf.map((entry, at) => at === index ? [id, 1] : entry), none = index => shelf => shelf.map((entry, at) => at === index ? [entry[0], 0] : entry);
    const sword = kit.weapon("longsword", 34), robe = kit.armour("robe", 34), staff = kit.weapon("staff", 34);
    for (const place of [CASTLE, INSTITUTE]) for (const [name, change, level] of [["as they were", {}], ["sold out", { tower: none(0) }], ["a staff short", { tower: shelf => shelf.slice(1) }], ["the same staff twice", { tower: shelf => [shelf[0], shelf[0], ...shelf.slice(2)] }], ["a sword among the staffs", { tower: swap(0, sword) }],
      ["a robe among the staffs", { tower: swap(0, robe) }], ["eleven spells", { spells: shelf => shelf.slice(1) }], ["no spells", { spells: () => [] }], ["one spell twice", { spells: shelf => [shelf[0], ...shelf.slice(0, 11)] }], ["one spell early", { spells: last(tier(5)) }], ["two spells early", { spells: last(tier(5), tier(5, 1)) }],
      ["a spell twenty levels early", { spells: last(tier(6)) }], ["a creature's spell", { spells: last(CREATURES[0]) }], ["a spell nobody knows", { spells: last("nothing") }], ["seven levels later", {}, 41], ["a level lower", {}, 21]]) keep(name, place, change, level, place === INSTITUTE ? seen(change) : []);
    for (const [name, clothing] of [["no Doctor's Orders", shelf => shelf.slice(0, 6)], ["a staff among the clothes", swap(0, staff)], ["a seventh robe for Doctor's Orders", swap(6, robe)], ["two of one robe", shelf => shelf.map((entry, at) => at ? entry : [entry[0], 2])]]) keep(name, INSTITUTE, { clothing }, 34, seen({ clothing }));

    /* ---------- Prices ---------- */
    // Of every element a spell of Tiers 1, 2 and 3 and a dearer one, and the dearest; then every spell without a discount.
    const elements = [...new Set(spells.map(spell => spell.element))], sample = [...elements.flatMap((element, at) => [1, 2, 3, 4 + at % 7].map(number => spells.filter(spell => spell.element === element && spell.tier === number && spell.shopAvailable !== false).at(at % 3 - 1)?.id)), WEATHER].filter(Boolean);
    const price = (name, hero = {}, rest = {}) => list.push({ name: "prices: " + name, prices: rest.spells || sample, hero: { level: 90, ...hero }, ...(rest.companions ? { companions: rest.companions } : {}), place: INSTITUTE });
    price("every spell", {}, { spells: spells.map(spell => spell.id) });
    for (const { id, level } of TEACHERS) { if (level > 1 && !TEACHERS.some(other => other.id === id && other.level === level - 1)) price(id + " level " + (level - 1) + ", not yet", { classes: { [id]: level - 1 } }); price(id + " level " + level, { classes: { [id]: level } }); }
    const most = Object.fromEntries(TEACHERS.map(({ id, level }) => [id, level]));
    price("a Pyromancer and a Scholar", { classes: { pyromancer: 8, scholar: 3 } }); price("a Mage, an Archivist and a Wise Man", { classes: { mage: 3, archivist: 4, "wise-man": 1 } });
    price("a hundred percent and more, for nothing", { classes: { "great-mage": 4, scholar: 3, "wise-man": 1, "cardinal-priest": 3 } }); price("every class at once", { classes: most });
    const half = sample.filter((_, at) => at % 2 === 0), third = sample.filter((_, at) => at % 3 === 0), mate = (classes, known = []) => ({ level: 60, ...(classes ? { classes } : {}), ...(known.length ? { spells: known } : {}) });
    price("the hero knows them, a Wizard too", { classes: { wizard: 7 }, spells: half });
    price("a companion knows them, a Wizard too", {}, { companions: [mate({ wizard: 7 }, half)] });
    price("a companion knows them, not yet a teacher", {}, { companions: [mate({ wizard: 6 }, half)] });
    price("a companion knows them, the hero a Wizard", { classes: { wizard: 7 }, spells: third }, { companions: [mate(null, half)] });
    price("one companion knows them, another is the Wizard", { classes: { scholar: 1 } }, { companions: [mate(null, half), mate({ wizard: 7 }, third)] });
    price("two Wizards teach no cheaper than one", { classes: { wizard: 7 } }, { companions: [mate({ wizard: 7 }, half), mate({ wizard: 7 }, half)] });
    price("a companion's own classes", { classes: { "great-mage": 4 } }, { companions: [mate({ mage: 3, umbramancer: 8 })] });

    /* ---------- Learning and unlearning ---------- */
    const shelf = [BOLT, HEAL, tier(1, 6), tier(2, 3), tier(2, 9), tier(3), tier(3, 7), tier(4), tier(4, 11), tier(4, 20), tier(3, 20), tier(5, 8)];
    const TAUGHT = { ...shelves("taught", { castle: true, level: 34 }), spells: shelf }, SCHOOL = institute("taught", { level: 34, spells: [...shelf.slice(0, 11), WEATHER] });
    const here = (name, hero, actions, rest = {}) => list.push(visit(name, { hero: { level: 34, purse: [0, 0, 20], ...hero }, place: CASTLE, stock: rest.place === INSTITUTE ? SCHOOL : TAUGHT, ...rest, actions }));
    const both = (name, hero, actions, rest = {}) => { here(name + ", the Tower", hero, [...tower, ...actions], rest); here(name + ", the Institute", hero, [...school, ...actions], { ...rest, place: INSTITUTE }); };
    const spelled = [menu("spells")];
    both("spells learned, how they read", {}, [...spelled, look, learn(BOLT), look, learn(BOLT), { do: "point", id: HEAL }, look, learn(tier(4)), book]);
    here("exactly enough for a spell, the Tower", { purse: [650] }, [...tower, ...spelled, look, learn(BOLT), look, learn(HEAL)]);
    here("exactly enough for a spell, the Institute", { purse: [520] }, [...school, ...spelled, look, learn(BOLT), look, learn(HEAL)], { place: INSTITUTE });
    here("a silver short of a spell, the Tower", { purse: [49, 6] }, [...tower, ...spelled, look, learn(BOLT), spend(700), learn(HEAL)]);
    here("a silver short of a spell, the Institute", { purse: [519] }, [...school, ...spelled, look, learn(BOLT), spend(560), learn(HEAL)], { place: INSTITUTE });
    both("a spell that isn't on the shelf", {}, [...spelled, learn(tier(1, 20)), learn(CREATURES[0]), learn("nothing")]);
    here("a spell six levels early, learned, and for battles alone", {}, [...tower, ...spelled, { do: "point", id: tier(5, 8) }, learn(tier(5, 8)), look, book, use(tier(5, 8))]);
    here("every spell of the shelf", { level: 34, purse: [0, 0, 60] }, [...tower, ...spelled, ...shelf.map(learn), look, book]);
    here("spells cost a Scholar less", { classes: { scholar: 3 } }, [...tower, ...spelled, look, { do: "point", id: HEAL }, learn(HEAL), learn(tier(2, 3))]);
    here("W 8: two prices side by side for a Scholar", { classes: { scholar: 3 } }, [...school, ...spelled, look, { do: "point", id: HEAL }, learn(HEAL)], { place: INSTITUTE });
    here("spells for nothing", { purse: [0, 0, 0], classes: { "great-mage": 4, scholar: 3, "wise-man": 1 } }, [...tower, ...spelled, look, learn(BOLT), learn(tier(5, 8))]);
    here("unlearned, asked for", { spells: [BOLT, HEAL, tier(4)] }, [book, unlearn(BOLT, true), unlearn(BOLT), book, unlearn(BOLT), unlearn(tier(4)), unlearn(HEAL), book]);
    here("unlearned and learned again at the full price", { purse: [1400] }, [...tower, ...spelled, learn(BOLT), unlearn(BOLT), look, learn(BOLT), unlearn(BOLT), learn(BOLT)]);
    here("a creature's spell unlearned", { spells: [CREATURES[0]] }, [book, use(CREATURES[0]), unlearn(0)]);
    here("a spell nobody knows any more, " + DROPPED, { spells: ["nothing", BOLT] }, [book, use("nothing"), theirs, load, book, theirs], { companions: [{ level: 20, spells: ["nothing", HEAL] }] });
    here("a spell nobody knows any more, unlearned", { spells: ["nothing", BOLT] }, [unlearn("nothing"), book]);
    here("W 21: what the details of a spell say", { attributes: { strength: 10, vitality: 20, mind: 60, dexterity: 10, intelligence: 150, wisdom: 90, speed: 10, luck: 10 } }, [...tower, ...spelled, ...shelf.map(id => ({ do: "point", id }))]);

    const GROWN = { strength: 40, vitality: 40, mind: 120, dexterity: 40, intelligence: 160, wisdom: 120, speed: 40, luck: 40 };
    here("W 20: the spell book's details stay as they were when the level rises", { spells: [BOLT, HEAL] }, [{ do: "point", id: BOLT, at: "book" }, book, { do: "level", to: 35, attributes: GROWN }, book, { do: "point", id: BOLT, at: "book" }, book]);

    /* ---------- Use outside a battle ---------- */
    const MAGICAL = { strength: 10, vitality: 10, mind: 400, dexterity: 10, intelligence: 10, wisdom: 10, speed: 10, luck: 10 };
    const CASTER = { level: 90, attributes: MAGICAL, spells: [BOLT, HEAL, WEATHER, tier(3), CREATURES[0]] };
    here("W 5: Use takes Mana and does nothing", CASTER, [book, use(BOLT), use(WEATHER), use(HEAL), use(CREATURES[0]), use(tier(4))]);
    here("exactly enough Mana to use a spell", { ...CASTER, mana: 12 }, [book, use(BOLT), use(BOLT)]);
    here("a Mana short of a spell", { ...CASTER, mana: 11 }, [book, use(BOLT)]);
    list.push({ name: "W 5: every spell used outside a battle", used: true, hero: { level: 100, attributes: MAGICAL }, place: CASTLE });

    /* ---------- Staffs, wands, robes and clothing ---------- */
    const [first, second] = SCHOOL.tower.map(([id]) => id), [cloth] = SCHOOL.clothing.map(([id]) => id), doctor = SCHOOL.clothing[6][0], caster = TAUGHT.tower[0][0], costs = id => FE.item(id).priceSilver, less = id => Math.round(costs(id) * 0.85);
    here("staffs and wands bought, the Tower", {}, [...tower, look, { do: "point", id: caster }, buy(caster), look, buy(caster), buy(5), buy(sword), buy(cloth)]);
    here("staffs and wands bought, the Institute", {}, [...school, look, { do: "point", id: first }, buy(first), look, buy(first), buy(5), buy(sword), buy(cloth), buy(doctor)], { place: INSTITUTE });
    here("exactly enough for a staff, the Tower", { purse: [costs(caster)] }, [...tower, look, buy(caster), look]);
    here("a silver short of a staff, the Tower", { purse: [costs(caster) - 1] }, [...tower, look, buy(caster)]);
    here("exactly enough for a staff, the Institute", { purse: [less(first)] }, [...school, look, buy(first), look], { place: INSTITUTE });
    here("a silver short of a staff, the Institute", { purse: [less(first) - 1] }, [...school, look, buy(first)], { place: INSTITUTE });
    here("exactly enough for a robe", { purse: [less(cloth)] }, [...school, menu("clothing"), look, buy(cloth), look], { place: INSTITUTE });
    here("a silver short of a robe", { purse: [less(cloth) - 1] }, [...school, menu("clothing"), look, buy(cloth)], { place: INSTITUTE });
    here("W 10: robes and clothing don't say when they are made anew", {}, [...school, look, menu("spells"), look, menu("clothing"), look], { place: INSTITUTE });
    here("clothing bought only in its own menu", {}, [...school, buy(cloth), menu("clothing"), buy(first), buy(cloth), menu("spells"), buy(first), buy(cloth)], { place: INSTITUTE });
    here("Doctor's Orders for 30 Platinum", { purse: [0, 0, 30] }, [...school, menu("clothing"), look, { do: "point", id: doctor }, buy(doctor), look, buy(doctor), { do: "close" }, go(CASTLE), open("tailor"), menu("sell"), look, { do: "sell", id: doctor }], { place: INSTITUTE });
    here("a silver short of Doctor's Orders", { purse: [299999] }, [...school, menu("clothing"), look, buy(doctor)], { place: INSTITUTE });
    drawn("Doctor's Orders at the level it was made at, not the buyer's", INSTITUTE, 20, {}, [menu("clothing"), { do: "level", to: 60 }, buy(6), look, { do: "close" }, wait(120), ...school, menu("clothing"), buy(6)]);
    const SEEKER = "artifact-treasure-seeker-artifact", seeking = id => ({ items: [id], equipment: { artifact1: id } });
    for (const [name, id] of [["base", SEEKER], ["level 1", SEEKER + "-lv1"], ["level 100", SEEKER + "-lv100"]]) {
      here("W 4: bought at the Institute, sold for more, Treasure Seeker " + name, seeking(id), [...school, buy(first), menu("clothing"), buy(cloth), { do: "close" }, go(CASTLE), open("blacksmith"), menu("sell"), look, { do: "sell", id: first }, open("tailor"), menu("sell"), look, { do: "sell", id: cloth }], { place: INSTITUTE });
    }
    here("a Salesman pays what everybody pays", { classes: { salesman: 1 } }, [...school, look, buy(first), menu("spells"), learn(BOLT)], { place: INSTITUTE });

    /* ---------- The Institute's anvil ---------- */
    const lay = (id, owner) => ({ do: "lay", ...(owner ? { owner } : {}), ...(id ? { id } : {}) }), part = (index, maker, material) => ({ do: "part", index, ...(maker ? { maker, material } : {}) }), forge = [...school, menu("reforge")];
    const wand = kit.weapon("wand", 34), other = (index, which) => FE.reforgeOptions(FE.decode(staff), index).filter(option => option.maker !== FE.decode(staff).parts[index].maker)[which];
    const handle = other(1, 0), ink = other(2, 3), reforged = FE.reforge(staff, [null, handle, ink], "institute");
    here("the Institute's anvil", { items: [staff, wand, sword, robe], equipment: { primaryHand: wand } }, [...forge, look, lay(), look, lay(staff), look, part(1), look, { do: "reforge" }, { do: "lift" }, lay(wand), part(2), look], { place: INSTITUTE });
    here("the Institute's anvil, a new handle and inscription at the full price", { items: [staff], purse: [reforged.cost] }, [...forge, lay(staff), part(1, handle.maker, handle.material), part(2, ink.maker, ink.material), look, { do: "reforge" }], { place: INSTITUTE });
    here("the Institute's anvil, a silver short", { items: [staff], purse: [reforged.cost - 1] }, [...forge, lay(staff), part(1, handle.maker, handle.material), part(2, ink.maker, ink.material), { do: "reforge" }], { place: INSTITUTE });
    here("no anvil at the Tower", { items: [staff] }, [...tower, menu("reforge"), look, lay(staff)]);
    here("a companion's staff on the anvil", {}, [...forge, lay(), look, lay(staff, "companion-1"), look], { place: INSTITUTE, companions: [{ level: 34, items: [staff, sword], equipment: { primaryHand: staff } }] });

    /* ---------- The places ---------- */
    here("the map's buttons in a castle city", {}, [{ do: "look", at: "map" }, { do: "hurt", hp: 1, mana: 0 }, { do: "look", at: "map" }]);
    here("W 18: 0 HP, the Tower may be entered", {}, [{ do: "hurt", hp: 0, mana: 0 }, { do: "look", at: "map" }, ...tower, ...spelled, learn(BOLT), buy(0)]);
    here("W 18: 0 HP, the Institute has no button", {}, [{ do: "look", at: "map" }, { do: "hurt", hp: 0, mana: 0 }, { do: "look", at: "map" }, ...school, ...spelled, learn(BOLT)], { place: INSTITUTE });
    for (const [name, place, classes] of [["a town", TOWN], ["Nocturne Keep for a Vampire", NOCTURNE, { vampire: 1 }], ["Nocturne Keep for anybody else", NOCTURNE]]) list.push(visit("no Tower or one: " + name, { hero: { level: 34, purse: RICH, ...(classes ? { classes } : {}) }, place, stock: shelves(name, { level: 34, castle: place !== TOWN }), actions: [{ do: "look", at: "map" }, ...tower, look, ...school, look] }));
    here("no Tower at the Institute, no Institute at a Tower", {}, [...tower, look, { do: "look", at: "map" }, go(CASTLE), ...school, look, ...tower, look], { place: INSTITUTE });
    here("gone with the window open", {}, [...tower, ...spelled, go(TOWN), learn(BOLT), go(KEEP), learn(BOLT), look, ...tower, look]);
    here("the window opened again at its first menu", {}, [...tower, ...spelled, { do: "point", id: HEAL }, { do: "close" }, ...tower, look, menu("runes"), look, menu("clothing"), look]);

    // Neither place opens before a waiting encounter, in a battle or on a journey, and nothing is bought or learned under a window that is open.
    const map = { do: "look", at: "map" }, busy = by => ({ do: "busy", ...(by ? { by } : {}) }), pupil = [{ level: 5 }];
    for (const [name, by] of [["an encounter waits", "encounter"], ["a battle is fought", "battle"], ["on a journey", "journey"]]) {
      here("shut while " + name + ", the Tower", { spells: [HEAL] }, [busy(by), map, ...tower, look, busy(), map, ...tower, busy(by), buy(0), ...spelled, learn(BOLT), look, unlearn(HEAL), teach(BOLT), busy(), learn(BOLT), menu("casters"), buy(0)], { companions: pupil });
      here("shut while " + name + ", the Institute", { items: [staff] }, [busy(by), map, ...school, look, busy(), map, ...forge, lay(staff), part(1, handle.maker, handle.material), busy(by), { do: "reforge" }, menu("casters"), buy(0), menu("clothing"), buy(0), ...spelled, learn(BOLT), look, busy(), learn(BOLT), menu("clothing"), buy(0), menu("casters"), buy(0)], { place: INSTITUTE });
    }

    /* ---------- Companions' spells ---------- */
    const forget = (id, no) => at({ do: "unlearn", id, owner: "companion-1" }, no);
    const novice = [{ level: 5, spells: [HEAL] }];
    here("W 19: a companion learns far above its level, and nothing is said", {}, [theirs, teach(tier(4)), theirs, teach(tier(5, 8)), teach(HEAL), teach(tier(1, 20)), teach("")], { companions: novice });
    here("W 19: a companion can't learn at the Institute", {}, [theirs, teach(BOLT)], { companions: novice, place: INSTITUTE });
    here("a companion can't learn in a town, nor out in the country, where nothing is said", {}, [go(TOWN), theirs, teach(BOLT), go([TOWN[0], null]), theirs, teach(BOLT)], { companions: novice });
    here("a companion's spell, exactly enough and a silver short", { purse: [650] }, [teach(BOLT), spend(699), teach(shelf[2]), theirs], { companions: novice });
    here("a companion's spell, unlearned", {}, [forget(HEAL, true), forget(HEAL), theirs, teach(HEAL)], { companions: novice });
    here("in the Dev Mode a companion is taught every spell for nothing, a creature's too", {}, [teach(CREATURES[0]), teach(tier(10))], { companions: novice, dev: true });
    here("a companion pays by its own classes, a Wizard teaches", { classes: { "great-mage": 4, wizard: 7 }, spells: [BOLT] }, [theirs, teach(BOLT), teach(tier(2, 3)), ...tower, ...spelled, look, learn(tier(2, 3))], { companions: [{ level: 20, classes: { mage: 3 } }] });

    /* ---------- At random ---------- */
    for (let round = 1; round <= 40; round++) {
      const name = "random visit " + round, { random, int, pick, chance } = generator("tower visit", name), place = chance(0.5) ? INSTITUTE : pick([CASTLE, KEEP]), level = int(5, 100), at_ = place === INSTITUTE;
      const stock = at_ ? institute(name, { level }) : { ...shelves(name, { castle: true, level }), spells: kit.taught(level, 12, pick) }, known = [...new Set([pick(stock.spells), ...kit.taught(level, 2, pick)])], classes = chance(0.5) ? Object.fromEntries([pick(TEACHERS)].map(({ id, level }) => [id, level])) : {};
      const actions = [open(at_ ? "institute" : "tower")];
      for (let turn = int(2, 5); turn > 0; turn--) {
        const to = pick(at_ ? ["casters", "clothing", "spells", "spells"] : ["casters", "spells", "spells"]);
        actions.push(menu(to), ...Array.from({ length: int(1, 3) }, () => ({ do: to === "spells" ? "learn" : "buy", pick: int(0, 11) })));
        if (chance(0.3)) actions.push(unlearn(int(0, 5), chance(0.3)));
        if (chance(0.15)) actions.push(wait(int(1, 200)));
      }
      actions.push(menu("spells"), look, book);
      list.push(visit(name, { hero: { level, race: pick(kit.playable), purse: [int(0, 99), int(0, 99), int(0, chance(0.5) ? 40 : 4)], spells: known, classes }, minutes: int(0, 3) * 360 + 100, ...(chance(0.4) ? { companions: [{ level: int(1, 80), classes: chance(0.6) ? { wizard: 7 } : {}, spells: stock.spells.filter(() => chance(0.4)) }] } : {}), place, stock, actions }));
    }
    return list;
  },
  async run(input) {
    const town = require("../shared/town/tower.cjs");
    if (input.actions) {
      const output = await town.play(input);
      for (const [name, sign] of Object.entries(PROMISED)) if (input.name.endsWith(name) && !sign.test(JSON.stringify(output))) throw new Error("not so: " + input.name);
      return output;
    }
    await town.ready();
    town.begin(input);
    if (input.used) {
      // What Use answers for every spell of the file, each with full Mana: the Mana it takes, or its refusal.
      const found = { mana: town.run("currentMana"), used: {} };
      for (const { id, said, spent } of town.json(`spells.map(spell => { currentMana = ${found.mana}; useSpell(spell); return { id: spell.id, said: document.querySelector("#spellbook-status").textContent.replace(spell.name, "…"), spent: ${found.mana} - currentMana }; })`)) if (spent) found.used[id] = spent; else (found[said] ||= []).push(id);
      return found;
    }
    const ids = JSON.stringify(input.prices), at = venue => town.inside("magic-tower", `(venue = ${JSON.stringify(venue)}, ${ids}.map(id => priced(Shop.spellPrice(getSpell(id)), "spells")))`);
    return { tower: at("tower"), institute: at("institute"), companions: (input.companions || []).map((_, index) => town.json(`${ids}.map(id => Companions.spellPriceFor(companions[${index}].character, getSpell(id)))`)) };
  },
};
