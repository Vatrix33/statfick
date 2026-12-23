"use strict";
/* Whole scenes of the old battle (GM5 step A1; Docs/Game/Combat.md, "How it works", step A1), over kit.cjs. A scene is
   plain data, so the port's tests play the same one:

     { "party": [fighter, …],      the hero first (id "player"), then companions ("ally-1", "ally-2", …)
       "enemies": [fighter, …],    "enemy-1", "enemy-2", …
       "seed": 123,                the draws' source: short draws (thousandths) from mulberry32
       "sparkling": [index, …], "objective": "hunt",      (optional)
       "actions": [{ "do": …, "target": id, "key": item id }, …] }     each by the fighter whose turn it is;
                                   with "pick": n in place of a target, the n-th foe still standing (counted round)

   A fighter: { race, level, attributes, equipment: { primaryHand, offHand, armor, artifact1, artifact2 }, items: [id, …],
   bonuses, hp, mana (as they start, at most the maximum; full without them), effects (timed effects put on it once the battle runs), state
   (fields of FIELDS set then too: a barrier, AP that wait to be lost) }; an enemy
   also: name, id, element, attackElement, resistances, naturalWeapon, baseArmor, maxHpPercent, maxManaPercent,
   turnStartManaPercent, unique, inert, drops, noDropItems, spells.

   What an action may be: attack, item, skill, guard, evade, meditate, run, end (the turn), ai (the fighter's own choice), and
   for the tests' sake "values" (the target's numbers) and "forecast" (the next ten turns), at which nothing happens.

   Classes (step A8): a fighter's "classes" are the old game's own, { class id: level }, with "bloodSupplies" and "purse" ({ silver,
   gold, platinum }) if a skill needs them. A skill is { "do": "skill", "key": "class:skill" } with a target, a pick or, for an
   ally, "friend": n (the n-th other of the side); "option" is what it foretells. With "any": n in place of a key it is the n-th
   of those the fighter has (counted round; "used" in the step), on a friend or a foe as it needs. The scene's "minutes" are the world's clock. As
   soon as somebody has a class each step also has what the classes changed: CLASS_FIELDS, the skills' states, Blood Supplies and Ki.

   play(scene) gives { start, steps }: each step { ok, draws, current, ap, fighters, log } with the draws it took, the
   log's lines, and by id each fighter that changed with only the fields that did (of those a battle writes: FIELDS; null
   for one taken away; at the start a field that is 0, false or empty is left out); "result" once the battle is over, with
   what it earned (experience and silver of the fallen, the loot, the purse, each hero's experience). A step in which the old game itself
   failed is { broke } and the last. The action is followed by refresh(), as the page's own is, so falls, rewards and the outcome are in it. */
const battle = require("./kit.cjs");
const { mulberry32 } = require("../sheet-cases.cjs");
const { run, inBattle, context } = battle;

const json = JSON.stringify;
const plain = value => JSON.parse(json(value));
const ATTRIBUTES = ["strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck"];
const ELEMENTS = ["physical", "basic", "fire", "water", "holy", "lightning", "blood", "dark", "ice", "earth", "wind", "nature", "death"];
const SLOTS = { primaryHand: null, offHand: null, armor: null, artifact1: null, artifact2: null };

// What a battle writes on a fighter (Docs/Game/Survey/combat-rules-a.md, 1.3 and 1.4), beside HP and Mana.
const FIELDS = ["counter", "turns", "alive", "effects", "barrierHp", "firstHitGuarded", "deathSaveUsed", "fallNoted", "wardensBellRung",
  "raceState", "equipmentCharges", "avalancheCounters", "equipmentSummons", "damageTaken", "damageHistory", "lastDamageElement",
  "critMisses", "critChain", "fifthAttackCount", "firstStrikeUsed", "phantomStepBonus", "riposteTurn", "echoTurn", "firstLightSpent",
  "currentTurnAttackTargetIds", "previousTurnAttackTargetIds", "trapApLoss", "rootedAp", "staggerAp", "lastStunnedTurn", "combatKills", "turnActionCount",
  "resourceMax", "summoned", "summonerId", "summonDurationTurns", "naturalArmor"];

