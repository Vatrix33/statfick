using System.Diagnostics;
using System.Numerics;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Packs;
using Statventure.UI;
using Statventure.UI.Dom;
using Statventure.UI.Paint;
using CanvasImage = Statventure.Canvas.CanvasImage;
using CanvasRenderer = Statventure.Canvas.Canvas;

namespace Statventure.Tests.Ui;

/// <summary>
/// Large pictures loaded beside the frame (GM6 step C2, <see cref="UiPictures"/>): there after a while and told of on the document's
/// thread, drawn as an image the styles alone name is, let go at every stage without a texture or a buffer left, and what can't be
/// shown reported as any image is.
/// </summary>
[Collection("GPU")]
public class UiPicturesTests(GpuFixture gpu)
{
    sealed class Setup : IDisposable
    {
        public readonly TempFolder Folder = new();
        public readonly VirtualFileSystem Files;
        public readonly UiDocument Document;
        public readonly List<string> Reports = [];
        public readonly UiPictures Pictures;
        readonly GpuDevice _device;
        readonly UiResources _resources;
        readonly Dictionary<string, CanvasImage> _plain = [];
        readonly UiPainter _painter;
        readonly CanvasRenderer _canvas;
        double _time;

        /// <summary>A picture whose every pixel differs from its neighbours; <paramref name="alpha"/>: some of it translucent.</summary>
        public static RgbaImage Pattern(int width, int height, bool alpha = false)
        {
            var image = new RgbaImage(width, height);
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    image[x, y] = ((byte)(x * 37 + y * 11), (byte)(x * 5 + y * 53), (byte)((x ^ y) * 9), alpha ? (byte)(255 - x % 7 * 30) : (byte)255);
            return image;
        }

        public Setup(GpuDevice device, string css = "", string html = "")
        {
            _device = device;
            ImageFile.SavePng(Folder["data/ui/images/even.png"], Pattern(96, 64));
            ImageFile.SavePng(Folder["data/ui/images/odd.png"], Pattern(97, 65));
            ImageFile.SavePng(Folder["data/ui/images/glass.png"], Pattern(96, 64, alpha: true));
            Folder.Write("data/ui/images/broken.png", "no picture"u8.ToArray());
            Files = new VirtualFileSystem([Mount.Folder(Folder["data"])]);
            Document = new UiDocument(TestFonts.Library) { Files = Files };
            Document.AddStylesheet("body { margin: 0; background: #203040; } " + css);
            Markup.SetInnerHtml(Document.Body, html);
            Document.SetViewport(200, 150);
            _resources = new UiResources(Document, Reports.Add);
            Pictures = new UiPictures(Document, device, _resources);
            CanvasImage? Drawn(string url)
            {
                if (Pictures.Find(url) is { } picture)
                    return picture;
                if (!_plain.TryGetValue(url, out var plain) && _resources.Image(url) is { } image)
                    _plain[url] = plain = new CanvasImage(image);
                return plain;
            }
            Document.Layout.Context.ImageSize = url => Drawn(url) is { } image ? new Vector2(image.Width, image.Height) : null;
            _painter = new UiPainter(Document) { ImageTexture = Drawn };
            _canvas = new CanvasRenderer(device);
        }

        public void Update() => Document.Update(_time += 1 / 60.0);

        /// <summary>Frames of the document until <paramref name="done"/>, a minute at the most.</summary>
        public void Until(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (!done())
            {
                Assert.True(watch.Elapsed.TotalSeconds < 60, "waited a minute");
                Update();
                Thread.Sleep(1);
            }
        }

        /// <summary>Asks for a picture and waits until it is told of.</summary>
        public bool Load(string url)
        {
            bool? there = null;
            Pictures.Load(url, answer => there = answer);
            Until(() => there is not null);
            return there!.Value;
        }

        public RgbaImage Render()
        {
            using var target = GpuImage.CreateRenderTarget(_device, 200, 150);
            var frame = _device.BeginFrame();
            Pictures.Upload(frame);
            _canvas.Begin(200, 150);
            _painter.Paint(_canvas);
            _canvas.Render(frame, target);
            _device.EndFrame(frame);
            _device.WaitIdle();
            return new RgbaImage(200, 150, target.ReadPixels());
        }

