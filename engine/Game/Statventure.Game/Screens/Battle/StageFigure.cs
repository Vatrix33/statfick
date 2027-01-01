using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Game.Figures;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.UI.Style;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// One fighter's figure on the stage (GM5 step C4): where it stands and which way it looks. It goes to its place as its plate
/// does (<c>game.css</c>: 420 ms, "ease"), dashes to a foe and back, dodges, runs away, all in px of the stage like its place
/// (<see cref="BattlePlaces"/>), and is put on the ground there (<see cref="BattleView"/>). What it does with its body is
/// <see cref="BattleFigure"/>'s.
/// </summary>
sealed class StageFigure
{
    /// <summary>How fast it turns, degrees a second.</summary>
    const float Turns = 720;

    /// <summary>The step aside from a miss, px: back and up the stage, there after <see cref="DodgeOut"/> of its time (the old <c>miss</c>).</summary>
    static readonly Vector2 DodgeStep = new(18, -6);
    const double DodgeOut = .4;

    /// <summary>Nearer to its place than this, metres, it falls at its place.</summary>
    const float Step = .5f;

    /// <summary>A newcomer grows to its size from this share of it (the old <c>summon</c>'s).</summary>
    const float Small = .6f;
    static readonly TimingFunction Grows = new(.2f, 1.4f, .4f, 1);

    readonly SceneNode _home, _place, _facing;
    readonly Func<SceneNode, BattleFigure> _play;
    readonly float _side, _drawn;
    SceneNode? _own;
    Vector2 _from, _to, _at;
    float _fromScale, _toScale;
    double _moved = BeatTimes.Move, _dodged = BeatTimes.Dodge, _grown = BeatTimes.Appear;
    (Vector2 From, Vector2 To, float WasBeside, float Beside, double Takes, TimingFunction Easing) _way = (default, default, 0, 0, 0, TimingFunction.Linear);
    double _gone;
    Vector2 _away;
    // How far its body itself has come where it went: 1 there, 0 as far behind it as its leap took it, as at its place.
    float _beside;
    float _yaw, _yawTo;
    bool _placed;
    // Fallen away from its place (GM5-176): from where to where it falls, shares of the stage, so that it lies there whatever becomes of its place.
    (Vector2 From, Vector2 To, double Takes)? _lies;
    double _fallen;
    // Raised there: when it goes home, and how long that takes.
    (double In, double Takes)? _returns;

    /// <param name="built">Its models, its own until it goes.</param>
    /// <param name="size">Its size beside the average man's.</param>
    /// <param name="drawn">How much larger than they are its models are drawn: 1 for a body of that size, else what makes it so large.</param>
    /// <param name="play">What plays it on the node given.</param>
    public StageFigure(SceneNode root, Fighter fighter, HeroFigure built, float size, float drawn, Func<SceneNode, BattleFigure> play)
    {
        Fighter = fighter;
        Built = built;
        Size = size;
        _drawn = drawn;
        _side = fighter.Side == BattleSide.Party ? 1 : -1;
        _place = root.Add(fighter.Id);
        _home = root.Add(fighter.Id);
        _facing = _place.Add("facing");
        _play = play;
        Moves = Begin();
        _yaw = _yawTo = Rests;
    }

    public Fighter Fighter { get; }
    public HeroFigure Built { get; }

    /// <summary>Its size beside the average man's.</summary>
    public float Size { get; }

    /// <summary>Whether it is a mannequin (<see cref="HeroFigure.Mannequin"/>), not somebody's look.</summary>
    public bool IsMannequin => Built.Plan.Body.StartsWith(ItemPictures.MannequinFolder, StringComparison.Ordinal);

    /// <summary>What it does.</summary>
    public BattleFigure Moves { get; private set; }

    /// <summary>The figure drawn.</summary>
    public Actor Actor { get; private set; } = null!;

    /// <summary>Where its place is now, px, and its scale there: its rings lie there.</summary>
    public (Vector2 At, float Scale) Place
    {
        get
        {
            var share = TimingFunction.Ease.Apply((float)(_moved / BeatTimes.Move));
            return (Vector2.Lerp(_from, _to, share), float.Lerp(_fromScale, _toScale, share));
        }
    }

    /// <summary>The node that stands at its feet, not turned, as large as a man's metre is there: the effects hang on it (<see cref="StageEffects"/>).</summary>
    public SceneNode Ground => _place;

    /// <summary>The same on its place, wherever it dashes, dodges or flees: a trap lies there.</summary>
    public SceneNode Home => _home;

    /// <summary>Where the feet of its body are, the world's metres: behind <see cref="Ground"/> once it has evaded, but for where it strikes a foe.</summary>
    public Vector3 Body => _place.World.Translation + new Vector3(Leapt * _place.World.M11, 0, 0);

