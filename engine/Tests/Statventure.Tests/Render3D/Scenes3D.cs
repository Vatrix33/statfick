using Statventure.Animation;
using System.Numerics;
using Statventure.Render3D;

namespace Statventure.Tests.Render3D;

/// <summary>A test shape: positions and counter-clockwise (outward) triangles, in glTF's coordinates.</summary>
public sealed record Shape3D(string Name, Vector3[] Positions, int[] Triangles)
{
    public static readonly Shape3D Cube = new("cube",
        [new(-0.5f, -0.5f, -0.5f), new(0.5f, -0.5f, -0.5f), new(0.5f, 0.5f, -0.5f), new(-0.5f, 0.5f, -0.5f),
         new(-0.5f, -0.5f, 0.5f), new(0.5f, -0.5f, 0.5f), new(0.5f, 0.5f, 0.5f), new(-0.5f, 0.5f, 0.5f)],
        [0, 2, 1, 0, 3, 2, // back (−z)
         4, 5, 6, 4, 6, 7, // front (+z)
         0, 1, 5, 0, 5, 4, // bottom (−y)
         3, 7, 6, 3, 6, 2, // top (+y)
         0, 4, 7, 0, 7, 3, // left (−x)
         1, 2, 6, 1, 6, 5]); // right (+x)

    public static readonly Shape3D Tetrahedron = new("tetrahedron",
        [new(0, 0.9f, 0), new(-0.6f, -0.3f, 0.5f), new(0.65f, -0.3f, 0.45f), new(0, -0.35f, -0.7f)],
        [0, 1, 2, 0, 2, 3, 0, 3, 1, 1, 3, 2]);

    public static readonly Shape3D Prism = new("prism",
        [new(-0.6f, -0.4f, -0.5f), new(0.6f, -0.4f, -0.5f), new(0, 0.6f, -0.5f),
         new(-0.6f, -0.4f, 0.5f), new(0.6f, -0.4f, 0.5f), new(0, 0.6f, 0.5f)],
        [0, 2, 1, // back
         3, 4, 5, // front
         0, 1, 4, 0, 4, 3, // bottom
         1, 2, 5, 1, 5, 4, // right slope
         2, 0, 3, 2, 3, 5]); // left slope
}

/// <summary>A placed shape: scale, rotation (degrees about X, then Y, then Z) and translation, and an sRGB colour.</summary>
public sealed record Object3D(Shape3D Shape, Vector3 Translation, Vector3 RotationDegrees, Vector3 Scale, string Color)
{
    /// <summary>Every node's world matrix (model space) instead of a pose: a model posed by an animator, a garment by its wearer (Docs/Animation.md).</summary>
    public Func<ModelData, Matrix4x4[]>? World { get; init; }

    /// <summary>The model-to-world transform instead of rotation, scale and translation (an item at its socket).</summary>
    public Matrix4x4? Placement { get; init; }

    /// <summary>Models of one group are one model (a character with its gear): one outline, one glow mask, the first one's origin anchoring the hatching.</summary>
    public string? Group { get; init; }

    public Matrix4x4 Model => Placement ?? Matrix4x4.CreateScale(Scale)
        * Matrix4x4.CreateRotationX(RotationDegrees.X * MathF.PI / 180)
        * Matrix4x4.CreateRotationY(RotationDegrees.Y * MathF.PI / 180)
        * Matrix4x4.CreateRotationZ(RotationDegrees.Z * MathF.PI / 180)
        * Matrix4x4.CreateTranslation(Translation);
}


/// <summary>A camera as the scene file gives it to Blender (field of view in degrees).</summary>
public sealed record Camera3D(Projection Projection, Vector3 Position, Vector3 Target, float FieldOfViewDegrees = 40, float OrthographicHeight = 4, float Near = 0.1f, float Far = 50)
{
    public Vector3 Up { get; init; } = Vector3.UnitY;

    public Camera ToCamera() => new()
    {
        Projection = Projection,
        Position = Position,
        Target = Target,
        Up = Up,
        VerticalFieldOfView = FieldOfViewDegrees * MathF.PI / 180,
        OrthographicHeight = OrthographicHeight,
        Near = Near,
        Far = Far,
    };
}

/// <summary>
/// A test model (Data/Models/&lt;File&gt;, made by Tools/BlenderReference/make_models.py) placed by a
/// rotation (degrees about X, then Y, then Z), a uniform scale and a translation; scenery receives
/// shadows.
/// </summary>
public sealed record ModelObject3D(string File, Vector3 Translation, Vector3 RotationDegrees, float Scale = 1, bool Scenery = false)
{
    /// <summary>A pose: joints (by node name) turned in their own frame by these degrees about X, then Y, then Z.</summary>
    public Dictionary<string, Vector3> Pose { get; init; } = [];

    public ModelPose? PoseOf(ModelData data)
    {
        if (Pose.Count == 0)
            return null;
        var pose = new ModelPose();
        foreach (var (name, degrees) in Pose)
        {
            var node = data.Nodes.Select((n, i) => (n, i)).Single(x => x.n.Name == name);
            var turn = Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateRotationX(degrees.X * MathF.PI / 180)
                * Matrix4x4.CreateRotationY(degrees.Y * MathF.PI / 180) * Matrix4x4.CreateRotationZ(degrees.Z * MathF.PI / 180));
            // The turn first, in the joint's own frame, then its rest rotation.
            pose.Set(node.i, node.n.Translation, node.n.Rotation * turn, node.n.Scale);
        }
        return pose;
    }

    /// <summary>Every node's world matrix (model space) instead of a pose: a model posed by an animator, a garment by its wearer (Docs/Animation.md).</summary>
    public Func<ModelData, Matrix4x4[]>? World { get; init; }

    /// <summary>The model-to-world transform instead of rotation, scale and translation (an item at its socket).</summary>
    public Matrix4x4? Placement { get; init; }

    /// <summary>Models of one group are one model (a character with its gear): one outline, one glow mask, the first one's origin anchoring the hatching.</summary>
    public string? Group { get; init; }

    /// <summary>
    /// Instanced in a scene (Docs/Scene.md, Q2): each top-level object of the file (a root node with
    /// its descendants) a model of its own, its outline, glow mask and hatching anchor its own, as a
    /// scene draws a stage; Blender's render bakes each such object into one for Freestyle's contour.
    /// </summary>
    public bool Objects { get; init; }

    /// <summary>
    /// With <see cref="Objects"/>, the model's first clip applied at this time (seconds): a stage at a moment
    /// of its timeline (Docs/Scene.md, step 7); Blender evaluates the imported clip there.
    /// </summary>
    public double? ClipTime { get; init; }

    /// <summary>The model's own palette instead of the scene's (figures of one rig in different colours: Ji'ruan and his imps).</summary>
    public Dictionary<string, string>? Palette { get; init; }

    /// <summary>
    /// A new-style model (Docs/Renderer-3D.md, "New-style models"; GM3 step 6): its slots' tones instead of a palette (a
    /// new-style palette: its own band edges, highlights and glows, the new-style ink, lines where its materials meet, its
    /// own shadows).
    /// </summary>
    public Dictionary<string, Tone3D>? Tones { get; init; }

    /// <summary>The palette the model draws with: its tones', its own, or the scene's.</summary>
    public Palette PaletteIn(Scene3D scene) =>
        Tones is { } tones ? Tone3D.PaletteOf(tones) : new Palette(Palette ?? scene.Palette, scene.Shadows);

    public Matrix4x4 Model => Placement ?? Matrix4x4.CreateScale(Scale)
        * Matrix4x4.CreateRotationX(RotationDegrees.X * MathF.PI / 180)
        * Matrix4x4.CreateRotationY(RotationDegrees.Y * MathF.PI / 180)
        * Matrix4x4.CreateRotationZ(RotationDegrees.Z * MathF.PI / 180)
        * Matrix4x4.CreateTranslation(Translation);
}

