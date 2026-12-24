using System.Text;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Battle;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Inventory;

/// <summary>
/// What the inventory needs to write its markup (the item rules, the hero, the sheet's context with the items' totals,
/// whether Dev Mode is on, whether a battle is fought: then nothing is put on, added or drunk, GM5-11).
/// </summary>
sealed record InventoryState(ItemRules Items, ActorSheet Hero, SheetContext Context, bool DevMode, bool InBattle = false)
{
    /// <summary>A button that would change what is worn or carried: grey during a battle, its tooltip saying so.</summary>
    public string Locked => InBattle ? $" disabled title=\"{BattleTexts.Locked}\"" : "";

    /// <summary>What drinking a potion here and now does for the hero, or why it does nothing.</summary>
    public PotionRules Potions { get; } = new(Items, Context);

    /// <summary>What changes prices for the hero: the details say what a sale really pays, in a shop and outside (GM6-29).</summary>
    public TradeBonuses Bonuses { get; init; } = new TradeRules(Items).BonusesOf([Hero]);

    /// <summary>An artifact is called one once in a shop, not by its category and its type both (GM6-32).</summary>
    public bool ArtifactBadgeOnce { get; init; }

    /// <summary>A settlement's name by its region's id and its own, for a piece only one sells; none known: the piece's details name no place.</summary>
    public Func<string, string, string?>? SettlementName { get; init; }

    /// <summary>What a shop asks for a piece, in words.</summary>
    public string ShopPrice(GameItem item) => new TradeRules(Items).PriceLabelOf(item, Bonuses);

    /// <summary>What a shop pays for a piece, in words.</summary>
    public string SellPrice(GameItem item) => ShopRules.FormatPrice(TradeRules.SalePriceOf(item, Bonuses));
}

/// <summary>
/// The inventory's window and the item details as markup (GM3 step 15; Docs/Game/Arms.md, "The screens"): the old
/// window's markup and classes (<c>old-game/index.html</c> 394–436) without its source line (GM3-P38), and the old
/// functions that write the rows and the details (<c>old-game/scripts/app.js</c> 4247–4292, 4349–4550), each written as
/// the old one writes it, its texts from the item rules (GM3 step 12). What the port adds: a square picture box at the
/// start of each row (Q6) and the details' picture boxes in the old art's places and sizes (a <c>surface</c> the item's
/// view draws in, <see cref="IItemViews"/>); an unavailable item's details say Q11's text.
/// </summary>
static class InventoryMarkup
{
    /// <summary>The window's id (the old one's).</summary>
    public const string LayerId = "inventory-modal";

    /// <summary>The window's status line's id (the old one's).</summary>
    public const string StatusId = "inventory-status";

    /// <summary>
    /// The old <c>setInventoryStatus</c> (4169–4172), the line's one writer (the window's own messages and the sheet's equip
    /// messages, GM3 step 16): the message, the line's class with its state (<c>success</c>, <c>error</c> or none).
    /// </summary>
    public static void SetStatus(UiElement status, string message, string state = "")
    {
        status.TextContent = message;
        status.ClassName = "spellbook-status" + (state.Length > 0 ? " is-" + state : "");
    }

    /// <summary>The category filters in the old order: each one's <c>data-item-filter</c>.</summary>
    public static readonly IReadOnlyList<string> Filters = ["all", "weapon", "armor", "artifact", "consumable", "ingredient", "rune"];

    /// <summary>What an unavailable item's details say (Q11).</summary>
    public const string UnavailableText = "This item's data isn't loaded: a mod that adds it may be switched off.";

