using System.Numerics;
using System.Runtime.InteropServices;
using Brutal.VulkanApi;
using Statventure.Core;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.UI.Dom;
using CanvasImage = Statventure.Canvas.CanvasImage;

namespace Statventure.UI;

/// <summary>
/// What moves in a painted picture (GM6-115; Docs/Game/Towns.md, "How it works"), for a <c>surface</c> element that fills the element the picture
/// is the background of (<c>background: center top / cover</c>): its cut-outs, steam and sparks (<see cref="PictureMoves"/>) drawn into one see-through
/// picture that lies over the painted one, at most <see cref="Rate"/> times a second. Everything follows from the time alone, by noise that never
/// comes round again. While nothing may move, or its sheet isn't there, it shows nothing, and the picture stands as it is painted.
/// </summary>
public sealed class MovingPicture : ISurfacePicture, IUiFrameClient, IDisposable
{
    /// <summary>How often it is drawn at most, a second.</summary>
    public const int Rate = 30;

    /// <summary>How far beside and above itself a flame may lick, by its height (Tools/Models/rooms/moves.py, REACH: what stands before it is cut out as far).</summary>
    const float Beside = 0.16f, Above = 0.62f;

    /// <summary>For so long, in seconds, the flames and the light go over from how they are painted into their movement.</summary>
    const double Begins = 1.5;

    readonly GpuDevice _device;
    readonly UiDocument _document;
    readonly PictureMoves _moves;
    readonly Func<CanvasImage?> _sheet;
    readonly Func<bool> _allowed;
    readonly List<Quad> _quads = [];
    readonly Vector2 _sheetNeeds;
    bool _said;
    GpuImage? _picture;
    double _time;
    long _drawn = -1;
    bool _shown;

    enum Kind : uint
    {
        Light,
        Still,
        Flame,
        Steam,
        Spark,
    }

    // MovingQuad and MovingPush of picture_moves_types.glsl.
    [StructLayout(LayoutKind.Sequential)]
    struct Quad
    {
        public Vector4 Area, Place, Color;
        public Vector2 Sheet;
        public float Foot, High, Strength, Seed;
        public Kind Kind;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct Push
    {
        public ulong Quads;
        public Vector2 Size, Origin;
        public float Scale, Time;
        public Vector2 SheetSize, MapSize, PictureSize;
        public Vector3 Dim;
        public uint Sheet;
    }

    /// <param name="moves">What moves, without problems (<see cref="Records.RecordChecks"/>).</param>
    /// <param name="pictures">Where its sheet of cut-outs is loaded, by its url <paramref name="sheet"/>.</param>
    /// <param name="allowed">Whether anything may move now, asked every frame.</param>
    public MovingPicture(GpuDevice device, UiDocument document, PictureMoves moves, UiPictures pictures, string sheet, Func<bool> allowed)
        : this(device, document, moves, () => pictures.Find(sheet), allowed)
    {
    }

    internal MovingPicture(GpuDevice device, UiDocument document, PictureMoves moves, Func<CanvasImage?> sheet, Func<bool> allowed)
    {
        (_device, _document, _moves, _sheet, _allowed) = (device, document, moves, sheet, allowed);
        _document.AddFrameClient(this);
        _sheetNeeds = moves.Layers.Select(layer => layer switch
        {
            PictureLayer.Still still => End(still.Place, still.Sheet),
            PictureLayer.Flame flame => End(flame.Place, flame.Sheet),
            _ => Vector2.Zero,
        }).Append(moves.Lights.Count > 0 ? moves.Map : Vector2.Zero).Aggregate(Vector2.Max);
        static Vector2 End(Vector4 place, Vector2 sheet) => sheet + new Vector2(place.Z - place.X, place.W - place.Y);
    }