        public void Dispose()
        {
            Pictures.Dispose();
            _painter.Dispose();
            _canvas.Dispose();
            foreach (var image in _plain.Values)
                image?.Dispose();
            Files.Dispose();
            Folder.Dispose();
            _device.WaitIdle();
        }
    }

    const string Even = "ui/images/even.png";

    [Fact]
    public void APictureIsThereAfterAWhileAndToldOfOnTheDocumentsThread()
    {
        using var setup = new Setup(gpu.Device);
        var told = new List<(bool There, int Thread)>();
        setup.Pictures.Load(Even, there => told.Add((there, Environment.CurrentManagedThreadId)));
        // A second one who asks waits with the first; before the document runs again nobody is told.
        setup.Pictures.Load(Even, there => told.Add((there, Environment.CurrentManagedThreadId)));
        Assert.Null(setup.Pictures.Find(Even));
        Assert.Empty(told);
        setup.Until(() => told.Count > 0);
        Assert.Equal([(true, Environment.CurrentManagedThreadId), (true, Environment.CurrentManagedThreadId)], told);
        var picture = setup.Pictures.Find(Even)!;
        Assert.Equal((96, 64), (picture.Width, picture.Height));
        Assert.Equal((48, 32), (picture.Half!.Width, picture.Half.Height));
        // Asked for again it is there at once, and the same.
        setup.Pictures.Load(Even, there => told.Add((there, 0)));
        Assert.Equal((true, 0), told[^1]);
        Assert.Same(picture, setup.Pictures.Find(Even));
        Assert.Equal(1, setup.Pictures.Count);
        Assert.Empty(setup.Reports);
    }

    /// <summary>
    /// At its size, enlarged, a part of it, and shrunk to half and less: the same pixels as the image that only the styles name (which is
    /// held to Chromium by ImageScalingPaintReferenceTests); of an odd size too, and where it is translucent.
    /// </summary>
    [Theory]
    [InlineData("even")]
    [InlineData("odd")]
    [InlineData("glass")]
    public void ItIsDrawnAsAnyImageIs(string name)
    {
        var css = $$"""
            div { position: absolute; background: url(ui/images/{{name}}.png) center top / cover no-repeat; }
            #whole { left: 2px; top: 2px; width: {{(name == "odd" ? 97 : 96)}}px; height: {{(name == "odd" ? 65 : 64)}}px; }
            #large { left: 2px; top: 70px; width: 120px; height: 70px; }
            #half { left: 130px; top: 2px; width: 48px; height: 32px; }
            #less { left: 130px; top: 40px; width: 30px; height: 20px; }
            """;
        const string html = "<div id=\"whole\"></div><div id=\"large\"></div><div id=\"half\"></div><div id=\"less\"></div>";
        using var plain = new Setup(gpu.Device, css, html);
        plain.Update();
        var expected = plain.Render();
        using var setup = new Setup(gpu.Device, css, html);
        Assert.True(setup.Load($"ui/images/{name}.png"));
        Assert.Equal(expected.Pixels, setup.Render().Pixels);
        // A second frame draws it without a copy to be made.
        Assert.Equal(expected.Pixels, setup.Render().Pixels);
        Assert.NotNull(setup.Pictures.Find($"ui/images/{name}.png"));
        // The comparison is one of pictures.
        Assert.True(expected.Pixels.Chunk(4).Select(p => (p[0], p[1], p[2])).Distinct().Count() > 1000);
    }

    [Fact]
    public void WhatCantBeShownIsSaidAndReported()
    {
        using var setup = new Setup(gpu.Device);
        Assert.False(setup.Load("ui/images/gone.png"));
        Assert.False(setup.Load("ui/images/broken.png"));
        Assert.Equal(["'ui/images/gone.png' isn't in the game's data: it shows nothing", "'ui/images/broken.png' isn't a PNG or JPEG image: it shows nothing"], setup.Reports);
        Assert.Null(setup.Pictures.Find("ui/images/gone.png"));
        // It isn't kept as one that is on its way: once it is there, it can be asked for.
        ImageFile.SavePng(setup.Folder["data/ui/images/gone.png"], Setup.Pattern(4, 4));
        setup.Files.Reload();
        Assert.True(setup.Load("ui/images/gone.png"));
        // Without data there is nothing to wait for.
        bool? there = null;
        setup.Document.Files = null;
        setup.Pictures.Load(Even, answer => there = answer);
        Assert.False(there);
    }

