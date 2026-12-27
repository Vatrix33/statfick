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

   Spells (GM7 step A1): in a scene with "magic": true a fighter's "spells" are the ids it knows, the hero's too, and "spellbook" holds
   records of spells made up for the scene, in the old file's form. Its further actions:
     { "do": "cast", "key": spell, "target" (or "pick", "friend"), "extra": the second target of a Lament, "choice": a weather's id },
       with "any": n in place of a key the n-th of those it could pay, on a foe ("pick") or a friend ("friend") as the spell needs;
     { "do": "sheet-cast", "key" }: the spell book's own button ("said" in the step: what the book says then); an archived spell is an item,
       "consumable-archived-…";
     { "do": "picker", "marked" }: what the window "Choose a spell" says of each spell, with "key" the window that spell opens, "Choose the weather";
     { "do": "notes" }: the Archivist's, after the battle;
     { "do": "until", "who": id, "times": n }: turns are ended until it is that fighter's (for the n-th time; "ok" says whether it came).
   Any action may have "next": the draws it begins with, and "marked": the target the page has chosen. "field" is laid on the battle as it begins (a season's index).
   An enemy's "creature" is an old enemy's id: that enemy with its own sheet, phases and all, "spells", "classes" and "hp" aside if given; its gear is forged as in
   asked.cjs. A scene "outside" has no battle and no enemies, only { "do": "use", "key" }, the spell book's button there, each time with the Mana and HP of the start
   and the skills in "active" just used ("skills" in the step: those of them still active then).
   Its steps also have "asked", what each draw was for (asked.cjs), "applied", each time a spell's effects were applied: [name, power, elements,
   target, who], and "battle", what changed of the weather, the season, the storm and the spells the enemies were seen to cast; its fighters MAGIC_FIELDS
   and how many summon spells they have cast.

   play(scene) gives { start, steps }: each step { ok, draws, current, ap, fighters, log } with the draws it took, the
   log's lines, and by id each fighter that changed with only the fields that did (of those a battle writes: FIELDS; null
   for one taken away; at the start a field that is 0, false or empty is left out); "result" once the battle is over, with
   what it earned (experience and silver of the fallen, the loot, the purse, each hero's experience). A step in which the old game itself
   failed is { broke } and the last. The action is followed by refresh(), as the page's own is, so falls, rewards and the outcome are in it. */
const battle = require("./kit.cjs");
const asked = require("./asked.cjs");
const { data } = require("./sources.cjs");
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

// What only spells write, looked at in scenes with "magic".
const MAGIC_FIELDS = ["lastActionKind", "lastSpellId", "spellCastStreak", "turnSpellCount", "turnSpellManaSpent", "nextSpellElement", "stormCharges", "lastStormElement",
  "sorceryPoints", "guardInterruptedTurn", "openWounds", "summonDefinitionId", "boundFamiliar"];
let magic = false;

let ready = null;
// The page isn't drawn after each action (its cards and its forecast of ten turns are most of a scene's time, and change
// nothing but the target the page preselects, which a scene names itself).
const prepare = () => ready ||= battle.ready().then(() => inBattle("render = () => {}"));

/* A scene with spells: from the first one on the draws are named, and each time a spell's effects are applied is written down. The old
   function calls itself again when it lets a charge go; that is the same time. */
let listening = null;
function listen() {
  if (listening) return;
  listening = [];
  asked.watch();
  context.__applied = entry => listening.push(entry);
  inBattle("{ const own = applyEffects; let within = null; applyEffects = (actor, target, effects, power, element, source, spell, ...rest) => {"
    + "if (!spell || within === effects) return own(actor, target, effects, power, element, source, spell, ...rest);"
    + "__applied([source, power, [element].flat(), target?.id ?? null, actor.id]); const before = within; within = effects;"
    + "try { return own(actor, target, effects, power, element, source, spell, ...rest); } finally { within = before; } }; }");
  run("globalThis.__spells = spells");
}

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
  battle.hero({ stats: hero.attributes, level: hero.level, race: hero.race, classes: hero.classes || {}, equipment: hero.equipment, inventory: sheet(hero).inventory,
    spells: magic ? hero.spells || [] : [] });
  run(`permanentBonuses = normalizeCharacter(${json(sheet(hero))}).permanentBonuses; permanentDefenseBonuses = normalizeCharacter(${json(sheet(hero))}).permanentDefenseBonuses;`
    + "classProgress.firstKillDrops = []; classProgress.claimedGuaranteedDrops = []; " + `bloodSupplies = ${hero.bloodSupplies || 0}; currencies = ${json({ silver: 0, gold: 0, platinum: 0, ...hero.purse })};`
    + `companions = ${json(companions.map((companion, index) => ({ id: "ally-" + (index + 1), name: companion.name || "Ally " + (index + 1), sheet: sheet(companion) })))}`
    + ".map(entry => ({ id: entry.id, name: entry.name, character: normalizeCharacter(entry.sheet) }));"
    + "currentHp = calculateMaxHpWithArtifacts(currentStats()); currentMana = calculateMaxManaWithEffects(currentStats());");
  if (magic) run(`summonSpellsUsed = 0; summonSpellsUsedByElement = {}; classProgress.summonCasts = ${json(hero.summonCasts || {})}; classProgress.boundFamiliar = null;`);
}

