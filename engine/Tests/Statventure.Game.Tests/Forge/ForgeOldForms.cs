using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Tests;

/// <summary>
/// The forge's records written back in the old tables' forms (GM3 step 3), for the tests that hold each record to its old
/// table entry (<c>ForgeDataTests</c>): each record field under its old key, a key the old entry leaves out where the
/// record holds nothing (null, an empty list where the old key is optional, a flag that is false where the old table
/// writes it only when true). Written apart from the converter (<c>OldForgeTables</c>), so a field the converter puts in
/// the wrong place fails here. <see cref="Same"/> compares two forms: objects by their keys whatever their order, but a
/// resistance map's in order (the old armour texts list them so), lists in order, numbers as doubles.
/// </summary>
static class ForgeOldForms
{
    public static JsonObject Maker(ForgeMaker m)
    {
        var o = new JsonObject { ["code"] = m.Code, ["name"] = m.Name };
        if (m.ByName is not null)
            o["byName"] = m.ByName;
        o["parts"] = Texts(m.Roles);
        if (m.Bonus is not null)
            o["effect"] = Bonus(m.Bonus);
        if (m.LootOnly)
            o["lootOnly"] = true;
        o["motto"] = m.Motto;
        o["flavor"] = m.Flavor;
        return o;
    }

    public static JsonObject MakerArmor(ForgeMakerArmor a)
    {
        var o = new JsonObject { ["categories"] = Texts(a.Categories), ["effect"] = Bonus(a.Bonus), ["flavor"] = a.Flavor };
        if (a.Restricted)
            o["restricted"] = true;
        return o;
    }

    public static JsonObject MakerCaster(ForgeMakerCaster c)
    {
        var o = new JsonObject { ["parts"] = Texts(c.Parts), ["effects"] = CasterEffects(c.Effects) };
        if (c.FromMainPart)
            o["fromMainPart"] = true;
        if (c.Restricted)
            o["restricted"] = true;
        return o;
    }

    /// <summary>A material's entry of <c>MATERIALS</c> (its weapon side).</summary>
    public static JsonObject WeaponMaterial(string id, ForgeMaterial m) => new()
    {
        ["id"] = id, ["code"] = m.Code, ["name"] = m.Name, ["rarity"] = m.Rarity, ["parts"] = Texts(m.Weapon!.Roles), ["makers"] = Texts(m.Weapon.Makers),
        ["effect"] = Bonus(m.Weapon.Bonus), ["natural"] = m.Natural,
    };

    /// <summary>A material's entry of <c>ARMOR_MATERIALS</c> (its armour side).</summary>
    public static JsonObject ArmorMaterial(string id, ForgeMaterial m) => new()
    {
        ["id"] = id, ["code"] = m.Code, ["name"] = m.Name, ["rarity"] = m.Rarity, ["kind"] = m.Armor!.Kind, ["effect"] = Bonus(m.Armor.Bonus),
        ["natural"] = m.Natural, ["onlyOutlaw"] = m.Armor.OnlyOutlaw, ["noOutlaw"] = m.Armor.NoOutlaw,
    };

    /// <summary>A material's entry of <c>CASTER_HANDLES</c> (its handle side).</summary>
    public static JsonObject HandleMaterial(string id, ForgeMaterial m) => new()
    {
        ["id"] = id, ["code"] = m.Code, ["name"] = m.Name, ["rarity"] = m.Rarity, ["makers"] = Texts(m.Handle!.Makers), ["effects"] = CasterEffects(m.Handle.Effects),
        ["natural"] = m.Natural,
    };

    public static JsonObject Shape(ForgeShape s)
    {
        var o = new JsonObject { ["name"] = s.Name, ["role"] = s.Role };
        if (s.AlsoRole is not null)
            o["alsoRole"] = s.AlsoRole;
        return o;
    }

    public static JsonObject ArmorPart(ForgeArmorPart p) => new() { ["name"] = p.Name, ["kinds"] = Texts(p.Kinds) };

    /// <summary>A weapon type's entry of <c>WEAPONS</c>.</summary>
    public static JsonObject Weapon(ForgeWeapon w)
    {
        var o = new JsonObject
        {
            ["name"] = w.Name, ["ranged"] = w.Ranged, ["handed"] = w.Handed, ["power"] = new JsonArray(w.PowerAtLevel1, w.PowerAtLevel100),
            ["primary"] = Scaling(w.Primary), ["secondary"] = w.Secondary is null ? null : Scaling(w.Secondary),
            ["parts"] = new JsonArray([.. w.Shapes.Select(s => s is null ? null : JsonValue.Create(s))]),
        };
        if (w.UnarmedBonuses)
            o["unarmedBonuses"] = true;
        if (w.OnlyMaker is not null)
            o["onlyMaker"] = w.OnlyMaker;
        if (w.TwoHandedPrimaryBonus is { } bonus)
            o["twoHandedPrimaryBonus"] = bonus;
        if (w.Caster is not null)
            o["caster"] = w.Caster;
        if (w.KindName is not null)
            o["kindName"] = w.KindName;
        if (w.ItemType is not null)
            o["itemType"] = w.ItemType;
        return o;
    }

