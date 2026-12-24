using System.Numerics;
using Statventure.Imaging;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Render3D;

/// <summary>
/// The new-style models' rules the references hold only together (Docs/Renderer-3D.md, "New-style models", "Own shadows";
/// GM3 step 6): the ink each model takes by its style, and Blender's shadow texel radius that the own shadows are offset by.
/// Their look itself is held to Blender by the NewStyle scenes (Scenes3D.cs).
/// </summary>
[Collection("GPU")]
public class NewStyleTests(GpuFixture gpu)
{
    /// <summary>Pixels wholly in the pure red ink and in the pure blue one (nothing else in the scene is either).</summary>
    static (int Red, int Blue) Inks(RgbaImage image)
    {
        int red = 0, blue = 0;
        for (var i = 0; i < image.Pixels.Length; i += 4)
        {
            int r = image.Pixels[i], g = image.Pixels[i + 1], b = image.Pixels[i + 2];
            if (r >= 240 && g <= 16 && b <= 16)
                red++;
            if (b >= 240 && r <= 16 && g <= 16)
                blue++;
        }
        return (red, blue);
    }

    /// <summary>
    /// A new-style model's lines are in the view's new-style ink and an old-style model's in the view's ink, each model's
    /// own beside the other: the item and GM2's shapes with the new-style ink red and the ink blue, alone and together.
    /// </summary>
    [Fact]
    public void EachModelTakesItsStylesInk()
    {
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-beside-old");
        scene = scene with { Style = scene.Style with { Ink = Colors.FromHex("#0000ff"), NewStyleInk = Colors.FromHex("#ff0000") } };
        var tests = new Render3DReferenceTests(gpu);
        var old = Inks(tests.Render(scene with { Models = scene.Models.Where(m => m.Tones == null).ToArray() }));
        var item = Inks(tests.Render(scene with { Models = scene.Models.Where(m => m.Tones != null).ToArray() }));
        var both = Inks(tests.Render(scene));
        Assert.True(old.Blue > 300 && old.Red == 0, $"the old-style shapes alone: {old.Blue} pixels in the ink, {old.Red} in the new-style ink");
        Assert.True(item.Red > 300 && item.Blue == 0, $"the new-style item alone: {item.Red} pixels in the new-style ink, {item.Blue} in the ink");
        Assert.True(both.Red > item.Red * 0.9 && both.Blue > old.Blue * 0.9, $"together: {both.Red} and {both.Blue}, alone {item.Red} and {old.Blue}");
    }

    /// <summary>
    /// Blender's shadow texel radius for the sun (EEVEE 5.2: eevee_shadow_tracing.bsl.hh, shadow_texel_radius_at_position;
    /// eevee_shadow.cc's clip-maps and cascades): a texel √2 / 8192 of the tile-map's scale. In perspective the scale is
    /// twice the point's distance from the camera (the radius's x per metre), at least 2^(log₂(8192 × 0.00025) − 1) =
    /// 1.024 (the scenes' resolution limit) and 2^max(0, ⌊log₂ near⌋); in an orthographic view one scale for the view,
    /// 2^⌈log₂ max(2 d / 16, the view's diagonal, ½) + ½⌉, d the stretch from the near plane to the far one across the sun.
    /// </summary>
    [Fact]
    public void TheOwnShadowsAreOffsetByBlendersTexelRadius()
    {
        const float texel = 1.41421356f / 8192;
        static void Near(Vector2 expected, Vector2 actual) =>
            Assert.True(Vector2.Distance(expected, actual) < 1e-9f, $"expected {expected * 8192 / 1.41421356f} texels, got {actual * 8192 / 1.41421356f}");
        var sun = Vector3.Normalize(new Vector3(-0.45f, 0.75f, 0.85f));
        Near(new Vector2(2 * texel, 1.024f * texel), Renderer3D.BlenderShadowRadius(new Camera { Near = 0.1f }, 1.5f, sun));
        Near(new Vector2(2 * texel, 4 * texel), Renderer3D.BlenderShadowRadius(new Camera { Near = 5 }, 1.5f, sun));
        // Orthographic, 2 high and 3 wide (the diagonal 3.6: level ⌈1.85 + ½⌉ = 3), the sun across the view.
        var ortho = new Camera { Projection = Projection.Orthographic, Position = new(0, 0, 5), OrthographicHeight = 2, Near = 0.1f, Far = 10 };
        Near(new Vector2(0, 8 * texel), Renderer3D.BlenderShadowRadius(ortho, 1.5f, Vector3.UnitY));
        // 99.9 deep across the sun (2 × 99.9 / 16 = 12.5: level ⌈3.64 + ½⌉ = 5); along the view, the depth isn't across it.
        ortho.Far = 100;
        Near(new Vector2(0, 32 * texel), Renderer3D.BlenderShadowRadius(ortho, 1.5f, Vector3.UnitY));
        Near(new Vector2(0, 8 * texel), Renderer3D.BlenderShadowRadius(ortho, 1.5f, Vector3.UnitZ));
    }

