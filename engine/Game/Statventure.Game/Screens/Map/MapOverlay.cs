using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Sheet;
using Statventure.UI.Dom;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;

namespace Statventure.Game.Screens.Map;

/// <summary>What the marks over the land show, besides the land's own names.</summary>
/// <param name="Hero">Where the hero stands; null: a boat or a caravan carries them.</param>
/// <param name="Goal">Where they go; null: nowhere.</param>
/// <param name="Going">Whether they are on their way, not pausing.</param>
/// <param name="Emblem">Their race's emblem; null: it has none.</param>
/// <param name="Locked">Whether nothing here can be clicked now.</param>
readonly record struct MapMarks(WorldPoint? Hero, WorldPoint? Goal, bool Going, string? Emblem, bool Locked);

/// <summary>
/// The names and marks over the land (GM4 step C2; <c>map.js</c> 107–121 and 372–470), of the regions the hero has entered: from below the regions' names (far
/// out), the land's lettering, the settlements and sites, the flag where the hero goes, the hero. All but the hero lie in one box that moves with the land; the
/// marks in it are placed again only when the zoom is another. Everything is put on whole device px, so the letters stay as they are while the land passes.
/// </summary>
sealed class MapOverlay
{
    // Below this share of a region that fills the view, the regions have names, and of the settlements only the castle cities are left (map.js 119).
    const double Far = 0.9;

    // So many steps of the zoom's buttons nearer than the whole continent, the castle cities' names may stand there too (GM4-128).
    const int Named = 1;

    // The marks shrink with the land once a region is smaller than the view, down to this (map.js 104); the hero and their flag stay larger (GM4-129), and a
    // city's name readable (GM4-61).
    const double Smallest = 0.3, SmallestHero = 0.6, SmallestName = 11.5;

    // The frame's width with a little land beside it, in px (map.css).
    const double Frame = 20;

    // The letters' sizes in px (map.css has the same).
    const double PlaceSize = 17.36, RegionSize = 41.6;

    /// <summary>A name or a mark on the land.</summary>
    sealed class Mark(UiElement element, WorldPoint at, string? kind = null)
    {
        public readonly UiElement Element = element;
        public readonly WorldPoint At = at;

        /// <summary>A settlement's or a site's kind; null: something else.</summary>
        public readonly string? Kind = kind;

        /// <summary>A region's name; null: something else.</summary>
        public ContinentRegion? Region;

        /// <summary>How wide its letters are, in ems of their size: a settlement's name; a region's in two lines and in one.</summary>
        public double Wide, Line;

        /// <summary>How far it reaches from its point, in px.</summary>
        public double Reach;

        public double X, Y;
        public bool Shown = true, Near = true;
        public string Style = "";
        public MapSpot Spot;
        public bool Room = true;
    }

    readonly UiDocument _document;
    readonly EmblemPictures _pictures;
    readonly UiElement _layer, _land, _hero, _emblem, _flag;
    readonly List<Mark> _marks = [];
    Mark? _goal;
    Continent? _continent;
    string _entered = "", _landStyle = "", _heroStyle = "", _layerStyle = "";
    string? _shows = "?";
    MapLook? _placed;
    // What was found for each step of the zoom, until the view is as large as another or the names are others.
    readonly Dictionary<int, (bool Named, List<(Mark Mark, MapSpot? Spot)> Spots)> _rooms = [];
    (double Region, double Whole, double Width) _roomy;
    float _zoom;
    double _x, _y;
    (bool Going, bool Locked, bool Away, bool Far)? _state;
    bool _quiet;

    /// <summary>How often something was written, for the tests.</summary>
    internal int Writes { get; private set; }

