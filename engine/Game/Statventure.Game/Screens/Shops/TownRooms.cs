using Statventure.Core;
using Statventure.Game.Data.Shops;
using Statventure.Packs;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Shops;

/// <summary>What loads the rooms' pictures beside the frame: the window's <see cref="UiPictures"/>, or a test's own.</summary>
interface IRoomPictures
{
    /// <summary>Asks for a picture; <paramref name="there"/> is told whether it can be shown, unless it is let go before.</summary>
    void Load(string path, Action<bool> there);

    /// <summary>Lets a picture go that nothing shows any more.</summary>
    void LetGo(string path);
}

/// <summary>The window's pictures as the rooms ask for them.</summary>
sealed class WindowRoomPictures(UiPictures pictures) : IRoomPictures
{
    public void Load(string path, Action<bool> there) => pictures.Load(path, there);
    public void LetGo(string path) => pictures.LetGo(path);
}

/// <summary>
/// The painted rooms of the settlement the hero is in (GM6 step C2; Docs/Game/Towns.md, "How it works"): which picture belongs behind each
/// shop's window now (<see cref="ShopRooms"/>), and its memory. As soon as the hero is in a settlement the pictures of its four shops for
/// this hour are loaded beside the frame, so that a window opens with its room; with the hour come the next ones, an open shop's first; and
/// when the hero leaves the settlement or the character is closed they are let go, as is each that nothing shows any more. A picture
/// that isn't in the data is no fault: its window keeps the dark ground.
/// </summary>
sealed class TownRooms(TownShops towns)
{
    static readonly ShopKind[] Shops = Enum.GetValues<ShopKind>();

    readonly List<RoomScene> _scenes = [];
    readonly HashSet<string> _asked = new(StringComparer.Ordinal);
    readonly HashSet<string> _there = new(StringComparer.Ordinal);
    Dictionary<ShopKind, string> _now = [];
    (ShopPlace? Place, RoomHour Hour)? _seen;
    GameParts? _parts;
    IRoomPictures? _pictures;

    /// <summary>What loads the pictures; none (without a window) shows none.</summary>
    public IRoomPictures? Pictures
    {
        get => _pictures;
        set
        {
            (_pictures, _seen) = (value, null);
            Look();
        }
    }

    /// <summary>What lets their fire and steam move; none (without a window): they stand still.</summary>
    public IRoomMoves? Moves { get; set; }

    /// <summary>The pictures asked for and not let go (tests).</summary>
    internal IReadOnlyCollection<string> Kept => _asked;

    internal void Attach(GameParts parts)
    {
        _parts = parts;
        towns.Changed += Look;
        parts.Session.Opened += Look;
        parts.Session.Closed += Look;
    }

    /// <summary>The room behind a shop's window: the element it is painted in.</summary>
    public RoomScene SceneIn(UiElement element)
    {
        var scene = new RoomScene(this, element);
        _scenes.Add(scene);
        return scene;
    }

    /// <summary>The picture that belongs behind a shop's window now, once it can be shown.</summary>
    internal string? Ready(ShopKind shop) => _now.GetValueOrDefault(shop) is { } path && _there.Contains(path) ? path : null;

    /// <summary>The place, the clock or the character changed.</summary>
    void Look()
    {
        var place = _parts?.Session.Current is null ? null : towns.Place;
        var seen = (place, ShopRooms.HourOf(towns.Minutes));
        if (_seen == seen)
            return;
        _seen = seen;
        _now = [];
        if (place is not null && _pictures is { } pictures && _parts!.Ui.Document.Files is { } data)
        {
            // The family is a word of a region's data: one that can't be in a file's name has no pictures, like any other without.
            bool Exists(string path) => PackPath.IsValid(path) && data.Exists(path);
            foreach (var shop in Shops)
                if (ShopRooms.PictureOf(shop, place.Settlement.CastleCity, place.RoomFamily, towns.Minutes, Exists) is { } path)
                    _now[shop] = path;
            // One after the other in this order: an open shop needn't wait for the others.
            foreach (var path in _now.OrderBy(room => !_scenes.Exists(scene => scene.Shop == room.Key)).Select(room => room.Value))
                if (_asked.Add(path))
                    pictures.Load(path, there => Came(path, there));
        }
        ShowThem();
        LetGo();
    }