    /// <summary>How far along the stage its body is from <see cref="Ground"/>, in metres of that node: as far as its leap took it, nothing beside a foe it went to.</summary>
    public float Leapt => Leap * (1 - _beside);

    float Leap => -_side * (float)Moves.Back * _drawn;

    /// <summary>
    /// Where they are seen on a stage <paramref name="height"/> px high: at its place, at a foe's or on the way there and back,
    /// aside from a miss, behind its place after a leap. <paramref name="settled"/>: once it is on no way any more.
    /// </summary>
    public Vector2 Feet(float height, bool settled) => (settled ? _to : _at) + new Vector2((settled ? Leap : Leapt) * _place.World.M11 * height / BattleView.Height, 0);

    /// <summary>The way it looks along the stage: 1 to the right, -1 to the left.</summary>
    public int Side => (int)_side;

    /// <summary>Whether it is to be seen.</summary>
    public bool Hidden { get => _place.Hidden; set => _place.Hidden = _home.Hidden = value; }

    /// <summary>Whether it has run away.</summary>
    public bool Fled { get; private set; }

    // Along the stage: seen from the side (GM5-86).
    float Rests => _side * 90;

    // A new body on the same place: standing, whatever the one before did.
    BattleFigure Begin()
    {
        if (_own is not null)
        {
            _own.Detach(Actor);
            _own.Remove();
        }
        _own = _facing.Add("figure");
        var moves = _play(_own);
        var actor = new Actor(Built.Actor.Model, moves.Animator) { Palette = Built.Actor.Palette, Ground = Built.Actor.Ground, SpringPresets = Built.Actor.SpringPresets };
        actor.Garments.AddRange(Built.Actor.Garments);
        actor.Items.AddRange(Built.Actor.Items);
        Actor = _own.Attach(actor);
        return moves;
    }

    /// <summary>It stands again after a fall: at once, else it gets up (<see cref="BattleFigure.Rise"/>).</summary>
    public void Rise(bool atOnce)
    {
        if (atOnce)
            Moves = Begin();
        else
            Moves.Rise();
    }

    /// <summary>Whether it is further from its place than a step.</summary>
    public bool Away => !Fled && _away.Length() > Step * BattleView.Metre * Place.Scale / Size;

    /// <summary>Whether it fell away from its place and lies there (GM5-176).</summary>
    public bool Lies => _lies is not null;

    /// <summary>Where it lies or comes to lie on a stage of this size, px; not fallen, where it is.</summary>
    public Vector2 Spot(float width, float height) => _lies is { } lies ? lies.To * new Vector2(width, height) : Feet(height, settled: false);

    /// <summary>
    /// It falls where it is, away from its place, and comes to lie within <paramref name="seconds"/> at <paramref name="spot"/>, px of
    /// a stage of this size. It stays there until <see cref="ComeHome"/>, wherever its place goes meanwhile.
    /// </summary>
    public void LieAt(Vector2 spot, double seconds, float width, float height)
    {
        var stage = new Vector2(width, height);
        (_lies, _fallen, _returns) = ((_at / stage, spot / stage, seconds), 0, null);
        // (With its body, whatever way it was on.)
        Go(_away, seconds, TimingFunction.EaseOut, beside: true);
    }

    /// <summary>It goes back to its place, <paramref name="after"/> seconds from now and within <paramref name="seconds"/>: whoever was raised away from it.</summary>
    public void ComeHome(double after, double seconds) => _returns = (after, seconds);

    /// <summary>Its place; <paramref name="glides"/>: it goes there, else it is there at once.</summary>
    public void Stand(BattlePlace place, bool glides)
    {
        if (_placed && glides)
        {
            (_from, _fromScale) = Place;
            _moved = 0;
        }
        else
            _moved = BeatTimes.Move;
        if (!_placed)
            _at = place.Ground;
        (_to, _toScale, _placed) = (place.Ground, place.Scale, true);
    }

    /// <summary>
    /// It leaves its place by <paramref name="way"/> px (zero: it comes back) within <paramref name="seconds"/>.
    /// <paramref name="beside"/>: its body comes there itself, also from where its leap took it; else it is as far behind that as at its place.
    /// </summary>
    public void Go(Vector2 way, double seconds, TimingFunction easing, bool beside = false)
    {
        _way = (_away, way, _beside, beside ? 1 : 0, seconds, easing);
        _gone = 0;
    }

