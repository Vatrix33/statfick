/* What passing time and the map's trips do to the hero (GM4 step A1; Docs/Game/World.md, "How it works", "A1"; the
   rules inside old-game/scripts/app.js and map.js, in the test client):
     { part: "advance", sheet, clock, pass, battle }   advanceWorldTime (app.js 5541): the clock after `pass` minutes from
                      `clock`, HP and Mana with their maxima (a twentieth of the maximum for every full hour crossed, 1 at
                      least; no HP to a race that can't be healed), whether a new day began (its notice shown); refused in a
                      battle and for no minutes
     { part: "route", what, saved }   a journey as it is loaded (map.js restoreRoute): the saved way kept while every leg can
                      still be walked, else a new one, empty where none leads (the destination stays); `kept`, its points
                      (whole up to 12) and its minutes
     { part: "caravan", at, caravans, purse, hp, clock, go }   the caravan's button and list in a settlement: whether the button
                      shows and works and its hint, the list's rows (name, facts, whether the fare can be paid); with `go` the
                      trip taken and skipped to its end: what is changed, and the clock while the trip is still shown
     { part: "boat", at, carriage, hp, clock }   the same for the boat; `carriage` as the save holds it
   A trip's hours give HP and Mana as any time does. Resting and camping are GM6's and aren't here. */