/// <summary>
/// A new-style material's tones in a scene (sRGB "#rrggbb"; Docs/Renderer-3D.md, "New-style models"): lit and shadow, its
/// own band edge (null: the style's), a hard highlight (its colour, roughness and threshold) and a glow (its colour times
/// its strength, linear; null: the material's own emission).
/// </summary>
public sealed record Tone3D(string Lit, string Shadow)
{
    public float? Band { get; init; }
    public (string Color, float Roughness, float Threshold)? Shine { get; init; }
    public Vector3? Glow { get; init; }
    public bool CastsNoShadow { get; init; }

    public PaletteTone Tone => new(Colors.LinearFromHex(Lit), Colors.LinearFromHex(Shadow))
    {
        Band = Band,
        Shine = Shine is { } s ? new Shine(Colors.LinearFromHex(s.Color), s.Roughness, s.Threshold) : null,
        Glow = Glow,
        CastsNoShadow = CastsNoShadow,
    };

    /// <summary>The new-style palette of these tones.</summary>
    public static Palette PaletteOf(IReadOnlyDictionary<string, Tone3D> tones)
    {
        var palette = new Palette { NewStyle = true };
        foreach (var (slot, tone) in tones)
            palette.Set(slot, tone.Tone);
        return palette;
    }

    /// <summary>The tones as the scene file gives them to render_scenes.py (only what is set).</summary>
    public Dictionary<string, object> Json()
    {
        var json = new Dictionary<string, object> { ["lit"] = Lit, ["shadow"] = Shadow };
        if (Band is { } band)
            json["band"] = band;
        if (Shine is { } shine)
            json["shine"] = new Dictionary<string, object> { ["colour"] = shine.Color, ["roughness"] = shine.Roughness, ["threshold"] = shine.Threshold };
        if (Glow is { } glow)
            json["glow"] = new[] { glow.X, glow.Y, glow.Z };
        if (CastsNoShadow)
            json["castsNoShadow"] = true;
        return json;
    }
}

/// <summary>
/// The geared test figure (Docs/Animation.md, step 6): the figure 13 frames into its swing, turned
/// 40° about Y (at 30° the raised arm's top face is a sliver seen edge-on, which MSAA shades once per
/// pixel and Blender per sample), with the sword in its hand socket, the pennant on its back socket playing its own
/// swing at the same time, and the tabard deformed by the figure's bones; one group.
/// </summary>
static class GearedFigure
{
    const double Time = 13 / 60.0;
    static readonly Matrix4x4 Placement = Matrix4x4.CreateRotationY(40 * MathF.PI / 180);
    static ModelData Load(string file) => ModelData.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, file));
    static readonly Lazy<(ModelData Figure, Skeleton Skeleton, Matrix4x4[] RestWorld, Matrix4x4[] Posed)> Figure = new(() =>
    {
        var figure = Load("figure.glb");
        var skeleton = new Skeleton(figure);
        var swing = new ClipBinding(AnimationClip.AllOf(figure).Single(c => c.Name == "swing"), skeleton);
        return (figure, skeleton, figure.WorldMatrices(), figure.WorldMatrices(swing.Pose(Time)));
    });

    static Matrix4x4 AtSocket(string socket) => new Socket(Figure.Value.Skeleton, socket).ItemTransform(Figure.Value.Posed, Placement);

    public static ModelObject3D[] Models =>
    [
        new("figure.glb", Vector3.Zero, Vector3.Zero) { Placement = Placement, World = _ => Figure.Value.Posed, Group = "hero" },
        new("tabard.glb", Vector3.Zero, Vector3.Zero)
        {
            Placement = Placement, Group = "hero",
            World = tabard => new Garment(tabard, Figure.Value.Skeleton).WorldMatrices(Figure.Value.RestWorld, Figure.Value.Posed),
        },
        new("sword.glb", Vector3.Zero, Vector3.Zero) { Placement = AtSocket("socket.hand.R"), Group = "hero" },
        new("pennant.glb", Vector3.Zero, Vector3.Zero)
        {
            Placement = AtSocket("socket.back"), Group = "hero",
            World = pennant => pennant.WorldMatrices(new ClipBinding(AnimationClip.AllOf(pennant).Single(c => c.Name == "swing"), new Skeleton(pennant)).Pose(Time)),
        },
    ];
}

/// <summary>
/// A test scene rendered by Blender (Tools/BlenderReference) and by the engine: shapes (flat
/// colours), models (cel-shaded), the palette slots (name to "#rrggbb") the models' materials take,
/// shadow tones the palette gives some slots, the sun and the cel style.
/// </summary>
public sealed record Scene3D(string Name, int Width, int Height, string Background, Camera3D Camera, Object3D[] Objects)
{
    public ModelObject3D[] Models { get; init; } = [];
    public Dictionary<string, string> Palette { get; init; } = [];
    public Dictionary<string, string> Shadows { get; init; } = [];
    public SunLight? Sun { get; init; }
    public CelStyle Style { get; init; } = CelStyle.Default;
    /// <summary>The device scale: ink line widths are the style's times it.</summary>
    public float Scale { get; init; } = 1;
    /// <summary>A terrain (Data/Terrain/&lt;File&gt;, from Tools/BlenderReference/make_terrain.py) placed at a point.</summary>
    public (string File, Vector3 Translation)? Terrain { get; init; }
    /// <summary>The scene's clock in seconds (the water's waves, the particles' ages).</summary>
    public float Time { get; init; }
    /// <summary>Particle emitters (Docs/Renderer-3D.md, "Particles"), shown at <see cref="Time"/>.</summary>
    public ParticleEmitter[] Particles { get; init; } = [];

