"use strict";
/* Faults of the old battle, each shown happening in the old game's own code, under the numbers of Docs/Game/Combat.md,
   "Faults of the old game" (21, 23 and 24 aren't here: a real load of the page, and the AI's inner values). Run: node
   faults.cjs. A fault that no longer happens is said and fails the run: the old game changed, or the check is wrong. */
const battle = require("./kit.cjs");
const { inBattle, run } = battle;

const ORC = "forest-orc-level-8";
const top = id => run(`classCatalog.find(entry => entry.id === ${JSON.stringify(id)}).maxLevel`);
const consumable = name => run(`itemCatalog.consumables.find(entry => entry.name === ${JSON.stringify(name)}).id`);
const use = id => inBattle(`useItem(player(), player(), getItem(${JSON.stringify(id)}))`);
const masterwork = key => run(`ForgeRules.encode(ForgeRules.generateMasterwork({ key: ${JSON.stringify(key)}, level: 50 }))`);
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
  "20 the dead are struck again, and an Undead rolls its save anew": () => {
    fight({ race: "undead" });
    run("currentHp = 1");
    battle.next(0.99, 0);
    inBattle("directDamage(player(), 10, false, \"physical\", battle.actors[1])");
    const dead = run("currentHp");
    inBattle("directDamage(player(), 10, false, \"physical\", battle.actors[1])");
    return [dead === 0 && run("currentHp") === 1, `${dead} HP, struck again: ${run("currentHp")} HP. ${battle.log().join(" ")}`];
  },
  "22 the AI counts changes to Mind as nothing, also for a spell that lives on Mind": () => {
    fight();
    const spell = run("spells.find(entry => entry.primary?.key === \"mind\").id");
    run(`knownSpells = [${JSON.stringify(spell)}]`);
    const worth = stat => inBattle(`timedEffectUtility(player(), player(), { type: "stat-percent", target: "${stat}", durationTurns: 3 }, 20)`);
    const [mind, intelligence] = [worth("mind"), worth("intelligence")];
    return [mind === 0 && intelligence > 0, `+20% Mind is worth ${mind}, +20% Intelligence ${intelligence}, knowing ${spell}`];
  },
  "25 Kugelblitz's dearer spells end before the marked enemy's next turn": () => {
    const bow = masterwork("kugelblitz");
    fight({ equipment: { primaryHand: bow, offHand: bow } });
    tough(ENEMY);
    battle.next(0, 0.99);
    inBattle(`attack(player(), ${ENEMY})`);
    const marked = effects(ENEMY).includes("spell-cost-percent");
    inBattle(`battle.current = null; ${ENEMY}.counter = 999; player().counter = 0`);
    const turn = inBattle("advance()?.id");
    return [marked && turn === "enemy-1" && !effects(ENEMY).includes("spell-cost-percent"), `marked: ${marked}; on ${turn}'s turn the mark is ${effects(ENEMY).includes("spell-cost-percent") ? "there" : "gone"}`];
  },
  "26 Vampiric armor heals an Undead": () => {
    let armor = null;
    for (let seed = 1; seed < 4000 && !armor; seed++) {
      const id = run(`(() => { let state = ${seed * 7919}; const random = () => { state = (state * 1103515245 + 12345) % 2147483648; return state / 2147483648; };`
        + `return ForgeRules.encode(ForgeRules.generateArmor({ type: "leather-armor", level: 75, source: "loot", allowVampiric: true, random })); })()`);
      if (run(`getItem(${JSON.stringify(id)}).lifesteal`) > 0) armor = id;
    }
    fight({ race: "undead", level: 75, equipment: { armor } });
    tough(ENEMY);
    run("currentHp = 20; stats.strength = 400");
    battle.next(0, 0.99);
    inBattle(`attack(player(), ${ENEMY})`);
    const drained = battle.log().find(line => /through Vampiric armor/.test(line)) ?? "";
    run("currentHp = 20");
    inBattle(`applyEffects(player(), player(), [{ type: "heal", amount: 40, recipient: "self" }], 0, "blood", "Test")`);
    return [/drinks [1-9]/.test(drained) && run("currentHp") === 20, `${drained} A heal of 40: 20 -> ${run("currentHp")}`];
  },
  "27 a heal goes around the Connected Balancer": () => {
    fight({ level: 60, equipment: { armor: masterwork("connected-balancer") } });
    const heal = code => { run("currentHp = 10"); inBattle(code); return run("currentHp") - 10; };
    const [spell, other] = [heal(`applyEffects(player(), player(), [{ type: "heal", amount: 40, recipient: "self" }], 0, "holy", "Test")`), heal("healHp(player(), 40)")];
    return [spell === 40 && other === 20, `a heal of 40 gives ${spell}, a regeneration of 40 gives ${other}`];
  },
  "28 Peace and Balance doesn't stop the Demon Lord's aura on Speed": () => {
    const staff = masterwork("peace-and-balance");
    fight({ equipment: { primaryHand: staff, offHand: staff } });
    const speed = () => inBattle("values(player()).speed");
    const free = speed();
    inBattle(`${ENEMY}.character.classLevels = { "demon-lord": 2 }`);
    const aura = speed();
    return [aura < free, `Speed ${free} -> ${aura}`];
  },
  "29 the picker checks another Mana cost than the cast": () => {
    fight();
    const spell = run("spells.find(entry => entry.manaCost >= 10 || entry.cost >= 10).id");
    effect(HERO, { type: "spell-cost-percent", amount: 50 });
    const [picker, cast] = inBattle(`[withActor(player(), () => calculateSpellManaCost(getSpell("${spell}"))), forecastSpellCost(player(), getSpell("${spell}"))]`);
    return [picker !== cast, `${spell} with half the cost: the picker checks ${picker} Mana, the cast takes ${cast}`];
  },
  "30 a skill's own stun lasts a turn longer than it says": () => {
    const found = run(`(() => { for (const entry of classCatalog) for (const level of entry.levels) for (const skill of [...(level.skills || []), ...(level.effects || [])])`
      + `for (const backlash of skill.onExpireEffects || []) if (backlash.type === "stun") return { id: entry.id, name: skill.name, turns: backlash.durationTurns || 1 }; return null; })()`);
    fight({ classes: { [found.id]: top(found.id) } });
    const key = inBattle(`classSkillKey(skillsOf(player()).find(entry => entry.name === ${JSON.stringify(found.name)}))`);
    inBattle(`activeSkills = { ${JSON.stringify(key)}: { active: true } }; player().skillExpiry = { ${JSON.stringify(key)}: player().turns + 1 }; battle.current = null; ${ENEMY}.counter = 0`);
    let lost = 0;
    for (let turn = 0; turn < 40; turn++) {
      const next = inBattle("battle.current = null; advance()?.id");
      lost += battle.log().filter(line => line.startsWith("You is stunned")).length;
      if (next === "player") break;
    }
    return [lost > found.turns, `${found.name}: ${found.turns} said, ${lost} lost`];
  },
  "31 a splash counts the attacker's bonuses twice": () => {
    const bow = masterwork("kugelblitz");
    const splash = percent => {
      fight({ equipment: { primaryHand: bow, offHand: bow } }, [ORC, ORC]);
      inBattle(`for (const foe of battle.actors.slice(1)) { foe.character.currentHp = 5000; foe.resourceMax.hp = 5000; foe.character.equipment = {}; foe.naturalArmor = 0; foe.baseArmor = 0; foe.character.classLevels = {}; }`);
      inBattle(`battle.kingsBanner = { player: { damage: ${percent}, armor: 0 } }`);
      battle.next(0, 0.9999);
      inBattle(`attack(player(), ${ENEMY})`);
      return inBattle("battle.actors.slice(1).map(foe => 5000 - foe.character.currentHp)");
    };
    const [plain, boosted] = [splash(0), splash(50)];
    const share = ([blow, other]) => other / blow;
    return [share(boosted) > share(plain) * 1.3, `blow and splash ${plain.join(" and ")}, at +50% ${boosted.join(" and ")}`];
  },
  "32 equipment can be changed on an enemy's turn, for nothing": () => {
    const sword = battle.weapon("longsword", 30);
    fight({ inventory: [sword] });
    inBattle(`battle.current = "enemy-1"`);
    run(`equipItem(getItem(${JSON.stringify(sword)}), "primaryHand")`);
    return [run("equipment.primaryHand") === sword && inBattle("battle.ap") === 9, `the hand holds ${run("getItem(equipment.primaryHand)?.name")}, AP ${inBattle("battle.ap")} of 9`];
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
