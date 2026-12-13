using System.Numerics;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Tests.Render3D;

/// <summary>
/// The still pictures (GM3 step 14; Docs/Renderer-3D.md, "Still pictures"): one shared renderer draws each still once, the
/// very picture a view of the same scene makes; drawn only in view and at most so many a frame; kept in a cache whose bytes
/// are bounded, the least recently seen going first; everything given back when the last still goes.
/// </summary>
[Collection("GPU")]
public class StillPicturesTests(GpuFixture gpu)
{
    /// <summary>A reference scene's models, loaded once per test, and views of it made on demand.</summary>
    sealed class Scene(GpuDevice device, string name) : IDisposable
    {
        readonly Scene3D _scene = Scenes3D.All.Single(s => s.Name == name);
        readonly List<Model> _models = [.. Scenes3D.All.Single(s => s.Name == name).Models
            .Select(m => Model.Load(device, Path.Combine(Render3DReferenceTests.ModelDirectory, m.File)))];

        /// <summary>A view of the scene, its background the scene's or none (transparent).</summary>
        public View3D View(bool background = true)
        {
            var items = new List<DrawItem>();
            for (var i = 0; i < _models.Count; i++)
                _models[i].Draw(items, _scene.Models[i].Model, _scene.Models[i].PaletteIn(_scene), _scene.Style, _scene.Models[i].Scenery,
                    _scene.Models[i].PoseOf(_models[i].Data));
            return new View3D(device)
            {
                Items = items, Camera = _scene.Camera.ToCamera(), Sun = _scene.Sun ?? default, Style = _scene.Style,
                Background = background ? Colors.LinearFromHex(_scene.Background) : null,
            };
        }

        public void Dispose()
        {
            foreach (var model in _models)
                model.Dispose();
        }
    }

    /// <summary>One frame: <paramref name="update"/> run in it, then waited for.</summary>
    void Frame(Action<Frame> update)
    {
        var frame = gpu.Device.BeginFrame();
        update(frame);
        gpu.Device.EndFrame(frame);
        gpu.Device.WaitIdle();
    }

    long Allocated()
    {
        gpu.Device.WaitIdle();
        gpu.Device.Collect();
        Brutal.VulkanApi.Vma.VmaAllocatorEx.CalculateStatistics(gpu.Device.Allocator, out var statistics);
        return (long)statistics.Total.Statistics.AllocationBytes;
    }

    /// <summary>
    /// A still is the picture a view of its scene makes at its size and scale, pixel for pixel: an old-style scene with its
    /// background, a new-style item with its own shadows on none (transparent), a skinned figure, all drawn in one frame by
    /// the one renderer, at the rows' 64 px and a details box's size, at 1 and 1.65.
    /// </summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(1.65f)]
    public void AStillIsItsViewsPicture(float scale)
    {
        var scenes = new[] { ("cel-shapes", true), ("new-style-item", false), ("pose-side", true) }
            .Select(s => (Scene: new Scene(gpu.Device, s.Item1), Background: s.Item2)).ToList();
        try
        {
            using var stills = new StillPictures(gpu.Device) { PerFrame = 100 };
            var sizes = new[] { (64, 64), (210, 120) }.Select(s => ((int)MathF.Round(s.Item1 * scale), (int)MathF.Round(s.Item2 * scale))).ToList();
            var shown = new List<(StillPicture Still, int Scene, (int W, int H) Size)>();
            for (var s = 0; s < scenes.Count; s++)
                foreach (var size in sizes)
                {
                    var (scene, background) = scenes[s];
                    shown.Add((stills.Show((s, size), (_, _, _) => scene.View(background)), s, size));
                }
            Frame(frame =>
            {
                foreach (var (still, _, (w, h)) in shown)
                    still.Update(frame, w, h, scale, true);
            });
            Assert.Equal(shown.Count, stills.DrawCount);
            foreach (var (still, s, (w, h)) in shown)
            {
                Assert.NotNull(still.Texture);
                using var view = scenes[s].Scene.View(scenes[s].Background);
                Frame(frame => view.Update(frame, w, h, scale));
                var expected = view.Picture!.ReadPixels();
                var actual = stills.PictureOf(still.Key, w, h, scale)!.ReadPixels();
                Assert.True(expected.AsSpan().SequenceEqual(actual), $"{scenes[s].Scene} at {w} × {h}: the still isn't its view's picture");
                // Something is drawn.
                Assert.True(Enumerable.Range(0, actual.Length / 4).Select(i => BitConverter.ToInt32(actual, i * 4)).Distinct().Count() > 2);
            }
            foreach (var (still, _, _) in shown)
                still.Dispose();
        }
        finally
        {
            foreach (var (scene, _) in scenes)
                scene.Dispose();
        }
    }

