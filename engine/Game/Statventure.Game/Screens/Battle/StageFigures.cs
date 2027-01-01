using System.Numerics;
using Statventure.Animation;
using Statventure.Core;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.UI;
using Statventure.UI.Dom;
using Statventure.UI.Style;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>
/// The stage's 3D part (GM5 step C4): the ground, a figure for every fighter where its plate stands (<see cref="StageFigure"/>),
/// the rings under whoever has the turn and under the target, one scene seen by a camera that never moves
/// (<see cref="BattleView"/>). It is told what <see cref="BattleStage"/> shows, and moves on its clock. Without a window there
/// is none, and the stage is its plates alone. A fighter whose figure can't be built stands as its plate, which the log says.
/// <para><b>For the effects (D1–D4):</b> <see cref="Scene"/> and each fighter's figure (<see cref="Of"/>: its place, its
/// sockets) are where they hang; when, <see cref="BattleShow.Cued"/> says.</para>
/// </summary>
sealed class StageFigures : IDisposable
{
    /// <summary>The colours of the rings, as the old page had them: whose turn it is and the target, on the hero's side and on the other.</summary>
    static readonly Palette AllysTurn = Ring("#ffe296"), EnemysTurn = Ring("#ff886c"), AllyTargeted = Ring("#9fe0a8"), EnemyTargeted = Ring("#ffd56a");

    /// <summary>The rings' radii, metres: the turn's within the target's.</summary>
    static readonly (float Inner, float Outer) Turn = (.33f, .4f), Target = (.46f, .52f);

    /// <summary>How the rings swell and shrink: seconds, and how much (<c>battle-current-ring</c>, <c>battle-target-ring</c>).</summary>
    const double TurnBeats = 1.6, TargetBeats = 1.1;
    const float TurnSwells = .12f, TargetSwells = .1f;

    /// <summary>Apart from each other's breathing by this share of a loop from one fighter to the next (the golden section: never two alike).</summary>
    const double Apart = .618;
    const double Breath = 2;

    readonly GpuDevice _device;
    readonly SurfaceViews _surfaces;
    readonly UiElement _surface, _restSurface;
    readonly Func<VirtualFileSystem?> _data;
    readonly Dictionary<string, StageFigure> _figures = [];
    readonly Dictionary<string, float> _sizes = [];
    readonly ModelShelf _shelf;
    readonly StageFaces _faces;
    readonly StagePace _pace;
    (VirtualFileSystem Data, StateMachineDefinition Machine, IReadOnlyList<AnimationClip> Clips, LookData Looks)? _library;
    // The data that has no figures, which was said.
    VirtualFileSystem? _without;
    View3D? _view, _rest;
    SceneView? _scene;
    readonly List<Model> _own = [];
    ModelInstance? _ground;
    (SceneNode Node, ModelInstance[] Rings)? _turn, _target;
    string? _turnOf, _targetOf;
    // Who has the turn, as it is shown, and what stuns them. They may act until it is over: only then are they dazed to see (GM5-200).
    string? _acts;
    readonly List<TimedEffect> _stuns = [];
    double _clock;
    (float Width, float Height) _size;

    public StageFigures(GpuDevice device, SurfaceViews surfaces, UiDocument document, Func<VirtualFileSystem?> data, StagePace pace)
    {
        _device = device;
        _surfaces = surfaces;
        _data = data;
        _pace = pace;
        // What nobody uses is given back at once: a battle's models are many, and the next one's are others.
        _shelf = new(device) { Bound = 0 };
        _faces = new(device, surfaces);
        Effects = new(device, this);
        _surface = document.QuerySelector("#battle-figures")!;
        _restSurface = document.QuerySelector("#battle-figures-rest")!;
        Light = new(document, document.QuerySelector("#battle-scenery")!);
    }

    /// <summary>What is seen of blows, statuses, reactions and falls (step D1).</summary>
    public StageEffects Effects { get; }

    /// <summary>What a strong spell throws on sky and ground (GM7 step D2).</summary>
    public StageLight Light { get; }

