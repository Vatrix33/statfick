using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// The anvil's stage, its lists and words (GM6 step B3; Docs/Game/Towns.md, "How it works"): the old functions'
/// (<c>old-game/scripts/reforge.js</c> 64–110), with a plain box in the drawn anvil's place until its model (step C3). The game's
/// style is the old one's; what the port changes is in <c>shop.css</c>.
/// </summary>
static class AnvilMarkup
{
    /// <summary>What the list says while there is nothing to choose from.</summary>
    public const string ClickTheSlot = "Click the anvil's free slot to choose a piece.", ClickAPart = "Click part 2 or part 3 on the anvil to see every part that can take its place.",
        NothingFits = "Nothing you or your companions carry can be reforged here.";

    // ---------- The lists ----------

    /// <summary>A piece's own entry: whose it is, which piece, and where it is worn, for a worn one and its spare are two (GM6-10).</summary>
    public static string KeyOf(AnvilPiece piece) => $"{piece.Companion ?? "player"}|{piece.Id}|{piece.Slot?.ToString() ?? "spare"}";

    public static string KeyOf(int index, ForgePartOption part) => $"{index}|{part.Maker}|{part.Material}";

    /// <summary>A piece the anvil can take (<c>listMarkup</c>, 92): where it is, how many alike, and "Place".</summary>
    public static string PieceRow(AnvilPiece piece, GameItem item, bool limitless) =>
        ShopMarkup.Row(KeyOf(piece), item.Name, $"{RarityTag(item.Rarity)} {E(piece.Place)}{(piece.Count > 1 ? $" · ×{piece.Count}" : "")}", null,
            ShopMarkup.Button("data-reforge-piece", KeyOf(piece), "Place"), RarityClass(item, limitless));

    /// <summary>
    /// A part that may take the place of part <paramref name="index"/> (<c>listMarkup</c>, 100): what it is, who makes it, what it does,
    /// and what choosing it adds to the price. A saving has a minus, and under it what the whole reforge then costs (GM6-20).
    /// </summary>
    public static string OptionRow(int index, AnvilOption option, ForgePartText part)
    {
        var key = KeyOf(index, option.Part);
        var price = option.Chosen ? "Chosen" : E(ShopRules.FormatChange(option.Price)) + (option.Price < 0 ? $"<small>Total {E(ShopRules.FormatPrice(option.Total))}</small>" : "");
        var does = part.Effects.Length > 0 ? " · " + E(part.Effects) : "";
        return $"<article class=\"shop-row reforge-option{(option.Chosen ? " is-previewed" : "")}\" data-shop-entry=\"{E(key)}\" tabindex=\"0\" title=\"{E(part.Effects)}\">" +
            $"<span class=\"shop-row-main\"><strong>{E(part.Material)}</strong><small>{Rarity(part)}{E(part.Maker)}{does}</small></span>" +
            $"<b class=\"shop-row-price\">{price}</b><span class=\"shop-row-actions\">{ShopMarkup.Button("data-reforge-choose", key, option.Chosen ? "Keep" : "Choose")}</span></article>";
    }

    // Ink has none.
    static string Rarity(ForgePartText part) => part.Rarity is { } rarity ? RarityTag(rarity) + " " : "";

    // ---------- The stage ----------

    const string Anvil = "<surface class=\"reforge-anvil-art\" aria-hidden=\"true\"></surface>";

    /// <summary>The anvil with nothing on it (<c>stageMarkup</c>, 72): its free slot, and what reforging does.</summary>
    /// <param name="choosing">Whether the list shows the pieces.</param>
    public static string EmptyStage(bool choosing) =>
        $"<div class=\"reforge-stage is-empty\">{Anvil}<button type=\"button\" class=\"reforge-slot\" data-reforge-slot aria-pressed=\"{(choosing ? "true" : "false")}\">" +
        (choosing ? "Choose a piece from the list" : "Place a piece on the anvil") + "</button>" +
        "<p class=\"reforge-note\">Reforging keeps the main part, level, rune slots and runes, and replaces the two other parts. Each changed part costs three times its rarity's part price.</p></div>";