    /// <summary>The sheet, if everything the record names is on it; one that is too small is said once.</summary>
    CanvasImage? Sheet()
    {
        if (_sheet() is not { } sheet)
            return null;
        if (sheet.Width >= _sheetNeeds.X && sheet.Height >= _sheetNeeds.Y)
            return sheet;
        if (!_said)
            Log.Warning("UI", $"what moves in a picture needs a sheet of {_sheetNeeds.X} x {_sheetNeeds.Y}, its own is {sheet.Width} x {sheet.Height}: the picture stands still");
        _said = true;
        return null;
    }

    /// <summary>For how long it has moved, in seconds.</summary>
    public double Time => _time;

    /// <summary>How often it was drawn.</summary>
    public int DrawCount { get; private set; }

    /// <summary>Its picture (tests).</summary>
    internal GpuImage? Picture => _picture;

    public int? Texture => _shown ? _picture?.BindlessIndex : null;

    /// <summary>Its sparks add light to what is under them.</summary>
    public bool Premultiplied => true;

    /// <summary>It is part of the painted ground, no picture of its own over it: the text above keeps its smoothing.</summary>
    public bool PartOfGround => true;

    void IUiFrameClient.AdvanceFrame(double seconds)
    {
        if (_allowed())
            _time += seconds;
    }

    void IUiFrameClient.DispatchFrameEvents(UiEventLoop loop)
    {
    }

    public void Update(Frame frame, int width, int height, float scale, bool inView)
    {
        var sheet = _allowed() ? Sheet() : null;
        _shown = sheet is not null;
        if (sheet is null || !inView || width <= 0 || height <= 0)
            return;
        var now = (long)Math.Floor(_time * Rate);
        var sized = _picture is { } made && made.Width == width && made.Height == height;
        if (sized && now == _drawn)
            return;
        if (!sized)
        {
            // Released once the frames still drawing with it finish.
            _picture?.Dispose();
            _picture = GpuImage.CreateRenderTarget(_device, width, height);
        }
        _drawn = now;
        Draw(frame, sheet, width, height);
    }

    void Draw(Frame frame, CanvasImage image, int width, int height)
    {
        Fill();
        // As the painter lays a background that covers its box, its middle over the box's and their upper edges together.
        var cover = MathF.Max(width / _moves.Size.X, height / _moves.Size.Y);
        // Sampled as the canvas samples the painted picture under it.
        var sheet = cover <= 0.5f && image.Half is { } half ? half : image.Original(_device);
        var push = new Push
        {
            Quads = frame.Upload<Quad>(CollectionsMarshal.AsSpan(_quads)),
            Size = new Vector2(width, height),
            Origin = new Vector2((width - _moves.Size.X * cover) / 2, 0),
            Scale = cover,
            Time = (float)_time,
            SheetSize = new Vector2(image.Width, image.Height),
            MapSize = _moves.Map,
            PictureSize = _moves.Size,
            Dim = Dimmed(),
            Sheet = (uint)sheet.BindlessIndex,
        };
        var commands = frame.Commands;
        commands.BeginRendering(new ColorAttachment(_picture!, LoadAction.Clear));
        if (_quads.Count > 0)
        {
            commands.BindPipeline(_device.Pipelines.Get(new GraphicsPipelineDesc
            {
                VertexShader = "picture_moves.vert",
                FragmentShader = "picture_moves.frag",
                Blend = BlendMode.Premultiplied,
                ColorFormats = [VkFormat.R8G8B8A8UNorm],
            }));
            commands.Push(push);
            commands.Draw(_quads.Count * 6);
        }
        commands.EndRendering();
        commands.Transition(_picture!, VkImageLayout.ShaderReadOnlyOptimal);
        DrawCount++;
    }

    /// <summary>It begins as it is painted: how far it has got from there, from 0 to 1.</summary>
    float Begun => (float)(Math.Clamp(_time / Begins, 0, 1) is var t ? t * t * (3 - 2 * t) : 0);