    /// <summary>It turns to look along <paramref name="way"/> (px on the stage); none: as it stands.</summary>
    public void Look(Vector2? way)
    {
        if (way is not { } along)
        {
            _yawTo = Rests;
            return;
        }
        var there = BattleView.GroundAt(along, 1, 1) - BattleView.GroundAt(Vector2.Zero, 1, 1);
        if (there.LengthSquared() > 0)
            _yawTo = MathF.Atan2(there.X, there.Z) * 180 / MathF.PI;
    }

    /// <summary>A miss: a step aside and back.</summary>
    public void Dodge() => _dodged = 0;

    /// <summary>It joins the battle: it grows to its size.</summary>
    public void Appear() => _grown = 0;

    /// <summary>It runs from the battle: off the stage <paramref name="width"/> px wide, also whoever is dazed (GM5-196).</summary>
    public void Flee(float width, double seconds)
    {
        Fled = true;
        Moves.Stunned = false;
        Moves.Fleeing = true;
        Go(new(-_side * width * .6f, 0), seconds, TimingFunction.EaseIn);
    }

    /// <summary>Everything it was doing is over at once.</summary>
    public void Still()
    {
        (_moved, _dodged, _grown) = (BeatTimes.Move, BeatTimes.Dodge, BeatTimes.Appear);
        _gone = _way.Takes;
        _away = _way.To;
        // (Whoever lies away from its place stays there.)
        _fallen = double.PositiveInfinity;
        _returns = null;
        if (!Moves.Fallen)
            _lies = null;
        if (!Fled)
        {
            _away = default;
            _way = default;
            _way.Easing = TimingFunction.Linear;
            _way.WasBeside = _way.Beside = _lies is null ? 0 : 1;
            _yawTo = Rests;
        }
        (_yaw, _beside) = (_yawTo, _way.Beside);
        Moves.Finish();
    }

    /// <summary>Goes on by <paramref name="seconds"/> of the stage's clock, on a stage of this size.</summary>
    public void Advance(double seconds, float width, float height)
    {
        if (!_placed)
            return;
        _moved = Math.Min(BeatTimes.Move, _moved + seconds);
        _dodged = Math.Min(BeatTimes.Dodge, _dodged + seconds);
        _grown = Math.Min(BeatTimes.Appear, _grown + seconds);
        _gone = Math.Min(_way.Takes, _gone + seconds);
        var share = _way.Takes <= 0 ? 1 : _way.Easing.Apply((float)(_gone / _way.Takes));
        (_away, _beside) = (Vector2.Lerp(_way.From, _way.To, share), float.Lerp(_way.WasBeside, _way.Beside, share));
        if (_returns is { } home && (_returns = (home.In - seconds, home.Takes)) is { In: <= 0 })
        {
            Moves.Play(BattleMove.Return);
            _away = _at - Place.At;
            Go(Vector2.Zero, home.Takes, TimingFunction.EaseInOut);
            Look(null);
            (_lies, _returns) = (null, null);
        }
        var turn = _yawTo - _yaw;
        _yaw += Math.Clamp(turn, -(float)seconds * Turns, (float)seconds * Turns);

        var (at, scale) = Place;
        var dodge = (float)(_dodged / BeatTimes.Dodge);
        dodge = dodge < DodgeOut ? dodge / (float)DodgeOut : (1 - dodge) / (1 - (float)DodgeOut);
        _at = at + _away + new Vector2(-_side * DodgeStep.X, DodgeStep.Y) * dodge;
        if (_lies is { } lies)
        {
            _fallen = Math.Min(lies.Takes, _fallen + seconds);
            _at = Vector2.Lerp(lies.From, lies.To, lies.Takes <= 0 ? 1 : TimingFunction.EaseOut.Apply((float)(_fallen / lies.Takes))) * new Vector2(width, height);
        }
        var grown = _grown >= BeatTimes.Appear ? 1 : float.Lerp(Small, 1, (float)Grows.Evaluate(_grown / BeatTimes.Appear, false));
        var size = new Vector3(BattleView.FigureScale(scale / Size, height) * grown);
        _place.SetLocal(BattleView.GroundAt(_at, width, height), Quaternion.Identity, size);
        _home.SetLocal(BattleView.GroundAt(at, width, height), Quaternion.Identity, size);
        // (Whichever way it looks, its leap lies along the stage: it turns where its body stands, not about the place it leapt from.)
        var facing = Quaternion.CreateFromAxisAngle(Vector3.UnitY, _yaw * MathF.PI / 180);
        _facing.SetLocal(new Vector3(Leapt, 0, 0) + Vector3.Transform(new Vector3(0, 0, (float)Moves.Back * _drawn), facing), facing, new Vector3(_drawn));
    }

    public void Dispose()
    {
        _place.Remove();
        _home.Remove();
        Built.Dispose();
    }
}