    /// <summary>The data the figures come from; none before the first battle.</summary>
    internal VirtualFileSystem? Data => _library?.Data;

    /// <summary>Every fighter's figure.</summary>
    internal IReadOnlyCollection<StageFigure> All => _figures.Values;

    /// <summary>The scene, while a battle is fought.</summary>
    public SceneView? Scene => _scene;

    /// <summary>The stage without whoever fades (the tests').</summary>
    internal View3D? Rest => _rest;

    /// <summary>The clips' own times, once they are read.</summary>
    public BeatTimes? Times { get; private set; }

    /// <summary>The figure of a fighter, if it has one.</summary>
    public StageFigure? Of(string? fighter) => fighter is null ? null : _figures.GetValueOrDefault(fighter);

    static Palette Ring(string colour) => new(new Dictionary<string, string> { [StageGround.RingSlot] = colour });

    /// <summary>Where the feet of a fighter's body are seen now, px of the stage (<see cref="StageFigure.Feet"/>); null without a figure.</summary>
    public Vector2? FeetOf(string fighter, bool settled) => Of(fighter)?.Feet(_size.Height, settled);

    /// <summary>How large a fighter is beside the average man (1 without a figure).</summary>
    public float SizeOf(string fighter) => Of(fighter)?.Size ?? 1;

    /// <summary>
    /// The newer clips the stage plays, if the library has them: <see cref="BattleFigure.GetsUp"/> (GM5-92; else whoever is raised
    /// stands at once) and <see cref="WeaponMoves.BothHandsThrust"/> (GM5-144; else a spear in both hands is swung).
    /// </summary>
    public HashSet<string> Newer { get; } = [];

    /// <summary>Whether a newer clip is played.</summary>
    public bool Plays(string clip) => Newer.Contains(clip) && _library?.Clips.Any(has => has.Name == clip) == true;

    /// <summary>How long <paramref name="fighter"/> takes to stand if it is raised now, seconds: until it lies there, and up; 0: at once.</summary>
    public double RisesIn(string fighter) => Of(fighter) is { Moves: { Fallen: true } moves } && Plays(BattleFigure.GetsUp) ? moves.Falls + Times!.At(BattleFigure.GetsUp, "stands") : 0;

    /// <summary>The same until it can fight on: whoever fell away from its place goes back there first (GM5-176).</summary>
    public double ReadyIn(string fighter) => RisesIn(fighter) + (Of(fighter) is { Lies: true } ? Times!.At("return", "land") : 0);

    /// <summary>Whoever runs as <paramref name="fighter"/> flees: all of its side who stand.</summary>
    internal IEnumerable<StageFigure> RunWith(string? fighter) => Of(fighter) is { } first ? _figures.Values.Where(each => each.Side == first.Side && !each.Moves.Fallen) : [];

    /// <summary>
    /// Makes ready whoever acts in <paramref name="beat"/>, which is next, and says how long that still takes, seconds: whoever evades, guards or
    /// flees first ends whatever holds them up, so that what is heard and seen of it begins with the leap, the guard or the run (GM5-195, GM5-197).
    /// Nobody guards or leaps behind their place: from an evade they come forward first. A party runs together: it waits for the last of them (GM5-198).
    /// </summary>
    public double MakeReady(BattleBeat beat)
    {
        // (On a stage without a size, hidden by a mod's sheet, nobody moves: nothing would ever be over.)
        if (_size.Width <= 0)
            return 0;
        if (beat.Kind == BeatKind.Flight)
            return RunWith(beat.Fighter).Select(each => each.Moves.RunsIn).DefaultIfEmpty().Max();
        if (beat.Opening is not StanceTaken { Stance: var stance } || Of(beat.Fighter)?.Moves is not { } moves)
            return 0;
        if (stance == Stance.Guard && moves.Stance == Stance.Evade)
            moves.Take(Stance.None);
        return moves.TakesIn(stance);
    }

    // ---------- Who is there ----------

