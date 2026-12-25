using System.Globalization;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Inventory;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// The shops' lists, details and words (GM6 step B2; Docs/Game/Towns.md, "How it works"): the old functions'
/// (<c>old-game/scripts/shop.js</c> 233–437), with the port's picture boxes in the drawings' places. The Apothecary uses the
/// same rows and details (step B4).
/// </summary>
static class ShopMarkup
{
    // ---------- Words ----------

    /// <summary>What an open shop says when its goods have just changed (GM6-25).</summary>
    public const string GoodsChanged = "New goods have arrived.";

    /// <summary>The heading's countdown to the next goods, in hours only (GM6-26), from the minutes of the game's clock left.</summary>
    public static string NextGoods(double minutes) => Math.Floor(minutes / 60) switch
    {
        < 1 => "New goods in less than an hour",
        1 => "New goods in 1 hour",
        var hours => string.Create(CultureInfo.InvariantCulture, $"New goods in {hours} hours"),
    };

    public static string Eyebrow(ShopPlace place, ShopKind shop) => $"{place.Name.ToUpperInvariant()} · {TradeRules.NameOf(shop).ToUpperInvariant()}";

    /// <summary>A shop's title, as markup.</summary>
    public static string Title(ShopKind shop) => shop switch
    {
        ShopKind.Blacksmith => "Arms and <em>armor</em>",
        ShopKind.Tailor => "Cloth and <em>thread</em>",
        _ => "Goods for the <em>road</em>",
    };

    public static string ListTitle(ShopKind shop) => shop switch
    {
        ShopKind.Blacksmith => "On the racks",
        ShopKind.Tailor => "On the rails",
        _ => "On the shelves",
    };

    /// <summary>What a shop has, in a line: what is sold out isn't counted (fault T 16).</summary>
    public static string Description(ShopKind shop, IReadOnlyList<ShopEntry> shelf, bool castleCity)
    {
        var count = shelf.Count(entry => entry.Quantity > 0);
        var (one, many, none) = shop switch
        {
            ShopKind.Blacksmith => ("1 weapon or armor piece is on the racks.", $"{count} weapons and armor pieces are on the racks.", "The racks are empty."),
            ShopKind.Tailor => ("1 piece of clothing hangs on the rails.", $"{count} pieces of clothing hang on the rails.", "The rails are empty."),
            _ => ("1 ware for the road is on the shelves.", $"{count} wares for the road are on the shelves.", "The shelves are empty."),
        };
        return (count == 0 ? none : count == 1 ? one : many)
            + (shop != ShopKind.Blacksmith ? "" : (castleCity ? " Staffs and wands are sold at the Magic Tower." : "") + " Clothing is the Tailor's.");
    }

    // ---------- Rows ----------

    /// <summary>One line of a list (<c>row</c>, 246): pointed at or focused, it shows its details.</summary>
    /// <param name="meta">Markup; the name and the price are words.</param>
    /// <param name="price">None: the row has no place for one (a recipe the hero knows, a piece for the anvil).</param>
    public static string Row(string id, string name, string meta, string? price, string buttons, string className) =>
        $"<article class=\"shop-row {className}\" data-shop-entry=\"{E(id)}\" tabindex=\"0\">{RowInside(name, meta, price, buttons)}</article>";

    static string RowInside(string name, string meta, string? price, string buttons) =>
        "<span class=\"shop-row-art\" aria-hidden=\"true\"><surface class=\"shop-row-view\"></surface></span>" +
        $"<span class=\"shop-row-main\"><strong>{E(name)}</strong><small>{meta}</small></span>" +
        // Together, so that both go under the name where it has no room beside them (shop.css, GM6-140).
        "<span class=\"shop-row-end\">" + (price is null ? "" : $"<b class=\"shop-row-price\">{E(price)}</b>") + $"<span class=\"shop-row-actions\">{buttons}</span></span>";

    /// <summary>A row's button: <paramref name="attribute"/> says what it does, with <paramref name="value"/> to which entry.</summary>
    public static string Button(string attribute, string value, string text, bool off = false) => $"<button type=\"button\" {attribute}=\"{E(value)}\"{(off ? " disabled" : "")}>{E(text)}</button>";

    /// <summary>The rarity, the pack's words for the item (GM6-77: the old rows said only "Consumable" of one) and a forged piece's level (<c>itemTypeMetadata</c>, 319).</summary>
    static string Kind(GameItem item) => $"{RarityTag(item.Rarity)} {E(string.Join(" · ", ItemRules.ItemWords(item)))}{(item.ForgedSpec is { } spec ? $" · Lv {spec.Level}" : "")}";

    /// <summary>A good on the shelf (<c>buyRow</c>, 415): its button says why it is off.</summary>
    public static string BuyRow(ShopEntry entry, ShopState state)
    {
        var item = state.Items.GetOrUnavailable(entry.Item);
        var soldOut = entry.Quantity <= 0;
        var poor = !state.Rules.CanPay(item, state.Hero, state.Bonuses);
        var left = item.Category == "consumable" ? $" · ×{entry.Quantity} available" : soldOut ? "" : " · One available";
        return Row(item.Id, item.Name, Kind(item) + left, state.Pack.ShopPrice(item), Button("data-buy-item", item.Id, soldOut ? "Sold out" : poor ? "Cannot afford" : "Buy", soldOut || poor),
            RarityClass(item, state.Pack.Context.Limitless) + (soldOut ? " is-sold-out" : ""));
    }