// What only classes write, looked at in scenes with classes.
const CLASS_FIELDS = ["skillExpiry", "skillTurnUses", "predictions", "standardAura"];
let withClasses = false;

let ready = null;
// The page isn't drawn after each action (its cards and its forecast of ten turns are most of a scene's time, and change
// nothing but the target the page preselects, which a scene names itself).
const prepare = () => ready ||= battle.ready().then(() => inBattle("render = () => {}"));

// The old form of a fighter's sheet.
const sheet = fighter => ({
  raceId: fighter.race, level: fighter.level, stats: fighter.attributes, equipment: { ...SLOTS, ...fighter.equipment },
  inventory: [...(fighter.items || []), ...new Set(Object.values(fighter.equipment || {}).filter(Boolean))],
  knownSpells: fighter.spells || [], classLevels: fighter.classes || {}, startingPerkPointGranted: true,
  ...(fighter.bloodSupplies ? { bloodSupplies: fighter.bloodSupplies } : {}), ...(fighter.purse ? { currencies: fighter.purse } : {}),
  permanentBonuses: fighter.bonuses?.attributes || {}, permanentDefenseBonuses: fighter.bonuses?.defense || {},
  currentHp: 1e9, currentMana: 1e9,
});

// The hero is the page's own; the companions and the enemies carry their sheets.
function party([hero, ...companions]) {
  battle.hero({ stats: hero.attributes, level: hero.level, race: hero.race, classes: hero.classes || {}, equipment: hero.equipment, inventory: sheet(hero).inventory });
  run(`permanentBonuses = normalizeCharacter(${json(sheet(hero))}).permanentBonuses; permanentDefenseBonuses = normalizeCharacter(${json(sheet(hero))}).permanentDefenseBonuses;`
    + "classProgress.firstKillDrops = []; classProgress.claimedGuaranteedDrops = []; " + `bloodSupplies = ${hero.bloodSupplies || 0}; currencies = ${json({ silver: 0, gold: 0, platinum: 0, ...hero.purse })};`
    + `companions = ${json(companions.map((companion, index) => ({ id: "ally-" + (index + 1), name: companion.name || "Ally " + (index + 1), sheet: sheet(companion) })))}`
    + ".map(entry => ({ id: entry.id, name: entry.name, character: normalizeCharacter(entry.sheet) }));"
    + "currentHp = calculateMaxHpWithArtifacts(currentStats()); currentMana = calculateMaxManaWithEffects(currentStats());");
}

const enemy = (fighter, index) => ({
  ...sheet(fighter), id: fighter.id || "scene-enemy-" + (index + 1), name: fighter.name || "Enemy " + (index + 1),
  ...Object.fromEntries(["element", "attackElement", "resistances", "naturalWeapon", "baseArmor", "maxHpPercent", "maxManaPercent",
    "turnStartManaPercent", "unique", "inert", "drops", "noDropItems", "experienceRewardMultiplier", "moneyRewardMultiplier"]
    .filter(key => fighter[key] !== undefined).map(key => [key, fighter[key]])),
});

// Every fighter as it is now: HP, Mana and the fields that are set.
function fighters() {
  const classes = !withClasses ? "" : "state.ki = kiOf(actor); state.bloodSupplies = actorBloodSupplies(actor); state.money = ShopRules.walletValue(actorCurrencies(actor));"
    + "state.skills = Object.fromEntries(Object.entries(skillStates(actor)).map(([key, skill]) => [key, [Boolean(skill.active), skill.remainingUses ?? null, skill.usesThisCombat || 0, Boolean(skill.lastUsedDay)]]).filter(([, skill]) => skill.some(Boolean)));"
    + "if (!Object.keys(state.skills).length) delete state.skills;";
  return plain(inBattle(`battle.actors.map(actor => { const fields = ${json(withClasses ? [...FIELDS, ...CLASS_FIELDS] : FIELDS)}, state = { id: actor.id, name: actor.name, team: actor.team, hp: hp(actor), mana: mana(actor) };`
    + `for (const field of fields) if (actor[field] !== undefined && actor[field] !== null) state[field] = actor[field]; ${classes} return state; })`));
}

