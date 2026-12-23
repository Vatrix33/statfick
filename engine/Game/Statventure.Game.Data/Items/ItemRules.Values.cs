using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using static Statventure.Game.Data.Actors.JsNumbers;

namespace Statventure.Game.Data.Items;

/// <summary>A weapon's Crit Rating by its sources (the old <c>weaponCritRating</c>'s result).</summary>
public sealed record CritRating(double Base, double Luck, double Affinity, double Classes, double Artifacts, double Equipment)
{
    /// <summary>The sum, added in the old order.</summary>
    public double Total => Base + Luck + Affinity + Classes + Artifacts + Equipment;
}

// The values (app.js 479–483, 1192–1325, 3605–3705): an item's power, accuracy and crit with the wearer's sheet, the worn
// equipment's defence, caps, HP percentage and Speed lock, the worn artifacts' fold, and the sheet's two seams built from
// the gear. The classes' terms are ClassFold's (GM5 step A8), read from the sheet's class totals, the battle's GM5's (outside a
// battle the old Combat.armorForEquipment gives none).
public sealed partial class ItemRules
{
    /// <summary>
    /// <paramref name="context"/> reading the hero's gear (GM3 step 12): <see cref="SheetContext.Artifacts"/> the worn
    /// artifacts' fold (<see cref="ArtifactTotals"/>) and <see cref="SheetContext.Equipment"/> the worn weapons' and
    /// armour's part (<see cref="EquipmentTotals"/>).
    /// </summary>
    public SheetContext Context(SheetContext context) => context with { Artifacts = ArtifactTotals, Equipment = EquipmentTotals };

    /// <summary>The worn items of a slot (the old <c>getItem(equipment[slot])</c>), or none.</summary>
    public GameItem? Worn(ActorSheet sheet, EquipmentSlot slot) => Get(sheet.GearOrEmpty.Equipment[slot]);

    /// <summary>The old <c>equippedArtifactItems</c> (479–483): the artifact slots' items that are artifacts, the first slot's first.</summary>
    public IReadOnlyList<GameItem> WornArtifacts(ActorSheet sheet) =>
        [.. new[] { Worn(sheet, EquipmentSlot.Artifact1), Worn(sheet, EquipmentSlot.Artifact2) }.Where(item => item is { Category: "artifact", Artifact: not null })!];

    /// <summary>
    /// The old <c>calculateArtifactEffectsUncached</c> for the sheet (step 8's <see cref="ArtifactFold"/>): the worn artifacts,
    /// the purse's worth (<see cref="ShopRules.WalletValue(Purse)"/>, Treasure Seeker's Luck per Platinum). What a class makes of
    /// them is <see cref="ClassFold.Into"/>'s.
    /// </summary>
    public ArtifactSheetTotals ArtifactTotals(ActorSheet sheet) =>
        ArtifactFold.Of(WornArtifacts(sheet).Select(item => item.Artifact!), ShopRules.WalletValue(sheet.Purse));

    /// <summary>The old <c>equippedDefenseItems</c> (1232–1236): the armour slot's and the off hand's items that are armour.</summary>
    public IReadOnlyList<GameItem> WornDefenseItems(ActorSheet sheet) =>
        [.. new[] { Worn(sheet, EquipmentSlot.Armor), Worn(sheet, EquipmentSlot.OffHand) }.Where(item => item?.Category == "armor")!];

    /// <summary>
    /// What gear makes of every heal, in a battle and outside (the old <c>healingFactor</c>, combat.js 503–511; GM6-13): Doctor's
    /// Orders' healing received and given, of which only the larger counts when one heals <paramref name="oneself"/> (R25), then
    /// each artifact's by itself (A17, A21).
    /// </summary>
    /// <param name="healed">Who is healed; none: somebody whose gear doesn't count.</param>
    /// <param name="healer">Who heals; none: nobody, or somebody whose gear doesn't count.</param>
    /// <param name="oneself">Whether the two are one.</param>
    public double HealingFactor(ActorSheet? healed, ActorSheet? healer, bool oneself)
    {
        double Robe<T>(ActorSheet? wearer, Func<T, double> amount) =>
            wearer is null ? 1 : 1 + WornDefenseItems(wearer).SelectMany(item => item.Effects).OfType<T>().Sum(amount) / 100;
        double Artifacts<T>(ActorSheet? wearer, Func<T, double> amount) =>
            wearer is null ? 1 : WornArtifacts(wearer).SelectMany(item => item.Effects).OfType<T>().Aggregate(1.0, (product, effect) => product * (1 + amount(effect) / 100));
        static double Received(HealingReceivedPercent effect) => JsValues.ToNumber(effect.Amount);
        static double Given(HealingGivenPercent effect) => JsValues.ToNumber(effect.Amount);

        var (received, given) = (Robe<HealingReceivedPercent>(healed, Received), Robe<HealingGivenPercent>(healer, Given));
        return (oneself ? Math.Max(given, received) : given * received)
            * Artifacts<HealingReceivedPercent>(healed, Received) * Artifacts<HealingGivenPercent>(healer, Given);
    }

