using System.Text.Json;
using Statventure.Game.Data.Forge;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The converter of the forge's tables (GM3 step 3; GM3-P26, GM3-P45; Docs/Game/Arms.md, "How it works", step 3): the
/// old tables, as the <c>forge-tables</c> oracle results hold them, made into the forge's records, each at its path
/// (<c>data/forge/&lt;kind&gt;/&lt;the old id&gt;</c>), and their JSON forms, which <c>Assets/Data/data/forge/</c> holds
/// (written with <c>STATVENTURE_FORGE_DATA=write</c>, <c>ForgeDataTests</c>). Each kind's <c>order</c> is 10, 20, … in its
/// table's order. A key the converter doesn't know is refused, so nothing of a table is dropped unseen: only the
/// masterworks' <c>placeholderArt</c> and <c>color</c> are left out (Arms.md, "The records"). Their <c>effects</c> (GM3
/// step 8, GM3-P44) are the <c>effect</c> union's subtypes, made by <see cref="OldEffects"/>.
/// </summary>
static class OldForgeTables
{
    /// <summary>The masterworks' keys the records leave out: <c>placeholderArt</c> and <c>color</c>.</summary>
    public static readonly IReadOnlyList<string> MasterworkKeysLeftOut = ["placeholderArt", "color"];

    static readonly Lazy<IReadOnlyList<(string Path, object Record)>> All = new(() =>
    [
        .. Makers().Select(e => (ForgeNames.MakersFolder + "/" + e.Id, (object)Kept(ForgeNames.MakersFolder + "/" + e.Id, e.Record, (c, f) => c with { Tones = f.Tones }))),
        .. Materials().Select(e => (ForgeNames.MaterialsFolder + "/" + e.Id, (object)Kept(ForgeNames.MaterialsFolder + "/" + e.Id, e.Record, (c, f) => c with { Tones = f.Tones }))),
        .. Shapes().Select(e => (ForgeNames.ShapesFolder + "/" + e.Id, (object)e.Record)),
        .. ArmorParts().Select(e => (ForgeNames.ArmorPartsFolder + "/" + e.Id, (object)e.Record)),
        .. Weapons().Select(e => (ForgeNames.WeaponsFolder + "/" + e.Id, (object)e.Record)),
        .. Armors().Select(e => (ForgeNames.ArmorsFolder + "/" + e.Id, (object)e.Record)),
        .. Stones().Select(e => (ForgeNames.StonesFolder + "/" + e.Id, (object)Kept(ForgeNames.StonesFolder + "/" + e.Id, e.Record, (c, f) => c with { Tones = f.Tones }))),
        .. Inks().Select(e => (ForgeNames.InksFolder + "/" + e.Id, (object)Kept(ForgeNames.InksFolder + "/" + e.Id, e.Record, (c, f) => c with { Tones = f.Tones }))),
        .. Runes().Select(e => (ForgeNames.RunesFolder + "/" + e.Id, (object)Kept(ForgeNames.RunesFolder + "/" + e.Id, e.Record, (c, f) => c with { Glow = f.Glow }))),
        .. Masterworks().Select(e => (ForgeNames.MasterworksFolder + "/" + e.Id, (object)e.Record)),
        .. NaturalWeapons().Select(e => (ForgeNames.NaturalWeaponsFolder + "/" + e.Id, (object)e.Record)),
    ]);

    /// <summary>
    /// A converted record with what the old tables haven't kept from its committed file (GM3-P68, GM2-P7's pattern): a
    /// material's, a maker's, a stone's and an ink's tones (GM3 step 18's, in the files themselves) and a rune's glyph colour,
    /// so writing the tables again keeps them.
    /// </summary>
    static T Kept<T>(string path, T converted, Func<T, T, T> keep) where T : class
    {
        var file = Path.Combine(RaceOracle.Engine, "Assets", "Data", path + ".json");
        return File.Exists(file) ? keep(converted, RecordSerializer.FromJson<T>(File.ReadAllBytes(file))) : converted;
    }

