using System.Numerics;
using Statventure.Animation;
using Statventure.Game.Data.Battles;
using Statventure.Scene;

namespace Statventure.Game.Figures;

/// <summary>What a fighter's figure plays once (<see cref="BattleFigure.Play"/>).</summary>
public enum BattleMove
{
    /// <summary>The dash to a foe and the hop back: the stage moves the figure's place meanwhile, the clips have no movement of their own.</summary>
    Advance, Return,
    /// <summary>The blow of the weapon it holds (<see cref="WeaponMoves.Attack"/>), and that of the one in its left hand.</summary>
    Attack, OffHandAttack,
    Cast, Skill, Item, Drink, Meditate, Victory,
    Hurt, CriticalHurt, Stumble,
}

/// <summary>
/// A fighter's figure in battle (GM5 step B1; Docs/Game/Combat.md, "How it works", step B1): it plays what it is told by the
/// humanoids' battle machine (<see cref="MachinePath"/>), says when each marker of the clip comes and when it is done, and
/// carries the figure through <c>evade</c>'s leap. The stage tells it what the rules reported, one beat after another; it
/// knows nothing of the rules but a weapon's moves and a fighter's stance.
/// <para>
/// A move goes over whatever the figure stands in, and it stands in that again when the move is over: its weapon's hold, the
/// guard or the evade it has taken, dazed, fleeing. A new move ends the one before it.
/// </para>
/// </summary>
public sealed class BattleFigure
{
    /// <summary>The humanoids' battle machine, beside the figures' own (<see cref="LiveHeroViews.MachinePath"/>), on the same clips (<see cref="LiveHeroViews.ClipsPath"/>).</summary>
    public const string MachinePath = "models/humanoid/machines/battle";

    /// <summary>How far <c>evade</c> leaps back, in metres of the figure's place, evenly between its markers <c>leap</c> and <c>land</c> (approved with the clip).</summary>
    public const double Leap = 0.85;

    /// <summary>The clip whoever is raised gets up by (<see cref="Rise"/>), which not every library has.</summary>
    public const string GetsUp = "rise";

    const string Base = "base", Action = "action", Guard = "guard", Evade = "evade", EvadeHold = "evade-hold", EvadeReturn = "evade-return", Death = "death";

    /// <summary>Seconds: longer than any clip, and next to nothing.</summary>
    const double PastAll = 3, Blink = 1e-4;

    readonly StateMachine _machine;
    readonly SceneNode _node;
    WeaponMoves _weapon;
    Playing? _playing;
    Carried? _carried;

    /// <summary>What it was last told to play: until its state is entered, nothing the machine says is about it.</summary>
    sealed class Playing(string layer, string state, string? until, Action<string>? marker)
    {
        public string Layer { get; } = layer;
        public string State { get; } = state;
        /// <summary>The marker it is done at (null: when its state gives way to another).</summary>
        public string? Until { get; } = until;
        public Action<string>? Marker { get; } = marker;
        /// <summary>When its clip began on the animator's clock; a clip of the same name fading out before it began at another time.</summary>
        public double? Start { get; set; }
        public TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>The figure's way through a clip that leaps: from where it was to where it lands, evenly between two times of the clip.</summary>
    sealed record Carried(AnimationStrip Strip, double From, double To, double Leaves, double Lands)
    {
        public double At(double time) =>
            From + (To - From) * Math.Clamp((Strip.ClipTimeAt(Math.Clamp(time, Strip.Start, Strip.End)) - Leaves) / (Lands - Leaves), 0, 1);
    }

    /// <summary>
    /// A figure played by <paramref name="animator"/> (<see cref="AnimatorOf"/>) and hanging on <paramref name="node"/>, whose
    /// place is this figure's own: a child of the node the stage places and turns, moved along the way that one faces. It
    /// already holds <paramref name="weapon"/> on its first frame.
    /// </summary>
    public BattleFigure(Animator animator, SceneNode node, WeaponMoves weapon)
    {
        Animator = animator;
        _machine = animator.Machine ?? throw new ArgumentException("a battle figure's animator plays the battle's machine", nameof(animator));
        _node = node;
        _weapon = weapon;
        _machine.SetInt("stance", (int)weapon.Hold);
        // The hold taken and eased in before anyone looks; what the machine said of it is nobody's.
        animator.Advance(1);
        animator.Advance(1);
        animator.DispatchEvents();
        animator.Advanced += Carry;
        animator.StateChanged += OnState;
        animator.Event += OnMarker;
    }

