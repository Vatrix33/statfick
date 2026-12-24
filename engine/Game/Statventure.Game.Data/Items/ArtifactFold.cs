using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Items;

/// <summary>
/// The worn artifacts' fold (GM3 step 8; the old <c>calculateArtifactEffectsUncached</c>, <c>artifactWeaponModifier</c> and
/// <c>artifactSpellModifier</c>, old-game/scripts/app.js 498–560): each artifact worn in order, each of its effects in order,
/// its amount read as <c>toNumber(amount, 0)</c>, into <see cref="ArtifactSheetTotals"/>. The weapon effects that name a
/// weapon type are kept aside for the weapon of that type, the spell effects that name an element or a highest tier for the
/// spells they fit; Treasure Seeker's Luck counts whole Platinums of the money held; a Relic Warden of class level 4 or more
/// has the attributes' three totals × 1.1. The worn artifacts are the loaded ones (<see cref="ArtifactLoading.Load"/>, a
/// masterwork artifact at its level); which are worn, the purse's worth (<c>ShopRules.walletValue</c>, step 12's) and the
/// class level are the caller's (step 12 wires <c>SheetContext.Artifacts</c> to the gear).
/// </summary>
public static class ArtifactFold
{
    /// <summary>Silver to a Platinum (<c>ShopRules.SILVER_PER_PLATINUM</c>, shop-engine.js 4).</summary>
    public const double SilverPerPlatinum = 10000;

    /// <summary>The weapon effects a weapon type sets apart (app.js 512).</summary>
    static readonly HashSet<Type> WeaponKinds = [typeof(WeaponPowerFlat), typeof(WeaponPowerPercent), typeof(WeaponHitFlat), typeof(WeaponHitPercent), typeof(WeaponCritFlat)];

    /// <summary>
    /// The totals of the artifacts <paramref name="worn"/> (in the old order: the first slot's, then the second's), with the
    /// money held worth <paramref name="walletSilver"/> silver and the Relic Warden's class level <paramref name="relicWardenLevel"/>.
    /// </summary>
    public static ArtifactSheetTotals Of(IEnumerable<ItemArtifact> worn, double walletSilver = 0, double relicWardenLevel = 0)
    {
        var statFlat = AttributeValues.Zero;
        var statPercent = AttributeValues.Zero;
        var statPermanentPercent = AttributeValues.Zero;
        double maxHpFlat = 0, maxHpPercent = 0, maxManaFlat = 0, maxManaPercent = 0;
        double weaponPowerFlat = 0, weaponPowerPercent = 0, weaponCritFlat = 0, weaponHitFlat = 0, weaponHitPercent = 0;
        double armorFlat = 0, armorPercent = 0, evasionFlat = 0, evasionPercent = 0;
        double spellCostFlat = 0, spellCostPercent = 0, spellPowerFlat = 0, spellPowerPercent = 0, trapLimitFlat = 0;
        var weaponModifiers = new List<Effect>();
        var spellModifiers = new List<Effect>();
        foreach (var artifact in worn)
        {
            foreach (var effect in artifact.Effects)
            {
                var amount = JsValues.ToNumber(ItemChecks.Number(effect, "amount") ?? double.NaN);
                switch (effect)
                {
                    case StatFlat e when AttributeValues.Has(e.Target):
                        statFlat = statFlat.With(e.Target, statFlat[e.Target] + amount);
                        break;
                    case StatPercent e when AttributeValues.Has(e.Target):
                        statPercent = statPercent.With(e.Target, statPercent[e.Target] + amount);
                        break;
                    case StatPermanentPercent e when AttributeValues.Has(e.Target):
                        statPermanentPercent = statPermanentPercent.With(e.Target, statPermanentPercent[e.Target] + amount);
                        break;
                    case LuckPerPlatinum:
                        statFlat = statFlat with { Luck = statFlat.Luck + Math.Floor(walletSilver / SilverPerPlatinum * amount) };
                        break;
                    case MaxHpFlat:
                        maxHpFlat += amount;
                        break;
                    case MaxHpPercent:
                        maxHpPercent += amount;
                        break;
                    case MaxManaFlat:
                        maxManaFlat += amount;
                        break;
                    case MaxManaPercent:
                        maxManaPercent += amount;
                        break;
                }
                if (WeaponKinds.Contains(effect.GetType()) && WeaponType(effect).Length > 0)
                    weaponModifiers.Add(effect);
                else
                {
                    switch (effect)
                    {
                        case WeaponPowerFlat:
                            weaponPowerFlat += amount;
                            break;
                        case WeaponPowerPercent:
                            weaponPowerPercent += amount;
                            break;
                        case WeaponHitFlat:
                            weaponHitFlat += amount;
                            break;
                        case WeaponHitPercent:
                            weaponHitPercent += amount;
                            break;
                        case WeaponCritFlat:
                            weaponCritFlat += amount;
                            break;
                    }
                }
                switch (effect)
                {
                    case ArmorFlat:
                        armorFlat += amount;
                        break;
                    case ArmorPercent:
                        armorPercent += amount;
                        break;
                    case EvasionFlat:
                        evasionFlat += amount;
                        break;
                    case EvasionPercent:
                        evasionPercent += amount;
                        break;
                }
                if (ItemChecks.SpellKinds.Contains(effect.GetType()) && (Element(effect).Length > 0 || MaxTier(effect) is not null))
                    spellModifiers.Add(effect);
                else
                {
                    switch (effect)
                    {
                        case SpellCostFlat:
                            spellCostFlat += amount;
                            break;
                        case SpellCostPercent:
                            spellCostPercent += amount;
                            break;
                        case SpellPowerFlat:
                            spellPowerFlat += amount;
                            break;
                        case SpellPowerPercent:
                            spellPowerPercent += amount;
                            break;
                    }
                }
                if (effect is TrapLimitFlat)
                    trapLimitFlat += amount;
            }
        }
        var totals = new ArtifactSheetTotals
        {
            StatFlat = statFlat, StatPercent = statPercent, StatPermanentPercent = statPermanentPercent,
            MaxHpFlat = maxHpFlat, MaxHpPercent = maxHpPercent, MaxManaFlat = maxManaFlat, MaxManaPercent = maxManaPercent,
            WeaponPowerFlat = weaponPowerFlat, WeaponPowerPercent = weaponPowerPercent, WeaponCritFlat = weaponCritFlat, WeaponModifiers = weaponModifiers,
            ArmorFlat = armorFlat, ArmorPercent = armorPercent, EvasionFlat = evasionFlat, EvasionPercent = evasionPercent,
            WeaponHitFlat = weaponHitFlat, WeaponHitPercent = weaponHitPercent,
            SpellCostFlat = spellCostFlat, SpellCostPercent = spellCostPercent, SpellPowerFlat = spellPowerFlat, SpellPowerPercent = spellPowerPercent,
            SpellModifiers = spellModifiers, TrapLimitFlat = trapLimitFlat,
        };
        return JsValues.ToInteger(relicWardenLevel) >= 4 ? Strengthened(totals, 10) : totals;
    }

