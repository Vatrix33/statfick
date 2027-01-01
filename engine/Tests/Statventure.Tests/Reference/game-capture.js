// Captures game UI states: markup, styles, environment and every element's layout box.
// Two sets: uiCapture, the game's screens (game-ui), and mapCapture, the old map window's states (game-ui-map; GM4 step A4).
async function uiCapture() { return captured(captureInner); }
async function mapCapture() { return captured(captureMap); }
async function captured(capture) {
  try { return await capture(); } catch (error) { if (String(error.message).startsWith("OUT")) throw error; throw new Error((error.stack || String(error)).slice(0, 3000)); }
}
// What both sets share: the page made ready, the hero, and snap, which stores a state as it stands.
// keepSvg: the freeze leaves the transform attributes inside inline SVG alone (the map's marks are placed by them).
async function prepareCapture({ keepSvg = false } = {}) {
  const wait = ms => new Promise(resolve => setTimeout(resolve, ms));
  await waitForSourceFiles();
  const freeze = document.createElement("style");
  freeze.id = "statventure-freeze";
  const still = "animation: none !important; transition: none !important;", untransformed = "transform: none !important; translate: none !important; rotate: none !important; scale: none !important;";
  freeze.textContent = keepSvg
    ? `*, *::before, *::after { ${still} caret-color: transparent !important; } :not(svg *), *::before, *::after { ${untransformed} }`
    : `*, *::before, *::after { ${still} ${untransformed} caret-color: transparent !important; }`;
  if (window.BattleStage) window.BattleStage.enabled = () => false;
  if (window.GameSettings) window.GameSettings.enemyDelay = () => 1e9;
  const F = ForgeRules;
  const sword = F.encode(F.generate({ type: "longsword", level: 30, source: "shop", random: () => 0.5 }));
  const plate = F.encode(F.generateArmor({ type: "full-plate", level: 30, source: "shop", random: () => 0.5 }));
  const c = { ...defaultCharacter(), name: "Ser Alrik", raceId: "human", level: 30, editingEnabled: false, inventory: [sword, plate], equipment: { ...defaultEquipment, primaryHand: sword, armor: plate }, knownSpells: ["spell-bolt-basic-damage"] };
  const apply = async (changes = {}) => { applyCharacter(normalizeCharacter({ ...c, ...changes })); await wait(500); };
  await apply();
  const q = v => Math.round(v * 64) / 64;
  const states = [];
  async function snap(name) {
    document.head.append(freeze);
    await wait(150);
    for (const el of document.querySelectorAll("input")) {
      if (el.type === "checkbox" || el.type === "radio") el.toggleAttribute("checked", el.checked);
      else if (el.type !== "file") el.setAttribute("value", el.value);
    }
    for (const el of document.querySelectorAll("option")) el.toggleAttribute("selected", el.selected);
    window.scrollTo(0, 0);
    // Adjacent text nodes would come back as one from the markup: merge them (layout is unchanged).
    document.body.normalize();
    // The screenshot first, the page measured straight after it (a live page may change while a screenshot is taken).
    await window.statFickDesktop.captureTestScreen("ui-" + name, innerWidth, innerHeight);
    const all = [document.documentElement, document.body, ...document.body.querySelectorAll("*")];
    const inSvg = el => el.closest("svg") && el.tagName.toLowerCase() !== "svg";
    const elements = all.map(e => {
      if (inSvg(e)) return null;
      const r = e.getBoundingClientRect();
      const row = [e.tagName.toLowerCase(), q(r.x), q(r.y), q(r.width), q(r.height)];
      if (e.scrollTop || e.scrollLeft) row.push(e.scrollLeft, e.scrollTop);
      return row;
    });
    const texts = [];
    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    for (let node = walker.nextNode(); node; node = walker.nextNode()) {
      if (node.parentElement && node.parentElement.closest("svg, script, style")) { texts.push(null); continue; }
      // Empty text nodes don't survive serialization: leave them out on both sides.
      if (node.data.length === 0) continue;
      const range = document.createRange();
      range.selectNodeContents(node);
      texts.push([node.data.slice(0, 24), ...[...range.getClientRects()].map(r => [q(r.x), q(r.y), q(r.width), q(r.height)])]);
    }
    // What the pointer hits on a 10 px grid (from 5, 5): the element's index in the list above
    // (inline SVG parts count as their svg), -1 for nothing.
    const index = new Map(all.map((e, i) => [e, i]));
    const hits = [];
    for (let y = 5; y < innerHeight; y += 10)
      for (let x = 5; x < innerWidth; x += 10) {
        let hit = document.elementFromPoint(x, y);
        if (hit && inSvg(hit)) hit = hit.closest("svg");
        hits.push(hit ? (index.has(hit) ? index.get(hit) : -2) : -1);
      }
    // Where the marks inside inline SVG stand (the captured layout leaves them out): the parts with an id and the texts, those that show.
    const marks = !keepSvg ? undefined : all.filter(e => inSvg(e) && (e.id || e.tagName === "text") && e.checkVisibility({ visibilityProperty: true })).map(e => {
      const r = e.getBoundingClientRect();
      return [e.id || e.textContent, q(r.x), q(r.y), q(r.width), q(r.height)];
    }).filter(row => row[3] > 0 && row[4] > 0);
    const images = {};
    for (const img of document.querySelectorAll("img")) if (img.naturalWidth) images[img.getAttribute("src")] = [img.naturalWidth, img.naturalHeight];
    const styles = [...document.querySelectorAll("style")].filter(s => s !== freeze).map(s => s.textContent);
    const attrs = el => Object.fromEntries([...el.attributes].map(a => [a.name, a.value]));
    // The viewport unrounded (CSS px): a frame's size in whole device pixels over the device scale.
    const probe = document.createElement("div");
    probe.style.cssText = "position:fixed;left:0;top:0;width:100vw;height:100vh;visibility:hidden;pointer-events:none";
    document.documentElement.append(probe);
    const box = probe.getBoundingClientRect();
    const viewport = [box.width, box.height];
    probe.remove();
    states.push({ name, width: innerWidth, height: innerHeight, viewport, html: attrs(document.documentElement), body: attrs(document.body), markup: document.body.innerHTML, styles, images, elements, texts, hits, marks, reducedMotion: matchMedia("(prefers-reduced-motion: reduce)").matches });
    freeze.remove();
  }
  // The page's scripts are asked for with the time the game started (?v=…): without it two runs give the same bytes.
  if (keepSvg) for (const script of document.querySelectorAll("script[src]")) script.setAttribute("src", script.getAttribute("src").replace(/\?v=\d+$/, ""));
  const done = () => { throw new Error("OUT" + JSON.stringify({ userAgent: navigator.userAgent, devicePixelRatio, states })); };
  return { wait, apply, snap, done };
}
async function captureInner() {
  const { wait, snap, done } = await prepareCapture();
  const click = async id => { document.getElementById(id).click(); await wait(400); };
  const closeAll = async () => { for (const layer of document.querySelectorAll(".modal-layer")) layer.hidden = true; if (window.updateModalState) updateModalState(); await wait(200); };
  await snap("sheet");
  for (const [name, id] of [["inventory", "inventory-open-button"], ["spellbook", "spellbook-open-button"], ["classes", "classes-open-button"], ["skills", "skills-open-button"], ["passives", "passives-open-button"], ["settings", "settings-open-button"], ["companions", "companions-open-button"]]) {
    await click(id); await snap(name); await closeAll();
  }
  // The shop rolls its stock with Math.random as it opens: a fixed seed gives every run (the
  // captures and the layer traces are separate runs) the same stock.
  const random = Math.random;
  let seed = 0x5eed;
  Math.random = () => { seed = (seed + 0x6d2b79f5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
  try { Shop.open("blacksmith"); } finally { Math.random = random; }
  await wait(400); await snap("shop"); await closeAll();
  // The map charts the region you're in a slice per frame (port task 8: "Charting …" shown meanwhile): wait until it is done.
  await click("map-open-button");
  for (let i = 0, done = 0; i < 400 && done < 5; i++) { await wait(50); done = document.getElementById("map-charting")?.hidden ? done + 1 : 0; }
  await wait(800); await snap("map"); await closeAll();
  // startEncounter(enemyNames, openingNote, guildObjective, sparkling): no guild objective, no sparkling foes.
  await Combat.startEncounter(["Bandit", "Bandit Archer"], "UI capture"); await wait(1500); await snap("combat");
  done();
}
// The old map window's states that uiCapture's "map" doesn't show (GM4 step A4; Docs/Game/World.md, "How it works").
async function captureMap() {
  const { wait, apply, snap: store, done } = await prepareCapture({ keepSvg: true });
  const get = id => document.getElementById(id);
  // The map runs on performance.now and its frames' times. Both stand still here and move only by hand: a trip stays at
  // its moment, the waves lie still, and what the map paints a slice per frame is painted whole, however slow the machine.
  const nextFrame = requestAnimationFrame.bind(window);
  let time = Math.ceil(performance.now());
  performance.now = () => time;
  window.requestAnimationFrame = callback => nextFrame(() => callback(time));
  // Until the land is painted: no "Charting …", and the same picture six times in a row, each after two frames.
  async function painted() {
    for (let i = 0, same = 0, last = ""; i < 600; i++) {
      await new Promise(resolve => nextFrame(() => nextFrame(resolve)));
      await wait(50);
      const land = get("map-terrain").toDataURL();
      same = get("map-charting").hidden && land === last ? same + 1 : 0;
      last = land;
      if (same === 6) return;
    }
    throw new Error("the map was never painted");
  }
  const click = async id => { get(id).click(); await painted(); };
  const open = () => click("map-open-button");
  const close = async () => { document.querySelector("#map-modal .modal-close").click(); await wait(200); };
  // Nothing has the focus: whether its ring shows would hang on whether the window has it, which differs by harness.
  const snap = name => { document.activeElement?.blur(); return store(name); };
  const check = (holds, what) => { if (!holds) throw new Error("the map capture: " + what); };
  // Sizes in multiples of 20 px are whole device pixels at 1.65 too, as the new game's own fixtures have them.
  const resize = async (width, height) => {
    await window.statFickDesktop.captureTestScreen("resize", width, height);
    check(innerWidth === width && innerHeight === height, `the window is ${innerWidth} × ${innerHeight}, not ${width} × ${height}`);
  };
  await resize(1440, 960);
  // Either side of the window's break: at 650 px and less the header, the toolbar and the footer take the narrow layout.
  await open();
  for (const width of [660, 640]) { await resize(width, 960); await painted(); await snap("map-width-" + width); }
  await resize(1440, 960);
  await close();
  // A traveller with eight regions entered, seven caravans open and a carriage, with a new hero's 5 gold.
  const ENTERED = ["alder-vale", "stoneveil-foothills", "verdant-reach", "sunward-coast", "cinder-isle", "stormwake-hills", "gloamfen-marsh", "mirrormere-basin"];
  const standing = (regionId, townId, minutes, visitedRegions = ENTERED) => apply({ worldState: {
    ...WorldRules.normalize(), regionId, position: WorldRules.settlementsForRegion(regionId).find(place => place.id === townId), minutes, visitedRegions,
    caravans: ["alderkeep", "crownspire", "greenwatch", "westport", "stormhold", "mirewatch", "lakespire"], carriage: { owned: true, active: false, parkedAt: null },
  } });
  // A trip held at a share of its time (the way itself is eased).
  async function underWay(share) {
    const journey = WorldMap.journey();
    check(journey, "no trip under way");
    time += journey.duration * share;
    await painted();
    check(get(journey.element).dataset.progress === share.toFixed(3), "the trip isn't at its moment");
  }
  // The caravan's list in Alderkeep, the pointer on Stormhold's row (its road shown), the farthest too dear; then that trip.
  await standing("alder-vale", "alderkeep", 11 * 1440 + 9 * 60);
  await open();
  await click("map-caravan");
  const row = document.querySelector('#map-caravan-list li[data-to="stormhold"]');
  row.dispatchEvent(new PointerEvent("pointerover", { bubbles: true, pointerType: "mouse" }));
  await painted();
  check(row.classList.contains("is-previewed") && document.querySelector("#map-caravan-list button:disabled"), "the caravan's list");
  await snap("map-caravan-list");
  row.querySelector("button").click();
  await underWay(0.6);
  await snap("map-caravan-trip");
  await close();
  // The boat from Seabridge to Emberhaven.
  await standing("sunward-coast", "seabridge", 11 * 1440 + 9 * 60);
  await open();
  get("map-boat").click();
  await underWay(0.6);
  await snap("map-boat-trip");
  await close();
  // Night in Alderkeep, at the closest zoom and over the whole continent. The lanterns are lit only for a region painted
  // before the map is opened, so it is opened twice.
  await standing("alder-vale", "alderkeep", 11 * 1440 + 23 * 60);
  await open();
  while (!get("map-zoom-in").disabled) await click("map-zoom-in");
  await close();
  await open();
  check(document.querySelector("#map-lanterns circle"), "no lanterns");
  await snap("map-night-town");
  await click("map-fit");
  await snap("map-night");
  await close();
  // On foot from Alderkeep to Millhaven, under way and then paused, both ends in view. A frame walks at most 0.2 s of real
  // time, so the clock goes on in such steps. No encounter is rolled before 126 minutes of travel. Three regions entered: close
  // up the old map keeps three painted (KEEP_WORLDS), and with a fourth entered near the view it charts them by turns for ever.
  await standing("alder-vale", "alderkeep", 11 * 1440 + 9 * 60, ENTERED.slice(0, 3));
  await open();
  for (let i = 0; i < 7; i++) await click("map-zoom-in");
  get("map-destinations").querySelector('[data-map-town="millhaven"]').click();
  for (let i = 0; i <= 14; i++) { if (i) time += 200; for (let j = 0; j < 3; j++) await new Promise(nextFrame); }
  await painted();
  check(document.querySelector("#map-character.is-travelling") && !worldState.pendingEncounter, "no journey under way");
  await snap("map-journey");
  await click("map-pause");
  await snap("map-journey-paused");
  await close();
  done();
}
