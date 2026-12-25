using System.Globalization;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Sounds;
using Statventure.Game.Ui;
using Statventure.UI.Dom;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// A tab of a shop's window: its key, its word, and the workspace's <c>data-mode</c> while it is shown, by which the stylesheets lay
/// out the panels ("buy", "sell" …; the key itself where none is given).
/// </summary>
sealed record ShopTab(string Key, string Text, string? Layout = null)
{
    public string Layout { get; } = Layout ?? Key;
}

/// <summary>
/// The window every shop has (GM6-P11; step B2; the old <c>#shop-modal</c>, <c>old-game/index.html</c> 826–848, and its
/// sisters): the room behind it, the heading with the purse, the tabs, what is on offer and when new goods come, the
/// details beside the list, and the line for messages. What stands in them is each shop's own; what all share is here: a row
/// pointed at or focused shows its details, the focus stays in the window when a click writes the list again (fault T 7), and a
/// message moves nothing (fault A 22: the line has its room in <c>shop.css</c>).
/// </summary>
sealed class ShopFrame
{
    /// <summary>What the painted rooms change in the windows' layout: a sheet of its own, after the shops'.</summary>
    internal const string RoomsStylesheet = "ui/styles/shop-rooms";

    readonly GameUi _ui;
    readonly IReadOnlyList<ShopTab> _tabs;
    readonly HashSet<UiElement> _pictured = [];
    bool _givingFocusBack;
    readonly UiElement _eyebrow, _title, _purse, _description, _refresh, _listTitle, _status;

    /// <param name="prefix">What the window's ids begin with: "shop" gives <c>shop-modal</c>, <c>shop-title</c> …</param>
    /// <param name="closeLabel">What closing it is called to a screen reader.</param>
    /// <param name="tabsLabel">What the tabs are called to a screen reader.</param>
    /// <param name="rooms">The settlement's painted rooms, one of which stands behind the window.</param>
    public ShopFrame(GameUi ui, TownRooms rooms, string prefix, string closeLabel, string tabsLabel, IReadOnlyList<ShopTab> tabs)
    {
        (_ui, _tabs) = (ui, tabs);
        ui.UseStylesheet(RoomsStylesheet);
        Layer = Markup.Element(MarkupOf(prefix, closeLabel, tabsLabel, tabs));
        UiElement Find(string id) => Layer.Descendants().First(e => e.Id == $"{prefix}-{id}");
        (_eyebrow, _title, _purse) = (Find("eyebrow"), Find("title"), Find("purse"));
        (_description, _refresh, _listTitle, _status) = (Find("description"), Find("refresh"), Find("list-title"), Find("status"));
        (Hall, Toolbar) = (Layer.Descendants().First(e => e.HasClass("shop-hall")), Layer.Descendants().First(e => e.HasClass("shop-toolbar")));
        (Workspace, Detail, List) = (Find("workspace"), Find("detail"), Find("stock-list"));
        Room = rooms.SceneIn(Find("scene"));
        foreach (var close in Layer.Descendants().Where(e => e.HasAttribute("data-shop-close")))
            close.AddEventListener("click", _ => Close());
        foreach (var tab in tabs)
            TabOf(tab.Key).AddEventListener("click", _ =>
            {
                Say("");
                ShowTab(tab.Key);
                TabChosen?.Invoke(tab.Key);
            });
        // Also what the window itself moves the keyboard's focus to is brought into view, as a browser's focus() does and the engine's
        // doesn't; a list written again stays where it was.
        Layer.AddEventListener("focusin", e =>
        {
            if (!_givingFocusBack && e.Target is { } reached && reached.Matches(":focus-visible"))
                reached.ScrollFocusedIntoView();
        }, capture: true);
        var sizes = new UiResizeObserver(ui.Document, _ => KeepMessageClear(said: false));
        foreach (var part in (UiElement[])[Hall, .. Hall.ElementChildren.Where(part => !part.HasClass("shop-scene"))])
            sizes.Observe(part, ResizeObserverBox.BorderBox);
        List.AddEventListener("mouseover", Point);
        List.AddEventListener("focusin", Point);
        // However it was closed, one leaves by the door, and no picture goes on turning behind it.
        ui.Windows.Closed += closed =>
        {
            if (closed != Layer)
                return;
            ui.Sound(SoundNames.ShopDoor);
            LetGo(Pictured(Layer));
            Room.Close();
            List.ClearChildren();
            Detail.ClearChildren();
        };
        Mode = tabs[0].Key;
    }

