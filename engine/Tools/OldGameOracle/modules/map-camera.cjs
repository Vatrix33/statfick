/* The old map's camera, its marks and its mouse (GM4 step C2; Docs/Game/World.md, "How it works", "C2"; old-game/scripts/map.js, in the test client). The
   view is made `view` px large, the hero put somewhere, and after each step of `do` the camera is read:
     [x, y, a px's share of a unit, whether it follows, whether it can zoom out and in]
   Steps: ["in"], ["out"], ["whole"], ["follow"] (the buttons), ["wheel", dx, dy, shift, x, y] and ["drag", dx, dy] (px of the view), ["arrow", key],
   ["size", width, height], ["go", frames] (the hero walks east, `frames` sixtieths of a second; each frame's place and camera).
     { part: "camera", ... }   those steps
     { part: "marks", ... }    besides, after each step: which kinds of names are drawn, how large each kind of mark is beside its size at first, and where
                               some marks are, in px of the view
     { part: "row" }           a city pointed at in the caravan's list: the camera
     { part: "trip" }          a boat's or a caravan's trip: the camera, and where the boat or wagon is at each share of its picture
     { part: "mouse", events } the left button on the land: what is asked for ([ms, what, x, y]: "down", "move", "up"), and where the hero then goes */
module.exports = {
  where: "client",
  uses: ["sheet-page"],
  sources: ["index.html", "styles.css", "scripts/world-engine.js", "scripts/continent-engine.js", "scripts/continent-shape.js", "scripts/world-region-data.js", "scripts/map.js", "scripts/app.js"],
  cases() {
    const { newHero } = require("../shared/sheet-cases.cjs");
    const sheet = { ...newHero(), hp: 5 }, list = [], add = (part, more) => list.push({ part, sheet, region: "alder-vale", position: [420, 490], ...more });
    const views = [[1390, 497], [1000, 900], [780, 260], [2200, 1300]], times = (n, step) => Array.from({ length: n }, () => step);
    for (const view of views) {
      // Following: the buttons and the wheel keep the hero in the middle. Not following: the wheel keeps the land under the pointer.
      add("camera", { view, do: [["in"], ["in"], ["in"], ["in"], ["out"], ["wheel", 0, 240, false, 100, 50], ["wheel", 0, -120, false, 700, 200], ["whole"], ["in"], ["wheel", 0, -900, false, 200, 100], ["wheel", 0, -333, false, 640, 210], ["follow"], ["out"]] });
      add("camera", { view, do: [["drag", 130, -47], ["wheel", 0, -180, false, 90, 60], ["wheel", 0, 500, false, 600, 240], ["wheel", 0, 5000, false, 10, 10], ["in"], ["out"], ["out"], ["wheel", 0, -9000, false, 300, 200], ["in"], ["arrow", "ArrowLeft"], ["arrow", "ArrowRight"], ["arrow", "ArrowUp"], ["arrow", "ArrowDown"]] });
      // Sideways, with Shift, and to every edge.
      add("camera", { view, do: [["wheel", 60, 0, false, 0, 0], ["wheel", 0, 75, true, 0, 0], ["wheel", -40, 30, false, 0, 0], ["wheel", 200000, 0, false, 0, 0], ["wheel", -400000, 0, false, 0, 0], ["drag", 0, 300000], ["drag", 0, -500000], ["out"], ["out"], ["out"], ["out"], ["drag", 20, 20], ["whole"], ["drag", 50, 50]] });
      add("camera", { view, do: [["in"], ["size", 700, 700], ["size", 1400, 300], ["whole"], ["size", 900, 500], ["size", view[0], view[1]], ["in"]] });
      add("camera", { view, region: "stoneveil-summit", position: [800, 60], do: [["out"], ["out"], ["out"], ["follow"], ["in"]] });
      add("marks", { view, entered: "all", do: [...times(12, ["out"]), ...times(16, ["in"])] });
      add("marks", { view, entered: "all", do: [["whole"], ["wheel", 0, -200, false, 300, 100], ["wheel", 0, -300, false, 300, 100], ["drag", 60, 30], ["wheel", 0, -400, false, 300, 100], ["wheel", 0, -500, false, 300, 100]] });
      for (const to of ["greenwatch", "crownspire", "ravenwatch", "mirewatch"]) add("row", { view, entered: "all", place: "alderkeep", to });
      add("trip", { view, entered: "all", region: "sunward-coast", place: "seabridge", by: "boat" });
      add("trip", { view, entered: "all", region: "cinder-isle", place: "emberhaven", by: "boat" });
      add("trip", { view, entered: "all", place: "alderkeep", by: "stormhold" });
    }
    add("marks", { view: views[0], do: [["out"], ["out"], ["out"], ["out"]] });
    for (const speed of [0.5, 1, 2]) add("camera", { view: views[0], speed, do: [["go", 90]] });
    const mouse = events => add("mouse", { view: views[0], events });
    mouse([[0, "down", 800, 300], [170, "up", 800, 300]]);
    mouse([[0, "down", 800, 300], [185, "move", 800, 300], [400, "up", 800, 300]]);
    mouse([[0, "down", 800, 300], [100, "move", 830, 310], [200, "move", 860, 330], [320, "move", 862, 331], [400, "move", 900, 200], [700, "move", 880, 180], [820, "up", 880, 180]]);
    mouse([[0, "down", 800, 300], [200, "move", 1500, 300], [600, "move", 700, 120], [900, "up", 700, 120]]);
    mouse([[0, "down", 800, 300], [250, "move", 801, 301], [700, "move", 812, 301], [1000, "up", 812, 301]]);
    return list;
  },
  async run(input) {
    const element = id => document.getElementById(id), viewport = element("map-viewport"), svg = element("regional-map");
    const real = { frame: window.requestAnimationFrame, now: performance.now, timeout: window.setTimeout, interval: window.setInterval, clearTimeout: window.clearTimeout, clearInterval: window.clearInterval };
    const later = ms => new Promise(done => real.timeout.call(window, done, ms));
    WorldMap.setAmbientEnabled(false);
    if (element("map-modal").hidden) element("map-open-button").click();
    sheetSet({ sheet: input.sheet });
    const size = async (width, height) => {
      Object.assign(viewport.style, { position: "fixed", left: "0", top: "0", flex: "none", width: width + "px", height: height + "px", minHeight: "0", maxHeight: "none", maxWidth: "none" });
      for (let i = 0; i < 40 && Math.abs(viewport.clientWidth / svg.viewBox.baseVal.width - viewport.clientHeight / svg.viewBox.baseVal.height) > 1e-4 * viewport.clientWidth / svg.viewBox.baseVal.width || i < 3; i++) await later(20);
      const { left, top } = viewport.getBoundingClientRect();
      // The page rounds the place of a wheel's turn and of a click down to whole px.
      if (left % 1 || top % 1) throw new Error(`the view is at ${left}, ${top}`);
      if (viewport.clientWidth !== width || viewport.clientHeight !== height) throw new Error(`the view is ${viewport.clientWidth} x ${viewport.clientHeight}, not ${width} x ${height}`);
    };
    await size(...input.view);
    const all = Object.keys(WorldRules.regions).filter(id => !WorldRules.getRegion(id).uncharted), entered = input.entered === "all" ? all : [input.region];
    const region = WorldRules.getRegion(input.region), at = input.place ? region.settlements.find(place => place.id === input.place) : { x: input.position[0], y: input.position[1] };
    const caravans = all.flatMap(id => WorldRules.getRegion(id).settlements).filter(place => place.kind === "Castle city").map(place => place.id);
    worldState = WorldRules.normalize({ continentVersion: 1, mapScale: 3, regionId: input.region, position: { x: at.x, y: at.y }, minutes: 600, visitedRegions: entered, caravans, timeSpeed: input.speed ?? 1 });
    WorldMap.resetView();
    const wheel = (dx, dy, shift, x, y) => { const box = viewport.getBoundingClientRect(); viewport.dispatchEvent(new WheelEvent("wheel", { bubbles: true, cancelable: true, deltaX: dx, deltaY: dy, shiftKey: shift, clientX: box.left + x, clientY: box.top + y })); };
    const read = () => {
      const box = svg.viewBox.baseVal;
      return [box.x + box.width / 2, box.y + box.height / 2, viewport.clientWidth / box.width, element("map-follow").getAttribute("aria-pressed") === "true", !element("map-zoom-out").disabled, !element("map-zoom-in").disabled];
    };
    const regionFit = () => Math.min(viewport.clientWidth / 1600, viewport.clientHeight / 1000) / 1.4;
    // As the map opens for the first time, three times a region and following, from the whole continent, whose scale is known exactly.
    const bounds = ContinentRules.bounds(), whole = Math.min(viewport.clientWidth / (bounds.x1 - bounds.x0 + 1800), viewport.clientHeight / (bounds.y1 - bounds.y0 + 1800));
    element("map-fit").click();
    wheel(0, -Math.log(3 * regionFit() / whole) / 0.0016, false, 0, 0);
    element("map-follow").click();
    const pointer = (type, target, x, y, button, buttons) => {
      const box = viewport.getBoundingClientRect();
      target.dispatchEvent(new PointerEvent(type, { bubbles: true, cancelable: true, pointerId: 1, pointerType: "mouse", clientX: box.left + x, clientY: box.top + y, button, buttons }));
    };
    let queue = [], now = 1e6, timers = [];
    const still = () => { window.requestAnimationFrame = callback => queue.push(callback); performance.now = () => now; };
    const again = () => { window.requestAnimationFrame = real.frame; performance.now = real.now; window.setTimeout = real.timeout; window.setInterval = real.interval; window.clearTimeout = real.clearTimeout; window.clearInterval = real.clearInterval; };
    const frame = ms => { now += ms; const due = queue; queue = []; for (const callback of due) callback(now); };
    const capture = viewport.setPointerCapture, captureLand = svg.setPointerCapture;
    viewport.setPointerCapture = svg.setPointerCapture = () => {};
    const here = () => { const p = WorldRules.standing(worldState); return [p.x, p.y]; };
    const step = async ([what, ...more]) => {
      if (what === "in") element("map-zoom-in").click();
      else if (what === "out") element("map-zoom-out").click();
      else if (what === "whole") element("map-fit").click();
      else if (what === "follow") element("map-follow").click();
      else if (what === "wheel") wheel(...more);
      else if (what === "size") await size(...more);
      else if (what === "arrow") viewport.dispatchEvent(new KeyboardEvent("keydown", { bubbles: true, cancelable: true, key: more[0], code: more[0] }));
      else if (what === "drag") { pointer("pointerdown", viewport, 0, 0, 2, 2); pointer("pointermove", viewport, more[0], more[1], -1, 2); pointer("pointerup", viewport, more[0], more[1], 2, 0); }
      else if (what === "go") {
        still();
        const [x, y] = here();
        worldState.destination = { x: x + 300, y }; worldState.route = [{ x: x + 300, y }];
        element("map-pause").click();
        const way = [];
        for (let i = 0; i < more[0]; i++) { frame(1000 / 60); way.push([...here(), ...read().slice(0, 2)]); }
        WorldMap.pause(false); queue = [];
        again();
        return way;
      } else throw new Error("no step " + what);
      return read();
    };
    // ---------- The marks ----------
    const drawn = selector => { const found = [...svg.querySelectorAll(selector)]; return found.length > 0 && found.every(node => { for (let up = node; up !== svg; up = up.parentNode) if (getComputedStyle(up).display === "none") return false; return true; }); };
    const scaleOf = node => Number(/scale\(([\d.]+)\)/.exec(node.getAttribute("transform"))[1]) * (node.dataset.local === "1" ? 1.4 : 1) * read()[2];
    const place = node => { const box = viewport.getBoundingClientRect(), m = node.getScreenCTM(); return [m.e - box.left, m.f - box.top]; };
    const marks = () => ({
      shown: { regions: drawn(".map-region-name"), cities: drawn(".map-settlement.is-castle .map-town-name"), towns: drawn(".map-settlement:not(.is-castle):not(.map-site) .map-town-name"), sites: drawn(".map-site .map-town-name"), kinds: drawn(".map-town-kind"), land: drawn(".map-terrain-label"), rivers: drawn(".map-river-label"), hero: drawn("#map-character") },
      sizes: { place: scaleOf(svg.querySelector(".map-settlement")) / 0.62, land: scaleOf(svg.querySelector(".map-terrain-label").closest("[data-pin]")) / 0.75, region: scaleOf(svg.querySelector(".map-region-name").closest("[data-pin]")), hero: scaleOf(element("map-character")) / 0.8 },
      at: Object.fromEntries([...["alderkeep", "millhaven"].map(id => [id, place(svg.querySelector(`#map-landscape [data-map-town="${id}"]`))]), ["GREAT ALDERWOOD", place([...svg.querySelectorAll(".map-terrain-label")].find(text => text.textContent === "GREAT ALDERWOOD"))], ["hero", place(element("map-character"))]]),
    });
    try {
      if (input.part === "camera" || input.part === "marks") {
        const seen = () => input.part === "marks" ? { camera: read(), ...marks() } : read(), result = [seen()];
        for (const one of input.do) { const said = await step(one); result.push(one[0] === "go" ? said : seen()); }
        return result;
      }
      if (input.part === "row") {
        element("map-caravan").click();
        const row = [...element("map-caravan-list").children].find(item => item.dataset.to === input.to);
        row.dispatchEvent(new PointerEvent("pointerover", { bubbles: true }));
        const pointed = read();
        element("map-caravan-close").click();
        return [pointed, read()];
      }
      if (input.part === "trip") {
        still();
        const id = input.by === "boat" ? "map-voyage" : "map-caravan-wagon";
        if (input.by === "boat") element("map-boat").click(); else { element("map-caravan").click(); element("map-caravan-list").querySelector(`[data-caravan-go="${input.by}"]`).click(); }
        const camera = read(), { duration } = WorldMap.journey(), way = [];
        for (let i = 0; i <= 20; i++) {
          if (i < 20) { frame(i ? duration / 20 : 0); const [, x, y] = /translate\((\S+) (\S+)\)/.exec(element(id).getAttribute("transform")); way.push([Number(x), Number(y)]); }
          else frame(duration);
        }
        if (WorldMap.journey()) throw new Error("the trip isn't over");
        again();
        return { camera, way, after: [read(), here()] };
      }
      // The mouse, by a clock of its own: every timer and interval of the old code runs when its time comes.
      still();
      let next = 1;
      window.setTimeout = (callback, ms) => { timers.push({ id: next, at: now + ms, callback }); return next++; };
      window.setInterval = (callback, ms) => { timers.push({ id: next, at: now + ms, every: ms, callback }); return next++; };
      window.clearTimeout = window.clearInterval = id => { timers = timers.filter(timer => timer.id !== id); };
      const start = now, asked = [], goal = () => worldState.destination ? [worldState.destination.x, worldState.destination.y] : null;
      let last = JSON.stringify(goal());
      const look = by => { const to = JSON.stringify(goal()); if (to !== last) { last = to; asked.push([Math.round(now - start), by, goal()]); } };
      const until = time => {
        for (;;) {
          const due = timers.filter(timer => timer.at <= time).sort((a, b) => a.at - b.at)[0];
          if (!due) break;
          now = due.at;
          if (due.every) due.at += due.every; else timers = timers.filter(timer => timer !== due);
          due.callback(); look("held");
        }
        now = time;
      };
      for (const [ms, what, x, y] of input.events) {
        until(start + ms);
        pointer("pointer" + what, what === "move" ? window : svg, x, y, what === "move" ? -1 : 0, what === "up" ? 0 : 1);
        if (what === "up") { const box = viewport.getBoundingClientRect(); svg.dispatchEvent(new MouseEvent("click", { bubbles: true, cancelable: true, detail: 1, clientX: box.left + x, clientY: box.top + y })); }
        look(what === "up" ? "click" : what);
      }
      until(now + 1000);
      WorldMap.pause(false); queue = []; timers = [];
      return { camera: read(), asked };
    } finally {
      again();
      viewport.setPointerCapture = capture; svg.setPointerCapture = captureLand;
      if (!element("map-caravan-panel").hidden) element("map-caravan-close").click();
    }
  },
};
