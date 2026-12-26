using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Settings;
using Statventure.Game.Sounds;
using Statventure.Game.Ui;
using Statventure.Packs;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Inventory;

/// <summary>
/// The inventory (GM3 step 15; Docs/Game/Arms.md, "The screens" and "How it works", step 15): the old window
/// <c>#inventory-modal</c> (<c>old-game/index.html</c> 394–436, without its source line, GM3-P38) as one of the game's
/// windows over the sheet, opened by the rail's Inventory tool and by <c>open-inventory [slot]</c> (a slot's key: only
/// the items for that slot, each with that slot's button, the filter back to All, as the old <c>openInventory</c>,
/// 5726–5749). The rows in pack order, copies counted (<c>renderOwnedItems</c>, 4247–4292), each with its picture box
/// (Q6), ★/☆ and the equip buttons; the filters; the empty states; the details following the pointer and the focus
/// (4279–4281); the favourites toggled here, said in the status line (4237–4245), and the potions drunk here (4201–4219, GM6
/// step B5). The texts are the old functions' (<see cref="InventoryMarkup"/>, the item rules', GM3 step 12). What the window hands to other steps' screens, by
/// command: an equip button runs <c>equip-item &lt;slot&gt; &lt;id&gt;</c> (step 16's), the "+" in Dev Mode
/// <c>open-item-catalogue [slot]</c> (step 17's); the catalogue runs <c>show-item-details &lt;id&gt;</c>. The pictures are
/// <see cref="Views"/>' (GM3-P36).
/// </summary>
public sealed class InventoryScreen : IGameScreen
{
    /// <summary>The command that opens the window (its argument, if any, a slot's key: <c>primaryHand</c> … <c>artifact2</c>).</summary>
    public const string OpenCommand = "open-inventory";

    /// <summary>What an equip button runs, with <c>&lt;slot key&gt; &lt;item id&gt;</c> (step 16 registers it).</summary>
    public const string EquipCommand = "equip-item";

    /// <summary>What the "+" runs in Dev Mode, with the slot the window was opened for, if any (step 17 registers it).</summary>
    public const string CatalogueCommand = "open-item-catalogue";

    /// <summary>
    /// What the catalogue runs (step 17) with an item's id once it put the item in the pack: its details in the pane, as the
    /// old catalogue's <c>showItemDetails</c> (4329, 4341).
    /// </summary>
    public const string DetailsCommand = "show-item-details";

    /// <summary>The screen's sheet in <c>ui.pak</c>.</summary>
    public const string Stylesheet = "ui/styles/inventory";

    /// <summary>What a row says its item by.</summary>
    const string ItemKey = "data-item-id";

    GameParts? _parts;
    UiElement? _layer, _list, _details, _count, _status, _add;
    (VirtualFileSystem Data, ItemRules Items, SheetContext Context)? _rules;
    string _filter = "all";
    string? _html;
    EquipmentSlot? _slot;
    List<UiElement> _stills = [];   // The rows' surfaces that show a picture.
    UiElement? _picture;            // The details' that does.
    GameItem? _detailed;            // Whose details are shown.

    /// <summary>The item pictures (GM3-P36): none until the live views (step 20); a test's own.</summary>
    internal IItemViews Views { get; set; } = NoItemViews.Instance;

    /// <summary>The window (made at <see cref="Attach"/>), for the tests.</summary>
    internal UiElement Layer => _layer ?? throw new InvalidOperationException("the screen isn't attached");

    /// <summary>The category the list shows (<c>all</c> or a category, the old <c>itemFilter</c>).</summary>
    internal string Filter => _filter;

    /// <summary>The slot the window was opened for (the old <c>inventoryEquipSlot</c>), or none.</summary>
    internal EquipmentSlot? Slot => _slot;

