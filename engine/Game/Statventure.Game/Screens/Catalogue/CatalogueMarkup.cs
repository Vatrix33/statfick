using System.Globalization;
using System.Text;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Inventory;

namespace Statventure.Game.Screens.Catalogue;

/// <summary>What a catalogue row's button does: forge a weapon type, an armour type or a masterwork, or add an item.</summary>
enum CatalogueAction
{
    ForgeWeapon,
    ForgeArmour,
    ForgeMasterwork,
    Add,
}

/// <summary>
/// A row of the catalogue: what its button does with its key (a weapon type, an armour type, a masterwork's key, an
/// item's id), and the item its picture shows (Q6, Q137: a forge row's fixed sample, a masterwork's own, the item).
/// </summary>
sealed record CatalogueRow(CatalogueAction Action, string Key, GameItem? Picture);

/// <summary>
/// Dev Mode's item catalogue as markup (GM3 step 17; Docs/Game/Arms.md, "The screens" and "How it works", step 17): the
/// old window <c>#item-picker</c> (<c>old-game/index.html</c> 438–462) with the intro GM3-P38 gives it and a sixth filter,
/// Runes (Q136), and the old <c>renderAvailableItems</c> (<c>old-game/scripts/app.js</c> 4295–4346) with Q5's additions:
/// the old "Forge: &lt;type&gt;" rows of the weapon types, then the armour types' (Q133), the masterworks and Exotics as
/// items (Q134), the catalogue's artifacts, consumables, key items and ingredients, then the runes (Q135). What the port adds to each row: a square
/// picture box at its start (Q6, about 44 px), a <c>surface</c> the row's item's view draws in (<see cref="IItemViews"/>).
/// </summary>
static class CatalogueMarkup
{
    /// <summary>The window's id (the old one's).</summary>
    public const string LayerId = "item-picker";

    /// <summary>The search field's id (the old one's).</summary>
    public const string SearchId = "item-catalogue-search";

    /// <summary>The list's id (the old one's).</summary>
    public const string ListId = "available-items-list";

    /// <summary>The category filters in their order, each one's <c>data-item-picker-filter</c>: the old five and Q136's runes.</summary>
    public static readonly IReadOnlyList<string> Filters = ["all", "weapon", "armor", "artifact", "consumable", "rune"];

    /// <summary>The window (<c>index.html</c> 438–462 with GM3-P38's intro and Q136's Runes filter).</summary>
    public const string Frame = """
        <div class="modal-layer" id="item-picker" hidden>
          <button class="modal-backdrop" type="button" data-close-modal="item-picker" aria-label="Close item catalogue"></button>
          <section class="spell-picker-dialog item-picker-dialog" role="dialog" aria-modal="true" aria-labelledby="item-picker-title">
            <header class="dialog-header compact-dialog-header">
              <div>
                <p class="eyebrow">ITEM CATALOGUE</p>
                <h2 id="item-picker-title">Add an <em>item</em></h2>
              </div>
              <button class="modal-close" type="button" data-close-modal="item-picker" aria-label="Close item catalogue">×</button>
            </header>
            <p class="picker-intro">Choose from every item in the game.</p>
            <label class="catalogue-search" for="item-catalogue-search">
              <span class="sr-only">Search items by name</span>
              <input id="item-catalogue-search" type="search" placeholder="Search items by name…" autocomplete="off" />
            </label>
            <div class="spell-filter item-picker-filter" role="group" aria-label="Filter available items by category">
              <button class="spell-filter-button is-active" type="button" data-item-picker-filter="all" aria-pressed="true">All</button>
              <button class="spell-filter-button" type="button" data-item-picker-filter="weapon" aria-pressed="false">Weapons</button>
              <button class="spell-filter-button" type="button" data-item-picker-filter="armor" aria-pressed="false">Armor</button>
              <button class="spell-filter-button" type="button" data-item-picker-filter="artifact" aria-pressed="false">Artifacts</button>
              <button class="spell-filter-button" type="button" data-item-picker-filter="consumable" aria-pressed="false">Consumables</button>
              <button class="spell-filter-button" type="button" data-item-picker-filter="rune" aria-pressed="false">Runes</button>
            </div>
            <div class="available-spells-list available-items-list" id="available-items-list"></div>
          </section>
        </div>
        """;

    /// <summary>A row's picture box (Q6), the port's.</summary>
    public const string View = "<surface class=\"item-catalogue-view\" aria-hidden=\"true\"></surface>";

    static string E(string? text) => InventoryMarkup.E(text);

    static string N(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The level the catalogue forges at: the hero's (the old forge rows', 4316), a masterwork's at most 100 while Limitless
    /// is off (Q5; Arms.md's decision 8: their drops above 100 are GM15's).
    /// </summary>
    public static int ForgeLevel(InventoryState state, bool masterwork) =>
        masterwork && !state.Context.Limitless ? Math.Min(state.Hero.Level, 100) : state.Hero.Level;

