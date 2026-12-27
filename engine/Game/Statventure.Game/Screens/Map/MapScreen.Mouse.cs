using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Races;
using Statventure.Game.Data.World;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Map;

/// <summary>The view and the mouse on it (GM4 step C2): what <see cref="MapInput"/> and <see cref="MapCamera"/> decide, tied to the window.</summary>
public sealed partial class MapScreen
{
    // The land left round a way that is framed, in the continent's units: a trip's, and a road the player points at in the caravan's list (map.js 1065 and 1186).
    const double TripMargin = 700, RoadMargin = 500;

    IMapCamera? _camera;
    MapInput? _input;
    MapOverlay? _marks;
    UiResizeObserver? _resized;
    WorldTrip? _trip;
    int _timer;
    bool _passing;
    double? _passed;

    SheetContext? _races;
    SheetContext Races => _races ??= SheetContext.Plain.WithRaces(RaceCatalogue.Load(Parts.Ui.Document.Files!));

    MapInput Input => _input ??= new(Camera, to => Steers ? Head(to, steered: true) : Drop());

    /// <summary>The hero can be sent somewhere now: nothing keeps them, and they aren't carried.</summary>
    bool Steers => IsOpen && Travel is { Works: true, Stands: false, Trip: null } && Parts.Session.Current is { Hero.Hp: > 0 };

    void ListenToTheMouse(UiDocument document)
    {
        _marks = new(Find(MapMarkup.MarksId), document);
        _resized = new(document, _ => Measure());
        _resized.Observe(Viewport, ResizeObserverBox.DevicePixelContentBox);
        Viewport.AddEventListener<UiPointerEvent>("pointerdown", e =>
        {
            if (OverTheList(e.Target) || Travel.Trip is not null)
                return;
            var (x, y) = InView(e);
            if (!Input.Press(e.Button, x, y, Steers))
                return;
            if (Input.Grip == MapGrip.Held)
                _timer = document.SetTimeout(LookAgain, MapInput.Hold);
            else
            {
                document.Input.SetPointerCapture(Viewport);
                e.PreventDefault();
            }
            ShowGrip();
        });
        document.AddEventListener<UiPointerEvent>("pointermove", e =>
        {
            if (Input.Grip == MapGrip.None)
                return;
            if (e.Buttons == 0)
            {
                Let();
                return;
            }
            var (x, y) = InView(e);
            Input.Move(x, y);
        });
        foreach (var type in new[] { "pointerup", "pointercancel", "blur", "visibilitychange" })
            document.AddEventListener(type, _ => Let());
        Viewport.AddEventListener("lostpointercapture", _ => Let());
        Viewport.AddEventListener("contextmenu", e =>
        {
            if (!OverTheList(e.Target))
                e.PreventDefault();
        });
        Viewport.AddEventListener<UiWheelEvent>("wheel", e =>
        {
            // Over the caravan's list it scrolls the list; the old map zoomed there too.
            if (OverTheList(e.Target))
                return;
            e.PreventDefault();
            if (Travel.Trip is not null)
                return;
            var (x, y) = InView(e);
            Input.Wheel(e.DeltaX, e.DeltaY, e.ShiftKey, x, y);
        });
    }

    bool OverTheList(UiElement? target) => target is not null && (target == Caravans || target.IsDescendantOf(Caravans));

    (double X, double Y) InView(UiMouseEvent e)
    {
        var box = Viewport.GetBoundingClientRect();
        return (e.ClientX - box.X, e.ClientY - box.Y);
    }

    void LookAgain()
    {
        var steering = Input.Grip == MapGrip.Steering;
        Input.Look();
        if (Input.Grip != MapGrip.Steering)
            return;
        if (!steering)
        {
            Parts.Ui.Document.Input.SetPointerCapture(Viewport);
            ShowGrip();
        }
        _timer = Parts.Ui.Document.SetTimeout(LookAgain, MapInput.Again);
    }

    bool Drop()
    {
        Let();
        return false;
    }

    // Whatever the mouse held is let go.
    void Let()
    {
        if (Input.Grip == MapGrip.None)
            return;
        Input.Let();
        Parts.Ui.Document.ClearTimeout(_timer);
        Parts.Ui.Document.Input.ReleasePointerCapture(Viewport);
        ShowGrip();
    }

    // The closed gauntlet while something is held (map.css, GM4-42).
    void ShowGrip()
    {
        Viewport.ToggleClass("is-panning", Input.Grip == MapGrip.Panning);
        Viewport.ToggleClass("is-steering", Input.Grip == MapGrip.Steering);
    }

    // ---------- What a click does ----------