    /// <summary>
    /// An animator of the battle's machine on a figure's stack (<see cref="HeroFigure.Actor"/>'s), its clips from the family's
    /// library, bound at the size its race's items have in the hand (<see cref="FigurePlan.ItemSize"/>).
    /// </summary>
    public static Animator AnimatorOf(AnimationStack stack, StateMachineDefinition machine, IReadOnlyList<AnimationClip> clips, double itemSize = 1) =>
        new(stack, new StateMachine(machine, stack, name => new ClipBinding(clips.First(c => c.Name == name), stack.Skeleton, itemSize)));

    public Animator Animator { get; }

    /// <summary>The weapon it holds: another one is taken into its hold smoothly.</summary>
    public WeaponMoves Weapon
    {
        get => _weapon;
        set
        {
            _weapon = value;
            _machine.SetInt("stance", (int)value.Hold);
        }
    }

    /// <summary>Whether something it was told to play is still going on.</summary>
    public bool Busy => _playing is not null;

    /// <summary>How far back from its place it stands, in metres (<see cref="Leap"/> once it has evaded).</summary>
    public double Back { get; private set; }

    /// <summary>The stance it has taken.</summary>
    public Stance Stance { get; private set; }

    /// <summary>Whether it is dazed (<c>stunned</c>, its arms hanging as the clip has them) until told otherwise.</summary>
    public bool Stunned { get => _machine.Get("stunned") != 0; set => Suffer("stunned", value); }

    /// <summary>
    /// Whether it runs away on the spot, turned about, until told otherwise; the stage moves its place. It runs at once: an action
    /// still going on is broken off.
    /// </summary>
    public bool Fleeing
    {
        get => _machine.Get("flee") != 0;
        set
        {
            Suffer("flee", value);
            if (value)
                StopAction();
        }
    }

    /// <summary>Whether it has fallen: it stays down and plays nothing more.</summary>
    public bool Fallen => _machine.Get("dead") != 0;

    void Suffer(string state, bool value)
    {
        _machine.SetBool(state, value);
        // A stance not begun yet waits until this is over; whoever waits for the stance doesn't.
        if (value && _playing is { Start: null, State: Guard or Evade })
            End();
    }

    /// <summary>
    /// Plays <paramref name="move"/> from the next frame on, over what it is doing. <paramref name="marker"/> is told each
    /// marker of its clip as it comes (<c>hit</c>, <c>shoot</c>, <c>cast</c>, <c>step</c> …), in the frame's events step.
    /// The task completes when the clip has ended (what it goes over into still eases in) or another move has taken its place.
    /// </summary>
    public Task Play(BattleMove move, Action<string>? marker = null) => move switch
    {
        BattleMove.Advance => Once(Base, "advance", marker),
        BattleMove.Return => Once(Base, "return", marker),
        BattleMove.Hurt => Once(Base, "hurt", marker),
        BattleMove.CriticalHurt => Once(Base, "critical-hurt", marker),
        BattleMove.Stumble => Once(Base, "stumble", marker),
        BattleMove.Attack => Once(Action, _weapon.Attack, marker),
        BattleMove.OffHandAttack => Once(Action, WeaponMoves.OffHand, marker),
        BattleMove.Cast => Once(Action, "cast", marker),
        BattleMove.Skill => Once(Action, "skill", marker),
        BattleMove.Item => Once(Action, "item", marker),
        BattleMove.Drink => Once(Action, "drink", marker),
        BattleMove.Meditate => Once(Action, "meditate", marker),
        BattleMove.Victory => Once(Action, "victory", marker),
        _ => throw new ArgumentOutOfRangeException(nameof(move), move, null),
    };