    static string MarkupOf(string prefix, string closeLabel, string tabsLabel, IReadOnlyList<ShopTab> tabs) => $"""
        <div class="modal-layer" id="{prefix}-modal" hidden>
          <button class="modal-backdrop" type="button" data-shop-close aria-label="{E(closeLabel)}"></button>
          <section class="spellbook-dialog shop-dialog shop-hall" role="dialog" aria-modal="true" aria-labelledby="{prefix}-title">
            <div class="shop-scene" id="{prefix}-scene" aria-hidden="true"></div>
            <header class="dialog-header shop-header">
              <div><p class="eyebrow" id="{prefix}-eyebrow"></p><h2 id="{prefix}-title"></h2></div>
              <div class="shop-purse"><span>Your purse</span><strong id="{prefix}-purse"></strong></div>
              <button class="modal-close" type="button" data-shop-close aria-label="{E(closeLabel)}">×</button>
            </header>
            <div class="shop-toolbar">
              <div class="shop-mode-tabs" id="{prefix}-mode-tabs" role="group" aria-label="{E(tabsLabel)}">
                {string.Concat(tabs.Select(tab => $"<button id=\"{prefix}-{tab.Key}-mode\" type=\"button\" data-shop-tab=\"{tab.Key}\" aria-pressed=\"false\">{E(tab.Text)}</button>"))}
              </div>
              <div class="shop-meta"><p id="{prefix}-description"></p><p id="{prefix}-refresh"></p></div>
            </div>
            <div class="shop-workspace" id="{prefix}-workspace" data-mode="{tabs[0].Layout}">
              <section class="shop-detail-panel" aria-label="Item details"><div class="shop-detail" id="{prefix}-detail"></div></section>
              <section class="shop-list-panel" aria-labelledby="{prefix}-list-title"><h3 class="shop-list-title" id="{prefix}-list-title"></h3><div class="shop-stock-list" id="{prefix}-stock-list"></div></section>
            </div>
            <p class="shop-status" id="{prefix}-status" role="status" aria-live="polite"></p>
          </section>
        </div>
        """;

    /// <summary>The window.</summary>
    public UiElement Layer { get; }

    /// <summary>The dialog itself, for what lies over all of it.</summary>
    public UiElement Hall { get; }

    /// <summary>The room behind it all.</summary>
    public RoomScene Room { get; }

    /// <summary>The line of the tabs; a shop's own button is added at its end.</summary>
    public UiElement Toolbar { get; }

    /// <summary>The two panels; a shop's own panel is added here.</summary>
    public UiElement Workspace { get; }

    /// <summary>What the details stand in, and the list's rows.</summary>
    public UiElement Detail { get; }
    public UiElement List { get; }

    /// <summary>The tab shown.</summary>
    public string Mode { get; private set; }

    /// <summary>The entry (<c>data-shop-entry</c>) whose details are shown; null: none yet.</summary>
    public string? Previewed { get; set; }

    /// <summary>The item pictures (GM3-P36): none until the live views.</summary>
    public IItemViews Views { get; set; } = NoItemViews.Instance;

    /// <summary>The cauldron's and the anvil's pictures: none until the live views.</summary>
    public IFixtureViews Fixtures { get; set; } = NoFixtureViews.Instance;

    /// <summary>What Escape does before it closes the window (an open card goes first); true when it did something.</summary>
    public Func<bool>? BeforeEscape { get; set; }