    /// <summary>Every record the converter makes, at its entry path.</summary>
    public static IReadOnlyList<(string Path, object Record)> Records => All.Value;

    /// <summary>Each record's JSON form by its file's path below <c>Assets/Data</c> (<c>data/forge/makers/elven.json</c>).</summary>
    public static IReadOnlyDictionary<string, byte[]> Forms() =>
        Records.ToDictionary(r => r.Path + ".json", r => RecordSerializer.ToJsonUtf8(r.Record.GetType(), r.Record), StringComparer.Ordinal);

    static int OrderAt(int index) => (index + 1) * 10;

    public static IReadOnlyList<(string Id, ForgeMaker Record)> Makers()
    {
        var armor = Index("ARMOR_MAKERS");
        var caster = Index("CASTER_MAKERS");
        var matching = Index("MATCHING_BONUS");
        var makers = ForgeOracle.Entries("MAKERS");
        Unknown(armor.Keys.Concat(caster.Keys).Concat(matching.Keys).Except(makers.Select(m => m.Id)), "maker tables' ids not in MAKERS");
        return [.. makers.Select((e, i) =>
        {
            var m = e.Value;
            Known(m, e.Id, "code", "name", "byName", "parts", "effect", "motto", "flavor", "lootOnly");
            return (e.Id, new ForgeMaker
            {
                Code = Text(m, "code"), Name = Text(m, "name"), ByName = OptionalText(m, "byName"), Motto = Text(m, "motto"), Flavor = Text(m, "flavor"),
                Roles = Texts(m.GetProperty("parts")), Bonus = m.TryGetProperty("effect", out var effect) ? Bonus(effect) : null,
                Matching = matching.TryGetValue(e.Id, out var bonus) ? Bonus(bonus.Value) : null, LootOnly = Flag(m, "lootOnly"), Order = OrderAt(i),
                Armor = armor.TryGetValue(e.Id, out var a) ? MakerArmor(e.Id, a.Value) : null,
                Caster = caster.TryGetValue(e.Id, out var c) ? MakerCaster(e.Id, c.Value, c.Index) : null,
            });
        })];
    }

    static ForgeMakerArmor MakerArmor(string id, JsonElement a)
    {
        Known(a, id, "categories", "effect", "flavor", "restricted");
        return new() { Categories = Texts(a.GetProperty("categories")), Bonus = Bonus(a.GetProperty("effect")), Flavor = Text(a, "flavor"), Restricted = Flag(a, "restricted") };
    }

    static ForgeMakerCaster MakerCaster(string id, JsonElement c, int index)
    {
        Known(c, id, "parts", "effects", "fromMainPart", "restricted");
        return new()
        {
            Parts = Texts(c.GetProperty("parts")), Effects = CasterEffects(c.GetProperty("effects")), FromMainPart = Flag(c, "fromMainPart"),
            Restricted = Flag(c, "restricted"), Order = OrderAt(index),
        };
    }

    public static IReadOnlyList<(string Id, ForgeMaterial Record)> Materials()
    {
        var weapon = Index("MATERIALS");
        var armor = Index("ARMOR_MATERIALS");
        var handle = Index("CASTER_HANDLES");
        var ids = weapon.Keys.Concat(armor.Keys).Concat(handle.Keys).Distinct().Order(StringComparer.Ordinal);
        return [.. ids.Select(id =>
        {
            // The material's own fields from the first table it is in (the tests hold the others to them).
            var first = weapon.TryGetValue(id, out var w) ? w.Value : armor.TryGetValue(id, out var a) ? a.Value : handle[id].Value;
            return (id, new ForgeMaterial
            {
                Code = Text(first, "code"), Name = Text(first, "name"), Rarity = Text(first, "rarity"), Natural = first.GetProperty("natural").GetBoolean(),
                Weapon = weapon.TryGetValue(id, out var ws) ? MaterialWeapon(id, ws.Value, ws.Index) : null,
                Armor = armor.TryGetValue(id, out var ars) ? MaterialArmor(id, ars.Value, ars.Index) : null,
                Handle = handle.TryGetValue(id, out var hs) ? MaterialHandle(id, hs.Value, hs.Index) : null,
            });
        })];
    }