    /// <summary>Everything a battle needs that isn't a fighter; false: the data has it not.</summary>
    bool Open(VirtualFileSystem data)
    {
        if (_without == data)
            return false;
        if (_library?.Data != data)
            try
            {
                var machine = StateMachineDefinition.Load(data, BattleFigure.MachinePath);
                var clips = AnimationClip.AllOf(data, LiveHeroViews.ClipsPath);
                _library = (data, machine, clips, LookData.Read(data));
                Times = new(clips);
            }
            catch (Exception problem) when (problem is DataFileException or FileNotFoundException)
            {
                Log.Warning("Battle", $"no figures on the stage: {problem.Message}");
                _without = data;
                return false;
            }
        if (_scene is not null)
            return true;
        RenderStyle style;
        try
        {
            style = GameStyle.Load(data);
        }
        catch (DataFileException problem)
        {
            Log.Warning("Battle", $"the game's look can't be read ({problem.Message}): the stage takes the engine's own");
            style = new RenderStyle();
        }
        _view = new(_device) { Style = style.Cel, Sun = style.SunLight, Camera = BattleView.Camera() };
        _scene = new(_view);
        _ground = _scene.Root.Add("ground").Instance(Own(StageGround.Plain()), scenery: true);
        _turn = Rings("turn", Turn, AllysTurn, EnemysTurn);
        _target = Rings("target", Target, AllyTargeted, EnemyTargeted);
        _surfaces.Show(_surface, _view);
        return true;
    }

    Model Own(ModelData data)
    {
        var model = Model.Create(_device, data);
        _own.Add(model);
        return model;
    }

    // A ring in the colours of both sides, each under a node of its own.
    (SceneNode, ModelInstance[]) Rings(string name, (float Inner, float Outer) radii, Palette party, Palette enemies)
    {
        var node = _scene!.Root.Add(name);
        node.Hidden = true;
        var model = Own(StageGround.Ring(radii.Inner, radii.Outer));
        return (node, [node.Add("party").Instance(model, party), node.Add("enemies").Instance(model, enemies)]);
    }

    /// <summary>A figure for <paramref name="fighter"/>, standing as the battle has it.</summary>
    /// <param name="hero">The open character's own look.</param>
    public void Add(Battle battle, Fighter fighter, LookHero? hero)
    {
        if (_figures.ContainsKey(fighter.Id) || _data() is not { } data || !Open(data) || StageLooks.Of(fighter, hero, _library!.Value.Looks) is not { } look)
            return;
        HeroFigure built;
        try
        {
            built = Build(data, look, WornGear.Of(battle.Rules.Items, fighter.Sheet.Gear), fighter);
        }
        catch (Exception problem) when (problem is LookRefusedException or DataFileException)
        {
            Log.Warning("Battle", $"no figure for {fighter.Name}: {problem.Message}");
            return;
        }
        var (_, machine, clips, _) = _library!.Value;
        var moves = BattleBeat.MovesOf(battle, fighter, Plays(WeaponMoves.BothHandsThrust));
        var model = built.Actor.Model.Data;
        var (size, drawn) = (1f, 1f);
        if (look.Mannequin is null)
            size = SizeOf(built.Plan.Body, model);
        else
        {
            if (_library.Value.Looks.Bodies.GetValueOrDefault(look.Look.Body)?.Model is { } body)
                size = SizeOf(body, null);
            // Head and all it is as high as the average man times its size.
            drawn = size * BattleView.Man / Portraits.HeightOf(model.RestPoints(Matrix4x4.Identity));
        }
        var figure = new StageFigure(_scene!.Root, fighter, built, size, drawn, node =>
        {
            var animator = BattleFigure.AnimatorOf(new AnimationStack(built.Skeleton), machine, clips, built.Plan.ItemSize);
            var figure = new BattleFigure(animator, node, moves);
            animator.Advance(_figures.Count * Apart % 1 * Breath);
            return figure;
        });
        _figures.Add(fighter.Id, figure);
        Log.Info("Battle", $"{fighter.Name} on the stage: {look.Mannequin ?? look.Look.Body}{WornGear.Said(built.Plan.Items.Count > 0 ? new FigureGear { Items = built.Plan.Items } : null)}");
    }