    long Allocations()
    {
        Brutal.VulkanApi.Vma.VmaAllocatorEx.CalculateStatistics(gpu.Device.Allocator, out var statistics);
        return statistics.Total.Statistics.AllocationCount;
    }

    /// <summary>Let go while it is made, once it is there, once it was drawn, and with the window: nothing is told any more, and no texture or buffer stays.</summary>
    [Theory]
    [InlineData("while it is made")]
    [InlineData("before a frame has it")]
    [InlineData("after a frame has it")]
    [InlineData("with the window, while it is made")]
    [InlineData("with the window, before a frame has it")]
    [InlineData("with the window, after a frame has it")]
    public void NothingOfAPictureLetGoStays(string when)
    {
        gpu.Device.WaitIdle();
        var before = Allocations();
        var setup = new Setup(gpu.Device);
        gpu.Device.WaitIdle();
        var told = 0;
        setup.Pictures.Load(Even, _ => told++);
        var made = when.EndsWith("while it is made", StringComparison.Ordinal);
        if (!made)
        {
            setup.Until(() => told == 1);
            if (when.EndsWith("after a frame has it", StringComparison.Ordinal))
                setup.Render();
        }
        if (!when.StartsWith("with the window", StringComparison.Ordinal))
        {
            var with = Allocations();
            setup.Pictures.LetGo(Even);
            Assert.Null(setup.Pictures.Find(Even));
            Assert.Equal(0, setup.Pictures.Count);
            for (var frame = 0; frame < 4; frame++)
            {
                setup.Render();
                setup.Update();
                Thread.Sleep(made ? 50 : 0);
            }
            if (!made)
                Assert.True(Allocations() < with, "its memory isn't free before the window closes");
            // It can be asked for again.
            Assert.True(setup.Load(Even));
        }
        Assert.Equal(made ? 0 : 1, told);
        setup.Dispose();
        gpu.Device.WaitIdle();
        Assert.Equal(before, Allocations());
    }

    /// <summary>
    /// A large picture lies in memory of its own, its textures and what is copied into them: in a block shared with all else, whatever else lies there
    /// kept the whole of it (some 115 MB behind the shops' windows, as long as the program ran).
    /// </summary>
    [Fact]
    public void AllItsMemoryGoesBack()
    {
        (int Blocks, ulong Bytes) Held()
        {
            Brutal.VulkanApi.Vma.VmaAllocatorEx.CalculateStatistics(gpu.Device.Allocator, out var statistics);
            return ((int)statistics.Total.Statistics.BlockCount, (ulong)statistics.Total.Statistics.BlockBytes);
        }
        using var setup = new Setup(gpu.Device);
        ImageFile.SavePng(setup.Folder["data/ui/images/large.png"], Setup.Pattern(1920, 1350));
        setup.Files.Reload();
        setup.Render();
        gpu.Device.WaitIdle();
        var before = Held();
        Assert.True(setup.Load("ui/images/large.png"));
        Assert.Equal(before.Blocks + 3, Held().Blocks);
        // Something made after it, which outlives it.
        using var other = GpuImage.CreateRenderTarget(gpu.Device, 64, 64);
        var more = Held();
        // Drawn once it needs no copy any more, only its textures.
        for (var frame = 0; frame < 4; frame++)
            setup.Render();
        Assert.Equal(more.Blocks - 1, Held().Blocks);
        setup.Pictures.LetGo("ui/images/large.png");
        for (var frame = 0; frame < 4; frame++)
            setup.Render();
        Assert.Equal(more.Blocks - 3, Held().Blocks);
        Assert.True(Held().Bytes <= more.Bytes - 2 * 1920 * 1350 * 4, "its memory isn't given back");
    }

