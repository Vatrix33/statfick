using System.Numerics;
using Statventure.Animation;
using Statventure.Core;
using Statventure.Game.Data.Looks;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Render3D;

namespace Statventure.Game.Figures;

// The item pictures (GM3 step 14; GM3-2, Q6–Q8, GM3-P19, GM3-P20; Docs/Game/Arms.md, "The item pictures"): what a picture
// shows, each kind's pose, camera and light, the scene they make for a picture's size; the stills (the engine's shared
// renderer, StillPictures) and the details' live view (ItemPictureViews.cs). Step 20 makes a GameItem's ItemPicture
// from step 18's tables and shows it through IItemViews.

/// <summary>The kinds of item picture, each with a pose and motion of its own (GM3-P20): every item of a kind reads the same way.</summary>
public enum ItemPictureKind
{
    /// <summary>A weapon (a blade, an axe, a blunt or a spear's head, the club, a staff or a wand, a natural weapon): its length diagonal in a still, lying along the details' long box.</summary>
    Weapon,

    /// <summary>A bow or a crossbow: diagonal in a still, upright in the details' box (the old drawings' bow, 150 tall).</summary>
    Bow,

    /// <summary>A shield: its face toward the viewer, turned three-quarter in a still.</summary>
    Shield,

    /// <summary>An armour piece: its garments as fitted to the mannequin, alone in a still, worn by the mannequin in the details (Q8).</summary>
    Armour,

    /// <summary>An artifact, a key item or a rune: upright, its face toward the viewer.</summary>
    Goods,

    /// <summary>What a town sells (<see cref="ThingLooks"/>): from its front in both (GM6-83), seen from as far above as it wants (<see cref="ItemPicture.FromAbove"/>), rocking about its own upright.</summary>
    Thing,
}

/// <summary>The two sizes of picture: the rows', the catalogue's and the doll's still (Q6, Q7), and the details' large one, turning (Q7).</summary>
public enum ItemPictureSize
{
    Small,
    Large,
}

/// <summary>
/// What an item's picture shows (GM3 step 14; Docs/Game/Arms.md, "What a picture shows"): a rigid item (a forged weapon from
/// <see cref="ItemFigures.Weapon"/>, a shield, an artifact … : its model and its parts joined, each in its palette; its
/// socket isn't used, and a part drawn only while a follow moves it, the bow's arrow, isn't drawn), or an armour piece's
/// garments as fitted to <see cref="Mannequin"/>'s body (each made on it, in its palette), which the large picture shows
/// on the mannequin (Q8). The models are paths in the game's data. Its item's frame is the socket's (GM3-P12: the origin
/// the grip, along the item glTF's −Z, its face or flat across X); <see cref="Frame"/> turns a model made otherwise into it.
/// </summary>
public sealed record ItemPicture(ItemPictureKind Kind)
{
    /// <summary>The rigid item (none for armour).</summary>
    public FigureItem? Item { get; init; }

    /// <summary>The armour piece's garments: models made on <see cref="Mannequin"/>'s body, each with its palette (none: the model's own colours).</summary>
    public IReadOnlyList<(string Model, Palette? Palette)> Garments { get; init; } = [];

    /// <summary>The mannequin the garments are fitted to (<see cref="ItemPictures.MannequinOf"/>).</summary>
    public string? Mannequin { get; init; }

    /// <summary>
    /// The mannequin's pieces the garments take the place of, its nodes by name, left out of the picture (the garment's
    /// <c>hides</c>, <see cref="ItemFigures.Worn"/>: an open neckline's <c>top</c>; GM3 step 18, batch 2c).
    /// </summary>
    public IReadOnlyList<string> Hides { get; init; } = [];

    /// <summary>The item's model space into the item's frame (identity for the item families; a stand-in made otherwise turned into it).</summary>
    public Matrix4x4 Frame { get; init; } = Matrix4x4.Identity;

    /// <summary>From how far above a <see cref="ItemPictureKind.Thing"/> is seen, in degrees.</summary>
    public float FromAbove { get; init; }
}

/// <summary>
/// A kind's pose at one size (GM3-P20; the user's Q140–Q144, 2026-12-13): <see cref="Placement"/> turns the item's frame
/// (or, for armour, the body's: facing glTF's +Z, up +Y) into the picture's space (+X the picture's right, +Y up, +Z toward
/// the viewer); the large picture rocks it about <see cref="Axis"/> (picture space, through the middle of what is drawn) by
/// <see cref="Sway"/>° each way, a whole sway (one way, the other and back) every <see cref="Seconds"/> (a sine, slowest
/// at each side, as the emblem's sway, the user's Q67 and Q78; Q140).
/// </summary>
public sealed record ItemPose(Matrix4x4 Placement, Vector3 Axis, float Sway, float Seconds)
{
    /// <summary>Whether it moves at all.</summary>
    public bool Moves => Seconds > 0 && Sway > 0 && Axis != Vector3.Zero;