    public void Attach(GameParts parts)
    {
        _parts = parts;
        var ui = parts.Ui;
        ui.UseStylesheet(Stylesheet);
        var layer = _layer = Markup.Element(InventoryMarkup.Frame);
        _list = Find("owned-items-list");
        _details = Find("item-detail-panel");
        _count = Find("inventory-count");
        _status = Find(InventoryMarkup.StatusId);
        _add = Find("item-add-button");
        foreach (var close in layer.Descendants().Where(e => e.HasAttribute("data-close-modal")))
            close.AddEventListener("click", _ => ui.Windows.Close(layer));
        foreach (var button in Filters)
            button.AddEventListener("click", _ =>
            {
                _filter = button.GetAttribute("data-item-filter") ?? "all";
                ShowFilter();
                Render();
            });
        _add.AddEventListener("click", _ => ui.Commands.Run(CatalogueCommand, _slot is { } slot ? EquipmentSlots.Key(slot) : null));
        ui.Commands.Register(OpenCommand, argument => Open(EquipmentSlots.OfKey(argument)), () => parts.Session.Current is not null);
        ui.Commands.Register(DetailsCommand, argument =>
        {
            if (argument is { Length: > 0 } id && Rules() is { } rules)
                ShowDetails(rules.Items.GetOrUnavailable(id));
        }, () => parts.Session.Current is not null);
        parts.Session.Opened += () =>
        {
            // A character's window closes with it (Closed, below): the next opens on its own list.
            ShowDetails(null);
            SetStatus("");
        };
        parts.Session.Saved += () =>
        {
            if (IsOpen)
                Render(onlyIfChanged: true);
        };
        parts.Session.Closed += () => ui.Windows.Close(layer);
        // However it was closed, no picture goes on turning behind it; opened again, it shows them again.
        ui.Windows.Closed += closed =>
        {
            if (closed != layer)
                return;
            LetGo(_stills);
            _stills = [];
            ShowPicture(null);
        };
        parts.Settings.Changed += key =>
        {
            if (key == SettingKey.DevMode && IsOpen)
                Render();
        };
    }

    UiElement Find(string id) => Layer.Descendants().First(e => e.Id == id);

    /// <summary>The categories' buttons.</summary>
    IEnumerable<UiElement> Filters => Layer.Descendants().Where(e => e.HasAttribute("data-item-filter"));

    /// <summary>Whether the window is open.</summary>
    public bool IsOpen => _layer is not null && _parts is not null && _parts.Ui.Windows.IsOpen(_layer);

    /// <summary>
    /// The old <c>openInventory(slotKey)</c>: the slot remembered (none without one), the filter back to All when a slot is
    /// given, the list written, the window opened with the focus on its ×. Logged with what it shows.
    /// </summary>
    public void Open(EquipmentSlot? slot = null)
    {
        var parts = _parts ?? throw new InvalidOperationException("the screen isn't attached");
        if (parts.Session.Current is null)
            return;
        _slot = slot;
        if (slot is not null)
        {
            _filter = "all";
            ShowFilter();
        }
        Render();
        if (!IsOpen)
        {
            parts.Ui.Windows.Open(Layer);
            ShowPicture(_detailed);
        }
        else
            Layer.Descendants().FirstOrDefault(e => e.HasClass("modal-close"))?.Focus();
        Log.Info("Inventory", $"the inventory opened{(slot is { } s ? $" for the {EquipmentSlots.Label(s)} slot" : "")}: {Shown()}");
    }

    /// <summary>What the list shows, as the log says it: "N items, M rows (filter F)" or "N items, empty (filter F): &lt;its words&gt;".</summary>
    internal string Shown()
    {
        var rows = _list!.ElementChildren.Count(e => e.HasClass("inventory-entry"));
        var items = _count!.TextContent;
        var empty = _list.ElementChildren.FirstOrDefault(e => e.HasClass("spell-list-empty"));
        return empty is not null ? $"{items} items, empty (filter {_filter}): {empty.TextContent.Trim('◫')}" : $"{items} items, {rows} rows (filter {_filter})";
    }

