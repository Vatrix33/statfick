using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;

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

    static double Number(JsonElement parent, string name, double fallback = 0) =>
        parent.TryGetProperty(name, out var value) ? OldGameReference.Number(value) : fallback;

    static string? Text(JsonElement parent, string name) => parent.TryGetProperty(name, out var value) ? value.GetString() : null;

    /// <summary>The battle a scene starts, every draw the middle: the hero <c>player</c>, companions <c>ally-1</c> …, enemies <c>enemy-1</c> ….</summary>
    public static Battle Battle(JsonElement scene) => Start(scene, () => 0.5).Battle;

    /// <summary>The same, with the draws its rules take and what happened as it began.</summary>
    public static (Battle Battle, IReadOnlyList<BattleEvent> Began) Start(JsonElement scene, Func<double>? random = null)
    {
        var party = scene.GetProperty("party").EnumerateArray().Select((f, i) => Fighter(f, i == 0 ? "player" : $"ally-{i}", BattleSide.Party, i == 0 ? "You" : $"Ally {i}"));
        var enemies = scene.GetProperty("enemies").EnumerateArray().Select((f, i) => Fighter(f, $"enemy-{i + 1}", BattleSide.Enemies, $"Enemy {i + 1}"));
        var fighters = party.Concat(enemies).ToList();
        var battle = new Battle(Rules, fighters.Select(f => f.Fighter), random);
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

    static (Fighter Fighter, JsonElement Form) Fighter(JsonElement form, string id, BattleSide side, string name)
    {
        var sheet = Sheet(form);
        if (side == BattleSide.Party)
        {
            // Full as the scene's hero and companions are: outside a battle, before the maxima are fixed.
            sheet = sheet with { Hp = int.MaxValue, Mana = int.MaxValue };
            sheet = ActorRules.Settle(sheet, Rules.Sheets);
        }
        return (new(id, Text(form, "name") ?? name, side, sheet) { Traits = Traits(form) }, form);
    }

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
        var carried = form.TryGetProperty("items", out var items) ? items.EnumerateArray().Select(item => item.GetString()!) : [];
        return new ActorSheet
        {
            Race = Text(form, "race"), Level = form.GetProperty("level").GetInt32(), Attributes = AttributeSet.From(key => attributes.GetProperty(key).GetInt32()), Bonuses = bonuses,
            Gear = new ActorGear { Equipment = equipment, Items = [.. carried, .. EquipmentSlots.All.Select(slot => equipment[slot]).OfType<string>().Distinct()] },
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
        Inert = form.TryGetProperty("inert", out var inert) && inert.GetBoolean(),
        Boss = form.TryGetProperty("unique", out var unique) && unique.GetBoolean(),
        StaysTurns = form.TryGetProperty("state", out var state) && state.TryGetProperty("summonDurationTurns", out var stays) ? stays.GetInt32() : null,
    };

    /// <summary>A lasting effect as the old battle holds it.</summary>
    static TimedEffect Timed(JsonElement form)
    {
        var end = Number(form, "expiresTurn", double.PositiveInfinity);
        return new(Text(form, "key") ?? "", Text(form, "name") ?? "", Effect(form))
        {
            Ends = double.IsFinite(end) ? (int)end : null,
            Begins = (int)Number(form, "startsTurn"),
            By = Text(form, "ownerId") ?? Text(form, "healerId"),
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
            "incoming-weapon-damage-percent" => new BattleEffect.WeaponPowerTakenPercent(amount),
            "weapon-hit-percent" => new BattleEffect.AccuracyPercent(amount),
            "crit-chance-percent" => new BattleEffect.CritChancePoints(amount),
            "crit-damage-percent" => new BattleEffect.CritDamagePercent(amount),
            "armor-pierce-percent" => new BattleEffect.ArmorPiercePercent(amount),
            "rise-again-percent" => new BattleEffect.RiseAgain(amount),
            "class-poison" => new BattleEffect.Poison(amount, Number(form, "percentMaxHp"), form.TryGetProperty("itemPoison", out var thrown) && thrown.GetBoolean()),
            "delayed-hp-loss-percent" => new BattleEffect.DelayedLoss(amount),
            "undying" => new BattleEffect.Undying(Number(form, "healPercent")),
            "potion-barrier" => new BattleEffect.TimedBarrier(amount),
            "element-resistance-percent" => new BattleEffect.ResistancePercent(List("elements"), amount),
            "elite-damage-percent" => new BattleEffect.EliteDamagePercent(amount),
            "healing-received-percent" => new BattleEffect.HealingPercent(amount),
            "incoming-spell-damage-percent" => new BattleEffect.SpellDamageTakenPercent(amount),
            "incoming-spell-miss-chance" => new BattleEffect.SpellsMissPercent(amount),
            "spell-power-percent" => new BattleEffect.SpellPowerPercent(amount),
            "spell-cost-percent" => new BattleEffect.SpellCostPercent(amount),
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