    /// <summary>The particles alive at the scene's time, in its palette's colours.</summary>
    public Particle[] ParticlesNow() => [.. Particles.SelectMany(e => e.At(Time, new Palette(Palette, Shadows)))];
}

public static class Scenes3D
{
    static Object3D Box(Vector3 at, Vector3 rotation, Vector3 scale, string color) => new(Shape3D.Cube, at, rotation, scale, color);

    static readonly Object3D[] Boxes =
    [
        Box(new(0, 0, 0), new(20, 35, 0), Vector3.One, "#8a6a4a"),
        Box(new(1.3f, -0.2f, -0.6f), new(0, -20, 10), new(0.6f, 1.6f, 0.6f), "#4a6a8a"),
        Box(new(-0.9f, -0.75f, 0.6f), new(0, 15, 0), new(1.8f, 0.4f, 0.9f), "#6a8a4a"),
    ];

    /// <summary>The lizardman test's sun: from the upper right, on the viewer's side (Blender's (1, −0.7, 1.1)), strength 3.</summary>
    static readonly SunLight Lizardman = new(new(1, 1.1f, 0.7f), 3);

    public static readonly Scene3D[] All =
    [
        // Depth between overlapping boxes, the camera above and to the side, orthographic.
        new("ortho-boxes", 320, 240, "#d8cbb0", new Camera3D(Projection.Orthographic, new(4, 3, 6), new(0, 0, 0), OrthographicHeight: 3.6f), Boxes),
        // The same boxes in perspective, close, one box passing through another.
        new("perspective-boxes", 320, 240, "#d8cbb0", new Camera3D(Projection.Perspective, new(2.6f, 2.0f, 3.4f), new(0.1f, -0.1f, 0), FieldOfViewDegrees: 45),
            [.. Boxes, Box(new(0.4f, 0.1f, 0.2f), new(45, 0, 30), new(0.3f, 0.3f, 1.6f), "#8a4a6a")]),
        // Slanted faces, a wide aspect, a rolled camera (up isn't Y), shapes cut by the frame's edge.
        new("shapes-roll", 400, 200, "#b8b0a0", new Camera3D(Projection.Perspective, new(-1.5f, 1.2f, 3.2f), new(0.3f, 0, 0), FieldOfViewDegrees: 50) { Up = Vector3.Normalize(new(0.3f, 1, 0)) },
            [new(Shape3D.Tetrahedron, new(-0.6f, 0, 0), new(0, 30, 0), Vector3.One, "#a05a3c"),
             new(Shape3D.Prism, new(1.0f, -0.1f, -0.3f), new(10, -40, 5), new(1.2f, 1, 1.4f), "#3c6aa0"),
             new(Shape3D.Cube, new(2.6f, 0.4f, -0.5f), new(0, 20, 0), new(1, 1.5f, 1), "#5a8a5a")]),
        // A glTF model: a node hierarchy, two materials on one mesh, a mesh used by two nodes (one
        // mirrored, both sunk into the slab), a double-sided banner seen from behind, palette slots
        // (cloth.001 takes cloth) next to materials the palette doesn't name (stone, glow).
        new("model-blocks", 360, 270, "#d8cbb0", new Camera3D(Projection.Perspective, new(-1.2f, 2.6f, -3.6f), new(0, 0.7f, 0), FieldOfViewDegrees: 40), [])
        {
            Models = [new("blocks.glb", Vector3.Zero, Vector3.Zero)],
            Palette = new() { ["metal.base"] = "#5f6a78", ["metal.trim"] = "#b08a3c", ["cloth"] = "#3f4f8f" },
            Sun = new SunLight(new(-0.8f, 1.2f, -0.5f), 3),
        },
        // A skinned model in its rest pose (placed by its joints, not its node), side view, orthographic,
        // from somewhat above: Freestyle can't tell whether a face seen exactly edge-on (the tube's
        // flat top under a level side view) is a contour and draws it thin with odd corners, and a
        // cap seen as a sliver a pixel tall is shaded once per pixel under MSAA (Blender per sample).
        new("model-rigged", 240, 320, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0.3f, 2.6f, 5), new(0.3f, 1.1f, 0), OrthographicHeight: 2.8f), [])
        {
            Models = [new("rigged.glb", new(-0.1f, 0, 0), new(0, 30, 0))],
            Palette = new() { ["skin"] = "#8a6a52" },
            Sun = Lizardman,
        },
        // Cel shading: band edges across smooth surfaces (a sphere scaled unevenly, a torus), flat
        // faces, a slot whose shadow tone the palette gives (metal.base), a colour no palette names
        // (stone), a double-sided card seen from behind, a mirrored smooth cone; the lizardman's sun.
        new("cel-shapes", 420, 240, "#d8cbb0", new Camera3D(Projection.Perspective, new(0.2f, 1.5f, 4.4f), new(0.1f, 0.45f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = [new("shapes.glb", Vector3.Zero, Vector3.Zero)],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Shadows = new() { ["metal.base"] = "#2f3540" },
            Sun = Lizardman,
        },
        // Close up, the band edge runs across large smooth surfaces, where a small error in where it
        // falls moves it by pixels (a band edge 5% off shifts it about 2 pixels here).
        new("cel-closeup", 320, 320, "#d8cbb0", new Camera3D(Projection.Perspective, new(-1.05f, 0.75f, 1.55f), new(-0.95f, 0.5f, 0), FieldOfViewDegrees: 40), [])
        {
            Models = [new("shapes.glb", Vector3.Zero, Vector3.Zero)],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Sun = Lizardman,
        },
        // Two models: the rigged tube in front of the shapes gets its outline against them (each
        // model is outlined where it meets anything else), the shapes theirs against the background.
        new("ink-models", 400, 260, "#d8cbb0", new Camera3D(Projection.Perspective, new(0.4f, 1.3f, 4.6f), new(0.2f, 0.6f, 0), FieldOfViewDegrees: 40), [])
        {
            Models = [new("shapes.glb", Vector3.Zero, Vector3.Zero), new("rigged.glb", new(0.2f, -0.2f, 0.9f), new(0, 20, -12), 0.7f)],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a", ["skin"] = "#a9805e" },
            Sun = Lizardman,
        },
        // On a screen with twice the pixel density: twice the size and twice the ink widths (lines are a
        // fixed width on screen, times the device scale).
        new("cel-shapes-2x", 840, 480, "#d8cbb0", new Camera3D(Projection.Perspective, new(0.2f, 1.5f, 4.4f), new(0.1f, 0.45f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = [new("shapes.glb", Vector3.Zero, Vector3.Zero)],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Shadows = new() { ["metal.base"] = "#2f3540" },
            Sun = Lizardman,
            Scale = 2,
        },
        // Shadows on scenery (Docs/Renderer-3D.md, "Shadows"): the stage receives the shadows of the
        // shapes and the tube standing on it, and its own (the ring's has a hole); the shapes and the
        // tube receive none. The sun is 3° across, softening shadows further from their casters.
        new("shadow-stage", 420, 280, "#b8b0a0", new Camera3D(Projection.Perspective, new(0.6f, 3.2f, 5.2f), new(0.2f, 0.2f, -0.3f), FieldOfViewDegrees: 44), [])
        {
            Models = [new("stage.glb", Vector3.Zero, Vector3.Zero, Scenery: true), new("shapes.glb", Vector3.Zero, Vector3.Zero), new("rigged.glb", new(-1.2f, 0, 0.6f), new(0, 20, 0), 0.8f)],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a", ["skin"] = "#a9805e" },
            Sun = new SunLight(new(0.9f, 1.4f, 0.8f), 3),
        },
        // The battle view: orthographic from the side, a little from above, the sun from the left. (A
        // lower sun casts long thin shadows whose soft edges sit right at the two-tone threshold: both
        // renderers break them into dashes, in different places.)
        new("shadow-side", 420, 220, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0, 1.6f, 6), new(0, 0.5f, 0), OrthographicHeight: 2.6f), [])
        {
            Models = [new("stage.glb", Vector3.Zero, Vector3.Zero, Scenery: true), new("shapes.glb", Vector3.Zero, Vector3.Zero), new("rigged.glb", new(-1.2f, 0, 0.6f), new(0, 20, 0), 0.8f)],
            Palette = new() { ["cloth"] = "#3f4f8f", ["metal.base"] = "#5f6a78", ["metal.trim"] = "#b08a3c", ["skin"] = "#a9805e" },
            Sun = new SunLight(new(-1, 1, 0.5f), 3),
        },
        // The map view: orthographic, from above (up is −Z), the sun from the south-west. Tilted 4° off
        // straight down: seen exactly from above every vertical face is edge-on, which Freestyle can't
        // place (it draws the slab's sides thin and the upright card as a stray line).
        new("shadow-map", 360, 260, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0, 8, 0.56f), new(0, 0, 0), OrthographicHeight: 4.2f) { Up = -Vector3.UnitZ },
            [])
        {
            Models = [new("stage.glb", Vector3.Zero, Vector3.Zero, Scenery: true), new("shapes.glb", Vector3.Zero, Vector3.Zero), new("rigged.glb", new(-1.2f, 0, 0.6f), new(0, 20, 0), 0.8f)],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a", ["skin"] = "#a9805e" },
            Sun = new SunLight(new(-0.7f, 1.3f, 0.9f), 3),
        },
        // Wide fringes: a pole and a bar floating 1.5 m up cast long shadows seen from (nearly) above at
        // about 200 px/m, where a 3° sun spreads the fringe over 15 pixels or so: the sun's size, the
        // blend across the fringe and light passing under a floating part all show.
        new("shadow-fringe", 400, 320, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0.2f, 6, 0.42f), new(0.2f, 0, 0), OrthographicHeight: 1.6f) { Up = -Vector3.UnitZ }, [])
        {
            Models = [new("fringe.glb", Vector3.Zero, Vector3.Zero, Scenery: true)],
            Sun = new SunLight(new(-0.55f, 1.3f, -0.35f), 3),
        },
        // Glow (Docs/Renderer-3D.md, "Glow"): a figure whose blade (cel-shaded) and badge (flat) glow
        // and whose pupil is flat without glow, in front of the shapes: the halo lies over them and the
        // background but behind the figure.
        new("glow-figure", 360, 300, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0.3f, 1.4f, 5), new(0.3f, 0.85f, 0), OrthographicHeight: 2.0f), [])
        {
            Models = [new("shapes.glb", new(0.2f, 0.2f, -1.6f), Vector3.Zero), new("glowing.glb", new(0.1f, 0, 0.3f), new(0, -15, 0))],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Sun = Lizardman,
        },
        // Gear (Docs/Animation.md, step 6): the geared figure mid-swing, one model with its sword,
        // pennant and tabard (one outline, the hatching anchored at its origin, which the flag's
        // shadowed side shows: the sun is behind it, on the left), shaded and inked.
        new("gear-swing", 300, 360, "#d8cbb0", new Camera3D(Projection.Orthographic, new(2.4f, 1.6f, 3.2f), new(0, 1.05f, 0), OrthographicHeight: 2.5f), [])
        {
            Models = GearedFigure.Models,
            Palette = new() { ["cloth"] = "#7a3b3b", ["skin"] = "#c49a74", ["metal.base"] = "#a8b0b8", ["metal.trim"] = "#c9a46a", ["wood"] = "#7a5a3a" },
            Sun = new(new(-1, 0.7f, -0.9f), 3),
        },
        // GPU skinning (Docs/Renderer-3D.md, "GPU skinning"): the rigged tube and its flat fin bent at
        // both joints, seen from the side and in perspective: positions by linear blend skinning,
        // normals recomputed from the bent surface (the fin's faces stay flat).
        new("pose-side", 260, 320, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0.3f, 2.2f, 5), new(0.3f, 1.0f, 0), OrthographicHeight: 2.6f), [])
        {
            Models = [new("rigged.glb", new(-0.1f, 0, 0), new(0, 20, 0)) { Pose = new() { ["Lower"] = new(0, 0, -12), ["Upper"] = new(0, 0, 55) } }],
            Palette = new() { ["skin"] = "#8a6a52" },
            Sun = Lizardman,
        },
        // (A stronger twist about the upper bone turns the fin's thin side face edge-on into a sliver
        // under a pixel wide, which MSAA's four samples catch differently from Blender's 64.)
        new("pose-perspective", 320, 300, "#d8cbb0", new Camera3D(Projection.Perspective, new(1.6f, 2.2f, 3.4f), new(0.2f, 0.9f, 0), FieldOfViewDegrees: 45), [])
        {
            Models = [new("rigged.glb", Vector3.Zero, new(0, -30, 0)) { Pose = new() { ["Lower"] = new(20, 0, 0), ["Upper"] = new(-40, 10, 30) } }],
            Palette = new() { ["skin"] = "#a9805e" },
            Sun = Lizardman,
        },
        // Terrain (Docs/Renderer-3D.md, "Terrain"): hills, a peak of rock, a lake with a sandy shore and
        // its water, covers blended over three cells, the shapes standing on it casting shadows; the map
        // view (orthographic, 4° off straight down, see shadow-map) and a low perspective over the lake,
        // its near edge inside the map (seen from in front, past its open edge, the water shows under
        // the land, which the map view never shows).
        new("terrain-map", 360, 270, "#b8b0a0", new Camera3D(Projection.Orthographic, new(15.75f, 30, 13.85f), new(15.75f, 0, 11.75f), OrthographicHeight: 24, Far: 80) { Up = -Vector3.UnitZ }, [])
        {
            Terrain = ("test.json", Vector3.Zero),
            Models = [new("shapes.glb", new(20, 2.6f, 18), new(0, 30, 0), 2.5f)],
            Palette = new() { ["grass"] = "#6f8a4f", ["rock"] = "#8a8478", ["sand"] = "#c8b088", ["water"] = "#3f6f8f", ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Sun = new SunLight(new(-0.6f, 1.4f, 0.8f), 3),
            Time = 1.5f,
        },
        new("terrain-oblique", 400, 260, "#b8b0a0", new Camera3D(Projection.Perspective, new(10, 11, 31), new(14, 0.5f, 7), FieldOfViewDegrees: 50, Far: 120), [])
        {
            Terrain = ("test.json", Vector3.Zero),
            Models = [new("shapes.glb", new(20, 2.6f, 18), new(0, 30, 0), 2.5f)],
            Palette = new() { ["grass"] = "#6f8a4f", ["rock"] = "#8a8478", ["sand"] = "#c8b088", ["water"] = "#3f6f8f", ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Sun = new SunLight(new(0.7f, 1.1f, 0.9f), 3),
            Time = 1.5f,
        },
        // The lake close up under a low sun (19° up, from the front right, clear of the banks), the
        // water's light near the band edge: its two wave trains break the band into stripes.
        new("terrain-water", 360, 240, "#b8b0a0", new Camera3D(Projection.Perspective, new(7, 6.5f, 19), new(9, 0.4f, 12.5f), FieldOfViewDegrees: 45, Far: 80), [])
        {
            Terrain = ("test.json", Vector3.Zero),
            Palette = new() { ["grass"] = "#6f8a4f", ["rock"] = "#8a8478", ["sand"] = "#c8b088", ["water"] = "#3f6f8f" },
            Sun = new SunLight(new(0.473f, 0.326f, 0.819f), 3),
            Time = 1.5f,
        },
        // Particles (Docs/Renderer-3D.md, "Particles") a second into their effects: sparks thrown up
        // (glowing; kept in view: the reference holds a halo back only by its own model, the engine also
        // where something is nearer), rings growing from a point, puffs rising from a stream (some behind
        // the block), shards tumbling (inked), a glowing trail of discs passing in front; colours between
        // their two palette slots, fading, overlapping at different depths.
        new("particles", 400, 300, "#b8b0a0", new Camera3D(Projection.Perspective, new(0.3f, 1.5f, 4.4f), new(0, 0.8f, 0), FieldOfViewDegrees: 40),
            [Box(new(0.55f, 0.35f, -0.1f), new(0, 20, 0), new(0.55f, 0.7f, 0.5f), "#6a5a4a"), Box(new(0, -0.1f, 0), Vector3.Zero, new(4, 0.2f, 2.5f), "#8a8070")])
        {
            Palette = new() { ["spark"] = "#fff0a0", ["ember"] = "#ff8a30", ["ash"] = "#5a3a30", ["smoke"] = "#d8d0c8", ["soot"] = "#706860", ["slate"] = "#4a5a7a", ["frost"] = "#a0d0f0" },
            Time = 1,
            Particles =
            [
                new()
                {
                    Effect = new()
                    {
                        Shape = new ParticleShape.Spark(0.3f, 0.06f), StartColor = "spark", EndColor = "ember", Glow = true,
                        Life = new(1.2f, 1.6f), Size = new(0.07f, 0.1f), Speed = new(2, 3.2f), Spawn = new ParticleSpawn.Cone(new(0.3f, 1, 0.2f), 30),
                        Gravity = new(0, -4, 0), FadeOut = 0.3f,
                    },
                    Seed = 11, Path = ParticleEmitter.At(new(-1.1f, 0.05f, 0.2f)), Start = 0.4f, Burst = 10,
                },
                new()
                {
                    Effect = new()
                    {
                        Shape = new ParticleShape.Ring(0.22f), StartColor = "frost", EndColor = "spark", OutlineWidth = 2,
                        Life = new(1.6f, 2.2f), Size = new(0.6f, 1.0f), Speed = 0, Spawn = new ParticleSpawn.Point(), GrowIn = 0.6f, FadeOut = 0.3f,
                    },
                    Seed = 12, Path = ParticleEmitter.At(new(-0.2f, 1.2f, -0.6f)), Burst = 1,
                },
                new()
                {
                    Effect = new()
                    {
                        Shape = new ParticleShape.Ring(0.4f), StartColor = "frost", EndColor = "frost", OutlineWidth = 1.5f, Opacity = 0.8f,
                        Life = 2, Size = 0.5f, Speed = 0, Spawn = new ParticleSpawn.Point(), GrowIn = 0.8f,
                    },
                    Seed = 13, Path = ParticleEmitter.At(new(-0.6f, 1.5f, -1.0f)), Start = 0.3f, Burst = 1,
                },
                new()
                {
                    Effect = new()
                    {
                        Shape = new ParticleShape.Puff(0.6f), StartColor = "soot", EndColor = "smoke", Opacity = 0.75f,
                        Life = new(2, 3), Size = new(0.35f, 0.55f), Speed = new(0.15f, 0.3f), Spawn = new ParticleSpawn.Sphere(0.25f),
                        Gravity = new(0, 0.4f, 0), Drag = 0.5f, GrowIn = 0.3f, FadeOut = 0.4f,
                    },
                    Seed = 14, Path = ParticleEmitter.At(new(0.9f, 0.3f, -0.6f)), Rate = 6, Duration = 1,
                },
                new()
                {
                    Effect = new()
                    {
                        Shape = new ParticleShape.Shard(0.32f), StartColor = "frost", EndColor = "slate", OutlineWidth = 1.5f,
                        Life = new(1.5f, 2), Size = new(0.14f, 0.22f), Speed = new(1.4f, 2.2f), Spawn = new ParticleSpawn.Cone(new(-0.2f, 1, 0.5f), 45),
                        Gravity = new(0, -5, 0), Angle = new(0, 180), Spin = new(-240, 240),
                    },
                    Seed = 15, Path = ParticleEmitter.At(new(0.2f, 0.05f, 0.8f)), Start = 0.4f, Burst = 7,
                },
                new()
                {
                    Effect = new()
                    {
                        Shape = new ParticleShape.Disc(), StartColor = "spark", EndColor = "ash", Glow = true, OutlineWidth = 1,
                        Life = 0.9f, Size = new(0.08f, 0.11f), Speed = 0, Spawn = new ParticleSpawn.Point(), GrowIn = 0.15f, FadeOut = 0.6f,
                    },
                    Seed = 16, Path = t => new(-1.6f + 2.2f * t, 1.0f + 0.25f * MathF.Sin(3 * t), 0.9f), Rate = 9, Duration = 1,
                },
            ],
        },
        // A stage instanced in a scene (Docs/Scene.md, Q2): the hierarchy test model's top-level objects
        // (the base with its post and tip, the squashed box with its sheared child, the mirrored wing and
        // feather, the charm on the rig's bone) each a model of its own: outlines where one meets
        // another, inner lines within one, each hatched from its own origin; placed turned and scaled.
        new("scene-objects", 400, 280, "#d8cbb0", new Camera3D(Projection.Perspective, new(-1.1f, 1.7f, 3.3f), new(0.05f, 0.5f, -0.2f), FieldOfViewDegrees: 40), [])
        {
            Models = [new("hierarchy.glb", new(0.1f, 0, 0.1f), new(0, -12, 0), 1.1f) { Objects = true }],
            Palette = new() { ["stone"] = "#7a6e60", ["cloth"] = "#5d3f6f", ["metal.base"] = "#6f7a88", ["metal.trim"] = "#c09a50", ["skin"] = "#b08a68" },
            Sun = new SunLight(new(-0.9f, 1.2f, 0.6f), 3),
        },
        // A stage seen through its own camera and lit by its own sun (Docs/Scene.md, step 3), as the import
        // gives them 36 frames into its clip: the dolly stage's objects as scenery (Scene.SceneStageTests).
        Statventure.Tests.Scene.DollyStage.Scene,
        // Ji'ruan's intro at the proof's sampled times (Docs/Scene.md, step 7, phase 2): the stage at its
        // clip's moment, its camera and sun, the stand-ins on their marks in their clips' poses.
        .. Statventure.Tests.Scene.JiruanStage.Scenes,
        // The same shapes in the battle view (orthographic, from the side) under a low sun from the left: other band positions.
        new("cel-side", 420, 200, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0.1f, 0.5f, 6), new(0.1f, 0.5f, 0), OrthographicHeight: 1.9f), [])
        {
            Models = [new("shapes.glb", Vector3.Zero, new(0, -15, 0))],
            Palette = new() { ["cloth"] = "#3f4f8f", ["metal.base"] = "#5f6a78", ["metal.trim"] = "#b08a3c" },
            Sun = new SunLight(new(-1, 0.35f, 0.6f), 3),
        },
        .. NewStyle.Scenes,
    ];
}

