using System.Globalization;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.World;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Map;

/// <summary>
/// What the window says of the world (<c>map.js</c> 484–521 and 556–690). It is looked through whenever something may have changed, many times a second on a
/// journey, and only what is different is written: so a list keeps its scrolling and its focus, and nothing is drawn again for nothing.
/// </summary>
public sealed partial class MapScreen
{
    readonly Dictionary<string, UiElement> _found = [];
    IReadOnlyList<MapDestination> _offered = [];
    IReadOnlyList<WorldCaravanTrip> _trips = [];
    WorldTables? _tables;
    WorldTime? _time;
    ContinentRegion? _region;
    MapSight? _sight;

    /// <summary>How often something in the window was written, for the tests.</summary>
    internal int Writes { get; private set; }

    Continent Continent => Parts.Session.Continent ?? throw new InvalidOperationException("there is no world");

    // The window's parts, each looked up once.
    UiElement Find(string id) => _found.TryGetValue(id, out var element) ? element : _found[id] = Layer.Descendants().First(e => e.Id == id);

    UiElement Eyebrow => Find("map-region-eyebrow");
    UiElement Day => Find("map-day");
    UiElement Clock => Find("map-clock");
    UiElement Location => Find("map-location");
    UiElement Level => Find("map-zone-level");
    UiElement Viewport => Find("map-viewport");
    UiElement Pause => Find("map-pause");
    UiElement Cancel => Find("map-cancel");
    UiElement Boat => Find("map-boat");
    UiElement Carriage => Find("map-carriage");
    UiElement Caravan => Find("map-caravan");
    UiElement Caravans => Find("map-caravan-panel");
    UiElement CaravanSays => Find("map-caravan-status");
    UiElement List => Find("map-caravan-list");
    UiElement ZoomIn => Find("map-zoom-in");
    UiElement ZoomOut => Find("map-zoom-out");
    UiElement Whole => Find("map-fit");
    UiElement Follow => Find("map-follow");
    UiElement Destinations => Find("map-destinations");

    /// <summary>Writes the line below the map.</summary>
    void Say(string text) => Text(Find("map-status"), text);

    void Show()
    {
        if (Parts.Session.Current is not { } save || Travel.World is not { } world)
            return;
        var traveller = Travel.Traveller;
        var standing = world.Standing();
        var ground = Continent.GroundAt(standing, traveller.Bonus, traveller.Classes);
        var town = ground.Zone.Kind == ContinentZoneKind.Town ? ground.Place : null;
        var trip = Travel.Trip;
        var fallen = save.Hero.Hp <= 0;
        // Nothing can be done at all; and nothing that takes the hero somewhere.
        var locked = Travel.Stands || trip is not null || !Travel.Works;
        var stays = Travel.Stands || fallen;

        ShowRegion(ground.Region, traveller.Classes);
        ShowTime(world, locked);

        Text(Location, MapTexts.Location(ground));
        Text(Find("map-zone"), ground.Zone.Name);
        Text(Level, MapTexts.Level(ground.Zone));

        var journey = world.Destination is not null ? Travel.Routes.Along(standing, world.Route, traveller) : null;
        Text(Find("map-instructions"), MapTexts.Instructions(Travel.Stands, fallen, journey, Travel.Travelling, Travel.ShownMinute));
        Text(Pause, MapTexts.Pause(world.Destination is not null, Travel.Travelling));
        Offer(Pause, true, world.Destination is not null && !locked && !fallen);
        Offer(Cancel, true, world.Destination is not null && !locked);
        foreach (var button in Destinations.ElementChildren)
            Offer(button, true, !locked && !fallen);

        var boat = WorldTrip.ByBoat(Continent, world, traveller.Classes);
        Offer(Boat, boat is not null && !stays && !Travel.Travelling, !locked);
        Name(Boat, MapTexts.Boat(boat));
        ShowCarriage(world, ground, locked);
        ShowCaravans(save.Hero.Purse, world, town is { Kind: WorldNames.CastleCity } ? town : null, traveller.Classes, stays, locked);
        ShowCamera(trip is not null);

        var sight = new MapSight(world, Travel.ShownMinute, trip, Travel.Shown);
        if (IsOpen && sight != _sight)
            View.Show((_sight = sight).Value);
    }

    void ShowRegion(ContinentRegion region, IReadOnlySet<string>? classes)
    {
        if (region == _region)
            return;
        _region = region;
        Text(Eyebrow, MapTexts.Region(region.Record));
        Html(Find("map-title"), MapMarkup.Title(region.Record));
        _offered = MapDestination.Of(Continent, Tables.Links.Values, region, classes);
        // The focus goes to the map, not on to another region's button in the same place.
        var focused = Parts.Ui.Document.FocusedElement is { } focus && focus.IsDescendantOf(Destinations);
        Html(Destinations, MapMarkup.Destinations(_offered));
        if (focused)
            Viewport.Focus();
    }

