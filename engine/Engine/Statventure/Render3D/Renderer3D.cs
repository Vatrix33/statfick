using System.Numerics;
using System.Runtime.InteropServices;
using Brutal.VulkanApi;
using Statventure.Graphics;

namespace Statventure.Render3D;

/// <summary>
/// Where a 3D view is drawn: an MSAA 4× colour and depth target, resolved into
/// <see cref="Resolved"/>, a single-sample image the window shows or the canvas composites. Colour
/// is sRGB: shaders work with linear values and the hardware encodes them (and averages the MSAA
/// samples), as Blender converts its linear render for display. The ink lines read every sample's
/// surface record (<see cref="Surface"/>; integer MSAA images are sampled directly, which Vulkan 1.3
/// GPUs support for this format) and the piece of surface each sample shows (<see cref="Sheets"/>), and mark
/// line boundaries in <see cref="Edges"/>.
/// </summary>
public sealed class RenderTarget3D : IDisposable
{
    public const VkFormat ColorFormat = VkFormat.R8G8B8A8SRGB;
    public const VkFormat DepthFormat = VkFormat.D32SFloat;
    public const VkFormat SurfaceFormat = VkFormat.R32G32UInt;
    /// <summary>A sample's sheet: a 16-bit hash of the mesh drawn and its island (mesh_types.glsl, sheetOf).</summary>
    public const VkFormat SheetFormat = VkFormat.R16UInt;
    public const VkFormat EdgeFormat = VkFormat.R32UInt;
    public const VkFormat FeatureFormat = VkFormat.R32G32B32A32UInt;
    /// <summary>The particle layer: premultiplied linear colour, blended and resolved at 16-bit float.</summary>
    public const VkFormat ParticleFormat = VkFormat.R16G16B16A16SFloat;
    public const VkSampleCountFlags Samples = VkSampleCountFlags._4Bit;
    /// <summary>
    /// A shadow map's size: 16 maps, one per direction over the sun's disc, fitted to the visible
    /// area, in a 4×4 atlas (Docs/Renderer-3D.md, "Shadows").
    /// </summary>
    public const int ShadowSize = 1024;
    public const int ShadowTiles = 4;

    public int Width { get; }
    public int Height { get; }
    public GpuImage Color { get; }
    public GpuImage Depth { get; }
    public GpuImage Resolved { get; }
    public GpuImage Surface { get; }
    /// <summary>
    /// Each sample's sheet (MSAA 4×, beside <see cref="Surface"/>): which piece of which mesh it shows, so the ink can
    /// tell a feature edge's own surface from another one lying over it (Docs/Renderer-3D.md, "Feature edges").
    /// </summary>
    public GpuImage Sheets { get; }
    public GpuImage Edges { get; }

    /// <summary>
    /// The sun's 16 shadow maps' atlas (4096², 64 MiB), made at the first shadow pass (GM2-P33, 2026-11-20): a view with
    /// nothing that receives shadows (a figure alone, as the game's portraits) never makes it.
    /// </summary>
    public GpuImage ShadowMap => _shadowMap ??= GpuImage.CreateDepth(_device, ShadowSize * ShadowTiles, ShadowSize * ShadowTiles, DepthFormat, sampled: true);

    /// <summary>Whether the shadow atlas was made (the tests' look at it).</summary>
    internal bool HasShadowMap => _shadowMap is not null;

    /// <summary>The own shadow map's size (Docs/Renderer-3D.md, "Own shadows"; O2, step 6b): one map of 2048², 16 MiB.</summary>
    public const int OwnShadowSize = 2048;

    /// <summary>
    /// The new-style figures' own shadow map (Docs/Renderer-3D.md, "Own shadows"; O2, step 6b): one sharp map from the sun's
    /// centre, fitted to the models that receive their own shadows, made at the first view showing one (2048², 16 MiB).
    /// </summary>
    public GpuImage OwnShadowMap => _ownShadowMap ??= _sharedOwnShadowMap?.Invoke() ?? GpuImage.CreateDepth(_device, OwnShadowSize, OwnShadowSize, DepthFormat, sampled: true);

    /// <summary>Whether the own shadow map was made (the tests' look at it).</summary>
    internal bool HasOwnShadowMap => _ownShadowMap is not null;

    /// <summary>
    /// Where the own shadow map comes from when it is shared (the still pictures' targets, one map for all of them: GM3 step
    /// 14, Docs/Renderer-3D.md, "Still pictures"); null: the target makes its own and gives it back.
    /// </summary>
    readonly Func<GpuImage>? _sharedOwnShadowMap;

    /// <summary>The nearest feature edge point at each pixel (feature.frag) and its depth test.</summary>
    public GpuImage Features { get; }
    public GpuImage FeatureDepth { get; }

    readonly GpuDevice _device;
    GpuImage? _shadowMap, _ownShadowMap;
    GlowImages? _glow;
    (GpuImage Layer, GpuImage Resolved)? _particles;
    GpuImage? _records;

    /// <summary>
    /// Keep sample 0 of each pixel's surface record in <see cref="Records"/> after drawing (model,
    /// part, depth: for picking, Docs/Renderer-3D.md, "3D views in the UI").
    /// </summary>
    public bool KeepRecords { get; set; }

    /// <summary>The surface records' sample 0 (one per pixel), kept when <see cref="KeepRecords"/> is set.</summary>
    public GpuImage Records => _records ??= GpuImage.CreateRenderTarget(_device, Width, Height, SurfaceFormat);

    /// <summary>The particles' layer (MSAA 4×) and its resolve, made when a view first shows particles.</summary>
    internal (GpuImage Layer, GpuImage Resolved) Particles => _particles ??= (
        GpuImage.CreateRenderTarget(_device, Width, Height, ParticleFormat, Samples),
        GpuImage.CreateRenderTarget(_device, Width, Height, ParticleFormat));

    /// <summary>
    /// The glow's images (Docs/Renderer-3D.md, "Glow"), made when a view first glows: the glowing
    /// parts (sRGB-encoded colour; model and depth) and their depth test, the blur's two working
    /// images and its two results, the halo's owners (two passes), and the composited view.
    /// </summary>
    internal sealed record GlowImages(GpuImage Source, GpuImage Owner, GpuImage Depth, GpuImage BlurA, GpuImage BlurB, GpuImage Wide, GpuImage Core,
        GpuImage OwnerA, GpuImage OwnerB, GpuImage Composite)
    {
        public IEnumerable<GpuImage> All => [Source, Owner, Depth, BlurA, BlurB, Wide, Core, OwnerA, OwnerB, Composite];
    }

    internal GlowImages Glow => _glow ??= new GlowImages(
        GpuImage.CreateRenderTarget(_device, Width, Height, VkFormat.R8G8B8A8UNorm),
        GpuImage.CreateRenderTarget(_device, Width, Height, SurfaceFormat),
        GpuImage.CreateDepth(_device, Width, Height, DepthFormat),
        GpuImage.CreateRenderTarget(_device, Width, Height, VkFormat.R16G16B16A16SFloat),
        GpuImage.CreateRenderTarget(_device, Width, Height, VkFormat.R16G16B16A16SFloat),
        GpuImage.CreateRenderTarget(_device, Width, Height, VkFormat.R16G16B16A16SFloat),
        GpuImage.CreateRenderTarget(_device, Width, Height, VkFormat.R16G16B16A16SFloat),
        GpuImage.CreateRenderTarget(_device, Width, Height, SurfaceFormat),
        GpuImage.CreateRenderTarget(_device, Width, Height, SurfaceFormat),
        GpuImage.CreateRenderTarget(_device, Width, Height, ColorFormat));

    public RenderTarget3D(GpuDevice device, int width, int height) : this(device, width, height, null)
    {
    }

    /// <summary>
    /// A target whose own shadow map is <paramref name="sharedOwnShadowMap"/>'s (made by it at its first use, kept and given
    /// back by its maker, never by the target: targets drawn one after another share one; GM3 step 14's still pictures).
    /// </summary>
    public RenderTarget3D(GpuDevice device, int width, int height, Func<GpuImage>? sharedOwnShadowMap)
    {
        _device = device;
        _sharedOwnShadowMap = sharedOwnShadowMap;
        Width = width;
        Height = height;
        Color = GpuImage.CreateRenderTarget(device, width, height, ColorFormat, Samples);
        Depth = GpuImage.CreateDepth(device, width, height, DepthFormat, Samples);
        Resolved = GpuImage.CreateRenderTarget(device, width, height, ColorFormat);
        Surface = GpuImage.Create(device, new ImageDesc
        {
            Width = width,
            Height = height,
            Format = SurfaceFormat,
            Samples = Samples,
            Usage = VkImageUsageFlags.ColorAttachmentBit | VkImageUsageFlags.SampledBit,
        });
        Sheets = GpuImage.Create(device, new ImageDesc
        {
            Width = width,
            Height = height,
            Format = SheetFormat,
            Samples = Samples,
            Usage = VkImageUsageFlags.ColorAttachmentBit | VkImageUsageFlags.SampledBit,
        });
        Edges = GpuImage.CreateRenderTarget(device, width, height, EdgeFormat);
        Features = GpuImage.CreateRenderTarget(device, width, height, FeatureFormat);
        FeatureDepth = GpuImage.CreateDepth(device, width, height, DepthFormat);
    }

    public void Dispose()
    {
        Color.Dispose();
        Depth.Dispose();
        Resolved.Dispose();
        Surface.Dispose();
        Sheets.Dispose();
        Edges.Dispose();
        _shadowMap?.Dispose();
        if (_sharedOwnShadowMap is null)
            _ownShadowMap?.Dispose();
        Features.Dispose();
        FeatureDepth.Dispose();
        foreach (var image in _glow?.All ?? [])
            image.Dispose();
        _particles?.Layer.Dispose();
        _particles?.Resolved.Dispose();
        _records?.Dispose();
    }
}

/// <summary>How a mesh is lit.</summary>
public enum Shading
{
    /// <summary>One colour, no light.</summary>
    Flat,
    /// <summary>Two tones from the sun (Docs/Renderer-3D.md, "Cel shading"; at each sample where the device can, <see cref="Renderer3D.CelShading"/>).</summary>
    Cel,
    /// <summary>Cel-shaded in the covers' tones, blended (<see cref="DrawItem.Terrain"/>; Docs/Renderer-3D.md, "Terrain").</summary>
    Terrain,
    /// <summary>Cel-shaded with a rippling normal (Docs/Renderer-3D.md, "Terrain").</summary>
    Water,
}