/// <summary>
/// The new-style models' scenes (GM3 step 6; Docs/Renderer-3D.md, "New-style models", "Own shadows"): the new-style test
/// item (make_models.py's sceptre) in the study's tones (Docs/Game/Style.md, "The palettes": steel, gold, leather, the
/// gem), each material's band, the hard highlights on the steel, the gold and the gem, the gem's glow, the lines where
/// its materials meet and the shadows it casts on itself (the guard on the grip, the flanges on the head), under the
/// study's sun (strength π, 0.8° across). The same item from in front, from the other side (the highlights follow the
/// view, the sun the same), orthographic from above, and beside an old-style model (which keeps its look: no shadows of
/// its own, no lines where its materials meet).
/// </summary>
public static class NewStyle
{
    /// <summary>The study's tones for the item's role slots (the steel and gold's highlights, the gem's band, highlight and glow).</summary>
    public static readonly Dictionary<string, Tone3D> ItemTones = new()
    {
        ["main"] = new("#dfe6ee", "#8f9db3") { Band = 0.3f, Shine = ("#ffffff", 0.3f, 0.9f) },
        ["main.trim"] = new("#f0c75e", "#b98237") { Shine = ("#fff3c2", 0.4f, 0.4f) },
        ["wrap"] = new("#8f5b3d", "#5c3530") { Band = 0.36f },
        ["gem"] = new("#48dba4", "#178a6a") { Band = 0.22f, Shine = ("#e9fff4", 0.3f, 0.55f), Glow = new(0.1f, 0.9f, 0.55f) },
    };

