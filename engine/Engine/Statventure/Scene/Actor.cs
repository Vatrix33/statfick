using System.Numerics;
using Statventure.Animation;
using Statventure.Audio;
using Statventure.Render3D;

namespace Statventure.Scene;

/// <summary>
/// A figure in a scene (Docs/Animation.md, "Animated views"; Docs/Scene.md, Q1): a model posed by its
/// animator, placed by the node it hangs on (its model space is the node's, raised by its
/// <see cref="Ground"/>), coloured by <see cref="Palette"/>, with gear: items on its sockets (with their own clips, if
/// any; composite items of parts joined at points, each item in its own palette, at its size: <see cref="ActorItem"/>) and
/// garments on its bones (each in its own palette). The figure and its gear are one model for the renderer (one outline, one glow mask;
/// the hatching anchored at its placement's origin); picking gives the actor back. Its bones aren't scene
/// nodes. The scene advances its animator by the frame's time times the scene's rate. With <see cref="SpringPresets"/>
/// its spring chains, its garments' and its items' swing after the clips' pose (<see cref="FigureSprings"/>;
/// Docs/Animation.md, "Spring bones").
/// </summary>
public sealed class Actor : SceneAttachment
{
    readonly PoseBuffer _pose, _lastPose;
    readonly List<(PoseBuffer Now, PoseBuffer Last)> _itemPoses = [];
    readonly List<ItemAssembly> _assemblies = [];
    readonly List<ItemAssembly?> _garmentAssemblies = [];
    ActorItem[] _shownItems = [];
    ActorGarment[] _shownGarments = [];
    Palette? _palette;
    (Vector4 Colour, float Share) _tint;
    float _ground;
    IReadOnlyDictionary<string, SpringPreset>? _springPresets;
    FigureSprings? _springs;
    bool _springsStale = true;
    PoseBuffer? _pastPose;

    public Actor(Model model, Animator animator)
    {
        Model = model;
        Animator = animator;
        _pose = new PoseBuffer(animator.Stack.Skeleton);
        _lastPose = new PoseBuffer(animator.Stack.Skeleton);
        animator.Event += clipEvent => Sounds?.OnEvent(clipEvent.Name);
    }

    /// <summary>What the figure's clip events sound like (Docs/Audio.md, step 8): played when its animator delivers them.</summary>
    public ActorSounds? Sounds { get; set; }

    public Model Model { get; }
    public Animator Animator { get; }
    /// <summary>The figure's group for the renderer: the actor itself, which picking gives back.</summary>
    public object Owner => this;
    public Palette? Palette { get => _palette; set => Set(ref _palette, value); }
    /// <summary>
    /// What all its colours, its gear's too, lean toward, and how far (0: not at all; 1: that colour alone, with the ink's
    /// lines), mixed in sRGB as colours are painted: a figure struck, burning, turned to stone (GM5 step D1). Linear, as every
    /// colour here; what glows keeps its glow.
    /// </summary>
    public (Vector4 Colour, float Share) Tint { get => _tint; set => Set(ref _tint, value); }
    public List<ActorItem> Items { get; } = [];
    public List<ActorGarment> Garments { get; } = [];

    /// <summary>
    /// Where the figure's ground is in its model space (GM2-P22, "the figure's ground"; Docs/Animation.md): the height of
    /// its soles at rest (<see cref="GroundOf"/>; the human bodies' booted soles 24 mm under their origin). The figure is
    /// drawn raised by it (<see cref="Placement"/>), so the node it hangs on is where it stands: a node on a ground puts its
    /// soles on that ground, whatever the body's origin. 0 (the default): it stands by its model's origin.
    /// </summary>
    public float Ground { get => _ground; set => Set(ref _ground, value); }

    /// <summary>
    /// The spring presets by name (<see cref="SpringPreset.LoadAll"/>) its chains swing by, or null: the springs off, its
    /// chain joints at rest (GM3-P6: the figure comparisons with Blender run so). Set, the chains of its body, garments and
    /// items are found again at the next refresh (those it had keep their state; new ones replay their last 1.25 s, GM3-P43).
    /// </summary>
    public IReadOnlyDictionary<string, SpringPreset>? SpringPresets
    {
        get => _springPresets;
        set
        {
            if (ReferenceEquals(_springPresets, value))
                return;
            _springPresets = value;
            _springsStale = true;
            Changed();
        }
    }

    /// <summary>Its springs as the last refresh left them, or null (off, or no chain).</summary>
    public FigureSprings? Springs => _springs;

