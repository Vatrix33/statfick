using System.Numerics;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Dom;
using Statventure.UI.Paint;
using CanvasImage = Statventure.Canvas.CanvasImage;
using CanvasRenderer = Statventure.Canvas.Canvas;

namespace Statventure.Tests.Ui;

/// <summary>
/// What moves in a painted picture (GM6-115; <see cref="MovingPicture"/>), drawn over that picture as the shops' rooms are: at its place however
/// large the window is, only what the record names, only so often, never the same again, and nothing at all while nothing may move.
/// </summary>
[Collection("GPU")]
public class MovingPictureTests(GpuFixture gpu)
{
    const int Width = 192, Height = 135;

    /// <summary>A picture without two pixels alike beside each other, smooth enough to be drawn at any size.</summary>
    static RgbaImage Painted()
    {
        var image = new RgbaImage(Width, Height);
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                image[x, y] = ((byte)(110 + 60 * Math.Sin(x * 0.35)), (byte)(110 + 60 * Math.Sin(y * 0.31)), (byte)(110 + 60 * Math.Sin((x + y) * 0.2)), 255);
        return image;
    }

    /// <summary>The sheet: a map of light in its corner (16 x 12), then what a test lays beside it from (20, 0) on.</summary>
    static RgbaImage Sheet(Func<int, int, (byte, byte, byte, byte)>? map = null, Func<int, int, (byte, byte, byte, byte)>? piece = null)
    {
        var image = new RgbaImage(200, 140);
        for (var y = 0; y < 12; y++)
            for (var x = 0; x < 16; x++)
                image[x, y] = map?.Invoke(x, y) ?? (0, 0, 0, 255);
        if (piece is not null)
            for (var y = 0; y < 140; y++)
                for (var x = 20; x < 200; x++)
                    image[x, y] = piece(x - 20, y);
        return image;
    }

    static readonly PictureMoves Nothing = new() { Size = new(Width, Height), Map = new(16, 12) };

    /// <summary>A document with the picture as the ground of a box, and what moves over it.</summary>
    sealed class Scene : IDisposable
    {
        readonly GpuDevice _device;
        readonly CanvasImage _picture, _sheet;
        readonly UiPainter _painter;
        readonly CanvasRenderer _canvas;
        readonly SurfaceViews _views;
        readonly int _width, _height;
        double _time = 1;

        public Scene(GpuDevice device, PictureMoves moves, RgbaImage sheet, int width = Width, int height = Height, RgbaImage? picture = null, string css = "", string over = "")
        {
            (_device, _width, _height) = (device, width, height);
            _picture = new CanvasImage(picture ?? Painted());
            _sheet = new CanvasImage(sheet);
            Document = new UiDocument(TestFonts.Library);
            Document.AddStylesheet("body { margin: 0; background: #0d0907; } .room { position: absolute; inset: 0; background: url(room.jpg) center top / cover no-repeat; } surface { position: absolute; inset: 0; width: 100%; height: 100%; } " + css);
            Markup.SetInnerHtml(Document.Body, $"<div class=room><surface></surface></div>{over}");
            Document.SetViewport(width, height);
            Document.Layout.Context.ImageSize = _ => new Vector2(_picture.Width, _picture.Height);
            _views = new SurfaceViews(Document);
            Moving = new MovingPicture(device, Document, moves, () => HasSheet ? _sheet : null, () => Allowed);
            _views.Show(Surface, Moving);
            _painter = new UiPainter(Document) { SurfaceTexture = _views.Texture, SurfacePicture = _views.PictureOf, ImageTexture = _ => _picture };
            _canvas = new CanvasRenderer(device);
            // A frame client's first frame has no time before it.
            Document.Update(_time);
        }

        public UiDocument Document { get; }
        public MovingPicture Moving { get; }
        public bool Allowed { get; set; } = true;
        public bool HasSheet { get; set; } = true;
        public UiElement Surface => Document.QuerySelector("surface")!;

        public void Go(double seconds) => Document.Update(_time += seconds);