    static ForgeMaterialWeapon MaterialWeapon(string id, JsonElement m, int index)
    {
        Known(m, id, "id", "code", "name", "rarity", "parts", "makers", "effect", "natural");
        return new() { Roles = Texts(m.GetProperty("parts")), Makers = Texts(m.GetProperty("makers")), Bonus = Bonus(m.GetProperty("effect")), Order = OrderAt(index) };
    }

    static ForgeMaterialArmor MaterialArmor(string id, JsonElement m, int index)
    {
        Known(m, id, "id", "code", "name", "rarity", "kind", "effect", "natural", "onlyOutlaw", "noOutlaw");
        return new() { Kind = Text(m, "kind"), Bonus = Bonus(m.GetProperty("effect")), OnlyOutlaw = Flag(m, "onlyOutlaw"), NoOutlaw = Flag(m, "noOutlaw"), Order = OrderAt(index) };
    }

    static ForgeMaterialHandle MaterialHandle(string id, JsonElement m, int index)
    {
        Known(m, id, "id", "code", "name", "rarity", "makers", "effects", "natural");
        return new() { Makers = Texts(m.GetProperty("makers")), Effects = CasterEffects(m.GetProperty("effects")), Order = OrderAt(index) };
    }

    public static IReadOnlyList<(string Id, ForgeShape Record)> Shapes() =>
        [.. ForgeOracle.Entries("SHAPES").Select((e, i) =>
        {
            Known(e.Value, e.Id, "name", "role", "alsoRole");
            return (e.Id, new ForgeShape { Name = Text(e.Value, "name"), Role = Text(e.Value, "role"), AlsoRole = OptionalText(e.Value, "alsoRole"), Order = OrderAt(i) });
        })];

    public static IReadOnlyList<(string Id, ForgeArmorPart Record)> ArmorParts() =>
        [.. ForgeOracle.Entries("ARMOR_PARTS").Select((e, i) =>
        {
            Known(e.Value, e.Id, "name", "kinds");
            return (e.Id, new ForgeArmorPart { Name = Text(e.Value, "name"), Kinds = Texts(e.Value.GetProperty("kinds")), Order = OrderAt(i) });
        })];

    public static IReadOnlyList<(string Id, ForgeWeapon Record)> Weapons()
    {
        var crit = Index("CRIT");
        Unknown(crit.Keys.Except(ForgeOracle.Ids("WEAPONS")), "CRIT's types not in WEAPONS");
        return [.. ForgeOracle.Entries("WEAPONS").Select((e, i) =>
        {
            var w = e.Value;
            Known(w, e.Id, "name", "ranged", "handed", "power", "primary", "secondary", "parts", "unarmedBonuses", "onlyMaker", "twoHandedPrimaryBonus",
                "caster", "kindName", "itemType");
            var power = w.GetProperty("power");
            var critical = crit[e.Id].Value;
            return (e.Id, new ForgeWeapon
            {
                Name = Text(w, "name"), Ranged = w.GetProperty("ranged").GetBoolean(), Handed = w.GetProperty("handed").GetInt32(),
                PowerAtLevel1 = Number(power[0]), PowerAtLevel100 = Number(power[1]), Primary = Scaling(w.GetProperty("primary"))!,
                Secondary = Scaling(w.GetProperty("secondary")), Shapes = [.. w.GetProperty("parts").EnumerateArray().Select(OptionalText)],
                CritBase = Number(critical[0]), CritDamage = Number(critical[1]), OnlyMaker = OptionalText(w, "onlyMaker"),
                UnarmedBonuses = Flag(w, "unarmedBonuses"),
                TwoHandedPrimaryBonus = w.TryGetProperty("twoHandedPrimaryBonus", out var bonus) ? Number(bonus) : null,
                Caster = OptionalText(w, "caster"), KindName = OptionalText(w, "kindName"), ItemType = OptionalText(w, "itemType"), Order = OrderAt(i),
            });
        })];
    }

