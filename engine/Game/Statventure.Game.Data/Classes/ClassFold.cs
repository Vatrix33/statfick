using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Classes;

/// <summary>What a class's effects are counted by besides themselves.</summary>
/// <param name="Levels">The classes and their levels.</param>
/// <param name="Enemies">The enemies that stand, 0 outside a battle.</param>
/// <param name="Silver">The money held, in a battle; outside one it counts for nothing (none).</param>
public readonly record struct FoldFacts(IReadOnlyDictionary<string, int> Levels, int Enemies = 0, double? Silver = null);

/// <summary>
/// What the effects of somebody's classes add up to on the sheet (GM5 step A8; the old <c>addClassEffect</c>, app.js 685–935), as
/// <see cref="RaceTotals"/> does for the race and <see cref="ArtifactFold"/> for the artifacts. The battle asks it with what holds at the
/// moment (<see cref="Battles.Battle.ContextOf"/>), GM8's sheet with what holds outside one. The kinds it doesn't know are
/// the battle's own to read.
/// </summary>
public static class ClassFold
{
    /// <summary>The totals of the effects, each already known to hold.</summary>
    public static ClassSheetTotals Of(IEnumerable<Effect> effects, FoldFacts facts)
    {
        var totals = ClassSheetTotals.None;
        var gear = new List<Effect>();
        ClassSheetTotals All(double percent) => totals with { StatPermanentPercent = AttributeValues.Of(key => totals.StatPermanentPercent[key] + percent) };
        ClassSheetTotals One(string target, double percent) =>
            AttributeValues.Has(target) ? totals with { StatPermanentPercent = totals.StatPermanentPercent.With(target, totals.StatPermanentPercent[target] + percent) } : totals;
        foreach (var effect in effects)
            switch (effect)
            {
                case StatPermanentPercent e:
                    totals = One(e.Target, e.Amount);
                    break;
                case AllStatsPermanentPercent e:
                    totals = All(e.Amount);
                    break;
                case AllStatsPermanentPercentPerClassLevel e:
                    totals = All(e.Amount * facts.Levels.Values.Count(level => level >= Math.Max(1, e.MinimumLevel)));
                    break;
                case StatPermanentPercentPerEnemy e:
                    totals = One(e.Target, e.Amount * facts.Enemies);
                    break;
                case CombatAllStatsPercentPerGold e when facts.Silver is { } silver:
                    totals = All(Math.Min(Math.Max(0, e.Maximum), Math.Floor(silver / ShopRules.SilverPerGold / Math.Max(1, e.GoldPerStep)) * e.Amount));
                    break;
                case DefensePermanentPercent e when DefenseValues.Has(e.Target):
                    totals = totals with { DefensePermanentPercent = totals.DefensePermanentPercent.With(e.Target, totals.DefensePermanentPercent[e.Target] + e.Amount) };
                    break;
                case ArmorFlat e:
                    totals = totals with { DefenseFlat = totals.DefenseFlat.With(DefenseKeys.Armor, totals.DefenseFlat.Armor + e.Amount) };
                    break;
                case EvasionFlat e:
                    totals = totals with { DefenseFlat = totals.DefenseFlat.With(DefenseKeys.Evasion, totals.DefenseFlat.Evasion + e.Amount) };
                    break;
                case DefenseCap e when DefenseValues.Has(e.Target):
                    totals = totals with { DefenseCap = totals.DefenseCap.With(e.Target, Math.Min(totals.DefenseCap[e.Target], Math.Max(0, e.Amount))) };
                    break;
                case MaxHpPercent e:
                    totals = totals with { MaxHpPercent = totals.MaxHpPercent + e.Amount };
                    break;
                case MaxManaPercent e:
                    totals = totals with { MaxManaPercent = totals.MaxManaPercent + e.Amount };
                    break;
                case TrapLimitFlat e:
                    totals = totals with { TrapLimitFlat = totals.TrapLimitFlat + e.Amount };
                    break;
                case ArtifactStatPowerPercent e:
                    totals = totals with { ArtifactStatPowerPercent = totals.ArtifactStatPowerPercent + e.Amount };
                    break;
                case HeavyArmorEvasionPenaltyReduction e:
                    totals = totals with { HeavyArmorEvasionPenaltyReduction = totals.HeavyArmorEvasionPenaltyReduction + e.Amount };
                    break;
                // Fewer enemies, more Accuracy: with their number known it is a percentage like the others.
                case WeaponHitPercentPerEnemy e:
                    gear.Add(new WeaponHitPercent { Amount = Math.Max(e.Minimum, e.Amount - Math.Max(0, e.ReductionPerEnemy) * facts.Enemies), WeaponType = e.WeaponType });
                    break;
                case EquipmentArmorPercent or WeaponPowerFlat or WeaponPowerPercent or WeaponPowerMultiplier or WeaponScaling or WeaponHitFlat or WeaponHitPercent
                    or WeaponHitAlways or WeaponCritFlat or WeaponCritAlways or WeaponCritDisabled:
                    gear.Add(effect);
                    break;
            }
        return gear.Count > 0 ? totals with { GearEffects = gear } : totals;
    }