    /// <summary>
    /// A figure's ground as its models say it: the lowest point at rest (<see cref="ModelData.LowestAtRest"/>) of its body
    /// and of the garments it wears (footwear among them; a bare sole, a claw or a hoof alike: whatever reaches lowest), its
    /// rigid items left out (a staff or a blade may reach lower than the feet without the figure standing on it), and what
    /// a spring chain moves (GM3-P7: the body's chains', a garment's own and what follows a body's chain bone by name); 0
    /// when none has a mesh. To the micrometre (the vertices skinned at rest carry float noise far under it; Blender's side,
    /// Tools/Models/humanoid/render.py's figure_ground, rounds alike, so both raise a figure by the same number).
    /// </summary>
    public static float GroundOf(ModelData body, IEnumerable<ModelData> garments)
    {
        float? lowest = body.LowestAtRest();
        var skeleton = new Skeleton(body);
        foreach (var garment in garments)
            if (garment.LowestAtRest(skeleton.SpringMovedOf(garment)) is { } y && (lowest is not { } low || y < low))
                lowest = y;
        return lowest is { } ground ? (float)(Math.Round(ground * 1e6) / 1e6) : 0;
    }

    /// <summary>
    /// What the figure is drawn by: its node's world (identity without a node), its model space first raised by
    /// <see cref="Ground"/>'s negation so its soles are on the node's origin. Its hatching is anchored at its origin.
    /// </summary>
    public Matrix4x4 Placement
    {
        get
        {
            var world = Node?.World ?? Matrix4x4.Identity;
            return _ground == 0 ? world : Matrix4x4.CreateTranslation(0, -_ground, 0) * world;
        }
    }

    /// <summary>
    /// Evaluates the figure's and its items' poses at the animator's time, then steps its springs by
    /// <paramref name="seconds"/> of the scene's frame (Docs/Animation.md, "Spring bones"): whether anything differs
    /// from the last evaluation (a channel's value, gear added or taken off, a chain not yet settled).
    /// </summary>
    public bool Refresh(double seconds = 0)
    {
        Animator.Stack.Evaluate(Animator.Time, _pose);
        var changed = !Same(_pose, _lastPose);
        _lastPose.CopyFrom(_pose);
        if (!Items.SequenceEqual(_shownItems) || !Garments.SequenceEqual(_shownGarments))
        {
            changed = true;
            _shownItems = [.. Items];
            _shownGarments = [.. Garments];
            _itemPoses.Clear();
            _assemblies.Clear();
            _garmentAssemblies.Clear();
            _springsStale = true;
        }
        while (_itemPoses.Count < Items.Count)
        {
            var item = Items[_itemPoses.Count];
            var skeleton = item.Animation?.Skeleton ?? new Skeleton(item.Model.Data);
            _itemPoses.Add((new PoseBuffer(skeleton), new PoseBuffer(skeleton)));
            _assemblies.Add(new ItemAssembly(item.Model.Data, [.. item.Parts.Select(p => p.ToJoin())], item.Follows));
        }
        while (_garmentAssemblies.Count < Garments.Count)
        {
            var garment = Garments[_garmentAssemblies.Count];
            _garmentAssemblies.Add(garment.Parts.Count == 0 ? null : new ItemAssembly(garment.Model.Data, [.. garment.Parts.Select(p => p.ToJoin())]));
        }
        for (var i = 0; i < Items.Count; i++)
        {
            if (Items[i].Animation is not { } animation)
                continue;
            var (now, last) = _itemPoses[i];
            animation.Evaluate(Animator.Time, now);
            changed |= !Same(now, last);
            last.CopyFrom(now);
        }
        return RefreshSprings(seconds) | changed;
    }

    /// <summary>
    /// The springs brought up to the frame (after the clips' pose and their contacts, before skinning): found again when the
    /// presets or the garments changed, then stepped. Whether what they draw changed.
    /// </summary>
    bool RefreshSprings(double seconds)
    {
        var changed = false;
        if (_springsStale)
        {
            _springsStale = false;
            var before = _springs;
            _springs = null;
            if (_springPresets is { } presets)
            {
                // A held item's chains hang from it as it hangs on its socket, in its own clips' pose (GM3 step 5).
                var held = Items.Select(item => new HeldItem(item.Model.Data, item.Socket,
                    item.Animation is { } animation ? time => animation.Pose(time) : null, item.Scale)).ToList();
                var springs = new FigureSprings(Model.Data, [.. Garments.Select(g => (g.Model.Data, g.Garment))], presets, before, held);
                _springs = springs.IsEmpty ? null : springs;
            }
            changed = before != null || _springs != null;
        }
        if (_springs is not { } chains)
            return changed;
        var figure = Node?.World ?? Matrix4x4.Identity;
        return chains.Update(seconds, Animator.Time, Animator.Seeks, figure, Placement, _pose.ToPose(), PoseAt) | changed;
    }

