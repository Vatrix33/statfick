using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Battles;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Scene;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// What is seen on the stage of blows, statuses, reactions and falls (GM5 step D1): the one player of the data's
/// <see cref="StageEffect"/>s. The show's cues say when (<see cref="Cued"/>), the event which one, by its entry's name
/// (<see cref="Moments"/>); it is played on the figure it happens to, on the stage's clock.
/// <para>
/// <b>The manner</b> (the user's GM5-105): a blow is a drawing, paper, ink lines and a few plain colours, seen in three or four
/// pictures and gone, with the same line as the figures.
/// </para>
/// <para>
/// <b>One more</b> status, reaction or blow is a file more; an event without an entry shows nothing.
/// </para>
/// </summary>
sealed class StageEffects : IDisposable
{
    /// <summary>
    /// The entries' names: a blow, a critical one (each may have an entry for the way it is struck,
    /// <c>hit-stab</c>, that goes before it), a miss; a fall, whoever fades away, a hero who lies there; a status while it lasts, what each
    /// further stack of it adds (<c>status-chilled-2</c>, seen beside the first), and when it hurts, heals or costs something; a reaction.
    /// </summary>
    public static class Moments
    {
        public const string Hit = "hit", Critical = "critical", Miss = "miss", Fall = "fall", Fades = "fades", Lies = "lies";
        public static string Status(string id, int stack = 1) => "status-" + id + (stack > 1 ? $"-{stack}" : "");
        public static string Acts(string id) => "status-" + id + "-acts";
        public static string Reaction(string id) => "reaction-" + id;
    }