    /// <summary>Its turn about <see cref="Axis"/> after <paramref name="seconds"/> of rocking from its rest, in degrees.</summary>
    public double AngleAt(double seconds) => Moves ? Sway * Math.Sin(2 * Math.PI * seconds / Seconds) : 0;
}

/// <summary>
/// The pictures' rules (GM3-P20, chosen by the user at the step's approval, Q140–Q147 of 2026-12-13): each kind's pose at
/// each size, the camera that frames it and the light of its own, the line widths and the glow's spread of the item
/// pictures' kind of view (GM3-P17, the user's Q30, Q145).
/// </summary>
public static class ItemPictureRules
{
    /// <summary>
    /// The study's light (the user's Q146; Docs/Game/Style.md, "The light and the render": the anime look's renders, step 9's
    /// and step 13's sheets in it): one sun of strength π, 0.8° across, from the viewer's front left and about 28° above,
    /// fixed to the camera (its direction in the picture's space: toward (−0.20, 0.47, 0.86), the study's
    /// (−0.20, −0.86, 0.47) in Blender's axes before the view's turn), so every picture is lit the same way.
    /// </summary>
    public static readonly SunLight Light = new(Vector3.Normalize(new Vector3(-0.20f, 0.47f, 0.86f)), MathF.PI) { Angle = 0.8f };

    /// <summary>The study's lens (Style.md: a 110 mm lens on a 24 mm vertical sensor): the vertical field of view, radians.</summary>
    public static readonly float FieldOfView = 2 * MathF.Atan(12f / 110f);

    /// <summary>The share of each side of the picture kept clear of the item (small, large; Q144).</summary>
    public const float SmallMargin = 0.1f, LargeMargin = 0.08f;

    /// <summary>The line widths at device scale 1 (GM3-P17: the item pictures' own; Q145, thin in the stills): the small pictures' outline and inner lines.</summary>
    public const float SmallOutline = 1f, SmallInner = 0.6f;

    /// <summary>The large picture's: the study's 2.3 and 1.25 px (Q145; Style.md, "The ink"; the reference scenes').</summary>
    public const float LargeOutline = 2.3f, LargeInner = 1.25f;

    /// <summary>The new-style glow's spread: 4.7 times the view's outline (the user's Q30, 2026-12-07).</summary>
    public const float GlowPerOutline = 4.7f;

    /// <summary>The large picture's sway each way (degrees) and one whole sway's seconds (Q140: ±30° over 8 s, as the emblem's Q78).</summary>
    public const float Sway = 30, SwaySeconds = 8;

    /// <summary>The still's three-quarter turn (Q144), degrees.</summary>
    public const float ThreeQuarter = 30;

    /// <summary>
    /// The rotation taking the item's frame to the picture's: its length (its frame's −Z) to <paramref name="along"/>, its
    /// face (its +X) to <paramref name="face"/>; its +Y follows (a right-handed turn: face × Y = −along).
    /// </summary>
    public static Matrix4x4 Facing(Vector3 along, Vector3 face)
    {
        along = Vector3.Normalize(along);
        face = Vector3.Normalize(face - Vector3.Dot(face, along) * along);
        var y = Vector3.Cross(along, face);
        return new Matrix4x4(face.X, face.Y, face.Z, 0, y.X, y.Y, y.Z, 0, -along.X, -along.Y, -along.Z, 0, 0, 0, 0, 1);
    }