    /// <summary>The old <c>equippedWeaponItems</c> (1254–1261): the primary hand's weapon, then the off hand's unless it is the same two-handed one.</summary>
    public IReadOnlyList<GameItem> WornWeapons(ActorSheet sheet)
    {
        var primary = Worn(sheet, EquipmentSlot.PrimaryHand);
        var offHand = Worn(sheet, EquipmentSlot.OffHand);
        var weapons = new List<GameItem>();
        if (primary?.Category == "weapon")
            weapons.Add(primary);
        if (offHand?.Category == "weapon" && !(primary?.Id == offHand.Id && primary.Handed == 2))
            weapons.Add(offHand);
        return weapons;
    }

    /// <summary>
    /// The worn equipment's part of the sheet: Peace and Balance's lock (<c>wieldsTurnAndSpeedLock</c>, 1192), the worn
    /// armour's HP percentages (<c>calculateMaxHpWithArtifacts</c>' <c>armorHpPercent</c>, 1220), its caps
    /// (<c>equippedDefenseCap</c>, 1238) and its defence (<c>calculateEquipmentDefense</c>, 1298).
    /// </summary>
    public EquipmentSheetTotals EquipmentTotals(ActorSheet sheet)
    {
        var defense = WornDefenseItems(sheet);
        return new EquipmentSheetTotals
        {
            SpeedLock = WornWeapons(sheet).Any(item => item.Effects.Any(effect => effect is TurnAndSpeedLock)),
            HpPercent = defense.Aggregate(0.0, (sum, item) => sum + JsValues.ToNumber(item.HpPercent)),
            DefenseCap = new(DefenseCapOf(defense, DefenseKeys.Armor), DefenseCapOf(defense, DefenseKeys.Evasion)),
            DefenseFor = (values, context) => EquipmentDefense(sheet, context, values),
        };
    }

    /// <summary>The old <c>equippedDefenseCap(key)</c>: the lowest <c>defense-cap</c> on <paramref name="key"/> of the worn armour, infinite when none.</summary>
    static double DefenseCapOf(IReadOnlyList<GameItem> defense, string key) =>
        defense.SelectMany(item => item.Effects).OfType<DefenseCap>().Where(effect => effect.Target == key)
            .Aggregate(double.PositiveInfinity, (cap, effect) => Math.Min(cap, effect.Amount));

    /// <summary>The old <c>forgedPrimaryBonus</c> (3606–3608): a spear's two-handed bonus while the off hand is empty.</summary>
    public static double ForgedPrimaryBonus(GameItem item, ActorSheet sheet) =>
        OrZero(item.TwoHandedPrimaryBonus) != 0 && string.IsNullOrEmpty(sheet.GearOrEmpty.Equipment.OffHand) ? item.TwoHandedPrimaryBonus : 0;

    /// <summary>The old <c>toInteger(values[key], 0)</c> of an attribute key (an absent one 0).</summary>
    static double Stat(AttributeValues values, string? key) => key is not null && AttributeValues.Has(key) ? JsValues.ToInteger(values[key]) : 0;

