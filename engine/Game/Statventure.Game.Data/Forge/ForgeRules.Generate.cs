using static Statventure.Game.Data.Actors.JsNumbers;

namespace Statventure.Game.Data.Forge;

// The generators (FE 361–424, 941–963, 1401–1437) and the enemies' arming (1722–1776): each draw from the source in FE's order.
public sealed partial class ForgeRules
{
    /// <summary>
    /// FE's <c>generate</c> (367–392): a weapon spec. Without a usable type, a staff or wand a quarter of the time (the
    /// caster share; never when a maker of no jewel or gem is given, who gets a regular weapon whose main part it makes),
    /// else a regular type (a shop never makes a one-maker type). The main part's rarity rolled by level up to the cap (or
    /// fixed), the other parts at most the main part's (those of a maker found only as loot, Outlaw's, only with such a main
    /// part), the slots by level, and outside shops each slot filled with a rune at the fill chance (an epic one 20 % of the
    /// time).
    /// </summary>
    public ForgeSpec Generate(ForgeWeaponOptions options, Func<double> random)
    {
        var shop = options.Source == "shop";
        var fixedIndex = RarityIndex(options.Rarity);
        var cap = fixedIndex >= 0 ? fixedIndex : RarityCap(options.MaxRarity);
        var maker = string.IsNullOrEmpty(options.Maker) ? null : options.Maker;
        var regularMaker = maker is not null && Makers.ContainsKey(maker) && !CasterMakers("jewel").Contains(maker) && !CasterMakers("gem").Contains(maker) ? maker : null;
        var candidates = RegularIds.Where(id => (!shop || string.IsNullOrEmpty(Weapons[id].OnlyMaker)) && (regularMaker is null || MakerFits(regularMaker, ShapeAt(Weapons[id], 0)))).ToList();
        var typeId = options.Type is { } type && Weapons.TryGetValue(type, out var given) && (!shop || string.IsNullOrEmpty(given.OnlyMaker))
            ? type
            : regularMaker is null && random() < options.CasterShare ? Pick(CasterIds, random) : Pick(candidates, random);
        var weapon = Weapons[typeId ?? throw new ForgeRulesException($"no weapon type has a main part {regularMaker} makes (the old game throws here)")];
        if (weapon.Caster is not null)
            return GenerateCaster(typeId!, options.Level, random, options.AllowVampiric, cap, options.Element, fixedIndex >= 0 ? fixedIndex : null, maker, allowLootOnly: !shop);
        var value = ClampLevel(options.Level);
        var onlyMaker = string.IsNullOrEmpty(weapon.OnlyMaker) ? null : weapon.OnlyMaker;
        var main = PickPart(ShapeAt(weapon, 0)!, value, cap, new(AllowLootOnly: !shop, OnlyMaker: onlyMaker ?? regularMaker, RarityIndex: fixedIndex >= 0 ? fixedIndex : null), random)
            ?? throw new ForgeRulesException($"{onlyMaker ?? regularMaker} makes no {ShapeAt(weapon, 0)} for a {typeId} (the old game throws here)");
        var mainIndex = RarityIndex(Materials[main.Material].Rarity);
        ForgePart? Secondary(string? shape) =>
            shape is null ? null : PickPart(shape, value, mainIndex, new(AllowLootOnly: LootOnly(main.Maker), OnlyMaker: onlyMaker, PreferMaker: main.Maker), random);
        ForgePart?[] parts = [main, Secondary(ShapeAt(weapon, 1)), Secondary(ShapeAt(weapon, 2))];
        var slots = RollSlots(value, random);
        var runes = new List<string>();
        if (!shop && options.RuneFillChance > 0)
            for (var slot = 0; slot < slots; slot++)
            {
                if (random() >= options.RuneFillChance)
                    continue;
                var pool = RuneIds.Where(id => !runes.Any(owned => Runes[owned].Group == Runes[id].Group)).ToList();
                var epic = random() < 0.2;
                var choices = pool.Where(id => (Runes[id].Rarity == "epic") == epic).ToList();
                var chosen = choices.Count > 0 ? Pick(choices, random) : pool.Count > 0 ? Pick(pool, random) : null;
                if (chosen is not null)
                    runes.Add(chosen);
            }
        return Normalize(new ForgeSpec { Type = typeId!, Level = value, Parts = parts, Slots = slots, Runes = runes });
    }

    /// <summary>A weapon type's part shape in a place, none where it has none (FE's <c>weapon.parts[i]</c>).</summary>
    static string? ShapeAt(ForgeWeapon weapon, int index) => index < weapon.Shapes.Count ? weapon.Shapes[index] : null;

