using Statventure.Core;
using Statventure.Game.Data.World;
using Statventure.Game.Session;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Map;

/// <summary>
/// The map's window (GM4 step B8; Docs/Game/World.md, "The window" and "How it works", "B8"; <c>map.js</c>), opened by <c>open-map</c>. It shows the hero's
/// world and hands on what the player does: time and travel to <see cref="Travel"/>, the view to <see cref="Camera"/>. The land itself is
/// <see cref="View"/>'s, drawn in the window's <c>surface</c>.
/// </summary>
public sealed partial class MapScreen : IGameScreen
{
    /// <summary>The command that opens the window.</summary>
    public const string OpenCommand = "open-map";

    /// <summary>The screen's sheet in <c>ui.pak</c>.</summary>
    public const string Stylesheet = "ui/styles/map";

    // A click ends a trip only once so much of its picture was shown, in seconds: the click that began it is still on its way up (map.js 1332).
    const double FirstSkip = 0.12;

    GameParts? _parts;
    UiElement? _layer;
    IMapTravel? _travel;
    bool _seen;

    /// <summary>The time and the hero's travels: the saved world standing still, until a game gives another before <see cref="Attach"/> (GM4 steps D1 and D2).</summary>
    internal IMapTravel Travel
    {
        get => _travel ??= new StandingTravel(Parts.Session);
        set => _travel = value;
    }

    /// <summary>Where the view is; a test's own is set before <see cref="Attach"/>.</summary>
    internal IMapCamera Camera
    {
        get => _camera ??= new MapCamera(Continent.Regions);
        set => _camera = value;
    }

    /// <summary>What draws the land; set before <see cref="Attach"/> (GM4 step C3).</summary>
    internal IMapView View { get; set; } = new FlatMapView();

    /// <summary>The name of the weather where the hero is, at a minute; null: a clear sky, as it always is until the weather's rules come in (GM4 step A3).</summary>
    internal Func<WorldState, double, string?> Weather { get; set; } = (_, _) => null;

    /// <summary>The window (made at <see cref="Attach"/>).</summary>
    internal UiElement Layer => _layer ?? throw new InvalidOperationException("the screen isn't attached");

    GameParts Parts => _parts ?? throw new InvalidOperationException("the screen isn't attached");

    /// <summary>Whether the window is open.</summary>
    public bool IsOpen => _layer is { } layer && Parts.Ui.Windows.IsOpen(layer);

    public void Attach(GameParts parts)
    {
        _parts = parts;
        var ui = parts.Ui;
        ui.UseStylesheet(Stylesheet);
        _layer = Markup.Element(MapMarkup.Window);
        Listen();
        ui.Commands.Register(OpenCommand, _ => Open(), () => Travel.World is not null);
        ui.Document.AddEventListener<UiKeyboardEvent>("keydown", KeyDown);
        ui.Document.AddEventListener<UiKeyboardEvent>("keydown", KeepTab, capture: true);
        ui.Document.AddEventListener("resize", _ => KeepFocus());
        ui.Windows.Closed += layer =>
        {
            if (layer != _layer)
                return;
            Let();
            HideCaravans();
            View.Close();
            (_sight, _passed) = (null, null);
            // Who opens it next may be let in elsewhere: another character, or the same one with another class.
            _region = null;
        };
        Travel.Changed += ShowIfOpen;
        Travel.Said += Say;
        ListenToTheMouse(ui.Document);
        parts.Session.Saved += ShowIfOpen;
        parts.Session.Opened += () => Say(MapTexts.Roads);
        parts.Session.Closed += () => ui.Windows.Close(Layer);
    }

    void ShowIfOpen()
    {
        if (IsOpen)
            Show();
    }

    /// <summary>Opens the window with the view on the hero, the focus on its ×.</summary>
    public void Open()
    {
        if (IsOpen || Travel.World is null)
            return;
        if (!_seen)
        {
            // The camera is the world's, which isn't read before the map is needed.
            _seen = true;
            Camera.Changed += ShowView;
        }
        Show();
        Parts.Ui.Windows.Open(Layer, escape: Escape);
        View.Open(Find(MapMarkup.LandId));
        Parts.Ui.Document.UpdateLayout();
        Measure();
        Camera.Stand(Travel.World.Standing());
        Camera.Follow();
        Show();
        Log.Info("Map", $"the map opened: {Eyebrow.TextContent}, {Day.TextContent} {Clock.TextContent}, {Location.TextContent}");
    }

