using System.Diagnostics;
using Statventure.Game.Screens.Shops;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// What moves in the painted rooms behind the shops' windows (GM6-115; <see cref="WindowRoomMoves"/>): over its picture while its window is open,
/// loaded then and let go with it; not with "Reduce motion" or without "Shop animations"; and the still picture for whatever has none, a
/// damaged one or another picture's.
/// </summary>
[Collection("GPU")]
public class RoomMovesTests(GpuFixture gpu)
{
    const string Day = "ui/images/rooms/smithy-oak-day", Dusk = "ui/images/rooms/smithy-oak-dusk", Night = "ui/images/rooms/smithy-oak-night";

    static readonly PictureMoves Fire = new() { Size = new(32, 22), Layers = [new PictureLayer.Struck(new(16, 11), 6)] };

    static byte[] Png(int width, int height)
    {
        using var folder = new ScratchFolder();
        var image = new RgbaImage(width, height);
        Array.Fill(image.Pixels, (byte)255);
        ImageFile.SavePng(folder["one.png"], image);
        return File.ReadAllBytes(folder["one.png"]);
    }

    static void Add(PackWriter writer, string room, PictureMoves? moves, bool sheet = true, bool picture = true)
    {
        if (picture)
            writer.Add(room + ".jpg", Png(32, 22));
        if (sheet)
            writer.Add(room + "-moves.png", Png(40, 30));
        if (moves is not null)
            writer.AddRecord(room + "-moves", moves);
    }

    /// <summary>A window of the smithy in Millhaven, its pictures those of a pack made for the test, with what moves in them on the test's GPU device.</summary>
    sealed class Room : IDisposable
    {
        readonly GpuDevice _device;
        readonly UiPictures _pictures;
        public readonly ScratchFolder Folder = new();
        public readonly ShopWindow W;
        public readonly SurfaceViews Surfaces;
        public readonly WindowRoomMoves Moves;
        public bool Setting = true;

        public Room(GpuDevice device, Action<PackWriter> fill, Action<PackWriter>? mod = null, double hour = 17.9)
        {
            _device = device;
            var writer = new PackWriter();
            fill(writer);
            writer.Write(Folder["rooms.pak"]);
            W = new ShopWindow(place: ShopWindow.Millhaven, extra: Folder["rooms.pak"]);
            if (mod is not null)
            {
                var over = new PackWriter();
                mod(over);
                over.Write(Folder["mod.pak"]);
                W.Document.Files = new VirtualFileSystem(
                    [.. new[] { "ui.pak", "data.pak" }.Select(name => Mount.Pack(Path.Combine(TestPaths.Packs, name))), Mount.Pack(Folder["rooms.pak"]), Mount.Pack(Folder["mod.pak"])]);
            }
            Surfaces = new SurfaceViews(W.Document);
            _pictures = new UiPictures(W.Document, device, new UiResources(W.Document, _ => { }));
            Moves = new WindowRoomMoves(device, Surfaces, _pictures, W.Document, () => Setting);
            W.Rooms.AtOnce = true;
            W.Towns.Rooms.Moves = Moves;
            // Anew, so that what is there now is there at once.
            W.Towns.Place = null;
            W.Towns.Minutes = hour * 60;
            W.Towns.Place = ShopWindow.Millhaven;
        }

        public UiElement[] Behind => [.. W.Document.QuerySelector("#shop-scene")?.ElementChildren ?? []];
        public MovingPicture? Moving => Behind is [.., var room] ? Moves.In(room) : null;
        public int Sheets => _pictures.Count;

        public void Frame()
        {
            W.H.Frame();
            var frame = _device.BeginFrame();
            _pictures.Upload(frame);
            Surfaces.Update(frame);
            _device.EndFrame(frame);
        }

        /// <summary>Frames until something moves, a minute at the most.</summary>
        public void UntilItMoves()
        {
            for (var watch = Stopwatch.StartNew(); Moving?.Texture is null; Thread.Sleep(1))
            {
                Assert.True(watch.Elapsed.TotalSeconds < 60, "waited a minute");
                Frame();
            }
        }

        /// <summary>So many frames in which something might come from another thread.</summary>
        public void Wait(int frames = 20)
        {
            for (var i = 0; i < frames; i++, Thread.Sleep(2))
                Frame();
        }

        public bool Reduced
        {
            set => W.Document.Styles.SetEnvironment(W.Document.Styles.Environment with { ReducedMotion = value });
        }

        public void Dispose()
        {
            _device.WaitIdle();
            Moves.Dispose();
            _pictures.Dispose();
            W.Dispose();
            Folder.Dispose();
        }
    }