// What changed from one look to the next, by fighter and field.
const nothing = value => value === undefined || value === 0 || value === false || Array.isArray(value) && !value.length;
function changes(before, now) {
  const result = {};
  for (const fighter of now) {
    const old = before.get(fighter.id) || {}, changed = {};
    for (const key of new Set([...Object.keys(old), ...Object.keys(fighter)])) {
      if (key === "id" || json(old[key]) === json(fighter[key]) || nothing(old[key]) && nothing(fighter[key])) continue;
      changed[key] = fighter[key] === undefined ? null : fighter[key];
    }
    if (Object.keys(changed).length) result[fighter.id] = changed;
  }
  for (const id of before.keys()) if (!now.some(fighter => fighter.id === id)) result[id] = null;
  return result;
}

// The numbers a fighter fights with: attributes, defences, maxima, Action Points, resistances, each held weapon's.
function numbers(id) {
  context.__elements = ELEMENTS;
  return plain(inBattle(`(() => { const actor = actorById(${json(id)}), loadout = attackLoadout(actor), round = value => value === undefined ? null : value;`
    + "const weapon = held => held && { type: held.type, unarmed: Boolean(held.unarmed), handed: round(held.handed), ...weaponAttackValues(actor, held) };"
    + "return { ...values(actor), actionPoints: actionPointMaximum(actor), attackCost: loadout.cost,"
    + "resistances: Object.fromEntries(__elements.map(element => [element, [resistance(actor, element, false), resistance(actor, element, true)]]).filter(([, both]) => both[0] || both[1])),"
    + "weapon: weapon(loadout.primary), offHand: weapon(loadout.offHand) }; })()"));
}

function start(scene) {
  const { party: heroes, enemies } = scene;
  inBattle("if (battle) { battle.active = false; battle = null; }");
  withClasses = heroes.concat(enemies).some(fighter => fighter.classes);
  run(`worldState.minutes = ${scene.minutes === undefined ? "globalThis.__minutes ??= worldState.minutes" : "(globalThis.__minutes ??= worldState.minutes, " + scene.minutes + ")"}`);
  party(heroes);
  const next = mulberry32(scene.seed || 1);
  battle.source(() => Math.floor(next() * 1000) / 1000);
  battle.draws();
  const started = inBattle(`startRoster(${json(enemies.map(enemy))}.map(validateEnemy), "", ${json(scene.objective || null)}, ${json(scene.sparkling || [])})`);
  if (!started) throw new Error("the old game refused the scene");
  heroes.concat(enemies).forEach((fighter, index) => {
    const id = index === 0 ? "player" : index < heroes.length ? "ally-" + index : "enemy-" + (index - heroes.length + 1);
    if (fighter.hp !== undefined) inBattle(`setHp(actorById(${json(id)}), Math.min(${fighter.hp}, values(actorById(${json(id)})).maxHp))`);
    if (fighter.mana !== undefined) inBattle(`setMana(actorById(${json(id)}), Math.min(${fighter.mana}, values(actorById(${json(id)})).maxMana))`);
    for (const effect of fighter.effects || []) inBattle(`actorById(${json(id)}).effects.push(${json(effect)})`);
    if (fighter.state) inBattle(`Object.assign(actorById(${json(id)}), ${json(fighter.state)})`);
  });
}

