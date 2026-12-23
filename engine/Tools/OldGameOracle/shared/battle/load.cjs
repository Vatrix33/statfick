"use strict";
/* The old battle in plain Node (GM5; Docs/Game/Combat.md, "How it is checked"): loads the old game's own scripts,
   unchanged, in the page's order into one context whose browser is a stub, so its rules (combat.js, app.js and the
   engines) run without Electron, about a second a start. The old game is only read; combat.js gets one line added in
   memory, inside its closure, so its private functions can be called. Other screens' scripts can be added with add (the
   towns' are, by ../town/kit.cjs), before the page's start settles, as the page itself loads them.

   Nothing is drawn, played, timed or clicked here: every element is a permissive stand-in, timers never fire. What
   needs the page (screens, waits, real saves) runs in the headless test client as before (modules with where "client").

   exports  run(code)   evaluates code in the page's global scope
            inBattle(code)   evaluates code inside combat.js's closure
            add(name)   loads one more of the page's scripts, its closure open as combat.js's is
            inside(name, code)   evaluates code inside that script's closure
            context, loaded (the scripts that loaded), storage (the stand-in localStorage)
   env      ORACLE_VERBOSE=1 lets the old game's console through */
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const ROOT = path.resolve(__dirname, "../../../../../old-game");
// The page's order (index.html), without the scripts that only draw, play or run other screens.
const SCRIPTS = ["settings", "world-region-data", "continent-shape", "continent-engine", "guild-information-engine",
  "world-engine", "encounter-engine", "guild-quest-engine", "shop-engine", "alchemy-data", "alchemy-engine",
  "forge-engine", "combat-engine", "combat-ai", "limitless-engine", "app", "combat"];

// An element that accepts whatever the page does to it: what is set can be read back, everything else is empty.
function element() {
  const store = {
    hidden: true, title: "", value: "", textContent: "", innerHTML: "", dataset: {}, children: [], childNodes: [], checked: false,
    disabled: false, files: [], options: [], offsetWidth: 0, offsetHeight: 0,
    classList: { add() {}, remove() {}, toggle() {}, contains: () => false },
    style: new Proxy({ setProperty() {}, removeProperty() {} },
      { get: (target, key) => target[key] ?? "", set: (target, key, value) => { target[key] = value; return true; } }),
  };
  const lists = ["querySelectorAll", "getElementsByClassName", "getElementsByTagName"];
  const related = ["content", "parentElement", "firstElementChild", "ownerDocument"];
  const makers = ["querySelector", "closest", "cloneNode", "appendChild", "insertBefore", "createElement", "getContext", "insertRow"];
  const nothing = () => null;
  return new Proxy(function () {}, {
    get(target, key) {
      if (key in store) return store[key];
      if (key === Symbol.toPrimitive) return () => "";
      if (key === Symbol.iterator || key === "then") return undefined;
      if (lists.includes(key)) return () => [];
      if (related.includes(key)) return store[key] = element();
      if (makers.includes(key)) return () => element();
      if (key === "getBoundingClientRect") return () => ({ left: 0, top: 0, width: 0, height: 0, right: 0, bottom: 0 });
      if (["hasAttribute", "matches", "contains"].includes(key)) return () => false;
      return nothing;
    },
    set(target, key, value) { store[key] = value; return true; },
    has: () => true,
  });
}

const known = new Map();
const find = key => { if (!known.has(key)) known.set(key, element()); return known.get(key); };
const document = {
  getElementById: id => find(id), querySelector: selector => find("q:" + selector), querySelectorAll: () => [],
  createElement: element, createElementNS: element, createDocumentFragment: element, createTextNode: element,
  addEventListener() {}, removeEventListener() {}, dispatchEvent() {}, body: element(), documentElement: element(),
  head: element(), fonts: { ready: Promise.resolve(), load: () => Promise.resolve([]) }, activeElement: null, hidden: false,
  visibilityState: "visible",
};

const storage = new Map();
const localStorage = {
  getItem: key => storage.has(key) ? storage.get(key) : null, setItem: (key, value) => storage.set(key, String(value)),
  removeItem: key => storage.delete(key), clear: () => storage.clear(), key: index => [...storage.keys()][index],
  get length() { return storage.size; },
};

