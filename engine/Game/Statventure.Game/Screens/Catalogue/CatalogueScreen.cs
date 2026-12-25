using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Sounds;
using Statventure.Packs;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Catalogue;

/// <summary>
/// Dev Mode's item catalogue (GM3 step 17; Docs/Game/Arms.md, "The screens" and "How it works", step 17): the old window
/// <c>#item-picker</c> as one of the game's windows over the inventory, opened by the inventory's "+" in Dev Mode through
/// <c>open-item-catalogue [slot]</c> (the slot the inventory was opened for, as the old "+" handed it on, 5819–5826: the
/// search emptied, the focus in it). Its list is the old <c>renderAvailableItems</c> with Q5's additions
/// (<see cref="CatalogueMarkup"/>); its filter goes back to All when the inventory opens (the old <c>openInventory</c>,
/// 5726–5734). A row's Forge forges the piece with the run's randomness (the old forge rows' options, 4323–4333; Q5's
/// armour and masterworks at the hero's level) with <c>item-forged</c>, its Add takes the item (a press's sound); either
/// puts it in the pack, shows its details in the inventory (<c>show-item-details</c>), says so on the inventory's status
/// line and saves; Add writes the list again (4334–4345). The pictures are <see cref="Views"/>' (GM3-P36).
/// </summary>
public sealed class CatalogueScreen : IGameScreen
{
    /// <summary>The command that opens the window (the inventory's "+" runs it; its argument, if any, a slot's key).</summary>
    public const string OpenCommand = InventoryScreen.CatalogueCommand;

    /// <summary>The screen's sheet in <c>ui.pak</c>.</summary>
    public const string Stylesheet = "ui/styles/catalogue";

    GameParts? _parts;
    UiElement? _layer, _list, _search;
    (VirtualFileSystem Data, ItemRules Items, SheetContext Context, CatalogueSamples Samples)? _rules;
    string _filter = "all";
    bool _locked;
    EquipmentSlot? _slot;
    List<UiElement> _stills = [];   // The rows' surfaces that show a picture.

    /// <summary>The item pictures (GM3-P36): none until the live views (step 20); a test's own.</summary>
    internal IItemViews Views { get; set; } = NoItemViews.Instance;

    /// <summary>The window (made at <see cref="Attach"/>), for the tests.</summary>
    internal UiElement Layer => _layer ?? throw new InvalidOperationException("the screen isn't attached");

    /// <summary>The category the list shows (<c>all</c> or a category, the old <c>itemPickerFilter</c>).</summary>
    internal string Filter => _filter;

    /// <summary>The slot the window was opened for (the old <c>itemPickerSlot</c>), or none.</summary>
    internal EquipmentSlot? Slot => _slot;

    public void Attach(GameParts parts)
    {
        _parts = parts;
        var ui = parts.Ui;
        ui.UseStylesheet(Stylesheet);
        var layer = _layer = Markup.Element(CatalogueMarkup.Frame);
        _list = Find(CatalogueMarkup.ListId);
        _search = Find(CatalogueMarkup.SearchId);
        foreach (var close in layer.Descendants().Where(e => e.HasAttribute("data-close-modal")))
            close.AddEventListener("click", _ => ui.Windows.Close(layer));
        foreach (var button in layer.Descendants().Where(e => e.HasAttribute("data-item-picker-filter")))
            button.AddEventListener("click", _ =>
            {
                _filter = button.GetAttribute("data-item-picker-filter") ?? "all";
                ShowFilter();
                Render();
            });
        _search.AddEventListener("input", _ => Render());
        ui.Commands.Register(OpenCommand, argument => Open(EquipmentSlots.OfKey(argument)), () => parts.Session.Current is not null && parts.Settings.DevMode);
        ui.Windows.Opened += opened =>
        {
            // The old openInventory sets the catalogue's filter back to All.
            if (opened.Id == InventoryMarkup.LayerId)
            {
                _filter = "all";
                ShowFilter();
            }
        };
        // Open while a battle goes on (GM5-51), its buttons are free again as soon as that is decided.
        parts.Session.Saved += () =>
        {
            if (IsOpen && _locked != parts.Session.InBattle)
                Render();
        };
        parts.Session.Closed += () => ui.Windows.Close(layer);
        // However it was closed, no picture is kept behind it.
        ui.Windows.Closed += closed =>
        {
            if (closed != layer)
                return;
            LetGo(_stills);
            _stills = [];
        };
    }

    UiElement Find(string id) => Layer.Descendants().First(e => e.Id == id);

    /// <summary>Whether the window is open.</summary>
    public bool IsOpen => _layer is not null && _parts is not null && _parts.Ui.Windows.IsOpen(_layer);

    /// <summary>
    /// The old "+" (5819–5826): the slot remembered (none without one), the search emptied, the list written, the window
    /// opened with the focus in the search. Logged with what it shows.
    /// </summary>
    public void Open(EquipmentSlot? slot = null)
    {
        var parts = _parts ?? throw new InvalidOperationException("the screen isn't attached");
        if (parts.Session.Current is null)
            return;
        _slot = slot;
        _search!.Value = "";
        Render();
        if (!IsOpen)
            parts.Ui.Windows.Open(Layer, _search);
        else
            _search.Focus();
        Log.Info("Catalogue", $"the item catalogue opened{(slot is { } s ? $" for the {EquipmentSlots.Label(s)} slot" : "")}: {Shown()}");
    }