    /// <summary>
    /// FE's <c>generateCaster</c> (396–421): a staff's or wand's spec. Its main maker among those who cut its jewel or gem (a
    /// fixed element: those who cut that element's stone; a given maker kept when among them), a stone of theirs, the tier
    /// by level, the handle's rarity rolled by level (or fixed) falling back as a part's does, its maker weighted toward the
    /// main maker's, an inscription by a maker of inscriptions (Vampiric only with a Vampiric jewel or gem) in an ink at
    /// random (the element's with a fixed element). A maker found only as loot makes the jewel or gem only when
    /// allowed or given (a masterwork's main maker), and another part only when allowed and with such a jewel or gem.
    /// </summary>
    public ForgeSpec GenerateCaster(string typeId, double level, Func<double> random, bool allowVampiric = false, int cap = 4, string? element = null,
        int? rarityIndex = null, string? maker = null, bool allowLootOnly = false)
    {
        var weapon = Weapons[typeId];
        var value = ClampLevel(level);
        var role = weapon.Caster!;
        element = string.IsNullOrEmpty(element) ? null : element;
        var elementStones = element is null ? null : StoneIds.Where(id => Stones[id].Element == element).ToList();
        // Only those with a stone to cut: a mod's maker may have none.
        var makerPool = CasterMakers(role, allowVampiric)
            .Where(id => (allowLootOnly || id == maker || !LootOnly(id)) && (elementStones ?? StoneIds).Any(stone => Stones[stone].Makers.Contains(id))).ToList();
        var mainMaker = !string.IsNullOrEmpty(maker) && makerPool.Contains(maker) ? maker : Pick(makerPool, random)
            ?? throw new ForgeRulesException($"no maker cuts a {element} {role} (the old game throws on its id)");
        var stone = Pick([.. (elementStones ?? StoneIds).Where(id => Stones[id].Makers.Contains(mainMaker))], random)!;
        var lootOnly = allowLootOnly && LootOnly(mainMaker);
        var tier = 1 + WeightedIndex(TierOdds(value), random);
        var first = rarityIndex ?? RollRarity(value, cap, random);
        ForgePart? handle = null;
        foreach (var index in FallbackOrder(first, 4))
        {
            var options = HandleIds.Where(id => Materials[id].Natural && RarityIndex(Materials[id].Rarity) == index).ToList();
            var makers = Distinct(options.SelectMany(id => Materials[id].Handle!.Makers)).Where(id => Makes(id, "handle") && (lootOnly || !LootOnly(id))).ToList();
            if (makers.Count == 0)
                continue;
            var handleMaker = Preferred(makers, mainMaker, random);
            handle = new ForgePart(ShapeAt(weapon, 1)!, handleMaker, Pick([.. options.Where(id => Materials[id].Handle!.Makers.Contains(handleMaker))], random)!);
            break;
        }
        var inscriptionMaker = Preferred([.. CasterMakers("inscription", allowLootOnly: lootOnly).Where(id => !Makers[id].Caster!.Restricted || mainMaker == id)], mainMaker, random);
        var ink = (element is not null ? InkIds.FirstOrDefault(id => Inks[id].Element == element) : Pick(InkIds, random))
            ?? throw new ForgeRulesException($"no {element} ink (the old game throws on its id)");
        ForgePart?[] parts =
        [
            new ForgePart(role, mainMaker, stone, tier), handle ?? throw new ForgeRulesException("no handle maker works any natural handle (the old game throws on its id)"),
            new ForgePart("inscription", inscriptionMaker, ink),
        ];
        return new ForgeSpec { Type = typeId, Level = value, Parts = parts };
    }

    /// <summary>FE's <c>normalizeSpec</c> (422–424): the runes in the runes' order (an unknown one first), the rest as it is.</summary>
    ForgeSpec Normalize(ForgeSpec spec) => spec with { Runes = [.. spec.Runes.OrderBy(id => _runeIndex.TryGetValue(id, out var i) ? i : -1)] };