    /// <summary>
    /// The anvil with a piece on it (<c>stageMarkup</c>, 73–85): its three parts as they are chosen, what it becomes, the cost and
    /// why it can't be done, beside the button in every case (fault A 21).
    /// </summary>
    /// <param name="described">The three parts as chosen; none where the piece has none.</param>
    /// <param name="changed">Which of them aren't the piece's own.</param>
    /// <param name="becomes">What it would become, if anything changes.</param>
    /// <param name="changedParts">
    /// The changed parts in words where it would keep its name, which then says nothing (GM6-55); with its rarity only if that is
    /// another: a staff's or wand's is its handle's.
    /// </param>
    /// <param name="open">Whose options the list shows: 1 or 2.</param>
    public static string Stage(GameItem item, string place, IReadOnlyList<ForgePartText?> described, IReadOnlyList<bool> changed, GameItem? becomes, string? changedParts, AnvilOffer offer, int? open)
    {
        string Part(int index) => described[index] is not { } part ? "" :
            $"<button type=\"button\" class=\"reforge-part{(index == 0 ? " is-main" : "")}{(changed[index] ? " is-changed" : "")}{(open == index ? " is-choosing" : "")}\" data-reforge-part=\"{index}\" " +
            (index == 0 ? "aria-disabled=\"true\"" : $"aria-pressed=\"{(open == index ? "true" : "false")}\"") +
            $"><small>{(index == 0 ? "Main part" : $"Part {index + 1}")}{(part.Rarity is { } rarity ? " · " + E(ItemRules.ItemRarityLabel(rarity)) : "")}</small>" +
            $"<strong>{E(part.Material)}</strong><span>{E(part.Maker)}</span></button>";
        return $"<div class=\"reforge-stage\">{Anvil}<div class=\"reforge-piece\">" +
            $"<p class=\"reforge-piece-name\">{RarityTag(item.Rarity)} {E(item.Name)} <small>{E(place)}</small></p>" +
            $"{Part(0)}<div class=\"reforge-others\">{Part(1)}{Part(2)}</div>" +
            (becomes is null ? "" : "<p class=\"reforge-result\">" +
                (changedParts is null ? $"Becomes {RarityTag(becomes.Rarity)} <strong>{E(becomes.Name)}</strong>"
                    : $"New: {(becomes.Rarity == item.Rarity ? "" : RarityTag(becomes.Rarity) + " ")}<strong>{E(changedParts)}</strong>") + "</p>") +
            $"</div><aside class=\"reforge-actions\"><p class=\"reforge-cost\"><span>Cost</span><strong>{E(ShopRules.FormatPrice(offer.Price))}</strong></p>" +
            $"<button type=\"button\" class=\"reforge-button\" id=\"reforge-button\"{(offer.Reason.Length > 0 ? $" disabled title=\"{E(offer.Reason)}\"" : "")}>Reforge</button>" +
            "<button type=\"button\" class=\"reforge-clear\" data-reforge-clear>Take it off the anvil</button>" +
            (offer.Reason.Length > 0 ? $"<small class=\"reforge-reason\">{E(offer.Reason)}</small>" : "") + "</aside></div>";
    }

    /// <summary>What a part's card says (<c>partInfo</c>, 64): all about it.</summary>
    public static string Card(ForgePartText part) =>
        $"<strong>{E(part.Material)}</strong><span>{E(part.Shape)} by {E(part.Maker)}{(part.Rarity is { } rarity ? " · " + E(ItemRules.ItemRarityLabel(rarity)) : "")}" +
        $"{(part.Element is { } element ? " · " + E(ForgeRules.ElementNames.GetValueOrDefault(element) ?? element) : "")}</span>" +
        (part.Effects.Length > 0 ? $"<em>{E(part.Effects)}</em>" : "") + (part.Main ? "<small>The main part: it never changes.</small>" : "");
}