    HeroFigure Build(VirtualFileSystem data, StageLook look, FigureGear gear, Fighter fighter)
    {
        HeroFigure Holding(FigureGear? gear) => look.Mannequin is { } mannequin ? HeroFigure.Mannequin(_device, data, mannequin, gear, _shelf) : HeroFigure.Build(_device, data, look.Look, gear, _shelf);
        try
        {
            return Holding(gear);
        }
        catch (Exception problem) when (gear.Items.Count > 0 && problem is LookRefusedException or DataFileException or ArgumentException)
        {
            // The look alone refused as before, else the figure without what it can't hold.
            var alone = Holding(null);
            Log.Warning("Battle", $"{fighter.Name}: the gear can't be shown: {problem.Message}");
            return alone;
        }
    }

    // A body's height at rest, beside the average man's, measured once for each body; one that isn't there to be measured is a man's.
    float SizeOf(string body, ModelData? model)
    {
        if (_sizes.TryGetValue(body, out var size))
            return size;
        try
        {
            size = Portraits.HeightOf((model ?? ModelData.Load(Data!, body)).RestPoints(Matrix4x4.Identity)) / BattleView.ManBody;
        }
        catch (Exception problem) when (problem is DataFileException or FileNotFoundException)
        {
            Log.Warning("Battle", $"a figure's size can't be measured: {problem.Message}");
            size = 1;
        }
        return _sizes[body] = size;
    }

    /// <summary>The faces of the turn list and the cards (<see cref="StageFaces"/>), after either was written.</summary>
    public void ShowFaces(IEnumerable<UiElement> portraits)
    {
        if (_view is { } view)
            _faces.Show(portraits, Of, view);
    }

    /// <summary>The faces (the tests').</summary>
    internal StageFaces Faces => _faces;

    /// <summary>A fighter is gone.</summary>
    public void Remove(string fighter)
    {
        Effects.Remove(fighter);
        if (_figures.Remove(fighter, out var figure))
            figure.Dispose();
    }

    /// <summary>The battle was left: nothing is held any more.</summary>
    public void Clear()
    {
        foreach (var fighter in _figures.Keys.ToList())
            Remove(fighter);
        _acts = null;
        _stuns.Clear();
        _faces.Clear();
        if (_view is null)
            return;
        _surfaces.Hide(_surface);
        EndFade();
        Effects.Clear();
        _view.Dispose();
        _rest?.Dispose();
        foreach (var model in _own)
            model.Dispose();
        _own.Clear();
        (_view, _rest, _scene, _ground, _turn, _target) = (null, null, null, null, null, null);
    }

    // ---------- What is shown ----------

    /// <summary>The place of a fighter; <paramref name="glides"/>: it goes there as its plate does.</summary>
    public void Stand(string fighter, BattlePlace place, bool glides) => Of(fighter)?.Stand(place, glides);

    /// <summary>The stage's size, px.</summary>
    public void Fit(float width, float height) => _size = (width, height);

    /// <summary>Whose turn it is and who is the target: their rings.</summary>
    public void Mark(string? turn, string? target) => (_turnOf, _targetOf) = (turn, target);