    /// <summary>The window (<c>index.html</c> 394–436 without the source line, GM3-P38).</summary>
    public const string Frame = """
        <div class="modal-layer" id="inventory-modal" hidden>
          <button class="modal-backdrop" type="button" data-close-modal="inventory-modal" aria-label="Close inventory"></button>
          <section class="spellbook-dialog inventory-dialog" role="dialog" aria-modal="true" aria-labelledby="inventory-title">
            <header class="dialog-header">
              <div>
                <p class="eyebrow">FIELD INVENTORY</p>
                <h2 id="inventory-title">Your <em>inventory</em></h2>
              </div>
              <div class="inventory-count" aria-live="polite"><span id="inventory-count">0</span> items</div>
              <button class="modal-close" type="button" data-close-modal="inventory-modal" aria-label="Close inventory">×</button>
            </header>
            <div class="spellbook-content inventory-content">
              <section class="known-spells-panel owned-items-panel" aria-labelledby="owned-items-title">
                <div class="spell-list-heading">
                  <div><p class="eyebrow">OWNED ITEMS</p><h3 id="owned-items-title">Your <em>belongings</em></h3></div>
                  <button class="add-spell-button" id="item-add-button" type="button" aria-label="Add an item" data-dev-only>+</button>
                </div>
                <div class="spell-filter" role="group" aria-label="Filter owned items by category">
                  <button class="spell-filter-button is-active" type="button" data-item-filter="all" aria-pressed="true">All</button>
                  <button class="spell-filter-button" type="button" data-item-filter="weapon" aria-pressed="false">Weapons</button>
                  <button class="spell-filter-button" type="button" data-item-filter="armor" aria-pressed="false">Armor</button>
                  <button class="spell-filter-button" type="button" data-item-filter="artifact" aria-pressed="false">Artifacts</button>
                  <button class="spell-filter-button" type="button" data-item-filter="consumable" aria-pressed="false">Consumables</button>
                  <button class="spell-filter-button" type="button" data-item-filter="ingredient" aria-pressed="false">Ingredients</button>
                  <button class="spell-filter-button" type="button" data-item-filter="rune" aria-pressed="false">Runes</button>
                </div>
                <div class="known-spells-list owned-items-list" id="owned-items-list"></div>
                <p class="spellbook-status" id="inventory-status" aria-live="polite"></p>
              </section>
              <aside class="spell-detail-panel item-detail-panel" id="item-detail-panel" aria-live="polite">
                <div class="spell-detail-empty"><span aria-hidden="true">◫</span><p>Select an item to reveal its details.</p></div>
              </aside>
            </div>
          </section>
        </div>
        """;

    /// <summary>The details pane before an item is shown (<c>index.html</c> 432–434).</summary>
    public const string DetailsEmpty = """<div class="spell-detail-empty"><span aria-hidden="true">◫</span><p>Select an item to reveal its details.</p></div>""";