    /// <summary>
    /// The slots a forge row's piece goes in (Q133, Q134: by its kind alone, with no race's or strength's check, the
    /// manager's ruling of 2026-12-13): a two-handed weapon the primary hand, a one-handed one either hand, a shield the off
    /// hand, other armour the armour slot.
    /// </summary>
    static bool Fits(EquipmentSlot? slot, string category, int handed, bool shield) => slot switch
    {
        null => true,
        EquipmentSlot.PrimaryHand => category == "weapon",
        EquipmentSlot.OffHand => category == "weapon" ? handed == 1 : category == "armor" && shield,
        EquipmentSlot.Armor => category == "armor" && !shield,
        _ => false,
    };

    /// <summary>
    /// The old search term (4297): the field's value trimmed (<c>trim()</c>) and lower case (<c>toLocaleLowerCase()</c> in
    /// the old page's en-US: the invariant culture's for every name the game holds).
    /// </summary>
    public static string Term(string search) => JsValues.Trim(search).ToLowerInvariant();

    static bool Matches(string term, string name) => term.Length == 0 || name.ToLowerInvariant().Contains(term, StringComparison.Ordinal);

    /// <summary>
    /// The list (the old <c>renderAvailableItems</c> with Q5's additions): the rows of the filter (<c>all</c> or a
    /// category), of the slot the inventory was opened for (none: every slot) and of the search; none: the old empty state.
    /// The rows in order with what each does and shows (<see cref="CatalogueRow"/>); <paramref name="sample"/> gives a forge
    /// row's fixed sample and a masterwork's item (<see cref="CatalogueSamples"/>).
    /// </summary>
    public static (string Html, IReadOnlyList<CatalogueRow> Rows) List(InventoryState state, CatalogueSamples sample, string filter, EquipmentSlot? slot, string search)
    {
        var items = state.Items;
        var forge = items.Forge;
        var tables = forge.Tables;
        var term = Term(search);
        var limitless = state.Context.Limitless;
        var html = new StringBuilder();
        var rows = new List<CatalogueRow>();
        bool In(string category) => filter == "all" || filter == category;

        // The old forge rows (4305–4316): each weapon type at the hero's level, Melee or Ranged.
        var level = ForgeLevel(state, masterwork: false);
        if (In("weapon"))
            foreach (var type in forge.WeaponIds)
            {
                var weapon = tables.Weapons[type];
                if (!Matches(term, weapon.Name) || !Fits(slot, "weapon", weapon.Handed, false))
                    continue;
                ForgeRow(html, "Forge: " + weapon.Name, level, weapon.Ranged ? "Ranged" : "Melee", type, state.Locked);
                rows.Add(new CatalogueRow(CatalogueAction.ForgeWeapon, type, sample.Weapon(type, level)));
            }
        // Q133: each armour type as the weapons are, its category in the place of Melee or Ranged (the old itemTypeLabel's
        // words for an armour piece's type, which is its category: Heavy, Light, Clothing, Shield; 3735–3738).
        if (In("armor"))
            foreach (var type in forge.ArmorIds)
            {
                var armour = tables.Armors[type];
                if (!Matches(term, armour.Name) || !Fits(slot, "armor", 0, armour.Category == "shield"))
                    continue;
                ForgeRow(html, "Forge: " + armour.Name, level, ItemRules.ItemTypeLabel(armour.Category), type, state.Locked);
                rows.Add(new CatalogueRow(CatalogueAction.ForgeArmour, type, sample.Armour(type, level)));
            }
        // Q134: the masterworks and the Exotics in their order, each as an item (its name, its rarity's accent and tag, its
        // kind and the level it is forged at), shown by itself forged at that level with every draw 0.5 (Q137), with Forge.
        // The name is the masterwork's own, as the old templates name it (FE 1510–1514): a forged piece's name adds a word
        // its parts give, which the next forging may not.
        var masterworkLevel = ForgeLevel(state, masterwork: true);
        foreach (var (key, masterwork) in tables.Masterworks)
        {
            if (sample.Masterwork(key, masterworkLevel) is not { } item || !In(item.Category) || !Matches(term, masterwork.Name)
                || !Fits(slot, item.Category, item.Handed ?? 1, item.Forge is ForgeArmorItem { Forged.Category: "shield" }))
                continue;
            html.Append("<article class=\"available-spell available-item ").Append(InventoryMarkup.RarityClass(item, limitless)).Append("\">").Append(View)
                .Append("<div><strong>").Append(E(masterwork.Name)).Append("</strong><span>").Append(InventoryMarkup.RarityTag(item.Rarity)).Append(' ')
                .Append(E(ItemRules.ItemCategoryLabel(item.Category))).Append(" · ").Append(E(ItemRules.ItemKindLabel(item))).Append(" · Level ")
                .Append(N(item.ForgedSpec?.Level ?? masterworkLevel)).Append("</span></div>")
                .Append("<button class=\"available-spell-add\" type=\"button\" data-forge-masterwork=\"").Append(E(key)).Append('"').Append(state.Locked).Append(">Forge</button></article>");
            rows.Add(new CatalogueRow(CatalogueAction.ForgeMasterwork, key, item));
        }
        // The old item rows (4317–4322): the catalogue's items in its order, then Q135's runes, as the inventory words them (a
        // rune's kind, "Not sold by shops").
        var any = false;
        foreach (var item in CatalogueItems(items))
        {
            any = true;
            if ((!item.CatalogueAvailable && item.Category != "rune") || !In(item.Category)
                || (slot is { } s && !ItemRules.EquipSlots(item, state.Hero, state.Context).Contains(s)) || !Matches(term, item.Name))
                continue;
            html.Append("<article class=\"available-spell available-item ").Append(InventoryMarkup.RarityClass(item, limitless)).Append("\">").Append(View)
                .Append("<div><strong>").Append(E(item.Name)).Append("</strong><span>").Append(InventoryMarkup.RarityTag(item.Rarity)).Append(' ')
                .Append(E(ItemRules.ItemCategoryLabel(item.Category))).Append(" · ").Append(E(ItemRules.ItemKindLabel(item))).Append(" · ")
                .Append(E(!item.ShopAvailable ? "Not sold by shops" : items.PurchasePriceLabel(item))).Append("</span></div>")
                .Append("<button class=\"available-spell-add\" type=\"button\" data-item-id=\"").Append(E(item.Id)).Append('"').Append(state.Locked).Append(">Add</button></article>");
            rows.Add(new CatalogueRow(CatalogueAction.Add, item.Id, item));
        }
        if (rows.Count == 0)
        {
            var message = term.Length > 0 ? "No available items match \"" + E(JsValues.Trim(search)) + "\"."
                : any || forge.WeaponIds.Count > 0 ? "No items match the selected slot or category."
                : "No items loaded from the item catalogue.";
            return ("<div class=\"spell-list-empty\"><span aria-hidden=\"true\">…</span><p>" + message + "</p></div>", []);
        }
        return (html.ToString(), rows);
    }

