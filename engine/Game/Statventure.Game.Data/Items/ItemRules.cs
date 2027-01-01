using Statventure.Packs;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Data.Items;

/// <summary>
/// The item rules (GM3 step 12; Docs/Game/Arms.md, "ForgeRules and ItemRules, held to the oracle"): the old game's item
/// functions (old-game/scripts/app.js) as plain functions of the catalogue, the forge's rules and the hero's sheet with its
/// gear, held to the old game's own functions by the oracle (<c>item-rules</c>, <c>item-helpers</c>). This part: the item an
/// id names (<see cref="Get"/>, the old <c>getItem</c>, and <see cref="Unavailable"/>) and its <c>effect</c> list (GM3-P54).
/// The values (power, accuracy, crit, armour, the worn equipment's defence and the sheet's two seams) are in
/// <c>ItemRules.Values.cs</c>, the equip rules in <c>ItemRules.Equip.cs</c>, the labels and the details' rows in
/// <c>ItemRules.Texts.cs</c>. The old <c>itemsById</c> also held the catalogue weapons and armour (retired for forged pieces)
/// and the spells' archived tomes (GM7's): their ids are unavailable items here.
/// </summary>
public sealed partial class ItemRules
{
    readonly Dictionary<string, GameItem?> _cache = new(StringComparer.Ordinal);
    readonly Lock _lock = new();

    public ItemRules(ItemCatalogue catalogue, ForgeRules forge)
    {
        Catalogue = catalogue;
        Forge = forge;
    }

    /// <summary>The rules of the game's data: its items and its forge's tables.</summary>
    public static ItemRules Load(VirtualFileSystem data) => new(ItemCatalogue.Load(data), new ForgeRules(ForgeTables.Load(data)));