    /// <summary>Closes the window: a trip under way is made first, a journey pauses.</summary>
    public void Close()
    {
        Travel.Stop();
        Parts.Ui.Windows.Close(Layer);
    }

    void Escape()
    {
        if (Travel.Trip is not null)
            Travel.Stop();
        else if (!Caravans.Hidden)
            CloseCaravans();
        else
            Close();
    }

    // ---------- The mouse ----------

    void Listen()
    {
        foreach (var element in Layer.Descendants())
        {
            if (element.HasAttribute("data-map-close"))
                element.AddEventListener("click", _ => Close());
            else if (element.GetAttribute("data-map-speed") is { } speed)
                element.AddEventListener("click", _ => Travel.ChangeSpeed(double.Parse(speed, System.Globalization.CultureInfo.InvariantCulture)));
        }
        On(Pause, () =>
        {
            if (Travel.Travelling)
                Travel.Stop();
            else
                Travel.GoOn();
        });
        On(Cancel, () => Travel.Clear());
        On(Boat, () => Board(WorldTrip.ByBoat(Continent, Travel.World!, Travel.Traveller.Classes)));
        On(Carriage, () => Travel.SwitchCarriage());
        On(Caravan, OpenCaravans);
        On(Find("map-caravan-close"), () => CloseCaravans());
        On(ZoomIn, () => Camera.ZoomIn());
        On(ZoomOut, () => Camera.ZoomOut());
        On(Whole, () => Camera.WholeMap());
        On(Follow, () => Camera.Follow());
        Destinations.AddEventListener("click", e =>
        {
            if (Up(e.Target, "data-map-to") is { } button)
                Head(_offered[int.Parse(button.GetAttribute("data-map-to")!, System.Globalization.CultureInfo.InvariantCulture)].At);
        });
        List.AddEventListener("pointerover", Point);
        List.AddEventListener("focusin", Point);
        List.AddEventListener("click", e =>
        {
            if (Up(e.Target, "data-caravan-go") is { } button)
                Go(button.GetAttribute("data-caravan-go")!);
        });
        Layer.AddEventListener("click", Clicked);
    }

    // A click during a trip skips it; one on the map closes the caravan's list, or does what the map does.
    void Clicked(UiEvent e)
    {
        if (Travel.Trip is { } trip)
        {
            if (trip.Seconds * Travel.Shown > FirstSkip && Up(e.Target, "data-map-close") is null)
                Travel.Stop();
        }
        else if (e.Target is { } target && (target == Viewport || target.IsDescendantOf(Viewport)) && !OverTheList(target))
        {
            if (!Caravans.Hidden)
                HideCaravans();
            else
                ClickMap(e);
        }
    }

    static void On(UiElement button, Action pressed) => button.AddEventListener("click", _ => pressed());

    // The element itself or the nearest one round it with an attribute.
    static UiElement? Up(UiElement? element, string attribute)
    {
        while (element is not null && !element.HasAttribute(attribute))
            element = element.Parent;
        return element;
    }

    void Board(WorldTrip? trip)
    {
        if (trip is not null)
            Travel.Board(trip);
    }

    // ---------- The caravan's list ----------

    void OpenCaravans()
    {
        Caravans.Hidden = false;
        Text(CaravanSays, MapTexts.CaravanHint);
        Show();
        Parts.Ui.Document.UpdateLayout();
        Find("map-caravan-close").Focus();
    }

    void CloseCaravans()
    {
        HideCaravans();
        Parts.Ui.Document.UpdateLayout();
        Caravan.Focus();
    }

    void HideCaravans()
    {
        if (Caravans.Hidden)
            return;
        Caravans.Hidden = true;
        Point((WorldCaravanTrip?)null);
        Camera.Follow();
    }

    // In a low window the list lies over the header and the buttons too (map.css, GM4-100), not only over the map. Under another window it covers nothing
    // that could be pressed.
    bool ListCovers
    {
        get
        {
            if (Caravans.Hidden || Parts.Ui.Windows.Top != _layer)
                return false;
            var (list, map) = (Caravans.GetBoundingClientRect(), Viewport.GetBoundingClientRect());
            return list.Top < map.Top || list.Bottom > map.Bottom;
        }
    }