    /// <summary>
    /// What a moment of a beat does to the figures. Skipped, nothing moves: <see cref="Settle"/> puts everybody where the
    /// battle has them.
    /// </summary>
    public void Cued(BattleBeat beat, Cue cue, BattleStage stage)
    {
        var figure = Of(beat.Fighter);
        if (cue.Kind == CueKind.Begins && beat.TurnOver)
            EndTurn();
        switch (cue.Kind)
        {
            case CueKind.Begins when beat.Kind == BeatKind.Flight:
                foreach (var each in RunWith(beat.Fighter))
                    each.Flee(_size.Width, BeatTimes.FlightRun);
                break;
            case CueKind.Begins:
                if (figure is not null)
                    Begins(beat, figure, stage);
                break;
            case CueKind.Strikes when figure is not null:
                figure.Moves.Play(beat.Parts[cue.Part].OffHand && !beat.Ranged ? BattleMove.OffHandAttack : BattleMove.Attack);
                break;
            // (Whoever fell there stays: GM5-176.)
            case CueKind.Returns when figure is { Lies: false }:
                figure.Moves.Play(BattleMove.Return);
                figure.Go(Vector2.Zero, At(stage, "return", "land"), TimingFunction.EaseInOut);
                figure.Look(null);
                break;
            case CueKind.Shows:
                foreach (var e in beat.Parts[cue.Part].Events)
                    Seen(e, beat, beat.Parts[cue.Part]);
                if (beat.Ranged && cue.Part == beat.Parts.Count - 1)
                    figure?.Look(null);
                break;
        }
    }

    static double At(BattleStage stage, string clip, string marker) => stage.Show.Times.At(clip, marker);

    void Begins(BattleBeat beat, StageFigure figure, BattleStage stage)
    {
        switch (beat.Kind)
        {
            case BeatKind.Attack:
                figure.Moves.Weapon = beat.Moves!;
                var way = stage.WayOf(beat);
                figure.Look(way.Seen);
                if (beat.Ranged)
                    break;
                figure.Moves.Play(BattleMove.Advance);
                figure.Go(way.Goes, At(stage, "advance", "step2"), TimingFunction.EaseInOut, beside: true);
                break;
            case BeatKind.Item:
                figure.Moves.Play(BattleMove.Item);
                break;
            case BeatKind.Drink:
                figure.Moves.Play(BattleMove.Drink);
                break;
            case BeatKind.Skill:
                figure.Moves.Play(BattleMove.Skill);
                break;
            case BeatKind.Meditate:
                figure.Moves.Play(BattleMove.Meditate);
                break;
            case BeatKind.Stumble:
                figure.Moves.Play(BattleMove.Stumble);
                break;
            case BeatKind.Stance when beat.Opening is StanceTaken taken:
                figure.Moves.Take(taken.Stance);
                break;
        }
    }

    // Where one who falls beside its foe lies: out of the others' way, who lie or stand there, have their places there or come to that foe next.
    Vector2 SpotFor(StageFigure falls, StageFigure? foe)
    {
        BattlePlaces.Body Of(StageFigure figure) => new(figure.Spot(_size.Width, _size.Height), figure.Side, BattleView.Metre * figure.Place.Scale);
        var others = _figures.Values.Where(other => other != falls && !other.Fled).ToList();
        var next = foe is null ? [] : others.Where(other => other.Side == falls.Side && !other.Moves.Fallen).Select(other => BattleStage.StandsAt(other.Place.At, other.Place.Scale, foe.Place.At, BattleStage.ReachOf("")));
        return BattlePlaces.SpotOf(Of(falls), [.. others.Where(other => other.Moves.Fallen).Select(Of)], [falls.Place.At, .. others.Select(other => other.Place.At), .. next], _size.Height);
    }