    /// <summary>
    /// FE's <c>generateArmor</c> (943–963): an armour spec. Its type given, or one of <c>Types</c> (or of all) a given main
    /// maker makes; the main part's rarity rolled by level up to the cap (or fixed), the other parts at most the main
    /// part's (Vampiric's and those of a maker found only as loot only with such a main part), the slots by level, and outside
    /// shops each slot filled at the fill chance with a rune that fits (an epic one 20 % of the time).
    /// </summary>
    public ForgeSpec GenerateArmor(ForgeArmorOptions options, Func<double> random)
    {
        var shop = options.Source == "shop";
        var fixedIndex = RarityIndex(options.Rarity);
        var mainMaker = !string.IsNullOrEmpty(options.Maker) && Makers.TryGetValue(options.Maker, out var given) && given.Armor is not null ? options.Maker : null;
        var pool = (options.Types is { Count: > 0 } types ? types.Where(Armors.ContainsKey) : ArmorIds)
            .Where(id => mainMaker is null || Makers[mainMaker].Armor!.Categories.Contains(Armors[id].Category)).ToList();
        var typeId = options.Type is { } type && Armors.ContainsKey(type) ? type : Pick(pool.Count > 0 ? pool : ArmorIds, random)!;
        var armor = Armors[typeId];
        var value = ClampLevel(options.Level);
        var main = PickArmorPart(armor.Parts[0], armor.Category, value, fixedIndex >= 0 ? fixedIndex : RarityCap(options.MaxRarity),
            new(AllowLootOnly: !shop, AllowVampiric: options.AllowVampiric || mainMaker == Vampiric, OnlyMaker: mainMaker, RarityIndex: fixedIndex >= 0 ? fixedIndex : null), random)
            ?? throw new ForgeRulesException($"{mainMaker} makes no {armor.Parts[0]} for a {typeId} (the old game throws here)");
        var mainIndex = RarityIndex(Materials[main.Material].Rarity);
        ForgePart? Secondary(string role) =>
            PickArmorPart(role, armor.Category, value, mainIndex, new(AllowLootOnly: LootOnly(main.Maker), AllowVampiric: main.Maker == Vampiric, PreferMaker: main.Maker), random);
        ForgePart?[] parts = [main, Secondary(armor.Parts[1]), Secondary(armor.Parts[2])];
        var slots = RollArmorSlots(value, random);
        var runes = new List<string>();
        if (!shop && options.RuneFillChance > 0)
            for (var slot = 0; slot < slots; slot++)
            {
                if (random() >= options.RuneFillChance)
                    continue;
                var epic = random() < 0.2;
                var pool2 = RuneIds.Where(id => ArmorRuneConflict(slots, runes, [], id) == "").ToList();
                var choices = pool2.Where(id => (Runes[id].Rarity == "epic") == epic).ToList();
                var chosen = choices.Count > 0 ? Pick(choices, random) : pool2.Count > 0 ? Pick(pool2, random) : null;
                if (chosen is not null)
                    runes.Add(chosen);
            }
        return Normalize(new ForgeSpec { Type = typeId, Level = value, Parts = parts, Slots = slots, Runes = runes });
    }

    /// <summary>
    /// FE's <c>armorRuneConflict</c> (933–940): why a rune can't go into armour with these slots, runes and fixed runes
    /// ("" when it can): an unknown rune, no empty slot, the same rune there, another of its group there (but element runes).
    /// </summary>
    string ArmorRuneConflict(int slots, IReadOnlyList<string> runes, IReadOnlyList<string> fixedRunes, string runeId)
    {
        if (!Runes.TryGetValue(runeId, out var rune))
            return "Unknown rune";
        if (runes.Count >= slots)
            return "No empty rune slot";
        var all = fixedRunes.Concat(runes).ToList();
        if (all.Contains(runeId))
            return "This rune is already slotted";
        if (rune.Group != "element" && all.Any(owned => Runes[owned].Group == rune.Group))
            return "A rune of this kind is already slotted";
        return "";
    }