    WorldTables Tables => _tables ??= WorldTables.Load(Parts.Ui.Document.Files!);

    void ShowTime(WorldState world, bool locked)
    {
        var minute = Travel.ShownMinute;
        Text(Day, (_time ??= new(Tables.Seasons)).DateOf(minute).ToString());
        Text(Clock, WorldTime.ClockOf(minute));
        Text(Find("map-light-label"), MapTexts.Light(minute, Weather(world, minute)));
        for (var i = 0; i < WorldState.TimeSpeeds.Count; i++)
        {
            var button = Find(MapKeys.All[i].Button);
            Pressed(button, world.TimeSpeed == WorldState.TimeSpeeds[i]);
            Offer(button, true, !locked);
        }
    }

    void ShowCarriage(WorldState world, ContinentGround ground, bool locked)
    {
        var carriage = world.Carriage;
        var refusal = carriage is null ? MapTexts.CarriageUnowned
            : carriage.ParkedAt is { } port ? MapTexts.CarriageWaits(Continent.Place(port)?.Name ?? "the port") : ground.CarriageRefusal;
        var on = carriage is { On: true };
        Offer(Carriage, carriage is not null, !locked && (on || refusal is null));
        Pressed(Carriage, on);
        Name(Carriage, on ? MapTexts.CarriageIsOn : refusal ?? MapTexts.CarriageIsOff);
    }

    void ShowCaravans(Data.Actors.Purse purse, WorldState world, WorldPlace? city, IReadOnlySet<string>? classes, bool stays, bool locked)
    {
        var another = city is not null && world.Caravans.Any(id => id != city.Id);
        Offer(Caravan, city is not null && !stays, another && !locked && !Travel.Travelling);
        Name(Caravan, city is null ? MapTexts.CaravanFromCastles : another ? MapTexts.CaravanOpen : MapTexts.CaravanNeedsAnother);
        // The list goes with what it offers.
        if (Caravans.Hidden)
            return;
        if (city is null || stays || Travel.Travelling || Travel.Trip is not null)
        {
            HideCaravans();
            return;
        }
        Text(Find("map-caravan-from"), city.Name);
        _trips = Travel.Routes.Caravans(world.Caravans, city.Id, classes);
        var rows = MapMarkup.Caravans(_trips);
        if (rows != _rows)
            Html(List, _rows = rows);
        var money = ShopRules.WalletValue(purse);
        foreach (var (trip, row) in _trips.Zip(List.ElementChildren))
        {
            var button = row.ElementChildren.First(e => e.HasAttribute("data-caravan-go"));
            Offer(button, true, !locked && money >= trip.Fare);
            Attribute(button, "title", money < trip.Fare ? MapTexts.CaravanTooDear : null);
        }
    }

    string? _rows;

    void ShowCamera(bool trip)
    {
        var moves = Camera.Moves && !trip;
        Offer(ZoomIn, true, moves && Camera.CanZoomIn);
        Offer(ZoomOut, true, moves && Camera.CanZoomOut);
        Offer(Whole, true, moves);
        Offer(Follow, true, moves);
        Pressed(Follow, Camera.Following);
        var (km, px) = MapTexts.ScaleBar(Camera.Scale, Continent.Record.UnitsPerKm);
        var bar = Find("map-scale-bar");
        Attribute(bar, "style", string.Create(CultureInfo.InvariantCulture, $"--bar: {px}px"));
        Text(bar.ElementChildren.Last(), string.Create(CultureInfo.InvariantCulture, $"{km} km"));
    }

    // ---------- Only what is different is written ----------

    void Text(UiElement element, string text)
    {
        if (element.TextContent == text)
            return;
        element.TextContent = text;
        Writes++;
    }

    void Html(UiElement element, string html)
    {
        Markup.SetInnerHtml(element, html);
        Writes++;
    }

    void Attribute(UiElement element, string name, string? value)
    {
        if (element.GetAttribute(name) == value)
            return;
        if (value is null)
            element.RemoveAttribute(name);
        else
            element.SetAttribute(name, value);
        Writes++;
    }

    /// <summary>A button that is there or not, and can be pressed or not.</summary>
    void Offer(UiElement button, bool there, bool works)
    {
        Attribute(button, "hidden", there ? null : "");
        Attribute(button, "disabled", there && works ? null : "");
    }

    void Pressed(UiElement button, bool pressed) => Attribute(button, "aria-pressed", pressed ? "true" : "false");

    /// <summary>A button's tooltip: what it is for, and its key.</summary>
    void Name(UiElement button, string words) => Attribute(button, "title", MapKeys.Title(words, MapKeys.All.First(s => s.Button == button.Id)));
}