    /// <param name="layer">The box over the land (<see cref="MapMarkup.MarksId"/>).</param>
    /// <param name="document">The document it is in.</param>
    public MapOverlay(UiElement layer, UiDocument document)
    {
        (_document, _layer, _pictures) = (document, layer, new EmblemPictures(document));
        UiElement Child(string name) => layer.Descendants().First(e => e.HasClass(name));
        (_land, _hero, _emblem, _flag) = (Child("map-names"), Child("map-hero"), layer.Descendants().First(e => e.Tag == "img"), Child("map-flag"));
    }

    /// <summary>The marks as they are now, seen from <paramref name="look"/>. The window is open and laid out.</summary>
    public void Show(Continent continent, IReadOnlyList<string> entered, MapLook look, MapMarks marks)
    {
        var regions = string.Join(' ', entered);
        if (_continent != continent || _entered != regions)
        {
            (_continent, _entered, _placed) = (continent, regions, null);
            Fill(continent, entered);
        }
        if (_shows != marks.Emblem)
        {
            // A race without an emblem of its own (a mod's) has the sign the sheet has for it.
            _hero.ToggleClass("has-no-emblem", !_pictures.Show(_emblem, _shows = marks.Emblem));
            Writes++;
        }
        if (_goal?.At != marks.Goal)
        {
            _goal = marks.Goal is { } goal ? new Mark(_flag, goal) { Reach = 40 } : null;
            _placed = null;
        }
        var far = look.Scale < look.Region * Far;
        var state = (marks.Going, marks.Locked, marks.Hero is null, far);
        if (state != _state)
        {
            _state = state;
            _hero.ToggleClass("is-travelling", marks.Going);
            _hero.SetAttribute("aria-pressed", marks.Going ? "true" : "false");
            _hero.Hidden = marks.Hero is null;
            _layer.ToggleClass("is-far", far);
            _layer.ToggleClass("is-locked", marks.Locked);
            foreach (var element in _marks.Where(m => m.Kind is not null).Select(m => m.Element).Append(_hero))
                element.SetAttribute("aria-disabled", marks.Locked ? "true" : "false");
            foreach (var mark in _marks.Where(m => m.Kind is not null))
                Tab(mark.Element, mark.Near && !marks.Locked);
            Tab(_hero, !marks.Locked);
            Writes++;
        }
        var zoom = _document.Zoom;
        if (_placed is not { } placed || (placed.Scale, placed.Region, placed.Width, placed.Height) != (look.Scale, look.Region, look.Width, look.Height) || _zoom != zoom)
        {
            (_placed, _zoom) = (look, zoom);
            Place(look, far);
        }
        Move(look, marks);
    }

    // ---------- What there is ----------