    [Fact]
    public void ARoomMovesWhileItsWindowIsOpen()
    {
        using var room = new Room(gpu.Device, pack => Add(pack, Day, Fire));
        // Nothing is loaded before that.
        room.Wait();
        Assert.Equal(0, room.Sheets);
        room.W.Open("blacksmith");
        var surface = Assert.Single(Assert.Single(room.Behind).ElementChildren);
        Assert.Equal("surface", surface.Tag);
        room.UntilItMoves();
        Assert.Same(room.Moving, room.Surfaces.PictureOf(surface));
        // It fills the room, softly, and takes no click.
        room.W.H.Wait(0.6);
        Assert.Equal(1, surface.Style!.Opacity);
        Assert.Equal((room.Behind[0].Box!.ContentWidth, room.Behind[0].Box!.ContentHeight), (surface.Box!.ContentWidth, surface.Box.ContentHeight));
        var moving = room.Moving!;
        room.Wait(5);
        Assert.True(moving.Time > 0.5);
        room.W.Screen.Frame.Close();
        room.Wait(2);
        Assert.Null(room.Surfaces.PictureOf(surface));
        Assert.Equal(0, room.Sheets);
        // And stands still from then on.
        var (time, drawn) = (moving.Time, moving.DrawCount);
        room.Wait(5);
        Assert.Equal((time, drawn), (moving.Time, moving.DrawCount));
    }

    /// <summary>The one place that decides: with the system's setting or without the game's it stands still, its sheet not even loaded; both ways while it is open.</summary>
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    public void BothSettingsDecide(bool reduced, bool setting, bool moves)
    {
        using var room = new Room(gpu.Device, pack => Add(pack, Day, Fire));
        (room.Reduced, room.Setting) = (reduced, setting);
        room.W.Open("blacksmith");
        if (moves)
            room.UntilItMoves();
        room.Wait();
        Assert.Equal((moves, moves ? 1 : 0), (room.Moving!.Texture is not null, room.Sheets));
        (room.Reduced, room.Setting) = (false, true);
        room.UntilItMoves();
        (room.Reduced, room.Setting) = (reduced, setting);
        room.Frame();
        Assert.Equal(moves, room.Moving!.Texture is not null);
    }

    /// <summary>The next hour's picture comes with its own movement, the last one's goes with it.</summary>
    [Fact]
    public void EachHourHasItsOwn()
    {
        using var room = new Room(gpu.Device, pack =>
        {
            Add(pack, Day, Fire);
            Add(pack, Dusk, Fire);
            Add(pack, Night, null, sheet: false);
        });
        room.W.Open("blacksmith");
        room.UntilItMoves();
        room.W.Towns.Minutes = 18 * 60;
        room.UntilItMoves();
        Assert.Equal((2, 2), (room.Behind.Count(behind => room.Moves.In(behind) is not null), room.Sheets));
        room.W.H.Wait(1.2);
        Assert.Equal((1, 1), (room.Behind.Length, room.Sheets));
        Assert.NotNull(room.Moving!.Texture);
        // The night has none, and the dusk that comes again while it is on its way keeps its sheet when the first one goes.
        room.W.Towns.Minutes = 20 * 60;
        Assert.Null(room.Moving);
        room.W.Towns.Minutes = 24 * 60 + 5 * 60;
        room.UntilItMoves();
        Assert.Equal(3, room.Behind.Length);
        room.W.H.Wait(1.2);
        Assert.Equal((1, 1), (room.Behind.Length, room.Sheets));
        room.Wait(3);
        Assert.Equal((1, 1), (room.Behind.Length, room.Sheets));
        Assert.NotNull(room.Moving!.Texture);
    }

    /// <summary>A picture without a record or without a sheet stands still, and nothing is said about it.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void APictureWithoutItStandsStill(bool record, bool sheet)
    {
        using var room = new Room(gpu.Device, pack => Add(pack, Day, record ? Fire : null, sheet));
        Assert.Empty(GameTesting.CaptureLog(() => Opened(room)).Where(line => line.Contains("-moves")));
        Assert.Empty(Assert.Single(room.Behind).ElementChildren);
        Assert.Equal(0, room.Sheets);
    }

    static void Opened(Room room)
    {
        room.W.Open("blacksmith");
        room.Wait(5);
    }

    /// <summary>A damaged record: the picture stands still, and the log says which and why.</summary>
    [Fact]
    public void ADamagedOneStandsStillAndIsSaid()
    {
        using var room = new Room(gpu.Device, pack => Add(pack, Day, Fire with { Layers = [new PictureLayer.Struck(new(1, 1), -1)] }));
        Assert.Contains(GameTesting.CaptureLog(() => Opened(room)), line => line.Contains("smithy-oak-day-moves") && line.Contains("reach"));
        Assert.Empty(Assert.Single(room.Behind).ElementChildren);
        // Another record in its place.
        using var other = new Room(gpu.Device, pack =>
        {
            Add(pack, Day, null);
            pack.AddRecord(Day + "-moves", new ModInfo { Name = "no movement" });
        });
        Assert.Contains(GameTesting.CaptureLog(() => Opened(other)), line => line.Contains("smithy-oak-day-moves") && line.Contains("mod.info"));
        Assert.Empty(Assert.Single(other.Behind).ElementChildren);
    }

    /// <summary>A mod's picture doesn't move as the game's: only with a record and a sheet of its own; and a mod may change those alone.</summary>
    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, true, true)]
    [InlineData(false, true, false, true)]
    [InlineData(false, false, true, true)]
    public void AModsPictureHasOnlyItsOwn(bool picture, bool record, bool sheet, bool moves)
    {
        using var room = new Room(gpu.Device, pack => Add(pack, Day, Fire), mod => Add(mod, Day, record ? Fire : null, sheet, picture));
        room.W.Open("blacksmith");
        Assert.Equal(moves, room.Moving is not null);
    }
}
