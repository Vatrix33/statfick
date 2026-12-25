using System.Text;
using Statventure.Game.Data.World;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;

namespace Statventure.Game.Screens.Map;

/// <summary>
/// The map's window as markup (GM4 step B8): the old window's (<c>old-game/index.html</c> 734–796) with its ids and classes, so <c>game.css</c> draws it as
/// the old one. In place of the old canvas and drawings the viewport has one <c>surface</c> for the 3D map and over it the names and marks (GM4 step C2); new is the
/// parchment frame round it (GM4-40).
/// Left out are the "Charting" note (GM4-P27), the prompt at a border (W23) and the buttons of later milestones (<see cref="MapKeys.All"/>).
/// </summary>
static class MapMarkup
{
    /// <summary>The window's id (the old one's).</summary>
    public const string LayerId = "map-modal";

    /// <summary>The surface's id, which the land is drawn in.</summary>
    public const string LandId = "map-land";

    /// <summary>The box of the names and marks over the land (<see cref="MapOverlay"/>).</summary>
    public const string MarksId = "map-marks";

    /// <summary>The window.</summary>
    public static string Window { get; } = $"""
        <div class="modal-layer" id="{LayerId}" hidden>
          <button class="modal-backdrop" type="button" data-map-close aria-label="Close regional map"></button>
          <section class="map-dialog" role="dialog" aria-modal="true" aria-labelledby="map-title" aria-describedby="map-instructions">
            <header class="dialog-header map-header">
              <div><p class="eyebrow" id="map-region-eyebrow"></p><h2 id="map-title"></h2></div>
              <div class="map-time">
                <span id="map-day"></span><strong id="map-clock"></strong><span id="map-light-label"></span>
                <div class="map-time-speeds" role="group" aria-label="Time and movement speed">
                  <button type="button" data-map-speed="0.5" aria-label="Half time and movement speed" {Key("map-speed-half", "Half speed")}>0.5×</button>
                  <button type="button" data-map-speed="1" aria-label="Regular time and movement speed" {Key("map-speed-normal", "Regular speed")}>1×</button>
                  <button type="button" data-map-speed="1.5" aria-label="50 percent faster time and movement" {Key("map-speed-fast", "50% faster")}>1.5×</button>
                  <button type="button" data-map-speed="2" aria-label="Double time and movement speed" {Key("map-speed-double", "100% faster")}>2×</button>
                </div>
              </div>
              <button class="modal-close" type="button" data-map-close aria-label="Close regional map" {Hint(MapKeys.Close, "Close regional map")}>×</button>
            </header>
            <div class="map-toolbar">
              <div class="map-position"><span id="map-location"></span><span class="map-zone-readout"><small>Current zone</small><strong id="map-zone"></strong><small class="map-zone-level" id="map-zone-level"></small></span></div>
              <div class="map-zoom"><button type="button" class="map-carriage-toggle" aria-label="Horse carriage" {Key("map-carriage", "Horse carriage")} hidden>{Carriage}<span class="map-carriage-label">Carriage</span></button><button type="button" aria-label="Zoom out" {Key("map-zoom-out", "Zoom out")}>−</button><button type="button" {Key("map-fit", "Whole map")}>Whole map</button><button type="button" {Key("map-follow", "Keep the map centred on you")}>Follow</button><button type="button" aria-label="Zoom in" {Key("map-zoom-in", "Zoom in")}>+</button></div>
            </div>
            <div class="map-viewport" id="map-viewport" tabindex="0" aria-label="Regional map. Mouse wheel zooms, right-drag or the arrow keys pan.">
              <surface id="{LandId}" role="img"></surface>
              <div class="map-marks" id="{MarksId}">
                <div class="map-names">{Flag}</div>
                <div class="map-hero" role="button" tabindex="0" data-map-hero aria-label="Current position. Click to pause or resume travel" aria-pressed="false"><i></i><span class="map-hero-seal"><img alt=""><span class="map-hero-sign" aria-hidden="true">✦</span></span><b>You</b></div>
              </div>
              <div class="map-frame" aria-hidden="true"><i></i><i></i><i></i><i></i>{Corner}{Corner}{Corner}{Corner}</div>
              <div class="map-compass" aria-hidden="true"><svg viewBox="-60 -80 120 140"><circle r="38" fill="none" stroke="#e6d5ae" stroke-width="2"/><path d="M0 -57L12 0 0 57-12 0ZM-57 0L0 -12 57 0 0 12Z" fill="none" stroke="#e6d5ae" stroke-width="2"/><path d="M0 -57L12 0H0Z" fill="#e6d5ae"/></svg><span>N</span></div>
              <div class="map-scale-bar" id="map-scale-bar" aria-hidden="true"><i></i><span></span></div>
              <section class="map-caravan-panel" id="map-caravan-panel" role="dialog" aria-labelledby="map-caravan-title" hidden>
                <header class="map-caravan-header"><div><p class="eyebrow">CARAVAN</p><h3 id="map-caravan-title">From <em id="map-caravan-from"></em></h3></div><button class="modal-close" type="button" id="map-caravan-close" aria-label="Close the caravan">×</button></header>
                <ul class="map-caravan-list" id="map-caravan-list"></ul>
                <p class="map-caravan-status" id="map-caravan-status" role="status" aria-live="polite"></p>
              </section>
            </div>
            <footer class="map-footer">
              <p id="map-instructions"></p>
              <div class="map-actions">
                <button class="backup-button" type="button" {Key("map-pause", "Pause travel")}>Pause travel</button>
                <button class="backup-button" type="button" {Key("map-cancel", "Clear marker")}>Clear marker</button>
                <button class="backup-button" type="button" {Key("map-caravan", MapTexts.CaravanOpen)} hidden>Caravan</button>
                <button class="backup-button" type="button" {Key("map-boat", MapTexts.Boat(null))} hidden>Travel by boat</button>
              </div>
              <div class="map-destinations" id="map-destinations" aria-label="Travel to a settlement"></div>
              <p class="map-status" id="map-status" role="status">{MapTexts.Roads}</p>
            </footer>
          </section>
        </div>
        """;