    // Tab stays in a list that covers buttons, so that nobody presses one they can't see.
    void KeepTab(UiKeyboardEvent e)
    {
        if (e.Key != "Tab" || e.CtrlKey || e.AltKey || e.MetaKey || !ListCovers)
            return;
        var controls = Caravans.Descendants().Where(c => c.Tag == "button" && c.IsFocusable).ToList();
        var at = Parts.Ui.Document.FocusedElement is { } focused ? controls.IndexOf(focused) : -1;
        if (at >= 0 && at != (e.ShiftKey ? 0 : controls.Count - 1))
            return;
        var next = controls[e.ShiftKey ? ^1 : 0];
        next.Focus();
        // As Tab does by itself: the list may be longer than its box.
        next.ScrollFocusedIntoView();
        e.PreventDefault();
    }

    // The window made lower with the list open: the focus may be on a button that is covered now.
    void KeepFocus()
    {
        if (ListCovers && !(Parts.Ui.Document.FocusedElement?.IsDescendantOf(Caravans) ?? false))
            Find("map-caravan-close").Focus();
    }

    void Point(UiEvent e)
    {
        if (Up(e.Target, "data-to") is { } row && !row.HasClass("is-previewed"))
            Point(_trips.FirstOrDefault(t => t.To == row.GetAttribute("data-to")));
    }

    void Point(WorldCaravanTrip? trip)
    {
        foreach (var row in List.ElementChildren)
            row.ToggleClass("is-previewed", trip is not null && row.GetAttribute("data-to") == trip.To);
        View.Point(trip);
        if (trip is not null)
            Camera.Frame([trip.Way.Start, .. trip.Way.Points], RoadMargin, Math.Max(0, Caravans.GetBoundingClientRect().Right - Viewport.GetBoundingClientRect().Left));
    }

    void Go(string to)
    {
        // Its button is off without the fare. The list goes when the trip has begun (ShowCaravans).
        Board(WorldTrip.ByCaravan(Continent, Travel.Routes, Travel.World!, to, Travel.Traveller.Classes));
    }

    // ---------- The keys ----------

    /// <summary>
    /// The old listener's conditions (<c>map.js</c> 1417–1441): not with Ctrl, Alt or Meta, not in a field, not under another window. New: the arrows always move
    /// the view, and Space only ever pauses the journey and takes it up again, never pressing the button that has the focus (GM4-28).
    /// </summary>
    void KeyDown(UiKeyboardEvent e)
    {
        if (e.DefaultPrevented || e.CtrlKey || e.AltKey || e.MetaKey || InField(e.Target) || Parts.Ui.Windows.Top is { } top && top != _layer)
            return;
        var key = e.Key.ToLowerInvariant();
        if (!IsOpen)
        {
            // M does what the sheet's Map button does.
            if (key == MapKeys.Map && !e.Repeat && Parts.Ui.Document.GetElementById("map-open-button") is { } map && Pressable(map))
                Press(map, e);
            return;
        }
        if (key == " ")
            e.PreventDefault();
        if (MapKeys.Pan(e) is var (x, y))
        {
            if (Travel.Trip is not null)
                return;
            Camera.Pan(x, y);
            e.PreventDefault();
            return;
        }
        if (e.Repeat)
            return;
        if (key == MapKeys.Map)
        {
            Close();
            e.PreventDefault();
            return;
        }
        // Enter presses the mark that has the focus, as it does a button.
        if (key == "enter" && (Up(e.Target, "data-map-place") ?? Up(e.Target, "data-map-hero")) is { } mark)
        {
            Press(mark, e);
            return;
        }
        var button = MapKeys.ButtonFor(e) is { } id ? Find(id) : Destinations.ElementChildren.FirstOrDefault(b => b.GetAttribute("data-map-hotkey") == key);
        if (button is not null && Pressable(button))
            Press(button, e);
    }

    static void Press(UiElement button, UiKeyboardEvent e)
    {
        e.PreventDefault();
        button.Click();
    }

    // Neither off nor away, nor under the caravan's list.
    bool Pressable(UiElement button) =>
        !button.IsDisabled && button.GetClientRects().Count > 0 && (Caravans.Hidden || !Caravans.GetBoundingClientRect().Contains(button.GetBoundingClientRect().Center));

    static bool InField(UiElement? element)
    {
        for (; element is not null; element = element.Parent)
            if (element.Tag is "input" or "textarea" or "select" || element.GetAttribute("contenteditable") is { } edits && edits != "false")
                return true;
        return false;
    }
}