    /// <summary>A forge row (4316; Q133 for armour): "Forge: &lt;type&gt;", "Random parts and materials · Level N · &lt;kind&gt;", Forge.</summary>
    static void ForgeRow(StringBuilder html, string title, int level, string kind, string type, string locked) =>
        html.Append("<article class=\"available-spell available-item forged-catalogue-entry\">").Append(View)
            .Append("<div><strong>").Append(E(title)).Append("</strong><span>Random parts and materials · Level ").Append(N(level)).Append(" · ").Append(kind)
            .Append("</span></div><button class=\"available-spell-add\" type=\"button\" data-forge-type=\"").Append(E(type)).Append('"').Append(locked).Append(">Forge</button></article>");

    /// <summary>The catalogue's items in the old order (<c>rebuildItems</c>, 3587): its artifacts, consumables, key items and ingredients, then the runes as items (Q135).</summary>
    public static IEnumerable<GameItem> CatalogueItems(ItemRules items)
    {
        var catalogue = items.Catalogue;
        foreach (var id in catalogue.Artifacts.Keys.Concat(catalogue.Consumables.Keys).Concat(catalogue.KeyItems.Keys).Concat(catalogue.Ingredients.Keys))
            if (items.Get(id) is { } item)
                yield return item;
        foreach (var rune in items.Forge.RuneIds)
            if (items.Forge.RuneItemId(rune) is { } id && items.Get(id) is { } item)
                yield return item;
    }
}

/// <summary>
/// The forge rows' pictures and the masterworks' rows (Q137, the user's of 2026-12-13): a sample of each type, made as the
/// old masterwork templates are made (every draw 0.5; FE's <c>buildMasterworkTemplate</c>, 1510–1514) at the level the row
/// forges at, the same every time; a masterwork's row shows itself, made the same way. Kept by key and level.
/// </summary>
sealed class CatalogueSamples(ItemRules items)
{
    readonly Dictionary<(char Kind, string Key, int Level), GameItem?> _made = [];

    static double Half() => 0.5;

    GameItem? Made(char kind, string key, int level, Func<ForgeSpec?> make)
    {
        if (!_made.TryGetValue((kind, key, level), out var item))
            _made[(kind, key, level)] = item = make() is { } spec ? items.Get(items.Forge.Encode(spec)) : null;
        return item;
    }

    /// <summary>A weapon type's sample: the old forge row's options with every draw 0.5.</summary>
    public GameItem? Weapon(string type, int level) =>
        Made('w', type, level, () => items.Forge.Generate(new ForgeWeaponOptions { Type = type, Level = level, Source = "loot", RuneFillChance = 0.3 }, Half));

    /// <summary>An armour type's sample, as the weapons'.</summary>
    public GameItem? Armour(string type, int level) =>
        Made('a', type, level, () => items.Forge.GenerateArmor(new ForgeArmorOptions { Type = type, Level = level, Source = "loot", RuneFillChance = 0.3 }, Half));

    /// <summary>A masterwork forged at <paramref name="level"/> with every draw 0.5 (none for a key the forge doesn't know).</summary>
    public GameItem? Masterwork(string key, int level) => Made('m', key, level, () => items.Forge.GenerateMasterwork(key, level, Half));
}