    // One thing that happened, on the figure it happened to.
    void Seen(BattleEvent e, BattleBeat beat, BeatPart part)
    {
        switch (e)
        {
            // (Whoever strikes doesn't flinch in the middle of it; whoever falls of it, the next event says so.)
            case HpLost { Amount: > 0 } lost when lost.Fighter != beat.Fighter:
                Of(lost.Fighter)?.Moves.Play(part.Blow is StrikeLanded { Critical: true } landed && landed.Target == lost.Fighter ? BattleMove.CriticalHurt : BattleMove.Hurt);
                break;
            case StrikeMissed missed:
                Of(missed.Target)?.Dodge();
                break;
            case Fell fell when Of(fell.Fighter) is { } fallen:
                Freed(fell.Fighter);
                fallen.Moves.Fall();
                // Beside its foe it lies there (GM5-176).
                if (fallen.Away)
                    fallen.LieAt(SpotFor(fallen, beat.Aim is { } aim ? Of(aim) : null), Times!.At("death", "fall"), _size.Width, _size.Height);
                break;
            case RoseAgain rose when Of(rose.Fighter) is { Moves.Fallen: true } raised:
                Raise(raised, atOnce: !Plays(BattleFigure.GetsUp));
                break;
            case TurnBegan began when Of(began.Fighter) is { } starts:
                // What it took lasts until its next turn. (And a daze: whoever loses a turn may have the next one in the same breath.)
                _acts = began.Fighter;
                starts.Moves.Stunned = false;
                starts.Moves.Take(Stance.None);
                break;
            case EffectBegan began when DazesLater(began.Fighter, began.Effect.Effect):
                _stuns.Add(began.Effect);
                break;
            case EffectBegan began when Stuns(began.Effect.Effect):
                if (Of(began.Fighter) is { } stunned)
                    stunned.Moves.Stunned = true;
                break;
            case EffectEnded ended:
                Freed(ended.Fighter, ended.Effect.Key);
                break;
            case EffectCured cured:
                Freed(cured.Fighter, cured.Effect.Key);
                break;
            case Summoned came when Of(came.Fighter) is { } newcomer:
                newcomer.Hidden = false;
                newcomer.Appear();
                break;
            case BattleEnded { Outcome: BattleOutcome.Victory }:
                foreach (var each in _figures.Values)
                    if (each.Fighter.Side == BattleSide.Party)
                        each.Moves.Play(BattleMove.Victory);
                break;
        }
    }

    // Whoever is raised stands up where it lies, and goes home first if that isn't its place (GM5-176).
    void Raise(StageFigure figure, bool atOnce)
    {
        var stands = atOnce ? 0 : RisesIn(figure.Fighter.Id);
        figure.Rise(atOnce);
        if (figure.Lies)
            figure.ComeHome(stands, Times!.At("return", "land"));
    }

    static bool Stuns(BattleEffect effect) => effect is BattleEffect.Stun || effect is BattleEffect.Status status && status.Parts.OfType<BattleEffect.Stun>().Any();

    /// <summary>Whether <paramref name="effect"/> dazes <paramref name="fighter"/> in its own turn: nothing of that is seen on it before the turn is over (GM5-200).</summary>
    internal bool DazesLater(string fighter, BattleEffect effect) => fighter == _acts && Stuns(effect);

    // What stunned whoever has the turn is over (without a key: all of it) before it was seen.
    void Freed(string fighter, string? of = null)
    {
        if (fighter == _acts)
            _stuns.RemoveAll(stun => of is null || stun.Key == of);
    }

    // Whoever had the turn is dazed by what stunned them in it.
    void EndTurn()
    {
        if (Of(_acts) is { } dazed)
            foreach (var stun in _stuns)
            {
                dazed.Moves.Stunned = true;
                Effects.Bear(dazed.Fighter.Id, stun);
            }
        _acts = null;
        _stuns.Clear();
    }

    /// <summary>
    /// Nothing is left to show: everybody stands, lies or is dazed as the battle has it. <paramref name="still"/>: at once, so
    /// that nothing moves; else what goes on (a way back, a fall) goes on.
    /// </summary>
    public void Settle(Battle battle, bool still)
    {
        _acts = battle.Current?.Id;
        _stuns.Clear();
        if (battle.Current is { Stunned: true } acts)
            _stuns.AddRange(acts.Effects.Where(timed => Stuns(timed.Effect)));
        foreach (var figure in _figures.Values)
        {
            var fighter = figure.Fighter;
            figure.Hidden = false;
            if (fighter.Alive && figure.Moves.Fallen)
                Raise(figure, atOnce: true);
            // (Whoever has gone home isn't fallen; no longer in the battle's eyes, it is on its way out.)
            if (!fighter.Alive && fighter.IsHero)
                figure.Moves.Fall();
            var dazed = fighter.Stunned && fighter.Id != _acts;
            if (figure.Moves.Stunned != dazed)
                figure.Moves.Stunned = dazed;
            figure.Moves.Take(fighter.Stance);
            if (battle.Outcome == BattleOutcome.Escaped && fighter is { Side: BattleSide.Party, Alive: true } && !figure.Fled)
                figure.Flee(_size.Width, BeatTimes.FlightRun);
            if (still)
                figure.Still();
        }
    }