    public static IReadOnlyList<(string Id, ForgeArmor Record)> Armors() =>
        [.. ForgeOracle.Entries("ARMORS").Select((e, i) =>
        {
            var a = e.Value;
            Known(a, e.Id, "name", "category", "armor", "scaling", "evasionPercent", "parts");
            var armor = a.GetProperty("armor");
            return (e.Id, new ForgeArmor
            {
                Name = Text(a, "name"), Category = Text(a, "category"), ArmorAtLevel1 = Number(armor[0]), ArmorAtLevel100 = Number(armor[1]),
                Scaling = Scaling(a.GetProperty("scaling"))!, EvasionPercent = Number(a.GetProperty("evasionPercent")), Parts = Texts(a.GetProperty("parts")),
                Order = OrderAt(i),
            });
        })];

    public static IReadOnlyList<(string Id, ForgeStone Record)> Stones() =>
        [.. ForgeOracle.Entries("STONES").Select((e, i) =>
        {
            Known(e.Value, e.Id, "id", "code", "name", "element", "makers");
            return (e.Id, new ForgeStone
            {
                Code = Text(e.Value, "code"), Name = Text(e.Value, "name"), Element = Text(e.Value, "element"), Makers = Texts(e.Value.GetProperty("makers")),
                Order = OrderAt(i),
            });
        })];

    public static IReadOnlyList<(string Id, ForgeInk Record)> Inks() =>
        [.. ForgeOracle.Entries("INKS").Select((e, i) =>
        {
            Known(e.Value, e.Id, "id", "code", "name", "element", "effects");
            return (e.Id, new ForgeInk
            {
                Code = Text(e.Value, "code"), Name = Text(e.Value, "name"), Element = Text(e.Value, "element"), Effects = CasterEffects(e.Value.GetProperty("effects")),
                Order = OrderAt(i),
            });
        })];

    public static IReadOnlyList<(string Id, ForgeRune Record)> Runes()
    {
        var armor = Index("ARMOR_RUNE_EFFECTS");
        return [.. ForgeOracle.Entries("RUNES").Select((e, i) =>
        {
            var r = e.Value;
            Known(r, e.Id, "code", "name", "rarity", "group", "effect");
            // ARMOR_RUNE_EFFECTS' part (what armorTotals adds but the element runes' resistance and the scaling runes' stat).
            var onArmor = armor[e.Id].Value.GetProperty("effect");
            return (e.Id, new ForgeRune
            {
                Code = Text(r, "code"), Name = Text(r, "name"), Rarity = Text(r, "rarity"), Group = Text(r, "group"), Effect = Bonus(r.GetProperty("effect")),
                ArmorEffect = onArmor.EnumerateObject().Any() ? Bonus(onArmor) : null, Order = OrderAt(i),
            });
        })];
    }