    /// <summary>The study's sun (Docs/Game/Style.md, "The light and the render"): strength π, 0.8° across, from the front left and above.</summary>
    public static readonly SunLight Sun = new(new(-0.45f, 0.75f, 0.85f), MathF.PI) { Angle = 0.8f };

    /// <summary>The view's style: the engine's, with the study's line widths (2.3 and 1.25 px).</summary>
    public static readonly CelStyle Style = CelStyle.Default with { OutlineWidth = 2.3f, InnerWidth = 1.25f };

    static ModelObject3D Item(Vector3 at, Vector3 turn, float scale = 1) => new("new-style-item.glb", at, turn, scale) { Tones = ItemTones };

    /// <summary>The fit woman's mannequin and long hair (GM3 step 2's, engine/Assets/Models/anime), from the test models' folder.</summary>
    const string Anime = "../../../../Assets/Models/anime/";

    /// <summary>The anime family's tones (Tools/Models/anime/tones.json) with Style.md's bands: the hair's 0.22, the rest's 0.30.</summary>
    public static readonly Dictionary<string, Tone3D> FitTones = new()
    {
        ["mannequin"] = new("#e7e0d4", "#b5abae") { Band = 0.3f },
        ["hair"] = new("#f7e6b1", "#e0b582") { Band = 0.22f },
    };