        public RgbaImage Paint()
        {
            using var target = GpuImage.CreateRenderTarget(_device, _width, _height);
            var frame = _device.BeginFrame();
            _views.Update(frame);
            _canvas.Begin(_width, _height);
            _painter.Paint(_canvas);
            _canvas.Render(frame, target);
            _device.EndFrame(frame);
            _device.WaitIdle();
            return new RgbaImage(_width, _height, target.ReadPixels());
        }

        /// <summary>The picture with nothing over it.</summary>
        public RgbaImage Still()
        {
            Allowed = false;
            var still = Paint();
            Allowed = true;
            return still;
        }

        public void Dispose()
        {
            _device.WaitIdle();
            Moving.Dispose();
            _painter.Dispose();
            _canvas.Dispose();
            _picture.Dispose();
            _sheet.Dispose();
        }
    }

    /// <summary>How far two pictures are apart at most, in one colour of one pixel, and where they differ by more than <paramref name="over"/>: left, top, right, bottom.</summary>
    static (int Most, (int Left, int Top, int Right, int Bottom)? Where) Apart(RgbaImage a, RgbaImage b, int over = 1)
    {
        var most = 0;
        (int Left, int Top, int Right, int Bottom)? where = null;
        for (var y = 0; y < a.Height; y++)
            for (var x = 0; x < a.Width; x++)
            {
                var at = (y * a.Width + x) * 4;
                var here = Enumerable.Range(at, 3).Max(i => Math.Abs(a.Pixels[i] - b.Pixels[i]));
                most = Math.Max(most, here);
                if (here > over)
                    where = where is { } w ? (Math.Min(w.Left, x), Math.Min(w.Top, y), Math.Max(w.Right, x + 1), Math.Max(w.Bottom, y + 1)) : (x, y, x + 1, y + 1);
            }
        return (most, where);
    }

    /// <summary>A cut-out of the picture itself can't be seen where it lies, however the picture covers its box: it is where the painter puts the picture.</summary>
    [Theory]
    [InlineData(192, 135)]
    [InlineData(384, 270)]
    [InlineData(288, 180)] // Wider: the lower part is cut off.
    [InlineData(150, 200)] // Higher: both sides are.
    [InlineData(131, 77)]
    public void ACutOutLiesWhereThePictureHasIt(int width, int height)
    {
        var picture = Painted();
        var moves = Nothing with { Layers = [new PictureLayer.Still(new(40, 20, 150, 90), new(20, 0))] };
        using var scene = new Scene(gpu.Device, moves, Sheet(piece: (x, y) => x < 110 && y < 70 ? picture[x + 40, y + 20] : default), width, height);
        scene.Go(0.1);
        var (most, _) = Apart(scene.Still(), scene.Paint(), over: 4);
        Assert.InRange(most, 0, 6);
        Assert.Equal((width, height), (scene.Moving.Picture!.Width, scene.Moving.Picture.Height));
        Assert.Equal(1, scene.Moving.DrawCount);
        // And it is drawn: another one can be seen, in its place alone.
        using var other = new Scene(gpu.Device, moves, Sheet(piece: (x, y) => x < 110 && y < 70 ? ((byte)255, (byte)0, (byte)0, (byte)255) : default), width, height);
        other.Go(0.1);
        var scale = MathF.Max(width / (float)Width, height / (float)Height);
        var left = (width - Width * scale) / 2;
        var where = Apart(other.Still(), other.Paint(), over: 40).Where!.Value;
        void Near(float expected, int found, int end) => Assert.InRange(found, Math.Clamp(expected, 0, end) - 1.6f, Math.Clamp(expected, 0, end) + 1.6f);
        Near(left + 40 * scale, where.Left, width);
        Near(20 * scale, where.Top, height);
        Near(left + 150 * scale, where.Right, width);
        Near(90 * scale, where.Bottom, height);
    }

    /// <summary>Half see-through it covers half of what is under it.</summary>
    [Fact]
    public void ACutOutIsLaidDownWithItsOpacity()
    {
        var ground = new RgbaImage(Width, Height);
        Array.Fill(ground.Pixels, (byte)255);
        using var scene = new Scene(gpu.Device, Nothing with { Layers = [new PictureLayer.Still(new(40, 20, 150, 90), new(20, 0))] }, Sheet(piece: (_, _) => (200, 100, 0, 128)), picture: ground);
        scene.Go(0.1);
        var (r, g, b, _) = scene.Paint()[90, 50];
        Assert.InRange(r, 225, 229);
        Assert.InRange(g, 175, 179);
        Assert.InRange(b, 125, 129);
    }