// fetch from old-game/; the enemies' and classes' folders as the page's server lists them.
async function fetchFile(url) {
  const name = decodeURIComponent(String(url).split("?")[0]), file = path.join(ROOT, name);
  if (["enemies", "classes"].includes(name.replace(/\/$/, ""))) {
    const files = fs.readdirSync(file).filter(entry => entry.endsWith(".json"));
    return { ok: true, status: 200, json: async () => files,
      text: async () => files.map(entry => `<a href="${encodeURIComponent(entry)}">${entry}</a>`).join("") };
  }
  if (!fs.existsSync(file)) return { ok: false, status: 404, text: async () => "", json: async () => { throw new Error("404 " + name); } };
  const text = fs.readFileSync(file, "utf8");
  return { ok: true, status: 200, headers: { get: () => null }, text: async () => text, json: async () => JSON.parse(text) };
}

const quiet = () => {};
const say = process.env.ORACLE_VERBOSE ? console : { log: quiet, warn: quiet, error: quiet };
const observer = class { observe() {} unobserve() {} disconnect() {} };
const page = {
  document, localStorage, sessionStorage: localStorage, fetch: fetchFile,
  console: { log: say.log, warn: say.warn, error: say.error, info: quiet, debug: quiet },
  setTimeout: () => 0, clearTimeout: quiet, setInterval: () => 0, clearInterval: quiet, requestAnimationFrame: () => 0,
  cancelAnimationFrame: quiet, queueMicrotask, structuredClone, AbortController, URL, URLSearchParams, TextEncoder, TextDecoder, Intl,
  crypto: globalThis.crypto, btoa, atob, matchMedia: () => ({ matches: false, addEventListener: quiet, addListener: quiet }),
  addEventListener: quiet, removeEventListener: quiet, dispatchEvent: quiet, scrollTo: quiet, getComputedStyle: element,
  innerWidth: 1280, innerHeight: 800, devicePixelRatio: 1, performance: { now: () => 0 }, history: { replaceState: quiet, pushState: quiet },
  location: { href: "http://x/", search: "", hash: "", pathname: "/", protocol: "http:", reload: quiet },
  navigator: { userAgent: "x", language: "en" }, alert: quiet, confirm: () => true, prompt: () => "1", assetVersion: "x",
  Blob: class {}, FileReader: class {}, Image: class {}, Audio: class {}, Path2D: class {}, HTMLElement: class {}, Element: class {}, Node: class {},
  ResizeObserver: observer, IntersectionObserver: observer, MutationObserver: observer,
  Event: class { constructor(type) { this.type = type; } },
  CustomEvent: class { constructor(type, options) { this.type = type; this.detail = options?.detail; } },
  DOMParser: class {
    parseFromString(html) {
      return { querySelectorAll: () => [...html.matchAll(/href="([^"]+)"/g)].map(match => ({ getAttribute: () => match[1], href: match[1] })) };
    }
  },
};
page.window = page.self = page.globalThis = page;
/* A context with its own plain global object where Node has it (22.8 on): in the older kind every look at a global passes
   through Node, and the scenes take several times as long. The results are the same. */
const own = vm.constants?.DONT_CONTEXTIFY;
const context = own ? Object.assign(vm.createContext(own), page) : vm.createContext(page);
if (own) context.window = context.self = context.globalThis = context;

const loaded = [];
context.__inside = {};
// Loads a script of the page; open adds the line that evaluates code inside its closure, the last thing in it.
function add(name, open = true) {
  let source = fs.readFileSync(path.join(ROOT, "scripts", name + ".js"), "utf8");
  if (open) {
    const end = source.lastIndexOf("})();");
    if (end < 0) throw new Error(name + ".js no longer ends with its closure's call");
    source = source.slice(0, end) + `\nwindow.__inside[${JSON.stringify(name)}] = code => eval(code);\n` + source.slice(end);
  }
  vm.runInContext(source, context, { filename: name + ".js" });
  loaded.push(name);
}
for (const name of SCRIPTS) add(name, name === "combat");
const inside = (name, code) => context.__inside[name](code);

module.exports = { context, loaded, storage, add, inside, run: code => vm.runInContext(code, context), inBattle: code => inside("combat", code) };
