using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Figures;
using Statventure.Game.Settings;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.UI;
using Statventure.UI.Dom;
using Statventure.UI.Paint;

namespace Statventure.Game.Tests;

/// <summary>
/// The shops' windows with their pictures as the program shows them (<see cref="ScreenPictures"/> on the test's GPU device): the items'
/// in the rows, the boxes and the details, the cauldron and the anvil.
/// </summary>
sealed class LiveShop : IDisposable
{
    readonly VirtualFileSystem _data;
    readonly GpuDevice _device;

    public LiveShop(GpuDevice device, VirtualFileSystem data, float width = 1440, float height = 900, float scale = 1, GameTheme? theme = null, ActorSheet? hero = null)
    {
        (_device, _data) = (device, data);
        W = new ShopWindow(width, height, scale, theme ?? GameTheme.Dark, hero);
        Surfaces = new SurfaceViews(W.Document);
        Pictures = new ScreenPictures(device, Surfaces, W.Document, () => data, [W.Screen, W.Apothecary], () => W.H.Settings.ShopAnimations);
        (Width, Height) = ((int)(width * scale), (int)(height * scale));
    }

    public ShopWindow W { get; }
    public SurfaceViews Surfaces { get; }
    public ScreenPictures Pictures { get; }
    int Width { get; }
    int Height { get; }

    /// <summary>Whether nothing may move (the system's setting).</summary>
    public bool Unmoved
    {
        set
        {
            W.Document.Styles.SetEnvironment(W.Document.Styles.Environment with { ReducedMotion = value });
            W.H.Frame();
        }
    }

    public UiElement PotSurface => W.Q(".cauldron-pot");
    public UiElement AnvilSurface => W.Q(".reforge-anvil-art");
    public PotView Pot => Assert.IsType<PotView>(Pictures.Fixtures.In(PotSurface));
    public AnvilView Anvil => Assert.IsType<AnvilView>(Pictures.Fixtures.In(AnvilSurface));

    /// <summary>Lays ingredients into the cauldron, by their names without "ingredient-".</summary>
    public void Put(params string[] herbs)
    {
        foreach (var herb in herbs)
            W.Press($"[data-cauldron-add=\"ingredient-{herb}\"]");
    }

    /// <summary>The pictures brought up as the window's host does before it paints.</summary>
    public void Draw()
    {
        var frame = _device.BeginFrame();
        Surfaces.Update(frame);
        _device.EndFrame(frame);
        _device.WaitIdle();
    }

    /// <summary>Goes on for so long, every frame drawn.</summary>
    public void Play(double seconds)
    {
        for (var frame = 0; frame < (int)Math.Round(seconds * 60); frame++)
        {
            W.H.Frame();
            Draw();
        }
    }

    /// <summary>What a thing's model draws, as every picture of these draws it.</summary>
    List<DrawItem> Drawn(string name, Palette? palette = null)
    {
        var (shelf, drawn) = (Pictures.Items.Pictures.Shelf, new List<DrawItem>());
        var model = shelf.Rent(_data, ThingLooks.Of(_data, name)!.Model);
        model.Draw(drawn, Matrix4x4.Identity, palette);
        shelf.Return(model);
        return drawn;
    }

    /// <summary>Which of these things a picture has in it now, each as often as it is there.</summary>
    public IReadOnlyList<string> In(FixtureView view, params string[] names)
    {
        Draw();
        return [.. names.SelectMany(name => Enumerable.Repeat(name, view.View.Items.Count(item => item.Mesh == Drawn(name)[0].Mesh)))];
    }

    /// <summary>What a thing is known by among a picture's items.</summary>
    public Mesh MeshOf(string name) => Drawn(name)[0].Mesh;

    /// <summary>Where each of a thing's pieces stands in a picture now.</summary>
    public IReadOnlyList<Matrix4x4> PlacesIn(FixtureView view, string name)
    {
        Draw();
        var mesh = MeshOf(name);
        return [.. view.View.Items.Where(item => item.Mesh == mesh).Select(item => item.Model)];
    }

    /// <summary>The colour a slot of a thing has in a picture now.</summary>
    public Vector4 ColourIn(FixtureView view, string name, string slot)
    {
        Draw();
        var mark = new Vector4(0.25f, 0.5f, 0.75f, 1);
        var mesh = Drawn(name, new Palette { NewStyle = true }.Set(slot, new PaletteTone(mark, mark))).Single(item => item.Color == mark).Mesh;
        return view.View.Items.First(item => item.Mesh == mesh).Color;
    }

    /// <summary>The whole window as the program paints it, with every picture in view drawn.</summary>
    public RgbaImage Paint()
    {
        // A list's stills are drawn a few a frame, and a still shows in the frame after.
        for (var (pass, drawn) = (0, -1); pass < 60 && drawn != Pictures.Items.Pictures.Stills.DrawCount; pass++)
        {
            drawn = Pictures.Items.Pictures.Stills.DrawCount;
            Draw();
        }
        using var painter = new UiPainter(W.Document) { SurfaceTexture = Surfaces.Texture, ImageTexture = W.H.Image };
        using var canvas = new Statventure.Canvas.Canvas(_device);
        using var target = GpuImage.CreateRenderTarget(_device, Width, Height);
        var frame = _device.BeginFrame();
        Surfaces.Update(frame);
        canvas.Begin(Width, Height);
        painter.Paint(canvas);
        canvas.Render(frame, target);
        _device.EndFrame(frame);
        _device.WaitIdle();
        return new RgbaImage(Width, Height, target.ReadPixels());
    }

    public void Dispose()
    {
        _device.WaitIdle();
        Pictures.Dispose();
        W.Dispose();
    }
}
