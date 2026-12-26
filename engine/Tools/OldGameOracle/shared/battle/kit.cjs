"use strict";
/* What a check of the old battle's rules needs, over load.cjs: a hero, a battle, scripted draws, the log.

     const battle = require("./kit.cjs");
     await battle.ready();                                  // the data files read, Math.random replaced
     battle.hero({ level: 30, classes: { soldier: 4 } });   // full HP and Mana
     battle.start(["forest-orc-level-8"]);                  // the hero is battle.actors[0], the first enemy [1]
     battle.next(0, 0.99);                                  // the next draws; after them every draw is 0.5
     battle.source(() => 0.25);                             // … or this source's
     battle.inBattle("attack(player(), battle.actors[1])");
     battle.draws();                                        // what was drawn since the last look
     battle.log();                                          // the log's lines since the last look */
const old = require("./load.cjs");
const { run, inBattle } = old;

const ATTRIBUTES = { strength: 50, vitality: 60, mind: 40, dexterity: 40, intelligence: 40, wisdom: 30, speed: 50, luck: 20 };
const EMPTY = { primaryHand: null, offHand: null, armor: null, artifact1: null, artifact2: null };

/** Waits for the page's start to settle, loads the enemies and scripts Math.random. */
async function ready() {
  for (let turn = 0; turn < 200; turn++) await new Promise(resolve => setImmediate(resolve));
  await inBattle("ensureEnemiesLoaded()");
  run("globalThis.__draws = []; globalThis.__next = []; globalThis.__source = () => 0.5;"
    + "Math.random = () => { const value = __next.length ? __next.shift() : __source(); __draws.push(value); return value; };");
}

/** The hero as given (no attribute points or active skills), its HP and Mana full. */
function hero({ stats = ATTRIBUTES, level = 30, race = "human", classes = {}, equipment = {}, inventory = [], spells = [] } = {}) {
  const json = JSON.stringify;
  run(`level = ${level}; stats = ${json(stats)}; selectedRaceId = ${json(race)}; classLevels = ${json(classes)}; activeSkills = {};`
    + `equipment = ${json({ ...EMPTY, ...equipment })}; inventory = ${json(inventory)}; knownSpells = ${json(spells)}; exp = 0; currentHp = 1e9; currentMana = 1e9;`);
  run("currentHp = calculateMaxHpWithArtifacts(currentStats()); currentMana = calculateMaxManaWithEffects(currentStats());");
}

/** A new battle with the enemies of these ids; false when the old game refuses it. */
function start(ids) {
  inBattle("if (battle) { battle.active = false; battle = null; }");
  const started = inBattle(`startRoster(${JSON.stringify(ids)}.map(id => enemyDefinitions.find(enemy => enemy.id === id)))`);
  run("__draws.length = 0");
  return started;
}

/** The hero's turn with this many AP, a target chosen. */
const turn = (ap = 5, target = "enemy-1") => inBattle(`battle.current = "player"; battle.ap = ${ap}; battle.targetId = ${JSON.stringify(target)};`);

module.exports = {
  ...old, ready, hero, start, turn,
  /** A forged weapon's id: a type and a level, every other draw at half. */
  weapon: (type, level) => run(`ForgeRules.encode(ForgeRules.generate({ type: ${JSON.stringify(type)}, level: ${level}, random: () => 0.5 }))`),
  armor: (type, level) => run(`ForgeRules.encode(ForgeRules.generateArmor({ type: ${JSON.stringify(type)}, level: ${level}, random: () => 0.5 }))`),
  source: make => { old.context.__source = make; },
  next: (...draws) => run(`__next = ${JSON.stringify(draws)}`),
  draws: () => run("__draws.splice(0)"),
  log: () => inBattle("battle.log.splice(0)"),
};