    /// <summary>How much of each light is gone now.</summary>
    Vector3 Dimmed()
    {
        var gone = Vector3.Zero;
        for (var i = 0; i < _moves.Lights.Count; i++)
        {
            var light = _moves.Lights[i];
            var t = _time * light.Quick;
            var wave = 0.55 * Noise(t * 1.1, i * 17 + 1) + 0.35 * Noise(t * 2.7, i * 17 + 2) + 0.20 * Noise(t * 6.1, i * 17 + 3);
            gone[i] = Begun * light.Strength * (float)Math.Clamp(0.5 + 0.5 * wave, 0, 1);
        }
        return gone;
    }

    /// <summary>Everything as it is now, from the back to the front.</summary>
    void Fill()
    {
        _quads.Clear();
        if (_moves.Lights.Count > 0)
            _quads.Add(new Quad { Kind = Kind.Light, Area = new Vector4(Vector2.Zero, _moves.Size.X, _moves.Size.Y) });
        for (var i = 0; i < _moves.Layers.Count; i++)
        {
            // Far enough apart that no two flames lick alike, small enough for a float.
            var seed = (float)(Share(i, 77) * 100);
            switch (_moves.Layers[i])
            {
                case PictureLayer.Still still:
                    _quads.Add(new Quad { Kind = Kind.Still, Area = still.Place + new Vector4(-1, -1, 1, 1), Place = still.Place, Sheet = still.Sheet });
                    break;
                case PictureLayer.Flame flame:
                    var (side, up) = (Beside * flame.High + 1, Above * flame.High + 1);
                    _quads.Add(new Quad
                    {
                        Kind = Kind.Flame, Place = flame.Place, Sheet = flame.Sheet, Foot = flame.Foot, High = flame.High, Strength = flame.Strength * Begun, Seed = seed,
                        Area = new Vector4(flame.Place.X - side, flame.Place.Y - up, flame.Place.Z + side, flame.Place.W + 1),
                    });
                    break;
                case PictureLayer.Steam steam:
                    var wide = steam.Wide * 4.2f;
                    _quads.Add(new Quad
                    {
                        Kind = Kind.Steam, Place = new Vector4(steam.At, steam.Wide, steam.High), Color = new Vector4(PictureLayer.Rgb(steam.Colour) ?? Vector3.One, Math.Min(1, steam.Much * 1.1f)), Seed = seed,
                        Area = new Vector4(steam.At.X - wide, steam.At.Y - steam.High, steam.At.X + wide, steam.At.Y + steam.Wide * 2.2f),
                    });
                    break;
                case PictureLayer.Rising rising:
                    Rise(rising, i);
                    break;
                case PictureLayer.Struck struck:
                    Strike(struck, i);
                    break;
            }
        }
    }

    static readonly Vector3 Hot = PictureLayer.Rgb("#fff0b4")!.Value, Warm = PictureLayer.Rgb("#ff8a2c")!.Value;

    /// <summary>Sparks out of a fire: each climbs its own way, sways, cools and goes out; then another begins elsewhere.</summary>
    void Rise(PictureLayer.Rising rising, int layer)
    {
        var size = _moves.Size.X / 1280;
        for (var i = 0; i < rising.Count; i++)
        {
            var lasts = 1.5 + 1.6 * Share(layer, i);
            var turn = Math.Floor(_time / lasts + Share(layer, i + 1000));
            var age = _time / lasts + Share(layer, i + 1000) - turn;
            var id = i + 4000 + (int)turn * 101;
            // Not every one of them flies, so that there are now more, now fewer.
            if (Share(layer, id) < 0.3)
                continue;
            var begins = (Share(layer, id + 1) + Share(layer, id + 2) + Share(layer, id + 3) - 1.5) * 1.6;
            var climbs = 0.45 + 0.55 * Share(layer, id + 4);
            Vector2 Where(double a) => rising.At + new Vector2(
                (float)(rising.Wide * begins * (1 - 0.35 * a) + rising.High * 0.13 * a * Noise(a * 2.4 + id * 0.37, layer)),
                (float)(-rising.High * climbs * a * (1.35 - 0.35 * a)));
            var bright = Math.Min(1, age * 7) * Math.Min(1, (1 - age) * 2.2) * (0.75 + 0.25 * Noise(_time * 7, id));
            var color = Vector3.Lerp(Hot, PictureLayer.Rgb(rising.Colour) ?? Warm, (float)Math.Min(1, 0.25 + age * 1.1));
            Spark(Where(age), Where(age), size * (float)(0.65 + 0.45 * Share(layer, id + 5)), color, (float)bright);
        }
    }