const enemy = (fighter, index) => fighter.creature ? creature(fighter) : ({
  ...sheet(fighter), id: fighter.id || "scene-enemy-" + (index + 1), name: fighter.name || "Enemy " + (index + 1),
  ...Object.fromEntries(["element", "attackElement", "resistances", "naturalWeapon", "baseArmor", "maxHpPercent", "maxManaPercent",
    "turnStartManaPercent", "unique", "inert", "drops", "noDropItems", "experienceRewardMultiplier", "moneyRewardMultiplier"]
    .filter(key => fighter[key] !== undefined).map(key => [key, fighter[key]])),
});

// An enemy as the old game's own file has it; its known spells may be others.
const creature = ({ creature: id, spells, classes }) => ({ ...data("enemies", id), ...(spells ? { knownSpells: spells } : {}), ...(classes ? { classLevels: classes } : {}) });

// Every fighter as it is now: HP, Mana and the fields that are set.
function fighters() {
  const classes = !withClasses ? "" : "state.ki = kiOf(actor); state.bloodSupplies = actorBloodSupplies(actor); state.money = ShopRules.walletValue(actorCurrencies(actor));"
    + "state.skills = Object.fromEntries(Object.entries(skillStates(actor)).map(([key, skill]) => [key, [Boolean(skill.active), skill.remainingUses ?? null, skill.usesThisCombat || 0, Boolean(skill.lastUsedDay)]]).filter(([, skill]) => skill.some(Boolean)));"
    + "if (!Object.keys(state.skills).length) delete state.skills;";
  const spells = !magic ? "" : "state.summonSpells = actorSummonSpellsUsed(actor);";
  return plain(inBattle(`battle.actors.map(actor => { const fields = ${json([...FIELDS, ...withClasses ? CLASS_FIELDS : [], ...magic ? MAGIC_FIELDS : []])}, state = { id: actor.id, name: actor.name, team: actor.team, hp: hp(actor), mana: mana(actor) };`
    + `for (const field of fields) if (actor[field] !== undefined && actor[field] !== null) state[field] = actor[field]; ${classes} ${spells} return state; })`));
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
  const { party: heroes, enemies = [] } = scene;
  magic = Boolean(scene.magic);
  if (magic) {
    listen();
    listening.length = 0;
    run(`spells = [...__spells, ...parseSpellsFile(${json(json(scene.spellbook || []))})]`);
  }
  inBattle("if (battle) { battle.active = false; battle = null; }");
  withClasses = heroes.concat(enemies).some(fighter => fighter.classes);
  run(`worldState.minutes = ${scene.minutes === undefined ? "globalThis.__minutes ??= worldState.minutes" : "(globalThis.__minutes ??= worldState.minutes, " + scene.minutes + ")"}`);
  party(heroes);
  const next = mulberry32(scene.seed || 1);
  battle.source(() => Math.floor(next() * 1000) / 1000);
  battle.next();
  battle.draws();
  asked.names();
  if (scene.outside) return;
  const started = inBattle(`startRoster(${json(enemies.map(enemy))}.map(validateEnemy), "", ${json(scene.objective || null)}, ${json(scene.sparkling || [])})`);
  if (!started) throw new Error("the old game refused the scene");
  heroes.concat(enemies).forEach((fighter, index) => {
    const id = index === 0 ? "player" : index < heroes.length ? "ally-" + index : "enemy-" + (index - heroes.length + 1);
    if (fighter.hp !== undefined) inBattle(`setHp(actorById(${json(id)}), Math.min(${fighter.hp}, values(actorById(${json(id)})).maxHp))`);
    if (fighter.mana !== undefined) inBattle(`setMana(actorById(${json(id)}), Math.min(${fighter.mana}, values(actorById(${json(id)})).maxMana))`);
    for (const effect of fighter.effects || []) inBattle(`actorById(${json(id)}).effects.push(${json(effect)})`);
    if (fighter.state) inBattle(`Object.assign(actorById(${json(id)}), ${json(fighter.state)})`);
  });
  if (scene.field) inBattle(`for (const [key, value] of Object.entries(${json(scene.field)})) battle[key] = Object.assign(battle[key] || {}, value)`);
}

