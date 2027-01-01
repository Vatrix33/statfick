using System.Text.RegularExpressions;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// The items' checks the records share (GM3 step 8; G4: what the old loaders refused, in the editor's words): an artifact's
/// effects as <c>parseItemFile</c> took them (old-game/scripts/app.js 3468–3526), whole prices, shop offers. The values the
/// loader cleaned (a weapon type or an element in any case, with spaces; race ids slugified; the old "meele") pass as there,
/// and <see cref="ArtifactLoading"/> cleans them the same way.
/// </summary>
static class ItemChecks
{
    static readonly Regex Slug = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant);

    /// <summary>Whether <paramref name="value"/> is a whole number of at least <paramref name="min"/> (JavaScript's <c>Number.isInteger</c>).</summary>
    public static bool IsWholeAtLeast(double value, double min) => double.IsFinite(value) && value == Math.Floor(value) && value >= min;

    /// <summary>A name with text and a price of whole silver, 0 or more: what the old loader asked of a key item and a consumable (combat.js 6355, 6362).</summary>
    public static void NamedAndPriced(string name, double priceSilver, string kind, CheckContext check)
    {
        if (JsValues.Trim(name).Length == 0)
            check.Report(RecordPath.Root.Field("name"), $"the {kind} has no name");
        if (!IsWholeAtLeast(priceSilver, 0))
            check.Report(RecordPath.Root.Field("priceSilver"), $"the price is a whole number of silver, 0 or more, not {JsValues.ToJsString(priceSilver)}");
    }

    /// <summary>Whether <paramref name="id"/> is an id of small letters and digits in words joined by "-".</summary>
    public static bool IsSlug(string id) => Slug.IsMatch(id);

    /// <summary>The old <c>shopOffer needs a region, settlement, cost item and positive cost quantity</c> (app.js 3383–3387).</summary>
    public static void ShopOffer(ItemShopOffer offer, RecordPath at, CheckContext check)
    {
        foreach (var (id, field) in new[] { (offer.RegionId, "regionId"), (offer.SettlementId, "settlementId"), (offer.CostItemId, "costItemId") })
            if (!IsSlug(id))
                check.Report(at.Field(field), $"\"{id}\" isn't an id: small letters and digits in words joined by \"-\"");
        CostQuantity(offer.CostQuantity, at, check);
    }

    /// <summary>How many of its item an offer costs: an artifact's (app.js 3387), and a masterwork's (GM6-41), which the shops leave out otherwise.</summary>
    public static void CostQuantity(double quantity, RecordPath at, CheckContext check)
    {
        if (!IsWholeAtLeast(quantity, 1))
            check.Report(at.Field("costQuantity"), $"the cost is a whole number of the item, 1 or more, not {JsValues.ToJsString(quantity)}");
    }

    /// <summary>The kinds whose <c>target</c> is an attribute (app.js 3472).</summary>
    static readonly HashSet<Type> Targeted = [typeof(StatFlat), typeof(StatPercent), typeof(StatPermanentPercent)];

    /// <summary>The spell effects: an element and a highest tier are theirs (app.js 3482).</summary>
    public static readonly IReadOnlySet<Type> SpellKinds = new HashSet<Type> { typeof(SpellCostFlat), typeof(SpellCostPercent), typeof(SpellPowerFlat), typeof(SpellPowerPercent) };

    /// <summary>The weapon effects: a weapon type is theirs (app.js 3481).</summary>
    public static readonly IReadOnlySet<Type> WeaponKinds = new HashSet<Type> { typeof(WeaponPowerFlat), typeof(WeaponPowerPercent), typeof(WeaponHitFlat), typeof(WeaponHitPercent), typeof(WeaponCritFlat) };

    /// <summary>The kinds <c>ARTIFACT_EFFECT_FIELDS</c> gives an element (app.js 266–267).</summary>
    static readonly HashSet<Type> ElementKinds = [typeof(ElementResistancePercent), typeof(TurnStartStar)];

    /// <summary>
    /// <c>ARTIFACT_EFFECT_FIELDS</c>' percentages (above 0, at most 100), turns and counts (whole, 1 to 20), by kind and field
    /// (app.js 265–274, 3495–3506).
    /// </summary>
    static readonly Dictionary<Type, (string Field, string As)[]> Fields = new()
    {
        [typeof(DamagePercentVsLowHp)] = [("thresholdPercent", "percent")],
        [typeof(AllyLowHpBarrier)] = [("thresholdPercent", "percent")],
        [typeof(LowHpFury)] = [("thresholdPercent", "percent")],
        [typeof(BattleStartWeaponPowerPercent)] = [("durationTurns", "turns")],
        [typeof(BattleStartPartyStatsPercent)] = [("durationTurns", "turns")],
        [typeof(OnHitBurn)] = [("chance", "percent"), ("durationTurns", "turns")],
        [typeof(OnHitSlow)] = [("chance", "percent"), ("durationTurns", "turns")],
        [typeof(OnHitArmorShred)] = [("durationTurns", "turns"), ("maxStacks", "count")],
        [typeof(OnHitPoison)] = [("durationTurns", "turns")],
    };

    /// <summary>A number field of an effect by its JSON name: its value, null when not set, NaN when the subtype has no such field.</summary>
    public static double? Number(Effect effect, string field) =>
        RecordShape.Of(effect.GetType()).Field(field) is { } shape ? (double?)shape.Get(effect) : double.NaN;

    /// <summary>
    /// One effect of an artifact as the old loader took it (app.js 3468–3526): a kind it took, a finite amount, a stat
    /// effect's attribute, the low-HP kinds' and the guard's and the splash's numbers, a weapon type only of the five and only
    /// on weapon effects (the record has it there only), an element only on the spell effects and the two kinds that need one,
    /// each field of <c>ARTIFACT_EFFECT_FIELDS</c> within its rule, and a highest tier from 1 to 10; since GM7 step A7, which reads them, a
    /// percentage on spells' lowest tier and excluded element likewise (the old loader dropped both).
    /// </summary>
    public static void ArtifactEffect(Effect effect, RecordPath at, CheckContext check)
    {
        var type = effect.GetType();
        if (!ItemArtifact.EffectKinds.Contains(type))
        {
            check.Report(at, $"an artifact can't hold {effect.Type}: the artifacts' kinds are the {ItemArtifact.EffectKinds.Count} the old artifacts took");
            return;
        }
        var amount = Number(effect, "amount") ?? double.NaN;
        if (!double.IsFinite(amount))
            check.Report(at.Field("amount"), "the amount is a number");
        switch (effect)
        {
            case StatFlat or StatPercent or StatPermanentPercent when Targeted.Contains(type):
                var target = effect switch { StatFlat e => e.Target, StatPercent e => e.Target, StatPermanentPercent e => e.Target, _ => "" };
                if (!ItemNames.Attributes.Contains(target, StringComparer.Ordinal))
                    check.Report(at.Field("target"), $"\"{target}\" isn't an attribute: {string.Join(", ", ItemNames.Attributes)}");
                break;
            case LowHpTurnStartHealPercent e:
                if (!IsPercent(e.ThresholdPercent))
                    check.Report(at.Field("thresholdPercent"), "the HP share is above 0 and at most 100");
                if (!(e.Amount > 0))
                    check.Report(at.Field("amount"), "the healing is above 0");
                break;
            case LowHpSummon e:
                if (!IsPercent(e.ThresholdPercent))
                    check.Report(at.Field("thresholdPercent"), "the HP share is above 0 and at most 100");
                if (!IsWholeAtLeast(e.Amount, 1) || e.Amount > 5)
                    check.Report(at.Field("amount"), "1 to 5 are summoned");
                if (!IsSlug(e.EnemyId))
                    check.Report(at.Field("enemyId"), $"\"{e.EnemyId}\" isn't an enemy's id: small letters and digits in words joined by \"-\"");
                break;
            case MeleeHitGuardPerRarity e when !(e.Amount > 0 && e.Amount <= 100):
                check.Report(at.Field("amount"), "the guard is above 0 and at most 100 %");
                break;
            case RangedSplashPercent e when !(e.Amount >= 0 && e.Amount <= 100):
                check.Report(at.Field("amount"), "the splash is 0 to 100 %");
                break;
        }
        if (WeaponKinds.Contains(type) && WeaponTypeOf(effect) is { Length: > 0 } weaponType && ArtifactLoading.WeaponType(weaponType) is null)
            check.Report(at.Field("weaponType"), $"\"{weaponType}\" isn't a weapon type an artifact names: {string.Join(", ", ItemNames.WeaponTypes)}");
        if (ElementOf(effect) is { } element)
        {
            if (element.Length > 0 && !SpellKinds.Contains(type) && !ElementKinds.Contains(type))
                check.Report(at.Field("element"), "only a spell effect (and element-resistance-percent and turn-start-star) of an artifact has an element");
            else if (element.Length > 0 && ArtifactLoading.Element(element) is null)
                check.Report(at.Field("element"), $"\"{element}\" isn't a spell element: {string.Join(", ", ItemNames.SpellElements)}");
            else if (element.Length == 0 && ElementKinds.Contains(type))
                check.Report(at.Field("element"), $"{effect.Type} needs an element");
        }
        if (ExcludedElementOf(effect) is { Length: > 0 } excluded && ArtifactLoading.Element(excluded) is null)
            check.Report(at.Field("excludeElement"), $"\"{excluded}\" isn't a spell element: {string.Join(", ", ItemNames.SpellElements)}");
        if (effect is ElementResistancePercent { Elements.Count: > 0 })
            check.Report(at.Field("elements"), "an artifact's resistance is to one element, its element field; the list is a consumable's");
        if (effect is DamagePercentVsRace race && (race.RaceIds.Count == 0 || race.RaceIds.Any(id => JsValues.Trim(id).Length == 0)))
            check.Report(at.Field("raceIds"), "damage-percent-vs-race needs races, each an id");
        foreach (var (field, rule) in Fields.GetValueOrDefault(type) ?? [])
        {
            var value = Number(effect, field) ?? double.NaN;
            var valid = rule == "percent" ? IsPercent(value) : IsWholeAtLeast(value, 1) && value <= 20;
            if (!valid)
                check.Report(at.Field(field), rule == "percent" ? $"the {field} is above 0 and at most 100" : $"the {field} is a whole number from 1 to 20");
        }
        foreach (var field in new[] { "mana", "armor", "evasion", "strengthPercent" })
            if (RecordShape.Of(type).Field(field) is not null && Number(effect, field) is { } value && !double.IsFinite(value))
                check.Report(at.Field(field), $"the {field} is a number");
        if (SpellKinds.Contains(type) && MaxTierOf(effect) is { } tier && (!IsWholeAtLeast(tier, 1) || tier > 10))
            check.Report(at.Field("maxTier"), $"the highest tier is a whole number from 1 to 10, not {JsValues.ToJsString(tier)}");
        if (effect is SpellCostPercent { MinTier: { } lowest } && (!IsWholeAtLeast(lowest, 1) || lowest > 10))
            check.Report(at.Field("minTier"), $"the lowest tier is a whole number from 1 to 10, not {JsValues.ToJsString(lowest)}");
    }

    static bool IsPercent(double value) => double.IsFinite(value) && value > 0 && value <= 100;

    static string? WeaponTypeOf(Effect effect) => effect switch
    {
        WeaponPowerFlat e => e.WeaponType,
        WeaponPowerPercent e => e.WeaponType,
        WeaponHitFlat e => e.WeaponType,
        WeaponHitPercent e => e.WeaponType,
        WeaponCritFlat e => e.WeaponType,
        _ => null,
    };

    /// <summary>An effect's element when its record has one (empty: none).</summary>
    public static string? ElementOf(Effect effect) =>
        RecordShape.Of(effect.GetType()).Field("element") is { } field && field.Get(effect) is string element ? element : null;

    static string? ExcludedElementOf(Effect effect) => effect switch
    {
        SpellCostPercent e => e.ExcludeElement,
        SpellPowerPercent e => e.ExcludeElement,
        _ => null,
    };

    static double? MaxTierOf(Effect effect) => effect switch
    {
        SpellCostFlat e => e.MaxTier,
        SpellCostPercent e => e.MaxTier,
        SpellPowerFlat e => e.MaxTier,
        SpellPowerPercent e => e.MaxTier,
        _ => null,
    };
}