    void ShowFilter()
    {
        foreach (var button in Filters)
        {
            var active = button.GetAttribute("data-item-filter") == _filter;
            button.ToggleClass("is-active", active);
            button.SetAttribute("aria-pressed", active ? "true" : "false");
        }
    }

    /// <summary>The rules the window's texts and buttons follow, read once from the game's data (none without it).</summary>
    (ItemRules Items, SheetContext Context)? Rules()
    {
        var data = _parts!.Ui.Document.Files;
        if (data is null)
            return null;
        if (_rules is not { } rules || !ReferenceEquals(rules.Data, data))
        {
            var items = ItemRules.Read(data);
            if (items is null)
            {
                Log.Info("Inventory", "the game's items can't be read: the inventory shows nothing");
                return null;
            }
            _rules = rules = (data, items, items.Context(SheetContext.Plain.WithRaces(RaceCatalogue.Load(data))));
        }
        return (rules.Items, rules.Context);
    }

    InventoryState? State()
    {
        if (_parts!.Session.Current is not { } save || Rules() is not { } rules)
            return null;
        return new InventoryState(rules.Items, save.Hero, rules.Context, _parts.Settings.DevMode, _parts.Session.InBattle);
    }

    /// <summary>
    /// The old <c>renderOwnedItems</c>: the count of every copy, the list (<see cref="InventoryMarkup.List"/>) and each row's
    /// handlers; the "+" shown in Dev Mode. A battle going on behind the window saves after every action (GM5-51):
    /// with <paramref name="onlyIfChanged"/> a list that would say the same stays as it is, under the pointer and the focus.
    /// </summary>
    internal void Render(bool onlyIfChanged = false)
    {
        if (_parts is null || _list is null)
            return;
        _add!.Hidden = !_parts.Settings.DevMode;
        if (State() is not { } state)
            return;
        _count!.TextContent = state.Hero.GearOrEmpty.Items.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var (html, shown) = InventoryMarkup.List(state, _filter, _slot);
        if (onlyIfChanged && html == _html)
            return;
        var before = _stills;
        (_stills, _html) = ([], html);
        FocusKept.OverRows(_list, ItemKey, () => Markup.SetInnerHtml(_list, html), otherwise: Filters.First(button => button.HasClass("is-active")));
        var rows = _list.ElementChildren.Where(e => e.HasClass("inventory-entry")).ToList();
        for (var i = 0; i < rows.Count; i++)
            Wire(rows[i], shown[i]);
        // After the new ones show: with the last still of all, those that were drawn would go too, and every row be drawn anew.
        LetGo(before);
    }

    void LetGo(List<UiElement> surfaces)
    {
        foreach (var surface in surfaces)
            Views.Hide(surface);
    }

    /// <summary>A row's handlers (4278–4292): its details on the pointer's entering it and its button's focus, ★/☆, Use, the equip buttons.</summary>
    void Wire(UiElement row, GameItem item)
    {
        var parts = _parts!;
        row.AddEventListener("mouseenter", _ => ShowDetails(item));
        foreach (var element in row.Descendants())
        {
            if (element.HasClass("item-select-button"))
                element.AddEventListener("focus", _ => ShowDetails(item));
            else if (element.HasClass("item-favorite-button"))
                element.AddEventListener("click", _ => ToggleFavourite(item.Id));
            else if (element.HasClass("item-use-button"))
                element.AddEventListener("click", _ => Drink(item.Id));
            else if (element.HasClass("item-equip-button"))
                element.AddEventListener("click", _ => parts.Ui.Commands.Run(EquipCommand, $"{element.GetAttribute("data-equip-slot")} {item.Id}"));
            else if (element.Tag == "surface")
            {
                Views.ShowStill(element, item);
                _stills.Add(element);
            }
        }
    }