    /// <summary>How the drawings are tilted to face the stage's camera, which looks down a little (<see cref="BattleView.Elevation"/>).</summary>
    static readonly Quaternion Facing = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -BattleView.Elevation * MathF.PI / 180);

    /// <summary>Flat on the ground.</summary>
    static readonly Quaternion Lying = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2);

    /// <summary>Toward the camera: a drawing before a figure is moved along it, so that it stays where it is on the stage.</summary>
    static readonly Vector3 Nearer = Vector3.Transform(Vector3.UnitZ, Facing);

    /// <summary>How long the stage shakes one way, seconds.</summary>
    const double Shakes = 1 / 30.0;

    readonly StageFigures _figures;
    readonly StageDrawings _models;
    readonly Dictionary<string, StageEffect?> _effects = [];
    readonly Dictionary<string, StageDrawing?> _drawings = [];
    readonly List<Playing> _playing = [], _leaving = [];
    readonly HashSet<string> _fading = [];
    VirtualFileSystem? _data;
    double _held;
    // The camera stands aside or a figure is in another colour: to be put back once nothing is seen any more.
    bool _changed;
    int _seed;

    public StageEffects(GpuDevice device, StageFigures figures) => (_figures, _models) = (figures, new(device));

    /// <summary>Where the entries lie in the data (the tests have a folder of their own).</summary>
    internal string Folder { get; set; } = StageEffect.Folder;

    /// <summary>How many are seen now (the tests').</summary>
    internal int Count => _playing.Count;

    /// <summary>What is seen of <paramref name="fighter"/> now: the entries' names (the tests').</summary>
    internal IEnumerable<string> On(string fighter) => _playing.Where(playing => playing.Fighter == fighter).Select(playing => playing.Name);

    // ---------- What happens ----------

    /// <summary>
    /// A moment of a beat. <paramref name="skipped"/>: only what lasts is taken over (who burns, who lies there); without
    /// movement (<see cref="BattleStage.Unmoved"/>) the rest shows its still moment, unless the battle is sped up besides.
    /// </summary>
    public void Cued(BattleBeat beat, Cue cue, BattleStage stage, bool skipped)
    {
        if (cue.Kind != CueKind.Shows)
            return;
        var seen = !skipped || stage.Unmoved && !stage.Pace.Fast;
        void Once(string whom, string? by, params string[] names)
        {
            if (seen)
                Play(names, whom, by, stage.Unmoved);
        }
        var part = beat.Parts[cue.Part];
        foreach (var e in part.Events)
            switch (e)
            {
                case StrikeLanded landed:
                    var kind = landed.Critical ? Moments.Critical : Moments.Hit;
                    Once(landed.Target, landed.Fighter, $"{kind}-{beat.Moves?.Attack}", kind);
                    break;
                case StrikeMissed missed:
                    Once(missed.Target, missed.Fighter, Moments.Miss);
                    break;
                case ElementsReacted reacted:
                    Once(reacted.Target, reacted.Fighter, Moments.Reaction(reacted.Reaction.Id));
                    // (As the numbers: also when nothing else is seen.)
                    stage.Float(new(reacted.Target, reacted.Reaction.Name, "reaction"));
                    break;
                case HpLost { Amount: > 0, Cause.Kind: CauseKind.Effect } lost when StatusOf(lost.Cause.Id) is { } id:
                    Once(lost.Fighter, null, Moments.Acts(id));
                    break;
                // (Not whoever drinks of what a status took from its bearer.)
                case HpRestored { Amount: > 0, Cause.Kind: CauseKind.Effect } got when StatusOf(got.Cause.Id) is { } id && !part.Events.Any(other => other is HpLost lost && lost.Cause == got.Cause):
                    Once(got.Fighter, null, Moments.Acts(id));
                    break;
                case EffectBegan { Effect.Effect: BattleEffect.Status status } began:
                    foreach (var name in Stacks(status))
                        Last(began.Fighter, name, stage.Unmoved);
                    break;
                case EffectEnded { Effect.Effect: BattleEffect.Status status } ended:
                    End(ended.Fighter, status);
                    if (Paid(status, ended.Fighter, part.Events))
                        Once(ended.Fighter, null, Moments.Acts(status.Id));
                    break;
                case EffectCured { Effect.Effect: BattleEffect.Status status } cured:
                    End(cured.Fighter, status);
                    break;
                case Fell fell:
                    EndAll(fell.Fighter);
                    Once(fell.Fighter, fell.By, Moments.Fall);
                    if (_figures.Of(fell.Fighter)?.Fighter.IsHero == true)
                        Last(fell.Fighter, Moments.Lies, stage.Unmoved);
                    break;
                case RoseAgain rose:
                    End(rose.Fighter, Moments.Lies);
                    break;
            }
    }

    // "status:burning": burning (Battle.Statuses.cs keeps one of each kind on a fighter under that key).
    static string? StatusOf(string key) => key.StartsWith("status:", StringComparison.Ordinal) ? key["status:".Length..] : null;

    // What is seen of a status: its first stack's entry and each further one's beside it.
    static IEnumerable<string> Stacks(BattleEffect.Status status) => Enumerable.Range(1, Math.Max(1, status.Stacks)).Select(stack => Moments.Status(status.Id, stack));

    // Whether a status went with what it costs: the Action Points of a shock, the turn of a stun. (A steadfast fighter loses neither.)
    static bool Paid(BattleEffect.Status status, string fighter, List<BattleEvent> events) => events.Any(e =>
        status.Kind.ActionPoints > 0 && e is ActionPointsLost { Loss: ActionPointLoss.Shock } lost && lost.Fighter == fighter || status.Kind.Stuns && e is TurnLost turn && turn.Fighter == fighter);

    /// <summary>Everybody is as the battle has them: what lasts begins or ends with it.</summary>
    public void Settle(bool still)
    {
        foreach (var figure in _figures.All)
        {
            var fighter = figure.Fighter;
            var lasting = fighter.Alive ? fighter.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Status>().SelectMany(Stacks).ToHashSet()
                : fighter.IsHero ? [Moments.Lies] : [];
            foreach (var over in _playing.Where(playing => playing.Fighter == fighter.Id && playing.Lasts && !lasting.Contains(playing.Name)).ToList())
                Stop(over);
            foreach (var name in lasting)
                Last(fighter.Id, name, still, already: true);
        }
    }

    /// <summary><paramref name="gone"/> fade away now.</summary>
    public void Fade(IReadOnlyCollection<string> gone, bool still)
    {
        if (gone.Count == 0 && _fading.Count == 0)
            return;
        foreach (var fighter in gone)
            if (_fading.Add(fighter))
                Play([Moments.Fades], fighter, null, still);
        _fading.IntersectWith(gone);
    }

    // ---------- Beginning and ending ----------

    // (already: it began before anybody looked, so its beginning isn't seen, nor one that is seen once.)
    void Last(string fighter, string name, bool still, bool already = false)
    {
        if (already && Effect(name) is not { Repeats: > 0 })
            return;
        if (!_playing.Any(playing => playing.Fighter == fighter && playing.Name == name && playing.Lasts))
            Play([name], fighter, null, still, already);
    }

    void End(string fighter, string name)
    {
        foreach (var playing in _playing.Where(playing => playing.Fighter == fighter && playing.Name == name && playing.Lasts).ToList())
            Stop(playing);
    }

    void End(string fighter, BattleEffect.Status status)
    {
        foreach (var name in Stacks(status))
            End(fighter, name);
    }

    void EndAll(string fighter)
    {
        foreach (var playing in _playing.Where(playing => playing.Fighter == fighter && playing.Lasts).ToList())
            Stop(playing);
    }

    // The first of the names there is an entry for.
    void Play(string[] names, string fighter, string? by, bool still, bool already = false)
    {
        if (_figures.Scene is not { } scene || _figures.Of(fighter) is not { } on)
            return;
        foreach (var name in names)
            if (Effect(name) is { } effect)
            {
                var side = _figures.Of(by) is { } other && other != on && Math.Abs(other.Place.At.X - on.Place.At.X) > 1 ? Math.Sign(other.Place.At.X - on.Place.At.X) : on.Side;
                var playing = new Playing(this, name, effect, fighter, on, scene, side);
                _playing.Add(playing);
                if (already)
                    playing.Begun();
                playing.Advance(0, still);
                return;
            }
    }

    // Its drawings go at once; the particles that fly already go on, and no more come.
    void Stop(Playing playing)
    {
        playing.Stop();
        _playing.Remove(playing);
        _leaving.Add(playing);
    }

    // (Still, no particle ever comes to its end: they go at once as well.)
    void Leave(bool still)
    {
        for (var i = _leaving.Count - 1; i >= 0; i--)
            if (still || _leaving[i].Spent())
            {
                _leaving[i].Remove();
                _leaving.RemoveAt(i);
            }
    }

    StageEffect? Effect(string name) => Read(_effects, $"{Folder}/{name}");

    /// <summary>The effect of a status, whose icon the plates show.</summary>
    public StageIcon? IconOf(string status) => Effect(Moments.Status(status))?.Icon;

    /// <summary>A drawing by its name; none: the data hasn't it.</summary>
    public StageDrawing? Drawing(string name) => Read(_drawings, $"{StageDrawing.Folder}/{name}");

    // An entry of the data, read once; none, or one that can't be read: nothing is seen, and the log says so once.
    T? Read<T>(Dictionary<string, T?> known, string path) where T : class
    {
        if (_figures.Data is not { } data)
            return null;
        if (_data != data)
        {
            _effects.Clear();
            _drawings.Clear();
            _data = data;
        }
        if (known.TryGetValue(path, out var entry))
            return entry;
        try
        {
            entry = data.Exists(path) ? data.Load<T>(path) : null;
            // (A mod's file may hold what can't be shown: a colour that isn't one.)
            if (entry is not null && RecordChecks.Check(entry).FirstOrDefault() is { } wrong)
            {
                entry = null;
                Unshown($"{path}: {wrong}");
            }
        }
        catch (DataFileException problem)
        {
            Unshown(problem.Message);
        }
        return known[path] = entry;
    }

    static void Unshown(string why) => Log.Warning("Battle", $"an effect isn't shown: {why}");

    // ---------- The clock ----------

    /// <summary>What is left of <paramref name="seconds"/> of the stage's clock while a blow holds it.</summary>
    public double Held(double seconds)
    {
        var held = Math.Min(_held, seconds);
        _held -= held;
        return seconds - held;
    }

    /// <summary>Goes on by <paramref name="seconds"/> of the stage's clock; <paramref name="still"/>: nothing may move, only time passes.</summary>
    public void Advance(double seconds, bool still)
    {
        Leave(still);
        if (_playing.Count == 0 && !_changed)
            return;
        for (var i = _playing.Count - 1; i >= 0; i--)
            if (!_playing[i].Advance(seconds, still))
                Stop(_playing[i]);
        var shaken = Vector2.Zero;
        foreach (var playing in _playing)
            shaken += playing.Shaken;
        _figures.Shake(shaken);
        _changed = shaken != Vector2.Zero;
        // Each figure leans toward the strongest colour that is on it.
        foreach (var figure in _figures.All)
        {
            (Vector4 Colour, float Share) tint = default;
            foreach (var playing in _playing)
                if (playing.Fighter == figure.Fighter.Id && playing.Tinted is var one && one.Share > tint.Share)
                    tint = one;
            figure.Actor.Tint = tint;
            _changed |= tint.Share > 0;
        }
    }

    /// <summary>A fighter is gone, its place with it, and all that hung there.</summary>
    public void Remove(string fighter)
    {
        foreach (var on in new[] { _playing, _leaving })
            on.RemoveAll(playing => playing.Fighter == fighter && playing.Lasts);
        _fading.Remove(fighter);
    }

    /// <summary>The page is hidden: what is seen once is over. What lasts is there when it opens again.</summary>
    public void Hide()
    {
        foreach (var over in _playing.Where(playing => !playing.Lasts).Concat(_leaving))
            over.Remove();
        _playing.RemoveAll(playing => !playing.Lasts);
        _leaving.Clear();
        _held = 0;
    }

    /// <summary>The battle was left.</summary>
    public void Clear()
    {
        foreach (var playing in _playing.Concat(_leaving))
            playing.Remove();
        _playing.Clear();
        _leaving.Clear();
        _fading.Clear();
        _held = 0;
        _changed = false;
        _models.Dispose();
    }

    public void Dispose() => Clear();

    /// <summary>One effect that is seen.</summary>
    sealed class Playing
    {
        readonly StageEffects _owner;
        readonly StageEffect _effect;
        readonly SceneNode _node;
        readonly float _size;
        readonly List<(StagePart.Drawn Part, SceneNode Node, SceneNode?[] Pictures)> _drawn = [];
        readonly List<(SceneEmitter Emitter, SceneNode Node)> _emitters = [];
        // (Each by itself: two parts may be alike.)
        readonly HashSet<StagePart> _begun = new(ReferenceEqualityComparer.Instance);
        double _time, _left;

        /// <param name="side">Which way X goes on the stage: 1 to the right.</param>
        public Playing(StageEffects owner, string name, StageEffect effect, string fighter, StageFigure on, SceneView scene, int side)
        {
            (_owner, _effect, Name, Fighter, Lasts) = (owner, effect, name, fighter, effect.Repeats > 0);
            _left = effect.StillFor;
            // What lasts goes where the figure goes; the rest stays where it happened.
            var place = on.Ground;
            _node = (Lasts ? place : scene.Root).Add("effect");
            if (!Lasts)
                _node.Translation = place.World.Translation;
            _size = on.Size * (Lasts ? 1 : place.World.M11);
            _node.Scale = new(_size * side, _size, _size);
            foreach (var part in effect.Parts.OfType<StagePart.Drawn>())
                if (owner.Drawing(part.Drawing) is { } drawing)
                {
                    var node = _node.Add("drawn");
                    var pictures = new SceneNode?[drawing.Pictures.Count];
                    var models = owner._models.Of(drawing, part);
                    for (var i = 0; i < pictures.Length; i++)
                        if (models[i] is { } model)
                        {
                            pictures[i] = node.Add("picture");
                            pictures[i]!.Hidden = true;
                            pictures[i]!.Instance(model).CastsShadows = false;
                        }
                    _drawn.Add((part, node, pictures));
                }
        }

        public string Name { get; }
        public string Fighter { get; }

        /// <summary>It is seen until what it shows is over.</summary>
        public bool Lasts { get; }

        /// <summary>The colour the figure leans toward now, and how far.</summary>
        public (Vector4 Colour, float Share) Tinted { get; private set; }

        /// <summary>How far the stage is shaken now, px.</summary>
        public Vector2 Shaken { get; private set; }

        /// <summary>Its beginning is over: only what repeats is seen.</summary>
        public void Begun()
        {
            _time = _effect.RepeatsFrom;
            _begun.UnionWith(_effect.Parts.Where(part => part.At < _effect.RepeatsFrom));
        }

        /// <summary>Goes on; false: it is over.</summary>
        public bool Advance(double seconds, bool still)
        {
            if (still)
            {
                _time = _effect.StillAt;
                if (!Lasts && (_left -= seconds) <= 0)
                    return false;
            }
            else
            {
                _time += seconds;
                // (Added up, a whole number of frames may come out a hair short: the last picture would be over and the first not there yet.)
                if (Lasts && _time >= _effect.Repeats - 1e-6)
                {
                    _time = _effect.RepeatsFrom + Math.Max(0, _time - _effect.Repeats) % (_effect.Repeats - _effect.RepeatsFrom);
                    _begun.RemoveWhere(part => part.At >= _effect.RepeatsFrom);
                }
            }
            Tinted = default;
            Shaken = default;
            foreach (var part in _effect.Parts)
                if (_time >= part.At)
                    Show(part, _time - part.At, still);
            foreach (var (part, node, pictures) in _drawn)
                Picture(part, node, pictures, _time - part.At);
            return !Spent() || still || Lasts || _time < End;
        }

        /// <summary>Whether none of its particles flies any more (the scene takes an emitter off its node then).</summary>
        public bool Spent()
        {
            for (var i = _emitters.Count - 1; i >= 0; i--)
                if (_emitters[i].Emitter.Node is null)
                {
                    _emitters[i].Node.Remove();
                    _emitters.RemoveAt(i);
                }
            return _emitters.Count == 0;
        }

        // When the last picture, colour and shake are over.
        double End => _effect.Parts.Select(part => part.At + (part is StagePart.Drawn drawn ? drawn.Runs * Pictures(drawn) : part.Runs)).DefaultIfEmpty().Max();

        int Pictures(StagePart.Drawn part) => _drawn.FirstOrDefault(drawn => drawn.Part == part).Pictures?.Length ?? 0;

        void Show(StagePart part, double since, bool still)
        {
            switch (part)
            {
                case StagePart.Sparks { Effect: { } sparks } stream when _begun.Add(part):
                    var node = _node.Add("sparks");
                    node.Translation = At(stream.Place);
                    var scale = MathF.Abs(node.World.M11);
                    var emitter = node.Attach(new SceneEmitter(Scaled(sparks, scale))
                    {
                        Seed = _owner._seed++, Burst = stream.Burst, Rate = stream.Rate, Duration = stream.Lasts,
                        Palette = new Palette { }.Set(sparks.StartColor, Colors.LinearFromHex(sparks.StartColor)).Set(sparks.EndColor, Colors.LinearFromHex(sparks.EndColor)),
                    });
                    if (still)
                        emitter.Time = since;
                    _emitters.Add((emitter, node));
                    break;
                case StagePart.Tint tint when since < tint.Lasts:
                    var share = since / tint.Lasts;
                    var eased = tint.Eases <= 0 ? 1 : Math.Min(1, Math.Min(share, 1 - share) / tint.Eases);
                    var strength = tint.Share * (float)eased;
                    if (strength > Tinted.Share)
                        Tinted = (Colors.LinearFromHex(tint.Colour), strength);
                    break;
                case StagePart.Shake shake when since < shake.Lasts && !still:
                    var turn = (int)(since / Shakes);
                    var far = shake.Far * (float)(1 - since / shake.Lasts) * (turn % 2 == 0 ? 1 : -1);
                    Shaken += new Vector2(far, far * (turn % 4 < 2 ? .5f : -.5f));
                    break;
                case StagePart.Hold hold when _begun.Add(part) && !still:
                    _owner._held += hold.Lasts;
                    break;
            }
        }

        static Vector3 At(Vector3 place) => new Vector3(place.X, place.Y, 0) + Nearer * place.Z;

        // Particles are drawn in the world's own metres; the stage's figures are smaller than life in a high window.
        static ParticleEffect Scaled(ParticleEffect effect, float scale)
        {
            ParticleRange Of(ParticleRange range) => new(range.Min * scale, range.Max * scale);
            return effect with { Size = Of(effect.Size), Speed = Of(effect.Speed), Gravity = effect.Gravity * scale };
        }

        static void Picture(StagePart.Drawn part, SceneNode node, SceneNode?[] pictures, double since)
        {
            var now = since < 0 ? -1 : (int)Math.Floor(since / part.Every + 1e-6);
            var shown = now >= 0 && now < pictures.Length * part.Rounds ? now % pictures.Length : -1;
            for (var i = 0; i < pictures.Length; i++)
                if (pictures[i] is { } picture)
                    picture.Hidden = i != shown;
            if (shown < 0)
                return;
            var share = (float)(since / (part.Every * part.Rounds * pictures.Length));
            var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, part.Angle * MathF.PI / 180);
            node.SetLocal(At(part.Place + part.Moves * (float)since), (part.Lies ? Lying : Facing) * turned, new Vector3(part.Size * float.Lerp(1, part.Grows, share)));
        }

        /// <summary>It is over: its drawings go at once, and no more particles come.</summary>
        public void Stop()
        {
            Tinted = default;
            foreach (var (emitter, _) in _emitters)
                emitter.EndStream();
            foreach (var (_, node, _) in _drawn)
                node.Remove();
        }

        /// <summary>Nothing of it is left on the stage.</summary>
        public void Remove() => _node.Remove();
    }
}