    /// <summary>
    /// The old <c>calculateItemPower(item, values)</c> (3610–3640): the base power plus its scalings (a spear's bonus with an
    /// empty off hand); armour adds <c>armor-from-max-hp-percent</c> of max HP; a weapon adds
    /// <c>weapon-power-from-armor-percent</c> of the Armor (<see cref="ArmorForWeapon"/>), the artifacts' power (theirs and by
    /// its type), times their percentage and its final percentage. <paramref name="values"/> the current attributes when not given;
    /// <paramref name="armor"/> a battle's current Armor for the weapon's share of it (the old <c>values.armor</c>).
    /// </summary>
    public double ItemPower(GameItem item, ActorSheet sheet, SheetContext context, AttributeValues? values = null, double? armor = null)
    {
        values ??= ActorRules.CurrentAttributes(sheet, context);
        var primaryValue = item.Primary is { } primary ? (primary.None ? 0 : (primary.Ratio + ForgedPrimaryBonus(item, sheet)) * Stat(values, primary.Key)) : 0;
        var secondaryComponent = item.Secondary ?? item.Scaling;
        var secondaryValue = secondaryComponent is { } secondary ? (secondary.None ? 0 : secondary.Ratio * Stat(values, secondary.Key)) : 0;
        var basePower = OrZero(item.BasePower) + primaryValue + secondaryValue;
        if (item.Category == "armor")
        {
            var hpArmorPercent = item.Effects.OfType<ArmorFromMaxHpPercent>().Aggregate(0.0, (sum, effect) => sum + effect.Amount);
            if (OrZero(hpArmorPercent) != 0)
                basePower += Math.Floor(ActorRules.MaxHp(sheet, context, values) * hpArmorPercent / 100);
        }
        if (item.Category != "weapon")
            return basePower;
        var armorPowerPercent = item.Effects.OfType<WeaponPowerFromArmorPercent>().Aggregate(0.0, (sum, effect) => sum + effect.Amount);
        if (OrZero(armorPowerPercent) != 0)
            basePower += (armor ?? ArmorForWeapon(sheet, context, values)) * armorPowerPercent / 100;
        var artifacts = context.Artifacts(sheet);
        var artifactPowerFlat = artifacts.WeaponPowerFlat + ArtifactFold.WeaponModifier(artifacts, item.Type, typeof(WeaponPowerFlat));
        var artifactPowerPercent = artifacts.WeaponPowerPercent + ArtifactFold.WeaponModifier(artifacts, item.Type, typeof(WeaponPowerPercent));
        var classes = context.Classes(sheet);
        return (basePower + artifactPowerFlat + ClassFold.PowerFlat(classes, item, key => Stat(values, key)))
            * (1 + ((artifactPowerPercent + ClassFold.PowerPercent(classes, item)) / 100)) * ClassFold.PowerFactor(classes) * (1 + JsValues.ToNumber(item.FinalPowerPercent) / 100);
    }

    /// <summary>
    /// The old <c>calculateArmorForWeapon(values)</c> (3642–3650) outside a battle: base Armor 5 plus the worn equipment's,
    /// times one plus the permanent percentages, floored, plus the flat amounts, held to 0 and the caps.
    /// </summary>
    public double ArmorForWeapon(ActorSheet sheet, SheetContext context, AttributeValues values)
    {
        var classes = context.Classes(sheet);
        var race = ActorRules.RaceTotalsOf(sheet, context);
        var bonus = JsValues.ToNumber(sheet.Bonuses.Armor) + classes.DefensePermanentPercent.Armor + race.DefensePermanentPercent.Armor;
        var raw = Math.Floor((ActorRules.BaseArmor + EquipmentDefense(sheet, context, values).Armor) * (1 + bonus / 100)) + classes.DefenseFlat.Armor + race.DefenseFlat.Armor;
        var cap = DefenseCapOf(WornDefenseItems(sheet), DefenseKeys.Armor);
        return Math.Max(0, Math.Min(Math.Min(Math.Min(raw, cap), classes.DefenseCap.Armor), race.DefenseCap.Armor));
    }

    /// <summary>
    /// The old <c>calculateEquipmentDefense(values)</c> (1298–1325): the worn armour's Armor (each piece's armour plus its
    /// floored power, times its armour bonus, floored), plus the artifacts' Armor, times their and the pieces' total
    /// percentages; the Evasion lost to the pieces' debuffs (rounded); the Evasion added by their effects and bonuses and the
    /// artifacts'; the Evasion percentage of the pieces, the held weapons' (<c>evasion-percent</c>) and the artifacts'. The
    /// classes raise the armour of a type and spare a share of what heavy armour takes.
    /// </summary>
    public EquipmentDefense EquipmentDefense(ActorSheet sheet, SheetContext context, AttributeValues values)
    {
        var armorItems = WornDefenseItems(sheet);
        var artifacts = context.Artifacts(sheet);
        var classes = context.Classes(sheet);
        var baseEquipmentArmor = armorItems.Aggregate(0.0, (total, item) =>
        {
            var itemArmor = (item.ArmorValue + Math.Floor(ItemPower(item, sheet, context, values))) * (1 + JsValues.ToNumber(item.ArmorPercent) / 100);
            return total + Math.Floor(itemArmor * (1 + ClassFold.ArmorPercent(classes, item) / 100));
        });
        var totalArmorPercent = armorItems.Aggregate(0.0, (sum, item) => sum + JsValues.ToNumber(item.ArmorTotalPercent));
        var equipmentArmor = Math.Floor((baseEquipmentArmor + artifacts.ArmorFlat) * (1 + ((artifacts.ArmorPercent + totalArmorPercent) / 100)));
        var heavyPenaltyShare = 1 - Math.Clamp(classes.HeavyArmorEvasionPenaltyReduction, 0, 100) / 100;
        var baseEvasionDebuff = armorItems.Aggregate(0.0, (total, item) => total + item.EvasionDebuff * (item.Type == "heavy" ? heavyPenaltyShare : 1));
        var evasionDebuff = Math.Max(0, Round(baseEvasionDebuff));
        var equipmentEvasion = armorItems.SelectMany(item => item.Effects).OfType<EvasionFlat>().Aggregate(0.0, (sum, effect) => sum + effect.Amount)
            + armorItems.Aggregate(0.0, (sum, item) => sum + JsValues.ToNumber(item.EvasionFlat));
        var armorEvasionPercent = armorItems.Aggregate(0.0, (sum, item) =>
        {
            var percent = JsValues.ToNumber(item.EvasionPercent);
            return sum + (item.Type == "heavy" && percent < 0 ? percent * heavyPenaltyShare : percent);
        });
        var weaponEvasionPercent = WornWeapons(sheet).SelectMany(item => item.Effects).OfType<EvasionPercent>().Aggregate(0.0, (sum, effect) => sum + JsValues.ToNumber(effect.Amount));
        return new(equipmentArmor, evasionDebuff, artifacts.EvasionFlat + equipmentEvasion, artifacts.EvasionPercent + armorEvasionPercent + weaponEvasionPercent);
    }