/* The numbers of every spell of the old catalogue, in its order, for one fighter: power, Mana, Action Points and elements. Without a battle they
   are the sheet's (the hero's; the power as it is, before it is rounded down), in one what the cast itself pays and has. "elements" holds only the spells
   whose elements aren't just their own, by id. */
function spellNumbers(id) {
  const columns = plain(id === undefined ? run("spells.map(spell => [calculateSpellValue(spell), calculateSpellManaCost(spell), calculateSpellActionPoints(spell), effectiveSpellElements(spell)])")
    : inBattle(`(actor => spells.map(spell => [forecastSpellPower(actor, spell), forecastSpellCost(actor, spell), forecastSpellAp(actor, spell), forecastSpellElements(actor, spell)]))(actorById(${json(id)}))`));
  const own = plain(run("spells.map(spell => [spell.id, [spell.element]])"));
  return { power: columns.map(row => row[0]), mana: columns.map(row => row[1]), ap: columns.map(row => row[2]),
    elements: Object.fromEntries(own.map(([key, element], index) => [key, columns[index][3], element]).filter(([, now, was]) => json(now) !== json(was)).map(([key, now]) => [key, now])) };
}

/** What the window "Choose a spell" says: its line of Action Points and Mana, then each spell's name, cost, button and Lament's button; for a spell
    that opens "Choose the weather", that window's title, line and choices. */
