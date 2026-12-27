using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Map;

/// <summary>The map's keys (<c>old-game/scripts/map.js</c> 13–40 and 1417–1441): which button a key presses, and how a button names its key.</summary>
static class MapKeys
{
    /// <summary>A button's key.</summary>
    /// <param name="Button">The button's id.</param>
    /// <param name="Hint">The key as the button shows it.</param>
    /// <param name="Aria">The key for a screen reader (<c>aria-keyshortcuts</c>).</param>
    /// <param name="Title">The key as the tooltip names it.</param>
    /// <param name="Keys">The keys that press it, in small letters.</param>
    public sealed record Shortcut(string Button, string Hint, string Aria, string Title, params string[] Keys);

    /// <summary>
    /// The buttons of the old table that are here. The other 18 come with what they open: camping, resting and the shops with GM6, the Magic Tower
    /// and the Institute with GM7, tracking with GM8 and GM10, foraging and forced encounters with GM10, the guild, searching and the quests with GM11, the
    /// Church and Hearth Home with GM13.
    /// </summary>
    public static readonly IReadOnlyList<Shortcut> All =
    [
        Speed("map-speed-half", 1), Speed("map-speed-normal", 2), Speed("map-speed-fast", 3), Speed("map-speed-double", 4),
        new("map-pause", "Space", "Space", "Space", " "), Letter("map-cancel", "X"),
        Letter("map-caravan", "K"), Letter("map-carriage", "N"), Letter("map-boat", "V"),
        new("map-zoom-in", "+", "=", "+", "+", "="), new("map-zoom-out", "−", "-", "−", "-"), Letter("map-fit", "0"), Letter("map-follow", "Y"),
    ];

    /// <summary>The key that opens and closes the map.</summary>
    public const string Map = "m";

    /// <summary>The × of the window: M closes the map, and so does Escape.</summary>
    public static readonly Shortcut Close = new("", "M", "M Escape", "M", Map);

    /// <summary>The key of the destination with this number, from 1.</summary>
    public static Shortcut Destination(int number) => Letter("", number.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>What a tooltip says: the button's words and its key.</summary>
    public static string Title(string words, Shortcut key) => $"{words} · Shortcut: {key.Title}";

    /// <summary>
    /// The id of the button a key presses, or null. The speeds go by the key's place on the keyboard, so that Shift with the first four digits works on
    /// any layout, whatever they type there.
    /// </summary>
    public static string? ButtonFor(UiKeyboardEvent e)
    {
        var key = e.Key.ToLowerInvariant();
        if (e.ShiftKey && (e.Code is ['D', 'i', 'g', 'i', 't', >= '1' and <= '4'] ? e.Code[^1..] : key is "1" or "2" or "3" or "4" ? key : null) is { } digit)
            key = "shift+" + digit;
        return All.FirstOrDefault(s => s.Keys.Contains(key))?.Button;
    }

    /// <summary>How far an arrow key moves the view, in px; null for another key.</summary>
    public static (double X, double Y)? Pan(UiKeyboardEvent e) => e.Key switch
    {
        "ArrowLeft" => (-90, 0),
        "ArrowRight" => (90, 0),
        "ArrowUp" => (0, -90),
        "ArrowDown" => (0, 90),
        _ => null,
    };

    static Shortcut Letter(string button, string key) => new(button, key, key, key, key.ToLowerInvariant());
    static Shortcut Speed(string button, int digit) => new(button, $"⇧{digit}", $"Shift+{digit}", $"Shift+{digit}", $"shift+{digit}");
}