    static Vector3 Linear(string hex) => Colors.LinearFromHex(hex) is var c ? new(c.X, c.Y, c.Z) : default;

    /// <summary>
    /// The glow's test blade's tones (GM3 step 6c): the item's steel, gold and leather, and the dark ground of the flat
    /// faces and the rune on it in step 9's Boreal tones (forge.py's makers), the rune lit and shadow alike, glowing in its
    /// pale blue at strength 1.
    /// </summary>
    public static readonly Dictionary<string, Tone3D> BladeTones = new()
    {
        ["main"] = ItemTones["main"],
        ["main.trim"] = ItemTones["main.trim"],
        ["wrap"] = ItemTones["wrap"],
        ["dark"] = new("#3c3f48", "#24262c") { Band = 0.3f },
        ["rune"] = new("#c4ecff", "#c4ecff") { Band = 0.3f, Glow = Linear("#86d2ff") },
    };

    /// <summary>The glass ball's tones: pale glass, which casts no shadow, a blue liquid, gold.</summary>
    public static readonly Dictionary<string, Tone3D> GlassTones = new()
    {
        ["glass"] = new("#bfe2ea", "#86afc2") { Band = 0.3f, CastsNoShadow = true },
        ["main"] = new("#5b8ff0", "#2f4fae") { Band = 0.3f },
        ["main.trim"] = ItemTones["main.trim"],
    };