    // The flag where the hero goes (map.js 456), its foot on the point.
    const string Flag = """<svg class="map-flag" viewBox="-15 -44 43 51" aria-hidden="true" hidden><ellipse rx="13" ry="5" fill="#241a12" opacity=".45"/><circle r="11" fill="none" stroke="#f0dfb4" stroke-width="3"/><path d="M0 0v-42" stroke="#241a12" stroke-width="3"/><path d="M0 -42l26 8-26 12Z" fill="#8a2c22" stroke="#241a12" stroke-width="2.4" stroke-linejoin="round"/></svg>""";

    // The carriage's drawing (index.html 757).
    const string Carriage = """<svg viewBox="0 0 48 30" aria-hidden="true"><path d="M5 6H25V18H5Z" fill="currentColor" opacity=".25" stroke="currentColor" stroke-width="2" stroke-linejoin="round"/><path d="M5 6Q15 -1 25 6" fill="none" stroke="currentColor" stroke-width="2"/><path d="M25 12H33" stroke="currentColor" stroke-width="2"/><circle cx="10" cy="22" r="5" fill="none" stroke="currentColor" stroke-width="2"/><circle cx="21" cy="22" r="5" fill="none" stroke="currentColor" stroke-width="2"/><path d="M33 22V13Q37 6 43 9L45 14H40V22" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"/></svg>""";

    // A corner of the frame, as the user approved it (GM4-40): a square with a quartered diamond.
    const string Corner = """<svg viewBox="0 0 31 31"><rect x="1" y="1" width="29" height="29" fill="#e2d2ac" stroke="#4a3326" stroke-width="2"/><path d="M15.5 5.9L25.1 15.5 15.5 25.1 5.9 15.5Z" fill="none" stroke="#4a3326" stroke-width="1.5"/><path d="M15.5 15.5H21.2L15.5 21.2ZM15.5 15.5H9.8L15.5 9.8Z" fill="#8a3a2a"/></svg>""";

    static string Key(string button, string words) => $"id=\"{button}\" {Hint(MapKeys.All.Single(s => s.Button == button), words)}";

    static string Hint(MapKeys.Shortcut key, string words) => $"data-map-hotkey=\"{key.Hint}\" aria-keyshortcuts=\"{key.Aria}\" title=\"{E(MapKeys.Title(words, key))}\"";

