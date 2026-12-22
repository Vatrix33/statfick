// The old game's own music.js played live on an OfflineAudioContext (Docs/Audio.md, "The region crossfade"): main.cjs
// loads this into the page with the script's text (`oldMusicSource`) and music-composer.js. music.js runs as it is, with
// stand-ins for what it reads from the page: its context is `ctx`, always "running" (a suspended one plays nothing, and the
// render is suspended whenever the script runs); its timers run on the context's clock, each through `at`, at the first
// quantum at or after its time; its themes are `specs`, those marked `battle` played as battles, the others as regions.
// region(id) is a border crossed (or the page shown again), battle(id) a battle's start, hide() the page hidden; each calls
// music.js's own sync, as the old game's map and combat do.
window.oldMusic = (ctx, at, specs) => {
  Object.defineProperty(ctx, "state", { get: () => "running" });
  const world = { regionId: null }, listeners = {};
  const regions = Object.fromEntries(specs.filter(spec => !spec.battle).map(spec => [spec.id, {}]));
  let fight = null;
  const view = {
    AudioContext: function () { return ctx; },
    MusicComposer: window.MusicComposer,
    MusicThemes: { all: () => specs },
    WorldRules: { regions, getRegion: id => regions[id] },
    Combat: { active: () => fight !== null, musicTheme: () => fight },
  };
  const page = { hidden: false, getElementById: () => null, addEventListener: (type, fn) => { listeners[type] = fn; } };
  const storage = { getItem: () => "1", setItem: () => {} };
  const after = (fn, ms) => at(ctx.currentTime + ms / 1000, fn);
  const every = (fn, ms) => {
    const timer = { running: true };
    const next = () => after(() => { if (timer.running) { fn(); next(); } }, ms);
    next();
    return timer;
  };
  const clear = timer => { if (timer) timer.running = false; };
  new Function("window", "document", "localStorage", "setInterval", "clearInterval", "setTimeout", "worldState", window.oldMusicSource)(
    view, page, storage, every, clear, after, world);
  listeners.pointerdown(); // The first click, which makes the audio context.
  return {
    region: id => { world.regionId = id; fight = null; page.hidden = false; view.Music.sync(); },
    battle: id => { fight = id; view.Music.sync(); },
    hide: () => { page.hidden = true; listeners.visibilitychange(); },
  };
};
