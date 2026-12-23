using System.Text.RegularExpressions;

namespace Statventure.Game.Data.Forge;

// The ids (GM3-P27: the old grammars unchanged; FE 426–476, 776–778, 964–988, 1438–1499, 1507–1509, 1553–1565): a forged
// piece's whole recipe is its id. JavaScript's patterns as .NET's: \z for $, [0-9] for \d.
public sealed partial class ForgeRules
{
    static readonly Regex CasterStart = new(@"^(staff|wand)-", RegexOptions.CultureInvariant);
    static readonly Regex CasterPattern = new(@"^(staff|wand)-([0-9]{1,3})-([a-z]{2})([a-z]{3})([1-3])-([a-z]{2})([a-z]{3})-([a-z]{2})([a-z]{3})\z", RegexOptions.CultureInvariant);
    static readonly Regex RegularPattern = new(@"^([a-z]+)-([0-9]{1,3})-([a-z]{5}|x)-([a-z]{5}|x)-([a-z]{5}|x)-s([0-3])((?:[a-z]{3})*)\z", RegexOptions.CultureInvariant);
    static readonly Regex ArmorMasterworkPattern = new(@"^([a-z]+(?:-[a-z]+)*)-([0-9]{1,3})-([a-z]{5})-([a-z]{5})-([a-z]{5})-s([0-2])((?:[a-z]{3})*)\z", RegexOptions.CultureInvariant);
    static readonly Regex CasterMasterworkPattern = new(
        @"^([a-z]+(?:-[a-z]+)*)-([0-9]{1,3})-([a-z]{2})([a-z]{3})([1-3])-([a-z]{2})([a-z]{3})-([a-z]{2})([a-z]{3})\z", RegexOptions.CultureInvariant);
    // FE's takes "x" for the third part alone; a mod's type may have no second, as a regular weapon's id allows.
    static readonly Regex MasterworkPattern = new(@"^([a-z]+(?:-[a-z]+)*)-([0-9]{1,3})-([a-z]{5})-([a-z]{5}|x)-([a-z]{5}|x)-s([0-4])((?:[a-z]{3})*)\z", RegexOptions.CultureInvariant);
    static readonly Regex TemplatePattern = new(@"^forge-(weapon|armor)-(?:([12])-)?([a-z-]+(?:\+[a-z-]+)*)(?:~([a-z]+))?(?:@([a-z]+))?\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// FE's <c>encode</c> (428–437): a spec's id. A masterwork's (<c>weapon-masterwork-</c>, <c>armor-masterwork-</c>), armour's
    /// (<c>armor-forged-</c>), a staff's or wand's (<c>weapon-forged-staff-&lt;lvl&gt;-&lt;mk&gt;&lt;stone&gt;&lt;tier&gt;-&lt;mk&gt;&lt;handle&gt;-&lt;mk&gt;&lt;ink&gt;</c>, no slots),
    /// a weapon's (<c>weapon-forged-&lt;type&gt;-&lt;lvl&gt;-&lt;part&gt;-&lt;part&gt;-&lt;part|x&gt;-s&lt;slots&gt;&lt;runes&gt;</c>); the level held to 1–200, the runes in their order.
    /// </summary>
    public string Encode(ForgeSpec spec)
    {
        if (!string.IsNullOrEmpty(spec.Masterwork))
            return EncodeMasterwork(spec);
        if (IsArmorSpec(spec))
            return EncodeArmor(spec);
        if (IsCasterSpec(spec))
            return IdPrefix + spec.Type + "-" + CasterTail(spec);
        var normal = Normalize(spec);
        return $"{IdPrefix}{normal.Type}-{ClampLevel(normal.Level)}-{string.Join("-", normal.Parts.Select(WeaponToken))}-s{normal.Slots}{RuneCodes(normal)}";
    }

    /// <summary>A staff's or wand's id after its type or key: level, jewel or gem with its tier, handle, inscription.</summary>
    string CasterTail(ForgeSpec spec)
    {
        var (main, handle, inscription) = (spec.Parts[0]!, spec.Parts[1]!, spec.Parts[2]!);
        return $"{ClampLevel(spec.Level)}-{Makers[main.Maker].Code}{Stones[main.Material].Code}{main.Tier}-{Makers[handle.Maker].Code}{Materials[handle.Material].Code}"
            + $"-{Makers[inscription.Maker].Code}{Inks[inscription.Material].Code}";
    }

    string WeaponToken(ForgePart? part) => part is null ? "x" : Makers[part.Maker].Code + Materials[part.Material].Code;

    string RuneCodes(ForgeSpec spec) => string.Concat(spec.Runes.Select(id => Runes[id].Code));

    /// <summary>FE's <c>encodeArmor</c> (964–967).</summary>
    string EncodeArmor(ForgeSpec spec)
    {
        var normal = Normalize(spec);
        return $"{ArmorPrefix}{normal.Type}-{ClampLevel(normal.Level)}-{string.Join("-", normal.Parts.Select(WeaponToken))}-s{normal.Slots}{RuneCodes(normal)}";
    }

    /// <summary>FE's <c>encodeMasterwork</c> (1438–1446).</summary>
    string EncodeMasterwork(ForgeSpec spec)
    {
        var def = Masterworks.GetValueOrDefault(spec.Masterwork!);
        if (IsCasterMasterwork(def))
            return MasterworkPrefix + spec.Masterwork + "-" + CasterTail(spec);
        var normal = Normalize(spec);
        var prefix = IsArmorMasterwork(def) ? MasterworkArmorPrefix : MasterworkPrefix;
        return $"{prefix}{normal.Masterwork}-{ClampLevel(normal.Level)}-{string.Join("-", normal.Parts.Select(WeaponToken))}-s{normal.Slots}{RuneCodes(normal)}";
    }

    /// <summary>
    /// FE's <c>decode</c> (450–475): the spec of a forged id, or none when the id isn't one or doesn't hold (an unknown code,
    /// a level outside 1–200, a part where the type has none or none where it has one, a material that doesn't fit its
    /// shape or Exium, more runes than slots, two runes of a group). It doesn't ask whether the maker works the material
    /// or makes the shape (Docs/Game/Arms.md, "How it works", step 7: building such an id may throw).
    /// </summary>
    /// <exception cref="ForgeRulesException">A staff's or wand's masterwork in the weapons' grammar (the old TypeError).</exception>
    public ForgeSpec? Decode(string? id)
    {
        if (id is null)
            return null;
        if (id.StartsWith(ArmorPrefix, StringComparison.Ordinal))
            return DecodeArmor(id[ArmorPrefix.Length..]);
        if (id.StartsWith(MasterworkPrefix, StringComparison.Ordinal))
            return DecodeMasterwork(id[MasterworkPrefix.Length..]);
        if (id.StartsWith(MasterworkArmorPrefix, StringComparison.Ordinal))
            return DecodeArmorMasterwork(id[MasterworkArmorPrefix.Length..]);
        if (!id.StartsWith(IdPrefix, StringComparison.Ordinal))
            return null;
        var rest = id[IdPrefix.Length..];
        if (CasterStart.IsMatch(rest))
            return DecodeCaster(rest);
        var match = RegularPattern.Match(rest);
        if (!match.Success)
            return null;
        var typeId = match.Groups[1].Value;
        var level = int.Parse(match.Groups[2].Value);
        if (!Weapons.TryGetValue(typeId, out var weapon) || level < 1 || level > MaxLevel)
            return null;
        var parts = new ForgePart?[3];
        for (var index = 0; index < 3; index++)
        {
            var token = match.Groups[3 + index].Value;
            var shape = ShapeAt(weapon, index);
            if (shape is null)
            {
                if (token != "x")
                    return null;
                continue;
            }
            if (token == "x")
                return null;
            var maker = _makerByCode.GetValueOrDefault(token[..2]);
            var material = _materialByCode.GetValueOrDefault(token[2..]);
            if (maker is null || material is null || material == Exium || !MaterialFits(material, shape))
                return null;
            parts[index] = new ForgePart(shape, maker, material);
        }
        var slots = int.Parse(match.Groups[6].Value);
        if (ReadRunes(match.Groups[7].Value) is not { } runes || runes.Count > slots || Distinct(runes.Select(r => Runes[r].Group)).Count != runes.Count)
            return null;
        return Normalize(new ForgeSpec { Type = typeId, Level = level, Parts = parts, Slots = slots, Runes = runes });
    }

    /// <summary>An id's rune codes as runes, none when a code is no rune's.</summary>
    List<string>? ReadRunes(string codes)
    {
        var runes = new List<string>();
        for (var i = 0; i + 3 <= codes.Length; i += 3)
        {
            if (!_runeByCode.TryGetValue(codes.Substring(i, 3), out var rune))
                return null;
            runes.Add(rune);
        }
        return runes;
    }

    /// <summary>FE's <c>decodeCaster</c> (438–449): the codes known, each maker making its part (the stone's and handle's own makers aren't asked).</summary>
    ForgeSpec? DecodeCaster(string rest)
    {
        var match = CasterPattern.Match(rest);
        if (!match.Success)
            return null;
        var g = match.Groups;
        var typeId = g[1].Value;
        var weapon = Weapons[typeId];
        var level = int.Parse(g[2].Value);
        var mainMaker = _makerByCode.GetValueOrDefault(g[3].Value);
        var stone = _stoneByCode.GetValueOrDefault(g[4].Value);
        var handleMaker = _makerByCode.GetValueOrDefault(g[6].Value);
        var handle = _handleByCode.GetValueOrDefault(g[7].Value);
        var inkMaker = _makerByCode.GetValueOrDefault(g[8].Value);
        var ink = _inkByCode.GetValueOrDefault(g[9].Value);
        if (level < 1 || level > MaxLevel || stone is null || handle is null || ink is null || !Makes(mainMaker, weapon.Caster) || !Makes(handleMaker, "handle")
            || !Makes(inkMaker, "inscription"))
            return null;
        return new ForgeSpec
        {
            Type = typeId, Level = level,
            Parts = [new ForgePart(weapon.Caster!, mainMaker!, stone, int.Parse(g[5].Value)), new ForgePart(ShapeAt(weapon, 1)!, handleMaker!, handle),
                new ForgePart("inscription", inkMaker!, ink)],
        };
    }

    /// <summary>
    /// FE's <c>decodeArmor</c> (968–988): each maker one of the category's, each material of a kind its role takes (any
    /// armour material, Mythilium and Outlaw's crude ones too), the runes no more than the slots, none twice, no two of a
    /// group but the element runes.
    /// </summary>
    ForgeSpec? DecodeArmor(string rest)
    {
        var match = _armorIdPattern.Match(rest);
        if (!match.Success)
            return null;
        var typeId = match.Groups[1].Value;
        var armor = Armors[typeId];
        var level = int.Parse(match.Groups[2].Value);
        if (level < 1 || level > MaxLevel)
            return null;
        var parts = new ForgePart?[3];
        for (var index = 0; index < 3; index++)
        {
            var token = match.Groups[3 + index].Value;
            var role = armor.Parts[index];
            var maker = _makerByCode.GetValueOrDefault(token[..2]);
            var material = _armorMaterialByCode.GetValueOrDefault(token[2..]);
            if (maker is null || material is null || Makers[maker].Armor is not { } makes || !makes.Categories.Contains(armor.Category)
                || !ArmorParts[role].Kinds.Contains(Materials[material].Armor!.Kind))
                return null;
            parts[index] = new ForgePart(role, maker, material);
        }
        var slots = int.Parse(match.Groups[6].Value);
        return ArmorRunes(match.Groups[7].Value, slots) is { } runes
            ? Normalize(new ForgeSpec { Type = typeId, Level = level, Parts = parts, Slots = slots, Runes = runes })
            : null;
    }

    /// <summary>Armour's runes from an id (FE 983–986, 1459–1462): known, no more than the slots, none twice, no two of a group but the element runes.</summary>
    List<string>? ArmorRunes(string codes, int slots)
    {
        if (ReadRunes(codes) is not { } runes || runes.Count > slots || Distinct(runes).Count != runes.Count)
            return null;
        var groups = runes.Select(r => Runes[r].Group).Where(group => group != "element").ToList();
        return Distinct(groups).Count != groups.Count ? null : runes;
    }

    /// <summary>
    /// FE's <c>masterworkMainMakerOk</c> (1398): a masterwork's main part is its main maker's; without one, a maker of the
    /// category's (armour) or of the shape but Outlaw.
    /// </summary>
    bool MasterworkMainMakerOk(ForgeMasterwork def, string? maker) =>
        !string.IsNullOrEmpty(def.MainMaker) ? maker == def.MainMaker
        : IsArmorMasterwork(def) ? ReadInMasterworks(maker) && ArmorMasterworkMaker(maker, Armors[def.Type].Category)
        : ReadInMasterworks(maker) && MakerFits(maker, def.Shapes[0]);

    /// <summary>
    /// FE's <c>decodeArmorMasterwork</c> (1447–1464): its main part Mythilium by its main maker, the others Mythilium or a
    /// material their role takes, by a maker of the category (never Outlaw or Vampiric); the runes as armour's.
    /// </summary>
    ForgeSpec? DecodeArmorMasterwork(string rest)
    {
        var match = ArmorMasterworkPattern.Match(rest);
        if (!match.Success)
            return null;
        var key = match.Groups[1].Value;
        var def = Masterworks.GetValueOrDefault(key);
        var level = int.Parse(match.Groups[2].Value);
        if (!IsArmorMasterwork(def) || level < 1 || level > MaxLevel)
            return null;
        var category = Armors[def!.Type].Category;
        var parts = new ForgePart?[3];
        for (var index = 0; index < 3; index++)
        {
            var token = match.Groups[3 + index].Value;
            var role = def.Shapes[index]!;
            var maker = _makerByCode.GetValueOrDefault(token[..2]);
            var material = _armorMaterialByCode.GetValueOrDefault(token[2..]);
            var makerOk = index == 0 ? MasterworkMainMakerOk(def, maker) : ReadInMasterworks(maker) && ArmorMasterworkMaker(maker, category);
            if (maker is null || material is null || !makerOk || material != Mythilium && (index == 0 || !ArmorParts[role].Kinds.Contains(Materials[material].Armor!.Kind)))
                return null;
            parts[index] = new ForgePart(role, maker, material);
        }
        var slots = int.Parse(match.Groups[6].Value);
        return ArmorRunes(match.Groups[7].Value, slots) is { } runes
            ? Normalize(new ForgeSpec { Type = def.Type, Masterwork = key, Level = level, Parts = parts, Slots = slots, Runes = runes })
            : null;
    }

    /// <summary>
    /// FE's <c>decodeMasterwork</c> (1465–1499). A staff's or wand's masterwork: its main maker's stone (of its element;
    /// without a main maker, any maker of its jewel or gem), any tier, handle and inscription by their makers. A weapon's:
    /// its slots at most 3 (or exactly its fixed number), its main part its metal by its main maker, the others the metal or
    /// a material that fits, by any maker of the shape but Outlaw, "x" exactly where it has no part.
    /// </summary>
    /// <exception cref="ForgeRulesException">A staff's or wand's masterwork in the weapons' grammar: the old reads its parts, which it hasn't (a TypeError).</exception>
    ForgeSpec? DecodeMasterwork(string rest)
    {
        var casterMatch = CasterMasterworkPattern.Match(rest);
        if (casterMatch.Success && Masterworks.GetValueOrDefault(casterMatch.Groups[1].Value) is { } casterDef && IsCasterMasterwork(casterDef))
        {
            var g = casterMatch.Groups;
            var weapon = Weapons[casterDef.Type];
            var level = int.Parse(g[2].Value);
            var stone = _stoneByCode.GetValueOrDefault(g[4].Value);
            var handle = _handleByCode.GetValueOrDefault(g[7].Value);
            var ink = _inkByCode.GetValueOrDefault(g[9].Value);
            var mainMaker = _makerByCode.GetValueOrDefault(g[3].Value);
            var handleMaker = _makerByCode.GetValueOrDefault(g[6].Value);
            var inkMaker = _makerByCode.GetValueOrDefault(g[8].Value);
            var mainOk = string.IsNullOrEmpty(casterDef.MainMaker) ? Makes(mainMaker, weapon.Caster) : mainMaker == casterDef.MainMaker;
            if (level < 1 || level > MaxLevel || !mainOk || stone is null
                || !string.IsNullOrEmpty(casterDef.Element) && Stones[stone].Element != casterDef.Element || handle is null || ink is null
                || !Makes(handleMaker, "handle") || !Makes(inkMaker, "inscription"))
                return null;
            return new ForgeSpec
            {
                Type = casterDef.Type, Masterwork = g[1].Value, Level = level,
                Parts = [new ForgePart(weapon.Caster!, mainMaker!, stone, int.Parse(g[5].Value)), new ForgePart(ShapeAt(weapon, 1)!, handleMaker!, handle),
                    new ForgePart("inscription", inkMaker!, ink)],
            };
        }
        var match = MasterworkPattern.Match(rest);
        if (!match.Success)
            return null;
        var key = match.Groups[1].Value;
        var def = Masterworks.GetValueOrDefault(key);
        var levelValue = int.Parse(match.Groups[2].Value);
        if (def is null || IsArmorMasterwork(def) || levelValue < 1 || levelValue > MaxLevel)
            return null;
        var slots = int.Parse(match.Groups[6].Value);
        if (def.FixedSlots is { } fixedSlots ? slots != fixedSlots : slots > 3)
            return null;
        if (def.Shapes.Count == 0)
            throw new ForgeRulesException($"weapon-masterwork-{rest}: {key} is a {def.Type}'s masterwork, which has no parts in the weapons' grammar (the old game throws here)");
        var metal = UniqueMaterial(def);
        var parts = new ForgePart?[3];
        for (var index = 0; index < 3; index++)
        {
            var token = match.Groups[3 + index].Value;
            var shape = index < def.Shapes.Count ? def.Shapes[index] : null;
            if (shape is null || token == "x")
            {
                if (shape is not null || token != "x")
                    return null;
                continue;
            }
            var maker = _makerByCode.GetValueOrDefault(token[..2]);
            var material = _materialByCode.GetValueOrDefault(token[2..]);
            var makerOk = index == 0 ? MasterworkMainMakerOk(def, maker) : ReadInMasterworks(maker) && MakerFits(maker, shape);
            if (maker is null || material is null || !makerOk || material != metal && (index == 0 || !MaterialFits(material, shape)))
                return null;
            parts[index] = new ForgePart(shape, maker, material);
        }
        if (ReadRunes(match.Groups[7].Value) is not { } runes || runes.Count > slots || Distinct(runes.Select(r => Runes[r].Group)).Count != runes.Count)
            return null;
        return Normalize(new ForgeSpec { Type = def.Type, Masterwork = key, Level = levelValue, Parts = parts, Slots = slots, Runes = runes });
    }

    /// <summary>FE's <c>isForgedId</c> (476): a forged weapon's, armour's or masterwork's id by its prefix.</summary>
    public static bool IsForgedId(string? id) =>
        id is not null && (id.StartsWith(IdPrefix, StringComparison.Ordinal) || id.StartsWith(ArmorPrefix, StringComparison.Ordinal)
            || id.StartsWith(MasterworkPrefix, StringComparison.Ordinal) || id.StartsWith(MasterworkArmorPrefix, StringComparison.Ordinal));

    /// <summary>FE's <c>runeItemId</c> (777): a rune's item id, none for an unknown rune.</summary>
    public string? RuneItemId(string runeId) => Runes.ContainsKey(runeId) ? RuneItemPrefix + runeId : null;

    /// <summary>FE's <c>runeOfItem</c> (778): the rune a rune item's id names, or none.</summary>
    public string? RuneOfItem(string? id) =>
        id is not null && id.StartsWith(RuneItemPrefix, StringComparison.Ordinal) && Runes.ContainsKey(id[RuneItemPrefix.Length..]) ? id[RuneItemPrefix.Length..] : null;

    /// <summary>FE's <c>masterworkTemplateKey</c> (1508): the masterwork a template's id names, or none.</summary>
    public string? MasterworkTemplateKey(string? id) =>
        id is not null && id.StartsWith(MasterworkTemplatePrefix, StringComparison.Ordinal) && Masterworks.ContainsKey(id[MasterworkTemplatePrefix.Length..])
            ? id[MasterworkTemplatePrefix.Length..] : null;

    /// <summary>FE's <c>masterworkTemplateId</c> (1509).</summary>
    public string? MasterworkTemplateId(string key) => Masterworks.ContainsKey(key) ? MasterworkTemplatePrefix + key : null;

    /// <summary>
    /// FE's <c>templateSpec</c> (1553–1564): a placeholder's id read. A weapon's names its hands, armour's none; every type
    /// of the category; a rarity (not masterwork) fixes the main part's; an element only on staffs and wands, one a stone has.
    /// </summary>
    public ForgeTemplateSpec? TemplateSpec(string? id)
    {
        var match = id is null ? null : TemplatePattern.Match(id);
        if (match is not { Success: true })
            return null;
        var category = match.Groups[1].Value;
        int? handed = match.Groups[2].Success ? int.Parse(match.Groups[2].Value) : null;
        var types = match.Groups[3].Value.Split('+');
        var rarity = match.Groups[4].Success ? match.Groups[4].Value : null;
        var element = match.Groups[5].Success ? match.Groups[5].Value : null;
        if (category == "weapon" ? handed is null || !types.All(Weapons.ContainsKey) : handed is not null || !types.All(Armors.ContainsKey))
            return null;
        if (rarity is not null && (!ForgeNames.Rarities.Contains(rarity) || rarity == "masterwork"))
            return null;
        if (element is not null && (category != "weapon" || !types.All(type => Weapons[type].Caster is not null) || !Stones.Values.Any(stone => stone.Element == element)))
            return null;
        return new ForgeTemplateSpec(category, handed, types, rarity, element);
    }

    /// <summary>FE's <c>isTemplateId</c> (1565).</summary>
    public bool IsTemplateId(string? id) => TemplateSpec(id) is not null;
}