    /// <summary>Sparks off the iron: a few together in low arcs, after now shorter, now longer pauses.</summary>
    void Strike(PictureLayer.Struck struck, int layer)
    {
        const double pause = 2.6, flight = 0.75;
        var size = _moves.Size.X / 1280;
        var turn = Math.Floor(_time / pause);
        // The one of now and the one before it: a late one may still be flying.
        for (var n = turn - 1; n <= turn; n++)
        {
            var id = (int)n * 211 + 9000;
            var at = _time - (n + 0.75 * Share(layer, id)) * pause;
            if (n < 0 || at < 0 || at > flight)
                continue;
            var count = 9 + (int)(9 * Share(layer, id + 1));
            for (var i = 0; i < count; i++)
            {
                var one = id + 10 + i * 5;
                var lasts = flight * (0.45 + 0.55 * Share(layer, one));
                var age = at / lasts;
                if (age >= 1)
                    continue;
                var angle = (12 + 156 * Share(layer, one + 1)) * Math.PI / 180;
                var far = struck.Reach * (0.25 + 0.75 * Share(layer, one + 2)) * (0.6 + 0.4 * Math.Abs(Math.Cos(angle)));
                Vector2 Where(double a)
                {
                    var gone = far * (1 - (1 - a) * (1 - a));
                    return struck.At + new Vector2((float)(gone * Math.Cos(angle)), (float)(-gone * Math.Sin(angle) * 0.72 + 0.42 * struck.Reach * a * a));
                }
                var color = Vector3.Lerp(Hot, Warm, (float)(age * age));
                Spark(Where(age), Where(Math.Max(0, age - 0.07)), size * (float)(0.7 + 0.5 * Share(layer, one + 3)), color, (float)Math.Min(1, (1 - age) * 2.5));
            }
        }
    }

    void Spark(Vector2 at, Vector2 tail, float radius, Vector3 color, float bright)
    {
        if (bright <= 0)
            return;
        var edge = new Vector2(radius * 4.5f);
        var (low, high) = (Vector2.Min(at, tail) - edge, Vector2.Max(at, tail) + edge);
        _quads.Add(new Quad { Kind = Kind.Spark, Area = new Vector4(low, high.X, high.Y), Place = new Vector4(at, tail.X, tail.Y), Color = new Vector4(color, bright), High = radius });
    }

    /// <summary>A number from 0 to 1 for a pair of numbers, always the same.</summary>
    static double Share(int a, int b)
    {
        var n = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
        n = (n ^ (n >> 15)) * 0x2C1B3C6Du;
        n = (n ^ (n >> 12)) * 0x297A2D39u;
        return (n ^ (n >> 15)) / 4294967296.0;
    }

    /// <summary>From -1 to 1, smooth, a new value each unit of <paramref name="at"/>.</summary>
    static double Noise(double at, int row)
    {
        var cell = Math.Floor(at);
        var f = at - cell;
        f = f * f * (3 - 2 * f);
        double Of(double c) => Share((int)c, row) * 2 - 1;
        return Of(cell) + (Of(cell + 1) - Of(cell)) * f;
    }

    public void Dispose()
    {
        _document.RemoveFrameClient(this);
        _picture?.Dispose();
    }
}
