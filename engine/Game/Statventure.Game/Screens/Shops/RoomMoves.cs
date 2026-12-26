using Statventure.Core;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Records;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Shops;

/// <summary>What lets the painted rooms' fire, sparks, steam and light move (GM6-115): on the game's window, or a test's own; without it they stand still.</summary>
interface IRoomMoves
{
    /// <summary>What moves in <paramref name="picture"/> moves in <paramref name="room"/>, the element it is the background of.</summary>
    void Show(UiElement room, string picture);

    /// <summary>The room goes.</summary>
    void Hide(UiElement room);
}

/// <summary>
/// The rooms' movement on the game's window (GM6-115; Docs/Game/Towns.md, "How it works"): over a room's picture lies a <c>surface</c> that shows its
/// <see cref="MovingPicture"/>. What moves lies beside the picture, a record <c>&lt;picture&gt;-moves</c> and its sheet <c>&lt;picture&gt;-moves.png</c>,
/// which is loaded beside the frame once the window is open and let go with the room. A picture without them stands still, and so does one whose own
/// come from under it: a mod that brings another picture shows no fire of the old one's.
/// </summary>
sealed class WindowRoomMoves(GpuDevice device, SurfaceViews surfaces, UiPictures pictures, UiDocument document, Func<bool> setting) : IRoomMoves, IDisposable
{
    sealed record Shown(UiElement Surface, MovingPicture Picture, string Sheet);

    readonly Dictionary<UiElement, Shown> _shown = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<string> _asked = new(StringComparer.Ordinal);

    /// <summary>The one place that says whether anything in the rooms moves: not with the system's "Reduce motion", nor without the game's "Shop animations".</summary>
    public bool Moves => !document.Styles.Environment.ReducedMotion && setting();

    /// <summary>What moves in a room now (tests).</summary>
    internal MovingPicture? In(UiElement room) => _shown.GetValueOrDefault(room)?.Picture;

    public void Show(UiElement room, string picture)
    {
        var name = Path.ChangeExtension(picture, null) + "-moves";
        var sheet = name + ".png";
        if (document.Files is not { } data || Read(data, picture, name, sheet) is not { } moves)
            return;
        var surface = Markup.Element("""<surface class="shop-room-moves"></surface>""");
        room.Append(surface);
        var moving = new MovingPicture(device, document, moves, pictures, sheet, () => Moves && Ask(sheet));
        surfaces.Show(surface, moving);
        _shown[room] = new Shown(surface, moving, sheet);
        if (pictures.IsThere(sheet))
            surface.AddClass("is-there");
    }

    /// <summary>The sheet is loaded only when something is to move.</summary>
    bool Ask(string sheet)
    {
        if (_asked.Add(sheet))
            pictures.Load(sheet, there =>
            {
                foreach (var shown in _shown.Values.Where(shown => there && shown.Sheet == sheet))
                    shown.Surface.AddClass("is-there");
            });
        return true;
    }

    /// <summary>What moves in a picture, if its data says so and is sound; damaged data is said in the log, and the picture stands still.</summary>
    static PictureMoves? Read(VirtualFileSystem data, string picture, string name, string sheet)
    {
        if (!data.Exists(name) || !data.Exists(sheet))
            return null;
        int Top(string path) => data.LayersOf(path)[^1];
        if (Top(name) < Top(picture) || Top(sheet) < Top(picture))
            return null;
        try
        {
            var moves = data.Load<PictureMoves>(name);
            if (RecordChecks.Check(moves) is not [var problem, ..])
                return moves;
            Log.Warning("Rooms", $"{name}: {problem}");
        }
        catch (DataFileException problem)
        {
            Log.Warning("Rooms", problem.Message);
        }
        return null;
    }

    public void Hide(UiElement room)
    {
        if (!_shown.Remove(room, out var shown))
            return;
        surfaces.Hide(shown.Surface);
        shown.Picture.Dispose();
        // The same hour's picture may have come again over the one that goes.
        if (!_shown.Values.Any(other => other.Sheet == shown.Sheet) && _asked.Remove(shown.Sheet))
            pictures.LetGo(shown.Sheet);
    }

    public void Dispose()
    {
        foreach (var room in _shown.Keys.ToList())
            Hide(room);
    }
}