/// <summary>
/// One mesh to draw: where it is (its model matrix), its colour (linear, as shaders use it; the lit
/// tone when cel-shaded) and whether its back faces show (glTF's doubleSided). A cel-shaded mesh
/// also has its shadow tone. For the ink lines: the model it belongs to (<see cref="Group"/>: items
/// of one model share it; an item without one is a model of its own), its part within the model
/// (a node: the crease rule applies within a part) and whether it has lines.
/// </summary>
public readonly record struct DrawItem(Mesh Mesh, Matrix4x4 Model, Vector4 Color, bool DoubleSided = false)
{
    public Shading Shading { get; init; }
    public Vector4 Shadow { get; init; }
    public object? Group { get; init; }
    public int Part { get; init; }
    public bool Ink { get; init; }
    /// <summary>Casts a shadow (Docs/Renderer-3D.md, "Shadows").</summary>
    public bool CastsShadow { get; init; }
    /// <summary>Receives shadows: scenery (the stage, terrain and its features).</summary>
    public bool ReceivesShadows { get; init; }
    /// <summary>Hatched in shadow (cel-shaded items; Docs/Renderer-3D.md, "Hatching").</summary>
    public bool Hatch { get; init; }
    /// <summary>Where its model is (world): the hatching moves with it.</summary>
    public Vector3 Anchor { get; init; }
    /// <summary>Its glow colour (linear; zero: none; Docs/Renderer-3D.md, "Glow").</summary>
    public Vector3 Glow { get; init; }
    /// <summary>Posed on the GPU before drawing (a skinned mesh, one job for all its primitives; Docs/Renderer-3D.md, "GPU skinning").</summary>
    public SkinJob? Skin { get; init; }
    /// <summary>
    /// Its bounds (its model's space) where they aren't its mesh's own: a skinned item's in its pose, a ground's whose heights
    /// its vertex shader reads. What a view and the shadow maps draw, and what the maps are fitted to, goes by them, so nothing
    /// of the item may lie outside. Null: its mesh's own.
    /// </summary>
    public (Vector3 Min, Vector3 Max)? PosedBounds { get; init; }
    internal (Vector3 Min, Vector3 Max) Bounds => PosedBounds ?? (Mesh.BoundsMin, Mesh.BoundsMax);
    /// <summary>Its mesh's creases and open edges for the ink lines.</summary>
    public FeatureEdges? Features { get; init; }
    /// <summary>
    /// Its vertices' islands (a model's primitive; none: one piece): with its group and part they make each sample's
    /// sheet, by which the ink tells a feature edge's own surface from another lying over it.
    /// </summary>
    public SurfaceIslands? Islands { get; init; }
    /// <summary>A terrain chunk's cover blending (<see cref="Shading.Terrain"/>).</summary>
    public TerrainShade? Terrain { get; init; }
    /// <summary>Its own band edge on the sun's diffuse light (a new-style material's, GM3-P15); null: the view's (<see cref="CelStyle.BandEdge"/>).</summary>
    public float? Band { get; init; }
    /// <summary>Its hard highlight (a new-style material's, GM3-P15; Docs/Renderer-3D.md, "New-style models"), or none.</summary>
    public Shine? Shine { get; init; }
    /// <summary>
    /// A new-style model's (Docs/Renderer-3D.md, "New-style models"; O1): its lines are drawn in the view's new-style ink
    /// (<see cref="CelStyle.NewStyleInk"/>), and also where two of its materials meet (its feature edges' material boundaries).
    /// </summary>
    public bool NewStyle { get; init; }
    /// <summary>
    /// Receives the shadows of its own model (Docs/Renderer-3D.md, "Own shadows"; O2, step 6b): the casters of its group
    /// drawn into the view's own shadow map (<see cref="RenderTarget3D.OwnShadowMap"/>), from the sun's centre, sharp.
    /// </summary>
    public bool OwnShadows { get; init; }
    /// <summary>
    /// Drawn at each of these places instead of once, in one call (Docs/Renderer-3D.md, "Instances"): its vertices go through
    /// <see cref="Model"/> and then to the place. To the ink they are one model, each a surface of its own.
    /// </summary>
    public InstanceBatch? Instances { get; init; }
    /// <summary>The share of its instances that is drawn, 0 to 1: those whose rank (<see cref="Placement.Rank"/>) lies under it.</summary>
    public float Shown { get; init; } = 1;
    /// <summary>
    /// How an instance comes and goes as <see cref="Shown"/> passes over its rank: grown from nothing to its size while the
    /// share passes over this much of the ranks. 0: at once.
    /// </summary>
    public float Fade { get; init; }
    /// <summary>The tones its instances wear, each by its number (<see cref="Placement.Tone"/>): lit and shadow (linear). None: all wear <see cref="Color"/> and <see cref="Shadow"/>.</summary>
    public IReadOnlyList<(Vector4 Lit, Vector4 Shadow)>? Tones { get; init; }
}

/// <summary>
/// The sun: the direction toward it (world space, normalised when drawn), its strength as a Blender
/// sun's (irradiance; a white diffuse surface facing it shows strength / π) and its angular
/// diameter in degrees (Blender's sun angle), which softens shadows.
/// </summary>
public readonly record struct SunLight(Vector3 Direction, float Strength)
{
    public float Angle { get; init; } = 3;
}

/// <summary>
/// How cel shading turns light into tones and draws ink (Docs/Renderer-3D.md, "Cel shading", "Ink
/// lines"; the user's decisions by default): the ink colour (sRGB), how far a shadow tone leans
/// toward it, the band edge on the diffuse light from which a surface takes its lit tone, the
/// outline's and inner lines' widths in pixels at device scale 1 (0 for none), and the crease angle
/// (faces meeting at less than it get a line), in degrees.
/// </summary>
public sealed record CelStyle(Vector4 Ink, float ShadowMix, float BandEdge)
{
    public static readonly CelStyle Default = new(Colors.FromHex("#130e0b"), 0.42f, 0.3f);

    public float OutlineWidth { get; init; } = 3.5f;
    public float InnerWidth { get; init; } = 2f;
    public float CreaseAngle { get; init; } = 120f;
    /// <summary>Hatching in shadow: lines this far apart and this wide (pixels at device scale 1), at this angle (degrees, clockwise from the right on screen), this far toward the ink.</summary>
    public float HatchSpacing { get; init; } = 6;
    public float HatchWidth { get; init; } = 1;
    public float HatchAngle { get; init; } = 72;
    public float HatchInk { get; init; } = 0.35f;
    /// <summary>The glow's halo (the lizardman's compose.py): the wide blur's and the core's Gaussian radius (standard deviation, pixels at device scale 1) and the wide halo's alpha boost.</summary>
    public float GlowWide { get; init; } = 8;
    public float GlowCore { get; init; } = 2.5f;
    public float GlowBoost { get; init; } = 2.2f;
    /// <summary>
    /// New-style models' ink (sRGB; Docs/Renderer-3D.md, "New-style models"; O1): the study's warm brown, the man's
    /// <c>#43282a</c> (Docs/Game/Style.md, "The palettes"), as GM3's samples drew it on the fit models and the items.
    /// </summary>
    public Vector4 NewStyleInk { get; init; } = Colors.FromHex("#43282a");
    /// <summary>
    /// New-style models' glow (Docs/Renderer-3D.md, "New-style glow, how it's made"; GM3-P60, the user's Q28): its spread, the wide
    /// blur's Gaussian radius (pixels at device scale 1; the tight one's 0.3 of it), set per kind of view as the ink's
    /// widths are, by the user's Q30 (2026-12-07): 4.7 times the view's outline, as GM3 step 9's sheets drew the glow
    /// beside their lines. By default 4.7 times the study's 2.3 px outline.
    /// </summary>
    public float NewStyleGlow { get; init; } = 11;

    /// <summary>The shadow tone (linear) of a lit tone (linear): mixed toward the ink in sRGB, as the lizardman script mixed.</summary>
    public Vector4 ShadowOf(Vector4 lit)
    {
        var srgb = Colors.ToSrgb(lit);
        return Colors.ToLinear(srgb + (Ink - srgb) * ShadowMix) with { W = lit.W };
    }
}

/// <summary>
/// Draws meshes into a <see cref="RenderTarget3D"/>: depth tested (reversed depth), back faces
/// culled unless double-sided, MSAA 4×, flat or cel-shaded, then the ink lines
/// (Docs/Renderer-3D.md). It keeps device memory of its own for the posed vertices of the frames in
/// flight (its skinning arenas): disposing it gives them back (GM2-P33, 2026-11-20).
/// </summary>
public sealed class Renderer3D(GpuDevice device) : IDisposable
{
    /// <summary>Model ids in a surface record have 10 bits (0 is the background, 1023 the particles in the glow's owner records).</summary>
    const int MaxModels = 1022;

    [StructLayout(LayoutKind.Sequential)]
    struct DrawData
    {
        public Matrix4x4 Model;
        public Matrix4x4 NormalMatrix;
        public Vector4 Color;
        public Vector4 Shadow;
        public uint Surface;
        public uint ReceivesShadows;
        public Vector3 Anchor;
        public uint Hatch;
        public ulong Extra;
        public ulong Islands;
        public uint Sheet;
        public float Band;
        public Vector4 Shine;
        public float ShineRoughness;
        public float ShineThreshold;
        public uint Flags;
    }

    /// <summary>DrawData.Flags (mesh_types.glsl): a highlight, its own shadows, a new-style model's (lines where its materials meet).</summary>
    const uint FlagShine = 1, FlagOwnShadows = 2, FlagNewStyle = 4;

    /// <summary>The surface record's bit for a new-style model's samples (mesh_surface.glsl): its lines take the new-style ink.</summary>
    const uint SurfaceNewStyle = 1u << 31;