    /// <summary>
    /// Takes <paramref name="stance"/> and holds it: the guard raised (its marker <c>guard</c>), the leap back
    /// (<c>leap</c>, <c>land</c>, <c>evade</c>), or neither, which lowers the guard or brings the figure forward to its place
    /// again. Told amid a clip played once, it takes the stance when that is over: the guard held at once, without its beginning,
    /// and so the evade where the figure stands behind its place; else it leaps then. The task completes when it holds the
    /// stance, or is back.
    /// </summary>
    public Task Take(Stance stance, Action<string>? marker = null)
    {
        if (stance == Stance || Fallen)
            return Task.CompletedTask;
        Stance = stance;
        _machine.SetBool(Guard, stance == Stance.Guard);
        _machine.SetBool(Evade, stance == Stance.Evade);
        // Dazed or running it has the stance, or its way back, for when that is over.
        if (Stunned || Fleeing)
            return End();
        if (stance != Stance.Evade && Back > 0)
            // On its way already (told to guard while it was), it is done when that is.
            return Begin(new Playing(Base, EvadeReturn, null, marker) { Start = _machine.StateOf(Base) == EvadeReturn ? _carried?.Strip.Start : null });
        // Lowering a guard is no clip.
        return stance == Stance.None ? End() : Begin(new Playing(Base, stance == Stance.Guard ? Guard : Evade, null, marker));
    }

    /// <summary>It falls (<c>fall</c>, <c>down</c>) and stays down; the task completes when it lies there (<c>down</c>), before the last of it has settled.</summary>
    public Task Fall(Action<string>? marker = null)
    {
        if (Fallen)
            return Task.CompletedTask;
        var done = Begin(new Playing(Action, Death, "down", marker));
        _machine.SetBool("dead", true);
        return done;
    }

    /// <summary>How long it still falls, seconds: all of its clip as long as that hasn't begun; 0 once it lies there, and while it stands.</summary>
    public double Falls => _machine.StateOf(Action) == Death && _machine.FadesOf(Action).Entries[^1].Strip is { } strip
        ? Math.Max(0, strip.Start + strip.Clip.Clip.Duration - Animator.Time) : Fallen ? _machine.ClipOf(Action, Death)!.Clip.Duration : 0;

    /// <summary>
    /// How long it goes on with what it is at before it takes <paramref name="stance"/>, were it told now, seconds: until whatever holds it up is
    /// over, every clip that is played to its end first (its own way back, a blow taken, a stumble, the step forward from its evade …), as its machine
    /// has them (<see cref="StateMachine.AnswersIn"/>). An evade is leapt from its place: behind it, struck on the way there, it comes forward first as
    /// for a guard. 0: it begins with the next frame. Infinite: what it was told since the last frame comes first,
    /// and nobody knows how long that lasts before it has begun. A stance it has already: until it stands in it again; a daze that keeps it from
    /// taking any: until that is seen.
    /// </summary>
    public double TakesIn(Stance stance)
    {
        // (Told nothing new it does nothing new: then until it would do something else without it.)
        var told = stance == Stance ? Stance.None : stance == Stance.Evade && Back > 0 ? Stance.Guard : stance;
        return _machine.AnswersIn(Base, Animator.Time, ("stunned", 0), (Guard, told == Stance.Guard ? 1 : 0), (Evade, told == Stance.Evade ? 1 : 0)) ?? 0;
    }

    /// <summary>The same before it runs, were it told to flee now, also whoever is dazed (GM5-196).</summary>
    public double RunsIn => _machine.AnswersIn(Base, Animator.Time, ("stunned", 0), ("flee", 1)) ?? 0;

    /// <summary>
    /// It gets up again (<see cref="GetsUp"/>), as soon as it lies there; the task completes when it is on
    /// its feet (<c>stands</c>), while its arms still ease into its weapon's hold. Nothing it was before the fall is left, but the
    /// place an evade had taken it to: from there it comes forward when it is told its stance.
    /// </summary>
    public Task Rise(Action<string>? marker = null)
    {
        if (!Fallen)
            return Task.CompletedTask;
        // Told to fall since the last frame, it begins to at once: the machine knows no other way to get up than from there.
        if (_machine.StateOf(Action) != Death)
            Animator.Advance(Blink);
        _machine.SetBool("dead", false);
        (Stunned, Fleeing) = (false, false);
        // (The guard goes under the clip, where nobody sees it.)
        if (Back <= 0)
            Take(Stance.None);
        return Begin(new Playing(Action, GetsUp, "stands", marker));
    }

