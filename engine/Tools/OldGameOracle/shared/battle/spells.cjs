"use strict";
/* The old spells for the modules about magic (GM7 step A1), over fighters.cjs, made in Node for their case lists: the catalogue, what a
   spell needs and does, every form an effect has in it, and what a caster can hold and wear that changes a spell's numbers. */
const { mulberry32 } = require("../sheet-cases.cjs");

module.exports = (old, kit) => {
  const catalogue = old.json("objects/spells.json"), byId = new Map(catalogue.map(spell => [spell.id, spell])), { FE } = kit;
  const effects = spell => spell.effects || [];
  const needsEnemy = spell => effects(spell).some(effect => effect.recipient === "target");
  const needsFriend = spell => effects(spell).some(effect => effect.recipient === "friendly-target");
  const summons = spell => effects(spell).filter(effect => effect.type === "summon-friendly");
  const casterOf = spell => spell.requiredCasterEnemyId || spell.requiredCasterEnemyIds?.[0] || null;

  /* An effect's forms: its kind and whom it reaches; each further field it has (a drain, a share of the maximum, a race …), whether it
     raises or lowers; what a number of the whole spell's power is beside a fixed one. */
  const forms = effect => {
    const kind = effect.type, list = [kind + " on " + effect.recipient, kind + (effect.amount === "power" ? " by power" : effect.amount < 0 ? " down" : " up")];
    for (const key of Object.keys(effect)) if (!["type", "recipient", "amount", "durationTurns", "enemyId", "target", "element", "choices"].includes(key)) list.push(kind + " with " + key);
    if (effect.target) list.push(kind + " of " + effect.target);
    if (effect.element) list.push(kind + " for one element");
    return list;
  };
  /** As few spells as show every form (the one with the most new ones first, then the catalogue's order), each with those it stands for. */
  function samples(pool = catalogue) {
    const open = new Set(pool.flatMap(spell => effects(spell).flatMap(forms))), chosen = [];
    while (open.size) {
      let best = null, gain = [];
      for (const spell of pool) {
        const fresh = [...new Set(effects(spell).flatMap(forms))].filter(form => open.has(form));
        if (fresh.length > gain.length) [best, gain] = [spell, fresh];
      }
      chosen.push([best, gain]);
      for (const form of gain) open.delete(form);
    }
    return chosen;
  }

  /** The masterworks and Exotics by key, forged at level 50, whose effects have a kind that fits. */
  const masterworks = pattern => [...FE.MASTERWORK_IDS, ...FE.EXOTIC_IDS].filter(key => FE.item(kit.masterwork(key, 50)).effects.some(effect => pattern.test(effect.kind)));

  /** Forged pieces, one for each form a cost or power effect takes in them (what it is bound to), found by trying seeds. */
  function pieces() {
    const found = new Map(), casters = FE.CASTER_IDS, armour = FE.ARMOR_IDS;
    for (let seed = 1; seed <= 4000; seed++) {
      const random = mulberry32(seed), level = 1 + seed % 100, allowVampiric = seed % 4 === 0;
      const made = [FE.encode(FE.generate({ type: casters[seed % casters.length], level, random, source: "loot", allowVampiric })),
        FE.encode(FE.generateArmor({ type: armour[seed % armour.length], level, random, source: "loot" })),
        FE.encode(FE.generate({ type: FE.WEAPON_IDS[seed % FE.WEAPON_IDS.length], level, random, source: "loot" }))];
      for (const id of made) {
        const item = FE.item(id), slot = item.category === "armor" ? "armor" : item.handed === 2 ? "both" : "hand";
        for (const effect of item.effects.filter(effect => /^spell-(cost|power)/.test(effect.kind))) {
          const bound = [effect.element ? "element" : "", effect.excludeElement ? "but " + effect.excludeElement : "", ...(effect.categories || [])].filter(Boolean).join(" ");
          const form = [slot, effect.kind, effect.amount < 0 ? "dearer" : "", bound].filter(Boolean).join(" ");
          if (!found.has(form)) found.set(form, id);
        }
      }
    }
    return found;
  }
  /* Fighters for scenes: somebody with Mana and a mind for every spell and HP to stand through it, a third of both gone, and somebody it is
     cast at. The hero is a little faster, so it begins. */
  const caster = (known, more = {}) => kit.plain({ level: 60, attributes: { strength: 60, vitality: 260, mind: 420, dexterity: 50, intelligence: 140, wisdom: 110, speed: 60, luck: 30 }, spells: known, ...more });
  const other = (more = {}) => kit.plain({ level: 60, attributes: { strength: 70, vitality: 260, mind: 90, dexterity: 45, intelligence: 65, wisdom: 55, speed: 50, luck: 25 }, ...more });
  // The draws of a blow that strikes and isn't critical.
  const strikes = [0, 0.99];
  const cast = (key, target, more = {}) => ({ do: "cast", key, ...(target ? { target } : {}), ...more });
  const until = (who, times) => ({ do: "until", who, ...(times > 1 ? { times } : {}) });
  /** How long the longest of a spell's effects lasts, in turns. */
  const lasting = spell => Math.max(0, ...effects(spell).map(effect => effect.durationTurns || 0));

  const worn = id => { const item = FE.item(id); return item.category === "armor" ? { [item.type === "shield" ? "offHand" : "armor"]: id } : item.handed === 2 ? { primaryHand: id, offHand: id } : { primaryHand: id }; };

  return { catalogue, spell: id => { const spell = byId.get(id); if (!spell) throw new Error("no spell " + id); return spell; }, effects, needsEnemy, needsFriend, summons, casterOf, samples, masterworks, pieces, worn, caster, other, strikes, cast, until, lasting };
};