module.exports = {
  where: "client",
  uses: ["sheet-page"],
  sources: ["scripts/world-engine.js", "scripts/continent-engine.js", "scripts/continent-shape.js", "scripts/world-region-data.js", "scripts/map.js", "scripts/app.js", "scripts/combat.js", "scripts/combat-engine.js", "scripts/shop-engine.js", "objects/races.json", "index.html"],
  cases() {
    const { newHero, each } = require("../shared/sheet-cases.cjs");
    const hero = (race, level, attribute, more = {}) => ({ ...newHero(), race, level, attributes: each(() => attribute), hp: 5, mana: 3, ...more });
    const list = [];
    const advance = (sheet, clock, pass, more = {}) => list.push({ part: "advance", sheet, clock, pass, ...more });
    const heroes = [hero(null, 1, 10), hero("human", 40, 49), hero("goliath", 100, 120), hero("elf", 12, 25), hero("undead", 30, 40)];
    // Minutes from a clock, across no hour, one, many, midnight, two midnights.
    for (const sheet of heroes) for (const [clock, pass] of [[480, 0.5], [480, 59.999], [480, 60], [539.5, 0.25], [539.5, 0.5], [539.5, 0.75], [500, 125.5], [480, 600], [480, 756], [1439, 1], [1439.5, 0.25], [1430, 20], [1380, 60], [100, 1340], [0, 1440], [2879.9, 0.2], [480, 2900.25], [1000000, 14.4]])
      advance(sheet, clock, pass);
    // HP and Mana full, one below, above and at 0; maxima of 0.
    for (const [hp, mana] of [[1e5, 1e5], [0, 0], [30, 19], [31, 20], [29.5, 0]]) for (const pass of [60, 600]) advance({ ...newHero(), hp, mana }, 480, pass);
    for (const [hp, mana] of [[0, 0], [40, 40]]) advance(hero(null, 1, -30, { hp, mana }), 480, 120);
    // Refused: no minutes, and in a battle.
    for (const pass of [0, -5, "NaN", "Infinity", null, "60"]) advance(heroes[0], 480, pass);
    for (const pass of [60, 1440]) advance(heroes[0], 480, pass, { battle: true });
    const world = (region, x, y, more = {}) => ({ continentVersion: 1, mapScale: 3, regionId: region, position: { x, y }, visitedRegions: [region], ...more });
    const point = (x, y) => ({ x, y }), goal = point(1540, 728), far = point(588, -7000);
    const route = (what, saved) => list.push({ part: "route", what, saved });
    route("a way that can be walked", world("alder-vale", 420, 490, { destination: goal, route: [point(800, 640), point(1200, 700), goal] }));
    route("over the sea", world("alder-vale", 420, 490, { destination: goal, route: [far, goal] }));
    route("no way saved", world("alder-vale", 420, 490, { destination: goal, route: [] }));
    route("no destination", world("alder-vale", 420, 490, { route: [goal] }));
    route("to a place no way leads to", world("alder-vale", 420, 490, { destination: point(8089, 1190), route: [far, point(8089, 1190)] }));
    route("through the lake", world("mirrormere-basin", 1285, 470, { destination: point(-734, 3862), route: [point(-734, 3862)] }));
    route("round the lake", world("mirrormere-basin", 1285, 470, { destination: point(-150, 4000), route: [point(29, 4300), point(-150, 4000)] }));
    route("over a region not entered: kept", world("alder-vale", 300, 980, { destination: point(-1392, 2176), route: [point(-1392, 2176)] }));
    route("one leg in water", world("alder-vale", 420, 490, { destination: goal, route: [point(800, 640), point(2362, 760), goal] }));
    for (const active of [false, true]) {
      const carriage = { owned: true, active, parkedAt: null };
      route("by the road" + (active ? " with the carriage" : ""), world("alder-vale", 420, 490, { carriage, destination: point(503.99, 896), route: [point(539.43, 806), point(503.99, 896)] }));
      route("through the forest" + (active ? " with the carriage: planned again" : ": kept"), world("alder-vale", 420, 490, { carriage, destination: point(1100, 300), route: [point(511, 298.2), point(1100, 300)] }));
      route("over the river" + (active ? " with the carriage: planned again" : ": kept"), world("alder-vale", 600, 500, { carriage, destination: point(1500, 700), route: [point(1500, 700)] }));
    }
    const caravan = (at, caravans, purse, more = {}) => list.push({ part: "caravan", at, caravans, purse: { silver: 0, gold: 0, platinum: 0, ...purse }, hp: 5, clock: 600, ...more });
    const all = ["alderkeep", "crownspire", "greenwatch", "westport", "stormhold", "mirewatch", "canopyhold", "lakespire", "miragehold", "nocturne-keep", "ravenwatch"];
    caravan("alderkeep", ["alderkeep"], { gold: 5 }); caravan("alderkeep", ["alderkeep", "greenwatch"], { gold: 5 }); caravan("alderkeep", ["alderkeep", "ravenwatch"], { gold: 5 });
    caravan("alderkeep", all, { gold: 9 }); caravan("alderkeep", all, { gold: 9 }, { hp: 0 }); caravan("millhaven", all, { gold: 9 }); caravan("nocturne-keep", all, { gold: 9 }); caravan("alderkeep", ["alderkeep", "nocturne-keep"], { gold: 90 });
    caravan("ravenwatch", all, { platinum: 1 }); caravan("greenwatch", ["alderkeep", "greenwatch"], {});
    caravan("alderkeep", all, { gold: 5 }, { go: "greenwatch" }); caravan("alderkeep", all, { gold: 5, silver: 1 }, { go: "ravenwatch" }); caravan("westport", all, { platinum: 1 }, { go: "ravenwatch", clock: 1000 });
    caravan("greenwatch", all, { gold: 3, silver: 250 }, { go: "alderkeep", clock: 1300 }); caravan("crownspire", ["crownspire", "stormhold"], { gold: 40 }, { go: "stormhold", carriage: { owned: true, active: true, parkedAt: null } });
    const boat = (at, more = {}) => list.push({ part: "boat", at, carriage: null, hp: 5, clock: 600, ...more });
    boat("seabridge"); boat("emberhaven"); boat("seabridge", { hp: 0 }); boat("dunehaven"); boat("seabridge", { clock: 1000 });
    boat("seabridge", { carriage: { owned: true, active: true, parkedAt: null } }); boat("seabridge", { carriage: { owned: true, active: false, parkedAt: null } });
    boat("emberhaven", { carriage: { owned: true, active: false, parkedAt: "seabridge" } }); boat("emberhaven", { carriage: { owned: true, active: false, parkedAt: "elsewhere" } });
    return list;
  },
  async run(input) {
    const { newHero } = { newHero: () => ({ race: null, level: 1, experience: 0, freePoints: 0, classPoints: 1, attributes: sheetEach(() => 10), spentPoints: sheetEach(() => 0), bonuses: { ...sheetEach(() => 0), armor: 0, evasion: 0 }, hp: 5, mana: 3, purse: { silver: 0, gold: 5, platinum: 0 } }) };
    const element = id => document.getElementById(id), number = value => ({ NaN: NaN, Infinity: Infinity })[value] ?? value;
    const maxima = () => { const values = currentStats(); return [calculateMaxHpWithArtifacts(values), calculateMaxManaWithEffects(values)]; };
    // The page's own quarter-second clock stands still, the map is open (its buttons are drawn only then).
    WorldMap.setAmbientEnabled(false);
    const openMap = open => { if (element("map-modal").hidden === open) (open ? element("map-open-button") : document.querySelector("[data-map-close]")).click(); };
    if (input.part === "advance") {
      openMap(false);
      sheetSet({ sheet: input.sheet });
      worldState = WorldRules.normalize({ continentVersion: 1, mapScale: 3, regionId: "alder-vale", position: { x: 420, y: 490 }, minutes: input.clock });
      const notice = element("day-status"), active = Combat.active;
      notice.hidden = true;
      if (input.battle) Combat.active = () => true;
      let advanced;
      try { advanced = advanceWorldTime(number(input.pass)); } finally { Combat.active = active; }
      const [maxHp, maxMana] = maxima();
      return { advanced, clock: worldState.minutes, hp: currentHp, mana: currentMana, maxHp, maxMana, newDay: !notice.hidden };
    }
    if (input.part === "route") {
      openMap(false);
      sheetSet({ sheet: newHero() });
      worldState = WorldRules.normalize(input.saved);
      const before = JSON.stringify(worldState.route);
      WorldMap.resetView();
      const { route } = worldState, bonus = { all: 0, river: 0, carriage: worldState.carriage.active ? 1 : 0 };
      return { kept: JSON.stringify(route) === before, destination: worldState.destination, points: route.length, ...(route.length <= 12 ? { route } : {}), minutes: WorldRules.continentRouteMinutes(WorldRules.standing(worldState), route, bonus) };
    }
    const region = Object.values(WorldRules.regions).find(entry => entry.settlements.some(place => place.id === input.at)), place = region.settlements.find(entry => entry.id === input.at);
    openMap(true);
    sheetSet({ sheet: { ...newHero(), hp: input.hp, purse: input.purse || { silver: 0, gold: 5, platinum: 0 } } });
    worldState = WorldRules.normalize({
      continentVersion: 1, mapScale: 3, regionId: region.id, position: { x: place.x, y: place.y }, minutes: input.clock, visitedRegions: [region.id], caravans: input.caravans || [], carriage: input.carriage,
      distanceTraveledKm: 12.5, lastRestKm: 2.5, encounterTravelMinutes: 40, destination: WorldRules.toContinent(region.id, { x: place.x + 40, y: place.y }),
    });
    WorldMap.resetView();
    const button = element(input.part === "boat" ? "map-boat" : "map-caravan"), shown = { shown: !button.hidden, works: !button.disabled, hint: button.title.replace(/ · Shortcut: .*$/, "") };
    button.click();
    let rows = null;
    if (input.part === "caravan") {
      const panel = element("map-caravan-panel");
      if (panel.hidden) return shown;
      rows = [...element("map-caravan-list").children].map(row => [row.querySelector(".caravan-name")?.textContent ?? row.textContent, row.querySelector(".caravan-facts")?.textContent ?? null, row.querySelector("button") ? !row.querySelector("button").disabled : false]);
      const go = input.go && panel.querySelector(`[data-caravan-go="${input.go}"]`);
      if (!input.go || go.disabled) { element("map-caravan-close").click(); return { ...shown, rows }; }
      go.click();
    }
    const journey = WorldMap.journey();
    if (!journey) return shown;
    const during = { clock: worldState.minutes, region: worldState.regionId, purse: { ...currencies }, destination: worldState.destination, route: worldState.route.length };
    element("map-modal").dispatchEvent(new KeyboardEvent("keydown", { key: "Escape", bubbles: true }));
    return {
      ...shown, ...(rows ? { rows } : {}), trip: { minutes: journey.minutes, duration: journey.duration }, during,
      after: {
        clock: worldState.minutes, region: worldState.regionId, position: worldState.position, purse: { ...currencies }, hp: currentHp, mana: currentMana, km: worldState.distanceTraveledKm, sinceLastRoll: worldState.encounterTravelMinutes,
        destination: worldState.destination, route: worldState.route.length, entered: worldState.visitedRegions, caravans: worldState.caravans, carriage: worldState.carriage, message: element("map-status").textContent,
      },
    };
  },
};