    /// <summary>A weapon type's entry of <c>CRIT</c>.</summary>
    public static JsonArray Crit(ForgeWeapon w) => new(w.CritBase, w.CritDamage);

    public static JsonObject Armor(ForgeArmor a) => new()
    {
        ["name"] = a.Name, ["category"] = a.Category, ["armor"] = new JsonArray(a.ArmorAtLevel1, a.ArmorAtLevel100), ["scaling"] = Scaling(a.Scaling),
        ["evasionPercent"] = a.EvasionPercent, ["parts"] = Texts(a.Parts),
    };

    public static JsonObject Stone(string id, ForgeStone s) => new()
    {
        ["id"] = id, ["code"] = s.Code, ["name"] = s.Name, ["element"] = s.Element, ["makers"] = Texts(s.Makers),
    };

    public static JsonObject Ink(string id, ForgeInk i) => new()
    {
        ["id"] = id, ["code"] = i.Code, ["name"] = i.Name, ["element"] = i.Element, ["effects"] = CasterEffects(i.Effects),
    };

    public static JsonObject Rune(ForgeRune r) => new()
    {
        ["code"] = r.Code, ["name"] = r.Name, ["rarity"] = r.Rarity, ["group"] = r.Group, ["effect"] = Bonus(r.Effect),
    };

    /// <summary>
    /// A masterwork's entry of <c>MASTERWORKS</c> without its <c>placeholderArt</c> and <c>color</c>, its effects each as
    /// <see cref="OldEffects.ToOld"/> writes it (GM3 step 8, GM3-P44; held to the old ones made <see cref="OldEffects.Comparable"/>).
    /// </summary>
    public static JsonObject Masterwork(ForgeMasterwork m)
    {
        var o = new JsonObject { ["name"] = m.Name, ["type"] = m.Type };
        if (m.Shapes.Count > 0)
            o["parts"] = new JsonArray([.. m.Shapes.Select(s => s is null ? null : JsonValue.Create(s))]);
        if (m.MainMaker is not null)
            o["mainMaker"] = m.MainMaker;
        o["effects"] = new JsonArray([.. m.Effects.Select(e => (JsonNode)OldEffects.ToOld(e))]);
        o["story"] = m.Story;
        if (m.Element is not null)
            o["element"] = m.Element;
        if (m.Resist is not null)
            o["resist"] = Resist(m.Resist);
        if (m.SoldAt is not null)
            o["soldAt"] = m.SoldAt;
        if (m.ShopOffer is { } offer)
            o["shopOffer"] = new JsonObject
            {
                ["regionId"] = offer.RegionId, ["settlementId"] = offer.SettlementId, ["costItemId"] = offer.CostItemId, ["costQuantity"] = offer.CostQuantity,
            };
        if (m.ArmorBonusPercent is { } armorBonus)
            o["armorBonusPercent"] = armorBonus;
        if (m.AttacksAs is { } attacks)
        {
            var a = new JsonObject { ["type"] = attacks.Type, ["scaling"] = Texts(attacks.Scaling) };
            if (attacks.Element is not null)
                a["element"] = attacks.Element;
            o["attacksAs"] = a;
        }
        if (m.FixedRunes.Count > 0)
            o["fixedRunes"] = Texts(m.FixedRunes);
        if (m.TotalsBonus is not null)
            o["totalsBonus"] = Bonus(m.TotalsBonus);
        if (m.Exotic)
            o["exotic"] = true;
        if (m.FixedSlots is { } slots)
            o["fixedSlots"] = slots;
        if (m.PerRuneBonus is not null)
            o["perRuneBonus"] = Bonus(m.PerRuneBonus);
        return o;
    }

    public static JsonObject NaturalWeapon(ForgeNaturalWeapon n)
    {
        var o = new JsonObject { ["name"] = n.Name, ["primary"] = n.Primary, ["secondary"] = n.Secondary, ["crit"] = new JsonArray(n.CritBase, n.CritDamage) };
        if (n.Level is { } level)
            o["level"] = level;
        if (n.Masterwork)
            o["masterwork"] = true;
        o["description"] = n.Description;
        return o;
    }

