"use strict";
/* Faults of the old battle, each shown happening in the old game's own code (GM5; Docs/Game/Survey/combat-rules-a.md
   and combat-rules-b.md, their lists of faults). Run: node faults.cjs. A fault that no longer happens is said and fails
   the run: the old game changed, or the check is wrong. */
const battle = require("./kit.cjs");
const { inBattle, run } = battle;

const ORC = "forest-orc-level-8";
const top = id => run(`classCatalog.find(entry => entry.id === ${JSON.stringify(id)}).maxLevel`);
const consumable = name => run(`itemCatalog.consumables.find(entry => entry.name === ${JSON.stringify(name)}).id`);
const use = id => inBattle(`useItem(player(), player(), getItem(${JSON.stringify(id)}))`);
const effect = (who, fields) => inBattle(`${who}.effects.push(${JSON.stringify({ key: "test", name: "Test", expiresTurn: 99, ...fields })})`);
const effects = who => inBattle(`${who}.effects.map(entry => entry.type)`);
const HERO = "player()", ENEMY = "battle.actors[1]";
function fight(hero = {}, enemies = [ORC], ap = 9, target = "enemy-1") {
  battle.hero(hero);
  if (!battle.start(enemies)) throw new Error("the battle didn't start");
  battle.turn(ap, target);
  battle.log();
}
const tough = who => inBattle(`${who}.character.currentHp = 5000; ${who}.resourceMax.hp = 5000;`);