    /// <summary>The old <c>escapeHtml</c> (2446–2448): <c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c> and <c>"</c>.</summary>
    public static string E(string? text) =>
        (text ?? "").Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal).Replace("\"", "&quot;", StringComparison.Ordinal);

    static string N(double value) => JsValues.ToJsString(value);

    // ---------- The rows (renderOwnedItems, 4247–4292) ----------

    /// <summary>The old <c>itemRarityClass</c> (3782–3784): <c>item-rarity-&lt;rarity&gt;</c>, with <c>needs-limitless</c> above Level 100 while Limitless is off.</summary>
    public static string RarityClass(GameItem item, bool limitless) =>
        $"item-rarity-{(item.Rarity is { Length: > 0 } rarity ? rarity : "common")}{(ItemRules.NeedsLimitless(item, limitless) ? " needs-limitless" : "")}";

    /// <summary>The old <c>itemRarityTag</c> (3772–3775).</summary>
    public static string RarityTag(string? rarity)
    {
        var value = rarity is { Length: > 0 } ? rarity : "common";
        return $"<span class=\"rarity-tag rarity-{E(value)}\">{E(ItemRules.ItemRarityLabel(value))}</span>";
    }

    /// <summary>The old <c>limitlessNote</c> (3766).</summary>
    public static string LimitlessNote(GameItem item, bool limitless) =>
        ItemRules.LimitlessNote(item, limitless) is { } note ? $"<span class=\"needs-limitless-note\">{note}</span>" : "";

    /// <summary>
    /// A row (4268–4276): the picture box (Q6, the port's), the name and the copies, the rarity tag, category, kind and a
    /// forged piece's level, "Level N required", ★/☆, and the equip buttons (none for an unavailable item).
    /// </summary>
    public static string Row(GameItem item, int quantity, bool favourite, EquipmentSlot? slotFilter, InventoryState state)
    {
        var limitless = state.Context.Limitless;
        var name = item.Name;
        var builder = new StringBuilder();
        builder.Append("<article class=\"spell-entry inventory-entry ").Append(RarityClass(item, limitless)).Append("\" data-item-id=\"").Append(E(item.Id)).Append("\">");
        builder.Append("<surface class=\"item-row-view\" aria-hidden=\"true\"></surface>");
        builder.Append("<button class=\"spell-select-button item-select-button\" type=\"button\">");
        builder.Append("<span class=\"spell-entry-name\"><span>").Append(E(name)).Append("</span><span class=\"item-quantity\" aria-label=\"Quantity ")
            .Append(quantity).Append("\">×").Append(quantity).Append("</span></span>");
        builder.Append("<span class=\"spell-entry-meta item-entry-meta\">").Append(RarityTag(item.Rarity)).Append("<span>").Append(E(ItemRules.ItemCategoryLabel(item.Category)))
            .Append("</span><span>· ").Append(E(ItemRules.ItemKindLabel(item))).Append("</span>");
        if (item.ForgedSpec is { } spec)
            builder.Append("<span>· Lv ").Append(spec.Level).Append("</span>");
        builder.Append(LimitlessNote(item, limitless)).Append("</span>");
        builder.Append("</button>");
        builder.Append("<div class=\"item-equip-actions\"><button class=\"item-favorite-button").Append(favourite ? " is-favorite" : "")
            .Append("\" type=\"button\" data-favorite-item=\"").Append(E(item.Id)).Append("\" aria-pressed=\"").Append(favourite ? "true" : "false")
            .Append("\" aria-label=\"").Append(E((favourite ? "Remove from favorites: " : "Favorite: ") + name))
            .Append("\" title=\"").Append(E((favourite ? "Unfavorite all copies of " : "Favorite all copies of ") + name))
            .Append("\"><span aria-hidden=\"true\">").Append(favourite ? "★" : "☆").Append("</span></button>");
        if (!item.Unavailable)
            builder.Append(Actions(item, slotFilter, state));
        builder.Append("</div></article>");
        return builder.ToString();
    }

    /// <summary>
    /// The old <c>ownedItemActions</c> (4220–4231): "Use" for a potion that is drunk outside a battle; for equipment a button for
    /// each slot the item goes in (only the slot filtered for), disabled where the rule says no, and all of them during a battle.
    /// </summary>
    public static string Actions(GameItem item, EquipmentSlot? slotFilter, InventoryState state)
    {
        if (PotionRules.DrunkOutside(item))
            return Use(item, state);
        var slots = ItemRules.EquipSlots(item, state.Hero, state.Context).Where(slot => slotFilter is null || slot == slotFilter);
        return string.Concat(slots.Select(slot =>
            $"<button class=\"spell-use-button item-equip-button\" type=\"button\" data-item-id=\"{E(item.Id)}\" data-equip-slot=\"{EquipmentSlots.Key(slot)}\"" +
            $"{(state.InBattle ? state.Locked : state.Items.CanEquip(item, slot, state.Hero, state.Context) ? "" : " disabled")}>{E(ItemRules.EquipButtonLabel(slot))}</button>"));
    }

    /// <summary>
    /// "Use" (GM6 step B5): the hero drinks the potion. When that would do nothing it looks off, and its tooltip says why: the rules'
    /// sentence without its full stop, as the old one's. It can be pressed all the same and then says it aloud (GM6-62; the
    /// cauldron's way, GM6-47); only a battle turns it off (GM6-59). (Before it stood the list of who drinks,
    /// <c>item-use-target</c>, when there were companions: GM11.)
    /// </summary>
    static string Use(GameItem item, InventoryState state)
    {
        var why = state.Potions.WhyNot(item.Id, companion: null, state.Hero, companions: [])?.Message.TrimEnd('.');
        return $"<button class=\"spell-use-button item-use-button\" type=\"button\" data-use-item=\"{E(item.Id)}\"" +
            $"{(state.InBattle ? state.Locked : why is null ? $" title=\"{UseNow}\"" : $" title=\"{E(why)}\" aria-disabled=\"true\"")}>Use</button>";
    }

    /// <summary>The tooltip of a potion that can be drunk now.</summary>
    const string UseNow = "Use it now, outside battle";

    /// <summary>
    /// The list as the old <c>renderOwnedItems</c> writes it (4247–4266): the pack's items grouped in the order they first
    /// come, each with its copies, those of the filter (all, or a category) and of the slot the window was opened for (the
    /// items that go in it), as rows; none: the empty state. With the items shown, in the rows' order.
    /// </summary>
    public static (string Html, IReadOnlyList<GameItem> Shown) List(InventoryState state, string filter, EquipmentSlot? slot)
    {
        var gear = state.Hero.GearOrEmpty;
        var groups = new List<(GameItem Item, int Quantity)>();
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var id in gear.Items)
        {
            if (index.TryGetValue(id, out var at))
            {
                groups[at] = (groups[at].Item, groups[at].Quantity + 1);
                continue;
            }
            index[id] = groups.Count;
            groups.Add((state.Items.GetOrUnavailable(id), 1));
        }
        var visible = groups.Where(g => (filter == "all" || g.Item.Category == filter)
            && (slot is not { } s || ItemRules.EquipSlots(g.Item, state.Hero, state.Context).Contains(s))).ToList();
        if (visible.Count == 0)
            return (Empty(slot, groups.Count > 0, filter, state.DevMode), []);
        return (string.Concat(visible.Select(g => Row(g.Item, g.Quantity, gear.Favourites.Contains(g.Item.Id), slot, state))), [.. visible.Select(g => g.Item)]);
    }

    /// <summary>The list's empty state (4259–4266): for a slot, a category, Dev Mode's or the player's first words.</summary>
    public static string Empty(EquipmentSlot? slotFilter, bool owned, string filter, bool devMode)
    {
        var message = slotFilter is { } slot ? $"No items owned for the {EquipmentSlots.Label(slot).ToLowerInvariant()} slot."
            : owned && filter != "all" ? $"No {filter} items owned."
            : devMode ? "No items owned yet.<br />Use + to add one from the catalogue."
            : "No items owned yet. Visit a Blacksmith or General Store to buy equipment and supplies.";
        return $"<div class=\"spell-list-empty\"><span aria-hidden=\"true\">◫</span><p>{message}</p></div>";
    }

    // ---------- The details (itemDetailMarkup, 4490–4537) ----------

    /// <summary>
    /// The old <c>itemDetailMarkup</c>: a forged piece's, a rune's, an ingredient's, a consumable's, a key item's, an unavailable
    /// item's (Q11's text), or an artifact's, a weapon's or armour's.
    /// </summary>
    public static string Details(GameItem item, InventoryState state)
    {
        if (item.Unavailable)
            return "<div class=\"spell-detail item-detail item-rarity-common\"><div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">ITEM DETAIL</p><h3>" + E(item.Name) +
                "</h3></div><span class=\"spell-detail-symbol\" aria-hidden=\"true\">◫</span></div><div class=\"spell-description\"><p>" + E(UnavailableText) + "</p></div></div>";
        if (item.IsForged)
            return Forged(item, state);
        if (item.Category == "rune" && item.Forge is ForgeRuneItem rune)
            return Rune(item, rune, state);
        if (item.Ingredient is not null)
            return Ingredient(item, state);
        if (item.Consumable is { } consumable)
            return Consumable(item, consumable, state);
        var limitless = state.Context.Limitless;
        if (item.Category == "key-item")
            return "<div class=\"spell-detail item-detail " + RarityClass(item, limitless) + "\">" +
                "<div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">ITEM DETAIL</p><h3>" + E(item.Name) + "</h3></div><span class=\"spell-detail-symbol\" aria-hidden=\"true\">◆</span></div>" +
                "<div class=\"spell-badges\">" + RarityTag(item.Rarity) + "<span>Key Item</span></div>" +
                ArtBox("key-item-art", "is-goods") +
                "<div class=\"spell-detail-cost\"><span>Availability</span><strong>Not sold by shops</strong></div>" +
                "<div class=\"spell-description\"><p>" + E(item.Description) + "</p></div>" +
                "</div>";
        return Plain(item, state);
    }

    /// <summary>
    /// The old <c>ingredientDetailMarkup</c> (4465–4488; its lines for an Alchemist and an Assimilator are GM8's): its prices, its
    /// description and where it is found.
    /// </summary>
    static string Ingredient(GameItem item, InventoryState state) =>
        "<div class=\"spell-detail item-detail " + RarityClass(item, state.Context.Limitless) + "\">" +
        "<div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">INGREDIENT</p><h3>" + E(item.Name) + "</h3></div></div>" +
        "<div class=\"spell-badges\">" + RarityTag(item.Rarity) + "<span>Ingredient</span></div>" +
        Cost("Apothecary price", state.ShopPrice(item)) + Cost("Sell price", state.SellPrice(item)) +
        "<div class=\"spell-description\"><p>" + E(item.Description) + "</p>" + (IngredientSources.Text(item.Id) is { } found ? "<p>" + E(found) + "</p>" : "") + "</div></div>";

    /// <summary>The old details of a consumable (4495–4510): what it is, how it is used, its prices and its description.</summary>
    static string Consumable(GameItem item, ItemConsumable consumable, InventoryState state)
    {
        var kind = ItemRules.ConsumableKind(consumable);
        return "<div class=\"spell-detail item-detail " + RarityClass(item, state.Context.Limitless) + "\">" +
            "<div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">" + kind.ToUpperInvariant() + "</p><h3>" + E(item.Name) + "</h3></div></div>" +
            "<div class=\"spell-badges\">" + RarityTag(item.Rarity) + "<span>" + kind + "</span></div>" +
            "<p>" + ItemRules.ConsumableUsage(consumable) + "</p>" +
            Cost("Shop price", state.ShopPrice(item)) + Cost("Sell price", state.SellPrice(item)) +
            "<div class=\"spell-description\"><p>" + E(item.Description) + "</p></div></div>";
    }

    static string Cost(string label, string price) =>
        "<div class=\"spell-detail-cost\"><span>" + label + "</span><strong>" + E(price) + "</strong></div>";

    /// <summary>A picture box in the old art's place (<c>.forged-art</c>, its dark ground and the rarity's glow) with the item's view in it.</summary>
    static string ArtBox(string boxClass, string viewClass) =>
        $"<div class=\"forged-art{(boxClass.Length > 0 ? " " + boxClass : "")}\" aria-hidden=\"true\"><surface class=\"item-art-view {viewClass}\"></surface></div>";

    /// <summary>The view's shape in the details (the old <c>ForgeArt.weapon</c>'s, 539–551 and 778–783): a bow upright, armour standing, any other weapon lying.</summary>
    public static string ForgedViewClass(GameItem item, ForgeRules forge)
    {
        if (item.Forge is ForgeArmorItem)
            return "is-armour";
        var spec = item.ForgedSpec!;
        // layoutOf: a masterwork's own layout (none of them a bow's) or its type's; the bows' family stands upright.
        var masterworkLayout = spec.Masterwork is { } key && MasterworkLayouts.Contains(key);
        return !masterworkLayout && BowTypes.Contains(spec.Type) ? "is-upright" : "is-lying";
    }

    // forge-art.js 429–433 (LAYOUT's "bow" family) and 440–454 (MASTERWORK_LAYOUT's keys).
    static readonly HashSet<string> BowTypes = new(StringComparer.Ordinal) { "shortbow", "longbow", "warbow", "ballistabow", "compoundbow" };
    static readonly HashSet<string> MasterworkLayouts = new(StringComparer.Ordinal)
        { "stunted-sword", "bloody-mary", "anvil-hammer", "quasar-jet", "plasma-blade", "tidepiercer", "winged-hussar" };

    /// <summary>The old <c>forgedLogo</c> (4355–4357): the maker's mark (<see cref="MakerMarks.Logo"/>) named by the maker's name.</summary>
    public static string Logo(ForgeRules forge, string makerId, string className) =>
        MakerMarks.Logo(makerId, forge.Tables.Makers.TryGetValue(makerId, out var maker) ? maker.Name : null, className);

    /// <summary>The old <c>forgedDetailMarkup</c> (4440–4454).</summary>
    static string Forged(GameItem item, InventoryState state)
    {
        var forge = state.Items.Forge;
        var limitless = state.Context.Limitless;
        var spec = item.ForgedSpec!;
        var (typeName, makerId, caster, armour) = item.Forge switch
        {
            ForgeWeaponItem { Forged: { } w } => (w.TypeName, w.Maker, w.Caster is not null, false),
            ForgeArmorItem { Forged: { } a } => (a.TypeName, a.Maker, false, true),
            _ => throw new InvalidOperationException($"{item.Id} isn't a forged piece"),
        };
        var eyebrow = !string.IsNullOrEmpty(spec.Masterwork) ? (item.Rarity == "exotic" ? "EXOTIC " : "MASTERWORK ") + E(typeName.ToUpperInvariant())
            : caster ? "FORGED " + E(typeName.ToUpperInvariant())
            : armour ? "FORGED ARMOR" : "FORGED WEAPON";
        var maker = forge.Tables.Makers.TryGetValue(makerId, out var found) ? found : null;
        var rows = state.Items.ForgedItemStats(item, state.Hero, state.Context);
        var builder = new StringBuilder();
        builder.Append("<div class=\"spell-detail item-detail forged-detail ").Append(RarityClass(item, limitless)).Append("\">");
        builder.Append("<div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">").Append(eyebrow).Append(" · LEVEL ").Append(spec.Level)
            .Append("</p><h3>").Append(E(item.Name)).Append("</h3></div></div>");
        builder.Append("<div class=\"forged-maker\">").Append(Logo(forge, makerId, "forged-maker-logo")).Append("<div><span>Manufacturer</span><strong>")
            .Append(E(maker?.Name ?? "undefined")).Append("</strong><small>").Append(E(maker?.Motto ?? "undefined")).Append("</small></div></div>");
        builder.Append(ArtBox("", ForgedViewClass(item, forge)));
        builder.Append("<div class=\"spell-badges\">").Append(RarityTag(item.Rarity)).Append("<span>").Append(armour ? "Armor" : "Weapon").Append("</span><span>")
            .Append(E(typeName)).Append("</span>");
        if (!caster)
            builder.Append("<span>").Append(E(ItemRules.ItemTypeLabel(item.Type))).Append("</span>");
        builder.Append("</div>").Append(LimitlessNote(item, limitless));
        builder.Append("<div class=\"spell-detail-cost\"><span>").Append(item.ShopAvailable ? "Shop price" : "Shop availability").Append("</span><strong>")
            .Append(E(state.Items.ForgedAvailability(item, state.SettlementName, state.ShopPrice(item)))).Append("</strong></div>");
        builder.Append("<div class=\"spell-detail-cost\"><span>Sell price</span><strong>").Append(E(state.SellPrice(item))).Append("</strong></div>");
        builder.Append(StatList(rows));
        builder.Append("<h4 class=\"forged-section-title\">Parts</h4>").Append(Parts(spec, makerId, forge));
        if (!caster)
            builder.Append("<h4 class=\"forged-section-title\">Runes</h4>").Append(Runes(spec, armour, forge));
        builder.Append("<div class=\"spell-description\"><p>").Append(E(item.Description)).Append("</p></div>");
        builder.Append("</div>");
        return builder.ToString();
    }

    static string StatList(IEnumerable<ItemStatRow> rows) =>
        "<dl class=\"spell-stat-details item-stat-details\">" +
        string.Concat(rows.Select(row => "<div><dt" + (row.Title is { Length: > 0 } title ? " title=\"" + E(title) + "\"" : "") + ">" + E(row.Label) + "</dt><dd>" + E(row.Value) + "</dd></div>")) +
        "</dl>";

    /// <summary>The old <c>forgedPartClass</c> (4366–4368): a rarity's, or a jewel's, gem's or ink's element.</summary>
    public static string PartClass(ForgePartText part) =>
        part.Rarity is { Length: > 0 } rarity ? "rarity-" + rarity : "spell-element-" + (part.Element is { Length: > 0 } element ? element : "basic") + " forged-part-elemental";

    /// <summary>The old <c>forgedPartsMarkup</c> (4370–4380) and <c>forgedMatchingMarkup</c> (4382–4389).</summary>
    public static string Parts(ForgeSpec spec, string makerId, ForgeRules forge)
    {
        var builder = new StringBuilder("<span class=\"forged-parts\">");
        for (var index = 0; index < spec.Parts.Count; index++)
        {
            if (spec.Parts[index] is not { } part || forge.DescribePart(spec, index) is not { } info)
                continue;
            builder.Append("<span class=\"forged-part ").Append(PartClass(info)).Append("\">").Append(Logo(forge, part.Maker, "forged-part-logo"))
                .Append("<span class=\"forged-part-text\"><span class=\"forged-part-role\">").Append(E(info.Shape)).Append(info.Main ? " · main part" : "").Append("</span>")
                .Append("<strong>").Append(E(info.Material)).Append("</strong><small>").Append(E(info.Maker)).Append("</small>")
                .Append("<em>").Append(E(info.Effects is { Length: > 0 } effects ? effects : "No effect")).Append("</em></span></span>");
        }
        var bonus = forge.MatchingBonusText(spec);
        if (bonus.Length > 0 && forge.MatchingMaker(spec) is { } matching)
        {
            var name = forge.Tables.Makers.TryGetValue(matching, out var maker) ? maker.Name : "undefined";
            builder.Append("<span class=\"forged-part forged-part-matching ").Append(forge.DescribePart(spec, 0) is { } first ? PartClass(first) : "spell-element-basic forged-part-elemental")
                .Append("\">").Append(Logo(forge, makerId, "forged-part-logo"))
                .Append("<span class=\"forged-part-text\"><span class=\"forged-part-role\">").Append(!string.IsNullOrEmpty(spec.Masterwork) ? "Flawless" : "Matching").Append(" bonus</span>")
                .Append("<strong>Every part by ").Append(E(name)).Append("</strong><em>").Append(E(bonus)).Append("</em></span></span>");
        }
        return builder.Append("</span>").ToString();
    }

    /// <summary>The old <c>runeIcon</c> (4349–4353).</summary>
    public static string RuneIcon(bool filled = true) => filled
        ? "<svg class=\"rune-icon is-filled\" viewBox=\"0 0 16 16\" aria-hidden=\"true\"><path d=\"M8 1.6 L14.4 8 L8 14.4 L1.6 8Z\" fill=\"#203a5e\" stroke=\"#9fd0ff\" stroke-width=\"1.1\"/><path d=\"M8 4.2 V11.8 M8 7 L5.6 4.6 M8 7 L10.4 4.6\" stroke=\"#dff0ff\" stroke-width=\"1.3\" fill=\"none\" stroke-linecap=\"round\"/></svg>"
        : "<svg class=\"rune-icon\" viewBox=\"0 0 16 16\" aria-hidden=\"true\"><path d=\"M8 1.6 L14.4 8 L8 14.4 L1.6 8Z\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.2\" stroke-dasharray=\"2 1.4\"/></svg>";

    /// <summary>The old <c>forgedRunesMarkup</c> (4391–4403): a masterwork's fixed runes, then each slot, filled or empty.</summary>
    public static string Runes(ForgeSpec spec, bool armour, ForgeRules forge)
    {
        string Text(string rune) => armour ? forge.ArmorRuneText(rune) : forge.RuneText(rune);
        var fixedRunes = !string.IsNullOrEmpty(spec.Masterwork) && forge.Tables.Masterworks.TryGetValue(spec.Masterwork, out var masterwork) ? masterwork.FixedRunes : [];
        var fixedMarkup = string.Concat(fixedRunes.Select(rune =>
            "<span class=\"forged-rune is-fixed rarity-" + forge.Tables.Runes[rune].Rarity + "\"><span class=\"forged-rune-glyph\" aria-hidden=\"true\">" + RuneIcon() +
            "</span><span class=\"forged-part-text\"><strong>" + E(forge.Tables.Runes[rune].Name) + " · fixed</strong><em>" + E(Text(rune)) +
            " · part of the masterwork, cannot be removed</em></span></span>"));
        if (spec.Slots <= 0)
            return fixedMarkup.Length > 0 ? "<span class=\"forged-runes\">" + fixedMarkup + "</span>" : "<span class=\"forged-runes-none\">No rune slots</span>";
        var builder = new StringBuilder("<span class=\"forged-runes\">").Append(fixedMarkup);
        for (var index = 0; index < spec.Slots; index++)
        {
            var rune = index < spec.Runes.Count ? spec.Runes[index] : null;
            builder.Append(rune is { Length: > 0 }
                ? "<span class=\"forged-rune rarity-" + forge.Tables.Runes[rune].Rarity + "\"><span class=\"forged-rune-glyph\" aria-hidden=\"true\">" + RuneIcon() +
                  "</span><span class=\"forged-part-text\"><strong>" + E(forge.Tables.Runes[rune].Name) + "</strong><em>" + E(Text(rune)) + "</em></span></span>"
                : "<span class=\"forged-rune is-empty\"><span class=\"forged-rune-glyph\" aria-hidden=\"true\">" + RuneIcon(false) +
                  "</span><span class=\"forged-part-text\"><strong>Empty rune slot</strong><em>Runes are slotted at a Magic Tower</em></span></span>");
        }
        return builder.Append("</span>").ToString();
    }

    /// <summary>The old <c>runeDetailMarkup</c> (4540–4550).</summary>
    static string Rune(GameItem item, ForgeRuneItem rune, InventoryState state)
    {
        (string Label, string Value)[] rows =
        [
            ("On weapons", rune.WeaponText), ("On armor", rune.ArmorText),
            ("Fitting fee", ShopRules.FormatPrice(rune.FitPrice)), ("Removal fee", ShopRules.FormatPrice(rune.RemovalPrice)),
        ];
        return "<div class=\"spell-detail item-detail rune-detail " + RarityClass(item, state.Context.Limitless) + "\">" +
            "<div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">RUNE</p><h3>" + E(item.Name) + "</h3></div></div>" +
            ArtBox("rune-art", "is-goods") +
            "<div class=\"spell-badges\">" + RarityTag(item.Rarity) + "<span>Rune</span><span>" + E(rune.KindName) + "</span></div>" +
            "<div class=\"spell-detail-cost\"><span>Tower price</span><strong>" + E(ShopRules.FormatPrice(item.PriceSilver)) + "</strong></div>" +
            "<div class=\"spell-detail-cost\"><span>Sell price</span><strong>" + E(state.SellPrice(item)) + "</strong></div>" +
            StatList(rows.Select(row => new ItemStatRow(row.Label, row.Value))) +
            "<div class=\"spell-description\"><p>" + E(item.Description) + " Removing a piece's runes returns them to your pack.</p></div></div>";
    }

    /// <summary>The old <c>itemStatLabel</c> (3926–3929): "None", or the attribute's name, or its key.</summary>
    static string StatLabel(ForgeComponent? component) =>
        component is null || component.None ? "None" : component.Key is { } key && ForgeRules.StatNames.TryGetValue(key, out var name) ? name : component.Key ?? "undefined";

    /// <summary>The old details of an artifact, or of a weapon or armour that isn't forged (4520–4536).</summary>
    static string Plain(GameItem item, InventoryState state)
    {
        var (items, hero, context) = (state.Items, state.Hero, state.Context);
        var power = N(Math.Floor(items.ItemPower(item, hero, context)));
        var weapon = item.Category == "weapon";
        var artifact = item.Category == "artifact";
        var effects = string.Concat(item.Effects.Select(effect => "<div><dt>Effect</dt><dd>" + E(items.EffectLabel(effect, context)) + "</dd></div>"));
        var stats = weapon
            ? "<div><dt>Base power</dt><dd>" + JsValues.FormatValue(item.BasePower) + "</dd></div><div><dt>Primary stat</dt><dd>" + E(StatLabel(item.Primary)) +
              "</dd></div><div><dt>Secondary stat</dt><dd>" + E(StatLabel(item.Secondary)) + "</dd></div>" +
              (JsNumbers.OrZero(item.MinimumStrength) != 0 ? "<div><dt>Required Strength</dt><dd>" + N(item.MinimumStrength) + "</dd></div>" : "") +
              "<div><dt>Power</dt><dd>" + power + "</dd></div><div><dt title=\"Accuracy meets the Evasion of the target: hit chance = Accuracy ÷ (Accuracy + Evasion). Ranged attacks face half of it.\">Accuracy</dt><dd>" +
              N(items.HitChance(item, hero, context)) + "</dd></div><div><dt title=\"" + E(items.CritChanceTitle(item, hero, context)) + "\">Crit chance</dt><dd>" +
              N(items.CritChance(item, hero, context)) + "%</dd></div>" + effects
            : artifact ? effects
            : "<div><dt>Armor value</dt><dd>+" + JsValues.FormatValue(item.ArmorValue) + "</dd></div><div><dt>Evasion debuff</dt><dd>-" + JsValues.FormatValue(item.EvasionDebuff) +
              "</dd></div><div><dt>Scaling stat</dt><dd>" + E(StatLabel(item.Scaling)) + "</dd></div><div><dt>Power</dt><dd>+" + power + "</dd></div>" + effects;
        var limitless = context.Limitless;
        return "<div class=\"spell-detail item-detail " + RarityClass(item, limitless) + "\">" +
            "<div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">ITEM DETAIL</p><h3>" + E(item.Name) + "</h3></div><span class=\"spell-detail-symbol\" aria-hidden=\"true\">◫</span></div>" +
            "<div class=\"spell-badges\">" + RarityTag(item.Rarity) + "<span>" + E(ItemRules.ItemCategoryLabel(item.Category)) + "</span>" +
            (artifact && state.ArtifactBadgeOnce ? "" : "<span>" + E(ItemRules.ItemTypeLabel(item.Type)) + "</span>") +
            (artifact && item.ArtifactBaseId is not null ? "<span>Level " + E(item.ArtifactLevel is { } level ? N(level) : "undefined") + "</span>" : "") + "</div>" + LimitlessNote(item, limitless) +
            (artifact ? ArtBox("artifact-art", "is-goods") : "") +
            "<div class=\"spell-detail-cost\"><span>" + (item.ShopAvailable ? "Shop price" : "Shop availability") + "</span><strong>" +
            E(item.ShopAvailable ? state.ShopPrice(item) : "Not sold by shops") + "</strong></div>" +
            (artifact || !item.ShopAvailable || item.ShopOffer is not null ? "<div class=\"spell-detail-cost\"><span>Sell price</span><strong>" + E(state.SellPrice(item)) + "</strong></div>" : "") +
            "<dl class=\"spell-stat-details item-stat-details\">" + stats + "</dl>" +
            "<div class=\"spell-description\"><p>" + E(items.ItemDescription(item, hero, context)) + "</p></div>" +
            "</div>";
    }
}