    /// <summary>Whoever wants no movement sees the picture as it is painted, at once, and its time stands still.</summary>
    [Fact]
    public void WhileNothingMayMoveThePictureStandsAsItIsPainted()
    {
        using var scene = new Scene(gpu.Device, Lively, Sheet(map: (_, _) => (255, 255, 255, 255), piece: (_, _) => (255, 80, 0, 255)));
        scene.Go(2);
        var moving = scene.Paint();
        scene.Allowed = false;
        var still = scene.Paint();
        Assert.True(Apart(moving, still).Most > 40);
        Assert.Null(scene.Moving.Texture);
        scene.Go(1);
        Assert.Equal((2, 1), (Math.Round(scene.Moving.Time, 6), scene.Moving.DrawCount));
        scene.Allowed = true;
        // While its sheet isn't there it is the same.
        scene.HasSheet = false;
        Assert.Equal(still.Pixels, scene.Paint().Pixels);
        scene.HasSheet = true;
        Assert.True(Apart(scene.Paint(), still).Most > 40);
        // The painted picture by itself is that very one.
        scene.Document.QuerySelector("surface")!.Remove();
        scene.Document.Update(10);
        Assert.Equal(still.Pixels, scene.Paint().Pixels);
    }

    /// <summary>A flame, steam, sparks of both kinds and a light.</summary>
    static readonly PictureMoves Lively = Nothing with
    {
        Layers =
        [
            new PictureLayer.Flame(new(40, 60, 80, 100), new(20, 0), 100, 40, 1),
            new PictureLayer.Steam(new(130, 90), 6, 60, "#ffffff", 0.8f),
            new PictureLayer.Rising(new(60, 80), 12, 50, 20, "#ff8a2c"),
            new PictureLayer.Struck(new(150, 60), 40),
        ],
        Lights = [new(0.5f, 1), new(0.5f, 0.6f)],
    };

    /// <summary>At most thirty times a second however many frames the window has; a new size at once; out of view not at all.</summary>
    [Fact]
    public void ItIsDrawnThirtyTimesASecondAtMost()
    {
        using var scene = new Scene(gpu.Device, Lively, Sheet());
        for (var frame = 0; frame < 120; frame++)
        {
            scene.Go(1 / 120.0);
            scene.Paint();
        }
        Assert.InRange(scene.Moving.DrawCount, 29, 31);
        var drawn = scene.Moving.DrawCount;
        scene.Paint();
        Assert.Equal(drawn, scene.Moving.DrawCount);
        scene.Document.SetViewport(100, 80);
        scene.Go(0);
        scene.Paint();
        Assert.Equal((drawn + 1, 100), (scene.Moving.DrawCount, scene.Moving.Picture!.Width));
        scene.Surface.SetAttribute("style", "visibility: hidden");
        scene.Go(1);
        scene.Paint();
        Assert.Equal(drawn + 1, scene.Moving.DrawCount);
    }