    public static IReadOnlyList<(string Id, ForgeMasterwork Record)> Masterworks() =>
        [.. ForgeOracle.Entries("MASTERWORKS").Select((e, i) =>
        {
            var m = e.Value;
            Known(m, e.Id, ["name", "type", "parts", "mainMaker", "effects", "story", "element", "resist", "soldAt", "shopOffer", "armorBonusPercent", "attacksAs",
                "fixedRunes", "totalsBonus", "exotic", "fixedSlots", "perRuneBonus", .. MasterworkKeysLeftOut]);
            return (e.Id, new ForgeMasterwork
            {
                Name = Text(m, "name"), Type = Text(m, "type"),
                Shapes = m.TryGetProperty("parts", out var parts) ? [.. parts.EnumerateArray().Select(OptionalText)] : [],
                MainMaker = OptionalText(m, "mainMaker"),
                Effects = m.TryGetProperty("effects", out var effects)
                    ? [.. effects.EnumerateArray().Select((effect, n) => OldEffects.FromOld(effect, $"the masterwork {e.Id}'s effect {n + 1}"))]
                    : [],
                Story = Text(m, "story"), Element = OptionalText(m, "element"),
                Resist = m.TryGetProperty("resist", out var resist) ? Resist(resist) : null, SoldAt = OptionalText(m, "soldAt"),
                ShopOffer = m.TryGetProperty("shopOffer", out var offer) ? ShopOffer(e.Id, offer) : null,
                ArmorBonusPercent = m.TryGetProperty("armorBonusPercent", out var armorBonus) ? Number(armorBonus) : null,
                AttacksAs = m.TryGetProperty("attacksAs", out var attacks) ? AttacksAs(e.Id, attacks) : null,
                FixedRunes = m.TryGetProperty("fixedRunes", out var runes) ? Texts(runes) : [],
                TotalsBonus = m.TryGetProperty("totalsBonus", out var totals) ? Bonus(totals) : null, Exotic = Flag(m, "exotic"),
                FixedSlots = m.TryGetProperty("fixedSlots", out var slots) ? slots.GetInt32() : null,
                PerRuneBonus = m.TryGetProperty("perRuneBonus", out var perRune) ? Bonus(perRune) : null, Order = OrderAt(i),
            });
        })];

    static ForgeShopOffer ShopOffer(string id, JsonElement o)
    {
        Known(o, id, "regionId", "settlementId", "costItemId", "costQuantity");
        return new() { RegionId = Text(o, "regionId"), SettlementId = Text(o, "settlementId"), CostItemId = Text(o, "costItemId"), CostQuantity = Number(o.GetProperty("costQuantity")) };
    }

    static ForgeAttacksAs AttacksAs(string id, JsonElement a)
    {
        Known(a, id, "type", "scaling", "element");
        return new() { Type = Text(a, "type"), Scaling = Texts(a.GetProperty("scaling")), Element = OptionalText(a, "element") };
    }

    public static IReadOnlyList<(string Id, ForgeNaturalWeapon Record)> NaturalWeapons() =>
        [.. ForgeOracle.Entries("NATURAL_WEAPONS").Select((e, i) =>
        {
            var n = e.Value;
            Known(n, e.Id, "name", "primary", "secondary", "crit", "level", "masterwork", "description");
            var crit = n.GetProperty("crit");
            return (e.Id, new ForgeNaturalWeapon
            {
                Name = Text(n, "name"), Primary = Text(n, "primary"), Secondary = Text(n, "secondary"), CritBase = Number(crit[0]), CritDamage = Number(crit[1]),
                Level = n.TryGetProperty("level", out var level) ? level.GetInt32() : null, Masterwork = Flag(n, "masterwork"), Description = Text(n, "description"),
                Order = OrderAt(i),
            });
        })];