    /// <summary>Moves on by <paramref name="seconds"/> of the frame, at the stage's pace.</summary>
    public void Advance(double seconds)
    {
        if (_scene is null || _size.Width <= 0)
            return;
        Move(seconds * _pace.Rate);
        _scene.Rate = _pace.Rate;
        _scene.Advance(seconds);
    }

    /// <summary>The figures on their ways and the rings, <paramref name="seconds"/> of the stage's clock later.</summary>
    internal void Move(double seconds)
    {
        _clock += seconds;
        foreach (var figure in _figures.Values)
            figure.Advance(seconds, _size.Width, _size.Height);
        Mark(_turn!.Value, _turnOf, TurnBeats, TurnSwells);
        Mark(_target!.Value, _targetOf, TargetBeats, TargetSwells);
    }

    /// <summary>The animators' events of this frame.</summary>
    public void Dispatch(UiEventLoop loop) => ((IUiFrameClient?)_scene)?.DispatchFrameEvents(loop);

    void Mark((SceneNode Node, ModelInstance[] Rings) ring, string? fighter, double beats, float swells)
    {
        var under = Of(fighter);
        ring.Node.Hidden = under is null or { Hidden: true } or { Fled: true };
        if (ring.Node.Hidden)
            return;
        var (at, scale) = under!.Place;
        var swollen = 1 + swells * (.5f - .5f * MathF.Cos((float)(_clock / beats * Math.Tau)));
        ring.Node.SetLocal(BattleView.GroundAt(at, _size.Width, _size.Height), Quaternion.Identity, new Vector3(BattleView.FigureScale(scale, _size.Height) * swollen));
        var party = under.Fighter.Side == BattleSide.Party;
        ring.Rings[0].Node!.Hidden = !party;
        ring.Rings[1].Node!.Hidden = party;
    }

    /// <summary>
    /// <paramref name="gone"/> are seen with <paramref name="share"/> of themselves. A figure can't be drawn half through, so
    /// the stage is drawn twice, without them and over it with them, and that picture fades (which is what blending would give).
    /// </summary>
    public void Fade(IReadOnlyCollection<string> gone, double share)
    {
        if (_view is null)
            return;
        if (gone.Count == 0)
        {
            EndFade();
            return;
        }
        if (_rest is null)
            _rest = new(_device) { Style = _view.Style, Sun = _view.Sun, Camera = BattleView.Camera() };
        if (_restSurface.HasAttribute("hidden"))
        {
            _restSurface.RemoveAttribute("hidden");
            _surfaces.Show(_restSurface, _rest);
        }
        _rest.Items = [.. _view.Items.Where(item => !gone.Any(fighter => Of(fighter)?.Actor == item.Group))];
        // (In both, so that they don't fade with the figure.)
        _rest.Particles = _view.Particles;
        _surface.SetStyle("opacity", share.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>The camera a little aside, px of the stage: what a heavy blow does (<see cref="StagePart.Shake"/>).</summary>
    internal void Shake(Vector2 px)
    {
        foreach (var view in new[] { _view, _rest })
            if (view is not null)
                BattleView.Look(view.Camera, px, _size.Height);
    }

    /// <summary>Sky and ground in this light (<see cref="StagePart.Light"/>); without a share: in their own.</summary>
    internal void Shine(StageLight.Seen light) => Light.Show(light, _ground);

    void EndFade()
    {
        if (_restSurface.HasAttribute("hidden"))
            return;
        _restSurface.SetAttribute("hidden", "");
        _surfaces.Hide(_restSurface);
        _surface.SetStyle("opacity", "1");
        _rest!.Items = [];
        _rest.Particles = [];
    }

    public void Dispose()
    {
        Clear();
        Effects.Dispose();
        _faces.Dispose();
        _shelf.Dispose();
    }
}
