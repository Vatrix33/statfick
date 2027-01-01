using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The old battle's scenes (Reference/old-game/battle-*.json; their form in Tools/OldGameOracle/shared/battle/scene.cjs) as
/// the port's battles: the same fighters with the same sheets, gear and timed effects, on the game's own races and items.
/// </summary>
static class OldScenes
{
    /// <summary>The shipped items and races as a battle reads them.</summary>
    public static BattleRules Rules => LazyRules.Value;
    static readonly Lazy<BattleRules> LazyRules = new(() => new(ItemRulesTests.Rules, SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)));

    /// <summary>
    /// The shipped items, but Tripwire and Paralytic Toxin with what they took in the old game (GM5-193, the user, 2026-12-25;
    /// <see cref="OldItemFiles.Losses"/>), so that the old scenes with them are followed to their end as before.
    /// </summary>
    public static ItemRules OldItems => LazyOldItems.Value;
    static readonly Lazy<ItemRules> LazyOldItems = new(() =>
    {
        var folder = Directory.CreateTempSubdirectory("statventure-old-items-");
        try
        {
            foreach (var id in OldItemFiles.Losses)
            {
                var path = Path.Combine(folder.FullName, ItemNames.ConsumablePath(id) + ".json");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, RecordSerializer.ToJsonUtf8(typeof(ItemConsumable), OldItemFiles.Taking(Rules.Items.Catalogue.Consumables[id], OldItemFiles.LostBefore)));
            }
            using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(folder.FullName)]);
            return new ItemRules(ItemCatalogue.Load(data), Rules.Items.Forge) { ClassNames = Rules.Items.ClassNames };
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    });

    static double Number(JsonElement parent, string name, double fallback = 0) =>
        parent.TryGetProperty(name, out var value) ? OldGameReference.Number(value) : fallback;

    static string? Text(JsonElement parent, string name) => parent.TryGetProperty(name, out var value) ? value.GetString() : null;

    /// <summary>The battle a scene starts, every draw the middle: the hero <c>player</c>, companions <c>ally-1</c> …, enemies <c>enemy-1</c> ….</summary>
    public static Battle Battle(JsonElement scene) => Start(scene, () => 0.5).Battle;

    /// <summary>
    /// The rules of a scene with classes (GM5 step A8): the old classes as <see cref="OldClasses"/> has them, the beasts a skill can call,
    /// and the scene's hour. A sheet has no classes yet (GM8), so it carries the number of what it has where nothing in a battle looks.
    /// </summary>
    /// <param name="items">Other items than the shipped ones: <see cref="OldItems"/> for a scene of the old game's.</param>
    /// <param name="spells">The spells there are, for a scene with spells.</param>
    public static BattleRules RulesWith(JsonElement scene, IReadOnlyList<Creature> beasts, ItemRules? items = null, SpellCatalogue? spells = null)
    {
        var minutes = Number(scene, "minutes", 480) % 1440;
        return new(items ?? ItemRulesTests.Rules, SheetContext.Plain.WithRaces(SheetCases.ShippedRaces))
        {
            Classes = sheet => sheet.FreePoints > 0 && sheet.FreePoints <= LazyKits.Count ? LazyKits[sheet.FreePoints - 1].Value : ClassKit.None,
            Spells = spells ?? SpellCatalogue.None,
            Creatures = () => beasts, Creature = id => beasts.FirstOrDefault(beast => beast.Id == id),
            World = place => place == EffectCondition.Day ? minutes is >= 360 and < 1080 : place == EffectCondition.Night && minutes is < 360 or >= 1080,
        };
    }

    // What fighters of the scenes have of classes, by the number their sheet carries.
    static readonly List<Lazy<ClassKit>> LazyKits = [];

    static int NumberOfClasses(JsonElement form)
    {
        if (!form.TryGetProperty("classes", out var classes))
            return 0;
        var (levels, supplies) = (classes.EnumerateObject().ToDictionary(one => one.Name, one => one.Value.GetInt32()), (int)Number(form, "bloodSupplies"));
        lock (LazyKits)
        {
            LazyKits.Add(new(() => OldClasses.Kit(levels, supplies)));
            return LazyKits.Count;
        }
    }

    /// <summary>A creature as the old game arms it (the first case of battle-skills).</summary>
    public static Creature Creature(JsonElement form) => new(Text(form, "id")!, Text(form, "name")!, Sheet(form), Traits(form));

    /// <summary>The same, with the draws its rules take and what happened as it began.</summary>
    /// <param name="names">What the enemies are called that the scene gives no name, by their place from 0 on; none: as the old log called them, "Enemy 1".</param>
    public static (Battle Battle, IReadOnlyList<BattleEvent> Began) Start(JsonElement scene, Func<double>? random = null, BattleRules? rules = null, Func<int, string>? names = null, BattleWeather? weather = null)
    {
        var party = scene.GetProperty("party").EnumerateArray().Select((f, i) => Fighter(f, i == 0 ? "player" : $"ally-{i}", BattleSide.Party, i == 0 ? "You" : $"Ally {i}"));
        var sparkling = scene.TryGetProperty("sparkling", out var indexes) ? indexes.EnumerateArray().Select(index => index.GetInt32()).ToHashSet() : [];
        var hunted = Text(scene, "objective") == "hunt";
        var enemies = scene.GetProperty("enemies").EnumerateArray().Select((f, i) =>
            Fighter(f, $"enemy-{i + 1}", BattleSide.Enemies, names?.Invoke(i) ?? $"Enemy {i + 1}", sparkling.Contains(i), empowered: hunted && i == 0));
        var fighters = party.Concat(enemies).ToList();
        var battle = new Battle(rules ?? Rules, fighters.Select(f => f.Fighter), random, weather);
        // A scene's companions come with more HP and Mana than they can have, so they are full by the battle's own maxima.
        foreach (var ally in battle.Fighters.Where(fighter => fighter.Side == BattleSide.Party).Skip(1))
            ally.Sheet = ally.Sheet with { Hp = (int)ally.MaxHp!.Value, Mana = (int)ally.MaxMana!.Value };
        var began = battle.Start();
        // The old scenes set these once the battle runs, the first turn begun.
        foreach (var (fighter, form) in fighters)
            Set(fighter, form);
        return (battle, began);
    }

    static void Set(Fighter fighter, JsonElement form)
    {
        if (form.TryGetProperty("hp", out var hp))
            fighter.Sheet = fighter.Sheet with { Hp = (int)Math.Min(hp.GetDouble(), fighter.MaxHp!.Value) };
        if (form.TryGetProperty("mana", out var mana))
            fighter.Sheet = fighter.Sheet with { Mana = (int)Math.Min(mana.GetDouble(), fighter.MaxMana!.Value) };
        if (form.TryGetProperty("effects", out var effects))
            fighter.Effects = [.. fighter.Effects, .. effects.EnumerateArray().Select(Timed)];
        if (!form.TryGetProperty("state", out var state))
            return;
        fighter.Waiting = new(Number(state, "rootedAp"), Number(state, "staggerAp"), Number(state, "trapApLoss"));
        // The old barrier holds a potion's as well; here that is its effect's.
        fighter.Barrier = state.TryGetProperty("barrierHp", out var barrier) ? barrier.GetDouble() - (fighter.BarrierTotal - fighter.Barrier) : fighter.Barrier;
    }

    static (Fighter Fighter, JsonElement Form) Fighter(JsonElement form, string id, BattleSide side, string name, bool sparkling = false, bool empowered = false)
    {
        var sheet = Sheet(form);
        // Whoever isn't You and has classes and no purse has what the old game gives a sheet that names none: 5 gold, which a Salesman counts.
        if (id != "player" && form.TryGetProperty("classes", out _) && !form.TryGetProperty("purse", out _))
            sheet = sheet with { Purse = new() { Gold = 5 } };
        name = Text(form, "name") ?? name;
        // A hunt's raise comes first; its word stands first too.
        if (empowered)
            sheet = Raised(sheet, 1.3);
        if (sparkling)
            (sheet, name) = (Raised(sheet, 1.4), $"Sparkling {name}");
        if (empowered)
            name = $"Empowered {name}";
        if (side == BattleSide.Party)
        {
            // Full as the scene's hero and companions are: outside a battle, before the maxima are fixed.
            sheet = sheet with { Hp = int.MaxValue, Mana = int.MaxValue };
            sheet = ActorRules.Settle(sheet, Rules.Sheets);
        }
        return (new(id, name, side, sheet) { Traits = Traits(form) with { Sparkling = sparkling, Empowered = empowered } }, form);
    }

    // An encounter's and a hunt's part of the old startRoster: all attributes higher.
    static ActorSheet Raised(ActorSheet sheet, double factor) => sheet with { Attributes = AttributeSet.From(key => (int)Math.Floor(sheet.Attributes[key] * factor)) };

    public static ActorSheet Sheet(JsonElement form)
    {
        var attributes = form.GetProperty("attributes");
        var equipment = form.TryGetProperty("equipment", out var worn) ? new ActorEquipment
        {
            PrimaryHand = Text(worn, "primaryHand"), OffHand = Text(worn, "offHand"), Armor = Text(worn, "armor"),
            Artifact1 = Text(worn, "artifact1"), Artifact2 = Text(worn, "artifact2"),
        } : new();
        var bonuses = new ActorBonuses();
        if (form.TryGetProperty("bonuses", out var given))
            foreach (var part in given.EnumerateObject())
                foreach (var bonus in part.Value.EnumerateObject())
                    bonuses = bonuses.With(bonus.Name, bonus.Value.GetDouble());
        return new ActorSheet
        {
            Race = Text(form, "race"), Level = form.GetProperty("level").GetInt32(), Attributes = AttributeSet.From(key => attributes.GetProperty(key).GetInt32()), Bonuses = bonuses,
            Purse = form.TryGetProperty("purse", out var purse) ? new() { Silver = (int)Number(purse, "silver"), Gold = (int)Number(purse, "gold"), Platinum = (int)Number(purse, "platinum") } : new(),
            FreePoints = NumberOfClasses(form),
            // The pack in the old order, which is the loot's: what is carried, then what is worn as the scene lists it.
            Gear = new ActorGear
            {
                Equipment = equipment,
                Items = [.. form.TryGetProperty("items", out var carried) ? carried.EnumerateArray().Select(item => item.GetString()!) : [],
                    .. worn.ValueKind == JsonValueKind.Object ? worn.EnumerateObject().Select(slot => slot.Value.GetString()).OfType<string>().Where(item => item.Length > 0).Distinct() : []],
            },
        };
    }

    static FighterTraits Traits(JsonElement form) => new()
    {
        BaseArmor = form.TryGetProperty("baseArmor", out var armor) ? armor.GetDouble() : null,
        NaturalWeapon = Text(form, "naturalWeapon"),
        AttackElement = Text(form, "attackElement"),
        Resistances = form.TryGetProperty("resistances", out var own) ? own.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDouble()) : new Dictionary<string, double>(),
        MaxHpPercent = Number(form, "maxHpPercent"),
        MaxManaPercent = Number(form, "maxManaPercent"),
        TurnStartManaPercent = Number(form, "turnStartManaPercent"),
        Inert = Flag(form, "inert"),
        StaysTurns = form.TryGetProperty("state", out var state) && state.TryGetProperty("summonDurationTurns", out var stays) ? stays.GetInt32() : null,
        Boss = Flag(form, "unique"),
        CastsDespiteRace = state.ValueKind == JsonValueKind.Object && Flag(state, "unlivingCaster"),
        Bounty = new Bounty
        {
            ExperienceFactor = Number(form, "experienceRewardMultiplier", 1),
            SilverFactor = Number(form, "moneyRewardMultiplier", 1),
            Drops = [.. List(form, "drops").Select(drop => new Drop(Text(drop, "itemId")!, Number(drop, "chance"), (int)Number(drop, "minimum", 1), (int)Number(drop, "maximum", 1)))],
            Keeps = [.. List(form, "noDropItems").Select(item => item.GetString()!)],
            Ingredients = Ingredients.GetValueOrDefault(Text(form, "id") ?? "", []),
            SureIngredients = BossIngredients.GetValueOrDefault(Text(form, "id") ?? "", []),
        }.OfKind(Text(form, "race"), vampire: false, Flag(form, "unique"), Flag(form, "inert")),
    };

    static bool Flag(JsonElement form, string name) => form.TryGetProperty(name, out var flag) && flag.GetBoolean();

    static IEnumerable<JsonElement> List(JsonElement form, string name) => form.TryGetProperty(name, out var list) ? list.EnumerateArray() : [];

    // The scenes' three real enemies in alchemy-data.js, whose tables come with their files (GM9).
    static readonly Dictionary<string, IReadOnlyList<IngredientDrop>> Ingredients = new()
    {
        ["canopy-stalker-level-45"] = [new("ingredient-glowcap"), new("ingredient-jungle-orchid"), new("ingredient-old-growth-amber")],
        ["lightning-elemental-level-25"] = [new("ingredient-elemental-essence"), new("ingredient-stormcap"), new("ingredient-thunderglass")],
    };

    static readonly Dictionary<string, IReadOnlyList<string>> BossIngredients = new()
    {
        ["great-imp-jiruan-unique-level-18"] = ["ingredient-imp-horn", "ingredient-stormfeather"],
    };

    /// <summary>
    /// What the old game leaves a hero of HP and Mana after a battle: at most the sheet's own maxima. It cuts the hero at once and a
    /// companion as soon as the party's list is drawn (companions.js 249–252), a script these scenes run without.
    /// </summary>
    public static (double Hp, double Mana) After(Fighter fighter, double hp, double mana) => !fighter.IsHero ? (hp, mana)
        : (Math.Min(hp, ActorRules.MaxHp(fighter.Sheet, Rules.Sheets, ActorRules.CurrentAttributes(fighter.Sheet, Rules.Sheets))),
            Math.Min(mana, ActorRules.MaxMana(fighter.Sheet, Rules.Sheets, ActorRules.CurrentAttributes(fighter.Sheet, Rules.Sheets))));

    /// <summary>A lasting effect as the old battle holds it.</summary>
    public static TimedEffect Timed(JsonElement form)
    {
        var end = Number(form, "expiresTurn", double.PositiveInfinity);
        return new(Text(form, "key") ?? "", Text(form, "name") ?? "", Effect(form))
        {
            Ends = double.IsFinite(end) ? (int)end : null,
            Begins = (int)Number(form, "startsTurn"),
            By = Text(form, "ownerId") ?? Text(form, "healerId") ?? Text(form, "guardianId"),
            UntilTurnOf = Text(form, "smokeOwnerId"),
            Aftermath = form.TryGetProperty("aftermath", out var after) ? [.. after.EnumerateArray().Select(one => new Aftermath(Effect(one), (int)Number(one, "durationTurns")))] : [],
        };
    }

    /// <summary>What an effect of the old battle's does, as the port has it.</summary>
    public static BattleEffect Effect(JsonElement form)
    {
        var amount = Number(form, "amount");
        var target = Text(form, "target") ?? "";
        string[] List(string name) => form.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? [.. list.EnumerateArray().Select(one => one.GetString()!)] : [];
        BattleEffect Trap(TrapKind kind) => new BattleEffect.Trap(kind, amount, Number(form, "cap"), Number(form, "durationTurns"));
        return form.GetProperty("type").GetString() switch
        {
            "stat-percent" => new BattleEffect.AttributePercent(target, amount),
            "all-stats-percent" => new BattleEffect.AttributePercent(null, amount),
            "stat-permanent-percent" => new BattleEffect.PermanentAttributePercent(target, amount),
            "defense-percent" => new BattleEffect.DefensePercent(target, amount),
            "defense-permanent-percent" => new BattleEffect.PermanentDefensePercent(target, amount),
            "defense-flat" => new BattleEffect.DefenseFlat(target, amount),
            "weapon-hit-flat" => new BattleEffect.AccuracyFlat(amount),
            "turn-start-ap" => new BattleEffect.TurnActionPoints(amount),
            "stance" => new BattleEffect.Stanced(Enum.Parse<Stance>(Text(form, "name")!)),
            "stun" => new BattleEffect.Stun(),
            "control-immune" => new BattleEffect.Steadfast(),
            "debuff-immune" => new BattleEffect.DebuffImmune(),
            "turn-start-restore-percent" => new BattleEffect.Regeneration(Number(form, "hp"), Number(form, "mana")),
            "turn-start-max-hp-loss-percent" => new BattleEffect.Burn(amount, null),
            "outgoing-attack-damage-percent" => List("attackKinds").Length > 0 ? new BattleEffect.WeaponDamagePercent(amount) : new BattleEffect.DamagePercent(amount),
            // For so many spells or hits, as a spell's guard has them (GM7 step A11).
            "incoming-spell-damage-percent" or "incoming-weapon-damage-percent" when form.TryGetProperty("remainingHits", out var few) && few.ValueKind == JsonValueKind.Number =>
                new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = amount, AttackKinds = Text(form, "type") == "incoming-spell-damage-percent" ? ["spell"] : ["melee", "ranged"], Hits = few.GetInt32() }, few.GetInt32()),
            "incoming-weapon-damage-percent" => new BattleEffect.WeaponPowerTakenPercent(amount),
            "weapon-hit-percent" => new BattleEffect.AccuracyPercent(amount),
            "crit-chance-percent" => new BattleEffect.CritChancePoints(amount),
            "crit-damage-percent" => new BattleEffect.CritDamagePercent(amount),
            "armor-pierce-percent" => new BattleEffect.ArmorPiercePercent(amount),
            "rise-again-percent" => new BattleEffect.RiseAgain(amount),
            "class-poison" => new BattleEffect.Poison(amount, Number(form, "percentMaxHp"), form.TryGetProperty("itemPoison", out var thrown) && thrown.GetBoolean(), Number(form, "healingPenalty")),
            "delayed-hp-loss-percent" => new BattleEffect.DelayedLoss(amount),
            "undying" => new BattleEffect.Undying(Number(form, "healPercent")),
            "potion-barrier" => new BattleEffect.TimedBarrier(amount),
            "element-resistance-percent" => new BattleEffect.ResistancePercent(List("elements"), amount),
            "elite-damage-percent" => new BattleEffect.EliteDamagePercent(amount),
            "healing-received-percent" => new BattleEffect.HealingPercent(amount),
            "incoming-spell-damage-percent" => new BattleEffect.SpellDamageTakenPercent(amount, Text(form, "element")),
            "incoming-race-damage-percent" => new BattleEffect.RaceDamageTakenPercent(List("raceIds"), amount),
            "incoming-spell-miss-chance" => new BattleEffect.SpellsMissPercent(amount),
            "spell-power-percent" => new BattleEffect.SpellPowerPercent(amount, Text(form, "element") ?? List("elements").SingleOrDefault()) { ExcludeElement = List("excludedElements").SingleOrDefault() },
            "spell-cost-percent" => new BattleEffect.SpellCostPercent(amount, Text(form, "element")) { ExcludeElement = List("excludedElements").SingleOrDefault() },
            // (A penalty takes its share of the power by itself there: the same, where nothing else changes that spell.)
            "next-spell-penalty" => new BattleEffect.NextSpell(new() { To = SpellPart.Self, PowerPercent = -amount }, 0),
            "hunter-mark" => new BattleEffect.Mark(Number(form, "damagePercent"), Number(form, "hitPercent"), false, 0, Text(form, "skillKey")),
            "tactical-mark" => new BattleEffect.Mark(Number(form, "damagePercent"), 0, true, Number(form, "turnAdvance"), null),
            "duel-lock" => new BattleEffect.Duel(Text(form, "partnerId")!),
            "guardian-ward" => new BattleEffect.Guarded(),
            "incoming-damage-percent" or "incoming-attack-damage-percent" => new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = amount, AttackKinds = List("attackKinds") },
                form.TryGetProperty("remainingHits", out var hits) ? hits.GetInt32() : null),
            "melee-retaliation" => new BattleEffect.Trigger(new() { To = SpellPart.Self, At = SpellPart.Trigger.Struck, AttackKinds = ["melee"], Turns = 1, Then = [new SpellPart.Damage { To = SpellPart.Other, Percent = 100 }] },
                new(Text(form, "element") ?? "basic", amount, 0, 0)),
            "incoming-weapon-hit-always" => new BattleEffect.Held(new IncomingWeaponHitAlways()),
            "incoming-ranged-hit-percent" => new BattleEffect.Held(new IncomingWeaponHitPercent { Amount = amount, WeaponType = "ranged" }),
            "flee-disabled" => new BattleEffect.Held(new FleeDisabled()),
            "taunt-chance" => new BattleEffect.Held(new TauntChance { Amount = amount }),
            "target-priority-flat" => new BattleEffect.Held(new TargetPriorityFlat { Amount = amount }),
            "trap-spring" => Trap(TrapKind.Spring),
            "trap-spell-rune" => Trap(TrapKind.SpellRune),
            "trap-sentry" => Trap(TrapKind.Sentry),
            "trap-tripwire" => Trap(TrapKind.Tripwire),
            "trap-smoke" => Trap(TrapKind.Smoke),
            "trap-frost-glyph" => Trap(TrapKind.FrostGlyph),
            "trap-weighted-net" => new BattleEffect.Trap(TrapKind.WeightedNet),
            "trap-gravity-well" => Trap(TrapKind.GravityWell),
            var type => throw new InvalidOperationException($"a scene's effect the port's tests don't know: {type}"),
        };
    }
}