    /// <summary>The clips' pose at an earlier time of the animator's clock (the springs' replay, GM3-P5).</summary>
    ModelPose PoseAt(double time)
    {
        _pastPose ??= new PoseBuffer(Animator.Stack.Skeleton);
        Animator.Stack.Evaluate(time, _pastPose);
        return _pastPose.ToPose();
    }

    /// <summary>
    /// What the figure is drawn by (<see cref="Draw"/>'s poses), in model space: the body's pose (the clips' with its own
    /// chains' drawn turns) and each garment's node world matrices (with its own chains' turns), in <see cref="Garments"/>'
    /// order. For a scene written for another renderer: the swung skinning held to Blender (GM3-P6).
    /// </summary>
    public (ModelPose Body, Matrix4x4[][] Garments) Drawn()
    {
        var pose = _pose.ToPose();
        var worn = _springs?.Apply(pose);
        var rest = Model.Data.WorldMatrices();
        var world = Model.Data.WorldMatrices(pose);
        return (pose, [.. Garments.Select(g => g.Garment.WorldMatrices(rest, world, worn?.GetValueOrDefault(g.Garment)))]);
    }

    /// <summary>Adds the figure's and its gear's draw items for the last evaluated poses, placed by its node, in its colours as they lean (<see cref="Tint"/>).</summary>
    internal override void Draw(List<DrawItem> items, SceneDrawing drawing)
    {
        var first = items.Count;
        DrawAll(items, drawing);
        if (_tint.Share <= 0)
            return;
        var toward = Colors.ToSrgb(_tint.Colour);
        Vector4 Leaning(Vector4 colour) => Colors.ToLinear(Vector4.Lerp(Colors.ToSrgb(colour), toward, _tint.Share)) with { W = colour.W };
        for (var i = first; i < items.Count; i++)
            items[i] = items[i] with
            {
                Color = Leaning(items[i].Color), Shadow = Leaning(items[i].Shadow),
                Shine = items[i].Shine is { } shine ? shine with { Color = Leaning(shine.Color) } : null,
            };
    }