    static ModelObject3D Blade(Vector3 turn) => new("new-style-blade.glb", Vector3.Zero, turn) { Tones = BladeTones };

    /// <summary>
    /// The old-style test sword (sword.glb: its blade along −Z, flat across Y) at 0.6 times its size, 7 cm in front of the
    /// blade, its length rising 25° to the right across the middle glyph, its flat toward the viewer.
    /// </summary>
    static ModelObject3D CrossingSword()
    {
        float c = MathF.Cos(25 * MathF.PI / 180), s = MathF.Sin(25 * MathF.PI / 180), k = 0.6f;
        // Rows: where its X (across the blade), Y (its thickness) and Z (its length) go; then its origin, the guard 0.4 m
        // up its length from the blade's middle at 0.1 m, so the blade's middle lies over the glyph.
        var placement = new Matrix4x4(-s * k, c * k, 0, 0, 0, 0, k, 0, c * k, s * k, 0, 0, 0.06f * c, 0.455f + 0.06f * s, 0.07f, 1);
        return new("sword.glb", Vector3.Zero, Vector3.Zero) { Placement = placement };
    }

    /// <summary>The blade's glow scenes' ground: the study's backdrop halfway down (compose.py's), where a glow shows.</summary>
    const string Backdrop = "#637a83";

    static ModelObject3D[] FitWoman(float turn) =>
    [
        new(Anime + "mannequins/human-female-average.glb", Vector3.Zero, new(0, turn, 0)) { Tones = FitTones, Group = "fit-woman" },
        new(Anime + "parts/hair/long/human-female-average.glb", Vector3.Zero, new(0, turn, 0)) { Tones = FitTones, Group = "fit-woman" },
    ];

    /// <summary>
    /// GM3 step 11's two metals on one fit body (GM3-P11: each item and each armour garment in its own palette): the fit
    /// woman at rest in the stand-in breastplate of steel (composite-breastplate, made on her chest) with a water rune's
    /// glyph on its slot, the stand-in forged sword in her right hand (composite-blade of the gold alloy by the Elven, its
    /// guard of iron by the Dwarven, its handle of oak by Roundtable, a fire and a scaling rune's glyphs on its slots),
    /// each part in its own material's tones by step 9's rule (the game's <c>ItemPalettes</c>: these are its values for
    /// step 9's tones), the glyphs glowing at 0.6 of a rune's glow (Q84). The parts placed as the engine joins them
    /// (<see cref="ItemAssembly"/>; held to Blender's joining by the gear scenes, GearReferenceTests).
    /// </summary>
    static class TwoMetals
    {
        static ModelData Load(string file) => ModelData.Load(Path.Combine(Render3DReferenceTests.ModelDirectory, file));

        static Tone3D Metal(string lit, string shadow, string shine) => new(lit, shadow) { Band = 0.3f, Shine = (shine, 0.3f, 0.9f) };

        static Tone3D Trim(string lit, string shadow, string shine) => new(lit, shadow) { Band = 0.3f, Shine = (shine, 0.4f, 0.4f) };

        static Dictionary<string, Tone3D> Glyph(string colour) => new() { ["rune"] = new(colour, colour) { Band = 0.3f, Glow = Linear(colour) * 0.6f } };

        /// <summary>Steel (step 9's): its body and its ground edge.</summary>
        static readonly Dictionary<string, Tone3D> Steel = new()
        {
            ["body"] = Metal("#d5dce5", "#96a2b9", "#ffffff"), ["edge"] = Metal("#eaeff4", "#b0bacd", "#ffffff"),
        };

        /// <summary>The gold alloy's blade: its body, its ground edge, its fuller its shadow darkened (0.86, 0.70).</summary>
        static readonly Dictionary<string, Tone3D> GoldBlade = new()
        {
            ["body"] = Metal("#f2cd6c", "#bb873c", "#fff5cc"), ["edge"] = Metal("#fbe29a", "#d2a04e", "#fff5cc"), ["deep"] = new("#a17434", "#835e2a") { Band = 0.3f },
        };

        /// <summary>The iron guard with the Dwarven's bronze trim.</summary>
        static readonly Dictionary<string, Tone3D> IronGuard = new() { ["body"] = Metal("#c3cad3", "#8690a6", "#eef3f8"), ["trim"] = Trim("#dc9a52", "#96602e", "#ffe4b4") };

        /// <summary>The oak handle (a wooden grip is its own wood) with Roundtable's gold trim.</summary>
        static readonly Dictionary<string, Tone3D> OakHandle = new() { ["hold"] = new("#a8774a", "#6e4a30") { Band = 0.3f }, ["trim"] = Trim("#f0cb68", "#b8843a", "#fff4c6") };

        static readonly Lazy<(Matrix4x4[] Sword, Matrix4x4 PlateGlyph)> Placed = new(() =>
        {
            var woman = Load(Anime + "mannequins/human-female-average.glb");
            var skeleton = new Skeleton(woman);
            var rest = woman.WorldMatrices();
            var blade = Load("composite-blade.glb");
            var sword = new ItemAssembly(blade,
            [
                new ItemJoin(Load("composite-guard.glb"), "join.guard"), new ItemJoin(Load("composite-handle.glb"), "join.handle"),
                new ItemJoin(Load("composite-glyph.glb"), "rune.1"), new ItemJoin(Load("composite-glyph.glb"), "rune.2"),
            ]).Place(new Socket(skeleton, "socket.hand.R").ItemTransform(rest, Matrix4x4.Identity), null, rest, Matrix4x4.Identity);
            var plate = Load("composite-breastplate.glb");
            var onPlate = new ItemAssembly(plate, [new ItemJoin(Load("composite-glyph.glb"), "rune.1")])
                .Place(Matrix4x4.Identity, null, rest, Matrix4x4.Identity, rootWorld: new Garment(plate, skeleton).WorldMatrices(rest, rest));
            return (sword.Transforms, onPlate.Transforms[1]);
        });