    /// <summary>An old <c>effect</c> object as a bonus: each key its field (a key the record hasn't is refused).</summary>
    public static ForgeBonus Bonus(JsonElement effect)
    {
        var bonus = new ForgeBonus();
        foreach (var p in effect.EnumerateObject())
        {
            bonus = p.Name switch
            {
                "finalPct" => bonus with { FinalPct = Number(p.Value) },
                "basePowerPct" => bonus with { BasePowerPct = Number(p.Value) },
                "primaryPct" => bonus with { PrimaryPct = Number(p.Value) },
                "secondaryPct" => bonus with { SecondaryPct = Number(p.Value) },
                "hit" => bonus with { Hit = Number(p.Value) },
                "crit" => bonus with { Crit = Number(p.Value) },
                "pierce" => bonus with { Pierce = Number(p.Value) },
                "spellCost" => bonus with { SpellCost = Number(p.Value) },
                "pricePct" => bonus with { PricePct = Number(p.Value) },
                "element" => bonus with { Element = p.Value.GetString() },
                "secondaryStat" => bonus with { SecondaryStat = p.Value.GetString() },
                "armorPct" => bonus with { ArmorPct = Number(p.Value) },
                "evasion" => bonus with { Evasion = Number(p.Value) },
                "hpPct" => bonus with { HpPct = Number(p.Value) },
                "thorns" => bonus with { Thorns = Number(p.Value) },
                "lifesteal" => bonus with { Lifesteal = Number(p.Value) },
                "critDefense" => bonus with { CritDefense = Number(p.Value) },
                "totalArmorPct" => bonus with { TotalArmorPct = Number(p.Value) },
                "resist" => bonus with { Resist = Resist(p.Value) },
                "resistAll" => bonus with { ResistAll = Number(p.Value) },
                _ => throw new InvalidDataException($"an old bonus key the forge.bonus record hasn't: {p.Name}"),
            };
        }
        return bonus;
    }

    static IReadOnlyDictionary<string, double> Resist(JsonElement resist)
    {
        // In the old order (armorEffectText lists a piece's resistances in it).
        var map = new OrderedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var p in resist.EnumerateObject())
            map.Add(p.Name, Number(p.Value));
        return map;
    }

    static IReadOnlyList<ForgeCasterEffect> CasterEffects(JsonElement effects) =>
        [.. effects.EnumerateArray().Select(e =>
        {
            Known(e, "a spell effect", "stat", "amount", "element", "categories", "excludeElement");
            return new ForgeCasterEffect
            {
                Stat = Text(e, "stat"), Amount = Number(e.GetProperty("amount")), Element = OptionalText(e, "element"),
                Categories = e.TryGetProperty("categories", out var categories) ? Texts(categories) : null, ExcludeElement = OptionalText(e, "excludeElement"),
            };
        })];

    static ForgeScaling? Scaling(JsonElement scaling) =>
        scaling.ValueKind == JsonValueKind.Null ? null : new() { Stat = scaling[0].GetString()!, AtLevel1 = Number(scaling[1]), AtLevel100 = Number(scaling[2]) };

    /// <summary>A table's entries by id, with their index in the old order.</summary>
    static IReadOnlyDictionary<string, (JsonElement Value, int Index)> Index(string table) =>
        ForgeOracle.Entries(table).Select((e, i) => (e.Id, e.Value, i)).ToDictionary(e => e.Id, e => (e.Value, e.i), StringComparer.Ordinal);

    static void Known(JsonElement value, string where, params string[] keys)
    {
        foreach (var p in value.EnumerateObject())
            if (!keys.Contains(p.Name, StringComparer.Ordinal))
                throw new InvalidDataException($"{where}: an old key the converter doesn't know: {p.Name}");
    }

    static void Unknown(IEnumerable<string> ids, string what)
    {
        var list = ids.ToList();
        if (list.Count > 0)
            throw new InvalidDataException($"{what}: {string.Join(", ", list)}");
    }

    static string Text(JsonElement value, string key) => value.GetProperty(key).GetString()!;
    static string? OptionalText(JsonElement value, string key) => value.TryGetProperty(key, out var text) ? OptionalText(text) : null;
    static string? OptionalText(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null : value.GetString();
    static IReadOnlyList<string> Texts(JsonElement list) => [.. list.EnumerateArray().Select(e => e.GetString()!)];
    static bool Flag(JsonElement value, string key) => value.TryGetProperty(key, out var flag) && flag.GetBoolean();
    static double Number(JsonElement value) => OldGameReference.Number(value);
}