    /// <summary>
    /// The lines where materials meet are a new-style model's alone (O1; Freestyle's material boundaries, which the
    /// references draw only on new-style models): the test item's ink drawn new-style has them, and drawn old-style (the
    /// same model with a plain palette) it has none, so they are all the new-style ink has more.
    /// </summary>
    [Fact]
    public void OnlyNewStyleModelsAreInkedWhereMaterialsMeet()
    {
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-item");
        var tests = new Render3DReferenceTests(gpu);
        var newStyle = Render3DReferenceTests.InkCoverage(tests.Render(scene, inkOnly: true), alpha: false);
        var oldStyle = Render3DReferenceTests.InkCoverage(tests.Render(scene with { Models = [.. scene.Models.Select(m => m with { Tones = null })] }, inkOnly: true), alpha: false);
        int more = 0, less = 0;
        for (var i = 0; i < newStyle.Length; i++)
        {
            if (newStyle[i] >= 0.5f && oldStyle[i] < 0.1f)
                more++;
            if (oldStyle[i] >= 0.5f && newStyle[i] < 0.1f)
                less++;
        }
        Assert.True(more > 60 && less == 0, $"drawn new-style the item has {more} line pixels more than drawn old-style, and {less} fewer");
    }

    static int Differing(byte[] a, byte[] b) =>
        Enumerable.Range(0, a.Length / 4).Count(i => a[i * 4] != b[i * 4] || a[i * 4 + 1] != b[i * 4 + 1] || a[i * 4 + 2] != b[i * 4 + 2]);

    /// <summary>The test item's scene with each of its slots' tones changed.</summary>
    static Scene3D Toned(Scene3D scene, Func<Tone3D, Tone3D> change) =>
        scene with { Models = [.. scene.Models.Select(m => m with { Tones = m.Tones!.ToDictionary(p => p.Key, p => change(p.Value)) })] };

    /// <summary>
    /// A material's own band edge (GM3-P15) is the edge its draw uses wherever the band is decided: in the shading at each
    /// sample, in the once-per-pixel ramp of a device without sample-rate shading, and at the triangle's corners that tell
    /// a triangle lit throughout. The item with every slot's band 0.6 under the view's 0.3 is the picture of the item with
    /// no band of its own under a view's 0.6, on both devices; and not the picture at 0.3.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMaterialsBandIsItsDrawsEdge(bool pixelRate)
    {
        var device = pixelRate ? gpu.PixelRateDevice : gpu.Device;
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-item");
        var tests = new Render3DReferenceTests(gpu);
        var own = tests.Render(Toned(scene, t => t with { Band = 0.6f }), device: device).Pixels;
        var plain = Toned(scene, t => t with { Band = null });
        var view = tests.Render(plain with { Style = plain.Style with { BandEdge = 0.6f } }, device: device).Pixels;
        var usual = tests.Render(plain, device: device).Pixels;
        Assert.Equal(0, Differing(own, view));
        Assert.True(Differing(own, usual) > 1000, $"the band at 0.6 moves only {Differing(own, usual)} pixels from 0.3");
    }