    void Fill(Continent continent, IReadOnlyList<string> entered)
    {
        var html = new StringBuilder();
        var marks = new List<(WorldPoint At, string? Kind, ContinentRegion? Region, int Letters)>();
        var regions = entered.Select(continent.Find).Where(r => r is { Record.Uncharted: false }).Cast<ContinentRegion>().ToList();
        foreach (var region in regions)
        {
            var r = region.Record;
            var name = MapTexts.Short(r.Name);
            var words = name.Split(' ');
            var first = (words.Length + 1) / 2;
            html.Append($"<p class=\"map-region\"><span>{E(string.Join(' ', words[..first]))}</span>{(words.Length > 1 ? $" <span>{E(string.Join(' ', words[first..]))}</span>" : "")}</p>");
            marks.Add((region.ToContinent(r.NameAt ?? new(r.Width / 2, r.Height / 2)), null, region, name.Length));
        }
        foreach (var region in regions)
            foreach (var name in region.Record.Lettering)
            {
                html.Append($"<p class=\"map-lettering{(name.Water ? " is-water" : "")}\"{(name.Angle != 0 ? string.Create(CultureInfo.InvariantCulture, $" data-angle=\"{name.Angle}\"") : "")}>{E(MapTexts.Lettering(name))}</p>");
                marks.Add((region.ToContinent(name.At), null, null, name.Text.Length));
            }
        foreach (var region in regions)
        {
            foreach (var place in region.Record.Places)
                Settlement(place.Id, place.Name, place.Kind, $"{place.Name} · {MapTexts.Kind(place)}", region.ToContinent(place.At), MapTexts.Kind(place));
            foreach (var site in region.Record.Sites)
                Settlement(site.Id, site.Name, Site, site.Name, region.ToContinent(site.At), null);
        }

        void Settlement(string id, string name, string kind, string title, WorldPoint at, string? says)
        {
            html.Append($"<div class=\"map-place is-{kind}\" role=\"button\" tabindex=\"0\" data-map-place=\"{E(id)}\" aria-label=\"Travel to {E(MapTexts.Within(name))}\" title=\"{E(title)}\">")
                .Append($"<span class=\"map-name\"><b>{E(name)}</b>{(says is null ? "" : $"<small>{E(says)}</small>")}</span></div>");
            marks.Add((at, kind, null, name.Length));
        }

        _flag.Remove();
        Markup.SetInnerHtml(_land, html.ToString());
        _marks.Clear();
        _rooms.Clear();
        foreach (var (element, mark) in _land.ElementChildren.Zip(marks))
            _marks.Add(new(element, mark.At, mark.Kind) { Region = mark.Region, Reach = mark.Letters * (mark.Region is null ? 22 : 30) });
        _land.InsertBefore(_flag, null);
        Writes++;
        // The names' widths are the font's: measured once, in ems.
        _layer.RemoveClass("is-far");
        Style(_layer, ref _layerStyle, "--pin: 1");
        _state = null;
        _document.UpdateLayout();
        foreach (var mark in _marks)
            if (mark.Kind == WorldNames.CastleCity)
                mark.Wide = Width(mark.Element.Descendants().First(e => e.Tag == "b")) / PlaceSize;
            else if (mark.Region is not null)
            {
                var lines = mark.Element.ElementChildren.Select(Width).ToList();
                (mark.Wide, mark.Line) = (lines.Max() / RegionSize, lines.Count > 1 ? lines.Sum() / RegionSize + 0.28 : 0);
            }
    }

    /// <summary>Where the settlement or site with an id lies; null: there is none on the map.</summary>
    public WorldPoint? PlaceAt(string id) => Of(id)?.At;

    /// <summary>Its mark, if it is in view.</summary>
    public UiElement? MarkOf(string id) => Of(id) is { Shown: true } mark ? mark.Element : null;

    Mark? Of(string id) => _marks.Find(m => m.Kind is not null && m.Element.GetAttribute("data-map-place") == id);

    static double Width(UiElement element) => element.GetBoundingClientRect().Width;

    /// <summary>What a site's mark is called; a settlement's by its kind.</summary>
    const string Site = "site";

    // ---------- Where it goes ----------

    /// <summary>How wide a settlement's or a site's model is drawn, in px: it grows with the land, never smaller than the old map's picture of it (GM4-34).</summary>
    public static double ModelWidth(string kind, MapLook look, double unit)
    {
        var (least, units) = kind switch { WorldNames.CastleCity => (86, 42), Site => (37, 18), _ => (60, 25) };
        return Math.Max(least * Pin(look), units * unit * look.Scale);
    }

    // How far a model reaches below its middle, as a share of its width.
    const double Foot = 0.44;

    // A name on poor ground costs more than the farthest place, in the measure of MapNames.
    const double Poor = 60;

    static double Pin(MapLook look) => Math.Clamp(look.Scale / look.Region, Smallest, 1);

    void Place(MapLook look, bool far)
    {
        var pin = Pin(look);
        double Model(string kind) => ModelWidth(kind, look, _continent!.Record.Scale);
        var name = Math.Max(PlaceSize * pin, SmallestName);
        Style(_layer, ref _layerStyle, string.Create(CultureInfo.InvariantCulture, $"--pin: {pin:0.####}; --hero: {Math.Max(pin, SmallestHero):0.####}; --city: {Model(WorldNames.CastleCity):0.##}px; --town: {Model(WorldNames.Town):0.##}px; --site: {Model(Site):0.##}px; --name: {name:0.##}px"));
        // Far out the cities' names wait until they are pointed at, as long as they haven't all room beside the regions' (GM4-128).
        var quiet = far && !MakeRoom(look, Model(WorldNames.CastleCity));
        if (quiet != _quiet)
        {
            _layer.ToggleClass("is-quiet", _quiet = quiet);
            Writes++;
        }
        foreach (var mark in _goal is { } goal ? _marks.Append(goal) : _marks)
        {
            (mark.X, mark.Y) = (Whole((mark.At.X - look.X) * look.Scale), Whole((mark.At.Y - look.Y) * look.Scale));
            var at = Translate(mark.X, mark.Y);
            if (mark.Region is not null)
                at = Translate(mark.X + (far ? Whole(mark.Spot.X) : 0), mark.Y + (far ? Whole(mark.Spot.Y) : 0));
            else if (mark.Element.GetAttribute("data-angle") is { } angle)
                at += $" rotate({angle}deg)";
            if (mark.Kind is { } kind)
                mark.Reach = Math.Max(mark.Reach, Model(kind) * Foot + 40);
            var style = $"transform: {at}";
            if (mark.Kind == WorldNames.CastleCity && far)
                style += string.Create(CultureInfo.InvariantCulture, $"; --aside: {Whole(mark.Spot.X):0.##}px; --down: {Whole(mark.Spot.Y):0.##}px");
            Style(mark.Element, ref mark.Style, style);
            if (mark.Region is not null && far)
                mark.Element.ToggleClass("is-line", mark.Spot.Line);
        }
    }

    /// <summary>
    /// Finds each region's name a place where it lies on no other and on no city (<see cref="MapNames"/>), and each city's name one where it can be read once it
    /// is pointed at: below its model, as nearer by, or above or beside it, on no region's name and not under the frame.
    /// </summary>
    /// <returns>Whether the cities' names stand there too, all of them on nothing else.</returns>
    bool MakeRoom(MapLook look, double city)
    {
        // The land's own places count from the zoom's step, a step being one of the buttons', so that names don't jump about while the wheel turns.
        var steps = (int)Math.Floor(Math.Log(look.Scale / look.Whole, MapCamera.Step) + 0.01);
        if (_roomy != (look.Region, look.Whole, look.Width))
        {
            _rooms.Clear();
            _roomy = (look.Region, look.Whole, look.Width);
        }
        if (!_rooms.TryGetValue(steps, out var room))
            _rooms[steps] = room = Room(steps, look, city);
        // A region's name keeps its place on the land, a city's its place at the model: so names only ever part while the view comes nearer.
        var step = Scale(steps, look);
        var (nearer, larger) = (look.Scale / step, Pin(look) / Pin(look with { Scale = step }));
        foreach (var (mark, spot) in room.Spots)
        {
            var grown = mark.Region is null ? larger : nearer;
            (mark.Room, mark.Spot) = spot is { } at ? (true, at with { X = at.X * grown, Y = at.Y * grown }) : (false, default);
        }
        return room.Named;
    }

    // A step's scale.
    static double Scale(int steps, MapLook look) => Math.Pow(MapCamera.Step, steps) * look.Whole;

    // The names' places at a step of the zoom; null for a region's name without any.
    (bool Named, List<(Mark, MapSpot?)> Spots) Room(int steps, MapLook look, double city)
    {
        var step = Scale(steps, look);
        var then = Pin(look with { Scale = step });
        var name = Math.Max(PlaceSize * then, SmallestName);
        city *= then / Pin(look);
        // Where the continent ends the window's frame lies over it.
        var (left, top, right, bottom) = MapCamera.Bounds(_continent!.Regions);
        var whole = new MapBox(left * step + Frame, top * step + Frame, right * step - Frame, bottom * step - Frame);
        // A city's name may stand on the open sea beside it, where the window is wider than the continent.
        var sea = Math.Max(0, (look.Width - (right - left) * step) / 2);
        var open = whole with { X0 = whole.X0 - sea, X1 = whole.X1 + sea };
        var cities = _marks.Where(m => m.Kind == WorldNames.CastleCity).ToList();
        var models = cities.ConvertAll(c => new MapBox(c.At.X * step - city / 2, c.At.Y * step - city / 2, c.At.X * step + city / 2, c.At.Y * step + city * Foot));
        var regions = _marks.Where(m => m.Region is not null).ToList();
        var maps = _continent.Regions.Select(On).ToArray();
        if (steps >= Named)
        {
            var spots = cities.ConvertAll(c => Beside(c)[0]);
            var names = spots.ConvertAll(s => s.Box);
            if (!names.Index().Any(n => names.Take(n.Index).Any(n.Item.Meets) || models.Index().Any(m => m.Index != n.Index && m.Item.Meets(n.Item)))
                && Choose([.. models, .. names], []) is var all && all.TrueForAll(c => c.Item2 is not null))
                return (true, [.. cities.Zip(spots, (c, s) => (c, (MapSpot?)s)), .. all]);
        }
        var chosen = Choose([], [.. models]);
        return (false, [.. chosen, .. cities.Select(c => (c, (MapSpot?)Beside(c).MinBy(s => chosen.Count(r => r.Item2?.Box.Meets(s.Box) == true))))]);

        // A city's name below its model, above it, to its left and to its right, as far as the frame leaves it; below where that is nowhere.
        List<MapSpot> Beside(Mark mark)
        {
            var list = new List<MapSpot>();
            var (below, wide) = (city * Foot + 1 + name / 2, mark.Wide * name);
            foreach (var (dx, dy) in new[] { (0.0, below), (0, -city / 2 - 1 - name / 2), (-city / 2 - 3 - wide / 2, 0), (city / 2 + 3 + wide / 2, 0) })
                list.Add(new(MapBox.Around(mark.At.X * step + dx, mark.At.Y * step + dy, wide, name), 0, dx, dy - below));
            return list.Exists(s => open.Holds(s.Box)) ? list.FindAll(s => open.Holds(s.Box)) : list[..1];
        }

        MapBox On(ContinentRegion region) => new(region.X0 * step, region.Y0 * step, region.X1 * step, region.Y1 * step);

        // The regions' names beside what is taken; on poor ground one lies only where there is nothing else.
        List<(Mark, MapSpot?)> Choose(MapBox[] taken, MapBox[] poor)
        {
            var spots = regions.ConvertAll(r => Spots(r, taken, poor));
            return [.. regions.Zip(MapNames.Choose(spots), spots).Select(n => (n.First, n.Second >= 0 ? n.Third[n.Second] : (MapSpot?)null))];
        }

        // Compiled well at once: it runs in the middle of a zoom, once for each of its steps.
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        List<MapSpot> Spots(Mark mark, MapBox[] taken, MapBox[] poor)
        {
            var own = On(mark.Region!);
            var (x, y) = (mark.At.X * step, mark.At.Y * step);
            var size = RegionSize * then;
            double wide = (mark.Region!.X1 - mark.Region.X0) * step, high = (mark.Region.Y1 - mark.Region.Y0) * step;
            var list = new List<MapSpot>();
            foreach (var line in mark.Line > 0 ? new[] { false, true } : [false])
                for (var i = -10; i <= 10; i++)
                    for (var j = -8; j <= 8; j++)
                    {
                        double dx = i * 0.09 * wide, dy = j * 0.0875 * high;
                        var box = MapBox.Around(x + dx, y + dy, (line ? mark.Line : mark.Wide) * size, size * (mark.Line > 0 && !line ? 1.95 : 0.9));
                        if (!whole.Holds(box) || Lies(box, taken))
                            continue;
                        // A name doesn't leave its region's ground for another's.
                        var abroad = Abroad(box.X0 + 4, y + dy) + Abroad(x + dx, y + dy) + Abroad(box.X1 - 4, y + dy);
                        list.Add(new(box, 1.5 * Math.Sqrt(i * i + j * j) + (line ? 2 : 0) + 4 * abroad + (Lies(box, poor) ? Poor : 0), dx, dy, line));
                    }
            return list;

            // Whether another region's map is nearer than its own (Continent.RegionAt), without a root: 40,000 points are asked for in a frame.
            [MethodImpl(MethodImplOptions.AggressiveOptimization)]
            int Abroad(double px, double py)
            {
                var nearest = double.PositiveInfinity;
                foreach (var map in maps)
                {
                    double outX = Math.Max(Math.Max(map.X0 - px, 0), px - map.X1), outY = Math.Max(Math.Max(map.Y0 - py, 0), py - map.Y1);
                    nearest = Math.Min(nearest, outX * outX + outY * outY);
                }
                double ownX = Math.Max(Math.Max(own.X0 - px, 0), px - own.X1), ownY = Math.Max(Math.Max(own.Y0 - py, 0), py - own.Y1);
                return ownX * ownX + ownY * ownY > nearest ? 1 : 0;
            }

            [MethodImpl(MethodImplOptions.AggressiveOptimization)]
            static bool Lies(MapBox box, MapBox[] others)
            {
                foreach (var other in others)
                    if (box.Meets(other))
                        return true;
                return false;
            }
        }
    }

    // The land's box goes with the land, the hero with their own steps; what is out of view is taken out.
    void Move(MapLook look, MapMarks marks)
    {
        var from = _placed!.Value;
        (_x, _y) = (Whole((from.X - look.X) * look.Scale + look.Width / 2), Whole((from.Y - look.Y) * look.Scale + look.Height / 2));
        Style(_land, ref _landStyle, $"transform: {Translate(_x, _y)}");
        if (marks.Hero is { } hero && look.ToView(hero) is var (hx, hy))
            Style(_hero, ref _heroStyle, $"transform: {Translate(Whole(hx), Whole(hy))}");
        foreach (var mark in _marks)
            See(mark, look, marks.Locked);
        if (_goal is { } goal)
            See(goal, look, marks.Locked);
        else if (!_flag.Hidden)
            _flag.Hidden = true;
    }

    void See(Mark mark, MapLook look, bool locked)
    {
        double x = mark.X + _x, y = mark.Y + _y;
        var far = _state!.Value.Far;
        var shown = x > -mark.Reach && y > -mark.Reach && x < look.Width + mark.Reach && y < look.Height + mark.Reach
            && (mark.Region is not null ? far && mark.Room : mark.Kind == WorldNames.CastleCity || mark == _goal || !far);
        // A place whose middle is out of view can't be focused: the view would have to go there.
        var near = shown && x >= 0 && y >= 0 && x <= look.Width && y <= look.Height;
        if (shown != mark.Shown || mark == _goal && _flag.Hidden == shown)
        {
            mark.Element.Hidden = !shown;
            mark.Shown = shown;
            Writes++;
        }
        if (near != mark.Near && mark.Kind is not null)
        {
            mark.Near = near;
            Tab(mark.Element, near && !locked);
            Writes++;
        }
    }

    static void Tab(UiElement element, bool reached) => element.SetAttribute("tabindex", reached ? "0" : "-1");

    // On whole device px.
    double Whole(double px) => Math.Round(px * _zoom) / _zoom;

    static string Translate(double x, double y) => string.Create(CultureInfo.InvariantCulture, $"translate({x:0.####}px, {y:0.####}px)");

    void Style(UiElement element, ref string now, string style)
    {
        if (now == style)
            return;
        element.SetAttribute("style", now = style);
        Writes++;
    }
}