    /// <summary>A flame begins as it is painted; then it licks from its foot up, which stands still, and no farther than its reach.</summary>
    [Fact]
    public void AFlameLicksFromItsFootUp()
    {
        // As high as wide, with a foot of eight rows.
        static (byte, byte, byte, byte) Tongue(int x, int y) => y < 40 && Math.Abs(x - 20) < 2 + y * 0.4 ? ((byte)255, (byte)(y * 6), (byte)(x * 6), (byte)255) : default;
        var moves = Nothing with { Layers = [new PictureLayer.Flame(new(80, 60, 120, 100), new(20, 0), 100, 40, 1)] };
        using var scene = new Scene(gpu.Device, moves, Sheet(piece: Tongue), Width * 2, Height * 2);
        var ground = scene.Still();
        var painted = scene.Paint();
        var different = new HashSet<string>();
        for (var i = 0; i < 24; i++)
        {
            scene.Go(i == 0 ? 2 : 0.17);
            var now = scene.Paint();
            var (left, top, right, bottom) = Apart(ground, now, over: 2).Where!.Value;
            Assert.InRange(top, (60 - 0.62f * 40) * 2 - 3, 100 * 2);
            Assert.InRange(left, (80 - 0.16f * 40) * 2 - 3, 200);
            Assert.InRange(right, 200, (120 + 0.16f * 40) * 2 + 3);
            Assert.InRange(bottom, 197, 201);
            // The foot's last rows hardly move, its tip does.
            for (var x = 172; x < 228; x += 4)
            {
                Assert.InRange(Math.Abs(now[x, 197].G - painted[x, 197].G), 0, 24);
                Assert.InRange(Math.Abs(now[x, 197].B - painted[x, 197].B), 0, 4);
            }
            different.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(now.Pixels)));
        }
        Assert.Equal(24, different.Count);
        Assert.True(Apart(painted, scene.Paint()).Most > 60);
        // At the first moment it is the painted one.
        using var cut = new Scene(gpu.Device, Nothing with { Layers = [new PictureLayer.Still(new(80, 60, 120, 100), new(20, 0))] }, Sheet(piece: Tongue), Width * 2, Height * 2);
        cut.Go(0.1);
        Assert.InRange(Apart(cut.Paint(), painted).Most, 0, 6);
    }

    /// <summary>A light dims what it lights by its share there, never more than its strength, and never brightens it; each wavers by itself.</summary>
    [Fact]
    public void ALightWaversWhereItFalls()
    {
        var ground = new RgbaImage(Width, Height);
        Array.Fill(ground.Pixels, (byte)200);
        for (var i = 3; i < ground.Pixels.Length; i += 4)
            ground.Pixels[i] = 255;
        // The first light has the left third for itself, the second the middle; the right one is dark.
        var moves = Nothing with { Lights = [new(0.30f, 1), new(0.10f, 0.6f)] };
        using var scene = new Scene(gpu.Device, moves, Sheet(map: (x, _) => (x < 5 ? (byte)255 : (byte)0, x is > 5 and < 11 ? (byte)255 : (byte)0, 0, 255)), picture: ground);
        Assert.Equal((200, 200), (scene.Paint()[20, 60].R, scene.Paint()[96, 60].R));
        var (first, second) = (new List<int>(), new List<int>());
        for (var i = 0; i < 60; i++)
        {
            scene.Go(i == 0 ? 2 : 0.23);
            var now = scene.Paint();
            first.Add(now[20, 60].R);
            second.Add(now[96, 60].R);
            Assert.Equal(200, now[180, 60].R);
        }
        Assert.InRange(first.Min(), 139, 165);
        Assert.InRange(first.Max(), 180, 200);
        Assert.InRange(second.Min(), 179, 188);
        Assert.InRange(second.Max(), 192, 200);
        // Not one the shadow of the other.
        Assert.Contains(first.Zip(second), pair => pair.First < 165 && pair.Second > 192);
        Assert.Contains(first.Zip(second), pair => pair.First > 178 && pair.Second < 189);
    }

    /// <summary>Two lanterns of one kind don't breathe in step.</summary>
    [Fact]
    public void TwoLightsOfAKindWaverEachByItself()
    {
        var ground = new RgbaImage(Width, Height);
        Array.Fill(ground.Pixels, (byte)255);
        var moves = Nothing with { Lights = [new(0.4f, 1), new(0.4f, 1), new(0.4f, 1)] };
        using var scene = new Scene(gpu.Device, moves, Sheet(map: (x, _) => (x < 5 ? (byte)255 : (byte)0, x is > 5 and < 10 ? (byte)255 : (byte)0, x > 10 ? (byte)255 : (byte)0, 255)), picture: ground);
        scene.Go(2);
        var apart = new int[3];
        for (var i = 0; i < 20; i++)
        {
            scene.Go(0.4);
            var now = scene.Paint();
            var (left, middle, right) = (now[20, 60].R, now[96, 60].R, now[180, 60].R);
            apart[0] = Math.Max(apart[0], Math.Abs(left - middle));
            apart[1] = Math.Max(apart[1], Math.Abs(middle - right));
            apart[2] = Math.Max(apart[2], Math.Abs(left - right));
        }
        Assert.All(apart, most => Assert.InRange(most, 25, 102));
    }

    /// <summary>A cut-out's ground is under the same light as the picture round it.</summary>
    [Fact]
    public void ACutOutStandsInTheLightRoundIt()
    {
        var picture = Painted();
        var moves = Nothing with { Layers = [new PictureLayer.Still(new(40, 20, 150, 90), new(20, 0))], Lights = [new(0.6f, 1)] };
        RgbaImage At(bool cut)
        {
            using var scene = new Scene(gpu.Device, cut ? moves : moves with { Layers = [] },
                Sheet(map: (_, _) => (200, 0, 0, 255), piece: (x, y) => x < 110 && y < 70 ? picture[x + 40, y + 20] : default));
            scene.Go(3);
            return scene.Paint();
        }
        var with = At(cut: true);
        Assert.InRange(Apart(with, At(cut: false)).Most, 0, 3);
        Assert.True(Apart(with, picture).Most > 10);
    }

    /// <summary>Steam rises over its place and thins out, sparks climb over theirs, and off the iron they fly now and then, not all the time.</summary>
    [Fact]
    public void SteamAndSparksStayOverTheirPlaces()
    {
        var ground = new RgbaImage(Width, Height);
        for (var i = 3; i < ground.Pixels.Length; i += 4)
            ground.Pixels[i] = 255;
        (List<(int Left, int Top, int Right, int Bottom)?> Where, List<int> Most) Seen(PictureLayer layer)
        {
            using var scene = new Scene(gpu.Device, Nothing with { Layers = [layer] }, Sheet(), Width * 2, Height * 2, ground);
            var still = scene.Still();
            var (where, most) = (new List<(int, int, int, int)?>(), new List<int>());
            for (var i = 0; i < 40; i++)
            {
                scene.Go(0.31);
                var apart = Apart(still, scene.Paint(), over: 12);
                where.Add(apart.Where);
                most.Add(apart.Most);
            }
            return (where, most);
        }
        var (steam, thick) = Seen(new PictureLayer.Steam(new(100, 110), 8, 80, "#ffffff", 0.5f));
        Assert.All(thick, most => Assert.InRange(most, 60, 142));
        Assert.All(steam, at =>
        {
            Assert.InRange(at!.Value.Top, 30 * 2, 80 * 2);
            Assert.InRange(at.Value.Bottom, 100 * 2, 139 * 2);
            Assert.InRange(at.Value.Left, 60 * 2, 100 * 2);
            Assert.InRange(at.Value.Right, 100 * 2, 140 * 2);
        });
        var (rising, bright) = Seen(new PictureLayer.Rising(new(100, 110), 10, 80, 12, "#ff8a2c"));
        Assert.All(bright, most => Assert.True(most > 20, $"{most}"));
        Assert.InRange(bright.Count(most => most > 60), 25, 40);
        Assert.All(rising, at => Assert.True(at is { Top: > 20 * 2, Bottom: < 115 * 2, Left: > 60 * 2, Right: < 140 * 2 }, $"{at}"));
        var (struck, _) = Seen(new PictureLayer.Struck(new(100, 60), 40));
        Assert.InRange(struck.Count(at => at is null), 12, 34);
        Assert.All(struck.Where(at => at is not null), at => Assert.True(at is { Top: > 15 * 2, Bottom: < 85 * 2, Left: > 55 * 2, Right: < 145 * 2 }, $"{at}"));
    }

    /// <summary>Steam climbs, and there is less of it the higher it gets.</summary>
    [Fact]
    public void SteamClimbsAndThinsOut()
    {
        var ground = new RgbaImage(Width, Height);
        for (var i = 3; i < ground.Pixels.Length; i += 4)
            ground.Pixels[i] = 255;
        using var scene = new Scene(gpu.Device, Nothing with { Layers = [new PictureLayer.Steam(new(100, 110), 8, 80, "#ffffff", 0.5f)] }, Sheet(), Width * 2, Height * 2, ground);
        // The thickest of a row: a fifth of the way up, and nine tenths.
        static int Thickest(RgbaImage image, float up) => Enumerable.Range(0, Width * 2).Max(x => image[x, (int)((110 - 80 * up) * 2)].R);
        // How unlike the picture is to an earlier one moved up by so many pixels.
        static long Unlike(RgbaImage now, RgbaImage before, int up)
        {
            var sum = 0L;
            for (var y = 90; y < 180; y++)
                for (var x = 140; x < 260; x++)
                    sum += Math.Abs(now[x, y].R - before[x, y + up].R);
            return sum;
        }
        var (low, high) = (0, 0);
        var (climbed, sunk) = (0L, 0L);
        for (var i = 0; i < 30; i++)
        {
            scene.Go(0.31);
            var before = scene.Paint();
            scene.Go(0.1);
            var now = scene.Paint();
            (low, high) = (low + Thickest(now, 0.2f), high + Thickest(now, 0.9f));
            (climbed, sunk) = (climbed + Unlike(now, before, 6), sunk + Unlike(now, before, -6));
        }
        Assert.InRange(low / 30, 60, 142);
        Assert.InRange((double)high / low, 0.02, 0.4);
        Assert.True(climbed * 2 < sunk, $"{climbed} up, {sunk} down");
    }

    /// <summary>In two minutes no picture comes a second time: nobody sees a loop begin again.</summary>
    [Fact]
    public void NoMomentComesAgain()
    {
        var moves = Lively with { Lights = [], Layers = [Lively.Layers[0], Lively.Layers[1]] };
        using var scene = new Scene(gpu.Device, moves, Sheet(piece: (x, y) => x < 40 && y < 40 ? ((byte)255, (byte)(x * 5), (byte)(y * 5), (byte)255) : default));
        var small = new List<byte[]>();
        for (var i = 0; i < 240; i++)
        {
            scene.Go(0.5);
            var now = scene.Paint();
            small.Add([.. Enumerable.Range(0, 12 * 16).Select(k => now[44 + k % 12 * 8, 40 + k / 12 * 4].G)]);
        }
        for (var i = 0; i < small.Count; i++)
            for (var j = i + 1; j < small.Count; j++)
                Assert.True(small[i].Zip(small[j], (a, b) => Math.Abs(a - b)).Sum() > 60, $"as at {i / 2.0} s so at {j / 2.0} s");
    }

    /// <summary>It is part of the ground it lies on: the words over it are drawn as over the picture alone.</summary>
    [Fact]
    public void TheTextOverItKeepsItsSmoothing()
    {
        const string Css = "p { position: absolute; left: 10px; top: 20px; margin: 0; color: #fff; font-size: 20px; }";
        using var scene = new Scene(gpu.Device, Nothing, Sheet(), css: Css, over: "<p>The smithy</p>");
        scene.Go(0.1);
        var over = scene.Paint();
        Assert.Equal(1, scene.Moving.DrawCount);
        Assert.Equal(scene.Still().Pixels, over.Pixels);
    }

    /// <summary>A sheet on which not all is that the record names: nothing moves, rather than what lies there by chance.</summary>
    [Theory]
    [InlineData(70, 70, true)]
    [InlineData(71, 70, false)]
    [InlineData(70, 71, false)]
    public void ASheetThatIsTooSmallMovesNothing(int width, int height, bool moves)
    {
        var small = new RgbaImage(90, 70);
        Array.Fill(small.Pixels, (byte)255);
        using var scene = new Scene(gpu.Device, Nothing with { Layers = [new PictureLayer.Still(new(0, 0, width, height), new(20, 0))] }, small);
        scene.Go(0.1);
        Assert.Equal(moves, Apart(scene.Still(), scene.Paint()).Most > 40);
    }

    /// <summary>Let go it is on the document's frames no more.</summary>
    [Fact]
    public void LetGoItStandsStill()
    {
        using var scene = new Scene(gpu.Device, Lively, Sheet());
        scene.Go(1);
        scene.Moving.Dispose();
        scene.Go(1);
        Assert.Equal(1, Math.Round(scene.Moving.Time, 6));
    }
}