    /// <summary>
    /// The old <c>calculateWeaponHitChance(item, values)</c> (3652–3667): 30 plus the two scalings' attributes plus the
    /// artifacts' and the classes' Accuracy, at least 70, times their percentages, floored and at least 0, plus the weapon's own
    /// hit bonus; 100 for a class that never misses with it.
    /// </summary>
    public double HitChance(GameItem item, ActorSheet sheet, SheetContext context, AttributeValues? values = null)
    {
        var classes = context.Classes(sheet);
        if (ClassFold.AlwaysHits(classes, item))
            return 100;
        var (classHitFlat, classHitPercent) = ClassFold.Accuracy(classes, item);
        values ??= ActorRules.CurrentAttributes(sheet, context);
        var primaryValue = item.Primary?.None == true ? 0 : Stat(values, item.Primary?.Key);
        var secondaryValue = item.Secondary?.None == true ? 0 : Stat(values, item.Secondary?.Key);
        var baseHitChance = 30 + primaryValue + secondaryValue;
        var artifacts = context.Artifacts(sheet);
        var artifactHitFlat = artifacts.WeaponHitFlat + ArtifactFold.WeaponModifier(artifacts, item.Type, typeof(WeaponHitFlat));
        var artifactHitPercent = artifacts.WeaponHitPercent + ArtifactFold.WeaponModifier(artifacts, item.Type, typeof(WeaponHitPercent));
        var accuracy = Math.Max(70, baseHitChance + artifactHitFlat + classHitFlat);
        return Math.Max(0, Math.Floor(accuracy * (1 + ((artifactHitPercent + classHitPercent) / 100)))) + JsValues.ToNumber(item.HitBonus);
    }

    /// <summary>
    /// The old <c>weaponCritRating(item, values)</c> (3671–3682): the weapon's base (5 when it has none), 0.15 per point of
    /// Luck (0 or more), 0.1 more per point when it scales with Luck, the classes', the artifacts' (theirs and by its type), its own bonus.
    /// </summary>
    public CritRating CritRatingOf(GameItem item, ActorSheet sheet, SheetContext context, AttributeValues? values = null)
    {
        values ??= ActorRules.CurrentAttributes(sheet, context);
        var artifacts = context.Artifacts(sheet);
        var luck = Math.Max(0, JsValues.ToInteger(values.Luck));
        var luckScaling = new[] { item.Primary, item.Secondary }.Any(component => component is { None: false, Key: AttributeKeys.Luck });
        var baseRating = JsValues.ToNumber(item.CritBase ?? double.NaN, 5);
        return new CritRating(baseRating, luck * 0.15, luckScaling ? luck * 0.1 : 0, ClassFold.CritRating(context.Classes(sheet), item),
            artifacts.WeaponCritFlat + ArtifactFold.WeaponModifier(artifacts, item.Type, typeof(WeaponCritFlat)), JsValues.ToNumber(item.CritBonus));
    }

    /// <summary>The old <c>calculateWeaponCritChance</c> (3684–3688): the rating's chance (<see cref="CritRules.CritChanceFromRating"/>), 0 for a class whose hits are never critical.</summary>
    public double CritChance(GameItem item, ActorSheet sheet, SheetContext context, AttributeValues? values = null) =>
        ClassFold.NeverCritical(context.Classes(sheet)) ? 0 : CritRules.CritChanceFromRating(CritRatingOf(item, sheet, context, values).Total);

    /// <summary>The old <c>forgedArmorValue</c> (3953–3955): the piece's armour plus its floored power, times its armour bonus, floored.</summary>
    public double ForgedArmorValue(GameItem item, ActorSheet sheet, SheetContext context) =>
        Math.Floor((item.ArmorValue + Math.Floor(ItemPower(item, sheet, context))) * (1 + JsValues.ToNumber(item.ArmorPercent) / 100));
}
