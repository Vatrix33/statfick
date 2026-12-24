using System.Text.Json.Nodes;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The old classes (old-game/classes/*.json) in the port's records, for the scenes alone (GP-1: they aren't ported). This is the list of
/// GM5 step A8 as code: every effect kind the old classes have is translated here, or named in <see cref="Later"/> with whose it is.
/// </summary>
static class OldClasses
{
    /// <summary>What a fighter has: its classes' levels and the Blood Supplies it carries.</summary>
    public static ClassKit Kit(IReadOnlyDictionary<string, int> levels, int bloodSupplies = 0)
    {
        var (passives, skills, upgrades) = (new List<ClassPassive>(), new List<JsonObject>(), new List<JsonObject>());
        // The passives of others that make one stronger go into its numbers, as GM8's kits will have it.
        foreach (var id in Classes.Keys.Where(id => levels.GetValueOrDefault(id) > 0))
        {
            var ranks = new List<JsonObject>();
            foreach (var effect in EffectsOf(id, levels[id]))
                switch (Text(effect, "type"))
                {
                    case "passive":
                        var of = (JsonObject)effect.DeepClone();
                        of["key"] = $"{id}:{Text(of, "id")}";
                        var own = List(of, "effects").Concat(of["effect"] is JsonObject one ? [one] : []).ToList();
                        upgrades.AddRange(own.Where(IsUpgrade));
                        passives.Add(Passive(Text(of, "key"), Text(of, "name"), own, List(of, "targetEffects"), levels));
                        break;
                    case "skill":
                        var skill = (JsonObject)effect.DeepClone();
                        (skill["key"], skill["classId"]) = ($"{id}:{Text(skill, "id")}", id);
                        if (skills.All(other => Text(other, "key") != Text(skill, "key")))
                            skills.Add(skill);
                        break;
                    default:
                        ranks.Add(effect);
                        break;
                }
            upgrades.AddRange(ranks.Where(IsUpgrade));
            var bare = Passive(id, Text(Classes[id], "name"), ranks, [], levels);
            // The old rule looked for the class itself.
            passives.Insert(0, id == "beast" && !ranks.Any(rank => Text(rank, "type") == "natural-weapon") ? bare with { Effects = [.. bare.Effects, new() { Effect = new NaturalWeapon { Weapon = "beast-claws" } }] } : bare);
        }
        foreach (var upgrade in upgrades)
            Improve(upgrade, passives, skills);
        return new() { Levels = levels, BloodSupplies = bloodSupplies, Passives = passives, Skills = [.. skills.Select(Skill)] };
    }

    /// <summary>The classes, by id, in the old catalogue's order.</summary>
    public static IReadOnlyDictionary<string, JsonObject> Classes => LazyClasses.Value;

    static readonly Lazy<IReadOnlyDictionary<string, JsonObject>> LazyClasses = new(() => new OrderedDictionary<string, JsonObject>(
        Directory.EnumerateFiles(Path.Combine(TestPaths.OldGame, "classes"), "*.json").Order(StringComparer.Ordinal)
            .Select(file => JsonNode.Parse(File.ReadAllText(file))!.AsObject()).Select(one => KeyValuePair.Create(Text(one, "id"), one))));

    static IEnumerable<JsonObject> EffectsOf(string id, int level) => List(Classes[id], "levels").Where(rank => Number(rank, "level") <= level).SelectMany(rank => List(rank, "effects"));

    /// <summary>The kinds a battle's rules don't have yet, or never will: whose they are.</summary>
    public static IReadOnlyDictionary<string, string> Later { get; } = new Dictionary<string, string[]>
    {
        ["GM7, spells"] = ["additional-summon-count", "archive-enemy-spells", "attune-last-hit-element", "cast-random-spell", "combat-start-random-summon-spell", "copy-enemy-spell",
            "daylight-spell-cost-percent", "daylight-spell-power-percent", "guard-spell-interrupt-percent", "incoming-spell-damage-percent-per-sorcery-points", "mute-next-spell-percent",
            "null-next-spell-percent", "party-spell-cost-percent", "persistent-summon", "repeat-spell", "single-spell-turn-mana-refund-percent", "sorcery-point-on-spell",
            "spell-action-points-flat", "spell-action-points-set", "spell-add-elements", "spell-cost-multiplier", "spell-cost-percent", "spell-damage-percent", "spell-power-percent",
            "storm-alternation-charge", "stormburst", "summon-spells-treated-as-element"],
        ["GM8, outside a battle"] = ["camping-supply-retention-chance", "choose-random-spells", "class-requirement-bypass", "devour-ready", "encounter-chance-percent", "enemy-money-percent",
            "experience-reward-multiplier", "forage-extra-one", "forage-find-percent", "grant-camping-supplies", "guild-quest-choice-flat", "ingredient-lore", "ingredient-retention-chance",
            "keen-harvest", "map-track-enemies", "masterwork-drop-chance-flat", "party-spell-learning-cost-percent", "quest-money-percent", "quest-reputation-percent", "raw-assimilation",
            "river-speed-flat", "sale-price-percent", "salvage-supply-chance", "spell-learning-cost-percent", "surveyors-eye", "track-quarry", "travel-speed-flat"],
        ["GM10, the Guild's quest"] = ["damage-percent-vs-quest-target"],
    }.SelectMany(of => of.Value.Select(kind => (kind, of.Key))).ToDictionary(of => of.kind, of => of.Key);

    // ---------- JSON ----------

    static double Number(JsonObject of, string name, double fallback = 0) => of[name] is JsonValue value ? value.GetValue<double>() : fallback;
    static string Text(JsonObject of, string name) => of[name] is JsonValue value ? value.GetValue<string>() : "";
    static bool Flag(JsonObject of, string name) => of[name] is JsonValue value && value.GetValue<bool>();
    static IEnumerable<JsonObject> List(JsonObject of, string name) => of[name] is JsonArray list ? list.Select(one => one!.AsObject()) : [];
    static string[] Texts(JsonObject of, string name, string? orOne = null) => of[name] is JsonArray list ? [.. list.Select(one => one!.GetValue<string>())] : orOne is not null && Text(of, orOne) is { Length: > 0 } one ? [one] : [];
    static string TypeOfWeapon(JsonObject of) => Text(of, "itemId") is "natural-beast-claws" ? WeaponFit.Natural : Text(of, "weaponType") is "all" ? "" : Text(of, "weaponType");
    static int? Turns(JsonObject of) => of["durationTurns"] is JsonValue turns ? turns.GetValue<int>() : null;

    // ---------- What makes something stronger ----------

    static bool IsUpgrade(JsonObject effect) => Text(effect, "type") is "skill-upgrade" or "passive-upgrade" or "prediction-upgrade";

    static void Improve(JsonObject upgrade, List<ClassPassive> passives, List<JsonObject> skills)
    {
        void Add(JsonObject to, string field, string more)
        {
            if (Number(upgrade, more) is not 0 and var plus)
                to[field] = Number(to, field) + plus;
        }
        switch (Text(upgrade, "type"))
        {
            case "passive-upgrade" when passives.FindIndex(passive => passive.Id == Text(upgrade, "passiveId")) is >= 0 and var at && upgrade["hp"] is not null:
                passives[at] = passives[at] with { Effects = [.. passives[at].Effects.Select(standing => standing.Effect is BloodSupplyTurnRestore e
                    ? standing with { Effect = e with { Hp = e.Hp + Number(upgrade, "hp"), Mana = e.Mana + Number(upgrade, "mana") } } : standing)] };
                break;
            case "prediction-upgrade":
                foreach (var effect in skills.SelectMany(skill => List(skill, "effects")).Where(effect => Text(effect, "type") == "predict-action"))
                {
                    Add(effect, "defensePercent", "defensePercentFlat");
                    Add(effect, "damageTaken", "incomingDamagePercent");
                }
                break;
            case "skill-upgrade":
                foreach (var skill in skills.Where(skill => Text(skill, "key") == Text(upgrade, "skillId") || Text(upgrade, "skillId") == "paladin:divine-smite" && Text(skill, "key") == "oathsworn:divine-smite"))
                {
                    if (upgrade["usesPerCombat"] is { } uses)
                        skill["usesPerCombat"] = uses.DeepClone();
                    if (Text(upgrade, "removeEffectId") is { Length: > 0 } gone)
                        skill["effects"] = new JsonArray([.. List(skill, "effects").Where(effect => Text(effect, "id") != gone).Select(effect => effect.DeepClone())]);
                    foreach (var effect in List(skill, "effects"))
                        if (Text(effect, "type") == "mark-target")
                        {
                            Add(effect, "damagePercent", "markDamagePercentFlat");
                            Add(effect, "hitPercent", "markHitPercent");
                        }
                        else if (Text(effect, "type") == "tactical-mark")
                        {
                            Add(effect, "damagePercent", "tacticalDamagePercentFlat");
                            Add(effect, "turnAdvance", "tacticalTurnAdvanceFlat");
                        }
                    foreach (var effect in List(skill, "onHitEffects"))
                    {
                        if (Text(effect, "type") == Text(upgrade, "onHitType"))
                            Add(effect, "amount", "onHitAmountFlat");
                        if (Text(effect, "type") == "bonus-damage-max-mana-percent")
                        {
                            Add(effect, "amount", "bonusDamageMaxManaPercentFlat");
                            effect["elements"] = new JsonArray([.. Texts(effect, "elements", "element").Concat(Texts(upgrade, "addElements")).Distinct().Select(element => (JsonNode)element)]);
                        }
                    }
                }
                break;
        }
    }

    // ---------- What stands ----------

    static ClassPassive Passive(string id, string name, List<JsonObject> effects, IEnumerable<JsonObject> onWeaker, IReadOnlyDictionary<string, int> levels) => new()
    {
        Id = id, Name = name,
        Effects = [.. effects.SelectMany(effect => Standing(effect, "")), .. onWeaker.SelectMany(effect => Standing(effect, "")).Select(standing => standing with { Recipient = StandingEffect.WeakerEnemies })],
        Triggers = [.. effects.SelectMany(effect => Triggers(effect, levels))],
    };

    /// <summary>The percentage a fighter's classes add to the damage of spells of an element: GM7's, which the old game gave some skills too.</summary>
    public static double SpellDamagePercent(ClassKit kit, string element) => kit.Levels.SelectMany(one => EffectsOf(one.Key, one.Value))
        .SelectMany(effect => Text(effect, "type") == "passive" ? List(effect, "effects") : [effect])
        .Where(effect => Text(effect, "type") == "spell-damage-percent" && (Text(effect, "element") is "" or "all" || Text(effect, "element") == element)).Sum(effect => Number(effect, "amount"));

    static readonly string[] Animals = ["wolf", "bear", "griffon"];

    // A bare effect of a rank or a passive, or one that stands while a skill runs (with the weapon the skill is for).
    static IEnumerable<StandingEffect> Standing(JsonObject e, string skillWeapon)
    {
        var (type, amount, target) = (Text(e, "type"), Number(e, "amount"), Text(e, "target"));
        var weapon = TypeOfWeapon(e) is { Length: > 0 } own ? own : skillWeapon;
        static StandingEffect[] Self(Effect effect, EffectCondition? condition = null) => [new() { Effect = effect, While = condition }];
        static StandingEffect[] For(string recipient, Effect effect, EffectCondition? condition = null) => [new() { Effect = effect, Recipient = recipient, While = condition }];
        static StandingEffect[] Defenses(string recipient, EffectCondition condition, double amount) =>
            [.. DefenseKeys.All.SelectMany(key => For(recipient, new DefensePermanentPercent { Target = key, Amount = amount }, condition))];
        var fencer = new EffectCondition { Fencer = true };
        return type switch
        {
            "stat-permanent-percent" => Self(new StatPermanentPercent { Target = target, Amount = amount }),
            "conditional-stat-permanent-percent" => Self(new StatPermanentPercent { Target = target, Amount = amount }, Condition(e)),
            "daylight-stat-permanent-percent" => Self(new StatPermanentPercent { Target = target, Amount = amount }, new() { World = EffectCondition.Day }),
            "stat-permanent-percent-per-enemy" => Self(new StatPermanentPercentPerEnemy { Target = target, Amount = amount }),
            "all-stats-permanent-percent" => Self(new AllStatsPermanentPercent { Amount = amount }),
            "conditional-all-stats-permanent-percent" => Self(new AllStatsPermanentPercent { Amount = amount }, Condition(e)),
            "all-stats-permanent-percent-per-class-level" => Self(new AllStatsPermanentPercentPerClassLevel { Amount = amount, MinimumLevel = (int)Number(e, "minimumLevel", 1) }),
            "combat-all-stats-percent-per-gold" => Self(new CombatAllStatsPercentPerGold { Amount = amount, GoldPerStep = Number(e, "goldPerStep", 5), Maximum = Number(e, "maximum", 20) }),
            "combat-all-stats-percent-per-turn" => Self(new CombatAllStatsPercentPerTurn { Amount = amount, MaximumTurns = Number(e, "maximumTurns") }),
            "party-stat-percent" => [.. Texts(e, "targets", "target").SelectMany(one => For(StandingEffect.AllAllies, new StatPercent { Target = one, Amount = amount }))],
            "stat-percent" => Self(new StatPercent { Target = target, Amount = amount }),
            "allied-base-stats-percent" => For(StandingEffect.OtherAllies, new AllStatsPercent { Amount = amount }),
            "enemy-base-stats-percent" => For(StandingEffect.AllEnemies, new AllStatsPercent { Amount = amount }),
            "share-artifact-stats-percent" => Self(new ShareArtifactStatsPercent { Amount = amount })[0] is var share ? [share with { Recipient = StandingEffect.OtherAllies }] : [],
            "artifact-stat-power-percent" => Self(new ArtifactStatPowerPercent { Amount = amount }),
            "artifact-count-defense-percent" => Self(new DefensePermanentPercent { Target = DefenseKeys.Armor, Amount = amount }, new() { ArtifactsAtLeast = (int)Number(e, "minimum", 1) }),
            "defense-permanent-percent" => Self(new DefensePermanentPercent { Target = target, Amount = amount }),
            "defense-percent" when skillWeapon.Length == 0 && e["durationTurns"] is null => Self(new DefensePermanentPercent { Target = target, Amount = amount }, new() { EnemiesAtLeast = 2 }),
            "conditional-defense-percent" => Self(new DefensePermanentPercent { Target = target, Amount = amount }, Condition(e)),
            "defense-cap" => Self(new DefenseCap { Target = target, Amount = amount }),
            "fencer-evasion-percent" => Self(new DefensePermanentPercent { Target = DefenseKeys.Evasion, Amount = amount }, fencer),
            "journey-party-defense-percent" => Defenses(StandingEffect.AllAllies, new() { World = EffectCondition.Journey }, amount),
            "quest-defense-percent" => Defenses(StandingEffect.Self, new() { World = EffectCondition.TravelQuest }, amount),
            "equipment-armor-percent" => Self(new EquipmentArmorPercent { Amount = amount, ArmorType = Text(e, "armorType") }),
            "heavy-armor-evasion-penalty-reduction" => Self(new HeavyArmorEvasionPenaltyReduction { Amount = amount }),
            "stance-bonus-percent" => Self(new StanceBonusPercent { Amount = amount }),
            "party-stance-bonus-percent" => For(StandingEffect.AllAllies, new StanceBonusPercent { Amount = amount }),
            "max-hp-percent" => Self(new MaxHpPercent { Amount = amount }),
            "max-mana-percent" => Self(new MaxManaPercent { Amount = amount }),
            "turn-meter-gain-percent" => Self(new TurnMeterGainPercent { Amount = amount }),
            "action-points-flat" => Self(new TurnStartAp { Amount = amount }),
            "summon-base-stats-percent" => Self(new SummonBaseStatsPercent { Amount = amount }),
            "natural-weapon" => Self(new NaturalWeapon { Weapon = Text(e, "weapon") }),
            "action-restriction" => Self(new ActionRestriction { AllowedActions = Texts(e, "allowedActions") }),

            "weapon-power-percent" => Self(new WeaponPowerPercent { Amount = amount, WeaponType = weapon }),
            "weapon-hit-percent" => Self(new WeaponHitPercent { Amount = amount, WeaponType = weapon }),
            "weapon-crit-flat" => Self(new WeaponCritFlat { Amount = amount, WeaponType = weapon }),
            "fencer-weapon-power-percent" => Self(new WeaponPowerPercent { Amount = amount }, fencer),
            "fencer-weapon-hit-percent" => Self(new WeaponHitPercent { Amount = amount }, fencer),
            "fencer-weapon-crit-flat" => Self(new WeaponCritFlat { Amount = amount }, fencer),
            "unarmed-power-flat" => Self(new WeaponPowerFlat { Amount = amount, WeaponType = WeaponFit.Unarmed }),
            "unarmed-power-percent" => Self(new WeaponPowerPercent { Amount = amount, WeaponType = WeaponFit.Unarmed }),
            "unarmed-hit-percent" => Self(new WeaponHitPercent { Amount = amount, WeaponType = WeaponFit.Unarmed }),
            "unarmed-scaling" => Self(new WeaponScaling { Amount = amount, Stat = Text(e, "stat"), WeaponType = WeaponFit.Unarmed }),
            "weapon-scaling" => Self(new WeaponScaling { Amount = amount, Stat = Text(e, "stat"), WeaponType = weapon }),
            "weapon-power-multiplier" => Self(new WeaponPowerMultiplier { Amount = amount }),
            "conditional-weapon-hit-percent-per-enemy" => Self(new WeaponHitPercentPerEnemy { Amount = amount, ReductionPerEnemy = Number(e, "reductionPerEnemy"), Minimum = Number(e, "minimum"), WeaponType = weapon }),
            "weapon-hit-always" => Self(new WeaponHitAlways { WeaponType = weapon }),
            "weapon-crit-always" => Self(new WeaponCritAlways { WeaponType = weapon }),
            "weapon-crit-disabled" => Self(new WeaponCritDisabled()),
            "critical-damage-percent" => Self(new CritDamagePercent { Amount = amount }),
            "weapon-armor-pierce-percent" => Self(new WeaponArmorPiercePercent { Amount = amount, WeaponType = weapon }),
            "weapon-power-percent-vs-race" => Self(new WeaponPowerPercentVsRace { Amount = amount, RaceIds = Texts(e, "raceIds", "raceId") }, With(weapon)),
            "weapon-power-percent-vs-class" => Self(new WeaponPowerPercentVsClass { Amount = amount, ClassIds = Texts(e, "classIds", "classId") }, With(weapon)),
            "weapon-power-percent-by-untouched" => Self(new WeaponPowerPercentByUntouched { Amount = Number(e, "maxAmount"), CutoffPercent = Number(e, "cutoffPercent", 50) }, With(weapon)),
            "first-attack-damage-percent" => Self(new FirstAttackDamagePercent { Amount = amount }),
            "weapon-damage-before-first-turn-percent" => Self(new WeaponDamageBeforeFirstTurnPercent { Amount = amount }),
            "repeat-target-damage-percent" => Self(new RepeatTargetDamagePercent { Amount = amount }),
            "melee-random-bonus-damage" => Self(new MeleeRandomBonusDamage { Chance = Number(e, "chance"), Minimum = Number(e, "minimum"), Maximum = Number(e, "maximum") }),
            "echo-weapon-hit" => Self(new EchoWeaponHit { Amount = amount }),
            "echo-next-attack-percent" => Self(new EchoWeaponHit { Amount = amount, EveryHit = true }, With(weapon)),
            "fencer-riposte" => Self(new Riposte { Amount = amount }, fencer),
            "gambit-miss-refund-ap" => Self(new GambitMissRefundAp { Amount = amount }),
            "lifesteal-percent" => Self(new WeaponLifestealPercent { Amount = amount }, With(weapon)),

            "outgoing-damage-percent" or "outgoing-attack-damage-percent" => Self(new OutgoingAttackDamagePercent { Amount = amount, AttackKinds = Texts(e, "attackKinds") }),
            "outgoing-damage-percent-per-enemy" => Self(new OutgoingDamagePercentPerEnemy { Amount = amount, MaximumEnemies = Number(e, "maximumEnemies", 5) }),
            "damage-percent-vs-race" => Self(new DamagePercentVsRace { Amount = amount, RaceIds = Texts(e, "raceIds", "raceId") }),
            "damage-percent-vs-class" => Self(new DamagePercentVsClass { Amount = amount, ClassIds = Texts(e, "classIds", "classId") }),
            "damage-percent-vs-low-hp" => Self(new DamagePercentVsLowHp { Amount = amount, ThresholdPercent = Number(e, "threshold") }),
            "damage-percent-by-untouched" => Self(new DamagePercentByUntouched { Amount = Number(e, "maxAmount"), CutoffPercent = Number(e, "cutoffPercent", 50) }),
            "damage-percent-vs-stunned" => Self(new DamagePercentVsStunned { Amount = amount }),
            "random-damage-percent" => Self(new RandomDamagePercent { ChancePerLuck = Number(e, "chancePerLuck"), MinimumPerLuck = Number(e, "minimumPerLuck"), MaximumPerLuck = Number(e, "maximumPerLuck") }),
            "psychic-skill-damage-percent" => Self(new SkillPowerPercent { Amount = amount, ClassId = "psykic" }),
            "next-damage-unreducible" => Self(new NextDamageUnreducible()),
            "next-damage-overload" => Self(new NextDamageOverload { Amount = Number(e, "damagePercent"), ArmorPiercePercent = Number(e, "armorPiercePercent"), ManaBurnPercent = Number(e, "manaBurnPercent") }),

            "incoming-damage-percent" or "incoming-attack-damage-percent" => Self(new IncomingAttackDamagePercent { Amount = amount, AttackKinds = Texts(e, "attackKinds") }),
            "stance-incoming-damage-percent" => Self(new IncomingAttackDamagePercent { Amount = amount }, new() { Stance = Text(e, "stance") is { Length: > 0 } one ? one : EffectCondition.AnyStance }),
            "animal-summon-incoming-damage-percent" => [new() { Effect = new IncomingAttackDamagePercent { Amount = amount }, Recipient = StandingEffect.Summons, Races = Animals }],
            "incoming-damage-percent-vs-race" => Self(new IncomingRaceDamagePercent { Amount = amount, RaceIds = Texts(e, "raceIds", "raceId") }),
            "incoming-damage-percent-vs-class" => Self(new IncomingDamagePercentVsClass { Amount = amount, ClassIds = Texts(e, "classIds", "classId") }),
            "incoming-spell-damage-percent" => Self(new IncomingSpellDamagePercent { Amount = amount, Element = Text(e, "element") }),
            "incoming-spell-damage-percent-vs-race" => Self(new IncomingSpellDamagePercentVsRace { Amount = amount, RaceIds = Texts(e, "raceIds", "raceId") }),
            "incoming-spell-extra-reduction-chance" => Self(new IncomingSpellExtraReductionChance { Chance = Number(e, "chance"), Amount = amount }),
            "incoming-weapon-hit-percent" => Self(new IncomingWeaponHitPercent { Amount = amount, WeaponType = weapon }),
            "element-resistance-percent" => Self(new ElementResistancePercent { Amount = amount, Element = Text(e, "element") }),
            "armor-percent-on-weapon-hit" => Self(new ArmorPercentOnWeaponHit { Amount = amount, Maximum = Number(e, "maximum", 100) }),
            "lich-mana-barrier" => Self(new LichManaBarrier()),
            "reflect-spell-damage-percent" => Self(new ReflectSpellDamagePercent { Amount = amount }),
            "mana-from-elemental-spell-damage" => Self(new ManaFromElementalSpellDamage { Amount = amount }),
            "stun-immunity" => Self(new StunImmunity()),
            "target-priority-flat" => Self(new TargetPriorityFlat { Amount = amount }),
            "untargetable-while-own-summon-alive" => Self(new UntargetableWhileOwnSummonAlive()),
            "intercept-ally-attack-chance" => Self(new InterceptAllyAttackChance { Amount = amount }),

            "overheal-barrier-percent" => Self(new OverhealBarrierPercent { Amount = amount }),
            "low-hp-healing-percent" => Self(new LowHpHealingPercent { Amount = amount, ThresholdPercent = Number(e, "threshold", 50) }),
            "poison-healing-reduction-percent" => Self(new PoisonHealingReductionPercent { Amount = amount }),
            "turn-start-restore-percent" => Self(new TurnStartRestorePercent { Hp = Number(e, "hp"), Mana = Number(e, "mana") }),
            "team-turn-start-restore-percent" => For(StandingEffect.AllAllies, new TurnStartRestorePercent { Hp = Number(e, "hp"), Mana = Number(e, "mana") }),
            "blood-supply-turn-restore" => Self(new BloodSupplyTurnRestore { Hp = Number(e, "hp"), Mana = Number(e, "mana") }),
            "ki-pool-percent-level" => Self(new KiPoolPercentLevel { Amount = amount }),
            "ki-regen-turns" => Self(new KiRegenTurns { Turns = (int)Number(e, "turns", 2), Amount = Number(e, "amount", 1) }),
            "turn-start-max-hp-loss-percent" => Self(new TurnStartMaxHpLossPercent { Amount = amount }),

            "trap-limit-flat" => Self(new TrapLimitFlat { Amount = amount }),
            "trap-damage-percent" => Self(new TrapDamagePercent { Amount = amount }),
            "trap-armor-pierce-percent" => Self(new TrapArmorPiercePercent { Amount = amount }),
            "trap-additional-triggers" => Self(new TrapAdditionalTriggers { Amount = amount }),
            "trap-retention-chance" => Self(new TrapRetentionChance { Amount = amount }),
            "consumable-retention-chance" => Self(new ConsumableRetentionChance { Amount = amount }),
            "party-consumable-power-percent" => For(StandingEffect.AllAllies, new ConsumablePowerPercent { Amount = amount }),
            _ when Later.ContainsKey(type) || IsUpgrade(e) || TriggerKinds.Contains(type) => [],
            _ => throw new InvalidOperationException($"no kind of the port's for {e.ToJsonString()}"),
        };
    }

    static EffectCondition? With(string weapon) => weapon.Length > 0 ? new() { WeaponType = weapon } : null;

    static EffectCondition Condition(JsonObject e) => Text(e, "condition") switch
    {
        "heavy-armor" => new() { ArmorTypes = ["heavy"] },
        "no-heavy-armor" => new() { NotArmorTypes = ["heavy"] },
        "light-or-clothing" => new() { ArmorTypes = ["light", "clothing"] },
        "clothing" => new() { ArmorTypes = ["clothing"] },
        "opponent-race" => new() { EnemyRaces = Texts(e, "raceIds") },
        "no-party-allies" => new() { Alone = true },
        "single-opponent" => new() { EnemiesAtLeast = 1, EnemiesAtMost = 1 },
        "hp-below-percent" => new() { HpBelowPercent = Number(e, "threshold") },
        "river-zone" => new() { World = EffectCondition.River },
        "forest-zone" => new() { World = EffectCondition.Forest },
        var other => throw new InvalidOperationException($"no condition of the port's for {other}"),
    };

    // ---------- What happens at a moment ----------

    static readonly string[] TriggerKinds = ["poison-on-hit", "dispel-on-hit", "hex-on-hit", "kill-turn-advance", "spread-affliction-on-kill", "summon-death-resource-percent", "combat-start-random-animal", "low-health-random-summon"];

    static AppliedEffect Put(Effect effect, string recipient = AppliedEffect.Self, int? turns = null) => new() { Effect = effect, Recipient = recipient, DurationTurns = turns };

    static IEnumerable<ClassTrigger> Triggers(JsonObject e, IReadOnlyDictionary<string, int> levels)
    {
        static ClassTrigger[] On(string moment, params AppliedEffect[] effects) => [new() { When = moment, Effects = effects }];
        return Text(e, "type") switch
        {
            "poison-on-hit" => On(ClassTrigger.Hit, Put(new ClassPoison { Amount = Number(e, "amount"), PercentMaxHp = Number(e, "percentMaxHp") }, AppliedEffect.Target, Turns(e))),
            "dispel-on-hit" => On(ClassTrigger.Hit, Put(new Dispel { Amount = Number(e, "amount", 1) }, AppliedEffect.Target)),
            "hex-on-hit" => On(ClassTrigger.Hit, Put(new DefensePercent { Target = DefenseKeys.Armor, Amount = -Number(e, "armorPercent") }, AppliedEffect.Target, Turns(e))),
            "kill-turn-advance" => On(ClassTrigger.Kill, Put(new ShiftTurnMeter { Amount = Number(e, "amount") })),
            "spread-affliction-on-kill" => On(ClassTrigger.EnemyFalls, Put(new SpreadAffliction(), AppliedEffect.Target)),
            "summon-death-resource-percent" => On(ClassTrigger.SummonFalls, Put(new Heal { MaxPercent = Number(e, "hp") }), Put(new RestoreMana { MaxPercent = Number(e, "mana") })),
            "combat-start-random-animal" => On(ClassTrigger.BattleStart, Put(new SummonAnimals { RaceIds = Texts(e, "raceIds"), LevelFactor = Number(e, "maxLevelFactor", 0.5), Count = (int)Number(e, "count", 1) })),
            // Strictly below that share of the level.
            "low-health-random-summon" => [new() { When = ClassTrigger.LowHp, ThresholdPercent = Number(e, "hpThresholdPercent", 10), Effects = [Put(new SummonAnimals { ClassId = Text(e, "classId"), LevelFactor = Number(e, "maxLevelFactor", 0.5) - 1e-6 })] }],
            _ => [],
        };
    }

    // ---------- Skills ----------

    static ClassSkill Skill(JsonObject skill)
    {
        var (cooldown, weapon) = (Text(skill, "cooldown"), Text(skill, "requiredWeaponType") is "all" ? "" : Text(skill, "requiredWeaponType"));
        var effects = List(skill, "effects").ToList();
        // The old lists: marks and foretellings before everything else, then what acts, then what lasts, each in its order.
        var marks = effects.Select(effect => Text(effect, "type") switch
        {
            "mark-target" => Put(new MarkTarget { DamagePercent = Number(effect, "damagePercent"), HitPercent = Number(effect, "hitPercent") }, AppliedEffect.Target),
            "tactical-mark" => Put(new MarkTarget { DamagePercent = Number(effect, "damagePercent"), TurnAdvance = Number(effect, "turnAdvance"), Shared = true }, AppliedEffect.Target),
            "read-intent" => Put(new ReadIntent(), AppliedEffect.Target),
            "predict-action" => Put(new PredictAction { DefensePercent = Number(effect, "defensePercent", 75), DamageTakenPercent = Number(effect, "damageTaken"), Turns = (int)Number(effect, "durationTurns", 2) }, AppliedEffect.Target),
            _ => null,
        }).OfType<AppliedEffect>().ToList();
        var used = List(skill, "onActivateEffects").ToList();
        // What stands while it runs in the port though the old skill put it on its user for the battle: Sharmat's loss of HP.
        var bleeds = used.Where(effect => Text(effect, "type") == "turn-start-max-hp-loss-percent").ToList();
        var whole = Text(skill, "target") == "all-allies" ? AppliedEffect.AllAllies : AppliedEffect.Self;
        var acts = used.Except(bleeds).Select(effect => (Acts: ActsAtOnce(effect, skill, whole).ToList(), effect)).ToList();
        var triggers = new List<ClassTrigger>();
        void On(string moment, IEnumerable<AppliedEffect> list, EffectCondition? condition = null, IReadOnlyList<string>? races = null)
        {
            if (list.ToList() is { Count: > 0 } all)
                triggers.Add(new() { When = moment, Effects = all, While = condition, Races = races ?? [] });
        }
        On(ClassTrigger.Use, marks);
        foreach (var (list, effect) in acts)
            On(ClassTrigger.Use, list, races: Flag(effect, "animalOnly") ? Animals : null);
        if (used.FirstOrDefault(effect => Text(effect, "type") == "sunflare") is { } flare)
        {
            AppliedEffect Light(string damage) => Put(new SkillDamage { Power = new() { Base = Number(flare, damage) }, Elements = ["holy"] }, AppliedEffect.AllEnemies);
            On(ClassTrigger.Use, [Light("dayDamage")], new() { World = EffectCondition.Day });
            On(ClassTrigger.Use, [Light("nightDamage")], new() { World = EffectCondition.Night });
        }
        On(ClassTrigger.Use, used.Except(bleeds).Where(effect => !Instant.Contains(Text(effect, "type"))).SelectMany(effect => Lasting(effect, whole, Turns(effect))));
        On(ClassTrigger.Hit, effects.Where(effect => Text(effect, "type") == "enhanced-poison-on-hit").SelectMany(effect =>
            new[] { Put(new ClassPoison { PercentMaxHp = Number(effect, "percentMaxHp") }, AppliedEffect.Target, Turns(effect)), Put(new WeaponHitPercent { Amount = -Number(effect, "hitPercentPenalty") }, AppliedEffect.Target, Turns(effect)) }));
        foreach (var hit in List(skill, "onHitEffects").GroupBy(TypeOfWeapon))
        {
            On(ClassTrigger.Hit, hit.Where(effect => Text(effect, "type") != "steal-equipped-weapon-on-crit").SelectMany(OnHit), With(hit.Key));
            On(ClassTrigger.CriticalHit, hit.Where(effect => Text(effect, "type") == "steal-equipped-weapon-on-crit").Select(_ => Put(new StealWeapon(), AppliedEffect.Target)), With(hit.Key));
        }
        On(ClassTrigger.AfterAttack, List(skill, "afterAttackEffects").SelectMany(effect => Lasting(effect, AppliedEffect.Self, Turns(effect))));
        On(ClassTrigger.End, List(skill, "onExpireEffects").SelectMany(effect => Lasting(effect, AppliedEffect.Self, Turns(effect))));
        if (effects.Any(effect => Text(effect, "type") == "next-damage-unreducible"))
            On(ClassTrigger.End, [Put(new IncomingAttackDamagePercent { Amount = -35 }, AppliedEffect.AllAllies, 4)]);
        var longer = skill["dynamicDurationTurns"] as JsonObject;
        var paid = used.FirstOrDefault(effect => effect["hpCostPercent"] is not null);
        return new()
        {
            Id = Text(skill, "key"), Name = Text(skill, "name"), ClassId = Text(skill, "classId"),
            Target = Text(skill, "target") is var target && target is ClassSkill.Enemy or ClassSkill.Ally ? target : "", TargetRaces = Texts(skill, "requiredTargetRaceIds"),
            While = Text(skill, "requiredLoadout") == "fencer" ? new() { Fencer = true } : null,
            ActionPoints = Number(skill, "actionPoints"), ManaPercent = Number(skill, "manaCostMaxPercent"), HpPercent = paid is null ? 0 : Number(paid, "hpCostPercent"), Ki = (int)Number(skill, "kiCost"),
            Silver = Number(skill, "moneyCostSilver"), Item = cooldown == "item" ? Text(skill, "requiredItemId") : "", BloodSupplies = Text(skill, "requiredResource") == "blood-supplies" ? (int)Number(skill, "minimumResource", 1) : 0,
            UsesPerBattle = cooldown == "combat" ? (int)Number(skill, "usesPerCombat", 1) : 0, RestDays = cooldown == "daily" ? (int)Number(skill, "cooldownDays", 1) : 0, OncePerTurn = Flag(skill, "oncePerTurn"),
            DieSides = Flag(skill, "rollUntilSuccess") ? (int)Number(skill, "dieSides", 6) : 0,
            Turns = Flag(skill, "instant") ? 0 : longer is null ? (int)Number(skill, "durationTurns") : (int)Number(longer, "base", 1), TurnsAttribute = longer is null ? "" : Text(longer, "stat"), PointsPerTurn = longer is null ? 1 : Number(longer, "per", 1),
            Attacks = (int)Number(skill, "durationAttacks"), WeaponType = weapon,
            Effects = [.. effects.Where(effect => Text(effect, "type") is not ("mark-target" or "tactical-mark" or "predict-action" or "read-intent" or "enhanced-poison-on-hit")).SelectMany(effect => Standing(effect, weapon)),
                .. List(skill, "onHitEffects").Where(effect => Text(effect, "type") == "lifesteal-percent").SelectMany(effect => Standing(effect, weapon)), .. bleeds.SelectMany(effect => Standing(effect, "")),
                .. Number(skill, "offensePowerPercent") is > 0 and var focus ? [new StandingEffect { Effect = new OffensePowerPercent { Amount = focus } }] : Array.Empty<StandingEffect>()],
            Triggers = triggers,
        };
    }

    static readonly string[] Instant = ["restore-full-resources", "refresh-other-skills", "consume-all-blood-supplies-stat-percent", "restore-resource-percent", "ki-restore-mana", "random-animal-summon", "weapon-attack-all-enemies",
        "apply-skill-effects", "resource-exchange", "start-duel", "guard-ally", "shift-turn-meters", "raise-standard", "gambit-strike", "execute-strike", "blood-transfusion", "restore-summons-percent", "buff-summons-defense-percent",
        "poison-all-enemies", "sunflare"];

    static IEnumerable<AppliedEffect> ActsAtOnce(JsonObject e, JsonObject skill, string whole)
    {
        var turns = Turns(e) ?? Turns(skill);
        switch (Text(e, "type"))
        {
            case "restore-full-resources":
                return [Put(new Heal { MaxPercent = 100 }), Put(new RestoreMana { MaxPercent = 100 })];
            case "refresh-other-skills":
                return [Put(new RefreshSkills())];
            case "consume-all-blood-supplies-stat-percent":
                return [Put(new AllStatsPercentPerBloodSupply { Amount = Number(e, "amountPerStack", 10) }, turns: turns)];
            case "restore-resource-percent":
                return Restored(e, Text(e, "recipient") == "all-allies" ? AppliedEffect.AllAllies : whole, Number(e, "hp"), Number(e, "mana"));
            case "ki-restore-mana":
                return [Put(new SkillMana { MaxPercent = Number(e, "percent"), Power = new() { Primary = AttributeKeys.Mind, PrimaryRatio = Number(e, "mindRatio") } })];
            // The Botanomancer's names a lowest and a highest level, which the old game never read.
            case "random-animal-summon":
                return [Put(new SummonAnimals { RaceIds = Texts(e, "raceIds") is { Length: > 0 } races ? races : Animals, LevelFactor = Number(e, "maxLevelFactor", 0.5), Count = (int)Number(e, "count", 1) })];
            case "weapon-attack-all-enemies":
                return [Put(new WeaponStrike { PowerPercent = (Number(e, "damageMultiplier", 1) - 1) * 100 }, AppliedEffect.AllEnemies)];
            case "gambit-strike":
                return [Put(new WeaponStrike { PowerPercent = Number(e, "powerPercent"), HitPercent = Number(e, "hitPercent"), RefundAp = Number(e, "refundAp"), MissEndsTurn = true }, AppliedEffect.Target)];
            case "execute-strike":
                return [Put(new WeaponStrike { ThresholdPercent = Number(e, "threshold", 35), ThresholdPowerPercent = Number(e, "damagePercent", 35) }, AppliedEffect.Target)];
            case "start-duel":
                return [Put(new DuelLock(), AppliedEffect.Target, turns)];
            case "guard-ally":
                return [Put(new GuardAlly(), AppliedEffect.FriendlyTarget, turns)];
            case "shift-turn-meters":
                return [Put(new ShiftTurnMeter { Amount = Number(e, "allyAmount") }), Put(new ShiftTurnMeter { Amount = Number(e, "enemyAmount") }, AppliedEffect.Target)];
            case "raise-standard":
                return [Put(new RaiseStandard { HpPercent = Number(e, "hpPercent", 15), DamagePercent = Number(e, "damagePercent", 15) })];
            case "resource-exchange":
                return [Put(new RestoreMana { MaxPercent = Number(e, "manaRestorePercent") })];
            case "blood-transfusion":
                return [Put(new Heal { MaxPercent = Number(e, "healPercent") }, AppliedEffect.FriendlyTarget)];
            case "restore-summons-percent":
                return Restored(e, AppliedEffect.Summons, Number(e, "amount"), Number(e, "amount"));
            case "buff-summons-defense-percent":
                return [Put(new DefensePercent { Target = Text(e, "target") is { Length: > 0 } target ? target : DefenseKeys.Armor, Amount = Number(e, "amount") }, AppliedEffect.Summons, Turns(e) ?? 2)];
            case "poison-all-enemies":
                return [Put(new ClassPoison { Amount = Number(e, "damage"), PercentMaxHp = Number(e, "percentMaxHp") }, AppliedEffect.AllEnemies, turns)];
            case "apply-skill-effects":
                return Powered(e);
            default:
                return [];
        }
    }

    static IEnumerable<AppliedEffect> Restored(JsonObject e, string recipient, double hp, double mana)
    {
        if (hp > 0)
            yield return Put(new Heal { MaxPercent = hp }, recipient);
        if (mana > 0)
            yield return Put(new RestoreMana { MaxPercent = mana }, recipient);
    }

    // The old apply-skill-effects: a power of the skill's own, and effects as a spell's.
    static IEnumerable<AppliedEffect> Powered(JsonObject e)
    {
        var (primary, secondary) = (e["primary"] as JsonObject ?? [], e["secondary"] as JsonObject ?? []);
        var power = new SkillPower { Base = Number(e, "basePower"), Primary = Text(primary, "stat"), PrimaryRatio = Number(primary, "ratio"), Secondary = Text(secondary, "stat"), SecondaryRatio = Number(secondary, "ratio") };
        var elements = Texts(e, "elements", "element");
        foreach (var effect in List(e, "effects"))
        {
            var recipient = Text(effect, "recipient") is { Length: > 0 } named ? named : AppliedEffect.Target;
            yield return Text(effect, "type") switch
            {
                "damage" => Put(new SkillDamage { Power = power, Elements = elements }, recipient),
                "heal" => Put(new SkillHeal { Power = power }, recipient),
                "stun" => Put(new StunFor(), recipient, Turns(effect)),
                "stun-chance" => Put(new StunChance { Amount = Number(effect, "amount") }, recipient, Turns(effect)),
                "stat-percent" => Put(new StatPercent { Target = Text(effect, "target"), Amount = Number(effect, "amount") }, recipient, Turns(effect)),
                "all-stats-percent" => Put(new AllStatsPercent { Amount = Number(effect, "amount") }, recipient, Turns(effect)),
                "remove-random-debuff" => Put(new Cure { Amount = Number(effect, "amount", 1) }, recipient),
                "summon-friendly" => Put(new SummonCreature { Creature = Text(effect, "enemyId"), Count = (int)Number(effect, "count", 1), MostActive = effect["maxActive"] is null ? null : (int)Number(effect, "maxActive"), StatsPercent = Number(effect, "summonBaseStatsPercent") }),
                var type => throw new InvalidOperationException($"no kind of the port's for a skill's {type}"),
            };
        }
    }

    static IEnumerable<AppliedEffect> OnHit(JsonObject e) => Text(e, "type") switch
    {
        "bonus-damage-max-mana-percent" => [Put(new DamageMaxManaPercent { Amount = Number(e, "amount"), Elements = Texts(e, "elements", "element") }, AppliedEffect.Target)],
        "blood-supplies-flat" => [Put(new GainBloodSupplies { Amount = Number(e, "amount") })],
        "target-all-stats-percent" => [Put(new AllStatsPercent { Amount = Number(e, "amount") }, AppliedEffect.Target, Turns(e))],
        "stun-chance" => [Put(new StunChance { Amount = Number(e, "amount") }, AppliedEffect.Target, Turns(e))],
        "stun" => [Put(new StunFor(), AppliedEffect.Target, Turns(e))],
        "lifesteal-percent" => [],
        var type when Later.ContainsKey(type) => [],
        var type => throw new InvalidOperationException($"no kind of the port's for a hit's {type}"),
    };

    // What is put on its user or their side for some turns.
    static IEnumerable<AppliedEffect> Lasting(JsonObject e, string recipient, int? turns)
    {
        var (type, amount) = (Text(e, "type"), Number(e, "amount"));
        Effect? effect = type switch
        {
            "stat-percent" => new StatPercent { Target = Text(e, "target"), Amount = amount },
            "all-stats-percent" => new AllStatsPercent { Amount = amount },
            "defense-percent" => new DefensePercent { Target = Text(e, "target"), Amount = amount },
            "weapon-hit-percent" => new WeaponHitPercent { Amount = amount, WeaponType = TypeOfWeapon(e) },
            "spell-power-percent" => new SpellPowerPercent { Amount = amount, Element = Text(e, "element") },
            "outgoing-attack-damage-percent" or "outgoing-damage-percent" => new OutgoingAttackDamagePercent { Amount = amount, AttackKinds = Texts(e, "attackKinds") },
            "incoming-damage-percent" or "incoming-attack-damage-percent" => new IncomingAttackDamagePercent { Amount = amount, AttackKinds = Texts(e, "attackKinds"), Hits = (int)Number(e, "durationHits") },
            "incoming-weapon-damage-percent" => new IncomingWeaponDamagePercent { Amount = amount },
            "incoming-weapon-hit-always" => new IncomingWeaponHitAlways(),
            "turn-start-restore-percent" => new TurnStartRestorePercent { Hp = Number(e, "hp"), Mana = Number(e, "mana") },
            "taunt-chance" => new TauntChance { Amount = amount },
            "target-priority-flat" => new TargetPriorityFlat { Amount = amount },
            "stun" => new StunFor(),
            "set-resources-flat" => new SetResources { Hp = e["hp"] is null ? null : Number(e, "hp"), Mana = e["mana"] is null ? null : Number(e, "mana") },
            _ when Later.ContainsKey(type) => null,
            _ => throw new InvalidOperationException($"no kind of the port's for {e.ToJsonString()} on somebody"),
        };
        return effect is null ? [] : [Put(effect, recipient, effect is SetResources ? null : turns)];
    }
}