    void DrawAll(List<DrawItem> items, SceneDrawing drawing)
    {
        var placement = Placement;
        var style = drawing.Style;
        var pose = _pose.ToPose();
        var worn = _springs?.Apply(pose);
        var data = Model.Data;
        Model.Draw(items, placement, _palette, style, pose: pose, owner: this);
        if (Items.Count == 0 && Garments.Count == 0)
            return;
        var world = data.WorldMatrices(pose);
        var anchor = placement.Translation;
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            var itemPose = item.Animation != null ? _itemPoses[i].Now.ToPose() : null;
            if (_springs is { } springs)
                itemPose = springs.ApplyItem(i, itemPose);
            var transform = item.Socket.ItemTransform(world, placement, item.Scale);
            var palette = item.Palette ?? _palette;
            if (item.Parts.Count == 0 && item.Follows.Count == 0)
            {
                item.Model.Draw(items, transform, palette, style, pose: itemPose, owner: this, anchor: anchor);
                continue;
            }
            var placed = _assemblies[i].Place(transform, itemPose, world, placement, FollowWeights(item));
            item.Model.Draw(items, transform, palette, style, pose: placed.Poses[0], owner: this, anchor: anchor);
            for (var k = 1; k < placed.Transforms.Length; k++)
                if (placed.Shown[k])
                {
                    var part = item.Parts[k - 1];
                    part.Model.Draw(items, placed.Transforms[k], part.Palette ?? palette, style, pose: placed.Poses[k], owner: this, anchor: anchor);
                }
        }
        var rest = data.WorldMatrices();
        for (var g = 0; g < Garments.Count; g++)
        {
            var garment = Garments[g];
            var palette = garment.Palette ?? _palette;
            var garmentWorld = garment.Garment.WorldMatrices(rest, world, worn?.GetValueOrDefault(garment.Garment));
            garment.Model.Draw(items, placement, palette, style, owner: this, world: garmentWorld, anchor: anchor);
            if (_garmentAssemblies[g] is not { } assembly)
                continue;
            var placed = assembly.Place(placement, null, world, placement, rootWorld: garmentWorld);
            for (var k = 1; k < placed.Transforms.Length; k++)
            {
                var part = garment.Parts[k - 1];
                part.Model.Draw(items, placed.Transforms[k], part.Palette ?? palette, style, pose: placed.Poses[k], owner: this, anchor: anchor);
            }
        }
    }

    /// <summary>Each follow's weight (<see cref="ItemFollow.WeightAt"/>) at the animator's time, in the item's follows' order.</summary>
    double[] FollowWeights(ActorItem item)
    {
        var weights = new double[item.Follows.Count];
        for (var f = 0; f < weights.Length; f++)
            weights[f] = item.Follows[f].WeightAt(Animator.Stack, Animator.Time);
        return weights;
    }

    /// <summary>
    /// Where the item <paramref name="index"/>'s parts are drawn for the last evaluated poses (<see cref="Draw"/>'s places,
    /// in the world): each part's model-to-world transform, pose and whether it is drawn (<see cref="ItemAssembly.Place"/>).
    /// </summary>
    public ItemPlacement PlaceItem(int index)
    {
        var item = Items[index];
        var pose = _pose.ToPose();
        _springs?.Apply(pose);
        var world = Model.Data.WorldMatrices(pose);
        var itemPose = item.Animation != null ? _itemPoses[index].Now.ToPose() : null;
        if (_springs is { } springs)
            itemPose = springs.ApplyItem(index, itemPose);
        var placement = Placement;
        return _assemblies[index].Place(item.Socket.ItemTransform(world, placement, item.Scale), itemPose, world, placement, FollowWeights(item));
    }

    static bool Same(PoseBuffer a, PoseBuffer b) =>
        a.Set.AsSpan().SequenceEqual(b.Set) && a.Translation.AsSpan().SequenceEqual(b.Translation)
        && a.Rotation.AsSpan().SequenceEqual(b.Rotation) && a.Scale.AsSpan().SequenceEqual(b.Scale);
}

/// <summary>
/// An item on a socket of its wearer, with its own clips played with the wearer's states if <see cref="Animation"/> is
/// given. A composite item (GM3 step 11; Docs/Animation.md, "Composite items"): its model the root, whose model space is the
/// item's frame (its origin the grip), and its <see cref="Parts"/> joined at named points (<see cref="ItemPart"/>); its own
/// <see cref="Palette"/> (GM3-P11: each item draws with its own; null: the actor's); its size <see cref="Scale"/> (Q2,
/// Q82: the race's size in the hand, about the grip; its parts and its chains with it); <see cref="Follows"/>, its nodes
/// following sockets of the wearer by state (GM3-P13: the bow string's nock and the drawing hand).
/// </summary>
public sealed record ActorItem(Model Model, Socket Socket, ItemAnimation? Animation = null)
{
    public IReadOnlyList<ItemPart> Parts { get; init; } = [];
    public Palette? Palette { get; init; }
    public float Scale { get; init; } = 1;
    public IReadOnlyList<ItemFollow> Follows { get; init; } = [];
}

/// <summary>
/// A part of a composite item or of a garment (GM3 step 11): its model joined at the node <see cref="Join"/> of the part
/// <see cref="On"/> (0 the item's or garment's own model; <see cref="ItemJoin"/>), in its own <see cref="Palette"/> (O3:
/// its colours from its own material; null: the item's or garment's), aimed by <see cref="Aim"/>, drawn only while its join
/// is followed with <see cref="WhileFollowed"/> (the arrow).
/// </summary>
public sealed record ItemPart(Model Model, string Join, int On = 0)
{
    public Palette? Palette { get; init; }
    public ItemAim? Aim { get; init; }
    public bool WhileFollowed { get; init; }

    public ItemJoin ToJoin() => new(Model.Data, Join, On) { Aim = Aim, WhileFollowed = WhileFollowed };
}

/// <summary>
/// A garment on its wearer's bones, in its own <see cref="Palette"/> (GM3-P11: each armour garment draws with its own;
/// null: the actor's), with <see cref="Parts"/> joined at its nodes (a rune's glyph on its slot <c>rune.&lt;n&gt;</c>).
/// </summary>
public sealed record ActorGarment(Model Model, Garment Garment)
{
    public Palette? Palette { get; init; }
    public IReadOnlyList<ItemPart> Parts { get; init; } = [];
}