function act({ do: name, target = null, key = null, pick, friend, option = null, any }) {
  if (any !== undefined) {
    const skill = plain(inBattle(`((skills, n) => skills.length ? skills[n % skills.length] : null)(skillsOf(currentActor()), ${any}) || null`));
    if (!skill) return [false, null];
    return [act({ do: name, key: skill.classId + ":" + skill.id, option: "attack", ...(skill.target === "ally" ? { friend } : { pick }) }), skill.classId + ":" + skill.id];
  }
  const foe = friend !== undefined ? `(friends => friends[${friend} % friends.length] || null)(living().filter(ally => ally.team === actor.team && ally.id !== actor.id))`
    : pick === undefined ? `actorById(${json(target)})` : `(foes => foes[${pick} % foes.length])(opponents(actor))`;
  const at = `const actor = currentActor(), target = ${foe};`;
  const calls = {
    attack: "attack(actor, target)", item: `useItem(actor, target, getItem(${json(key)}))`,
    skill: `useSkill(actor, ${json(key)}, target || null, ${json(option)})`, guard: 'stance(actor, "Guard")', evade: 'stance(actor, "Evade")',
    meditate: "meditate(actor)", run: "run(actor)", end: "(endTurn(), true)",
    ai: "(aiCandidates(actor).find(candidate => (__chosen = [candidate.kind, candidate.key || candidate.item?.id || candidate.spell?.id || candidate.stance || null, candidate.target?.id || null, candidate.score], runAiCandidate(actor, candidate))) ? true : (__chosen = null, endTurn(), true))",
  };
  if (!calls[name]) throw new Error("no action " + name);
  context.__chosen = undefined;
  const ok = inBattle(`(() => { ${at} return Boolean(${calls[name]}); })()`);
  if (name !== "end") inBattle("refresh()");
  return ok;
}

/** Plays a scene (above). An action after the battle's end is an error in the scene. */
async function play(scene) {
  await prepare();
  start(scene);
  let known = new Map();
  const look = extra => {
    const step = { ...extra, draws: battle.draws() };
    const state = plain(inBattle("({ active: battle.active, current: battle.current, ap: battle.ap, result: battle.result })"));
    step.current = state.current; step.ap = state.ap;
    const now = fighters();
    step.fighters = changes(known, now);
    known = new Map(now.map(fighter => [fighter.id, fighter]));
    step.log = plain(battle.log());
    if (!state.active) step.result = { text: state.result, ...plain(inBattle("({ experience: battle.experienceEarned, silver: battle.moneyEarned, loot: battle.lootItems, purse: currencies, earned: [exp, ...companions.map(entry => entry.character.exp)] })")) };
    return step;
  };
  const output = { start: look({}), steps: [] };
  for (const action of scene.actions) {
    if (!inBattle("battle.active")) break;
    if (action.do === "values") { output.steps.push({ numbers: numbers(action.target) }); continue; }
    if (action.do === "forecast") { output.steps.push({ forecast: plain(inBattle("predict().map(turn => turn.id)")), draws: battle.draws() }); continue; }
    let done;
    try { done = act(action); }
    catch (error) {
      // The old game itself fails (a Battle Standard has no race, and some ask for one): the scene ends there and says so.
      if (!withClasses) throw error;
      output.steps.push({ broke: String(error.message) });
      break;
    }
    const [ok, used] = Array.isArray(done) ? done : [done];
    const step = look(used === undefined ? { ok } : { ok, used });
    if (action.do === "ai") step.chosen = context.__chosen ? plain(context.__chosen) : null;
    output.steps.push(step);
  }
  return output;
}

/** The enemies that have a class, as the old game would call them into a battle: in its order, armed. */
async function creatures(classId) {
  await prepare();
  battle.source(() => 0.5);
  return plain(inBattle(`enemyDefinitions.filter(enemy => toInteger(enemy.character.classLevels?.[${json(classId)}], 0) > 0).map(enemy => { const own = armEnemy(copy(enemy.character)).character;`
    + "return { id: enemy.id, name: enemy.name, race: own.raceId, level: own.level, attributes: own.stats, equipment: Object.fromEntries(Object.entries(own.equipment).filter(([, item]) => item)),"
    + "classes: own.classLevels, bonuses: { attributes: own.permanentBonuses, defense: own.permanentDefenseBonuses }, resistances: enemy.resistances || {}, turnStartManaPercent: enemy.turnStartManaPercent || 0,"
    + "maxHpPercent: enemy.maxHpPercent || 0, maxManaPercent: enemy.maxManaPercent || 0, ...(enemy.naturalWeapon ? { naturalWeapon: enemy.naturalWeapon } : {}), ...(Number.isFinite(enemy.baseArmor) ? { baseArmor: enemy.baseArmor } : {}) }; })"));
}

module.exports = { ...battle, prepare, play, creatures, start, numbers, fighters, ATTRIBUTES, ELEMENTS };