    /// <summary>Something of the pack the shop takes (<c>sellRowFor</c>, 312).</summary>
    public static string SellRow(ShopEntry entry, ShopState state)
    {
        var item = state.Items.GetOrUnavailable(entry.Item);
        var star = state.Hero.GearOrEmpty.Favourites.Contains(item.Id) ? " · <b class=\"shop-favorite-status\">★ Favorite</b>" : "";
        return Row(item.Id, item.Name, $"{Kind(item)}{star} · ×{entry.Quantity} sellable", state.Pack.SellPrice(item) + " each",
            Button("data-sell-item", item.Id, "Sell one") + Button("data-sell-all-item", item.Id, $"Sell all ({entry.Quantity})"),
            RarityClass(item, state.Pack.Context.Limitless));
    }

    /// <summary>
    /// The horse carriage as an item, for its row, its picture and its details (GM6-93): it is none that a pack could hold, and no save
    /// or data has it.
    /// </summary>
    public static GameItem Carriage { get; } = new()
    {
        Id = "horse-carriage", Category = "transport", Type = "transport", Name = "Horse Carriage", Rarity = "common",
        Description = "A covered wagon and the horse that draws it. You switch to it on the map.",
    };

    const string CarriageSpeed = "twice as fast on roads, half again as fast on open land";

    /// <summary>The horse carriage, the General Store's first row (<c>carriageRow</c>, 399): bought once.</summary>
    public static string CarriageRow(CarriageOffer offer) =>
        $"<article class=\"shop-row shop-carriage-row{(offer == CarriageOffer.Owned ? " is-sold-out" : "")}\" data-shop-entry=\"{Carriage.Id}\" tabindex=\"0\">" +
        RowInside(Carriage.Name, $"Transport · bought once · {CarriageSpeed}", ShopRules.FormatPrice(TradeRules.CarriagePrice),
            Button("data-buy-carriage", "", offer switch
            {
                CarriageOffer.Owned => "Owned",
                CarriageOffer.TooFewCoins => "Cannot afford",
                CarriageOffer.NotSoldYet => "Not sold yet",
                _ => "Buy",
            }, offer != CarriageOffer.ForSale)) + "</article>";

    /// <summary>Its details (the port's, GM6-93), as a ware's: the line, what it is, its picture, its price and what it does. It has no rarity and isn't sold.</summary>
    public static string CarriageDetail(CarriageOffer offer)
    {
        var price = ShopRules.FormatPrice(TradeRules.CarriagePrice);
        return $"<p class=\"shop-detail-note\">{E(offer switch { CarriageOffer.Owned => "Owned", CarriageOffer.NotSoldYet => "Not sold yet", _ => $"Price {price}" })}</p>" +
            $"<div class=\"spell-detail item-detail\"><div class=\"spell-detail-heading\"><div><p class=\"eyebrow\">TRANSPORT</p><h3>{Carriage.Name}</h3></div></div>" +
            "<div class=\"spell-badges\"><span>Transport</span><span>Bought once</span></div>" + ArtBox("goods-art", "is-goods") +
            $"<p>{char.ToUpperInvariant(CarriageSpeed[0])}{CarriageSpeed[1..]}</p>" + Cost("Shop price", price) +
            $"<div class=\"spell-description\"><p>{E(Carriage.Description)}</p></div></div>";
    }

    public const string CarriageTooDear = "You do not have enough coin for the carriage.";

    public static string CarriageBought { get; } = $"Horse Carriage purchased for {ShopRules.FormatPrice(TradeRules.CarriagePrice)}. Its switch is at the top right of the map.";

    /// <summary>A list or details with nothing to show.</summary>
    public static string Empty(string words) => $"<div class=\"shop-empty\">{E(words)}</div>";

    // ---------- "Sell all non-favorites" ----------

    /// <summary>The button's words and its title, for what it would sell (<c>render</c>, 371–375).</summary>
    public static (string Text, string Title) BulkSale(IReadOnlyList<ShopEntry> unstarred, ShopState state)
    {
        if (unstarred.Count == 0)
            return ("No non-favorites to sell", "No eligible non-favorited items to sell here.");
        var price = ShopRules.FormatPrice(unstarred.Sum(entry => entry.Quantity * TradeRules.SalePriceOf(state.Items.GetOrUnavailable(entry.Item), state.Bonuses)));
        return ($"Sell all non-favorites · {price}",
            $"Sell {unstarred.Sum(entry => entry.Quantity)} non-favorited items for {price}. Equipped copies and items this shop cannot buy are kept.");
    }

    // ---------- Details ----------

    /// <summary>The line above an item's details, buying (<c>renderDetail</c>, 425).</summary>
    public static string BuyNote(ShopEntry entry, ShopState state)
    {
        var item = state.Items.GetOrUnavailable(entry.Item);
        return entry.Quantity <= 0 ? "Sold out" : $"Price {state.Pack.ShopPrice(item)}{(item.Category == "consumable" ? $" · ×{entry.Quantity} in stock" : "")}";
    }

    /// <summary>The line above an item's details, selling.</summary>
    public static string SellNote(ShopEntry entry, ShopState state) =>
        $"Sells for {state.Pack.SellPrice(state.Items.GetOrUnavailable(entry.Item))} each · ×{entry.Quantity} in your pack";

    /// <summary>
    /// An item in full (<c>itemDetail</c>, 265): the line, and the details the pack shows, with the hero's own prices (fault T 8). The
    /// picture is theirs: the old window drew a second one over an artifact's (GM6-32).
    /// </summary>
    public static string Detail(GameItem item, string note, ShopState state) => $"<p class=\"shop-detail-note\">{E(note)}</p>" + Details(item, state.Pack);
}