    /// <summary>A region's title with its part in italics: "The roads &lt;em&gt;ahead&lt;/em&gt;".</summary>
    public static string Title(WorldRegion region)
    {
        if (region.TitleEmphasis is not { Length: > 0 } part || region.Title.IndexOf(part, StringComparison.Ordinal) is var at && at < 0)
            return E(region.Title);
        return $"{E(region.Title[..at])}<em>{E(part)}</em>{E(region.Title[(at + part.Length)..])}";
    }

    /// <summary>
    /// The numbered buttons of the places to go to: the region's settlements, its sites, and for each road out the first town beyond it
    /// (<c>map.js</c> 432–437 and 468–472). The button holds the place's id.
    /// </summary>
    public static string Destinations(IReadOnlyList<MapDestination> destinations)
    {
        var html = new StringBuilder();
        foreach (var (to, index) in destinations.Select((d, i) => (d, i)))
        {
            var words = to.Road is { } road ? MapTexts.Road(road.Region, road.Town) : to.Name;
            html.Append($"<button type=\"button\"{(to.Road is null ? "" : " class=\"map-exit-button\"")} data-map-to=\"{index}\" {Hint(MapKeys.Destination(index + 1), words)}>");
            if (to.Road is { } way)
                html.Append($"<span class=\"map-exit-arrow\" aria-hidden=\"true\">{way.Arrow}</span> ");
            html.Append(E(to.Name)).Append("</button>");
        }
        return html.ToString();
    }

    /// <summary>The caravan's rows (<c>map.js</c> 1190–1196).</summary>
    public static string Caravans(IReadOnlyList<WorldCaravanTrip> trips)
    {
        if (trips.Count == 0)
            return $"<li>{MapTexts.CaravanNowhere}</li>";
        var html = new StringBuilder();
        foreach (var trip in trips)
            html.Append($"<li data-to=\"{E(trip.To)}\" tabindex=\"-1\"><span class=\"caravan-name\">{E(trip.Place.Name)}</span><span class=\"caravan-facts\">{E(MapTexts.Caravan(trip))}</span>")
                .Append($"<button class=\"backup-button caravan-go\" type=\"button\" data-caravan-go=\"{E(trip.To)}\">Travel</button></li>");
        return html.ToString();
    }
}

/// <summary>A road out of a region as the window offers it.</summary>
/// <param name="Region">The region it leads to.</param>
/// <param name="Town">The first settlement beyond the border.</param>
/// <param name="Arrow">Which way it leaves: ←, →, ↑ or ↓.</param>
readonly record struct MapRoad(WorldRegion Region, WorldPlace Town, char Arrow);

/// <summary>A place the window offers to go to.</summary>
/// <param name="Name">What its button says.</param>
/// <param name="At">Where it is, in the continent's units.</param>
/// <param name="Road">The road out it stands for; null: a settlement or a site of the region itself.</param>
sealed record MapDestination(string Name, WorldPoint At, MapRoad? Road = null)
{
    /// <summary>What a region offers, in the order of its keys (<see cref="MapMarkup.Destinations"/>).</summary>
    /// <param name="continent">The continent.</param>
    /// <param name="links">The roads between the regions, in their order.</param>
    /// <param name="region">The region the hero is in.</param>
    /// <param name="classes">The ids of the hero's classes; null: none.</param>
    public static IReadOnlyList<MapDestination> Of(Continent continent, IEnumerable<WorldLink> links, ContinentRegion region, IReadOnlySet<string>? classes)
    {
        var list = new List<MapDestination>();
        list.AddRange(region.Record.Places.Select(p => new MapDestination(p.Name, region.ToContinent(p.At))));
        list.AddRange(region.Record.Sites.Select(s => new MapDestination(s.Name, region.ToContinent(s.At))));
        foreach (var link in links)
            foreach (var (end, other) in new[] { (link.From, link.To), (link.To, link.From) })
                if (end.Region == region.Id && continent.Find(other.Region) is { } beyond && beyond.NearestPlace(other.At, classes) is { } town)
                    list.Add(new(beyond.Record.Name, beyond.ToContinent(town.At), new(beyond.Record, town, Arrow(region.Record, end.At))));
        return list;
    }

    // The side of its map a road leaves by, the nearest to its end; two as near: the first of west, east, north and south.
    static char Arrow(WorldRegion region, WorldPoint end)
    {
        (char Arrow, double Far)[] sides = [('←', end.X), ('→', region.Width - end.X), ('↑', end.Y), ('↓', region.Height - end.Y)];
        return sides.MinBy(s => s.Far).Arrow;
    }
}
