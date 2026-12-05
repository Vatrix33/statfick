using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Packs;

namespace Statventure.Game.Tests;

/// <summary>
/// What <see cref="ForgeRules"/> gives, written in the old forge's forms (GM3 step 7; Docs/Game/Arms.md, "How it works",
/// step 7), so the forge modules' results (Reference/old-game/forge-*.json) are compared key for key with
/// <see cref="ForgeOldForms.Difference"/>: the specs, totals and parts as forge-engine.js holds them, and each built item as
/// the oracle's <c>full</c> writes it (Tools/OldGameOracle/shared/forge-cases.cjs): every field under its old key, a key
/// the old item leaves out left out, its own effects (GM3-P54) as the old effect objects, and its parts' details and
/// matching bonus when forged; the bulk cases' short forms made from the whole one as the oracle's <c>lean</c> makes them.
/// </summary>
static class ForgeItemForms
{
    static readonly Lazy<ForgeRules> LazyRules = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var tables = ForgeTables.Load(data);
        _ = (tables.Makers, tables.Materials, tables.Shapes, tables.ArmorParts, tables.Weapons, tables.Armors, tables.Stones, tables.Inks, tables.Runes,
            tables.Masterworks, tables.NaturalWeapons);
        return new ForgeRules(tables);
    });

    /// <summary>The rules on the committed forge records (Assets/Data), as data.pak ships them.</summary>
    public static ForgeRules Rules => LazyRules.Value;

    static JsonArray Texts(IEnumerable<string> texts) => new([.. texts.Select(t => (JsonNode)JsonValue.Create(t)!)]);

    static JsonObject Map(IReadOnlyDictionary<string, double> map)
    {
        var o = new JsonObject();
        foreach (var (key, value) in map)
            o[key] = value;
        return o;
    }

    public static JsonNode? Part(ForgePart? part)
    {
        if (part is null)
            return null;
        var o = new JsonObject { ["shape"] = part.Shape, ["maker"] = part.Maker, ["material"] = part.Material };
        if (part.Tier is { } tier)
            o["tier"] = tier;
        return o;
    }

    /// <summary>A spec as FE holds it: its masterwork's key only when it is one.</summary>
    public static JsonObject Spec(ForgeSpec spec)
    {
        var o = new JsonObject
        {
            ["type"] = spec.Type, ["level"] = spec.Level, ["parts"] = new JsonArray([.. spec.Parts.Select(Part)]), ["slots"] = spec.Slots, ["runes"] = Texts(spec.Runes),
        };
        if (spec.Masterwork is not null)
            o["masterwork"] = spec.Masterwork;
        return o;
    }

    public static JsonObject Totals(ForgeTotals t) => new()
    {
        ["finalPct"] = t.FinalPct, ["basePowerPct"] = t.BasePowerPct, ["primaryPct"] = t.PrimaryPct, ["secondaryPct"] = t.SecondaryPct, ["hit"] = t.Hit, ["crit"] = t.Crit,
        ["pierce"] = t.Pierce, ["spellCost"] = t.SpellCost, ["pricePct"] = t.PricePct, ["element"] = t.Element, ["secondaryStat"] = t.SecondaryStat, ["runeElement"] = t.RuneElement,
    };

    public static JsonObject ArmorTotals(ForgeArmorTotals t) => new()
    {
        ["armorPct"] = t.ArmorPct, ["evasion"] = t.Evasion, ["hpPct"] = t.HpPct, ["spellCost"] = t.SpellCost, ["thorns"] = t.Thorns, ["lifesteal"] = t.Lifesteal,
        ["critDefense"] = t.CritDefense, ["totalArmorPct"] = t.TotalArmorPct, ["pricePct"] = t.PricePct, ["resist"] = Map(t.Resist), ["scalingStat"] = t.ScalingStat,
    };

    public static JsonObject Component(ForgeComponent c)
    {
        var o = new JsonObject { ["ratio"] = c.Ratio, ["code"] = c.Code, ["key"] = c.Key };
        if (c.None)
            o["none"] = true;
        return o;
    }

    /// <summary>An own effect as the old item's effect object (FE 650, 694–695, 1072).</summary>
    public static JsonObject Effect(ForgeCasterEffect e)
    {
        var o = new JsonObject { ["kind"] = e.Stat == "cost" ? "spell-cost-percent" : "spell-power-percent", ["amount"] = e.Amount, ["maxTier"] = null };
        if (e.Categories is not null)
            o["categories"] = Texts(e.Categories);
        if (!string.IsNullOrEmpty(e.Element))
            o["element"] = e.Element;
        if (!string.IsNullOrEmpty(e.ExcludeElement))
            o["excludeElement"] = e.ExcludeElement;
        return o;
    }

    /// <summary>A part's details (FE's <c>describePart</c>): a staff's or wand's jewel or gem and ink have an element and no rarity, its handle no element.</summary>
    public static JsonNode? PartText(ForgePartText? p, bool caster, int index)
    {
        if (p is null)
            return null;
        var o = new JsonObject { ["shape"] = p.Shape, ["maker"] = p.Maker, ["makerId"] = p.MakerId, ["main"] = p.Main, ["material"] = p.Material, ["rarity"] = p.Rarity };
        if (caster && index != 1)
            o["element"] = p.Element;
        o["effects"] = p.Effects;
        return o;
    }

    static JsonObject Offer(ForgeShopOffer offer) => new()
    {
        ["regionId"] = offer.RegionId, ["settlementId"] = offer.SettlementId, ["costItemId"] = offer.CostItemId, ["costQuantity"] = offer.CostQuantity,
    };

    static JsonObject Common(ForgeItem item) => new()
    {
        ["id"] = item.Id, ["category"] = item.Category, ["name"] = item.Name, ["rarity"] = item.Rarity, ["description"] = item.Description, ["priceSilver"] = item.PriceSilver,
        ["catalogueAvailable"] = item.CatalogueAvailable, ["shopAvailable"] = item.ShopAvailable, ["playerSellable"] = item.PlayerSellable, ["droppable"] = item.Droppable,
        ["automaticDrop"] = item.AutomaticDrop, ["ownEffects"] = new JsonArray([.. item.OwnEffects.Select(e => (JsonNode)Effect(e))]),
    };

    /// <summary>The whole item as the oracle's <c>full</c> writes it (none for none).</summary>
    public static JsonObject? Item(ForgeRules rules, ForgeItem? item)
    {
        if (item is null)
            return null;
        var o = Common(item);
        if (item.MasterworkTemplate is not null)
            o["masterworkTemplate"] = item.MasterworkTemplate;
        ForgeSpec? spec = null;
        var caster = false;
        switch (item)
        {
            case ForgeWeaponItem w:
                o["type"] = w.Type;
                o["handed"] = w.Handed;
                o["basePower"] = w.BasePower;
                o["primary"] = Component(w.Primary);
                o["secondary"] = Component(w.Secondary);
                o["minimumStrength"] = w.MinimumStrength;
                if (w.Masterwork is not null)
                    o["masterwork"] = w.Masterwork;
                if (w.ShopOffer is not null)
                    o["shopOffer"] = Offer(w.ShopOffer);
                if (w.Element is not null)
                    o["element"] = w.Element;
                o["elementShare"] = w.ElementShare is { } share ? new JsonObject { ["element"] = share.Element, ["percent"] = share.Percent } : null;
                o["hitBonus"] = w.HitBonus;
                o["critBonus"] = w.CritBonus;
                o["armorPierce"] = w.ArmorPierce;
                o["finalPowerPercent"] = w.FinalPowerPercent;
                o["isBow"] = w.IsBow;
                o["unarmedBonuses"] = w.UnarmedBonuses;
                o["twoHandedPrimaryBonus"] = w.TwoHandedPrimaryBonus;
                o["critBase"] = w.CritBase;
                o["critDamage"] = w.CritDamage;
                if (w.AttacksAs is not null)
                    o["attacksAs"] = w.AttacksAs;
                if (w.Forged is { } forged)
                {
                    spec = forged.Spec;
                    caster = forged.Caster is not null;
                    var f = Spec(forged.Spec);
                    f["typeName"] = forged.TypeName;
                    f["maker"] = forged.Maker;
                    if (caster)
                    {
                        f["caster"] = forged.Caster;
                        f["tierName"] = forged.TierName;
                        f["vampiric"] = forged.Vampiric;
                    }
                    else
                        f["totals"] = Totals(forged.Totals!);
                    if (forged.MasterworkName is not null)
                        f["masterworkName"] = forged.MasterworkName;
                    o["forged"] = f;
                }
                break;
            case ForgeArmorItem a:
                o["type"] = a.Type;
                o["armorValue"] = a.ArmorValue;
                o["evasionDebuff"] = a.EvasionDebuff;
                o["scaling"] = Component(a.Scaling);
                if (a.ShopOffer is not null)
                    o["shopOffer"] = Offer(a.ShopOffer);
                if (a.SoldAt is not null)
                    o["soldAt"] = a.SoldAt;
                o["armorPercent"] = a.ArmorPercent;
                o["evasionPercent"] = a.EvasionPercent;
                o["evasionFlat"] = a.EvasionFlat;
                o["hpPercent"] = a.HpPercent;
                o["resistances"] = Map(a.Resistances);
                o["thorns"] = a.Thorns;
                o["lifesteal"] = a.Lifesteal;
                o["critDefense"] = a.CritDefense;
                o["armorTotalPercent"] = a.ArmorTotalPercent;
                // Armour names its masterwork in its details only (FE 1079), the template not at all.
                if (a.Forged is { } armorForged)
                {
                    spec = armorForged.Spec;
                    var f = Spec(armorForged.Spec);
                    f["armor"] = true;
                    f["typeName"] = armorForged.TypeName;
                    f["category"] = armorForged.Category;
                    f["maker"] = armorForged.Maker;
                    f["vampiric"] = armorForged.Vampiric;
                    f["totals"] = ArmorTotals(armorForged.Totals);
                    f["masterwork"] = a.Masterwork;
                    o["forged"] = f;
                }
                break;
            case ForgeRuneItem r:
                o["type"] = r.Type;
                o["rune"] = r.Rune;
                o["runeGroup"] = r.RuneGroup;
                o["kindName"] = r.KindName;
                o["weaponText"] = r.WeaponText;
                o["armorText"] = r.ArmorText;
                o["fitPrice"] = r.FitPrice;
                o["removalPrice"] = r.RemovalPrice;
                break;
            case ForgeNaturalWeaponItem n:
                o["natural"] = n.Natural;
                o["type"] = n.Type;
                o["handed"] = n.Handed;
                o["level"] = n.Level;
                o["minimumStrength"] = n.MinimumStrength;
                o["basePower"] = n.BasePower;
                o["primary"] = Component(n.Primary);
                o["secondary"] = Component(n.Secondary);
                o["finalPowerPercent"] = n.FinalPowerPercent;
                o["hitBonus"] = n.HitBonus;
                o["critBonus"] = n.CritBonus;
                o["armorPierce"] = n.ArmorPierce;
                o["critBase"] = n.CritBase;
                o["critDamage"] = n.CritDamage;
                break;
            case ForgePlaceholderItem p:
                o["forgedAs"] = Texts(p.ForgedAs);
                o["forgedRarity"] = p.ForgedRarity;
                o["forgedElement"] = p.ForgedElement;
                o["placeholder"] = true;
                o["type"] = p.Type;
                if (p.Category == "armor")
                {
                    o["armorValue"] = p.ArmorValue;
                    o["evasionDebuff"] = p.EvasionDebuff;
                    o["scaling"] = Component(p.Scaling!);
                }
                else
                {
                    o["handed"] = p.Handed;
                    o["basePower"] = p.BasePower;
                    o["primary"] = Component(p.Primary!);
                    o["secondary"] = Component(p.Secondary!);
                }
                break;
            default:
                throw new ArgumentException($"no old form for {item.GetType().Name}");
        }
        if (spec is not null)
        {
            o["parts"] = new JsonArray([.. Enumerable.Range(0, 3).Select(index => PartText(rules.DescribePart(spec, index), caster, index))]);
            o["matchingBonusText"] = rules.MatchingBonusText(spec);
        }
        return o;
    }

    /// <summary>A totals object with only what isn't nothing (0, null, an empty map), as the oracle's <c>nonzero</c>.</summary>
    public static JsonObject Nonzero(JsonObject totals)
    {
        var o = new JsonObject();
        foreach (var (key, value) in totals)
        {
            var nothing = value is null || value is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.GetValue<double>() == 0 || value is JsonObject { Count: 0 };
            if (!nothing)
                o[key] = value!.DeepClone();
        }
        return o;
    }

    static JsonObject Pick(JsonObject whole, params string[] keys)
    {
        var o = new JsonObject();
        foreach (var key in keys)
            if (whole.TryGetPropertyValue(key, out var value))
                o[key] = value?.DeepClone();
        return o;
    }

    /// <summary>
    /// A bulk case's short form (the oracle's <c>lean</c>): a weapon's, armour's or a staff's or wand's fields made from the
    /// whole item; with <paramref name="texts"/> (and always for a staff or wand) the description and the part's details.
    /// </summary>
    public static JsonObject Lean(JsonObject whole, string kind, int slot, bool texts)
    {
        var parts = whole["parts"]!.AsArray();
        if (kind == "caster")
        {
            var c = Pick(whole, "name", "rarity", "description", "priceSilver", "ownEffects");
            c["part"] = parts[slot]?.DeepClone();
            return c;
        }
        JsonObject o;
        if (kind == "armor")
        {
            o = Pick(whole, "name", "rarity", "priceSilver", "shopAvailable", "armorValue", "ownEffects");
            o["scaling"] = whole["scaling"]!["ratio"]!.DeepClone();
            o["scalingStat"] = whole["scaling"]!["key"]?.DeepClone();
            o["resistances"] = whole["resistances"]!.DeepClone();
        }
        else
        {
            o = Pick(whole, "name", "rarity", "priceSilver", "shopAvailable", "basePower", "elementShare", "ownEffects");
            o["primary"] = whole["primary"]!["ratio"]!.DeepClone();
            o["secondary"] = whole["secondary"]!["ratio"]!.DeepClone();
            o["secondaryStat"] = whole["secondary"]!["key"]?.DeepClone();
            o["element"] = whole["element"]?.DeepClone();
        }
        o["totals"] = Nonzero(whole["forged"]!["totals"]!.AsObject());
        if (texts)
        {
            o["description"] = whole["description"]!.DeepClone();
            o["part"] = parts[slot]?.DeepClone();
        }
        return o;
    }

    /// <summary>A spec read from a case (FE's spec object).</summary>
    public static ForgeSpec ReadSpec(JsonElement e) => new()
    {
        Type = e.GetProperty("type").GetString()!, Level = e.GetProperty("level").GetInt32(),
        Parts = [.. e.GetProperty("parts").EnumerateArray().Select(p => p.ValueKind == JsonValueKind.Null ? null : new ForgePart(p.GetProperty("shape").GetString()!,
            p.GetProperty("maker").GetString()!, p.GetProperty("material").GetString()!, p.TryGetProperty("tier", out var tier) ? tier.GetInt32() : null))],
        Slots = e.GetProperty("slots").GetInt32(), Runes = [.. e.GetProperty("runes").EnumerateArray().Select(r => r.GetString()!)],
        Masterwork = e.TryGetProperty("masterwork", out var key) ? key.GetString() : null,
    };

    /// <summary>A string, null or absent property of a case's input.</summary>
    public static string? Text(JsonElement e, string name) => e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Whether a case's output is what the old code threw.</summary>
    public static bool Throws(JsonElement output) => output.ValueKind == JsonValueKind.Object && output.TryGetProperty("throws", out _);
}