        static ModelObject3D Part(string file, int k, Dictionary<string, Tone3D> tones) =>
            new(file, Vector3.Zero, Vector3.Zero) { Placement = Placed.Value.Sword[k], Tones = tones, Group = "fit-woman" };

        public static ModelObject3D[] Models =>
        [
            .. FitWoman(0),
            new("composite-breastplate.glb", Vector3.Zero, Vector3.Zero) { Tones = Steel, Group = "fit-woman" },
            new("composite-glyph.glb", Vector3.Zero, Vector3.Zero) { Placement = Placed.Value.PlateGlyph, Tones = Glyph("#5ab4ff"), Group = "fit-woman" },
            Part("composite-blade.glb", 0, GoldBlade), Part("composite-guard.glb", 1, IronGuard), Part("composite-handle.glb", 2, OakHandle),
            Part("composite-glyph.glb", 3, Glyph("#9fd8ff")), Part("composite-glyph.glb", 4, Glyph("#ff8a4a")),
        ];
    }

    public static Scene3D[] Scenes =>
    [
        new("new-style-item", 300, 420, "#b8b0a0", new Camera3D(Projection.Perspective, new(0.25f, 0.75f, 1.55f), new(0, 0.5f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = [Item(Vector3.Zero, new(0, 20, 0))], Sun = Sun, Style = Style,
        },
        new("new-style-item-turned", 300, 420, "#b8b0a0", new Camera3D(Projection.Perspective, new(-1.2f, 0.95f, 0.9f), new(0, 0.5f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = [Item(Vector3.Zero, new(0, 20, 0))], Sun = Sun, Style = Style,
        },
        new("new-style-item-ortho", 360, 300, "#b8b0a0", new Camera3D(Projection.Orthographic, new(0.8f, 1.6f, 0.9f), new(0, 0.45f, 0), OrthographicHeight: 1.1f), [])
        {
            Models = [Item(Vector3.Zero, new(0, -30, 0))], Sun = Sun, Style = Style,
        },
        // Beside the old-style shapes (their scene palette, the style's shadows and hatching), lying away from the sun's
        // side of the item so neither shadows the other; the item at 1.6 times its size, so its own shadows are more than
        // slivers a pixel or two wide.
        new("new-style-beside-old", 420, 320, "#b8b0a0", new Camera3D(Projection.Perspective, new(0.6f, 1.6f, 3.6f), new(0.4f, 0.72f, 0), FieldOfViewDegrees: 40), [])
        {
            Models = [new("shapes.glb", new(0.9f, 0, -0.6f), new(0, -10, 0), 0.6f), Item(new(-0.55f, 0, 0.4f), new(0, 20, 0), 1.6f)],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Sun = Sun, Style = Style,
        },
        new("new-style-fit-woman", 360, 420, "#b8b0a0", new Camera3D(Projection.Perspective, new(0.6f, 1.55f, 1.15f), new(0, 1.33f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = FitWoman(0), Sun = Sun, Style = Style,
        },
        new("new-style-fit-woman-back", 360, 420, "#b8b0a0", new Camera3D(Projection.Perspective, new(-0.55f, 1.6f, -1.15f), new(0, 1.3f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = FitWoman(0), Sun = new SunLight(new(0.5f, 0.8f, -0.45f), MathF.PI) { Angle = 0.8f }, Style = Style,
        },
        // The new-style glow (GM3 step 6c, GM3-P60): the rune's glow screened over the blade it lies on, inside its outline
        // (which the old rule, the halo behind its model, couldn't show), and over the ground about it; the guard's shadow
        // on the grip, away from the glow, holds the blade's own shadows to Blender's where the halo doesn't lie.
        new("new-style-glow", 320, 480, Backdrop, new Camera3D(Projection.Perspective, new(0.15f, 0.38f, 0.95f), new(0, 0.37f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = [Blade(new(0, 15, 0))], Sun = Sun, Style = Style,
        },
        // Partly hidden: an old-style sword in the blade's group (an old-style hand's part before a new-style item, Q27)
        // crosses the middle glyph in front: it holds that part's glow out (only what lies in front does), the halo of
        // what shows lies over it too, and it shadows the blade as one of its group's casters.
        new("new-style-glow-hidden", 320, 480, Backdrop, new Camera3D(Projection.Perspective, new(0.15f, 0.38f, 0.95f), new(0, 0.37f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = [Blade(new(0, 15, 0)) with { Group = "blade" }, CrossingSword() with { Group = "blade" }],
            Palette = new() { ["cloth"] = "#7b5a3a", ["metal.base"] = "#8a8f96", ["metal.trim"] = "#c9a46a" },
            Sun = Sun, Style = Style,
        },
        // Orthographic, from in front as GM3 step 9's sheets drew the items.
        new("new-style-glow-ortho", 300, 420, Backdrop, new Camera3D(Projection.Orthographic, new(0, 0.5f, 2), new(0, 0.5f, 0), OrthographicHeight: 0.5f), [])
        {
            Models = [Blade(new(0, -20, 0))], Sun = Sun, Style = Style,
        },
        // Glass, which casts no shadow (PaletteTone.CastsNoShadow): the liquid in the ball and the rod in it are lit through
        // it, and the rod still shades the liquid; from in front and above in perspective, and orthographic as the pictures.
        new("new-style-glass", 360, 420, Backdrop, new Camera3D(Projection.Perspective, new(0.35f, 1.0f, 1.45f), new(0, 0.42f, 0), FieldOfViewDegrees: 38), [])
        {
            Models = [new("new-style-glass.glb", Vector3.Zero, new(0, 20, 0)) { Tones = GlassTones }], Sun = Sun, Style = Style,
        },
        new("new-style-glass-ortho", 320, 360, Backdrop, new Camera3D(Projection.Orthographic, new(0, 0.9f, 2), new(0, 0.42f, 0), OrthographicHeight: 1.05f), [])
        {
            Models = [new("new-style-glass.glb", Vector3.Zero, new(0, -60, 0)) { Tones = GlassTones }], Sun = Sun, Style = Style,
        },
        // GM3 step 11: a sword and armour of two metals on one fit body, each in its own colours.
        new("new-style-two-metals", 420, 480, Backdrop, new Camera3D(Projection.Perspective, new(-0.75f, 1.3f, 1.45f), new(-0.2f, 1.0f, 0), FieldOfViewDegrees: 40), [])
        {
            Models = TwoMetals.Models, Sun = Sun, Style = Style,
        },
    ];
}