    /// <summary>All it was told is over at once: it lies, holds its stance or stands at its place, past every clip.</summary>
    public void Finish()
    {
        // (What it was told last only begins as a step ends. So does an evade's way back once more: that it is over, the machine hears after the step.)
        for (var step = 0; step < 3; step++)
            Animator.Advance(PastAll);
    }

    Task Once(string layer, string state, Action<string>? marker)
    {
        if (Fallen)
            return Task.CompletedTask;
        var done = Begin(new Playing(layer, state, null, marker));
        _machine.SetTrigger(state);
        return done;
    }

    Task Begin(Playing playing)
    {
        End();
        _playing = playing;
        // What the body does shows once the action over it has let go; a stop no action needed any more must not end this one.
        _machine.ResetTrigger("stop");
        if (playing.Layer == Base)
            StopAction();
        return playing.Done.Task;
    }

    void StopAction()
    {
        if (_machine.StateOf(Action) != "none")
            _machine.SetTrigger("stop");
    }

    /// <summary>What was playing is over; a move told and never begun is forgotten.</summary>
    Task End()
    {
        if (_playing is { } playing)
        {
            _playing = null;
            if (playing.Start is null && _machine.Definition.Parameters.Any(p => p.Name == playing.State && p.Kind == ParameterKind.Trigger))
                _machine.ResetTrigger(playing.State);
            playing.Done.TrySetResult();
        }
        return Task.CompletedTask;
    }

    void OnState(StateNotice notice)
    {
        if (_playing is not { } playing || !notice.Entered || notice.Layer != playing.Layer)
            return;
        if (notice.State == playing.State && playing.Start is null)
            playing.Start = notice.Time;
        // Held at once when it was taken amid something else.
        else if (playing.Until is null && (playing.Start is not null || notice.State == playing.State + "-hold"))
            End();
    }

    void OnMarker(ClipEvent marker)
    {
        if (_playing is not { } playing || marker.Strip.Start != playing.Start || Animator.Stack.Layers[marker.Layer] != _machine.FadesOf(playing.Layer))
            return;
        playing.Marker?.Invoke(marker.Name);
        if (marker.Name == playing.Until && _playing == playing)
            End();
    }

    /// <summary>
    /// The figure's place on this frame, from its clips' own times: exact however long the frame was, and in the frame that is
    /// drawn (the markers' events come after it). A leap broken off leaves it where it had got to; coming forward it is in its
    /// place again at that clip's last marker, its feet down.
    /// </summary>
    void Carry()
    {
        var entry = _machine.FadesOf(Base).Entries[^1];
        if (_carried is { } was)
            Back = was.At(Animator.Time);
        if (entry.Strip is { } strip && strip != _carried?.Strip)
        {
            var clip = strip.Clip.Clip;
            _carried = _machine.StateOf(Base) switch
            {
                Evade => new Carried(strip, Back, Leap, TimeOf(clip, "leap") ?? 0, TimeOf(clip, "land") ?? clip.Duration),
                EvadeReturn => new Carried(strip, Back, 0, 0, clip.Events.Count > 0 ? clip.Events[^1].Time : clip.Duration),
                _ => null,
            };
            // One entered within the frame (at the end of the clip before it) is that far on already.
            Back = _carried?.At(Animator.Time) ?? Back;
        }
        // The whole leap within one frame, or none, as the machine took the figure for one still away.
        if (Back <= 0 && _machine.StateOf(Base) == EvadeHold)
            Back = Leap;
        // Away from its place the machine brings it forward whenever it is neither evading nor busy.
        _machine.SetBool("away", Back > 0);
        _node.Translation = new Vector3(0, 0, (float)-Back);
    }

    static double? TimeOf(AnimationClip clip, string marker) => clip.Events.Where(e => e.Name == marker).Select(e => (double?)e.Time).FirstOrDefault();
}