    /// <summary>
    /// The old <c>toggleItemFavorite</c> through the item rules: the save changed (and so the list written again),
    /// <c>ui-toggle</c> (GM3 step 17), the message in the status line, the focus back on the item's ★/☆.
    /// </summary>
    void ToggleFavourite(string id)
    {
        var parts = _parts!;
        if (parts.Session.Current is not { } save || Rules() is not { } rules)
            return;
        var action = rules.Items.ToggleFavourite(id, save.Hero);
        if (!action.Success)
            return;
        parts.Session.Change(current => current with { Hero = action.Sheet });
        parts.Ui.Sound(SoundNames.Toggle);
        SetStatus(action.Message ?? "", "success");
        Log.Info("Inventory", action.Message ?? "");
        // The new row's button laid out first (a browser's focus() brings layout up to date; an element not laid out can't take it).
        parts.Ui.Document.UpdateLayout();
        _list!.Descendants().FirstOrDefault(e => e.GetAttribute("data-favorite-item") == id)?.Focus();
    }

    /// <summary>
    /// "Use" (GM6 step B5; the old <c>usePotionOutsideBattle</c>, 4201–4219): the hero drinks a potion by <see cref="PotionRules"/>,
    /// the save changed (and so the list and the sheet behind it written again), the message in the status line. When it was the last
    /// one, the details go on to the row now in its place, which has the focus. A refusal changes nothing and says why (GM6-62: a
    /// button that looks off is pressed to hear it); so does a battle, whatever the button showed: the battle's own menu hands
    /// potions out (GM5-11).
    /// </summary>
    void Drink(string id)
    {
        var parts = _parts!;
        if (State() is not { } state)
            return;
        if (state.InBattle)
        {
            Refuse(BattleTexts.Locked);
            return;
        }
        // The companions who can be handed one are GM11's, what the party's classes do for a potion GM8's.
        var use = state.Potions.Drink(id, companion: null, state.Hero, companions: [], PotionBonuses.None, parts.Random.Next);
        if (use.Refusal is not null)
        {
            Refuse(use.Message);
            return;
        }
        parts.Session.Change(save => save with { Hero = use.Hero });
        if (use.Hero.GearOrEmpty.Count(id) == 0)
            ShowDetails(FocusedRow()?.GetAttribute(ItemKey) is { } next ? state.Items.GetOrUnavailable(next) : null);
        SetStatus(use.Message, "success");
        parts.Ui.Sound(SoundNames.PotionUncorked);
        Log.Info("Inventory", use.Message);
    }

    void Refuse(string why)
    {
        SetStatus(why, "error");
        _parts!.Ui.Sound(SoundNames.Refused);
    }

    /// <summary>The row the focus is in.</summary>
    UiElement? FocusedRow() => _list!.ElementChildren.FirstOrDefault(row => _parts!.Ui.Document.FocusedElement?.IsDescendantOf(row) == true);

    /// <summary>The old <c>setInventoryStatus</c> (4169–4172) on the window's line (<see cref="InventoryMarkup.SetStatus"/>).</summary>
    internal void SetStatus(string message, string state = "") => InventoryMarkup.SetStatus(_status!, message, state);

    /// <summary>The old <c>showItemDetails</c> (4456–4459): the item's details in the pane (none: the pane's first words), its picture shown.</summary>
    internal void ShowDetails(GameItem? item)
    {
        if (_details is null)
            return;
        ShowPicture(null);
        _detailed = item;
        if (item is null)
        {
            Markup.SetInnerHtml(_details, InventoryMarkup.DetailsEmpty);
            return;
        }
        if (State() is not { } state)
            return;
        Markup.SetInnerHtml(_details, InventoryMarkup.Details(item, state));
        ShowPicture(item);
    }

    /// <summary>The details' picture shows <paramref name="item"/>, while the window is open; none: it is let go.</summary>
    void ShowPicture(GameItem? item)
    {
        if (_picture is { } shown)
            Views.Hide(shown);
        _picture = item is null || !IsOpen ? null : _details!.Descendants().FirstOrDefault(e => e.Tag == "surface");
        if (_picture is { } surface)
            Views.ShowLarge(surface, item!, _parts!.Session.Current?.Look);
    }
}