    /// <summary>
    /// FE's <c>generateMasterwork</c> (1401–1437): a masterwork's spec at the level of whoever gets it, none for an unknown
    /// key. A staff's or wand's: its maker's stone of its element (without a main maker, one of those who cut it), a Greater
    /// cut, the finest handle. Armour's: its main part Mythilium by its main maker, the others Mythilium a quarter of the
    /// time, else a part of any rarity, then the slots. A weapon's: the slots first (fixed or rolled), its main part its metal
    /// (Exium on an Exotic weapon), the others the metal a quarter of the time. Its other parts are never of a maker found only
    /// as loot.
    /// </summary>
    public ForgeSpec? GenerateMasterwork(string key, double level, Func<double> random)
    {
        if (!Masterworks.TryGetValue(key, out var def))
            return null;
        if (IsCasterMasterwork(def))
        {
            var element = string.IsNullOrEmpty(def.Element) ? null : def.Element;
            var spec = GenerateCaster(def.Type, level, random, false, 4, element, 4, def.MainMaker);
            var stones = StoneIds.Where(id => element is null || Stones[id].Element == element).ToList();
            var main = spec.Parts[0]!;
            if (!string.IsNullOrEmpty(def.MainMaker) && (main.Maker != def.MainMaker || !stones.Contains(main.Material)))
                main = main with { Maker = def.MainMaker, Material = stones.FirstOrDefault(id => Stones[id].Makers.Contains(def.MainMaker)) ?? stones[0] };
            return spec with { Parts = [main with { Tier = 3 }, spec.Parts[1], spec.Parts[2]], Masterwork = key };
        }
        if (def.Shapes.Count != 3)
            throw new ForgeRulesException($"{key} is a {def.Type}'s masterwork without its three places (the old game throws here)");
        var armor = IsArmorMasterwork(def);
        var category = armor ? Armors[def.Type].Category : null;
        var value = ClampLevel(level);
        var mainMaker = !string.IsNullOrEmpty(def.MainMaker) ? def.MainMaker : Pick(armor ? ArmorMasterworkMakers(category!) : MasterworkMakers(def.Shapes[0]!), random)
            ?? throw new ForgeRulesException($"no maker makes {key}'s main part (the old game throws on its id)");
        if (armor)
        {
            ForgePart? ArmorSecondary(string role)
            {
                if (random() < MasterworkMetalChance)
                    return new ForgePart(role, Preferred(ArmorMasterworkMakers(category!), mainMaker, random), Mythilium);
                return PickArmorPart(role, category!, value, 4, new(AllowLootOnly: false, PreferMaker: mainMaker), random);
            }
            ForgePart?[] armorParts = [new ForgePart(def.Shapes[0]!, mainMaker, Mythilium), ArmorSecondary(def.Shapes[1]!), ArmorSecondary(def.Shapes[2]!)];
            return Normalize(new ForgeSpec { Type = def.Type, Masterwork = key, Level = value, Parts = armorParts, Slots = RollArmorSlots(value, random) });
        }
        var metal = UniqueMaterial(def);
        ForgePart? Secondary(string? shapeId)
        {
            if (shapeId is null)
                return null;
            if (random() < MasterworkMetalChance)
                return new ForgePart(shapeId, Preferred(MasterworkMakers(shapeId), mainMaker, random), metal);
            return PickPart(shapeId, value, 4, new(AllowLootOnly: false, PreferMaker: mainMaker), random);
        }
        var slots = def.FixedSlots ?? RollSlots(value, random);
        ForgePart?[] parts = [new ForgePart(def.Shapes[0]!, mainMaker, metal), Secondary(def.Shapes[1]), Secondary(def.Shapes[2])];
        return Normalize(new ForgeSpec { Type = def.Type, Masterwork = key, Level = value, Parts = parts, Slots = slots });
    }

    /// <summary>The metal of a masterwork's main part (FE's <c>uniqueMaterial</c>, 1388): Exium for an Exotic weapon, else Mythilium.</summary>
    string UniqueMaterial(ForgeMasterwork def) => def.Exotic && !Armors.ContainsKey(def.Type) ? Exium : Mythilium;

    static string UniqueNoun(ForgeMasterwork def) => def.Exotic ? "An exotic" : "A masterwork";

    bool IsArmorMasterwork(ForgeMasterwork? def) => def is not null && Armors.ContainsKey(def.Type);

    bool IsCasterMasterwork(ForgeMasterwork? def) => def is not null && Weapons.TryGetValue(def.Type, out var weapon) && weapon.Caster is not null;

    bool IsArmorSpec(ForgeSpec spec) => Armors.ContainsKey(spec.Type);

    bool IsCasterSpec(ForgeSpec spec) => Weapons.TryGetValue(spec.Type, out var weapon) && weapon.Caster is not null;