    static Matrix4x4 Turn(Vector3 axis, float degrees) => Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(axis), degrees * MathF.PI / 180);

    static readonly Vector3 Diagonal = Vector3.Normalize(new Vector3(1, 1, 0));

    /// <summary>Each kind's pose at <paramref name="size"/>.</summary>
    public static ItemPose PoseOf(ItemPictureKind kind, ItemPictureSize size) => (kind, size) switch
    {
        // Its length rising at 45° to the right across the square, the flat toward the viewer turned three-quarter about the
        // length (an edge's bevel shown; Q144).
        (ItemPictureKind.Weapon or ItemPictureKind.Bow, ItemPictureSize.Small) =>
            new(Facing(Diagonal, Vector3.UnitZ) * Turn(Diagonal, -ThreeQuarter), Vector3.Zero, 0, 0),
        // Lying along the long box, its point to the right, the flat tilted up 15° toward the light; rocking about its length
        // (Q140). A bow lies so too, seen from its side, its string up (Q141; the old drawings stood it upright).
        (ItemPictureKind.Weapon or ItemPictureKind.Bow, ItemPictureSize.Large) =>
            new(Facing(Vector3.UnitX, Vector3.UnitZ) * Turn(Vector3.UnitX, -15), Vector3.UnitX, Sway, SwaySeconds),
        // Upright, its face toward the viewer, turned three-quarter toward the picture's left (as the portraits' figures).
        (ItemPictureKind.Shield or ItemPictureKind.Goods, ItemPictureSize.Small) =>
            new(Facing(Vector3.UnitY, Vector3.UnitZ) * Turn(Vector3.UnitY, -ThreeQuarter), Vector3.Zero, 0, 0),
        (ItemPictureKind.Shield or ItemPictureKind.Goods, ItemPictureSize.Large) =>
            new(Facing(Vector3.UnitY, Vector3.UnitZ), Vector3.UnitY, Sway, SwaySeconds),
        // As worn, from the front (Q142); on the mannequin from the front, rocking about the upright (Q140).
        (ItemPictureKind.Armour, ItemPictureSize.Small) => new(Matrix4x4.Identity, Vector3.Zero, 0, 0),
        (ItemPictureKind.Armour, ItemPictureSize.Large) => new(Matrix4x4.Identity, Vector3.UnitY, Sway, SwaySeconds),
        (ItemPictureKind.Thing, ItemPictureSize.Small) => new(Matrix4x4.Identity, Vector3.Zero, 0, 0),
        (ItemPictureKind.Thing, ItemPictureSize.Large) => new(Matrix4x4.Identity, Vector3.UnitY, Sway, SwaySeconds),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Its kind's pose, tilted toward the viewer by how far above it is seen from: so its upright, about which it rocks, is.</summary>
    public static ItemPose PoseOf(ItemPicture picture, ItemPictureSize size)
    {
        var (pose, tilt) = (PoseOf(picture.Kind, size), Turn(Vector3.UnitX, picture.FromAbove));
        return pose with { Placement = pose.Placement * tilt, Axis = Vector3.TransformNormal(pose.Axis, tilt) };
    }

    /// <summary>
    /// The pictures' style at <paramref name="size"/>: the game's (its new-style ink, the old-style ink, bands, hatching)
    /// with the item pictures' line widths (Q145) and the glow's spread 4.7 times the outline (Q30).
    /// </summary>
    public static CelStyle StyleOf(CelStyle game, ItemPictureSize size)
    {
        var (outline, inner) = size == ItemPictureSize.Small ? (SmallOutline, SmallInner) : (LargeOutline, LargeInner);
        return game with { OutlineWidth = outline, InnerWidth = inner, NewStyleGlow = GlowPerOutline * outline };
    }

    /// <summary>
    /// The camera for a picture of <paramref name="width"/> × <paramref name="height"/> of <paramref name="points"/>
    /// (picture space): the study's lens on +Z looking down −Z at the middle of their box, as near as keeps every point
    /// inside the picture with <paramref name="margin"/> of each side clear; its near and far planes hold
    /// <paramref name="drawn"/> too (what is drawn beyond the framed points, cut by the picture's edges: the mannequin
    /// round a piece framed on itself).
    /// </summary>
    public static Camera CameraFor(IReadOnlyList<Vector3> points, int width, int height, float margin, IReadOnlyList<Vector3>? drawn = null)
    {
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (var point in points)
            (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
        if (points.Count == 0)
            (min, max) = (-Vector3.One, Vector3.One);
        var middle = (min + max) / 2;
        var tanY = MathF.Tan(FieldOfView / 2) * (1 - 2 * margin);
        var tanX = MathF.Tan(FieldOfView / 2) * width / height * (1 - 2 * margin);
        // Each point inside: |x − mx| ≤ tanX (d − (z − mz)), likewise y; d the camera's distance from the middle.
        var distance = 0f;
        foreach (var point in points)
        {
            var p = point - middle;
            distance = MathF.Max(distance, MathF.Max(MathF.Abs(p.X) / tanX, MathF.Abs(p.Y) / tanY) + p.Z);
        }
        var eye = middle.Z + distance;
        float nearest = float.MaxValue, farthest = 0;
        foreach (var point in drawn ?? points)
            (nearest, farthest) = (MathF.Min(nearest, eye - point.Z), MathF.Max(farthest, eye - point.Z));
        if (nearest > farthest)
            (nearest, farthest) = (distance, distance);
        return new Camera
        {
            Projection = Projection.Perspective,
            Position = middle with { Z = eye },
            Target = middle,
            Up = Vector3.UnitY,
            VerticalFieldOfView = FieldOfView,
            Near = MathF.Max(0.01f, nearest * 0.9f - 0.01f),
            Far = farthest * 1.1f + 0.01f,
        };
    }
}

/// <summary>
/// The game's item pictures (GM3 step 14): the stills through the engine's shared renderer (<see cref="StillPictures"/>)
/// and the scenes of the details' live views (<see cref="ItemPictureViews"/>), each picture's scene made from its
/// <see cref="ItemPicture"/>: its models read from the game's data (kept on a shelf, <see cref="ModelShelf"/>), placed
/// by its kind's pose (<see cref="ItemPictureRules.PoseOf"/>), framed for the picture's size, under its own light, in the
/// game's look with the pictures' widths, on no ground (the view transparent: the surface's own ground and its rarity's
/// glow show, the boxes' of steps 15 and 16).
/// </summary>
public sealed class ItemPictures : IDisposable
{
    /// <summary>The mannequins' folder in the game's data (GM3-P22: step 18 packs them with the first armour batch; Assets/Models/anime/mannequins/).</summary>
    public const string MannequinFolder = "models/anime/mannequins";

    /// <summary>The mannequins' palette slot and its tone (GM3-P46, confirmed by the user's Q68: a warm light grey; Tools/Models/anime/tones.json).</summary>
    public const string MannequinSlot = "mannequin";

    public static readonly PaletteTone MannequinTone = new(Colors.LinearFromHex("#e7e0d4"), Colors.LinearFromHex("#b5abae")) { Band = 0.3f };

    /// <summary>The mannequin's palette: a new-style one (its own shadows, the new-style ink), its one slot in GM3-P46's tone.</summary>
    public static Palette MannequinPalette() => new Palette { NewStyle = true }.Set(MannequinSlot, MannequinTone);

    /// <summary>
    /// The nodes of <paramref name="body"/> that <paramref name="hides"/> names (a garment's <c>hides</c>: each a node with a
    /// mesh), or null when it names none; an <see cref="ArgumentException"/> for a name the body has no such node of.
    /// </summary>
    public static bool[]? Hidden(ModelData body, IReadOnlyList<string> hides, string name)
    {
        if (hides.Count == 0)
            return null;
        var hidden = new bool[body.Nodes.Count];
        foreach (var piece in hides)
        {
            var node = body.Nodes.ToList().FindIndex(n => n.Name == piece && n.Mesh >= 0);
            if (node < 0)
                throw new ArgumentException($"{name} has no piece {piece} to leave out");
            hidden[node] = true;
        }
        return hidden;
    }

    /// <summary>The draw items of the nodes <paramref name="hidden"/> marks (by their part, a node + 1) taken out of <paramref name="items"/>, a body's alone.</summary>
    public static void LeaveOut(List<DrawItem> items, bool[]? hidden)
    {
        if (hidden is not null)
            items.RemoveAll(item => item.Part > 0 && hidden[item.Part - 1]);
    }

    readonly GpuDevice _device;
    readonly Func<VirtualFileSystem?> _data;
    readonly StillPictures _stills;
    RenderStyle? _style;
    VirtualFileSystem? _styleData;

    /// <param name="device">The GPU the pictures are drawn on.</param>
    /// <param name="data">The game's data the models and the look are read from.</param>
    /// <param name="stills">The shared renderer's settings (its bound, its budget); null: its defaults.</param>
    public ItemPictures(GpuDevice device, Func<VirtualFileSystem?> data, StillPictures? stills = null)
    {
        _device = device;
        _data = data;
        _stills = stills ?? new StillPictures(device);
        Shelf = new ModelShelf(device);
    }

    /// <summary>The shared renderer of the stills and their cache.</summary>
    public StillPictures Stills => _stills;

    /// <summary>The models the pictures are made of, kept while used and a few after.</summary>
    public ModelShelf Shelf { get; }

    internal GpuDevice Device => _device;

    /// <summary>
    /// The plain mannequin an armour piece of a wearer with <paramref name="look"/> is shown on (Q8: of the hero's sex and
    /// build, Docs/Game/Arms.md, "Where the answers pull" 3: the human fit body of that sex and build for every race):
    /// <c>models/anime/mannequins/human-&lt;sex&gt;-&lt;build&gt;</c>, its build the look's body's (average when the data has no
    /// such body); without a look, the average man's.
    /// </summary>
    public static string MannequinOf(VirtualFileSystem? data, LookHero? look)
    {
        if (look is null)
            return $"{MannequinFolder}/human-{LookNames.Male}-{LookNames.Average}";
        var build = data is null ? null : LookData.BodiesIn(data).GetValueOrDefault(look.Body)?.Build;
        return $"{MannequinFolder}/human-{look.Sex}-{build ?? LookNames.Average}";
    }

    /// <summary>
    /// Whether <paramref name="problem"/> is a picture's that can't be made from the data (a model missing or broken, a part
    /// joined where its model has no point, an armour picture without its mannequin): logged, its box left empty.
    /// </summary>
    internal static bool CantBeMade(Exception problem) => problem is DataFileException or IOException or ArgumentException or InvalidDataException;

    /// <summary>The game's look in the data (a broken one, logged once: the engine's own).</summary>
    internal RenderStyle StyleOf(VirtualFileSystem data)
    {
        if (_style is { } cached && _styleData == data)
            return cached;
        RenderStyle style;
        try
        {
            style = data.Exists(GameStyle.Path) ? GameStyle.Load(data) : new RenderStyle();
        }
        catch (DataFileException problem)
        {
            Log.Warning("Items", $"the game's look can't be read ({problem.Message}): the item pictures take the engine's own");
            style = new RenderStyle();
        }
        (_style, _styleData) = (style, data);
        return style;
    }

    /// <summary>
    /// A still of <paramref name="picture"/> for a row's, a catalogue row's or a slot's surface (Q6, Q7: its kind's small
    /// pose, fixed), kept in the stills' cache under <paramref name="key"/> (which must name everything the picture shows:
    /// the item's id, and for armour the mannequin it is fitted to). Dispose it when the surface lets it go.
    /// </summary>
    public StillPicture Still(object key, ItemPicture picture) =>
        _stills.Show(key, (width, height, scale) => SceneOf(picture, ItemPictureSize.Small, width, height, scale));

    /// <summary>The scene of <paramref name="picture"/> at <paramref name="size"/> for a still (its pose at rest), in a view of its own; null when it can't be made (logged).</summary>
    View3D? SceneOf(ItemPicture picture, ItemPictureSize size, int width, int height, float scale)
    {
        if (_data() is not { } data)
            return null;
        ItemScene scene;
        try
        {
            scene = new ItemScene(this, data, picture, size);
        }
        catch (Exception problem) when (ItemPictures.CantBeMade(problem))
        {
            Log.Warning("Items", $"a {picture.Kind} picture can't be made ({problem.Message}): its box stays empty");
            return null;
        }
        using (scene)
        {
            var view = new View3D(_device) { Background = null };
            scene.Show(view, width, height, 0);
            return view;
        }
    }

    /// <summary>A scene of <paramref name="picture"/> for a live view (its models rented until it is disposed); throws as <see cref="ItemScene"/> does.</summary>
    internal ItemScene LiveScene(VirtualFileSystem data, ItemPicture picture, ItemPictureSize size) => new(this, data, picture, size);

    public void Dispose()
    {
        _stills.Dispose();
        Shelf.Dispose();
    }
}

/// <summary>
/// One picture's scene (GM3 step 14): its models rented from the shelf, placed in the picture's space by its kind's pose at
/// its size, its points (the item's at rest, swept over its whole sway for the large picture) for the framing, and the
/// draw items at any moment of its sway. A rigid item is its model with its parts joined (<see cref="ItemAssembly"/>, no
/// follows: the bow's string straight, its arrow not drawn); armour its garments as fitted to the mannequin's body at
/// rest, the large picture worn by the mannequin in its rest pose (GM3-P46's tone; the manager's Q1 of 2026-12-13), framed
/// on the piece (Q143). One group, so one outline, one glow, one own shadow map.
/// </summary>
sealed class ItemScene : IDisposable
{
    readonly ItemPictures _owner;
    readonly List<Model> _rented = [];
    readonly ItemPicture _picture;
    readonly object _group = new();
    readonly CelStyle _style;
    readonly Matrix4x4 _placement;
    readonly Vector3 _pivot;
    readonly List<Vector3> _points, _drawn;
    // A rigid item: its root, its parts and their palettes; armour: the body, its garments.
    readonly Model? _root;
    readonly ItemAssembly? _assembly;
    readonly List<(Model Model, Palette? Palette, string Path)> _parts = [];
    readonly Model? _body;
    readonly List<(Model Model, Palette? Palette, Garment Garment)> _garments = [];
    readonly bool _showBody;
    // The body's nodes the garments hide (none: the whole mannequin).
    readonly bool[]? _hidden;

    public ItemScene(ItemPictures owner, VirtualFileSystem data, ItemPicture picture, ItemPictureSize size)
    {
        _owner = owner;
        _picture = picture;
        Size = size;
        Pose = ItemPictureRules.PoseOf(picture, size);
        _style = ItemPictureRules.StyleOf(owner.StyleOf(data).Cel, size);
        try
        {
            // The points framed, and those drawn (the mannequin round a piece framed on itself).
            var points = new List<Vector3>();
            var drawn = points;
            if (picture.Kind == ItemPictureKind.Armour)
            {
                if (picture.Mannequin is not { } mannequin)
                    throw new ArgumentException("an armour picture without its mannequin");
                if (picture.Garments.Count == 0)
                    throw new ArgumentException("an armour picture without garments");
                _body = Rent(data, mannequin);
                _hidden = ItemPictures.Hidden(_body.Data, picture.Hides, mannequin);
                var skeleton = new Skeleton(_body.Data);
                _showBody = size == ItemPictureSize.Large;
                foreach (var (model, palette) in picture.Garments)
                {
                    var garment = Rent(data, model);
                    _garments.Add((garment, palette, new Garment(garment.Data, skeleton)));
                }
                _placement = picture.Frame * Pose.Placement;
                foreach (var (garment, _, _) in _garments)
                    points.AddRange(garment.Data.RestPoints(_placement));
                // Framed on the piece, the mannequin round it cut by the box (the user's Q143).
                if (_showBody)
                    drawn = [.. points, .. _hidden is null ? _body.Data.RestPoints(_placement) : _body.Data.RestPointsWithout(_placement, _hidden)];
            }
            else
            {
                if (picture.Item is not { } item)
                    throw new ArgumentException($"a {picture.Kind} picture without its item");
                _root = Rent(data, item.Model);
                // A part drawn only while a follow moves it (the bow's arrow on its nock) isn't in the picture, nor one joined
                // to it; the parts after it are counted without it.
                var index = new int[item.Parts.Count + 1];
                var joins = new List<ItemJoin>();
                for (var k = 0; k < item.Parts.Count; k++)
                {
                    var part = item.Parts[k];
                    if (part.WhileFollowed || part.On < 0 || part.On > k || index[part.On] < 0)
                    {
                        index[k + 1] = -1;
                        continue;
                    }
                    var model = Rent(data, part.Model);
                    _parts.Add((model, part.Palette ?? item.Palette, part.Model));
                    var aim = part.Aim is { } a && a.Part >= 0 && a.Part <= k && index[a.Part] >= 0 ? a with { Part = index[a.Part] } : null;
                    joins.Add(new ItemJoin(model.Data, part.Join, index[part.On]) { Aim = aim });
                    index[k + 1] = joins.Count;
                }
                _assembly = new ItemAssembly(_root.Data, joins);
                _placement = picture.Frame * Pose.Placement;
                var placed = _assembly.Place(_placement, null, [], Matrix4x4.Identity, []);
                points.AddRange(_root.Data.RestPoints(placed.Transforms[0]));
                for (var k = 1; k < placed.Transforms.Length; k++)
                    if (placed.Shown[k])
                        points.AddRange(_assembly.ModelOf(k).RestPoints(placed.Transforms[k]));
            }
            // The sway turns about the middle of all that is drawn (the mannequin's upright for armour); a thing's, tilted, about
            // its own middle, or a flask would wobble.
            var own = picture.Kind == ItemPictureKind.Thing;
            Vector3 min = new(float.MaxValue), max = new(float.MinValue);
            foreach (var point in own ? _root!.Data.RestPoints(Matrix4x4.Identity) : drawn)
                (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
            _pivot = drawn.Count == 0 ? Vector3.Zero : own ? Vector3.Transform((min + max) / 2, _placement) : (min + max) / 2;
            // The framing holds every moment of the sway.
            _points = Swept(points);
            _drawn = ReferenceEquals(drawn, points) ? _points : Swept(drawn);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary><paramref name="points"/> at every twelfth of the sway (all of them once for a still).</summary>
    List<Vector3> Swept(List<Vector3> points)
    {
        if (!Pose.Moves)
            return points;
        // The sway's thirteen moments from one side to the other.
        var swept = new List<Vector3>(points.Count * 13);
        for (var step = -6; step <= 6; step++)
        {
            var turn = Turn(Pose.Sway * step / 6.0);
            swept.AddRange(points.Select(p => Vector3.Transform(p, turn)));
        }
        return swept;
    }

    Model Rent(VirtualFileSystem data, string path)
    {
        var model = _owner.Shelf.Rent(data, path);
        _rented.Add(model);
        return model;
    }

    public ItemPictureSize Size { get; }

    public ItemPose Pose { get; }

    /// <summary>The pictures' style at its size (<see cref="ItemPictureRules.StyleOf"/>).</summary>
    public CelStyle Style => _style;

    /// <summary>The turn about the pose's axis through the scene's middle by <paramref name="degrees"/>.</summary>
    Matrix4x4 Turn(double degrees) => Pose.Axis == Vector3.Zero || degrees == 0 ? Matrix4x4.Identity
        : Matrix4x4.CreateTranslation(-_pivot) * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(Pose.Axis), (float)(degrees * Math.PI / 180)) * Matrix4x4.CreateTranslation(_pivot);

    /// <summary>The points the framing holds (picture space; the whole sway's for the large picture).</summary>
    public IReadOnlyList<Vector3> Points => _points;

    /// <summary>The points drawn (the framed ones and the mannequin round a piece framed on itself; the whole sway's).</summary>
    public IReadOnlyList<Vector3> Drawn => _drawn;

    /// <summary>The camera for a picture of <paramref name="width"/> × <paramref name="height"/>.</summary>
    public Camera CameraFor(int width, int height) =>
        ItemPictureRules.CameraFor(_points, width, height, Size == ItemPictureSize.Small ? ItemPictureRules.SmallMargin : ItemPictureRules.LargeMargin, _drawn);

    /// <summary>The draw items after <paramref name="seconds"/> of its sway.</summary>
    public List<DrawItem> ItemsAt(double seconds)
    {
        var items = new List<DrawItem>();
        var placement = _placement * Turn(Pose.AngleAt(seconds));
        var anchor = placement.Translation;
        if (_root is not null)
        {
            var item = _picture.Item!;
            var placed = _assembly!.Place(placement, null, [], Matrix4x4.Identity, []);
            _root.Draw(items, placement, item.Palette, _style, owner: _group, anchor: anchor);
            for (var k = 1; k < placed.Transforms.Length; k++)
                if (placed.Shown[k])
                    _parts[k - 1].Model.Draw(items, placed.Transforms[k], _parts[k - 1].Palette, _style, pose: placed.Poses[k], owner: _group, anchor: anchor);
            return items;
        }
        var rest = _body!.Data.WorldMatrices();
        if (_showBody)
        {
            _body.Draw(items, placement, ItemPictures.MannequinPalette(), _style, owner: _group, anchor: anchor);
            ItemPictures.LeaveOut(items, _hidden);
        }
        foreach (var (model, palette, garment) in _garments)
            model.Draw(items, placement, palette, _style, owner: _group, world: garment.WorldMatrices(rest, rest), anchor: anchor);
        return items;
    }

    /// <summary>
    /// The models drawn after <paramref name="seconds"/> of its sway, each by its data path with its place in the picture's
    /// space and its palette (the Blender scenes' list, <c>ItemPictureReferenceTests</c>): a rigid item's root and parts as
    /// joined; armour's mannequin (the large picture's, without the nodes the garments hide, <see cref="ItemPicture.Hides"/>)
    /// and garments at the body's place, as fitted to it at rest.
    /// </summary>
    internal IEnumerable<(string Path, Matrix4x4 World, Palette? Palette, IReadOnlyList<string> Hides)> ModelsAt(double seconds)
    {
        var placement = _placement * Turn(Pose.AngleAt(seconds));
        if (_root is not null)
        {
            var placed = _assembly!.Place(placement, null, [], Matrix4x4.Identity, []);
            yield return (_picture.Item!.Model, placement, _picture.Item.Palette, []);
            for (var k = 1; k < placed.Transforms.Length; k++)
                if (placed.Shown[k])
                    yield return (_parts[k - 1].Path, placed.Transforms[k], _parts[k - 1].Palette, []);
            yield break;
        }
        if (_showBody)
            yield return (_picture.Mannequin!, placement, ItemPictures.MannequinPalette(), _picture.Hides);
        foreach (var (path, palette) in _picture.Garments)
            yield return (path, placement, palette, []);
    }

    /// <summary>Sets <paramref name="view"/> to the scene for a picture of <paramref name="width"/> × <paramref name="height"/> after <paramref name="seconds"/> of its sway.</summary>
    public void Show(View3D view, int width, int height, double seconds)
    {
        view.Items = ItemsAt(seconds);
        view.Camera = CameraFor(width, height);
        view.Sun = ItemPictureRules.Light;
        view.Style = _style;
    }

    /// <summary>Its models given back to the shelf.</summary>
    public void Dispose()
    {
        foreach (var model in _rented)
            _owner.Shelf.Return(model);
        _rented.Clear();
    }
}

/// <summary>
/// The models the item pictures are made of (GM3 step 14), read from the game's data once and kept: rented by a scene while
/// it is made or shown, and when given back kept for the next (an item's parts are shared by many), at most
/// <see cref="Bound"/> unrented, the least recently used going first. Another data (a mod switched) starts afresh: the old
/// one's models go as their scenes give them back.
/// </summary>
public sealed class ModelShelf(GpuDevice device) : IDisposable
{
    /// <summary>The models kept unrented by default.</summary>
    public const int DefaultBound = 48;

    /// <summary>How many models are kept unrented at most.</summary>
    public int Bound { get; init; } = DefaultBound;

    sealed class Shelved(Model model, string path)
    {
        public Model Model { get; } = model;
        public string Path { get; } = path;
        public int Rented;
        public long Used;
        public bool Current = true;
        // As a body: its skeletons, by what it wears.
        public readonly List<Skeleton> Skeletons = [];
    }

    readonly Dictionary<string, Shelved> _models = new(StringComparer.Ordinal);
    readonly Dictionary<Model, Shelved> _held = new(ReferenceEqualityComparer.Instance);
    VirtualFileSystem? _data;
    long _clock;

    /// <summary>How many models it holds (rented or not).</summary>
    public int Count => _held.Count;

    /// <summary>How many rentals are out (the tests' look: a scene gives back all it rented).</summary>
    internal int Rented => _held.Values.Sum(s => s.Rented);

    /// <summary>How many models it has read from the data.</summary>
    public int Loads { get; private set; }

    /// <summary>The model at <paramref name="path"/> in <paramref name="data"/>, read once (a <see cref="DataFileException"/> when it can't be).</summary>
    public Model Rent(VirtualFileSystem data, string path)
    {
        if (!ReferenceEquals(data, _data))
        {
            foreach (var shelved in _models.Values)
            {
                shelved.Current = false;
                if (shelved.Rented == 0)
                    Free(shelved);
            }
            _models.Clear();
            _data = data;
        }
        if (!_models.TryGetValue(path, out var found))
        {
            var model = Model.Load(device, data, path);
            Loads++;
            _models[path] = _held[model] = found = new Shelved(model, path);
        }
        found.Rented++;
        found.Used = ++_clock;
        return found.Model;
    }

    /// <summary>
    /// The skeleton of a rented <paramref name="body"/> that wears <paramref name="worn"/>, shared by all who are the same: what
    /// a clip's contacts and grip change on it is worked out once for them, not once a figure (tens of milliseconds a clip).
    /// </summary>
    public Skeleton SkeletonOf(Model body, IReadOnlyList<Model> worn)
    {
        var known = _held[body].Skeletons;
        var found = known.Find(skeleton => skeleton.Worn.SequenceEqual(worn.Select(model => model.Data)));
        if (found is null)
            known.Add(found = new Skeleton(body.Data, worn.Select(model => model.Data)));
        return found;
    }

    /// <summary><paramref name="model"/> given back by a scene.</summary>
    public void Return(Model model)
    {
        if (!_held.TryGetValue(model, out var shelved) || shelved.Rented == 0)
            return;
        shelved.Rented--;
        if (!shelved.Current)
        {
            if (shelved.Rented == 0)
                Free(shelved);
            return;
        }
        var idle = _models.Values.Where(m => m.Rented == 0).OrderBy(m => m.Used).ToList();
        foreach (var old in idle.Take(Math.Max(0, idle.Count - Bound)))
        {
            _models.Remove(old.Path);
            Free(old);
        }
    }

    void Free(Shelved shelved)
    {
        _held.Remove(shelved.Model);
        // Released once the frames still drawing with it finish.
        shelved.Model.Dispose();
    }

    public void Dispose()
    {
        foreach (var shelved in _held.Values.ToList())
            Free(shelved);
        _models.Clear();
    }
}