    /// <summary>A click on the map, or Enter on one of its marks: the hero's own pauses the journey and takes it up again, a place or a point sends them there.</summary>
    void ClickMap(UiEvent e)
    {
        if (e is UiMouseEvent { Detail: > 0 } && Input.Swallows() || !Steers)
            return;
        if (Up(e.Target, "data-map-hero") is not null)
        {
            if (Travel.World!.Destination is null)
                Say(MapTexts.NowhereToGo);
            else if (Travel.Travelling)
                Travel.Stop();
            else
                Travel.GoOn();
        }
        else if (Up(e.Target, "data-map-place")?.GetAttribute("data-map-place") is { } id && _marks!.PlaceAt(id) is { } place)
            Head(place);
        else if (e is UiMouseEvent mouse)
        {
            var (x, y) = InView(mouse);
            Head(Camera.Look.ToLand(x, y));
        }
    }

    /// <summary>
    /// The hero is to go to a point: into the settlement it lies in, if they have been in its region. A journey there that pauses goes on. Water, and ground no
    /// way leads to, is refused in the line below the map.
    /// </summary>
    /// <returns>Whether they go there.</returns>
    bool Head(WorldPoint to, bool steered = false)
    {
        var world = Travel.World!;
        var ground = Continent.GroundAt(to, default, Travel.Traveller.Classes);
        if (!ground.Passable)
        {
            Say(MapTexts.NoGround(Continent, to));
            return false;
        }
        if (ground.Zone.Kind == ContinentZoneKind.Town && world.Entered.Contains(ground.Region.Id))
            to = ground.Region.ToContinent(ground.Place!.At);
        if (IsGoal(to))
        {
            if (!Travel.Travelling)
                Travel.GoOn();
            return true;
        }
        Say(MapTexts.RouteSet);
        Travel.SetOut(to, steered);
        return IsGoal(to);
    }

    bool IsGoal(WorldPoint to) => Travel.World?.Destination is { } goal && Math.Abs(goal.X - to.X) < 0.5 && Math.Abs(goal.Y - to.Y) < 0.5;

    // ---------- The view ----------

    // The view's size, whenever it may be another: the window's, the page's zoom, a line more below the map.
    void Measure()
    {
        if (!IsOpen)
            return;
        var box = Viewport.GetBoundingClientRect();
        Camera.Resize(box.Width, box.Height);
    }

    // A trip is framed while it lasts, a caravan's by its road, a boat's by its two ports; after it the view goes back to the hero (map.js 1065–1113).
    void FollowTheHero(WorldPoint hero)
    {
        var trip = Travel.Trip;
        if (trip == _trip)
        {
            Camera.Stand(hero);
            return;
        }
        _trip = trip;
        Camera.Stand(hero);
        if (trip is null)
        {
            Camera.Settle();
            return;
        }
        Let();
        var course = trip.Course(Continent);
        Camera.Frame(trip.Road is null ? [course[0], course[^1]] : course, TripMargin);
    }

    // The view goes after the hero a little every frame, only as long as it isn't there.
    void GoAfter()
    {
        if (_passing || !Camera.Moving)
            return;
        _passing = true;
        Parts.Ui.Document.RequestAnimationFrame(now =>
        {
            _passing = false;
            if (!IsOpen || !Camera.Moving)
            {
                _passed = null;
                return;
            }
            var seconds = _passed is { } before ? (now - before) / 1000 : 1 / 60.0;
            _passed = now;
            Camera.Pass(seconds);
            if (!Camera.Moving)
                _passed = null;
            GoAfter();
        });
    }

    void ShowView()
    {
        if (!IsOpen || Parts.Session.Current is not { } save || Travel.World is not { } world)
            return;
        var trip = Travel.Trip;
        var look = Camera.Look;
        ShowCamera(trip is not null);
        var focused = Parts.Ui.Document.FocusedElement is { } element && element.IsDescendantOf(Find(MapMarkup.MarksId)) ? element : null;
        _marks!.Show(Continent, world.Entered, look, new(trip is null ? world.Standing() : null, world.Destination, Travel.Travelling, ActorRules.RaceOf(save.Hero, Races)?.Emblem, !Steers));
        // The marks were made anew, or the one in focus is out of view: the focus goes to the same place's, or to the map.
        if (focused is not null && (focused.Hidden || !focused.IsDescendantOf(Viewport)))
            (focused.GetAttribute("data-map-place") is { } id && _marks.MarkOf(id) is { } same ? same : Viewport).Focus();
        var sight = new MapSight(world, Travel.ShownMinute, trip, Travel.Shown, look);
        if (sight != _sight)
            View.Show((_sight = sight).Value);
        GoAfter();
    }
}