    /// <summary>A tab was pressed and is shown.</summary>
    public event Action<string>? TabChosen;

    /// <summary>Another row was pointed at or focused: its details are asked for.</summary>
    public event Action<string>? RowPointedAt;

    public bool IsOpen => _ui.Windows.IsOpen(Layer);

    public UiElement TabOf(string key) => Toolbar.Descendants().First(e => e.GetAttribute("data-shop-tab") == key);

    /// <summary>
    /// Opens the window on its first tab, without a message; <paramref name="write"/> fills it before it is seen. Behind it stands the
    /// room of <paramref name="shop"/>, none where null.
    /// </summary>
    public void Open(ShopKind? shop, Action write)
    {
        Say("");
        Room.Open(shop);
        ShowTab(_tabs[0].Key);
        write();
        _ui.Windows.Open(Layer, escape: () =>
        {
            if (BeforeEscape?.Invoke() != true)
                Close();
        });
    }

    public void Close() => _ui.Windows.Close(Layer);

    public void ShowTab(string key)
    {
        (Mode, Previewed) = (key, null);
        Workspace.SetAttribute("data-mode", _tabs.First(tab => tab.Key == key).Layout);
        foreach (var tab in _tabs)
        {
            TabOf(tab.Key).ToggleClass("is-active", tab.Key == key);
            TabOf(tab.Key).SetAttribute("aria-pressed", tab.Key == key ? "true" : "false");
        }
    }

    /// <summary>The heading and the line under it; <paramref name="titleHtml"/> is markup, the others words.</summary>
    public void ShowHead(string eyebrow, string titleHtml, string purse, string description, string refresh)
    {
        (_eyebrow.TextContent, _purse.TextContent, _description.TextContent) = (eyebrow, purse, description);
        Markup.SetInnerHtml(_title, titleHtml);
        ShowNextGoods(refresh);
    }

    /// <summary>The countdown to the next goods, which the clock moves.</summary>
    public void ShowNextGoods(string words) => _refresh.TextContent = words;

    /// <summary>
    /// Writes the list again. What was previewed and is gone gives way to the first entry (GM6-33). The list stays scrolled where it
    /// was, and the focus, if it was in it, goes to the same button of the same row, else to the row, else to the row now in its
    /// place (not to its button: a second press of the key must not sell something else), else to the tab. The focus given back this
    /// way doesn't change whose details are shown.
    /// </summary>
    /// <param name="itemOf">The item an entry is, for its picture.</param>
    public void ShowList(string title, string html, Func<string, GameItem?> itemOf)
    {
        _listTitle.TextContent = title;
        var before = Pictured(List);
        _givingFocusBack = true;
        FocusKept.OverRows(List, "data-shop-entry", () => Markup.SetInnerHtml(List, html), otherwise: TabOf(Mode));
        _givingFocusBack = false;
        foreach (var written in Rows)
            if (EntryOf(written) is { } entry && itemOf(entry) is { } item)
                foreach (var surface in Surfaces(written).Where(_pictured.Add))
                    Views.ShowStill(surface, item);
        LetGo(before);
        if (Previewed is not null && !Rows.Exists(written => EntryOf(written) == Previewed))
            Previewed = Rows.Select(EntryOf).FirstOrDefault(entry => entry is not null);
    }

    /// <summary>Writes the details of an item, from their top; <paramref name="wearer"/> is whose build a piece of armour is shown on.</summary>
    public void ShowDetail(string html, GameItem? item = null, LookHero? wearer = null)
    {
        LetGo(Pictured(Detail));
        Markup.SetInnerHtml(Detail, html);
        Detail.ScrollTop = 0;
        foreach (var row in Rows)
            row.ToggleClass("is-previewed", Previewed is not null && EntryOf(row) == Previewed);
        if (item is null)
            return;
        foreach (var surface in Surfaces(Detail).Where(_pictured.Add))
            Views.ShowLarge(surface, item, wearer);
    }