    /// <summary><paramref name="context"/> with somebody's classes in it: their totals, and what they make of the worn artifacts.</summary>
    public static SheetContext Into(SheetContext context, Func<ActorSheet, ClassSheetTotals> classes) => context with
    {
        Classes = classes,
        Artifacts = sheet => ArtifactFold.Strengthened(context.Artifacts(sheet), classes(sheet).ArtifactStatPowerPercent),
    };

    /// <summary>What the classes add to a weapon's power before the percentages (none: bare hands), by the attributes' part a scaling gives.</summary>
    internal static double PowerFlat(ClassSheetTotals totals, GameItem? weapon, Func<string, double> attribute) => For(totals, weapon).Sum(effect => effect switch
    {
        WeaponPowerFlat e => e.Amount,
        WeaponScaling e when AttributeValues.Has(e.Stat) => e.Amount * attribute(e.Stat),
        _ => 0,
    });

    /// <summary>The percentages the classes add to a weapon's power.</summary>
    internal static double PowerPercent(ClassSheetTotals totals, GameItem? weapon) => totals.GearEffects.OfType<WeaponPowerPercent>().Where(e => WeaponFit.Fits(e.WeaponType, weapon)).Sum(e => e.Amount);

    /// <summary>The factors the classes multiply a weapon's power by.</summary>
    internal static double PowerFactor(ClassSheetTotals totals) => totals.GearEffects.OfType<WeaponPowerMultiplier>().Aggregate(1.0, (product, e) => product * Math.Max(0, e.Amount));

    /// <summary>What the classes add to a weapon's Accuracy, before the percentages and as one.</summary>
    internal static (double Flat, double Percent) Accuracy(ClassSheetTotals totals, GameItem? weapon)
    {
        var fitting = For(totals, weapon).ToList();
        return (fitting.OfType<WeaponHitFlat>().Sum(e => e.Amount), fitting.OfType<WeaponHitPercent>().Sum(e => e.Amount));
    }

    /// <summary>What the classes add to a weapon's Crit Rating.</summary>
    internal static double CritRating(ClassSheetTotals totals, GameItem? weapon) => totals.GearEffects.OfType<WeaponCritFlat>().Where(e => WeaponFit.Fits(e.WeaponType, weapon)).Sum(e => e.Amount);

    /// <summary>Whether a weapon never misses in such hands.</summary>
    internal static bool AlwaysHits(ClassSheetTotals totals, GameItem? weapon) => totals.GearEffects.OfType<WeaponHitAlways>().Any(e => WeaponFit.Fits(e.WeaponType, weapon));

    /// <summary>Whether no hit is critical, which goes before <see cref="AlwaysCritical"/>.</summary>
    internal static bool NeverCritical(ClassSheetTotals totals) => totals.GearEffects.Any(e => e is WeaponCritDisabled);

    /// <summary>Whether every hit with a weapon is critical.</summary>
    internal static bool AlwaysCritical(ClassSheetTotals totals, GameItem? weapon) =>
        !NeverCritical(totals) && totals.GearEffects.OfType<WeaponCritAlways>().Any(e => WeaponFit.Fits(e.WeaponType, weapon));

    /// <summary>The percentage the classes add to the Armor of a worn piece.</summary>
    internal static double ArmorPercent(ClassSheetTotals totals, GameItem piece) =>
        totals.GearEffects.OfType<EquipmentArmorPercent>().Where(e => e.ArmorType is "" or "all" || JsValues.ToLowerCase(e.ArmorType) == piece.Type).Sum(e => e.Amount);

    // The flat amounts, the scalings and the Accuracy for a weapon. Bare hands have only those that name them, as in the old game:
    // a bonus for every weapon is one for what is held. (Power percentages and Crit Rating count for them as well.)
    static IEnumerable<Effect> For(ClassSheetTotals totals, GameItem? weapon) => totals.GearEffects.Where(effect =>
    {
        var type = effect switch
        {
            WeaponPowerFlat e => e.WeaponType,
            WeaponScaling e => e.WeaponType,
            WeaponHitFlat e => e.WeaponType,
            WeaponHitPercent e => e.WeaponType,
            _ => null,
        };
        return type is not null && (weapon is null ? type == WeaponFit.Unarmed : WeaponFit.Fits(type, weapon));
    });
}
