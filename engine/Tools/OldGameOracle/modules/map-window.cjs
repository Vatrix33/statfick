/* What the old map's window says (GM4 step B8; Docs/Game/World.md, "How it works", "B8"; old-game/scripts/map.js, in the test client):
     { part: "region", region }   the header (its line, the title's markup) and the numbered destinations in a region: each button's words, its key and
                      tooltip, and for a road out the region and the settlement it leads to
     { part: "places", region, carriage, points }   where the hero is, at each point (region units): the location's line, the zone and the level's
                      pill; null in water
     { part: "stand", ... }   the window with the hero somewhere: the instructions and every button that is in the new window too (whether it shows, works
                      and is pressed, its words, key and tooltip) and where they stand (a point in water is put on the shore); `travelling`: on the way, not pausing; `press`: a button pressed then, and what the
                      status line says
     { part: "refuse", points, carriage }   a click on each point (continent units) from Alderkeep: what the status line says
     { part: "scale" }   the scale bar at each zoom: the px a unit takes, the km and the bar's px */
module.exports = {
  where: "client",
  uses: ["sheet-page"],
  sources: ["index.html", "scripts/world-engine.js", "scripts/continent-engine.js", "scripts/continent-shape.js", "scripts/world-region-data.js", "scripts/map.js", "scripts/app.js"],
  cases() {
    const { newHero } = require("../shared/sheet-cases.cjs");
    const regions = ["alder-vale", "stoneveil-foothills", "high-stoneveil", "stoneveil-summit", "verdant-reach", "sunward-coast", "stormwake-hills", "gloamfen-marsh", "verdigris-jungle", "mirrormere-basin", "saffron-expanse", "deep-desert", "crimson-divide", "bloodstone-coast", "ancient-battlefield", "duskpine-forest", "cinder-isle"];
    const sheet = { ...newHero(), hp: 5 }, list = [];
    for (const region of regions) list.push({ part: "region", sheet, region });
    // A net over each region, off its round numbers, and with the carriage a coarser one.
    const net = (across, down) => Array.from({ length: across * down }, (_, i) => [Math.round((i % across + 0.37) * 1600 / across), Math.round((Math.floor(i / across) + 0.61) * 1000 / down)]);
    for (const region of regions) for (const carriage of [false, true]) list.push({ part: "places", sheet, region, carriage, settlements: true, points: carriage ? net(6, 4) : net(16, 10) });
    const stand = (more) => list.push({ part: "stand", sheet, region: "alder-vale", place: "alderkeep", clock: 600, caravans: [], ...more });
    const owned = (active, parkedAt = null) => ({ owned: true, active, parkedAt }), goal = { x: 1540, y: 728 };
    stand({}); stand({ caravans: ["alderkeep"] }); stand({ caravans: ["alderkeep", "greenwatch"] }); stand({ sheet: { ...sheet, hp: 0 }, caravans: ["alderkeep", "greenwatch"] });
    for (const travelling of [false, true]) for (const clock of [600, 1430.75]) stand({ destination: goal, travelling, clock, caravans: ["alderkeep", "greenwatch"] });
    stand({ destination: goal, sheet: { ...sheet, hp: 0 } }); stand({ destination: { x: -150, y: 4000 }, visited: regions, travelling: true });
    for (const timeSpeed of [0.5, 1.5, 2]) stand({ timeSpeed });
    stand({ place: "millhaven" }); stand({ place: "millhaven", caravans: ["alderkeep", "greenwatch"] });
    stand({ region: "sunward-coast", place: "seabridge" }); stand({ region: "sunward-coast", place: "seabridge", sheet: { ...sheet, hp: 0 } });
    stand({ region: "sunward-coast", place: "seabridge", destination: { x: 3000, y: 4000 }, visited: regions, travelling: true });
    stand({ region: "cinder-isle", place: "emberhaven", carriage: owned(false, "seabridge") }); stand({ region: "bloodstone-coast", place: "nocturne-keep" });
    // The carriage: on, off, waiting at a port, and refused by the ground of each kind.
    for (const active of [false, true]) { stand({ carriage: owned(active) }); stand({ carriage: owned(active), press: "map-carriage" }); stand({ carriage: owned(active), destination: goal, press: "map-carriage" }); stand({ carriage: owned(active), destination: goal, travelling: true }); }
    stand({ carriage: owned(false, "seabridge") });
    for (const [region, x, y] of [["alder-vale", 1100, 300], ["alder-vale", 690, 660], ["stoneveil-foothills", 800, 200], ["verdant-reach", 700, 500], ["gloamfen-marsh", 800, 600], ["deep-desert", 800, 500], ["mirrormere-basin", 300, 300], ["cinder-isle", 800, 700], ["bloodstone-coast", 800, 500]])
      stand({ region, place: null, position: { x, y }, carriage: owned(false) });
    stand({ carriage: owned(false), destination: { x: -1504, y: 1190 }, visited: ["alder-vale", "verdant-reach"], press: "map-carriage" });
    for (const press of ["map-carriage", "map-pause", "map-cancel"]) stand({ press });
    // Clicks on water of every kind, past the maps' edges, and where no way leads.
    const far = [[8500, 5000], [-3000, 1200], [2000, -8000], [-9000, 9000], [4000, 14000], [8089, 1190]];
    list.push({ part: "refuse", sheet, carriage: false, points: far, lattice: 40 });
    list.push({ part: "refuse", sheet, carriage: true, points: far, lattice: 12 });
    list.push({ part: "scale", sheet });
    return list;
  },
  async run(input) {
    const element = id => document.getElementById(id);
    WorldMap.setAmbientEnabled(false);
    if (element("map-modal").hidden) element("map-open-button").click();
    sheetSet({ sheet: input.sheet });
    const place = (regionId, position, more = {}) => {
      worldState = WorldRules.normalize({ continentVersion: 1, mapScale: 3, regionId, position, minutes: 600, visitedRegions: [regionId], ...more });
      WorldMap.resetView();
    };
    const hint = button => ({ key: button.dataset.mapHotkey, aria: button.getAttribute("aria-keyshortcuts"), title: button.title });
    if (input.part === "region") {
      const region = WorldRules.getRegion(input.region);
      place(input.region, region.start);
      return {
        line: element("map-region-eyebrow").textContent, title: element("map-title").innerHTML,
        destinations: [...element("map-destinations").children].map(button => ({ words: button.textContent.trim(), exit: button.className, road: button.dataset.mapRoad ?? null, ...hint(button) })),
      };
    }
    if (input.part === "places") {
      const region = WorldRules.getRegion(input.region), points = input.points.map(([x, y]) => ({ x, y }));
      // Each settlement and site: its middle and its edge.
      for (const at of [...region.settlements, ...(region.sites || [])]) points.push({ x: at.x, y: at.y }, { x: at.x + (at.radius || 20) - 1, y: at.y }, { x: at.x + 60, y: at.y + 60 });
      return points.map(({ x, y }) => {
        if (WorldRules.terrainAt({ x, y }, input.region) === "water" || WorldRules.fromContinent(WorldRules.toContinent(input.region, { x, y })).regionId !== input.region) return [x, y, null];
        place(input.region, { x, y }, input.carriage ? { carriage: { owned: true, active: true, parkedAt: null } } : {});
        if (worldState.position.x !== x || worldState.position.y !== y) return [x, y, null];
        return [x, y, element("map-location").textContent, element("map-zone").textContent, element("map-zone-level").textContent];
      });
    }
    if (input.part === "stand") {
      const region = WorldRules.getRegion(input.region), at = input.place ? region.settlements.find(entry => entry.id === input.place) : input.position;
      const { clock, caravans, carriage, timeSpeed, destination, visited } = input;
      place(input.region, { x: at.x, y: at.y }, { minutes: clock, caravans, carriage, timeSpeed, visitedRegions: visited || [input.region], ...(destination ? { destination, route: [destination] } : {}) });
      const status = element("map-status");
      status.textContent = "";
      if (input.travelling) element("map-pause").click();
      const read = () => ({
        clock: element("map-clock").textContent, light: element("map-light-label").textContent, instructions: element("map-instructions").textContent, route: worldState.route, position: worldState.position,
        buttons: Object.fromEntries(["map-speed-half", "map-speed-normal", "map-speed-fast", "map-speed-double", "map-pause", "map-cancel", "map-caravan", "map-carriage", "map-boat", "map-zoom-in", "map-zoom-out", "map-fit", "map-follow"].map(id => {
          const button = element(id);
          return [id, { hidden: button.hidden, disabled: button.disabled, pressed: button.getAttribute("aria-pressed"), words: button.textContent.trim(), label: button.getAttribute("aria-label"), ...hint(button) }];
        })),
      });
      const shown = read();
      if (input.press) { element(input.press).click(); shown.after = { status: status.textContent, active: worldState.carriage?.active ?? null }; }
      WorldMap.pause(false);
      return shown;
    }
    if (input.part === "refuse") {
      const points = input.points.map(([x, y]) => ({ x, y })), { x0, y0, x1, y1 } = ContinentRules.bounds();
      for (let i = 0; i < input.lattice; i++) for (let j = 0; j < input.lattice; j++) points.push({ x: Math.round(x0 + (i + 0.5) * (x1 - x0) / input.lattice), y: Math.round(y0 + (j + 0.5) * (y1 - y0) / input.lattice) });
      const carriage = input.carriage ? { carriage: { owned: true, active: true, parkedAt: null } } : {}, said = [];
      const svg = element("regional-map"), status = element("map-status");
      for (const [index, point] of points.entries()) {
        // Of the lattice only the water: a way over land costs a search.
        if (WorldRules.passableAt(point) && index >= input.points.length && !(input.carriage && said.length < 60)) continue;
        place("alder-vale", { x: 420, y: 490 }, carriage);
        status.textContent = "";
        const on = new DOMPoint(point.x, point.y).matrixTransform(svg.getScreenCTM());
        const click = new MouseEvent("click", { bubbles: true, clientX: on.x, clientY: on.y });
        // The point the click says: whole px.
        const hit = new DOMPoint(click.clientX, click.clientY).matrixTransform(svg.getScreenCTM().inverse());
        svg.dispatchEvent(click);
        said.push([hit.x, hit.y, status.textContent]);
        WorldMap.pause(false);
      }
      return said;
    }
    place("alder-vale", { x: 420, y: 490 });
    const steps = [], svg = element("regional-map"), bar = element("map-scale-bar");
    // The camera's scale: the drawing itself is a hair smaller where the view's height isn't whole px.
    const read = () => steps.push([element("map-viewport").clientWidth / svg.viewBox.baseVal.width, bar.querySelector("span").textContent, bar.style.getPropertyValue("--bar")]);
    read();
    for (let i = 0; i < 12; i++) { element("map-zoom-in").click(); read(); }
    for (let i = 0; i < 30; i++) { element("map-zoom-out").click(); read(); }
    element("map-fit").click(); read();
    return steps;
  },
};