    void Came(string path, bool there)
    {
        // One that can't be shown stays asked for, so that the clock doesn't ask again and again.
        if (!there)
            return;
        _there.Add(path);
        ShowThem();
    }

    void ShowThem()
    {
        foreach (var scene in _scenes)
            scene.Look(softly: true);
    }

    /// <summary>Lets every picture go that belongs behind no window now and is behind none.</summary>
    internal void LetGo()
    {
        foreach (var path in _asked.Where(path => !_now.ContainsValue(path) && !_scenes.Exists(scene => scene.Shows(path))).ToList())
        {
            _asked.Remove(path);
            _there.Remove(path);
            _pictures?.LetGo(path);
        }
    }
}

/// <summary>
/// The room behind one shop's window: at once when the window opens, or as soon as its picture is there; another hour's comes over the last one's
/// within a second (<c>shop-rooms.css</c>), with "Reduce motion" at once. Nothing stays when the window closes.
/// </summary>
sealed class RoomScene(TownRooms rooms, UiElement element)
{
    /// <summary>From the back to the front: the last one is the hour's, one before it is on its way out.</summary>
    readonly List<(string Path, UiElement Element)> _pictures = [];

    /// <summary>Whose window is open; null while it is closed.</summary>
    public ShopKind? Shop { get; private set; }

    public bool Shows(string path) => _pictures.Exists(picture => picture.Path == path);

    /// <summary>The window opens, or the open one becomes another shop's.</summary>
    public void Open(ShopKind? shop)
    {
        if (Shop != shop)
            Close();
        Shop = shop;
        Look(softly: false);
    }

    public void Close()
    {
        Shop = null;
        RemoveBefore(_pictures.Count);
        rooms.LetGo();
    }

    /// <summary>Shows the picture of now if it is there and isn't shown yet.</summary>
    internal void Look(bool softly)
    {
        if (Shop is not { } shop || rooms.Ready(shop) is not { } path || _pictures is [.., var last] && last.Path == path)
            return;
        var picture = Markup.Element($"""<div class="shop-room" style="background-image: url('{path}')"></div>""");
        element.Append(picture);
        _pictures.Add((path, picture));
        rooms.Moves?.Show(picture, path);
        Log.Info("Rooms", $"behind the window: {Path.GetFileNameWithoutExtension(path)}");
        if (softly && !element.Document!.Styles.Environment.ReducedMotion)
        {
            picture.AddClass("is-coming");
            picture.AddEventListener("animationend", _ => LeaveOnly(picture));
            // The setting came on meanwhile: the picture stands there at once.
            picture.AddEventListener("animationcancel", _ => LeaveOnly(picture));
            // A mod's sheet may have no fade, and then nothing ends: the picture covers the window already.
            var fades = false;
            picture.AddEventListener("animationstart", _ => fades = true);
            AfterFrames(3, () =>
            {
                if (!fades)
                    LeaveOnly(picture);
            });
        }
        else
            LeaveOnly(picture);
    }

    /// <summary>A fade is said to begin in the frame after the one it begins in.</summary>
    void AfterFrames(int count, Action act) => element.Document!.RequestAnimationFrame(_ =>
    {
        if (count == 1)
            act();
        else
            AfterFrames(count - 1, act);
    });

    /// <summary>What lies behind a picture that covers it goes.</summary>
    void LeaveOnly(UiElement picture)
    {
        RemoveBefore(_pictures.FindIndex(shown => shown.Element == picture));
        rooms.LetGo();
    }

    void RemoveBefore(int count)
    {
        for (; count > 0; count--)
        {
            rooms.Moves?.Hide(_pictures[0].Element);
            _pictures[0].Element.Remove();
            _pictures.RemoveAt(0);
        }
    }
}
