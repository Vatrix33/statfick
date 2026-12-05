/* The artifacts' and key items' rules (GM3 step 8, GM3-P56; old-game/scripts/app.js, combat.js): the effects' labels
   (artifactEffectLabel, 3786–3925) of the 85 artifacts as the page loaded them, of the 37 masterworks' effects
   (ForgeRules.MASTERWORKS) and of the case list's crafted effects (cases/artifact-cases.json: every kind with each of its
   fields varied); the masterwork artifacts along their ramp (masterworkArtifactAt, 3539–3556: the five at Levels 1–200 by
   their levelled ids, the ids parsed and made, masterworkArtifactIdAt); the fold of worn artifacts
   (calculateArtifactEffectsUncached, 498–544: each catalogue artifact alone and in pairs, crafted ones, the purse's worth
   and the Relic Warden's level); artifactWeaponModifier and artifactSpellModifier (546–560) over crafted modifiers; and the
   loaders' refusals (parseItemFile's artifacts, 3337–3537; loadConsumables' key items, combat.js 6358–6364) of crafted
   one-entry files. One case per part; the races' and classes' names the labels used come with the catalogue's part.
   Step 12's item-rules module doesn't repeat these. */
module.exports = {
  where: "client",
  sources: ["objects/artifacts.json", "objects/key-items.json", "objects/races.json", "scripts/app.js", "scripts/combat.js", "scripts/forge-engine.js", "scripts/shop-engine.js"],
  setup(old) {
    return old.cases("artifact-cases.json");
  },
  cases() {
    return ["catalogue", "masterworks", "labels", "ramp", "fold", "modifiers", "artifact-files", "key-item-files"].map(part => ({ part }));
  },
  async run({ part }, setup) {
    await waitForSourceFiles();
    if (!itemCatalog.keyItems?.length) await Combat.loadConsumables();
    if (itemCatalog.artifacts.length !== 85) throw new Error("expected the 85 artifacts of artifacts.json, found " + itemCatalog.artifacts.length);
    if (itemCatalog.keyItems.length !== 5) throw new Error("expected the 5 key items of key-items.json, found " + itemCatalog.keyItems.length);
    const copy = value => JSON.parse(JSON.stringify(value === undefined ? null : value));
    const label = effect => {
      try { return { label: artifactEffectLabel(effect) }; } catch (error) { return { error: String(error && error.message) }; }
    };
    const masterworkIds = itemCatalog.artifacts.filter(item => item.masterworkArtifactBaseId).map(item => item.id);
    if (part === "catalogue") {
      const raceIds = new Set(), classIds = new Set();
      const effects = [...itemCatalog.artifacts.flatMap(item => item.effects), ...Object.values(ForgeRules.MASTERWORKS).flatMap(m => m.effects || []), ...setup.labels];
      for (const effect of effects) {
        for (const id of [...(effect.raceIds || []), ...Object.keys(effect.raceBonus || {})]) raceIds.add(id);
        for (const id of effect.classIds || []) classIds.add(id);
      }
      return {
        artifacts: itemCatalog.artifacts.map(item => ({ item: copy(item), labels: item.effects.map(effect => artifactEffectLabel(effect)) })),
        keyItems: copy(itemCatalog.keyItems),
        races: Object.fromEntries(raceCatalog.map(race => [race.id, race.name])),
        classes: Object.fromEntries([...classIds].sort().map(id => [id, getClass(id)?.name ?? null])),
        raceIdsNamed: [...raceIds].sort(),
      };
    }
    if (part === "masterworks")
      return Object.entries(ForgeRules.MASTERWORKS).map(([key, masterwork]) => ({ key, effects: copy(masterwork.effects || []), labels: (masterwork.effects || []).map(effect => artifactEffectLabel(effect)) }));
    if (part === "labels") return setup.labels.map(effect => ({ effect, ...label(effect) }));
    if (part === "ramp") {
      const levels = [];
      for (const id of masterworkIds)
        for (let level = 1; level <= MASTERWORK_ARTIFACT_MAX_LEVEL; level++) {
          const item = getItem(id + "-lv" + level);
          levels.push({ id: item.id, base: item.masterworkArtifactBaseId, level: item.level, priceSilver: item.priceSilver, description: item.description, effects: copy(item.effects) });
        }
      const parsed = setup.levelledIds.map(id => { const item = getItem(id); return { id, found: item ? item.id : null, level: item?.level ?? null }; });
      const made = masterworkIds.slice(0, 1).flatMap(id => setup.idLevels.map(level => ({ base: id, level, id: masterworkArtifactIdAt(id, level === "NaN" ? NaN : level) })));
      return { masterworkIds, levels, parsed, made };
    }
    if (part === "fold") {
      const crafted = new Map(parseItemFile("artifacts", JSON.stringify(setup.crafted)).map(item => [item.id, item]));
      const ids = itemCatalog.artifacts.map(item => item.id);
      const folds = setup.folds.flatMap(fold => fold.catalogue === "alone" ? ids.map(id => ({ worn: [id], wallet: 0, relicWarden: 0 }))
        : fold.catalogue === "pairs" ? ids.map((id, index) => ({ worn: [id, ids[(index * 7 + 3) % ids.length]], wallet: 0, relicWarden: 0 }))
        : [fold]);
      const saved = { equippedArtifactItems, currencies, classLevels };
      try {
        return folds.map(fold => {
          const worn = fold.worn.map(id => crafted.get(id) || getItem(id));
          if (worn.some(item => !item)) throw new Error("no artifact among " + fold.worn.join(", "));
          equippedArtifactItems = () => worn;
          currencies = ShopRules.walletFromValue(fold.wallet);
          classLevels = { "relic-warden": fold.relicWarden };
          return { ...fold, wornIds: worn.map(item => item.id), totals: copy(calculateArtifactEffectsUncached()) };
        });
      } finally {
        ({ equippedArtifactItems, currencies, classLevels } = saved);
      }
    }
    if (part === "modifiers") {
      const weapon = { weaponModifiers: setup.weaponModifiers };
      const spell = { spellModifiers: setup.spellModifiers };
      const weaponKinds = ["weapon-power-flat", "weapon-power-percent", "weapon-hit-flat", "weapon-hit-percent", "weapon-crit-flat"];
      const spellKinds = ["spell-cost-flat", "spell-cost-percent", "spell-power-flat", "spell-power-percent"];
      return {
        weapons: setup.weaponItems.flatMap(type => weaponKinds.map(kind => ({ type, kind, total: artifactWeaponModifier({ type }, weapon, kind) }))),
        spells: setup.spells.flatMap(spellCase => spellKinds.map(kind => ({ ...spellCase, kind, total: artifactSpellModifier(spell, kind, spellCase) }))),
      };
    }
    if (part === "artifact-files")
      return setup.artifacts.map(({ name, record }) => {
        try { return { name, value: copy(parseItemFile("artifacts", JSON.stringify([record]))[0]) }; } catch (error) { return { name, error: String(error && error.message) }; }
      });
    if (part === "key-item-files") {
      const realFetch = window.fetch;
      const results = [];
      try {
        for (const { name, record } of setup.keyItems) {
          window.fetch = (path, options) => String(path).endsWith("objects/key-items.json") ? Promise.resolve(new Response(JSON.stringify([record]))) : realFetch(path, options);
          const before = itemCatalog.keyItems;
          await Combat.loadConsumables();
          results.push(itemCatalog.keyItems === before ? { name, refused: true } : { name, value: copy(itemCatalog.keyItems[0]) });
        }
      } finally {
        window.fetch = realFetch;
        await Combat.loadConsumables();
      }
      if (itemCatalog.keyItems.length !== 5) throw new Error("the key items weren't loaded again");
      return results;
    }
    throw new Error("no part " + part);
  },
};
