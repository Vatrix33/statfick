using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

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

    /// <summary>The battle a scene starts: the hero <c>player</c>, companions <c>ally-1</c> …, enemies <c>enemy-1</c> ….</summary>
    public static Battle Battle(JsonElement scene)
    {
        var party = scene.GetProperty("party").EnumerateArray().Select((f, i) => Fighter(f, i == 0 ? "player" : $"ally-{i}", BattleSide.Party));
        var enemies = scene.GetProperty("enemies").EnumerateArray().Select((f, i) => Fighter(f, $"enemy-{i + 1}", BattleSide.Enemies));
        var fighters = party.Concat(enemies).ToList();
        // The old scenes put the timed effects on once the battle stands, so the maxima don't know them.
        var battle = new Battle(Rules, fighters.Select(f => f.Fighter));
        foreach (var fighter in battle.Fighters)
            StartArtifacts(battle, fighter);
        foreach (var (fighter, form) in fighters)
            Affect(fighter, form);
        return battle;
    }

    // What two artifacts do for their wearer's side as a battle starts (combat.js 669–678): the Rallying Banner Pin's
    // attributes, the Banner of Kings' Armor. The rules' own start is step A3's, which takes this over.
    static void StartArtifacts(Battle battle, Fighter wearer)
    {
        foreach (var effect in Rules.Items.WornArtifacts(wearer.Sheet).SelectMany(item => item.Effects))
            foreach (var ally in battle.Fighters.Where(other => other.Side == wearer.Side))
                ally.Timed = effect switch
                {
                    BattleStartPartyStatsPercent rally => AllStats(ally.Timed, rally.Amount),
                    PartyDamageArmorPercent banner => ally.Timed with { DefensePercent = ally.Timed.DefensePercent.With(DefenseKeys.Armor, ally.Timed.DefensePercent.Armor + (banner.Armor ?? 0)) },
                    _ => ally.Timed,
                };
    }

    static TimedTotals AllStats(TimedTotals timed, double amount) => timed with
    {
        StatPercent = AttributeKeys.All.Aggregate(timed.StatPercent, (sum, key) => sum.With(key, sum[key] + amount)),
        SpeedPercentRaised = timed.SpeedPercentRaised + Math.Max(0, amount),
    };

    static (Fighter Fighter, JsonElement Form) Fighter(JsonElement form, string id, BattleSide side)
    {
        var sheet = Sheet(form);
        if (side == BattleSide.Party)
        {
            // Full as the scene's hero and companions are: outside a battle, before the maxima are fixed.
            sheet = sheet with { Hp = int.MaxValue, Mana = int.MaxValue };
            sheet = ActorRules.Settle(sheet, Rules.Sheets);
        }
        return (new(id, Text(form, "name") ?? id, side, sheet) { Traits = Traits(form) }, form);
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
        return new ActorSheet
        {
            Race = Text(form, "race"), Level = form.GetProperty("level").GetInt32(), Attributes = AttributeSet.From(key => attributes.GetProperty(key).GetInt32()), Bonuses = bonuses,
            Gear = new ActorGear { Equipment = equipment, Items = [.. EquipmentSlots.All.Select(slot => equipment[slot]).OfType<string>().Distinct()] },
        };
    }

    static FighterTraits Traits(JsonElement form) => new()
    {
        BaseArmor = form.TryGetProperty("baseArmor", out var armor) ? armor.GetDouble() : null,
        NaturalWeapon = Text(form, "naturalWeapon"),
        Resistances = form.TryGetProperty("resistances", out var own) ? own.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDouble()) : new Dictionary<string, double>(),
        MaxHpPercent = Number(form, "maxHpPercent"),
        MaxManaPercent = Number(form, "maxManaPercent"),
    };

    /// <summary>The timed effects a scene puts on a fighter, summed as the old rules sum them, and its stance.</summary>
    static void Affect(Fighter fighter, JsonElement form)
    {
        if (!form.TryGetProperty("effects", out var effects))
            return;
        foreach (var effect in effects.EnumerateArray())
        {
            var timed = fighter.Timed;
            var amount = Number(effect, "amount");
            var target = Text(effect, "target") ?? "";
            switch (effect.GetProperty("type").GetString())
            {
                case "stat-percent":
                    fighter.Timed = timed with
                    {
                        StatPercent = timed.StatPercent.With(target, timed.StatPercent[target] + amount),
                        SpeedPercentRaised = timed.SpeedPercentRaised + (target == AttributeKeys.Speed ? Math.Max(0, amount) : 0),
                    };
                    break;
                case "all-stats-percent":
                    fighter.Timed = AllStats(timed, amount);
                    break;
                case "stat-permanent-percent":
                    fighter.Timed = timed with { StatPermanentPercent = timed.StatPermanentPercent.With(target, timed.StatPermanentPercent[target] + amount) };
                    break;
                case "defense-percent":
                    fighter.Timed = timed with { DefensePercent = timed.DefensePercent.With(target, timed.DefensePercent[target] + amount) };
                    break;
                case "defense-flat":
                    fighter.Timed = timed with { DefenseFlat = timed.DefenseFlat.With(target, timed.DefenseFlat[target] + amount) };
                    break;
                case "defense-permanent-percent":
                    fighter.Timed = timed with { DefensePermanentPercent = timed.DefensePermanentPercent.With(target, timed.DefensePermanentPercent[target] + amount) };
                    break;
                case "weapon-hit-flat":
                    fighter.Timed = timed with { Accuracy = timed.Accuracy + amount };
                    break;
                case "turn-start-ap":
                    fighter.Timed = timed with { ActionPoints = timed.ActionPoints + amount };
                    break;
                case "stance":
                    // The first one counts, as the old game finds it.
                    if (fighter.Stance == Stance.None)
                        fighter.Stance = Enum.Parse<Stance>(Text(effect, "name")!);
                    break;
                case var type:
                    throw new InvalidOperationException($"a scene's effect the port's tests don't know: {type}");
            }
        }
    }
}