    /// <summary>The totals with what the artifacts add to the attributes raised by a percentage (a class's <c>artifact-stat-power-percent</c>, GM5 step A8; the Relic Warden's 10).</summary>
    public static ArtifactSheetTotals Strengthened(ArtifactSheetTotals totals, double percent)
    {
        if (percent == 0)
            return totals;
        var factor = 1 + percent / 100;
        return totals with { StatFlat = Times(totals.StatFlat, factor), StatPercent = Times(totals.StatPercent, factor), StatPermanentPercent = Times(totals.StatPermanentPercent, factor) };
    }

    /// <summary>
    /// The old <c>artifactWeaponModifier(item, effects, kind)</c>: the amounts of the kept weapon effects of <paramref name="kind"/>
    /// whose weapon type is the weapon's (<paramref name="itemType"/> in small letters), or the same once both are read as the
    /// old <c>normalizeWeaponType</c> reads them (a wand or a staff counted as melee).
    /// </summary>
    public static double WeaponModifier(ArtifactSheetTotals totals, string itemType, Type kind) =>
        totals.WeaponModifiers.Aggregate(0.0, (total, effect) =>
        {
            var type = WeaponType(effect);
            var exact = JsValues.ToLowerCase(itemType) == type;
            var mechanical = NormalizeWeaponType(itemType) == NormalizeWeaponType(type);
            return effect.GetType() == kind && (exact || mechanical) ? total + JsValues.ToNumber(ItemChecks.Number(effect, "amount") ?? double.NaN) : total;
        });

    /// <summary>
    /// The old <c>artifactSpellModifier(effects, kind, spell)</c>: the amounts of the kept spell effects of <paramref name="kind"/>
    /// that name no element or the spell's (<paramref name="spellElement"/>), and no highest tier or one the spell's tier is at most.
    /// </summary>
    public static double SpellModifier(ArtifactSheetTotals totals, Type kind, string spellElement, double spellTier) =>
        totals.SpellModifiers.Aggregate(0.0, (total, effect) =>
        {
            var element = Element(effect);
            var elementMatches = element.Length == 0 || element == spellElement;
            var tierMatches = MaxTier(effect) is not { } maxTier || spellTier <= maxTier;
            return effect.GetType() == kind && elementMatches && tierMatches ? total + JsValues.ToNumber(ItemChecks.Number(effect, "amount") ?? double.NaN) : total;
        });

    /// <summary>The old <c>normalizeWeaponType</c> (app.js 662–665): trimmed, small letters, "meele", "magic-wand" and "spell-staff" as melee.</summary>
    public static string NormalizeWeaponType(string type)
    {
        var normalized = JsValues.ToLowerCase(JsValues.Trim(type));
        return normalized is "meele" or "magic-wand" or "spell-staff" ? "melee" : normalized;
    }

    static AttributeValues Times(AttributeValues values, double factor) =>
        new(values.Strength * factor, values.Vitality * factor, values.Mind * factor, values.Dexterity * factor,
            values.Intelligence * factor, values.Wisdom * factor, values.Speed * factor, values.Luck * factor);

    static string WeaponType(Effect effect) => effect switch
    {
        WeaponPowerFlat e => e.WeaponType,
        WeaponPowerPercent e => e.WeaponType,
        WeaponHitFlat e => e.WeaponType,
        WeaponHitPercent e => e.WeaponType,
        WeaponCritFlat e => e.WeaponType,
        _ => "",
    };

    static string Element(Effect effect) => ItemChecks.ElementOf(effect) ?? "";

    static double? MaxTier(Effect effect) => effect switch
    {
        SpellCostFlat e => e.MaxTier,
        SpellCostPercent e => e.MaxTier,
        SpellPowerFlat e => e.MaxTier,
        SpellPowerPercent e => e.MaxTier,
        _ => null,
    };
}