    /// <summary>
    /// Writes a part of a shop's own again (a box before the cauldron): the pictures it had are let go, and each <c>surface</c> that
    /// names an item (<c>data-item</c>) shows it, still, until the part is written again or the window closes.
    /// </summary>
    public void ShowPart(UiElement part, string html, Func<string, GameItem?> itemOf)
    {
        LetGo(Pictured(part));
        Markup.SetInnerHtml(part, html);
        foreach (var surface in Surfaces(part))
            if (surface.GetAttribute("data-item") is { } id && itemOf(id) is { } item && _pictured.Add(surface))
                Views.ShowStill(surface, item);
    }

    /// <summary>The message under the panels (<paramref name="state"/>: <c>success</c>, <c>error</c> or none); an empty one leaves its line free.</summary>
    public void Say(string message, string state = "")
    {
        _status.TextContent = message;
        _status.ClassName = "shop-status" + (state.Length > 0 ? " is-" + state : "");
        KeepMessageClear(said: true);
    }

    /// <summary>
    /// Where the window is too low and scrolls as a whole, its last line, the message, would be below its edge: there it stays at the edge
    /// (GM6-162; <c>shop-rooms.css</c>, <c>is-scrolling</c>; a pixel is no scrolling but the rounding of the parts). What the keyboard goes to
    /// stays clear of it, and what has the focus when it comes, the button just pressed, moves out from under it. Not whenever a part's size
    /// changes: the details grow and shrink under the pointer, and the window would run away from it.
    /// </summary>
    void KeepMessageClear(bool said)
    {
        if (!IsOpen)
            return;
        var scrolls = Hall.ScrollHeight > Hall.ClientHeight + 1;
        var comes = scrolls && (said || !Hall.HasClass("is-scrolling"));
        Hall.ToggleClass("is-scrolling", scrolls);
        var (inside, message) = (Hall.GetBoundingClientRect(), _status.GetBoundingClientRect());
        var covers = scrolls && _status.TextContent.Length > 0;
        // The focus's ring too (6 px).
        var clear = message.Height + 8;
        Hall.SetStyle("scroll-padding-bottom", covers ? string.Create(CultureInfo.InvariantCulture, $"{clear:0.##}px") : null);
        if (covers && comes && _ui.Document.FocusedElement is { } focused && focused.IsDescendantOf(Hall)
            && focused.GetBoundingClientRect() is var at && at.Top < inside.Bottom && at.Bottom > message.Bottom - clear)
            focused.ScrollIntoView(ScrollAlign.Nearest);
    }

    void Point(UiEvent e)
    {
        if (_givingFocusBack || RowOf(e.Target) is not { } row || row.GetAttribute("data-shop-entry") is not { } entry || entry == Previewed)
            return;
        Previewed = entry;
        RowPointedAt?.Invoke(entry);
    }

    List<UiElement> Rows => [.. List.ElementChildren.Where(e => e.HasClass("shop-row"))];

    UiElement? RowOf(UiElement? element)
    {
        while (element is not null && element.Parent != List)
            element = element.Parent;
        return element?.HasClass("shop-row") == true ? element : null;
    }

    static string? EntryOf(UiElement row) => row.GetAttribute("data-shop-entry");

    static IEnumerable<UiElement> Surfaces(UiElement within) => within.Descendants().Where(e => e.Tag == "surface").ToList();

    /// <summary>The surfaces in <paramref name="within"/> that show a picture, for <see cref="LetGo"/>.</summary>
    List<UiElement> Pictured(UiElement within) => [.. Surfaces(within).Where(_pictured.Remove)];

    /// <summary>
    /// Lets pictures go. What is written again lets its old ones go after it shows the new: with the last still of all, those that were
    /// drawn would go too (<see cref="Render3D.StillPictures"/>), and every row would be dark for a moment and drawn anew.
    /// </summary>
    void LetGo(List<UiElement> surfaces)
    {
        foreach (var surface in surfaces)
            Views.Hide(surface);
    }
}