    /// <summary>
    /// The hard highlight lies only where the surface is lit (GM3-P15; the harness mixes it on the ramp's lit side): the
    /// item with every slot's band past the sun's whole light, in its shadow tones throughout, is the same picture with its
    /// highlights as without them; lit as the scene has it, the highlights show.
    /// </summary>
    [Fact]
    public void NoHighlightInShadow()
    {
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-item");
        var tests = new Render3DReferenceTests(gpu);
        var shadowed = tests.Render(Toned(scene, t => t with { Band = 1.5f })).Pixels;
        var shadowedPlain = tests.Render(Toned(scene, t => t with { Band = 1.5f, Shine = null })).Pixels;
        Assert.Equal(0, Differing(shadowed, shadowedPlain));
        var lit = tests.Render(scene).Pixels;
        var litPlain = tests.Render(Toned(scene, t => t with { Shine = null })).Pixels;
        Assert.True(Differing(lit, litPlain) > 100, $"lit, the highlights move only {Differing(lit, litPlain)} pixels");
    }

    /// <summary>
    /// The hard highlights cover what Blender's cover (GM3-P15: the light reaching the material's threshold), counted in
    /// the scenes' shading (lines off) as the pixels more than half-way from the lit tone to the highlight colour, for
    /// the steel's white and the gold's pale yellow: within 4 pixels and 5% of Blender's count (measured: 14 more of 477
    /// at most on the item, 7 of 122 beside the old models). The reference comparison passes each pixel within M6's
    /// limits; this holds the highlight's own size. On both devices: the fallback without sample-rate shading ramps the
    /// highlight's edge over the pixel (measured: within 3 pixels of Blender's).
    /// </summary>
    [Theory]
    [InlineData("new-style-item", false)]
    [InlineData("new-style-item-turned", false)]
    [InlineData("new-style-item-ortho", false)]
    [InlineData("new-style-beside-old", false)]
    [InlineData("new-style-item", true)]
    [InlineData("new-style-item-turned", true)]
    [InlineData("new-style-item-ortho", true)]
    [InlineData("new-style-beside-old", true)]
    public void TheHighlightsAreBlendersSize(string name, bool pixelRate)
    {
        var scene = Scenes3D.All.Single(s => s.Name == name);
        var actual = new Render3DReferenceTests(gpu).Render(scene with { Style = scene.Style with { OutlineWidth = 0, InnerWidth = 0 } },
            device: pixelRate ? gpu.PixelRateDevice : gpu.Device);
        var expected = ImageFile.Load(Golden.GoldenPath("r3d-" + name));
        // A pixel more than half-way from the lit tone to the highlight colour, and near the line between them.
        static int Count(RgbaImage image, string litHex, string shineHex)
        {
            var lit = Colour(litHex);
            var along = Colour(shineHex) - lit;
            var count = 0;
            for (var i = 0; i < image.Pixels.Length; i += 4)
            {
                var p = new Vector3(image.Pixels[i], image.Pixels[i + 1], image.Pixels[i + 2]) - lit;
                var t = Vector3.Dot(p, along) / along.LengthSquared();
                if (t >= 0.5f && t <= 1.1f && (p - t * along).Length() <= 8)
                    count++;
            }
            return count;
        }
        static Vector3 Colour(string hex) => new(Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16));
        foreach (var slot in new[] { "main", "main.trim" })
        {
            var tone = NewStyle.ItemTones[slot];
            int blender = Count(expected, tone.Lit, tone.Shine!.Value.Color), engine = Count(actual, tone.Lit, tone.Shine!.Value.Color);
            Assert.True(Math.Abs(engine - blender) <= 4 + 0.05 * blender, $"{name}: {engine} pixels in the {slot}'s highlight, Blender {blender}");
        }
    }

    /// <summary>
    /// A palette's slot marked to cast no shadow (<see cref="PaletteTone.CastsNoShadow"/>; "Glass"): in a new-style palette
    /// and an old-style one, what the slot covers doesn't cast and everything else does; nothing else about any item
    /// changes (it receives as before); and unmarked, marked in a slot the model hasn't got, or without tones, everything casts.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyAMarkedSlotCastsNoShadow(bool newStyle)
    {
        using var model = Model.Load(gpu.Device, Path.Combine(Render3DReferenceTests.ModelDirectory, "new-style-glass.glb"));
        var slots = model.Data.Materials.Select(m => m.Slot).Distinct().ToList();
        Assert.Equal(["glass", "main", "main.trim"], slots.Order(StringComparer.Ordinal));
        List<DrawItem> Drawn(params string[] marked)
        {
            var palette = new Palette { NewStyle = newStyle };
            foreach (var (slot, i) in slots.Append("not-there").Select((slot, i) => (slot, i)))
                palette.Set(slot, new PaletteTone(new Vector4(i, 0, 0, 1), Vector4.One) { CastsNoShadow = marked.Contains(slot) });
            var items = new List<DrawItem>();
            model.Draw(items, Matrix4x4.Identity, palette, scenery: true, owner: slots);
            return items;
        }
        var plain = Drawn();
        Assert.True(plain.Count >= 5 && plain.All(item => item.CastsShadow));
        Assert.Equal(plain, Drawn("not-there"));
        for (var i = 0; i < slots.Count; i++)
        {
            Assert.Contains(plain, item => item.Color.X == i);
            Assert.Equal(plain.Select(item => item.Color.X == i ? item with { CastsShadow = false } : item), Drawn(slots[i]));
        }
        Assert.All(plain, item => Assert.Equal((true, newStyle), (item.ReceivesShadows, item.OwnShadows)));
        var bare = new List<DrawItem>();
        model.Draw(bare, Matrix4x4.Identity, new Palette { NewStyle = newStyle });
        Assert.All(bare, item => Assert.True(item.CastsShadow));
    }

    /// <summary>
    /// What casts no shadow shades nothing: the glass ball on ground that receives and itself casts none (the stage, its
    /// slots marked), every slot of the ball marked, is the picture without any shadow, on the ground and on the ball. With
    /// the glass alone marked the rest shades still, and less than the whole ball does. A scene's model the same.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatCastsNoShadowShadesNeitherTheGroundNorItself(bool instance)
    {
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-glass");
        var ground = new ModelObject3D("stage.glb", Vector3.Zero, Vector3.Zero, Scenery: true)
        {
            Tones = new() { ["ground"] = new("#9a8a68", "#5f5a50") { CastsNoShadow = true }, ["stone"] = new("#6b6258", "#403c40") { CastsNoShadow = true } },
        };
        var tests = new Render3DReferenceTests(gpu);
        byte[] Drawn(Func<string, bool> marked, bool shadows = true)
        {
            var ball = scene.Models[0] with { Objects = instance, Tones = NewStyle.GlassTones.ToDictionary(t => t.Key, t => t.Value with { CastsNoShadow = marked(t.Key) }) };
            return tests.Render(scene with { Models = [ground, ball], Style = scene.Style with { OutlineWidth = 0, InnerWidth = 0 } }, shadows: shadows).Pixels;
        }
        var none = Drawn(_ => true, shadows: false);
        int all = Differing(Drawn(_ => true), none), glass = Differing(Drawn(slot => slot == "glass"), none), ball = Differing(Drawn(_ => false), none);
        Assert.True(all == 0 && glass > 1000 && ball > glass + 3000, $"shaded with every slot marked: {all} pixels, with the glass alone: {glass}, with none: {ball}");
    }

    /// <summary>
    /// A new-style model's own shadows (O2, step 6b) don't fall on its own lit side where nothing of it lies toward the sun:
    /// GM2's test shapes drawn new-style, each its own model (a scene's objects), the ball, the box and the spike convex, in
    /// tones of their own, lines off, under a sun from high above so that none shadows another (the own map holds every
    /// new-style model's casters, and they shadow each other as in Blender). Every pixel in one of their lit tones without
    /// the own shadows is in it with them: no speckles of the shadow tone where a surface would shadow itself but for the
    /// offsets Blender's shadows take (the normal's offset of Blender's texel radius, at least 0.6 of the own map's texel,
    /// from the face's normal, and the filter's push toward the light).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AConvexModelDoesntShadowItself(bool close)
    {
        var tones = new Dictionary<string, Tone3D>
        {
            ["cloth"] = new("#c0503c", "#6a2a20") { Band = 0.3f },
            ["stone"] = new("#3cc050", "#206a2a") { Band = 0.3f },
            ["metal.trim"] = new("#503cc0", "#2a206a") { Band = 0.3f },
            ["metal.base"] = new("#a0a0a0", "#505050") { Band = 0.3f },
            ["cloth.001"] = new("#c0c03c", "#6a6a20") { Band = 0.3f },
        };
        var camera = close
            ? new Camera3D(Projection.Perspective, new(-1.1f, 1.3f, 1.1f), new(-1.5f, 0.5f, 0), FieldOfViewDegrees: 40)
            : new Camera3D(Projection.Perspective, new(0.5f, 2.2f, 4.5f), new(0, 0.5f, 0), FieldOfViewDegrees: 40);
        var scene = new Scene3D("new-style-convex", 400, 300, "#b8b0a0", camera, [])
        {
            Models = [new("shapes.glb", Vector3.Zero, Vector3.Zero) { Objects = true, Tones = tones }],
            Sun = NewStyle.Sun with { Direction = new(0.3f, 1, 0.4f) },
            Style = NewStyle.Style with { OutlineWidth = 0, InnerWidth = 0 },
        };
        var tests = new Render3DReferenceTests(gpu);
        var own = tests.Render(scene).Pixels;
        var none = tests.Render(scene, shadows: false).Pixels;
        var lit = new[] { "#c0503c", "#3cc050", "#503cc0" }.Select(hex => (Convert.ToByte(hex[1..3], 16), Convert.ToByte(hex[3..5], 16), Convert.ToByte(hex[5..7], 16))).ToHashSet();
        int seen = 0, shadowed = 0;
        for (var i = 0; i < none.Length; i += 4)
        {
            if (!lit.Contains((none[i], none[i + 1], none[i + 2])))
                continue;
            seen++;
            if (own[i] != none[i] || own[i + 1] != none[i + 1] || own[i + 2] != none[i + 2])
                shadowed++;
        }
        Assert.True(seen > 3000 && shadowed == 0, $"{shadowed} of the convex shapes' {seen} lit pixels are shadowed by their own model");
    }

    /// <summary>
    /// The glowing figure (old-style, its glow by the lizardman's rule) with a puff behind it, beside the glow's test blade
    /// in these tones at 1.6 times its size (the rune's strokes 1.3 pixels wide).
    /// </summary>
    static Scene3D BesideTheFigure(Dictionary<string, Tone3D> blade) => new("new-style-glow-reach", 480, 320, "#637a83",
        new Camera3D(Projection.Orthographic, new(0, 0.65f, 4), new(0, 0.65f, 0), OrthographicHeight: 1.6f), [])
    {
        Models = [new("glowing.glb", new(-0.6f, 0, 0), new(0, -15, 0)), new("new-style-blade.glb", new(0.7f, -0.15f, 0), new(0, 15, 0), 1.6f) { Tones = blade }],
        Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a", ["soot"] = "#706860", ["smoke"] = "#d8d0c8" },
        Sun = NewStyle.Sun,
        Style = NewStyle.Style,
        Time = 1,
        Particles =
        [
            new()
            {
                Effect = new()
                {
                    Shape = new ParticleShape.Puff(0.6f), StartColor = "soot", EndColor = "smoke", Opacity = 0.9f,
                    Life = 3, Size = 0.6f, Speed = 0, Spawn = new ParticleSpawn.Point(),
                },
                Seed = 1, Path = ParticleEmitter.At(new(-0.85f, 0.6f, -0.6f)), Burst = 1,
            },
        ],
    };

    /// <summary>The blade's tones with the rune's changed.</summary>
    static Dictionary<string, Tone3D> WithRune(Tone3D rune) => NewStyle.BladeTones.ToDictionary(p => p.Key, p => p.Key == "rune" ? rune : p.Value);

    /// <summary>
    /// The new-style glow (GM3-P60, the user's Q28) lies only within its blur's reach of a new-style model's glowing parts:
    /// an old-style model's glow (the lizardman's, by its own rule) and the particles behind a model (drawn after the glow
    /// against the scene's depth, which the glow's source draws again) are as they are without it. The glowing figure with
    /// a puff behind it beside the test blade: the blade with its rune glowing and with the rune's glow off differ only
    /// within the wide blur's reach (Pillow's three boxes) of the rune's pixels (found in a magenta rune, lines off), and
    /// there they do.
    /// </summary>
    [Fact]
    public void TheNewStyleGlowLiesOnlyAboutItsGlowingParts()
    {
        var tests = new Render3DReferenceTests(gpu);
        var rune = NewStyle.BladeTones["rune"];
        var glowing = tests.Render(BesideTheFigure(NewStyle.BladeTones));
        var dark = tests.Render(BesideTheFigure(WithRune(rune with { Glow = Vector3.Zero }))).Pixels;
        var marked = BesideTheFigure(WithRune(new("#ff00ff", "#ff00ff") { Glow = Vector3.Zero }));
        var magenta = tests.Render(marked with { Style = marked.Style with { OutlineWidth = 0, InnerWidth = 0 } }).Pixels;
        int width = glowing.Width, height = glowing.Height;
        // Where the rune is, summed over the rows and columns above and to the left (a square's count in four lookups).
        var sums = new int[(width + 1) * (height + 1)];
        var runePixels = 0;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var i = (y * width + x) * 4;
                var isRune = magenta[i] > 150 && magenta[i + 1] < 100 && magenta[i + 2] > 150 ? 1 : 0;
                runePixels += isRune;
                sums[(y + 1) * (width + 1) + x + 1] = isRune + sums[y * (width + 1) + x + 1] + sums[(y + 1) * (width + 1) + x] - sums[y * (width + 1) + x];
            }
        // The wide blur's reach, and one pixel for the rune's edge pixels, partly covered, that the magenta test leaves out.
        var reach = 3 * (Renderer3D.BoxOf(NewStyle.Style.NewStyleGlow).Whole + 1) + 1;
        bool Near(int x, int y)
        {
            int left = Math.Max(x - reach, 0), right = Math.Min(x + reach + 1, width), top = Math.Max(y - reach, 0), bottom = Math.Min(y + reach + 1, height);
            return sums[bottom * (width + 1) + right] - sums[top * (width + 1) + right] - sums[bottom * (width + 1) + left] + sums[top * (width + 1) + left] > 0;
        }
        int inside = 0, outside = 0;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var i = (y * width + x) * 4;
                if (glowing.Pixels[i] == dark[i] && glowing.Pixels[i + 1] == dark[i + 1] && glowing.Pixels[i + 2] == dark[i + 2])
                    continue;
                if (Near(x, y))
                    inside++;
                else
                    outside++;
            }
        Assert.True(runePixels > 100, $"the rune shows in {runePixels} pixels");
        Assert.True(outside == 0 && inside > 2000, $"the rune's glow changes {inside} pixels within {reach} of it and {outside} farther");
    }

    /// <summary>
    /// A new-style glow is only the new-style one (GM3-P60): beside an old-style glow, whose rule then runs too, the new-style
    /// item takes no halo of the lizardman's rule. The glowing blade beside the glowing figure is, on its side of the picture
    /// (past the figure's halo and the puff), the blade alone.
    /// </summary>
    [Fact]
    public void ANewStyleGlowIsntAlsoTheOldOne()
    {
        var tests = new Render3DReferenceTests(gpu);
        var beside = BesideTheFigure(NewStyle.BladeTones);
        var both = tests.Render(beside);
        var alone = tests.Render(beside with { Models = [beside.Models[1]], Particles = [] });
        int differing = 0, from = 290;
        for (var y = 0; y < both.Height; y++)
            for (var x = from; x < both.Width; x++)
            {
                var i = (y * both.Width + x) * 4;
                if (both.Pixels[i] != alone.Pixels[i] || both.Pixels[i + 1] != alone.Pixels[i + 1] || both.Pixels[i + 2] != alone.Pixels[i + 2])
                    differing++;
            }
        Assert.True(differing == 0, $"beside the glowing figure, {differing} pixels on the blade's side differ from the blade alone");
    }

    /// <summary>
    /// The new-style glow lies over the lines (step 9's compose.py screened its halo over the finished view): where a line
    /// covers a pixel wholly, in the new-style ink, and the halo reaches it (the pictures without lines differ there), the
    /// line is lightened as the halo lightens what it lies on; laid on before the lines, they would hide it.
    /// </summary>
    [Fact]
    public void TheNewStyleGlowLiesOverTheLines()
    {
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-glow");
        var tests = new Render3DReferenceTests(gpu);
        var dark = scene with { Models = [.. scene.Models.Select(m => m with { Tones = WithRune(NewStyle.BladeTones["rune"] with { Glow = Vector3.Zero }) })] };
        var noLines = scene.Style with { OutlineWidth = 0, InnerWidth = 0 };
        var glowing = tests.Render(scene).Pixels;
        var plain = tests.Render(dark).Pixels;
        var glowingBare = tests.Render(scene with { Style = noLines }).Pixels;
        var plainBare = tests.Render(dark with { Style = noLines }).Pixels;
        var ink = scene.Style.NewStyleInk;
        byte[] inked = [(byte)MathF.Round(ink.X * 255), (byte)MathF.Round(ink.Y * 255), (byte)MathF.Round(ink.Z * 255)];
        int lines = 0, lightened = 0;
        for (var i = 0; i < plain.Length; i += 4)
        {
            if (plain[i] != inked[0] || plain[i + 1] != inked[1] || plain[i + 2] != inked[2])
                continue;
            if (glowingBare[i] == plainBare[i] && glowingBare[i + 1] == plainBare[i + 1] && glowingBare[i + 2] == plainBare[i + 2])
                continue;
            lines++;
            if (glowing[i] != plain[i] || glowing[i + 1] != plain[i + 1] || glowing[i + 2] != plain[i + 2])
                lightened++;
        }
        Assert.True(lines > 50 && lightened == lines, $"{lightened} of {lines} pixels wholly in the ink where the halo reaches are lightened by it");
    }

    /// <summary>
    /// The new-style glow's spread is the view's times the device scale (GM3-P60, as the ink's widths): the blade's glow
    /// scene at a device scale of 1.5 is the scene at 1 with the glow's spread and the lines' widths 1.5 times the
    /// style's; and the spread shows: the lines alone so widened are another picture.
    /// </summary>
    [Fact]
    public void TheNewStyleGlowSpreadsByTheDeviceScale()
    {
        var scene = Scenes3D.All.Single(s => s.Name == "new-style-glow");
        var tests = new Render3DReferenceTests(gpu);
        var lines = scene.Style with { OutlineWidth = scene.Style.OutlineWidth * 1.5f, InnerWidth = scene.Style.InnerWidth * 1.5f };
        var scaled = tests.Render(scene with { Scale = 1.5f }).Pixels;
        var widened = tests.Render(scene with { Style = lines with { NewStyleGlow = scene.Style.NewStyleGlow * 1.5f } }).Pixels;
        var linesOnly = tests.Render(scene with { Style = lines }).Pixels;
        Assert.Equal(0, Differing(scaled, widened));
        Assert.True(Differing(widened, linesOnly) > 1000, $"the glow 1.5 times as wide moves only {Differing(widened, linesOnly)} pixels");
    }
}