    /// <summary>Let go while it is made and asked for again at once (the hero leaves a town and comes back): the second one is told of, once, and it alone is there.</summary>
    [Fact]
    public void AskedForAgainAtOnceItComesOnce()
    {
        using var setup = new Setup(gpu.Device);
        var told = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            var which = $"{i}";
            setup.Pictures.Load(Even, there => told.Add(which + there));
            if (i < 4)
                setup.Pictures.LetGo(Even);
        }
        setup.Until(() => told.Count > 0);
        for (var frame = 0; frame < 5; frame++)
        {
            setup.Render();
            setup.Update();
            Thread.Sleep(10);
        }
        Assert.Equal(["4True"], told);
        Assert.Equal(1, setup.Pictures.Count);
    }

    /// <summary>A mod's picture of any shape: a single pixel, a line, one far wider than any window.</summary>
    [Theory]
    [InlineData(1, 1, 1, 1)]
    [InlineData(1, 90, 1, 45)]
    [InlineData(301, 1, 151, 1)]
    [InlineData(UiResources.MostOnASide, 2, UiResources.MostOnASide / 2, 1)]
    public void AnyShapeCanBeShown(int width, int height, int halfWidth, int halfHeight)
    {
        using var setup = new Setup(gpu.Device, "div { position: absolute; inset: 0; background: url(ui/images/shape.png) center top / cover no-repeat; }", "<div></div>");
        var image = new RgbaImage(width, height);
        image.Pixels.AsSpan().Fill(255);
        ImageFile.SavePng(setup.Folder["data/ui/images/shape.png"], image);
        setup.Files.Reload();
        Assert.True(setup.Load("ui/images/shape.png"));
        var picture = setup.Pictures.Find("ui/images/shape.png")!;
        Assert.Equal((width, height, halfWidth, halfHeight), (picture.Width, picture.Height, picture.Half!.Width, picture.Half.Height));
        Assert.All(setup.Render().Pixels, value => Assert.Equal(255, value));
        Assert.Empty(setup.Reports);
    }

    /// <summary>Let go when it is made already but not told of yet, and with the window in the middle of its making: nothing of it stays either.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingStaysOfOneInTheMakingEither(bool withTheWindow)
    {
        gpu.Device.WaitIdle();
        var before = Allocations();
        var setup = new Setup(gpu.Device);
        // Large enough that the window closes while it is read.
        ImageFile.SavePng(setup.Folder["data/ui/images/large.png"], Setup.Pattern(2000, 1500));
        setup.Files.Reload();
        gpu.Device.WaitIdle();
        var start = Allocations();
        setup.Pictures.Load("ui/images/large.png", _ => Assert.Fail("told of a picture let go"));
        if (withTheWindow)
            Thread.Sleep(20);
        else
        {
            // Its two textures and their pixels, and not a frame yet.
            for (var watch = Stopwatch.StartNew(); Allocations() < start + 3; Thread.Sleep(1))
                Assert.True(watch.Elapsed.TotalSeconds < 60, "waited a minute");
            setup.Pictures.LetGo("ui/images/large.png");
            // Long enough for the other thread to say so.
            for (var frame = 0; frame < 20; frame++)
            {
                setup.Update();
                Thread.Sleep(10);
            }
        }
        setup.Dispose();
        // Time for a thread nobody waited for.
        Thread.Sleep(500);
        gpu.Device.WaitIdle();
        Assert.Equal(before, Allocations());
    }

    /// <summary>What a pack holds damaged is an error (Q6), and no picture.</summary>
    [Fact]
    public void ADamagedOneIsNone()
    {
        using var folder = new TempFolder();
        var writer = new PackWriter();
        ImageFile.SavePng(folder["a.png"], Setup.Pattern(40, 40));
        writer.Add("ui/images/a.png", File.ReadAllBytes(folder["a.png"]));
        writer.Write(folder["ui.pak"]);
        using (var pack = PackFile.Open(folder["ui.pak"]))
        {
            var bytes = File.ReadAllBytes(folder["ui.pak"]);
            bytes[pack.Entries[0].Offset + pack.Entries[0].StoredLength / 2] ^= 0x10;
            File.WriteAllBytes(folder["damaged.pak"], bytes);
        }
        using var files = new VirtualFileSystem([Mount.Pack(folder["damaged.pak"])]);
        using var setup = new Setup(gpu.Device);
        setup.Document.Files = files;
        var errors = new List<string>();
        var sink = Statventure.Core.Log.Sink;
        Statventure.Core.Log.Sink = (level, category, message) =>
        {
            if (message.Contains("ui/images/a.png"))
                errors.Add($"{level}: {message}");
            sink?.Invoke(level, category, message);
        };
        try
        {
            Assert.False(setup.Load("ui/images/a.png"));
        }
        finally
        {
            Statventure.Core.Log.Sink = sink;
        }
        Assert.StartsWith("Error: ", Assert.Single(errors));
        Assert.Empty(setup.Reports);
    }
}