    [StructLayout(LayoutKind.Sequential)]
    struct SceneData
    {
        public Matrix4x4 ViewProjection;
        public Matrix4x4 View;
        public Vector4 Sun;
        public float Band;
        public uint Orthographic;
        public Matrix4x4 LightViewProjection;
        public Vector4 ShadowScale;
        public uint ShadowMap;
        public float ShadowTexel;
        public float ShadowFar;
        public Vector4 Ink;
        public Vector2 Viewport;
        public Vector2 HatchNormal;
        public float HatchSpacing;
        public float HatchWidth;
        public float HatchInk;
        public float Time;
        public Matrix4x4 OwnLightViewProjection;
        public uint OwnShadowMap;
        public float OwnShadowTexel;
        public Vector2 OwnShadowRadius;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ParticleData
    {
        public Vector3 Centre;
        public float Pixel;
        public Vector3 AxisU;
        public float HalfU;
        public Vector3 AxisV;
        public float HalfV;
        public Vector4 Color;
        public uint Shape;
        public float P0;
        public float P1;
        public float Outline;
        public float Opacity;
        public float Depth;
        public uint Glow;
        public uint Pad;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ParticlePush
    {
        public ulong Quads;
        public ulong Scene;
    }

    /// <summary>The 16 directions over the sun's disc (a Vogel spiral: even over its area), in units of its radius.</summary>
    internal static readonly Vector2[] SunDisc = Enumerable.Range(0, 16).Select(i =>
    {
        var r = MathF.Sqrt((i + 0.5f) / 16);
        var a = i * 2.39996323f;
        return new Vector2(r * MathF.Cos(a), r * MathF.Sin(a));
    }).ToArray();

    [StructLayout(LayoutKind.Sequential)]
    struct EdgesPush
    {
        public uint Surfaces;
        public uint Orthographic;
        public Vector2 Size;
        public Vector2 HalfExtent;
        public float CreaseCos;
        public uint Features;
        public uint Sheets;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct FeaturePush
    {
        public ulong Vertices;
        public ulong Edges;
        public ulong Draw;
        public ulong Scene;
        public float CreaseCos;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct LinesPush
    {
        public uint Edges;
        public int Reach;
        public Vector2 Size;
        public float OutlineHalf;
        public float InnerHalf;
        public Vector4 Ink;
        public Vector4 NewStyleInk;
    }

    /// <summary>A feature edges' push for instances (feature_vertex.glsl): <see cref="FeaturePush"/>, then what they are and which.</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct InstancedFeaturePush
    {
        public FeaturePush Edges;
        public ulong Instances;
        public ulong List;
    }

    /// <summary>Tests: draw only the ink lines' coverage, white on black, in place of the view.</summary>
    internal bool InkCoverageOnly { get; set; }

    /// <summary>Tests: leave no caster out of a shadow map, though none of it falls there.</summary>
    internal bool EveryCasterInEveryMap { get; set; }

    /// <summary>Tests: draw every item and every instance though the camera can't see it.</summary>
    internal bool EverythingInView { get; set; }

    [StructLayout(LayoutKind.Sequential)]
    struct Push
    {
        public ulong Vertices;
        public ulong Draw;
        public ulong Scene;
    }

    /// <summary>A mesh's push for instances (mesh_common.glsl): <see cref="Push"/>, then what they are and which.</summary>
    [StructLayout(LayoutKind.Sequential)]
    struct InstancedPush
    {
        public Push Mesh;
        public ulong Instances;
        public ulong List;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct SkinPush
    {
        public ulong Rest;
        public ulong Influences;
        public ulong More;
        public ulong Joints;
        public ulong Posed;
        public uint Count;
        public uint Eight;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct NormalsPush
    {
        public ulong Posed;
        public ulong Fans;
        public ulong Custom;
        public ulong Indices;
        public uint Count;
    }

    /// <summary>A terrain's cover blending as terrain.frag reads it (TerrainShade): a 32-byte head, then the tones.</summary>
    static ulong UploadTerrain(Frame frame, TerrainShade shade)
    {
        static float Bits(int value) => BitConverter.Int32BitsToSingle(value);
        Vector4[] block =
        [
            new Vector4(shade.Origin.X, shade.Origin.Y, shade.CellSize, Bits(shade.Covers.BindlessIndex)),
            new Vector4(Bits(shade.Width), Bits(shade.Depth), Bits(shade.Tones.Length / 2), 0),
            .. shade.Tones,
        ];
        return frame.Upload<Vector4>(block);
    }

    /// <summary>Gives back the skinning arenas (destroyed once the frames still drawing with them finish).</summary>
    public void Dispose()
    {
        for (var i = 0; i < _arenas.Length; i++)
        {
            _arenas[i]?.Dispose();
            _arenas[i] = null;
        }
    }

    /// <summary>
    /// What a render did (the tests' look at it; Docs/Renderer-3D.md, "Skinned meshes and shadow maps, what
    /// they cost"): the meshes skinned (two dispatches each) with their vertices and the joint matrices uploaded for them, and
    /// the draws and triangles of each of the sun's 16 maps and of the own shadow map; and of the 3D pass itself, what is left
    /// of the items once those out of view are left out ("What a view leaves out").
    /// </summary>
    internal sealed class RenderWork
    {
        public int MeshesPosed, VerticesPosed, JointMatrices, OwnMapDraws, OwnMapTriangles, OwnMapInstances;
        public readonly int[] MapDraws = new int[SunDisc.Length], MapTriangles = new int[SunDisc.Length], MapInstances = new int[SunDisc.Length];
        /// <summary>What the 3D pass drew: its calls, their triangles and instances; and the calls of the feature edges.</summary>
        public int ViewDraws, ViewTriangles, ViewInstances, FeatureDraws;
    }

    /// <summary>The last render's work.</summary>
    internal RenderWork Work { get; private set; } = new();

    /// <summary>The device memory its skinning arenas hold now (the tests' look at it).</summary>
    internal ulong ArenaBytes => _arenas.Aggregate(0UL, (sum, arena) => sum + (arena?.Size ?? 0));

    /// <summary>Per frame in flight: device memory for posed vertices, reused from the frame's start.</summary>
    readonly GpuBuffer?[] _arenas = new GpuBuffer?[8];
    readonly long[] _arenaFrames = new long[8];
    readonly ulong[] _arenaUsed = new ulong[8];

    /// <summary>A posed mesh's place in an arena, in bytes (each starts at a multiple of 256).</summary>
    static ulong ArenaSizeOf(SkinJob job) => (ulong)(job.Data.VertexCount * 32 + 255) / 256 * 256;

    /// <summary>
    /// Skins every mesh its items draw in a pose (Docs/Renderer-3D.md, "GPU skinning"), each skinning job once a frame: the
    /// items of a mesh's primitives share theirs, and one already posed in this frame (the same items in another view) is
    /// drawn from where it is. skin.comp moves the vertices into this frame's device memory, normals.comp gives them their
    /// normals as Blender's posed mesh has them; returns each item's vertex address for drawing.
    /// </summary>
    ulong[] Skin(Frame frame, IReadOnlyList<DrawItem> items)
    {
        var jobs = items.Select(i => i.Skin).OfType<SkinJob>().Where(j => j.Posed?.Frame != frame).Distinct().ToList();
        if (jobs.Count > 0)
            Pose(frame, jobs);
        return items.Select(i => i.Skin?.Posed!.Value.Vertices ?? i.Mesh.Vertices.Address).ToArray();
    }

    void Pose(Frame frame, List<SkinJob> jobs)
    {
        var slot = frame.Slot.Index;
        if (_arenaFrames[slot] != frame.Number)
            (_arenaFrames[slot], _arenaUsed[slot]) = (frame.Number, 0);
        var need = _arenaUsed[slot] + jobs.Aggregate(0UL, (sum, job) => sum + ArenaSizeOf(job));
        if (_arenas[slot] is not { } arena || arena.Size < need)
        {
            // A bigger buffer: this frame's earlier posed vertices stay in the old one (released later).
            _arenas[slot]?.Dispose();
            _arenas[slot] = arena = GpuBuffer.Create(device, Math.Max(need * 2, 1 << 20), VkBufferUsageFlags.StorageBufferBit, MemoryKind.Device);
            _arenaUsed[slot] = 0;
        }
        var commands = frame.Commands;
        commands.BindPipeline(device.Pipelines.GetCompute("skin.comp"));
        (Matrix4x4[]? Joints, ulong Address) uploaded = default;
        foreach (var job in jobs)
        {
            // The meshes of one skin come one after another and share its joint matrices.
            if (job.Joints != uploaded.Joints)
            {
                uploaded = (job.Joints, frame.Upload<Matrix4x4>(job.Joints));
                Work.JointMatrices += job.Joints.Length;
            }
            var posed = arena.Address + _arenaUsed[slot];
            _arenaUsed[slot] += ArenaSizeOf(job);
            PushSkin(commands, job, uploaded.Address, posed);
            job.Posed = (frame, posed);
        }
        commands.MemoryBarrier();
        commands.BindPipeline(device.Pipelines.GetCompute("normals.comp"));
        foreach (var job in jobs)
            PushNormals(commands, job, job.Posed!.Value.Vertices);
        commands.MemoryBarrier();
        Work.MeshesPosed = jobs.Count;
        Work.VerticesPosed = jobs.Sum(j => j.Data.VertexCount);
    }

    static void PushSkin(CommandList commands, SkinJob job, ulong joints, ulong posed)
    {
        commands.Push(new SkinPush
        {
            Rest = job.Data.Rest.Address,
            Influences = job.Data.Influences.Address,
            // (a mesh of four a vertex reads no more: the first four's buffer stands in, never read)
            More = (job.Data.More ?? job.Data.Influences).Address,
            Joints = joints,
            Posed = posed,
            Count = (uint)job.Data.VertexCount,
            Eight = job.Data.More is null ? 0u : 1u,
        });
        commands.Dispatch((job.Data.VertexCount + 63) / 64);
    }

    static void PushNormals(CommandList commands, SkinJob job, ulong posed)
    {
        var data = job.Data;
        commands.Push(new NormalsPush { Posed = posed, Fans = data.Fans.Address, Custom = data.Custom.Address, Indices = data.Indices.Address, Count = (uint)data.VertexCount });
        commands.Dispatch((data.VertexCount + 63) / 64);
    }

    /// <summary>
    /// A skinning job's posed vertices, its whole mesh's, as the passes draw them (skin.comp, then normals.comp), read back:
    /// what the tests hold to Blender's posed mesh (Docs/Renderer-3D.md, "GPU skinning, how it's done").
    /// </summary>
    internal Vertex3D[] Posed(SkinJob job)
    {
        var size = (ulong)job.Data.VertexCount * 32;
        using var posed = GpuBuffer.Create(device, size, VkBufferUsageFlags.StorageBufferBit, MemoryKind.Device);
        using var joints = GpuBuffer.CreateWithData<Matrix4x4>(device, job.Joints, VkBufferUsageFlags.StorageBufferBit);
        using var readback = GpuBuffer.Create(device, size, 0, MemoryKind.Readback);
        device.Immediate(commands =>
        {
            commands.BindPipeline(device.Pipelines.GetCompute("skin.comp"));
            PushSkin(commands, job, joints.Address, posed.Address);
            commands.MemoryBarrier();
            commands.BindPipeline(device.Pipelines.GetCompute("normals.comp"));
            PushNormals(commands, job, posed.Address);
            commands.MemoryBarrier();
            commands.CopyBuffer(posed, readback, size);
        });
        var vertices = new Vertex3D[job.Data.VertexCount];
        readback.Read<Vertex3D>(vertices);
        return vertices;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct BlurPush
    {
        public uint Source;
        public int Radius;
        public float Fraction;
        public int Horizontal;
        public Vector2 Size;
        /// <summary>1: the source is the new-style glow's resolved colours, taken as compose.py's 8-bit pixels over black (glow_blur.frag).</summary>
        public int Encode;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ScreenPush
    {
        public uint Scene;
        public uint Wide;
        public uint Core;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct OwnerPush
    {
        public uint Source;
        public int Reach;
        public int Horizontal;
        public uint Pad;
        public Vector2 Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct CompositePush
    {
        public uint Scene;
        public uint Wide;
        public uint Core;
        public uint Owner;
        public uint Surfaces;
        public float Boost;
    }

    readonly Pipeline?[] _pipelines = new Pipeline?[16];

    /// <param name="mirrored">
    /// The model matrix mirrors (a negative determinant), which turns counter-clockwise triangles
    /// clockwise; glTF takes the determinant's sign as the winding order.
    /// </param>
    Pipeline MeshPipeline(Shading shading, bool doubleSided, bool mirrored) =>
        _pipelines[(int)shading * 4 + (doubleSided ? 2 : 0) + (mirrored ? 1 : 0)] ??= device.Pipelines.Get(MeshPipelineDesc(device, shading, doubleSided, mirrored));

    /// <summary>A mesh pipeline as <see cref="MeshPipeline"/> asks for it on a device.</summary>
    internal static GraphicsPipelineDesc MeshPipelineDesc(GpuDevice device, Shading shading, bool doubleSided, bool mirrored) =>
        new()
        {
            VertexShader = "mesh.vert",
            FragmentShader = shading switch
            {
                Shading.Cel => CelShading(device).Shader,
                Shading.Terrain => "terrain.frag",
                Shading.Water => "water.frag",
                _ => "mesh_flat.frag",
            },
            Blend = BlendMode.Opaque,
            ColorFormats = [RenderTarget3D.ColorFormat, RenderTarget3D.SurfaceFormat, RenderTarget3D.SheetFormat],
            DepthFormat = RenderTarget3D.DepthFormat,
            DepthTest = true,
            DepthWrite = true,
            DepthCompare = VkCompareOp.Greater,
            // The projection's Y flip makes up point up in Vulkan's y-down framebuffer, so the picture is
            // upright, not mirrored, and glTF's counter-clockwise front faces stay counter-clockwise.
            Cull = doubleSided ? VkCullModeFlags.None : VkCullModeFlags.BackBit,
            FrontFace = mirrored ? VkFrontFace.Clockwise : VkFrontFace.CounterClockwise,
            Samples = RenderTarget3D.Samples,
            SampleShading = shading == Shading.Cel && CelShading(device).PerSample,
        };

    /// <summary>
    /// The cel-shaded meshes' fragment shader on a device (the user's Q90, the manager's GM2-P52; Docs/Renderer-3D.md, "Cel
    /// shading at each sample"): with sample-rate shading, <c>mesh_cel.frag</c> at each sample, the band a hard step there as each of
    /// Blender's samples has it; without, <c>mesh_cel_pixel.frag</c> once per pixel, the band a ramp over the pixel, as
    /// before Q90. Terrain and water stay once per pixel on every device.
    /// </summary>
    internal static (string Shader, bool PerSample) CelShading(GpuDevice device) =>
        device.SupportsSampleRateShading ? ("mesh_cel.frag", true) : ("mesh_cel_pixel.frag", false);

    readonly Pipeline?[] _instanced = new Pipeline?[8];

    /// <summary>A mesh pipeline for instances: <see cref="MeshPipeline"/>'s, its two stages' instanced forms.</summary>
    Pipeline InstancedPipeline(Shading shading, bool doubleSided, bool mirrored) =>
        _instanced[(shading == Shading.Cel ? 4 : 0) + (doubleSided ? 2 : 0) + (mirrored ? 1 : 0)] ??=
            device.Pipelines.Get(Instanced(MeshPipelineDesc(device, shading, doubleSided, mirrored)));

    /// <summary>The same pipeline drawing instances (mesh_instances.glsl): <c>x_instanced.vert</c> for <c>x.vert</c>, and the fragment stage's where it reads an instance's tone.</summary>
    static GraphicsPipelineDesc Instanced(GraphicsPipelineDesc desc) => desc with
    {
        VertexShader = desc.VertexShader.Replace(".vert", "_instanced.vert"),
        FragmentShader = desc.FragmentShader.StartsWith("mesh_") ? desc.FragmentShader.Replace(".frag", "_instanced.frag") : desc.FragmentShader,
    };

    Pipeline EdgesPipeline => _edges ??= device.Pipelines.Get(new GraphicsPipelineDesc
    {
        VertexShader = "fullscreen.vert",
        FragmentShader = "ink_edges.frag",
        Blend = BlendMode.Opaque,
        ColorFormats = [RenderTarget3D.EdgeFormat],
    });

    Pipeline LinesPipeline => _lines ??= device.Pipelines.Get(new GraphicsPipelineDesc
    {
        VertexShader = "fullscreen.vert",
        FragmentShader = "ink_lines.frag",
        Blend = BlendMode.Alpha,
        ColorFormats = [RenderTarget3D.ColorFormat],
    });

    Pipeline ShadowPipeline => _shadow ??= device.Pipelines.Get(ShadowPipelineDesc);

    Pipeline InstancedShadowPipeline => _instancedShadow ??= device.Pipelines.Get(Instanced(ShadowPipelineDesc));

    static GraphicsPipelineDesc ShadowPipelineDesc => new()
    {
        VertexShader = "mesh.vert",
        FragmentShader = "shadow.frag",
        Blend = BlendMode.Opaque,
        ColorFormats = [],
        DepthFormat = RenderTarget3D.DepthFormat,
        DepthTest = true,
        DepthWrite = true,
        DepthCompare = VkCompareOp.Greater,
        // Both sides cast: open and single-sided meshes block light too.
        Cull = VkCullModeFlags.None,
    };

    Pipeline FeaturePipeline => _feature ??= device.Pipelines.Get(FeaturePipelineDesc);

    Pipeline InstancedFeaturePipeline => _instancedFeature ??= device.Pipelines.Get(Instanced(FeaturePipelineDesc));

    static GraphicsPipelineDesc FeaturePipelineDesc => new()
    {
        VertexShader = "feature.vert",
        FragmentShader = "feature.frag",
        Blend = BlendMode.Opaque,
        ColorFormats = [RenderTarget3D.FeatureFormat],
        DepthFormat = RenderTarget3D.DepthFormat,
        DepthTest = true,
        DepthWrite = true,
        DepthCompare = VkCompareOp.Greater,
    };

    Pipeline? _instancedShadow, _instancedFeature, _instancedGlowSource;

    Pipeline? _feature, _edges, _lines, _shadow, _glowSource, _particle, _particleGlow, _particleOwner, _particleComposite;

    Pipeline ParticlePipeline => _particle ??= device.Pipelines.Get(new GraphicsPipelineDesc
    {
        VertexShader = "particle.vert",
        FragmentShader = "particle.frag",
        Blend = BlendMode.Premultiplied,
        ColorFormats = [RenderTarget3D.ParticleFormat],
        DepthFormat = RenderTarget3D.DepthFormat,
        DepthTest = true,
        DepthCompare = VkCompareOp.Greater,
        Samples = RenderTarget3D.Samples,
    });

    Pipeline ParticleGlowPipeline => _particleGlow ??= device.Pipelines.Get(new GraphicsPipelineDesc
    {
        VertexShader = "particle.vert",
        FragmentShader = "particle_glow.frag",
        Blend = BlendMode.Premultiplied,
        ColorFormats = [VkFormat.R8G8B8A8UNorm],
        DepthFormat = RenderTarget3D.DepthFormat,
        DepthTest = true,
        DepthCompare = VkCompareOp.Greater,
    });

    Pipeline ParticleOwnerPipeline => _particleOwner ??= device.Pipelines.Get(new GraphicsPipelineDesc
    {
        VertexShader = "particle.vert",
        FragmentShader = "particle_owner.frag",
        Blend = BlendMode.Opaque,
        ColorFormats = [RenderTarget3D.SurfaceFormat],
        DepthFormat = RenderTarget3D.DepthFormat,
        DepthTest = true,
        DepthWrite = true,
        DepthCompare = VkCompareOp.Greater,
    });

    Pipeline ParticleCompositePipeline => _particleComposite ??= device.Pipelines.Get(new GraphicsPipelineDesc
    {
        VertexShader = "fullscreen.vert",
        FragmentShader = "particle_composite.frag",
        Blend = BlendMode.Premultiplied,
        ColorFormats = [RenderTarget3D.ColorFormat],
    });

    Pipeline GlowSourcePipeline => _glowSource ??= device.Pipelines.Get(GlowSourcePipelineDesc);

    Pipeline InstancedGlowSourcePipeline => _instancedGlowSource ??= device.Pipelines.Get(Instanced(GlowSourcePipelineDesc));

    static GraphicsPipelineDesc GlowSourcePipelineDesc => new()
    {
        VertexShader = "mesh.vert",
        FragmentShader = "glow.frag",
        Blend = BlendMode.Opaque,
        ColorFormats = [VkFormat.R8G8B8A8UNorm, RenderTarget3D.SurfaceFormat],
        DepthFormat = RenderTarget3D.DepthFormat,
        DepthTest = true,
        DepthWrite = true,
        DepthCompare = VkCompareOp.Greater,
    };

    readonly Pipeline?[] _newStyleGlow = new Pipeline?[8];

    /// <summary>The new-style glow's source (glow_new_style.frag): every surface again at four samples, culled as the 3D pass culls it.</summary>
    Pipeline NewStyleGlowPipeline(bool doubleSided, bool mirrored, bool instanced) => _newStyleGlow[(instanced ? 4 : 0) + (doubleSided ? 2 : 0) + (mirrored ? 1 : 0)] ??=
        device.Pipelines.Get(instanced ? Instanced(NewStyleGlowPipelineDesc(doubleSided, mirrored)) : NewStyleGlowPipelineDesc(doubleSided, mirrored));

    static GraphicsPipelineDesc NewStyleGlowPipelineDesc(bool doubleSided, bool mirrored) => new()
    {
        VertexShader = "mesh.vert",
        FragmentShader = "glow_new_style.frag",
        Blend = BlendMode.Opaque,
        ColorFormats = [RenderTarget3D.ColorFormat],
        DepthFormat = RenderTarget3D.DepthFormat,
        DepthTest = true,
        DepthWrite = true,
        DepthCompare = VkCompareOp.Greater,
        Cull = doubleSided ? VkCullModeFlags.None : VkCullModeFlags.BackBit,
        FrontFace = mirrored ? VkFrontFace.Clockwise : VkFrontFace.CounterClockwise,
        Samples = RenderTarget3D.Samples,
    };

    /// <summary>The tight blur's radius over the wide one's in the new-style glow (step 9's compose.py: r and 0.3 r).</summary>
    internal const float NewStyleGlowTight = 0.3f;

    /// <summary>
    /// The new-style glow's source (Docs/Renderer-3D.md, "New-style glow, how it's made"; GM3-P60, the user's Q28), as Blender's glow pass
    /// for step 9's compose.py has it: every surface drawn again, a new-style model's glowing material in its glow colour
    /// and everything else black, so only what lies in front of a glowing part holds it out (its own model's other parts,
    /// another model, an old-style model or its glow). At four samples a pixel, in the 3D pass's colour and depth images
    /// (free once it has resolved; the depth drawn again as it was, kept for the particles), resolved into the glow's
    /// composite image in linear light, as Blender's film averages its samples. Then blurred wide (the style's
    /// <see cref="CelStyle.NewStyleGlow"/> times the device scale) and tight (0.3 of it), Pillow's GaussianBlur as
    /// compose.py's, from the resolved colours as its 8-bit pixels over black (sRGB-encoded, times their coverage).
    /// </summary>
    void NewStyleGlowSource(Frame frame, RenderTarget3D target, IReadOnlyList<DrawItem> items, SeenItems seen, ulong[] vertices, DrawData[] draws, ulong sceneAddress,
        CelStyle style, float scale, bool keepDepth)
    {
        var commands = frame.Commands;
        var glow = target.Glow;
        commands.BeginRendering(new ColorAttachment(target.Color, LoadAction.Clear, Vector4.Zero, glow.Composite, Store: false),
            new DepthAttachment(target.Depth, LoadAction.Clear, 0f, Store: keepDepth));
        commands.SetViewport(0, 0, target.Width, target.Height);
        commands.SetScissor(0, 0, target.Width, target.Height);
        for (var i = 0; i < items.Count; i++)
        {
            if (!seen.Any(i))
                continue;
            var item = items[i];
            commands.BindPipeline(NewStyleGlowPipeline(item.DoubleSided, item.Model.GetDeterminant() < 0, item.Instances is not null));
            // The glow colour (linear) rides in the shadow tone's place; black for everything that doesn't glow so.
            var draw = frame.Upload<DrawData>([draws[i] with { Shadow = new Vector4(item.NewStyle ? item.Glow : Vector3.Zero, 1) }]);
            seen.Draw(commands, i, item.Mesh, new Push { Vertices = vertices[i], Draw = draw, Scene = sceneAddress });
        }
        commands.EndRendering();
        var size = new Vector2(target.Width, target.Height);
        var blur = FullscreenPipeline("glow_blur.frag", VkFormat.R16G16B16A16SFloat);
        var wide = style.NewStyleGlow * scale;
        foreach (var (sigma, result) in new[] { (wide, glow.Wide), (wide * NewStyleGlowTight, glow.Core) })
        {
            var (whole, fraction) = BoxOf(sigma);
            GpuImage[] chain = [glow.Composite, glow.BlurA, glow.BlurB, glow.BlurA, glow.BlurB, glow.BlurA, result];
            for (var k = 0; k < 6; k++)
            {
                var push = new BlurPush { Source = (uint)chain[k].BindlessIndex, Radius = whole, Fraction = fraction, Horizontal = k < 3 ? 1 : 0, Size = size, Encode = k == 0 ? 1 : 0 };
                commands.Transition(chain[k], VkImageLayout.ShaderReadOnlyOptimal);
                commands.BeginRendering(new ColorAttachment(chain[k + 1], LoadAction.DontCare));
                commands.BindPipeline(blur);
                commands.Push(push);
                commands.Draw(3);
                commands.EndRendering();
            }
        }
    }

    /// <summary>
    /// The new-style glow laid on (Docs/Renderer-3D.md, "New-style glow, how it's made"; step 9's compose.py): the halo, the wide blur
    /// times 0.88 and the tight one times 0.4 in 8-bit sRGB, screened over the view, its lines included (glow_screen.frag).
    /// </summary>
    void NewStyleGlowScreen(Frame frame, RenderTarget3D target)
    {
        var commands = frame.Commands;
        var glow = target.Glow;
        foreach (var image in new[] { glow.Wide, glow.Core, target.Resolved })
            commands.Transition(image, VkImageLayout.ShaderReadOnlyOptimal);
        commands.BeginRendering(new ColorAttachment(glow.Composite, LoadAction.DontCare));
        commands.BindPipeline(FullscreenPipeline("glow_screen.frag", RenderTarget3D.ColorFormat));
        commands.Push(new ScreenPush { Scene = (uint)target.Resolved.BindlessIndex, Wide = (uint)glow.Wide.BindlessIndex, Core = (uint)glow.Core.BindlessIndex });
        commands.Draw(3);
        commands.EndRendering();
        commands.Transition(glow.Composite, VkImageLayout.TransferSrcOptimal);
        commands.Transition(target.Resolved, VkImageLayout.TransferDstOptimal);
        commands.CopyImage(glow.Composite, target.Resolved, 0, 0, target.Width, target.Height);
    }

    Pipeline FullscreenPipeline(string fragment, VkFormat format) => device.Pipelines.Get(new GraphicsPipelineDesc
    {
        VertexShader = "fullscreen.vert",
        FragmentShader = fragment,
        Blend = BlendMode.Opaque,
        ColorFormats = [format],
    });

    /// <summary>
    /// Pillow's GaussianBlur radius as its extended box (BoxBlur.c, after Gwosdek et al.): three
    /// passes of a box of 2·whole + 1 pixels and one more at each end weighted by the fraction.
    /// </summary>
    internal static (int Whole, float Fraction) BoxOf(float sigma)
    {
        var variance = sigma * sigma / 3;
        var length = MathF.Sqrt(12 * variance + 1);
        var whole = (int)MathF.Floor((length - 1) / 2);
        var fraction = (2 * whole + 1) * (whole * (whole + 1) - 3 * variance) / (6 * (variance - (whole + 1) * (whole + 1)));
        return (whole, fraction);
    }

    /// <summary>
    /// The lizardman's glow (Docs/Renderer-3D.md, "Glow"): the glowing parts drawn alone, blurred
    /// wide and tight as compose.py did, and laid over the view behind their models.
    /// </summary>
    void RenderGlow(Frame frame, RenderTarget3D target, IReadOnlyList<DrawItem> items, SeenItems seen, ulong[] vertices, uint[] models, ulong sceneAddress, CelStyle style, float scale,
        (ulong Address, int Count, int Glowing) particles)
    {
        var commands = frame.Commands;
        var glow = target.Glow;
        var size = new Vector2(target.Width, target.Height);
        commands.BeginRendering(
            [new ColorAttachment(glow.Source, LoadAction.Clear, Vector4.Zero), new ColorAttachment(glow.Owner, LoadAction.Clear, Vector4.Zero)],
            new DepthAttachment(glow.Depth, LoadAction.Clear, 0f, Store: particles.Glowing > 0));
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            // New-style models glow by their own rule (NewStyleGlowSource, NewStyleGlowScreen).
            if (item.Glow == Vector3.Zero || item.NewStyle || !seen.Any(i))
                continue;
            commands.BindPipeline(item.Instances is null ? GlowSourcePipeline : InstancedGlowSourcePipeline);
            // The glow colour rides in the shadow tone's place.
            var draw = frame.Upload<DrawData>([new DrawData { Model = item.Model, NormalMatrix = item.Model, Shadow = new Vector4(item.Glow, 1), Surface = models[i] }]);
            seen.Draw(commands, i, item.Mesh, new Push { Vertices = vertices[i], Draw = draw, Scene = sceneAddress });
        }
        commands.EndRendering();
        if (particles.Glowing > 0)
        {
            // Glowing particles (only they are in the list then): their shapes blended into the
            // source, far to near, then their owner records where they cover half a pixel.
            var push = new ParticlePush { Quads = particles.Address, Scene = sceneAddress };
            commands.BeginRendering(new ColorAttachment(glow.Source), new DepthAttachment(glow.Depth, LoadAction.Load, 0f, Store: true));
            commands.BindPipeline(ParticleGlowPipeline);
            commands.Push(push);
            commands.Draw(particles.Glowing * 6);
            commands.EndRendering();
            commands.BeginRendering(new ColorAttachment(glow.Owner), new DepthAttachment(glow.Depth, LoadAction.Load, 0f));
            commands.BindPipeline(ParticleOwnerPipeline);
            commands.Push(push);
            commands.Draw(particles.Glowing * 6);
            commands.EndRendering();
        }

        void Pass(Pipeline pipeline, GpuImage source, GpuImage destination, Action push)
        {
            commands.Transition(source, VkImageLayout.ShaderReadOnlyOptimal);
            commands.BeginRendering(new ColorAttachment(destination, LoadAction.DontCare));
            commands.BindPipeline(pipeline);
            push();
            commands.Draw(3);
            commands.EndRendering();
        }
        var blur = FullscreenPipeline("glow_blur.frag", VkFormat.R16G16B16A16SFloat);
        foreach (var (sigma, result) in new[] { (style.GlowWide * scale, glow.Wide), (style.GlowCore * scale, glow.Core) })
        {
            var (whole, fraction) = BoxOf(sigma);
            GpuImage[] chain = [glow.Source, glow.BlurA, glow.BlurB, glow.BlurA, glow.BlurB, glow.BlurA, result];
            for (var k = 0; k < 6; k++)
            {
                var push = new BlurPush { Source = (uint)chain[k].BindlessIndex, Radius = whole, Fraction = fraction, Horizontal = k < 3 ? 1 : 0, Size = size };
                Pass(blur, chain[k], chain[k + 1], () => commands.Push(push));
            }
        }
        var reach = 3 * (BoxOf(style.GlowWide * scale).Whole + 1) + 1;
        var owner = FullscreenPipeline("glow_owner.frag", RenderTarget3D.SurfaceFormat);
        Pass(owner, glow.Owner, glow.OwnerA, () => commands.Push(new OwnerPush { Source = (uint)glow.Owner.BindlessIndex, Reach = reach, Horizontal = 1, Size = size }));
        Pass(owner, glow.OwnerA, glow.OwnerB, () => commands.Push(new OwnerPush { Source = (uint)glow.OwnerA.BindlessIndex, Reach = reach, Horizontal = 0, Size = size }));
        foreach (var image in new[] { glow.Wide, glow.Core, glow.OwnerB, target.Surface })
            commands.Transition(image, VkImageLayout.ShaderReadOnlyOptimal);
        Pass(FullscreenPipeline("glow_composite.frag", RenderTarget3D.ColorFormat), target.Resolved, glow.Composite, () => commands.Push(new CompositePush
        {
            Scene = (uint)target.Resolved.BindlessIndex,
            Wide = (uint)glow.Wide.BindlessIndex,
            Core = (uint)glow.Core.BindlessIndex,
            Owner = (uint)glow.OwnerB.BindlessIndex,
            Surfaces = (uint)target.Surface.BindlessIndex,
            Boost = style.GlowBoost,
        }));
        commands.Transition(glow.Composite, VkImageLayout.TransferSrcOptimal);
        commands.Transition(target.Resolved, VkImageLayout.TransferDstOptimal);
        commands.CopyImage(glow.Composite, target.Resolved, 0, 0, target.Width, target.Height);
    }

    /// <summary>
    /// The sun's view for the shadow map: orthographic along the light, fitted around the receivers
    /// the camera sees (widened by how far a shadow's soft edge can reach) and deep enough for every
    /// caster. Null when nothing receives shadows in view. It goes by every item, in the camera's view or not, and by all of an
    /// item's instances. <paramref name="inLight"/> takes the bounds of each item that casts or receives in the light's view
    /// (what the maps leave out goes by them).
    /// </summary>
    static (Matrix4x4 View, Matrix4x4 Projection, Vector2 Min, Vector2 Size, float Depth, float Far)? FitShadow(IReadOnlyList<DrawItem> items, Camera camera, float aspect, Vector3 toward, float tanHalfAngle,
        (Vector3 Min, Vector3 Max)[] inLight, InstancedItems? instances = null)
    {
        var up = MathF.Abs(toward.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitZ;
        var view = Matrix4x4.CreateLookAt(Vector3.Zero, -toward, up);
        Vector3 casterMin = new(float.MaxValue), casterMax = new(float.MinValue);
        Vector3 receiverMin = new(float.MaxValue), receiverMax = new(float.MinValue);
        Vector3 worldMin = new(float.MaxValue), worldMax = new(float.MinValue);
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!item.CastsShadow && !item.ReceivesShadows)
                continue;
            var (low, high) = item.Bounds;
            Vector3 lightMin = new(float.MaxValue), lightMax = new(float.MinValue);
            for (var corner = 0; corner < 8; corner++)
            {
                var local = new Vector3((corner & 1) == 0 ? low.X : high.X, (corner & 2) == 0 ? low.Y : high.Y, (corner & 4) == 0 ? low.Z : high.Z);
                // Instances by the box round all of them.
                var world = item.Instances is null ? Vector3.Transform(local, item.Model) : instances!.BoxOf(i).Corner(corner);
                var light = Vector3.Transform(world, view);
                worldMin = Vector3.Min(worldMin, world);
                worldMax = Vector3.Max(worldMax, world);
                (lightMin, lightMax) = (Vector3.Min(lightMin, light), Vector3.Max(lightMax, light));
            }
            inLight[i] = (lightMin, lightMax);
            if (item.CastsShadow)
                (casterMin, casterMax) = (Vector3.Min(casterMin, lightMin), Vector3.Max(casterMax, lightMax));
            if (item.ReceivesShadows)
                (receiverMin, receiverMax) = (Vector3.Min(receiverMin, lightMin), Vector3.Max(receiverMax, lightMax));
        }
        if (receiverMin.X > receiverMax.X)
            return null;
        // The camera's view of the scene's depth: its frustum between the nearest and farthest the
        // scene's bounds reach from it, in the light's view.
        var cameraView = camera.View;
        float nearest = float.MaxValue, farthest = 0;
        for (var corner = 0; corner < 8; corner++)
        {
            var world = new Vector3((corner & 1) == 0 ? worldMin.X : worldMax.X, (corner & 2) == 0 ? worldMin.Y : worldMax.Y, (corner & 4) == 0 ? worldMin.Z : worldMax.Z);
            var depth = -Vector3.Transform(world, cameraView).Z;
            nearest = MathF.Min(nearest, depth);
            farthest = MathF.Max(farthest, depth);
        }
        nearest = MathF.Max(nearest, camera.Near);
        farthest = MathF.Min(farthest, camera.Far);
        Matrix4x4.Invert(cameraView, out var cameraToWorld);
        var tanY = MathF.Tan(camera.VerticalFieldOfView / 2);
        Vector2 seenMin = new(float.MaxValue), seenMax = new(float.MinValue);
        foreach (var depth in new[] { nearest, farthest })
        {
            var half = camera.Projection == Projection.Orthographic
                ? new Vector2(camera.OrthographicHeight / 2 * aspect, camera.OrthographicHeight / 2)
                : new Vector2(tanY * aspect, tanY) * depth;
            for (var corner = 0; corner < 4; corner++)
            {
                var point = new Vector3((corner & 1) == 0 ? -half.X : half.X, (corner & 2) == 0 ? -half.Y : half.Y, -depth);
                var light = Vector3.Transform(Vector3.Transform(point, cameraToWorld), view);
                seenMin = Vector2.Min(seenMin, new Vector2(light.X, light.Y));
                seenMax = Vector2.Max(seenMax, new Vector2(light.X, light.Y));
            }
        }
        // The maps for directions off the sun's centre are sheared by distance times the half angle
        // (distances from the light's view plane through the origin).
        var reach = MathF.Max(MathF.Abs(casterMin.Z), MathF.Max(MathF.Abs(casterMax.Z), MathF.Max(MathF.Abs(receiverMin.Z), MathF.Abs(receiverMax.Z)))) * tanHalfAngle;
        var min = Vector2.Max(seenMin, new Vector2(receiverMin.X, receiverMin.Y)) - new Vector2(reach);
        var max = Vector2.Min(seenMax, new Vector2(receiverMax.X, receiverMax.Y)) + new Vector2(reach);
        if (min.X >= max.X || min.Y >= max.Y)
            return null;
        // Light-view depth: the light looks down −Z; distances from the casters nearest it to the farthest receiver.
        float near = -MathF.Max(casterMax.Z, receiverMax.Z), far = -MathF.Min(casterMin.Z, receiverMin.Z);
        near -= 0.01f * (far - near) + 1e-3f;
        far += 0.01f * (far - near) + 1e-3f;
        var size = max - min;
        // Reversed depth, as the camera's: 1 nearest the light; Y flipped for Vulkan.
        var projection = new Matrix4x4(
            2 / size.X, 0, 0, 0,
            0, -2 / size.Y, 0, 0,
            0, 0, 1 / (far - near), 0,
            -(max.X + min.X) / size.X, (max.Y + min.Y) / size.Y, far / (far - near), 1);
        return (view, projection, min, size, far - near, far);
    }

    /// <summary>
    /// What a shadow map draws in one call: a run of a mesh's triangles from its (posed) vertices, by its draw data's address,
    /// with its bounds in the light's view.
    /// </summary>
    readonly record struct Cast(GpuBuffer Indices, int FirstIndex, int IndexCount, ulong Vertices, ulong Draw, Vector3 Min, Vector3 Max)
    {
        /// <summary>The (first) item it draws; and what its instances cast, or null when it has none.</summary>
        public int Item { get; init; }
        public InstancedItems.Casts? Instances { get; init; }
    }

    /// <summary>
    /// The items at <paramref name="casters"/> as the shadow maps draw them: a shadow doesn't tell materials apart, so the
    /// primitives of one mesh, which lie one after another in its buffers, are one draw where they are drawn together.
    /// </summary>
    static List<Cast> CastsOf(Frame frame, IReadOnlyList<DrawItem> items, ulong[] vertices, IEnumerable<int> casters, (Vector3 Min, Vector3 Max)[]? inLight,
        InstancedItems? instances, Func<int, InstancedItems.Casts> castsOf)
    {
        var casts = new List<Cast>();
        var model = default(Matrix4x4);
        foreach (var i in casters)
        {
            var (item, mesh) = (items[i], items[i].Mesh);
            var (min, max) = inLight?[i] ?? default;
            // The same vertices (so the same mesh in the same pose), and the triangles that follow.
            if (casts.Count > 0 && casts[^1] is var last && last.Vertices == vertices[i] && last.FirstIndex + last.IndexCount == mesh.FirstIndex && model == item.Model
                && (item.Instances is null ? last.Instances is null : last.Instances is not null && instances!.Alike(last.Item, i)))
            {
                casts[^1] = last with { IndexCount = last.IndexCount + mesh.IndexCount, Min = Vector3.Min(last.Min, min), Max = Vector3.Max(last.Max, max) };
                continue;
            }
            model = item.Model;
            casts.Add(new Cast(mesh.Indices, mesh.FirstIndex, mesh.IndexCount, vertices[i], frame.Upload<DrawData>([new DrawData { Model = model, NormalMatrix = model }]), min, max)
            {
                Item = i, Instances = item.Instances is null ? null : castsOf(i),
            });
        }
        return casts;
    }

    static void DrawCast(CommandList commands, in Cast cast, ulong scene, ref int draws, ref int triangles)
    {
        commands.BindIndexBuffer(cast.Indices);
        commands.Push(new Push { Vertices = cast.Vertices, Draw = cast.Draw, Scene = scene });
        commands.DrawIndexed(cast.IndexCount, firstIndex: cast.FirstIndex);
        draws++;
        triangles += cast.IndexCount / 3;
    }

    /// <summary>The casts with instances into one map (the instanced pipeline bound): those that fall into every map, then those of this one.</summary>
    static void DrawInstancedCasts(CommandList commands, List<Cast> casts, InstancedItems instances, int map, ulong scene, ref int draws, ref int triangles, ref int count)
    {
        foreach (var cast in casts)
        {
            for (var part = 0; part < 2; part++)
            {
                if ((part == 0 ? cast.Instances?.Everywhere : cast.Instances?.Beside?[map]) is not { Count: > 0 } list)
                    continue;
                commands.BindIndexBuffer(cast.Indices);
                commands.Push(new InstancedPush
                {
                    Mesh = new Push { Vertices = cast.Vertices, Draw = cast.Draw, Scene = scene }, Instances = instances.DataOf(cast.Item), List = list.Address,
                });
                commands.DrawIndexed(cast.IndexCount, list.Count, cast.FirstIndex);
                draws++;
                triangles += cast.IndexCount / 3 * list.Count;
                count += list.Count;
            }
        }
    }

    /// <summary>
    /// What the camera sees of the items (Docs/Renderer-3D.md, "What a view leaves out"), for every pass that draws them for
    /// the picture: an item by its bounds, instances by their buckets'.
    /// </summary>
    sealed class SeenItems
    {
        readonly InstancedItems? _instances;
        readonly bool[] _seen;
        readonly InstancedItems.List[] _lists;

        public SeenItems(IReadOnlyList<DrawItem> items, InstancedItems? instances, ViewVolume? view)
        {
            _instances = instances;
            _seen = new bool[items.Count];
            _lists = instances is null ? [] : new InstancedItems.List[items.Count];
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Instances is not null)
                {
                    _lists[i] = view is { } seen ? instances!.Seen(i, seen) : instances!.Everything(i);
                    _seen[i] = _lists[i].Count > 0;
                }
                else
                {
                    var (min, max) = items[i].Bounds;
                    _seen[i] = view is not { } round || round.Through(items[i].Model).Holds(new Box(min, max)) != Within.None;
                }
            }
        }

        /// <summary>Whether anything of an item can show.</summary>
        public bool Any(int item) => _seen[item];

        /// <summary>An item's instances that can show; 1 for an item without.</summary>
        public int Count(int item) => _lists.Length > 0 && _instances!.Has(item) ? _lists[item].Count : 1;

        /// <summary>What an item's instances are and which are seen, by address; null: it has none.</summary>
        public (ulong Instances, ulong List)? Of(int item) => _lists.Length > 0 && _instances!.Has(item) ? (_instances.DataOf(item), _lists[item].Address) : null;

        /// <summary>Draws an item's mesh, or its instances that are seen, with the pipeline bound for it.</summary>
        public void Draw(CommandList commands, int item, Mesh mesh, in Push push)
        {
            commands.BindIndexBuffer(mesh.Indices);
            if (Of(item) is { } instances)
                commands.Push(new InstancedPush { Mesh = push, Instances = instances.Instances, List = instances.List });
            else
                commands.Push(push);
            commands.DrawIndexed(mesh.IndexCount, Count(item), mesh.FirstIndex);
        }
    }

    /// <summary>
    /// Whether a caster can fall into the map from the sun's point <paramref name="u"/> (its offset from the centre, as a
    /// tangent), which covers <paramref name="low"/> to <paramref name="high"/> of the light's view: its bounds there, moved
    /// as the map's shear moves their nearest and their farthest side.
    /// </summary>
    static bool Reaches(Vector3 castMin, Vector3 castMax, Vector2 u, Vector2 low, Vector2 high)
    {
        Vector2 near = u * castMax.Z, far = u * castMin.Z;
        var min = new Vector2(castMin.X, castMin.Y) - Vector2.Max(near, far);
        var max = new Vector2(castMax.X, castMax.Y) - Vector2.Min(near, far);
        return min.X <= high.X && max.X >= low.X && min.Y <= high.Y && max.Y >= low.Y;
    }

    /// <summary>
    /// The sun's view for the own shadow map (Docs/Renderer-3D.md, "Own shadows"; O2, step 6b): orthographic along the
    /// light from the sun's centre, fitted around the items that receive their own shadows and the casters of their groups
    /// (an item without a group is a model of its own), deep enough for all of them; reversed depth, as the camera's. The
    /// casters' indices, and a texel's size in world units. Null when nothing receives its own shadows.
    /// </summary>
    static (Matrix4x4 View, Matrix4x4 ViewProjection, float Texel, List<int> Casters)? FitOwnShadow(IReadOnlyList<DrawItem> items, Vector3 toward,
        InstancedItems? instances = null)
    {
        var groups = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var receivers = false;
        foreach (var item in items)
            if (item.OwnShadows)
            {
                receivers = true;
                groups.Add(item.Group ?? item);
            }
        if (!receivers)
            return null;
        var up = MathF.Abs(toward.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitZ;
        var view = Matrix4x4.CreateLookAt(Vector3.Zero, -toward, up);
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        var casters = new List<int>();
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!groups.Contains(item.Group ?? item) || !item.CastsShadow && !item.OwnShadows)
                continue;
            if (item.CastsShadow)
                casters.Add(i);
            var (low, high) = item.Bounds;
            for (var corner = 0; corner < 8; corner++)
            {
                var local = new Vector3((corner & 1) == 0 ? low.X : high.X, (corner & 2) == 0 ? low.Y : high.Y, (corner & 4) == 0 ? low.Z : high.Z);
                var light = Vector3.Transform(item.Instances is null ? Vector3.Transform(local, item.Model) : instances!.BoxOf(i).Corner(corner), view);
                (min, max) = (Vector3.Min(min, light), Vector3.Max(max, light));
            }
        }
        // A texel's margin round the sides, a hundredth of the depth (and a millimetre) before and behind.
        var size = new Vector2(max.X - min.X, max.Y - min.Y);
        var margin = MathF.Max(size.X, size.Y) / RenderTarget3D.OwnShadowSize;
        float near = -max.Z, far = -min.Z;
        near -= 0.01f * (far - near) + 1e-3f;
        far += 0.01f * (far - near) + 1e-3f;
        Vector2 low2 = new Vector2(min.X, min.Y) - new Vector2(margin), high2 = new Vector2(max.X, max.Y) + new Vector2(margin);
        var extent = high2 - low2;
        var projection = new Matrix4x4(
            2 / extent.X, 0, 0, 0,
            0, -2 / extent.Y, 0, 0,
            0, 0, 1 / (far - near), 0,
            -(high2.X + low2.X) / extent.X, (high2.Y + low2.Y) / extent.Y, far / (far - near), 1);
        return (view, view * projection, MathF.Max(extent.X, extent.Y) / RenderTarget3D.OwnShadowSize, casters);
    }

    /// <summary>The finest shadow texel Blender's sun gives a new-style scene (the study's resolution limit, 0.25 mm; render_scenes.py, add_sun).</summary>
    internal const float BlenderShadowResolution = 0.00025f;

    /// <summary>
    /// Blender's shadow texel radius for the sun, the own shadows' offset (mesh_lighting.glsl, ownVisibility): x per metre
    /// from the camera, y the least. EEVEE (eevee_shadow_tracing.bsl.hh, shadow_texel_radius_at_position; eevee_shadow.cc,
    /// the clip-maps and cascades) gives a texel √2 / 8192 of its tile-map's scale. Seen in perspective the scale is twice
    /// the point's distance from the camera, at least 2^(log₂(8192 × the resolution limit) − 1) and 2^max(0, ⌊log₂ near⌋);
    /// seen in orthographic one scale for the view, 2^⌈log₂ max(2 d / 16, the view's diagonal, ½) + ½⌉, d the stretch from
    /// the near plane to the far one across the sun's direction.
    /// </summary>
    internal static Vector2 BlenderShadowRadius(Camera camera, float aspect, Vector3 toward)
    {
        const float texel = 1.41421356f / 8192;
        if (camera.Projection == Projection.Perspective)
        {
            var least = MathF.Max(MathF.Pow(2, MathF.Log2(8192 * BlenderShadowResolution) - 1), MathF.Pow(2, MathF.Max(0, MathF.Floor(MathF.Log2(camera.Near)))));
            return new Vector2(2 * texel, least * texel);
        }
        var forward = Vector3.Normalize(camera.Target - camera.Position);
        var across = Vector3.Cross(forward, Vector3.Normalize(toward)).Length() * (camera.Far - camera.Near);
        var diagonal = camera.OrthographicHeight * MathF.Sqrt(1 + aspect * aspect);
        var level = MathF.Ceiling(MathF.Log2(MathF.Max(MathF.Max(2 * across / 16, diagonal), 0.5f)) + 0.5f);
        return new Vector2(0, MathF.Pow(2, level) * texel);
    }

    /// <summary>
    /// Clears the target to <paramref name="background"/> (linear, premultiplied; alpha 0 leaves it
    /// transparent), draws the items seen by <paramref name="camera"/> under <paramref name="sun"/>,
    /// resolves, draws the ink lines of the items that have them at <paramref name="scale"/> (the
    /// device scale) times the style's widths, then the particles. Returns what each model id in the
    /// surface records stands for: an item's group, or the item itself when it has none.
    /// </summary>
    public object?[] Render(Frame frame, RenderTarget3D target, Camera camera, IReadOnlyList<DrawItem> items, Vector4 background, SunLight sun, CelStyle? style = null, float scale = 1,
        float time = 0, IReadOnlyList<Particle>? particles = null)
    {
        style ??= CelStyle.Default;
        Work = new RenderWork();
        var commands = frame.Commands;
        // Particles in front of the camera, far to near; the glowing ones also on their own.
        var quads = InkCoverageOnly || particles is null ? [] : particles.Select(p => ParticleQuad.Of(p, camera, target.Height, scale))
            .Where(q => q.Opacity > 0 && q.Depth > camera.Near).OrderByDescending(q => q.Depth).ToArray();
        ParticleData Data(ParticleQuad q) => new()
        {
            Centre = q.Centre, Pixel = q.Pixel, AxisU = q.AxisU, HalfU = q.HalfU, AxisV = q.AxisV, HalfV = q.HalfV, Color = q.Color,
            Shape = (uint)q.Shape, P0 = q.P0, P1 = q.P1, Outline = q.Outline, Opacity = q.Opacity, Depth = q.Depth, Glow = q.Glow ? 1u : 0,
        };
        var glowingQuads = quads.Where(q => q.Glow).ToArray();
        var particleAddress = quads.Length > 0 ? frame.Upload<ParticleData>(quads.Select(Data).ToArray()) : 0;
        var glowingAddress = glowingQuads.Length > 0 ? frame.Upload<ParticleData>(glowingQuads.Select(Data).ToArray()) : 0;
        var vertices = Skin(frame, items);
        var instances = InstancedItems.Of(frame, items);
        var aspect = (float)target.Width / target.Height;
        var orthographic = camera.Projection == Projection.Orthographic;
        var direction = sun.Direction.LengthSquared() > 0 ? Vector3.Normalize(sun.Direction) : Vector3.Zero;
        var tanHalfAngle = MathF.Tan(sun.Angle / 2 * MathF.PI / 180);
        var scene = new SceneData
        {
            ViewProjection = camera.ViewProjection(aspect),
            View = camera.View,
            Sun = new Vector4(direction, sun.Strength / MathF.PI),
            Band = style.BandEdge,
            Orthographic = orthographic ? 1u : 0u,
            ShadowMap = uint.MaxValue,
            Ink = Colors.ToLinear(style.Ink),
            Viewport = new Vector2(target.Width, target.Height),
            // Lines run at the hatch angle (clockwise from the right, Y down); their normal is a quarter turn on.
            HatchNormal = new Vector2(-MathF.Sin(style.HatchAngle * MathF.PI / 180), MathF.Cos(style.HatchAngle * MathF.PI / 180)),
            HatchSpacing = style.HatchSpacing * scale,
            HatchWidth = style.HatchWidth * scale,
            HatchInk = style.HatchInk,
            Time = time,
            OwnShadowMap = uint.MaxValue,
        };
        if (direction != Vector3.Zero && sun.Strength > 0 && FitOwnShadow(items, direction, instances) is { } own)
        {
            // The models that receive their own shadows (Docs/Renderer-3D.md, "Own shadows"): their groups' casters seen
            // from the sun's centre into one sharp map.
            commands.BeginRendering([], new DepthAttachment(target.OwnShadowMap, LoadAction.Clear, 0f));
            commands.BindPipeline(ShadowPipeline);
            commands.SetViewport(0, 0, RenderTarget3D.OwnShadowSize, RenderTarget3D.OwnShadowSize);
            commands.SetScissor(0, 0, RenderTarget3D.OwnShadowSize, RenderTarget3D.OwnShadowSize);
            var ownAddress = frame.Upload<SceneData>([scene with { ViewProjection = own.ViewProjection, View = own.View }]);
            var casts = CastsOf(frame, items, vertices, own.Casters, null, instances, i => new InstancedItems.Casts(instances!.Everything(i), null));
            foreach (var cast in casts)
                if (cast.Instances is null)
                    DrawCast(commands, cast, ownAddress, ref Work.OwnMapDraws, ref Work.OwnMapTriangles);
            if (instances is not null)
            {
                commands.BindPipeline(InstancedShadowPipeline);
                DrawInstancedCasts(commands, casts, instances, 0, ownAddress, ref Work.OwnMapDraws, ref Work.OwnMapTriangles, ref Work.OwnMapInstances);
            }
            commands.EndRendering();
            commands.Transition(target.OwnShadowMap, VkImageLayout.ShaderReadOnlyOptimal);
            scene.OwnLightViewProjection = own.ViewProjection;
            scene.OwnShadowMap = (uint)target.OwnShadowMap.BindlessIndex;
            scene.OwnShadowTexel = own.Texel;
            scene.OwnShadowRadius = BlenderShadowRadius(camera, aspect, direction);
        }
        var inLight = new (Vector3 Min, Vector3 Max)[items.Count];
        if (direction != Vector3.Zero && sun.Strength > 0 && FitShadow(items, camera, aspect, direction, tanHalfAngle, inLight, instances) is { } fit)
        {
            var lightViewProjection = fit.View * fit.Projection;
            commands.BeginRendering([], new DepthAttachment(target.ShadowMap, LoadAction.Clear, 0f));
            commands.BindPipeline(ShadowPipeline);
            // What the maps cover, and a texel round it for what a caster's place rounds to.
            var margin = fit.Size / RenderTarget3D.ShadowSize;
            Vector2 low = fit.Min - margin, high = fit.Min + fit.Size + margin;
            var casts = CastsOf(frame, items, vertices, Enumerable.Range(0, items.Count).Where(i => items[i].CastsShadow), inLight, instances, i => EveryCasterInEveryMap
                ? new InstancedItems.Casts(instances!.Everything(i), null)
                : instances!.CastsOf(i, fit.View, new ShadowArea(low, high, tanHalfAngle), SunDisc.Length, (box, map) => Reaches(box.Min, box.Max, SunDisc[map] * tanHalfAngle, low, high)));
            for (var tile = 0; tile < SunDisc.Length; tile++)
            {
                // Seen from a point of the sun's disc, the scene shifts by its distance times the
                // offset: a shear of the centre's view (x' = x − u·tan·z, z running from the light).
                var u = SunDisc[tile] * tanHalfAngle;
                var shear = Matrix4x4.Identity;
                shear.M31 = -u.X;
                shear.M32 = -u.Y;
                var shadowAddress = frame.Upload<SceneData>([scene with { ViewProjection = fit.View * shear * fit.Projection, View = fit.View }]);
                int x = tile % RenderTarget3D.ShadowTiles * RenderTarget3D.ShadowSize, y = tile / RenderTarget3D.ShadowTiles * RenderTarget3D.ShadowSize;
                commands.SetViewport(x, y, RenderTarget3D.ShadowSize, RenderTarget3D.ShadowSize);
                commands.SetScissor(x, y, RenderTarget3D.ShadowSize, RenderTarget3D.ShadowSize);
                if (instances is not null)
                    commands.BindPipeline(ShadowPipeline);
                foreach (var cast in casts)
                    if (cast.Instances is null && (EveryCasterInEveryMap || Reaches(cast.Min, cast.Max, u, low, high)))
                        DrawCast(commands, cast, shadowAddress, ref Work.MapDraws[tile], ref Work.MapTriangles[tile]);
                if (instances is not null)
                {
                    commands.BindPipeline(InstancedShadowPipeline);
                    DrawInstancedCasts(commands, casts, instances, tile, shadowAddress, ref Work.MapDraws[tile], ref Work.MapTriangles[tile], ref Work.MapInstances[tile]);
                }
            }
            commands.EndRendering();
            commands.Transition(target.ShadowMap, VkImageLayout.ShaderReadOnlyOptimal);
            scene.LightViewProjection = lightViewProjection;
            // Shadow-map units per world unit: across, up (V runs down) and toward the light; the
            // sun's half angle as a tangent.
            scene.ShadowScale = new Vector4(1 / fit.Size.X, -1 / fit.Size.Y, 1 / fit.Depth, tanHalfAngle);
            scene.ShadowMap = (uint)target.ShadowMap.BindlessIndex;
            scene.ShadowTexel = MathF.Max(fit.Size.X, fit.Size.Y) / RenderTarget3D.ShadowSize;
            scene.ShadowFar = fit.Far;
        }
        var sceneAddress = frame.Upload<SceneData>([scene]);
        commands.BeginRendering(
            [
                new ColorAttachment(target.Color, LoadAction.Clear, background, target.Resolved, Store: false),
                new ColorAttachment(target.Surface, LoadAction.Clear, Vector4.Zero, target.KeepRecords ? target.Records : null),
                new ColorAttachment(target.Sheets, LoadAction.Clear, Vector4.Zero),
            ],
            new DepthAttachment(target.Depth, LoadAction.Clear, 0f, Store: quads.Length > 0));
        commands.SetViewport(0, 0, target.Width, target.Height);
        commands.SetScissor(0, 0, target.Width, target.Height);
        // Model ids for the surface records, by group; past the 10 bits they repeat.
        var groups = new Dictionary<object, uint>(ReferenceEqualityComparer.Instance);
        uint next = 0;
        uint NewModel() => next++ % MaxModels + 1;
        var models = items.Select(item => item.Group is null ? NewModel() : groups.TryGetValue(item.Group, out var known) ? known : groups[item.Group] = NewModel()).ToArray();
        var owners = new object?[MaxModels + 1];
        for (var index = 0; index < items.Count; index++)
            owners[models[index]] ??= items[index].Group ?? items[index];
        // Each mesh drawn (its model, its mesh and its node: the primitives of one mesh share it) a number of its own; with
        // a vertex's island it makes the sample's sheet (mesh.vert). An instance's is the item's and the ones after it, one for
        // each of the batch (mesh_instances.glsl), past all the items' own.
        var meshes = new Dictionary<(uint, SurfaceIslands, int, InstanceBatch?), uint>();
        var sheets = new uint[items.Count];
        var free = (uint)items.Count;
        uint NewSheets(int index, InstanceBatch? batch) => batch is null ? (uint)index : (free += (uint)batch.Count) - (uint)batch.Count;
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            sheets[index] = item.Islands is { } islands
                ? meshes.TryGetValue((models[index], islands, item.Part, item.Instances), out var known) ? known
                    : meshes[(models[index], islands, item.Part, item.Instances)] = NewSheets(index, item.Instances)
                : NewSheets(index, item.Instances);
        }
        // What of it all the camera can see; the rest is left out of the passes below, not of the numbers above.
        var seen = new SeenItems(items, instances, EverythingInView ? null : ViewVolume.Of(scene.ViewProjection, target.Width, target.Height));
        var ink = false;
        var drawAddresses = new ulong[items.Count];
        var drawData = new DrawData[items.Count];
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var model = models[index];
            ink |= item.Ink;
            if (!seen.Any(index))
                continue;
            var mirrored = item.Model.GetDeterminant() < 0;
            commands.BindPipeline(item.Instances is null ? MeshPipeline(item.Shading, item.DoubleSided, mirrored) : InstancedPipeline(item.Shading, item.DoubleSided, mirrored));
            var normalMatrix = Matrix4x4.Invert(item.Model, out var inverse) ? Matrix4x4.Transpose(inverse) : item.Model;
            var draw = frame.Upload<DrawData>([drawData[index] = new DrawData
            {
                Model = item.Model,
                NormalMatrix = normalMatrix,
                Color = item.Color,
                Shadow = item.Shadow,
                Surface = model | ((uint)item.Part & 255) << 10 | (item.Ink ? 1u << 18 : 0) | (item.NewStyle ? SurfaceNewStyle : 0),
                ReceivesShadows = item.ReceivesShadows ? 1u : 0,
                Anchor = item.Anchor,
                Hatch = item.Hatch ? 1u : 0,
                Extra = item.Terrain is { } terrain ? UploadTerrain(frame, terrain) : 0,
                Islands = item.Islands?.Buffer.Address ?? 0,
                Sheet = sheets[index],
                Band = item.Band ?? style.BandEdge,
                Shine = item.Shine?.Color ?? Vector4.Zero,
                ShineRoughness = item.Shine?.Roughness ?? 0,
                ShineThreshold = item.Shine?.Threshold ?? 0,
                Flags = (item.Shine is null ? 0 : FlagShine) | (item.OwnShadows ? FlagOwnShadows : 0) | (item.NewStyle ? FlagNewStyle : 0),
            }]);
            drawAddresses[index] = draw;
            seen.Draw(commands, index, item.Mesh, new Push { Vertices = vertices[index], Draw = draw, Scene = sceneAddress });
            Work.ViewDraws++;
            Work.ViewTriangles += item.Mesh.IndexCount / 3 * seen.Count(index);
            Work.ViewInstances += item.Instances is null ? 0 : seen.Count(index);
        }
        commands.EndRendering();

        if (!InkCoverageOnly && (items.Any(i => i.Glow != Vector3.Zero && !i.NewStyle) || glowingQuads.Length > 0))
            RenderGlow(frame, target, items, seen, vertices, models, sceneAddress, style, scale, (glowingAddress, quads.Length, glowingQuads.Length));
        // The new-style glow (GM3-P60, the user's Q28): its source now, while the 3D pass's images are free; screened over
        // the view once the lines are drawn.
        var newStyleGlow = !InkCoverageOnly && items.Any(i => i.Glow != Vector3.Zero && i.NewStyle);
        if (newStyleGlow)
            NewStyleGlowSource(frame, target, items, seen, vertices, drawData, sceneAddress, style, scale, quads.Length > 0);

        var outline = style.OutlineWidth * scale;
        var inner = style.InnerWidth * scale;
        if (InkCoverageOnly)
        {
            commands.BeginRendering(new ColorAttachment(target.Resolved, LoadAction.Clear, new Vector4(0, 0, 0, 1)));
            commands.EndRendering();
        }
        if (ink && (outline > 0 || inner > 0))
            RenderInk(frame, target, camera, items, seen, vertices, drawAddresses, sceneAddress, style, outline, inner);
        if (newStyleGlow)
            NewStyleGlowScreen(frame, target);
        if (quads.Length == 0)
            return owners;
        // The particles over everything, ink lines included: blended into their own layer against the
        // scene's depth, resolved, and laid over the view.
        var (layer, resolved) = target.Particles;
        commands.BeginRendering(new ColorAttachment(layer, LoadAction.Clear, Vector4.Zero, resolved, Store: false),
            new DepthAttachment(target.Depth, LoadAction.Load, 0f));
        commands.SetViewport(0, 0, target.Width, target.Height);
        commands.SetScissor(0, 0, target.Width, target.Height);
        commands.BindPipeline(ParticlePipeline);
        commands.Push(new ParticlePush { Quads = particleAddress, Scene = sceneAddress });
        commands.Draw(quads.Length * 6);
        commands.EndRendering();
        commands.Transition(resolved, VkImageLayout.ShaderReadOnlyOptimal);
        commands.BeginRendering(new ColorAttachment(target.Resolved));
        commands.BindPipeline(ParticleCompositePipeline);
        commands.Push((uint)resolved.BindlessIndex);
        commands.Draw(3);
        commands.EndRendering();
        return owners;
    }

    /// <summary>The ink lines (Docs/Renderer-3D.md, "Ink lines"): feature edges, the edges pass, the lines over the view.</summary>
    void RenderInk(Frame frame, RenderTarget3D target, Camera camera, IReadOnlyList<DrawItem> items, SeenItems seen, ulong[] vertices, ulong[] drawAddresses, ulong sceneAddress,
        CelStyle style, float outline, float inner)
    {
        var commands = frame.Commands;
        var aspect = (float)target.Width / target.Height;
        var orthographic = camera.Projection == Projection.Orthographic;
        // Feature edges: the meshes' creases, open edges and silhouettes, each pixel near one recording its nearest point.
        var creaseCos = MathF.Cos((180 - style.CreaseAngle) * MathF.PI / 180);
        commands.BeginRendering(new ColorAttachment(target.Features, LoadAction.Clear, Vector4.Zero), new DepthAttachment(target.FeatureDepth, LoadAction.Clear, 0f));
        for (var index = 0; index < items.Count; index++)
            if (items[index] is { Ink: true, Features: { } features } && seen.Any(index))
            {
                var push = new FeaturePush { Vertices = vertices[index], Edges = features.Buffer.Address, Draw = drawAddresses[index], Scene = sceneAddress, CreaseCos = creaseCos };
                if (seen.Of(index) is { } instances)
                {
                    commands.BindPipeline(InstancedFeaturePipeline);
                    commands.Push(new InstancedFeaturePush { Edges = push, Instances = instances.Instances, List = instances.List });
                }
                else
                {
                    commands.BindPipeline(FeaturePipeline);
                    commands.Push(push);
                }
                commands.Draw(features.Count * 6, seen.Count(index));
                Work.FeatureDraws++;
            }
        commands.EndRendering();
        commands.Transition(target.Features, VkImageLayout.ShaderReadOnlyOptimal);
        var tanY = MathF.Tan(camera.VerticalFieldOfView / 2);
        var halfExtent = orthographic ? new Vector2(camera.OrthographicHeight / 2 * aspect, camera.OrthographicHeight / 2) : new Vector2(tanY * aspect, tanY);
        commands.Transition(target.Surface, VkImageLayout.ShaderReadOnlyOptimal);
        commands.Transition(target.Sheets, VkImageLayout.ShaderReadOnlyOptimal);
        commands.BeginRendering(new ColorAttachment(target.Edges, LoadAction.DontCare));
        commands.BindPipeline(EdgesPipeline);
        commands.Push(new EdgesPush
        {
            Surfaces = (uint)target.Surface.BindlessIndex,
            Orthographic = orthographic ? 1u : 0u,
            Size = new Vector2(target.Width, target.Height),
            HalfExtent = halfExtent,
            // Faces meeting at less than the crease angle: their normals are more than 180° minus it apart.
            CreaseCos = creaseCos,
            Features = (uint)target.Features.BindlessIndex,
            Sheets = (uint)target.Sheets.BindlessIndex,
        });
        commands.Draw(3);
        commands.EndRendering();
        commands.Transition(target.Edges, VkImageLayout.ShaderReadOnlyOptimal);
        commands.BeginRendering(new ColorAttachment(target.Resolved));
        commands.BindPipeline(LinesPipeline);
        commands.Push(new LinesPush
        {
            Edges = (uint)target.Edges.BindlessIndex,
            Reach = (int)MathF.Ceiling(MathF.Max(outline, inner) / 2 + 0.5f),
            Size = new Vector2(target.Width, target.Height),
            OutlineHalf = outline / 2,
            InnerHalf = inner / 2,
            Ink = InkCoverageOnly ? Vector4.One : Colors.ToLinear(style.Ink),
            NewStyleInk = InkCoverageOnly ? Vector4.One : Colors.ToLinear(style.NewStyleInk),
        });
        commands.Draw(3);
        commands.EndRendering();
    }
}

/// <summary>sRGB colours (as palettes and pickers give them) and the linear values shaders work with.</summary>
public static class Colors
{
    public static float ToLinear(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);

    public static Vector4 ToLinear(Vector4 c) => new(ToLinear(c.X), ToLinear(c.Y), ToLinear(c.Z), c.W);

    public static float ToSrgb(float c) => c <= 0.0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1 / 2.4f) - 0.055f;

    public static Vector4 ToSrgb(Vector4 c) => new(ToSrgb(c.X), ToSrgb(c.Y), ToSrgb(c.Z), c.W);

    /// <summary>"#rrggbb" to a linear colour (alpha 1), as shaders and <see cref="DrawItem"/> take it.</summary>
    public static Vector4 LinearFromHex(string hex) => ToLinear(FromHex(hex));

    /// <summary>"#rrggbb" to an sRGB colour (alpha 1).</summary>
    public static Vector4 FromHex(string hex)
    {
        var value = Convert.ToUInt32(hex.TrimStart('#'), 16);
        return new Vector4(((value >> 16) & 255) / 255f, ((value >> 8) & 255) / 255f, (value & 255) / 255f, 1);
    }
}