    /// <summary>
    /// The frame's budget: at most <see cref="StillPictures.PerFrame"/> stills are drawn a frame, the rest the next frames;
    /// a still out of view is never drawn; a drawn one never again while it is kept, however many frames and surfaces show
    /// it; a scene that can't be made is asked once.
    /// </summary>
    [Fact]
    public void StillsAreDrawnInViewAtMostSoManyAFrameAndOnce()
    {
        using var scene = new Scene(gpu.Device, "cel-shapes");
        using var stills = new StillPictures(gpu.Device) { PerFrame = 2 };
        var asked = new Dictionary<object, int>();
        View3D? Make(object key)
        {
            asked[key] = asked.GetValueOrDefault(key) + 1;
            return key is "nothing" ? null : scene.View();
        }
        var inView = Enumerable.Range(0, 5).Select(i => stills.Show(i, (_, _, _) => Make(i))).ToList();
        var outOfView = stills.Show("out", (_, _, _) => Make("out"));
        var nothing = stills.Show("nothing", (_, _, _) => Make("nothing"));
        var again = stills.Show(0, (_, _, _) => Make(0));
        int Drawn() => inView.Count(s => s.Texture is not null);
        void Update() => Frame(frame =>
        {
            foreach (var still in inView)
                still.Update(frame, 64, 64, 1, true);
            outOfView.Update(frame, 64, 64, 1, false);
            nothing.Update(frame, 64, 64, 1, true);
            again.Update(frame, 64, 64, 1, true);
        });
        var counts = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            Update();
            counts.Add(Drawn());
        }
        Assert.Equal([2, 4, 5, 5], counts);
        Assert.Equal(5, stills.DrawCount);
        // The second still of key 0 shows the same picture, drawn once.
        Assert.Equal(inView[0].Texture, again.Texture);
        Assert.Equal(1, asked[0]);
        Assert.Null(outOfView.Texture);
        Assert.False(asked.ContainsKey("out"));
        Assert.Equal((1, true), (asked["nothing"], nothing.Refused));
        Assert.Null(nothing.Texture);
        // In view at last: drawn.
        Frame(frame => outOfView.Update(frame, 64, 64, 1, true));
        Assert.NotNull(outOfView.Texture);
        Assert.Equal(6, stills.DrawCount);
        // Another size or scale is another picture.
        Frame(frame => inView[1].Update(frame, 80, 64, 1, true));
        Frame(frame => inView[1].Update(frame, 80, 64, 2, true));
        Assert.Equal(8, stills.DrawCount);
        foreach (var still in inView.Append(outOfView).Append(nothing).Append(again))
            still.Dispose();
    }

    /// <summary>
    /// A surface given another still never shows the one before, even before the new one is drawn; one let go shows
    /// nothing; the surfaces' pictures are drawn only while in view (Docs/Renderer-3D.md, "Still pictures").
    /// </summary>
    [Fact]
    public void ASurfaceShowsOnlyItsOwnStill()
    {
        using var scene = new Scene(gpu.Device, "cel-shapes");
        using var stills = new StillPictures(gpu.Device) { PerFrame = 1 };
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(400, 200);
        document.AddStylesheet("body { margin: 0 } surface { display: block; width: 64px; height: 64px }", "surfaces");
        Markup.SetInnerHtml(document.Body, "<surface id=a></surface><surface id=b></surface><div style='height: 400px'></div><surface id=c></surface>");
        document.Update(0);
        var views = new SurfaceViews(document);
        UiElement Surface(string id) => document.GetElementById(id)!;
        var (a, b, c) = (stills.Show("a", (_, _, _) => scene.View()), stills.Show("b", (_, _, _) => scene.View()), stills.Show("c", (_, _, _) => scene.View()));
        views.Show(Surface("a"), a);
        views.Show(Surface("b"), b);
        views.Show(Surface("c"), c);
        Frame(views.Update);
        Frame(views.Update);
        Frame(views.Update);
        Assert.NotNull(views.Texture(Surface("a")));
        Assert.NotNull(views.Texture(Surface("b")));
        // Below the viewport: never drawn.
        Assert.Null(views.Texture(Surface("c")));
        Assert.Equal(2, stills.DrawCount);
        // The first surface given the third's still, not drawn yet (the frame's one spent before): its ground, not its old
        // picture; drawn the next frame.
        var d = stills.Show("d", (_, _, _) => scene.View());
        views.Show(Surface("a"), c);
        Frame(frame =>
        {
            d.Update(frame, 64, 64, 1, true);
            views.Update(frame);
            Assert.Null(views.Texture(Surface("a")));
        });
        Frame(views.Update);
        Assert.NotNull(views.Texture(Surface("a")));
        Assert.Equal(4, stills.DrawCount);
        views.Hide(Surface("a"));
        Assert.Null(views.Texture(Surface("a")));
        foreach (var still in new[] { a, b, c, d })
            still.Dispose();
    }

    /// <summary>
    /// A list scrolled (Docs/Game/Arms.md, "The item pictures": a row scrolled into view shows its picture within two frames):
    /// only the rows in its scroller's view are drawn; scrolled by a few rows, the new ones are drawn the next frame, those
    /// left kept (scrolled back, drawn nothing again); a long jump draws the frame's budget a frame until the view is full.
    /// </summary>
    [Fact]
    public void AListScrolledDrawsTheRowsComingIntoViewAtOnce()
    {
        using var scene = new Scene(gpu.Device, "cel-shapes");
        using var stills = new StillPictures(gpu.Device) { PerFrame = 3 };
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(400, 400);
        document.AddStylesheet("body { margin: 0 } #list { height: 200px; overflow: auto } surface { display: block; width: 64px; height: 50px }", "list");
        Markup.SetInnerHtml(document.Body, "<div id=list>" + string.Concat(Enumerable.Range(0, 40).Select(i => $"<surface id=r{i}></surface>")) + "</div>");
        document.Update(0);
        var views = new SurfaceViews(document);
        var rows = Enumerable.Range(0, 40).Select(i => document.GetElementById($"r{i}")!).ToList();
        var shown = rows.Select((row, i) => stills.Show(i, (_, _, _) => scene.View())).ToList();
        for (var i = 0; i < rows.Count; i++)
            views.Show(rows[i], shown[i]);
        List<int> Drawn() => [.. Enumerable.Range(0, rows.Count).Where(i => views.Texture(rows[i]) is not null)];
        // Four rows in view (200 / 50): the budget's three, then the fourth.
        Frame(views.Update);
        Assert.Equal([0, 1, 2], Drawn());
        Frame(views.Update);
        Assert.Equal([0, 1, 2, 3], Drawn());
        // Scrolled by two rows: the two coming into view the next frame.
        var list = document.GetElementById("list")!;
        list.ScrollTop = 100;
        document.Update(0);
        Frame(views.Update);
        Assert.Equal([0, 1, 2, 3, 4, 5], Drawn());
        Assert.Equal(6, stills.DrawCount);
        // Back: nothing drawn again.
        list.ScrollTop = 0;
        document.Update(0);
        Frame(views.Update);
        Assert.Equal(6, stills.DrawCount);
        // A jump to the end: the budget a frame, the rows out of view never.
        list.ScrollTop = 10000;
        document.Update(0);
        Frame(views.Update);
        Frame(views.Update);
        Assert.Equal([0, 1, 2, 3, 4, 5, 36, 37, 38, 39], Drawn());
        Assert.Equal(10, stills.DrawCount);
        foreach (var still in shown)
            still.Dispose();
    }

    /// <summary>
    /// The cache's bound: past it the stills least recently in view go (their pictures given back); those in view this frame
    /// stay even past it; a still that went is drawn again when its surface shows it.
    /// </summary>
    [Fact]
    public void TheCacheKeepsItsBoundTheLeastRecentlySeenGoingFirst()
    {
        using var scene = new Scene(gpu.Device, "cel-shapes");
        const int Size = 32, Bytes = Size * Size * 4;
        using var stills = new StillPictures(gpu.Device) { PerFrame = 10, Bound = 3 * Bytes };
        var all = Enumerable.Range(0, 6).Select(i => stills.Show(i, (_, _, _) => scene.View())).ToList();
        void Show(params int[] which) => Frame(frame =>
        {
            foreach (var i in which)
                all[i].Update(frame, Size, Size, 1, true);
        });
        // Five in view at once: all kept, past the bound.
        Show(0, 1, 2, 3, 4);
        Assert.Equal((5, 5L * Bytes), (stills.Count, stills.Bytes));
        // 4, 1 and 3 seen since, then a sixth drawn: down to the bound, 0 and 2 (seen least recently) gone first.
        Show(4);
        Show(1);
        Show(3);
        Show(5);
        Assert.Equal((3, 3L * Bytes), (stills.Count, stills.Bytes));
        Assert.Equal([false, true, false, true, false, true], Enumerable.Range(0, 6).Select(i => stills.Has(i, Size, Size, 1)));
        Assert.Equal(6, stills.DrawCount);
        // Shown again: drawn again.
        Show(0);
        Assert.True(stills.Has(0, Size, Size, 1));
        Assert.Equal(7, stills.DrawCount);
        Assert.Equal(3, stills.Count);
        foreach (var still in all)
            still.Dispose();
    }

    /// <summary>
    /// The memory: one target a size (the last <see cref="StillPictures.MaxTargets"/> used; a size held drawn in its own),
    /// one own shadow map for all of them (16 MiB, not one a size, kept when a target goes), a still let go showing nothing,
    /// and everything (the pictures, the targets, the map, the skinning arenas) given back when the last still goes, every
    /// time; the stills made again draw again.
    /// </summary>
    [Fact]
    public void StillsHoldOneTargetASizeAndOneOwnShadowMapAndGiveEverythingBack()
    {
        using var scene = new Scene(gpu.Device, "new-style-item");
        using var figure = new Scene(gpu.Device, "pose-side");
        using var stills = new StillPictures(gpu.Device) { PerFrame = 100, MaxTargets = 3 };
        // Once first: the pipelines and the frames' upload buffers stay the device's.
        var first = stills.Show("warm", (_, _, _) => scene.View(false));
        Frame(frame => first.Update(frame, 64, 64, 1, true));
        first.Dispose();
        var baseline = Allocated();
        const long Map = (long)RenderTarget3D.OwnShadowSize * RenderTarget3D.OwnShadowSize * 4;
        for (var round = 0; round < 3; round++)
        {
            var sizes = new[] { (64, 64), (106, 106), (48, 48), (420, 112) };
            var shown = sizes.Select((s, i) => (Still: stills.Show((round, i), (_, _, _) => (i == 1 ? figure : scene).View(false)), Size: s)).ToList();
            Frame(frame =>
            {
                foreach (var (still, (w, h)) in shown.Take(2))
                    still.Update(frame, w, h, 1, true);
            });
            // Two sizes: one own shadow map between them.
            Assert.True(stills.HasOwnShadowMap);
            var two = Allocated() - baseline;
            Assert.True(two >= Map && two < 2 * Map, $"round {round}: two sizes hold {two >> 20} MiB");
            Assert.True(stills.Renderer.ArenaBytes > 0, "the figure was skinned in the renderer's arenas");
            Frame(frame =>
            {
                foreach (var (still, (w, h)) in shown)
                    still.Update(frame, w, h, 1, true);
            });
            Assert.Equal([(106, 106), (48, 48), (420, 112)], stills.TargetSizes);
            Assert.Equal(4, stills.Count);
            // The target let go leaves the map the others share.
            var three = Allocated() - baseline;
            Assert.True(three >= Map, $"round {round}: {three >> 20} MiB held, the shared own shadow map gone with a target");
            // Another still of a size held: drawn in that size's target, the last used now; let go, it shows nothing.
            var again = stills.Show((round, "again"), (_, _, _) => scene.View(false));
            Frame(frame => again.Update(frame, 48, 48, 1, true));
            Assert.Equal([(106, 106), (420, 112), (48, 48)], stills.TargetSizes);
            Assert.NotNull(again.Texture);
            again.Dispose();
            Assert.Null(again.Texture);
            foreach (var (still, _) in shown)
                still.Dispose();
            Assert.Equal((0, 0L, false, 0UL), (stills.Count, stills.Bytes, stills.HasOwnShadowMap, stills.Renderer.ArenaBytes));
            Assert.Empty(stills.TargetSizes);
            var left = Allocated() - baseline;
            Assert.True(left == 0, $"round {round}: {left / 1024.0:F0} KiB not given back");
        }
    }

    /// <summary>
    /// What is in view (<see cref="SurfaceViews.InView"/>): a box in the viewport, part of one; not a box below it, nor one
    /// scrolled out of its scroller or the page, nor one moved out by a transform or a relative offset, nor an empty or
    /// hidden one; a box in a scroller scrolled to it.
    /// </summary>
    [Fact]
    public void InViewIsWhatTheViewportAndTheScrollersShow()
    {
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(400, 500);
        document.AddStylesheet("""
            body { margin: 0 } surface { display: block; width: 64px; height: 64px }
            #list { height: 100px; overflow: auto; border: 3px solid black; padding: 4px }
            """, "in-view");
        Markup.SetInnerHtml(document.Body, """
            <surface id=top></surface>
            <surface id=hidden style="visibility: hidden"></surface>
            <surface id=empty style="height: 0"></surface>
            <div id=list><surface id=first></surface><div style="height: 200px"></div><surface id=last></surface></div>
            <surface id=moved style="transform: translateX(-500px)"></surface>
            <surface id=offset style="position: relative; left: 420px"></surface>
            <surface id=part></surface>
            <div style="height: 1000px"></div>
            <surface id=below></surface>
            """);
        document.Update(0);
        bool In(string id) => SurfaceViews.InView(document.GetElementById(id)!.Box!, document.ViewportSize);
        // top 0–64, hidden 64–128, empty at 128, the list 128–242 (its clip 131–239: first 135–199, last 399–463), moved
        // 242–306, offset 306–370 (moved right past the viewport), part 370–434, below 1434–1498.
        Assert.Equal((true, false, false), (In("top"), In("hidden"), In("empty")));
        Assert.Equal((true, false), (In("first"), In("last")));
        Assert.Equal((false, false, true, false), (In("moved"), In("offset"), In("part"), In("below")));
        // The list scrolled to its end (228): first −93 to −29 in it, out; last 171–235, in.
        document.GetElementById("list")!.ScrollTop = 250;
        document.Update(0);
        Assert.Equal((false, true), (In("first"), In("last")));
        // The page scrolled by 400: part's last 34 px in view, top out; then by 1000: below in, part out.
        document.ScrollTo(document.Root, new Vector2(0, 400));
        document.Update(0);
        Assert.Equal((false, true, false), (In("top"), In("part"), In("below")));
        document.ScrollTo(document.Root, new Vector2(0, 1000));
        document.Update(0);
        Assert.Equal((false, true), (In("part"), In("below")));
    }
}