// Each returns [whether the fault happens, what was seen].
const FAULTS = {
  "1 a side's shield (incoming-damage-percent on allies) lowers no damage": () => {
    fight();
    const blow = () => { run("currentHp = 200"); return inBattle(`hurt(player(), 100, "physical", false, false, ${ENEMY}, "melee")`); };
    const bare = blow();
    inBattle(`applyTimedEffects(player(), "sanctuary", "Sanctuary", [{ type: "incoming-damage-percent", amount: -15, durationTurns: 3 }])`);
    const shielded = blow();
    return [bare === shielded, `${bare} HP without, ${shielded} with Sanctuary's -15%`];
  },
  "2 a held weapon ignores the battle's attribute bonuses": () => {
    const sword = battle.weapon("longsword", 30);
    fight({ classes: { soldier: top("soldier") }, equipment: { primaryHand: sword } });
    const read = turns => inBattle(`player().turns = ${turns}; [values(player()).strength, weaponAttackValues(player(), getItem("${sword}")).power, weaponAttackValues(player(), unarmedWeapon).power]`);
    const [before, after] = [read(0), read(5)];
    return [after[0] > before[0] && after[1] === before[1] && after[2] > before[2], `Strength ${before[0]} -> ${after[0]}, sword ${before[1]} -> ${after[1]}, unarmed ${before[2]} -> ${after[2]}`];
  },
  "3 a fighter killed at its turn's start stands up again by a heal over time": () => {
    fight();
    run("currentHp = 3");
    effect(HERO, { type: "class-poison", amount: 50, percentMaxHp: 0, ownerId: "enemy-1" });
    effect(HERO, { type: "turn-start-restore-percent", amount: 1, hp: 10 });
    inBattle("expire(player())");
    const log = battle.log();
    return [log.includes("You falls.") && run("currentHp") > 0, `${log.join(" ")} HP ${run("currentHp")}`];
  },
  "4 a new stun shortens a longer one": () => {
    fight();
    const stun = turns => { inBattle(`applyEffects(player(), ${ENEMY}, [{ type: "stun", amount: 1, durationTurns: ${turns}, recipient: "target" }], 0, "basic", "Test")`); return inBattle(`${ENEMY}.effects.find(entry => entry.type === "stun").expiresTurn`); };
    const [long, short] = [stun(3), stun(1)];
    return [short < long, `${long} turns, then ${short}`];
  },
  "5 a burn's kill has no fall line and no kill credit": () => {
    fight();
    inBattle(`${ENEMY}.character.currentHp = 1`);
    effect(ENEMY, { type: "turn-start-max-hp-loss-percent", amount: 5, startsTurn: 0 });
    inBattle(`expire(${ENEMY})`);
    const log = battle.log(), kills = inBattle("player().combatKills");
    return [inBattle(`hp(${ENEMY})`) === 0 && !log.some(line => /falls/.test(line)) && kills === 0, `${log.join(" ")} kills ${kills}`];
  },
  "6 an instant death has no fall line and no kill credit": () => {
    fight();
    battle.next(0);
    inBattle(`applyEffects(player(), ${ENEMY}, [{ type: "instant-death-per-thousand", amount: 1000, recipient: "target" }], 0, "death", "Test")`);
    const log = battle.log(), kills = inBattle("player().combatKills");
    return [inBattle(`hp(${ENEMY})`) === 0 && !log.some(line => /falls/.test(line)) && kills === 0, `${log.join(" ")} kills ${kills}`];
  },
  "7 an attacker felled by the first strike strikes on with the off hand": () => {
    const dagger = battle.weapon("dagger", 30);
    fight({ equipment: { primaryHand: dagger, offHand: dagger } });
    tough(ENEMY);
    run("currentHp = 3");
    effect(ENEMY, { type: "melee-retaliation", amount: 50 });
    battle.next(0, 0.99, 0, 0.99);
    inBattle(`attack(player(), ${ENEMY})`);
    const log = battle.log(), fell = log.indexOf("You falls.");
    return [fell >= 0 && log.slice(fell).some(line => /off-hand/.test(line)), log.join(" ")];
  },
  "8 the immunity to debuffs refuses a better healing": () => {
    const tonic = consumable("Bloodroot Tonic");
    fight({ inventory: [tonic] });
    effect(HERO, { type: "debuff-immune", amount: 1 });
    const used = use(tonic);
    return [used && !effects(HERO).includes("healing-received-percent") && run("inventory.length") === 0, `used ${used}, effects ${effects(HERO)}, ${run("inventory.length")} left`];
  },
  "9 Panacea (removes every negative effect) leaves weaker blows and spells": () => {
    const panacea = consumable("Panacea");
    fight({ inventory: [panacea] });
    inBattle(`applyEffects(${ENEMY}, player(), getItem("${consumable("Enfeebling Vial")}").effects, 0, "nature", "Enfeebling Vial")`);
    use(panacea);
    return [effects(HERO).includes("outgoing-attack-damage-percent") && effects(HERO).includes("spell-power-percent"), `left ${effects(HERO)}`];
  },
  "10 a healing penalty reaches heals only, not regeneration, drains or artifacts": () => {
    fight();
    effect(HERO, { type: "healing-received-percent", amount: -50 });
    const heal = code => { run("currentHp = 10"); inBattle(code); return run("currentHp") - 10; };
    const [spell, other] = [heal(`applyEffects(player(), player(), [{ type: "heal", amount: 40, recipient: "self" }], 0, "holy", "Test")`), heal("healHp(player(), 40)")];
    return [spell === 20 && other === 40, `at -50% a heal of 40 gives ${spell}, a regeneration of 40 gives ${other}`];
  },
  "11 an overheal barrier can shrink a bigger barrier": () => {
    fight({ classes: { lifewarden: top("lifewarden") } });
    inBattle("player().barrierHp = 100");
    inBattle(`applyEffects(player(), player(), [{ type: "heal", amount: 1, recipient: "self" }], 0, "holy", "Test")`);
    const left = inBattle("player().barrierHp");
    return [left < 100, `100 -> ${left}`];
  },
  "12 a Bulwark Potion's end takes other barriers with it": () => {
    const potion = consumable("Bulwark Potion");
    fight({ inventory: [potion] });
    inBattle("player().barrierHp = 14");
    use(potion);
    const full = inBattle("player().barrierHp");
    inBattle("player().barrierHp -= 20; player().turns = 98; expirePotionEffects(player())");
    const left = inBattle("player().barrierHp");
    return [left === 0 && full > 34, `14 + ${full - 14} from the potion, 20 taken by blows, ${left} left at its end`];
  },
  "13 at least 1 damage can be 0": () => {
    fight();
    effect(ENEMY, { type: "incoming-attack-damage-percent", amount: -10 });
    const dealt = inBattle(`hurt(${ENEMY}, 0.5, "physical", false, false, player(), "melee")`);
    return [dealt === 0, `${dealt}`];
  },
  "14 someone who arrives later has none of the battle's weather": () => {
    fight();
    inBattle(`applyWeather(player(), { durationTurns: 15, choices: [{ id: "drought", name: "Drought", effects: [{ type: "defense-percent", target: "armor", amount: -40 }] }] }, "Control Weather", "drought")`);
    inBattle(`summonFriendly(player(), { type: "summon-friendly", enemyId: "${ORC}" }, "Test")`);
    const seen = inBattle("battle.actors.map(actor => actor.effects.filter(entry => entry.weather).length)");
    return [seen[0] === 1 && seen[2] === 0, `weather effects by fighter: ${seen}`];
  },
  "15 a spell's later effects land on the dead": () => {
    fight({}, [ORC, ORC]);
    inBattle(`${ENEMY}.character.currentHp = 1`);
    inBattle(`applyEffects(player(), ${ENEMY}, [{ type: "damage", amount: 50, recipient: "target" }, { type: "stat-percent", target: "speed", amount: -10, durationTurns: 3, recipient: "target" }], 0, "fire", "Test")`);
    const log = battle.log();
    return [log.indexOf("Enemy 1 falls.") >= 0 && log.at(-1) === "Enemy 1 gains Test for 3 turns.", log.join(" ")];
  },
  "16 useless actions are paid for: Meditate at full Mana, Guard while guarding": () => {
    fight();
    const done = inBattle(`[meditate(player()), stance(player(), "Guard"), stance(player(), "Guard"), battle.ap]`);
    return [done[0] && done[2] && done[3] === 1, `${9 - done[3]} AP spent. ${battle.log().join(" ")}`];
  },
  "17 loading a battle takes the AP above the maximum": () => {
    fight({}, [ORC], 6);
    inBattle(`restore(JSON.parse(${JSON.stringify(inBattle("JSON.stringify(battle)"))}))`);
    const left = inBattle("battle.ap");
    return [left === 5, `6 -> ${left}`];
  },
  "18 a refused attack has rolled the taunt": () => {
    fight({}, [ORC, ORC], 0);
    effect("battle.actors[2]", { type: "taunt-chance", amount: 100 });
    battle.draws();
    const done = inBattle(`attack(player(), ${ENEMY})`), draws = battle.draws().length, log = battle.log();
    return [!done && draws === 1 && log.length === 1, `refused: ${!done}, ${draws} draw, ${log.join(" ")}`];
  },
  "19 with everybody stunned nobody gets the turn": () => {
    fight();
    for (const who of [HERO, ENEMY]) effect(who, { type: "stun", amount: 1, expiresTurn: 4 });
    const next = inBattle("battle.current = null; advance()?.id ?? null");
    return [next === null, `next: ${next}. ${battle.log().join(" ")}`];
  },
};

(async () => {
  await battle.ready();
  let missing = 0;
  for (const [name, check] of Object.entries(FAULTS)) {
    let result;
    try { result = check(); } catch (error) { result = [false, "the check failed: " + error.message]; }
    if (!result[0]) missing++;
    console.log(`${result[0] ? "happens      " : "DOESN'T HAPPEN"} ${name}\n               ${result[1]}`);
  }
  console.log(`${Object.keys(FAULTS).length - missing} of ${Object.keys(FAULTS).length} happen`);
  process.exitCode = missing ? 1 : 0;
})();