    /// <summary>
    /// FE's <c>armCharacter</c> (1725–1776): an enemy's placeholders (<paramref name="lookup"/> giving a
    /// <see cref="ForgePlaceholderItem"/> of the slot's category) forged into real pieces from one level below the enemy's
    /// to three above, as loot (runes at <paramref name="runeFillChance"/>; Vampiric parts for a vampire): the primary hand's
    /// weapon (one-handed with a shield in the off hand; a two-handed one fills both hands, a one-handed one held in both
    /// gets a second), the off hand's, then the armour's and a shield's. The placeholders leave the inventory, the new pieces
    /// join it, and the no-drop marks follow them. Nothing to forge: the same character.
    /// </summary>
    public ForgeBearer ArmCharacter(ForgeBearer character, double enemyLevel, Func<string, ForgeItem?> lookup, Func<double> random, double runeFillChance = 0.3)
    {
        if (character.Equipment is not { } equipment)
            return character;
        ForgePlaceholderItem? LegacyOf(string? id, string category) =>
            !string.IsNullOrEmpty(id) && lookup(id) is ForgePlaceholderItem found && found.ForgedAs.Count > 0 && found.Category == category ? found : null;
        ForgePlaceholderItem? Legacy(string? id) => LegacyOf(id, "weapon");
        ForgePlaceholderItem? LegacyArmor(string? id) => LegacyOf(id, "armor");
        var enemy = Math.Floor(OrOne(enemyLevel));
        int PieceLevel() => ClampLevel(enemy - 1 + Math.Floor(random() * 5));
        static double OrOne(double value) => value == 0 || double.IsNaN(value) ? 1 : value;
        static List<double> FirstLikeliest(int count) => [.. Enumerable.Range(0, count).Select(i => i == 0 ? 3.0 : 1)];
        string ForgeWeapon(ForgePlaceholderItem item, bool oneHanded = false)
        {
            var types = item.ForgedAs.Where(id => Weapons.TryGetValue(id, out var weapon) && (!oneHanded || weapon.Handed == 1)).ToList();
            if (types.Count == 0)
                types = oneHanded ? ["longsword"] : [.. item.ForgedAs.Where(Weapons.ContainsKey)];
            var level = PieceLevel();
            var index = WeightedIndex(FirstLikeliest(types.Count), random);
            return Encode(Generate(new ForgeWeaponOptions
            {
                Type = index >= 0 && index < types.Count ? types[index] : null, Level = level, Source = "loot", RuneFillChance = runeFillChance,
                AllowVampiric = character.Vampire, Rarity = string.IsNullOrEmpty(item.ForgedRarity) ? null : item.ForgedRarity,
                Element = string.IsNullOrEmpty(item.ForgedElement) ? null : item.ForgedElement,
            }, random));
        }
        string ForgeArmor(ForgePlaceholderItem item)
        {
            var types = item.ForgedAs.Where(Armors.ContainsKey).ToList();
            var level = PieceLevel();
            var index = WeightedIndex(FirstLikeliest(types.Count), random);
            return Encode(GenerateArmor(new ForgeArmorOptions
            {
                Type = index >= 0 && index < types.Count ? types[index] : null, Level = level, Source = "loot", RuneFillChance = runeFillChance,
                AllowVampiric = character.Vampire, Rarity = string.IsNullOrEmpty(item.ForgedRarity) ? null : item.ForgedRarity,
            }, random));
        }
        var replaced = new Dictionary<string, string>(StringComparer.Ordinal);
        var added = new List<string>();
        var (primaryId, offId, armorId) = (equipment.PrimaryHand, equipment.OffHand, equipment.Armor);
        var (primaryHand, offHand, armorSlot) = (primaryId, offId, armorId);
        var primary = Legacy(primaryId);
        var off = Legacy(offId);
        if (primary is not null)
        {
            var sameBoth = offId == primaryId;
            var shieldInOff = !string.IsNullOrEmpty(offId) && !sameBoth && off is null;
            var newPrimary = ForgeWeapon(primary, shieldInOff);
            var handed = (Item(newPrimary) as ForgeWeaponItem)?.Handed;
            primaryHand = newPrimary;
            added.Add(newPrimary);
            if (sameBoth)
            {
                if (handed == 2)
                    offHand = newPrimary;
                else if (primary.Handed == 1)
                {
                    var second = ForgeWeapon(primary, true);
                    offHand = second;
                    added.Add(second);
                }
                else
                    offHand = null;
            }
            else if (handed == 2 && !string.IsNullOrEmpty(offId))
                offHand = newPrimary;
            replaced[primaryId!] = newPrimary;
        }
        if (off is not null && offId != primaryId)
        {
            var newOff = ForgeWeapon(off, true);
            offHand = newOff;
            added.Add(newOff);
            replaced[offId!] = newOff;
        }
        // Worn armour and shields.
        foreach (var slot in (string[])["armor", "offHand"])
        {
            var oldId = slot == "armor" ? armorSlot : offHand;
            var old = LegacyArmor(oldId);
            if (old is null || !old.ForgedAs.Any(Armors.ContainsKey))
                continue;
            var newId = ForgeArmor(old);
            if (slot == "armor")
                armorSlot = newId;
            else
                offHand = newId;
            added.Add(newId);
            replaced[oldId!] = newId;
        }
        if (added.Count == 0)
            return character;
        return character with
        {
            Equipment = new ForgeEquipment(primaryHand, offHand, armorSlot),
            Inventory = [.. (character.Inventory ?? []).Where(id => Legacy(id) is null && LegacyArmor(id) is null), .. Distinct(added)],
            NoDropItems = character.NoDropItems is { } marks ? [.. marks.Select(id => replaced.TryGetValue(id, out var to) ? to : id)] : null,
        };
    }
}