function picker(weather) {
  inBattle(weather ? `pickerKind = "weather"; weatherSpellId = ${json(weather)}; renderPicker()` : 'pickerKind = "spell"; renderPicker()');
  const text = id => context.document.getElementById(id), words = html => html.replace(/&amp;/g, "&").replace(/&#0?39;/g, "'").replace(/&quot;/g, '"');
  if (weather) return { title: text("combat-ability-title").textContent, resources: text("combat-picker-resources").textContent,
    choices: [...text("combat-ability-list").innerHTML.matchAll(/<strong>(.*?)<\/strong><p>(.*?)<\/p>.*?data-combat-weather="([^"]*)">(.*?)<\/button>/g)].map(([, name, says, id, button]) => [name, says, id, button].map(words)) };
  const entries = [...text("combat-ability-list").innerHTML.matchAll(/<strong>(.*?)<\/strong><small>(.*?)<\/small>.*?data-combat-ability="[^"]*" (disabled)?>(.*?)<\/button>(?:<button[^>]*data-combat-lament[^>]*>(.*?)<\/button>)?/g)];
  return { resources: text("combat-picker-resources").textContent, spells: entries.map(([, name, cost, , button, lament]) => [name, cost, button, ...(lament ? [lament] : [])].map(words)) };
}

function act({ do: name, target = null, key = null, pick, friend, option = null, any, extra, choice = null, who, times = 1, next, marked }) {
  if (next) battle.next(...next);
  if (name === "sheet-cast") run('spellbookStatus.textContent = ""');
  if (marked !== undefined) inBattle(`battle.targetId = ${json(marked)}`);
  if (any !== undefined && name === "cast") {
    // The n-th of the spells it could pay now, on a foe or a friend as the spell needs; a weather by the same number.
    const spell = plain(inBattle(`((actor, list) => list.length ? list[${any} % list.length] : null)(currentActor(), spellsOf(currentActor()).filter(spell => effectsUsable(spellEffects(spell)) && forecastSpellCost(currentActor(), spell) <= mana(currentActor()) && forecastSpellAp(currentActor(), spell) <= battle.ap)) || null`));
    if (!spell) return [false, null];
    const reach = spell.effects.map(effect => effect.recipient), choices = spell.effects.flatMap(effect => effect.choices || []);
    return [act({ do: "cast", key: spell.id, ...(reach.includes("target") ? { pick } : reach.includes("friendly-target") ? { friend } : {}), choice: choices.length ? choices[any % choices.length].id : null }), spell.id];
  }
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
    cast: `cast(actor, target, getSpell(${json(key)}), ${json(choice)}, ${json(extra === undefined ? {} : { extraTargetId: extra })})`,
    "sheet-cast": `(before => { if (target) battle.targetId = target.id; window.Combat.castFromSheet(getSpell(${json(key)})); return battle.actionSerial !== before; })(battle.actionSerial)`,
    until: `(() => { let left = ${times}; for (let turns = 0; turns < 200 && left && isActive(); turns++) { endTurn(); if (battle.current === ${json(who)}) left--; } return isActive() && !left; })()`,
    ai: "(aiCandidates(actor).find(candidate => (__chosen = [candidate.kind, candidate.key || candidate.item?.id || candidate.spell?.id || candidate.stance || null, candidate.target?.id || null, candidate.score], runAiCandidate(actor, candidate))) ? true : (__chosen = null, endTurn(), true))",
  };
  if (!calls[name]) throw new Error("no action " + name);
  context.__chosen = undefined;
  const ok = inBattle(`(() => { ${at} return Boolean(${calls[name]}); })()`);
  if (name !== "end" && name !== "until") inBattle("refresh()");
  return ok;
}

/** What a battle holds beside its fighters that spells change or read. */
const field = () => plain(inBattle(`({ weather: battle.weather?.id ?? null, season: battle.season && !battle.season.ended ? battle.season.index : null,
  storm: battle.storm && !battle.storm.ended ? battle.storm.intensity : null, seen: battle.observedSpells || [] })`));

/** The spell book's "Use" where there is no battle: what it says, the Mana and HP left, the skills still active of those the scene had. */
function outside(scene) {
  const [{ hp, mana }] = scene.party, own = () => plain(run("[currentHp, currentMana]")), full = own();
  const begin = [Math.min(hp ?? full[0], full[0]), Math.min(mana ?? full[1], full[1])];
  const active = Object.fromEntries((scene.active || []).map(key => [key, { active: true }]));
  const steps = scene.actions.map(({ key }) => {
    run(`activeSkills = ${json(active)}; [currentHp, currentMana] = ${json(begin)}; spellbookStatus.textContent = ""; useSpell(getSpell(${json(key)}))`);
    return { said: run("spellbookStatus.textContent"), left: own(), draws: battle.draws(),
      ...(scene.active ? { skills: plain(run("Object.keys(activeSkills).filter(key => activeSkills[key].active)")) } : {}) };
  });
  run("activeSkills = {}");
  return { start: begin, steps };
}

/** After a battle: the Archivist's Field Notes, what they ask, and the item made (the first of the list is chosen). */
function notes() {
  let question = null;
  context.prompt = text => { question = text; return "1"; };
  const before = run("inventory.length");
  inBattle("offerArchivedSpell()");
  return { question, items: plain(run(`inventory.slice(${before})`)) };
}

/** Plays a scene (above). An action after the battle's end is an error in the scene. */
async function play(scene) {
  await prepare();
  start(scene);
  if (scene.outside) return outside(scene);
  let known = new Map(), around = { weather: null, season: null, storm: null, seen: [] };
  const look = extra => {
    const step = { ...extra, draws: battle.draws() };
    if (magic) {
      if (step.draws.length) step.asked = asked.names();
      if (listening.length) step.applied = plain(listening.splice(0));
      const now = field(), changed = Object.fromEntries(Object.entries(now).filter(([key, value]) => json(value) !== json(around[key])));
      if (Object.keys(changed).length) step.battle = changed;
      around = now;
    }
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
    if (action.do === "notes") { output.steps.push(notes()); continue; }
    if (!inBattle("battle.active")) break;
    if (action.do === "picker") { if (action.marked !== undefined) inBattle(`battle.targetId = ${json(action.marked)}`); output.steps.push({ picker: picker(action.key) }); continue; }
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
    if (action.do === "sheet-cast" && run("spellbookStatus.textContent")) step.said = run("spellbookStatus.textContent");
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

module.exports = { ...battle, prepare, play, creatures, start, numbers, spellNumbers, fighters, ATTRIBUTES, ELEMENTS };