    /// <summary>What the list shows, as the log says it: "N rows (filter F)" or "empty (filter F): &lt;its words&gt;".</summary>
    internal string Shown()
    {
        var empty = _list!.ElementChildren.FirstOrDefault(e => e.HasClass("spell-list-empty"));
        return empty is not null ? $"empty (filter {_filter}): {empty.TextContent.Trim('…')}" : $"{_list.ElementChildren.Count(e => e.HasClass("available-item"))} rows (filter {_filter})";
    }

    void ShowFilter()
    {
        foreach (var button in Layer.Descendants().Where(e => e.HasAttribute("data-item-picker-filter")))
        {
            var active = button.GetAttribute("data-item-picker-filter") == _filter;
            button.ToggleClass("is-active", active);
            button.SetAttribute("aria-pressed", active ? "true" : "false");
        }
    }

    /// <summary>The rules the window's rows follow, read once from the game's data (none without it).</summary>
    (ItemRules Items, SheetContext Context, CatalogueSamples Samples)? Rules()
    {
        var data = _parts!.Ui.Document.Files;
        if (data is null)
            return null;
        if (_rules is not { } rules || !ReferenceEquals(rules.Data, data))
        {
            var items = ItemRules.Read(data);
            if (items is null)
            {
                Log.Info("Catalogue", "the game's items can't be read: the catalogue shows nothing");
                return null;
            }
            _rules = rules = (data, items, items.Context(SheetContext.Plain.WithRaces(RaceCatalogue.Load(data))), new CatalogueSamples(items));
        }
        return (rules.Items, rules.Context, rules.Samples);
    }

    InventoryState? State()
    {
        if (_parts!.Session.Current is not { } save || Rules() is not { } rules)
            return null;
        return new InventoryState(rules.Items, save.Hero, rules.Context, _parts.Settings.DevMode, _parts.Session.InBattle);
    }

    /// <summary>The old <c>renderAvailableItems</c>: the list (<see cref="CatalogueMarkup.List"/>), each row's picture and button.</summary>
    internal void Render()
    {
        if (_parts is null || _list is null || State() is not { } state)
            return;
        var (html, rows) = CatalogueMarkup.List(state, Rules()!.Value.Samples, _filter, _slot, _search!.Value);
        var before = _stills;
        _stills = [];
        _locked = state.InBattle;
        Markup.SetInnerHtml(_list, html);
        var articles = _list.ElementChildren.Where(e => e.HasClass("available-item")).ToList();
        for (var i = 0; i < articles.Count; i++)
            Wire(articles[i], rows[i]);
        // After the new ones show: with the last still of all, those that were drawn would go too, and every row be drawn anew.
        LetGo(before);
    }

    void LetGo(List<UiElement> surfaces)
    {
        foreach (var surface in surfaces)
            Views.Hide(surface);
    }

    void Wire(UiElement article, CatalogueRow row)
    {
        foreach (var element in article.Descendants())
        {
            if (element.Tag == "surface" && row.Picture is { } picture)
            {
                Views.ShowStill(element, picture);
                _stills.Add(element);
            }
            else if (element.HasClass("available-spell-add"))
                element.AddEventListener("click", _ => Take(row));
        }
    }

    /// <summary>
    /// A row's button (4323–4345): the piece forged with the run's randomness (a weapon or armour type with the old forge
    /// rows' options; a masterwork at its level) or the item taken; none: nothing. Into the pack, saved; its details in the
    /// inventory, "&lt;name&gt; forged and added to your inventory" (or "added to your inventory") on its status line and in
    /// the log; the list written again after an Add.
    /// </summary>
    void Take(CatalogueRow row)
    {
        var parts = _parts!;
        // Nothing comes into the pack during a battle (GM5 step C2): the row's button is grey and says so.
        if (parts.Session.Current is null || parts.Session.InBattle || State() is not { } state)
            return;
        var forge = state.Items.Forge;
        var level = CatalogueMarkup.ForgeLevel(state, masterwork: row.Action == CatalogueAction.ForgeMasterwork);
        Func<double> random = parts.Random.Next;
        var item = row.Action == CatalogueAction.Add ? state.Items.Get(row.Key) : state.Items.Forged(() => row.Action switch
        {
            CatalogueAction.ForgeWeapon => forge.Generate(new ForgeWeaponOptions { Type = row.Key, Level = level, Source = "loot", RuneFillChance = 0.3 }, random),
            CatalogueAction.ForgeArmour => forge.GenerateArmor(new ForgeArmorOptions { Type = row.Key, Level = level, Source = "loot", RuneFillChance = 0.3 }, random),
            CatalogueAction.ForgeMasterwork => forge.GenerateMasterwork(row.Key, level, random),
            _ => null,
        });
        if (item is null)
            return;
        parts.Session.Change(save =>
        {
            var gear = save.Hero.GearOrEmpty;
            return save with { Hero = save.Hero with { Gear = gear with { Items = [.. gear.Items, item.Id] } } };
        });
        if (row.Action != CatalogueAction.Add)
            parts.Ui.Sound(SoundNames.ItemForged);
        parts.Ui.Commands.Run(InventoryScreen.DetailsCommand, item.Id);
        var message = row.Action == CatalogueAction.Add ? $"{item.Name} added to your inventory" : $"{item.Name} forged and added to your inventory";
        if (parts.Ui.Document.QuerySelector($"#{InventoryMarkup.StatusId}") is { } status)
            InventoryMarkup.SetStatus(status, message, "success");
        Log.Info("Catalogue", $"{message} ({item.Id})");
        if (row.Action == CatalogueAction.Add)
            Render();
    }
}