    /// <summary>A bonus as the old <c>effect</c> object: each value set under its key.</summary>
    public static JsonObject Bonus(ForgeBonus b)
    {
        var o = new JsonObject();
        void Add(string key, double? value)
        {
            if (value is { } v)
                o[key] = v;
        }
        Add("finalPct", b.FinalPct);
        Add("basePowerPct", b.BasePowerPct);
        Add("primaryPct", b.PrimaryPct);
        Add("secondaryPct", b.SecondaryPct);
        Add("hit", b.Hit);
        Add("crit", b.Crit);
        Add("pierce", b.Pierce);
        Add("spellCost", b.SpellCost);
        Add("pricePct", b.PricePct);
        if (b.Element is not null)
            o["element"] = b.Element;
        if (b.SecondaryStat is not null)
            o["secondaryStat"] = b.SecondaryStat;
        Add("armorPct", b.ArmorPct);
        Add("evasion", b.Evasion);
        Add("hpPct", b.HpPct);
        Add("thorns", b.Thorns);
        Add("lifesteal", b.Lifesteal);
        Add("critDefense", b.CritDefense);
        Add("totalArmorPct", b.TotalArmorPct);
        if (b.Resist is not null)
            o["resist"] = Resist(b.Resist);
        Add("resistAll", b.ResistAll);
        return o;
    }

    static JsonObject Resist(IReadOnlyDictionary<string, double> resist)
    {
        var o = new JsonObject();
        foreach (var (element, amount) in resist)
            o[element] = amount;
        return o;
    }

    static JsonArray CasterEffects(IReadOnlyList<ForgeCasterEffect> effects) =>
        new([.. effects.Select(e =>
        {
            var o = new JsonObject { ["stat"] = e.Stat, ["amount"] = e.Amount };
            if (e.Element is not null)
                o["element"] = e.Element;
            if (e.Categories is not null)
                o["categories"] = Texts(e.Categories);
            if (e.ExcludeElement is not null)
                o["excludeElement"] = e.ExcludeElement;
            return (JsonNode)o;
        })]);

    static JsonArray Scaling(ForgeScaling s) => new(s.Stat, s.AtLevel1, s.AtLevel100);

    static JsonArray Texts(IEnumerable<string> texts) => new([.. texts.Select(t => (JsonNode)JsonValue.Create(t)!)]);

    /// <summary>
    /// Whether <paramref name="expected"/> (the oracle's) and <paramref name="actual"/> (a record's old form) are the same
    /// value, and where they first differ (null: the same).
    /// </summary>
    public static string? Difference(JsonElement expected, JsonNode? actual, string at = "$")
    {
        if (actual is null)
            return expected.ValueKind == JsonValueKind.Null ? null : $"{at}: {expected.GetRawText()} where the record has nothing";
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                if (actual is not JsonObject o)
                    return $"{at}: an object where the record has {actual.ToJsonString()}";
                var keys = expected.EnumerateObject().Select(p => p.Name).ToList();
                var extra = o.Select(p => p.Key).Except(keys).ToList();
                if (extra.Count > 0)
                    return $"{at}: the record has {string.Join(", ", extra)}, which the old entry hasn't";
                // A resistance map's order is the old texts' order.
                if (at.EndsWith(".resist", StringComparison.Ordinal) && !keys.SequenceEqual(o.Select(p => p.Key)))
                    return $"{at}: the resistances in the order {string.Join(", ", keys)}, the record's {string.Join(", ", o.Select(p => p.Key))}";
                foreach (var p in expected.EnumerateObject())
                {
                    if (!o.ContainsKey(p.Name))
                        return $"{at}.{p.Name}: {p.Value.GetRawText()} where the record has nothing";
                    if (Difference(p.Value, o[p.Name], $"{at}.{p.Name}") is { } inner)
                        return inner;
                }
                return null;
            case JsonValueKind.Array:
                if (actual is not JsonArray a)
                    return $"{at}: a list where the record has {actual.ToJsonString()}";
                var items = expected.EnumerateArray().ToList();
                if (items.Count != a.Count)
                    return $"{at}: {items.Count} items, the record's {a.Count}";
                for (var i = 0; i < items.Count; i++)
                    if (Difference(items[i], a[i], $"{at}[{i}]") is { } inner)
                        return inner;
                return null;
            case JsonValueKind.Number:
                return actual is JsonValue n && n.GetValueKind() == JsonValueKind.Number
                    && OldGameReference.Same(expected.GetDouble(), double.Parse(n.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture))
                    ? null : $"{at}: {expected.GetRawText()}, the record's {actual.ToJsonString()}";
            case JsonValueKind.String:
                return actual is JsonValue s && s.GetValueKind() == JsonValueKind.String && s.GetValue<string>() == expected.GetString()
                    ? null : $"{at}: {expected.GetRawText()}, the record's {actual.ToJsonString()}";
            case JsonValueKind.True or JsonValueKind.False:
                return actual is JsonValue v && v.GetValueKind() == expected.ValueKind ? null : $"{at}: {expected.GetRawText()}, the record's {actual.ToJsonString()}";
            default:
                return $"{at}: {expected.GetRawText()}, the record's {actual.ToJsonString()}";
        }
    }
}