    /// <summary>
    /// The rules as the checks read the data (<see cref="ItemCatalogue.Read"/>, <see cref="ForgeTables.Read"/>: an entry that
    /// doesn't read as its kind passed over), or none when the forge's tables can't make rules (their own checks say why).
    /// </summary>
    public static ItemRules? Read(VirtualFileSystem data)
    {
        try
        {
            return new(ItemCatalogue.Read(data), new ForgeRules(ForgeTables.Read(data)));
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    public ItemCatalogue Catalogue { get; }
    public ForgeRules Forge { get; }

    /// <summary>
    /// The old <c>getItem</c> (3712–3715): the catalogue's artifact, key item, consumable or ingredient (a masterwork artifact's
    /// plain id its Level 80 copy), a masterwork artifact at a level (<c>&lt;base&gt;-lv&lt;N&gt;</c>, 1–200), then what the forge builds of a forged
    /// piece's, a rune's, a placeholder's or a masterwork template's id; none for any other id. An id the old forge threw on
    /// (<see cref="ForgeRulesException"/>: a maker with no part of that kind, a masterwork's parts in the wrong grammar) is none
    /// here too, an unavailable item where the old page stopped with an error (reported, step 12). So is one of a type the data hasn't (a
    /// staff whose file can't be read): a save that names it opens all the same.
    /// </summary>
    public GameItem? Get(string? id)
    {
        if (id is null)
            return null;
        lock (_lock)
            if (_cache.TryGetValue(id, out var cached))
                return cached;
        var item = Make(id);
        lock (_lock)
        {
            // The old forge's cache size (FE 624): a cost choice, kept as a bound.
            if (_cache.Count > 4000)
                _cache.Clear();
            _cache[id] = item;
        }
        return item;
    }

    /// <summary><see cref="Get"/>, or the old <c>unavailableItem</c> for an id that names nothing (what the pack shows, Q11).</summary>
    public GameItem GetOrUnavailable(string id) => Get(id) ?? Unavailable(id);

    /// <summary>
    /// A piece just forged as its id reads, which is what is bought, found or made; none when the forge can't make it or no rule can read
    /// its id. Only a mod's data does that (two mods with one code, a new type of staff, a part nobody makes), and it costs that piece alone.
    /// </summary>
    public GameItem? Forged(Func<ForgeSpec?> make)
    {
        try
        {
            return make() is { } spec ? Get(Forge.Encode(spec)) : null;
        }
        catch (ForgeRulesException)
        {
            return null;
        }
    }

    /// <summary>
    /// <paramref name="sheet"/> with its placeholders forged (<see cref="ForgeRules.ArmCharacter"/> at its own level, as the old <c>armEnemy</c>,
    /// combat.js 1387–1394): what an enemy wears as it comes into a battle; until then such gear has no power and no armour. The same sheet
    /// when it carries none, or when the forge can't make one, which only a mod's data does. (With GM8's classes and GM9's files: a vampire's
    /// parts, and the marks of what is never left behind, which follow the pieces.)
    /// </summary>
    public ActorSheet Armed(ActorSheet sheet, Func<double> random)
    {
        var (gear, worn) = (sheet.GearOrEmpty, sheet.GearOrEmpty.Equipment);
        try
        {
            var bearer = new ForgeBearer { Equipment = new(worn.PrimaryHand, worn.OffHand, worn.Armor), Inventory = gear.Items };
            var armed = Forge.ArmCharacter(bearer, sheet.Level, id => Get(id)?.Forge, random);
            return ReferenceEquals(armed, bearer) ? sheet : sheet with
            {
                Gear = gear with { Items = armed.Inventory!, Equipment = worn with { PrimaryHand = armed.Equipment!.PrimaryHand, OffHand = armed.Equipment.OffHand, Armor = armed.Equipment.Armor } },
            };
        }
        catch (ForgeRulesException)
        {
            return sheet;
        }
    }

    /// <summary>A beast's natural weapon at its bearer's level as an item (<see cref="ForgeRules.NaturalWeapon"/>; GM5 step A2), or none for a kind the data hasn't. Never carried.</summary>
    public GameItem? NaturalWeapon(string kind, double level) => Forge.NaturalWeapon(kind, level) is { } built ? FromForge(built) : null;

    GameItem? Make(string id)
    {
        if (Catalogue.Artifacts.TryGetValue(id, out var artifact))
        {
            var loaded = ArtifactLoading.Load(id, artifact);
            return FromArtifact(id, loaded, artifact.Levelled ? id : null, artifact.Levelled ? ItemNames.MasterworkArtifactBaseLevel : null);
        }
        if (Catalogue.KeyItems.TryGetValue(id, out var keyItem))
            return FromKeyItem(id, KeyItemLoading.Load(keyItem));
        if (Catalogue.Consumables.TryGetValue(id, out var consumable))
            return FromConsumable(id, consumable);
        if (Catalogue.Ingredients.TryGetValue(id, out var ingredient))
            return FromIngredient(id, ingredient);
        if (MasterworkArtifacts.ParseId(id) is var (baseId, level) && Catalogue.Artifacts.TryGetValue(baseId, out var baseArtifact) && baseArtifact.Levelled)
        {
            var levelled = MasterworkArtifacts.At(baseId, ArtifactLoading.Clean(baseArtifact), level);
            return FromArtifact(levelled.Id, levelled.Artifact, baseId, level);
        }
        if (ForgeRules.IsForgedId(id) || Forge.RuneOfItem(id) is not null || Forge.IsTemplateId(id) || Forge.MasterworkTemplateKey(id) is not null)
        {
            try
            {
                return Forge.Item(id) is { } built ? FromForge(built) : null;
            }
            catch (Exception e) when (e is ForgeRulesException or KeyNotFoundException)
            {
                return null;
            }
        }
        return null;
    }

    /// <summary>
    /// The old <c>unavailableItem</c> (3717–3733): an id the catalogue and the forge don't know, shown by what its id says: its
    /// category by its prefix (else armour), its name its id without the prefix and the last dash's part, dashes as spaces,
    /// the first letter a capital; type "Unavailable", common, "Load the item catalogue to reveal this item's details.".
    /// </summary>
    public static GameItem Unavailable(string id)
    {
        var category = id.StartsWith("weapon-", StringComparison.Ordinal) ? "weapon"
            : id.StartsWith("artifact-", StringComparison.Ordinal) ? "artifact"
            : id.StartsWith("consumable-", StringComparison.Ordinal) ? "consumable"
            : id.StartsWith("ingredient-", StringComparison.Ordinal) ? "ingredient"
            : "armor";
        var name = System.Text.RegularExpressions.Regex.Replace(id, "^(weapon|armor|artifact|consumable|ingredient)-", "", System.Text.RegularExpressions.RegexOptions.ECMAScript);
        name = System.Text.RegularExpressions.Regex.Replace(name, @"-[^-]+\z", "");
        name = name.Replace('-', ' ');
        // /^./ matches any first character but a line end (\n, \r, U+2028, U+2029).
        if (name.Length > 0 && !IsLineEnd(name[0]))
            name = EffectLabels.Capital(name);
        return Unavailable(id, category, name);
    }

    static bool IsLineEnd(char c) => c is '\n' or '\r' or (char)0x2028 or (char)0x2029;

    static GameItem Unavailable(string id, string category, string name)
    {
        return new GameItem
        {
            Id = id, Category = category, Name = name, Type = "Unavailable", Rarity = "common",
            Description = "Load the item catalogue to reveal this item's details.", Unavailable = true,
        };
    }

    static GameItem FromArtifact(string id, ItemArtifact artifact, string? baseId, int? level) => new()
    {
        Id = id, Category = "artifact", Type = "artifact", Name = artifact.Name, Rarity = artifact.Rarity, Description = artifact.Description,
        PriceSilver = artifact.PriceSilver, Effects = artifact.Effects, CatalogueAvailable = artifact.CatalogueAvailable, ShopAvailable = artifact.ShopAvailable,
        PlayerSellable = artifact.PlayerSellable, Droppable = artifact.Droppable, AutomaticDrop = artifact.AutomaticDrop,
        ShopOffer = artifact.ShopOffer is { } offer ? new ItemOffer(offer.RegionId, offer.SettlementId, offer.CostItemId, offer.CostQuantity) : null,
        ArtifactBaseId = baseId, ArtifactLevel = level, Artifact = artifact,
    };

    static GameItem FromKeyItem(string id, ItemKeyItem keyItem) => new()
    {
        Id = id, Category = "key-item", Type = "key-item", Name = keyItem.Name, Rarity = keyItem.Rarity, Description = keyItem.Description,
        PriceSilver = keyItem.PriceSilver, CatalogueAvailable = keyItem.CatalogueAvailable, ShopAvailable = false,
        PlayerSellable = keyItem.PlayerSellable, Droppable = keyItem.Droppable, AutomaticDrop = keyItem.AutomaticDrop, KeyItem = keyItem,
    };

    /// <summary>
    /// A consumable (combat.js 6357): sold in shops, and with none of the marks that would keep it out of the catalogue, from
    /// being sold or from dropping (<see cref="GameItem.Effects"/>, what is worn, stays empty: its own are
    /// <see cref="ItemConsumable.Effects"/>).
    /// </summary>
    static GameItem FromConsumable(string id, ItemConsumable consumable) => new()
    {
        Id = id, Category = "consumable", Type = "consumable", Name = consumable.Name, Rarity = consumable.Rarity, Description = consumable.Description,
        PriceSilver = consumable.PriceSilver, CatalogueAvailable = true, ShopAvailable = true, PlayerSellable = true, Droppable = true, AutomaticDrop = true,
        Consumable = consumable,
    };

    /// <summary>An ingredient (combat.js 6369): in the catalogue, not a shop's (<c>shopAvailable: false</c>; the Apothecary sells it), else unmarked.</summary>
    static GameItem FromIngredient(string id, ItemIngredient ingredient) => new()
    {
        Id = id, Category = "ingredient", Type = "ingredient", Name = ingredient.Name, Rarity = ingredient.Rarity, Description = ingredient.Description,
        PriceSilver = ingredient.PriceSilver, CatalogueAvailable = true, ShopAvailable = false, PlayerSellable = true, Droppable = true, AutomaticDrop = true,
        Ingredient = ingredient,
    };

    GameItem FromForge(ForgeItem built)
    {
        var (type, offer, soldAt) = built switch
        {
            ForgeWeaponItem w => (w.Type, w.ShopOffer, (string?)null),
            ForgeArmorItem a => (a.Type, a.ShopOffer, a.SoldAt),
            ForgeRuneItem r => (r.Type, null, null),
            ForgePlaceholderItem p => (p.Type, null, null),
            ForgeNaturalWeaponItem n => (n.Type, null, null),
            _ => ("", null, null),
        };
        return new GameItem
        {
            Id = built.Id, Category = built.Category, Type = type, Name = built.Name, Rarity = built.Rarity, Description = built.Description,
            PriceSilver = built.PriceSilver, Effects = EffectsOf(built), CatalogueAvailable = built.CatalogueAvailable, ShopAvailable = built.ShopAvailable,
            PlayerSellable = built.PlayerSellable, Droppable = built.Droppable, AutomaticDrop = built.AutomaticDrop,
            ShopOffer = offer is null ? null : new ItemOffer(offer.RegionId, offer.SettlementId, offer.CostItemId, offer.CostQuantity), SoldAt = soldAt,
            Forge = built,
        };
    }

    /// <summary>
    /// A built item's <c>effects</c> (GM3-P54; FE 641, 650, 728, 1072, 1512): its masterwork's effects (or its template's), then
    /// its own forge effects as <c>effect</c> v2 subtypes, a cost as <c>spell-cost-percent</c> and a power as
    /// <c>spell-power-percent</c>, with their element, categories and excluded element (FE's <c>casterItemEffects</c>, 690–699;
    /// a weapon's or armour's spell cost as <c>{ kind: "spell-cost-percent", amount, maxTier: null }</c>).
    /// </summary>
    public IReadOnlyList<Effect> EffectsOf(ForgeItem built)
    {
        var key = built.Masterwork ?? built.MasterworkTemplate;
        var masterwork = key is not null && Forge.Tables.Masterworks.TryGetValue(key, out var def) ? def.Effects : [];
        return [.. masterwork, .. built.OwnEffects.Select(ToEffect)];
    }

    /// <summary>A forge spell effect as the item's <c>effect</c> (FE 690–699).</summary>
    public static Effect ToEffect(ForgeCasterEffect effect) => effect.Stat == "cost"
        ? new SpellCostPercent
        {
            Amount = effect.Amount, Element = effect.Element ?? "", Categories = effect.Categories ?? [], ExcludeElement = effect.ExcludeElement ?? "",
        }
        : new SpellPowerPercent
        {
            Amount = effect.Amount, Element = effect.Element ?? "", Categories = effect.Categories ?? [], ExcludeElement = effect.ExcludeElement ?? "",
        };

    /// <summary>
    /// An item's <c>effect</c> as the forge's spell effect (<c>ForgeRules.spellEffectText</c> reads an item's effect so: its
    /// kind for the stat, FE 705), for <see cref="EffectLabelNames.SpellEffectText"/>.
    /// </summary>
    public static ForgeCasterEffect? ToCasterEffect(Effect effect) => effect switch
    {
        SpellCostPercent e => new ForgeCasterEffect
        {
            Stat = "cost", Amount = e.Amount, Element = e.Element.Length > 0 ? e.Element : null, Categories = e.Categories.Count > 0 ? e.Categories : null,
            ExcludeElement = e.ExcludeElement.Length > 0 ? e.ExcludeElement : null,
        },
        SpellPowerPercent e => new ForgeCasterEffect
        {
            Stat = "power", Amount = e.Amount, Element = e.Element.Length > 0 ? e.Element : null, Categories = e.Categories.Count > 0 ? e.Categories : null,
            ExcludeElement = e.ExcludeElement.Length > 0 ? e.ExcludeElement : null,
        },
        _ => null,
    };

    /// <summary>The forge's text of a spell cost or power effect (<see cref="EffectLabelNames.SpellEffectText"/>'s, GM3-P54).</summary>
    public static string SpellEffectText(Effect effect) =>
        ToCasterEffect(effect) is { } caster ? ForgeRules.SpellEffectText(caster) : throw new ArgumentException($"{effect.Type} isn't a spell cost or power effect", nameof(effect));
}
