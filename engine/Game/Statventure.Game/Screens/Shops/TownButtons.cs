using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;

namespace Statventure.Game.Screens.Shops;

/// <summary>A button of the map's bar: its old id, the command it runs with its argument, its key, and its words.</summary>
/// <param name="Reason">Why it is off, or none. It can be pressed all the same and says so then.</param>
sealed record TownButton(string Id, string Command, string? Argument, string Key, string Text, string Title, string? Reason = null);

/// <summary>
/// What the map's bar offers of the towns (GM6 step A7, for the map's window: GM4's D1 and GM6's B5; Docs/Game/Towns.md, "How it
/// works"): Camp, Rest and the four shops, with the old words (<c>old-game/scripts/map.js</c> 583–606), and what an arrival says. Pure:
/// the map draws the buttons and runs their commands; <see cref="RestRules"/> says what resting does.
/// </summary>
static class TownButtons
{
    /// <summary>The commands of Rest and Camp, for the map to register; the shops' are their screens'.</summary>
    public const string RestCommand = "rest", CampCommand = "camp";

    /// <summary>
    /// The buttons that show now, in the bar's order (Forage comes between Rest and the shops, GM10): Camp with Camping Supplies in the
    /// pack, the others in a settlement (<paramref name="place"/> none: not in one), none at all while something keeps the hero
    /// (<paramref name="busy"/>: a battle, a waiting encounter, a journey). Rest stays when the hero is too poor: it is off, with
    /// the reason (GM6-9).
    /// </summary>
    public static IReadOnlyList<TownButton> Shown(ShopPlace? place, ActorSheet hero, IReadOnlyList<Drinker> companions, SheetContext sheets, bool busy)
    {
        if (busy)
            return [];
        var buttons = new List<TownButton>();
        var restores = $"fully restore {new RestRules(sheets).GivesBack(hero, companions)}";
        if (hero.GearOrEmpty.Count(RestRules.CampingSupplies) is > 0 and var supplies)
            buttons.Add(new("map-camp", CampCommand, null, "C", $"Camp · 8 hours · ×{supplies}", $"Consume Camping Supplies and {restores}"));
        if (place is null)
            return buttons;
        buttons.Add(new("map-rest", RestCommand, null, "R", $"Rest · 10 hours · {ShopRules.FormatPrice(RestRules.PriceOf(place.Settlement.CastleCity))}",
            $"Rest in {place.Name} and {restores}", RestRules.WhyNoRest(place.Inn, hero, busy)?.Message));
        buttons.Add(new("map-blacksmith", ShopScreen.OpenCommand, "blacksmith", "B", "Blacksmith", $"Browse weapons and armor at the blacksmith in {place.Name}"));
        buttons.Add(new("map-item-shop", ShopScreen.OpenCommand, "general", "G", "General Store", $"Browse the general store in {place.Name}"));
        buttons.Add(new("map-apothecary", ApothecaryScreen.OpenCommand, null, "O", "Apothecary", $"Potions, ingredients, brewing and recipes at the apothecary in {place.Name}"));
        buttons.Add(new("map-tailor", ShopScreen.OpenCommand, "tailor", "U", "Tailor", $"Buy, sell and reforge clothing at the tailor in {place.Name}"));
        return buttons;
    }

    /// <summary>
    /// A button as the old bar had it, its key shown by <c>data-map-hotkey</c>. One that is off looks so (<c>aria-disabled</c>), keeps its
    /// words, has the reason as its tooltip and says it when it is pressed (as the cauldron's and the pack's do, GM6-47 and GM6-62).
    /// </summary>
    public static string Html(TownButton button) =>
        $"<button class=\"backup-button\" id=\"{button.Id}\" type=\"button\" data-map-hotkey=\"{button.Key}\" aria-keyshortcuts=\"{button.Key}\"" +
        $" title=\"{E(button.Reason?.TrimEnd('.') ?? button.Title)} · Shortcut: {button.Key}\"{(button.Reason is null ? "" : " aria-disabled=\"true\"")}>{E(button.Text)}</button>";

    /// <summary>What the map says when a journey ends in a settlement (GM4-P2): that the hero can rest there, or what they lack for it.</summary>
    public static string Arrived(ShopPlace place, ActorSheet hero) => $"Arrived in {place.Name}. {RestRules.WhyNoRest(place.Inn, hero, busy: false)?.Message ?? "You can rest here."}";
}
