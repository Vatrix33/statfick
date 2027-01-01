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
/// What is seen on the stage of blows, statuses, reactions and falls (GM5 step D1), of shots, thrown flasks, stances, traps and
/// masterworks (step D2): the one player of the data's <see cref="StageEffect"/>s. The show's cues say when (<see cref="Cued"/>), the event which one, by its entry's name
/// (<see cref="Moments"/>); it is played on the figure it happens to, on the stage's clock.
/// <para>
/// <b>The manner</b> (the user's GM5-105): a blow is a drawing, paper, ink lines and a few plain colours, seen in three or four
/// pictures and gone, with the same line as the figures.
/// </para>
/// <para>
/// <b>One more</b> status, reaction, blow, trap or masterwork is a file more; an event without an entry shows nothing.
/// </para>
/// </summary>
sealed class StageEffects : IDisposable
{
    /// <summary>
    /// The entries' names. Of several the first there is an entry for is seen, from the most particular to the plainest: a blow has
    /// <c>hit-mace</c> (the weapon's own kind), <c>hit-blunt</c> (what it strikes like, <see cref="Blows"/>), <c>hit</c>.
    /// </summary>
    public static class Moments
    {
        /// <summary>A blow, a critical one, a miss, what a blow does to others beside its foe; a fall, whoever fades away, a hero who lies there and one who is raised.</summary>
        public const string Hit = "hit", Critical = "critical", Miss = "miss", Cleaved = "cleaved", Fall = "fall", Fades = "fades", Lies = "lies", Rises = "rises";

        /// <summary>A guard raised and a blow it took, a leap back and a miss it made; meditation; a flight and one that fails; a Sparkling enemy, as long as it stands.</summary>
        public const string Guard = "guard", Guarded = "guarded", Evade = "evade", Evaded = "evaded", Meditates = "meditates", Flees = "flees", Stumbles = "stumbles", Sparkling = "sparkling";

        /// <summary>A status while it lasts, what each further stack of it adds (<c>status-chilled-2</c>, seen beside the first), and when it hurts, heals or costs something; a reaction.</summary>
        public static string Status(string id, int stack = 1) => "status-" + id + (stack > 1 ? $"-{stack}" : "");
        public static string Acts(string id) => "status-" + id + "-acts";
        public static string Reaction(string id) => "reaction-" + id;

        /// <summary>A moment of a blow (<see cref="Hit"/>, <see cref="Flies"/> …) with this weapon.</summary>
        public static string[] Blow(string moment, Weapon weapon) =>
            Blows.Of(weapon) is var (kind, like) && kind is null ? [$"{moment}-{Lower(like)}", moment] : [$"{moment}-{kind}", $"{moment}-{Lower(like)}", moment];

        /// <summary>What was shot or thrown, on its way; a flask that breaks on somebody.</summary>
        public const string Flies = "flies", Breaks = "breaks";
        public static string[] Flask(string moment, string item) => [$"{moment}-{item}", moment == Flies ? "flies-flask" : moment];

        /// <summary>A trap while it waits on its bearer, going off there, what it does to somebody at that moment and for as long as that lasts.</summary>
        public static string Trap(TrapKind kind) => "trap-" + Lower(kind);
        public static string Springs(TrapKind kind) => Trap(kind) + "-springs";
        public static string Catches(TrapKind kind) => Trap(kind) + "-catches";
        public static string Holds(TrapKind kind) => Trap(kind) + "-holds";

        /// <summary>
        /// A masterwork by its key: a blow with it, beside the weapon's own (one without an entry has <see cref="Masterwork"/>); a blow
        /// its wearer took; what it does by itself; a charge it gathers, and all of them let go.
        /// </summary>
        public const string Masterwork = "masterwork";
        public static string Of(string masterwork) => $"{Masterwork}-{masterwork}";
        public static string Struck(string masterwork) => Of(masterwork) + "-struck";
        public static string ActsOf(string masterwork) => Of(masterwork) + "-acts";
        public static string Gathers(string masterwork) => Of(masterwork) + "-gathers";
        public static string LetsGo(string masterwork) => Of(masterwork) + "-lets-go";

        // "SpellRune": "spell-rune".
        static string Lower<T>(T name) where T : struct, Enum => string.Concat(name.ToString().Select((c, i) => char.IsUpper(c) ? (i > 0 ? "-" : "") + char.ToLowerInvariant(c) : c.ToString()));
    }

    /// <summary>How the drawings are tilted to face the stage's camera, which looks down a little (<see cref="BattleView.Elevation"/>).</summary>
    static readonly Quaternion Facing = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -BattleView.Elevation * MathF.PI / 180);

    /// <summary>Flat on the ground.</summary>
    static readonly Quaternion Lying = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2);

    /// <summary>Toward the camera: a drawing before a figure is moved along it, so that it stays where it is on the stage.</summary>
    static readonly Vector3 Nearer = Vector3.Transform(Vector3.UnitZ, Facing);

    /// <summary>
    /// The way of what flies, metres: how far before whoever shoots or throws it leaves the hand, how far before its foe's feet it
    /// arrives, and how high both are; how high a flask is thrown over the straight line, and more for each metre it flies.
    /// </summary>
    const float Leaves = .7f, Arrives = .3f, Aim = 1.2f, Arc = .35f, ArcMore = .1f;

    /// <summary>How long the stage shakes one way, seconds.</summary>
    const double Shakes = 1 / 30.0;

    readonly StageFigures _figures;
    readonly StageDrawings _models;
    readonly Dictionary<string, StageEffect?> _effects = [];
    readonly Dictionary<string, StageDrawing?> _drawings = [];
    readonly List<Playing> _playing = [], _leaving = [];
    // The lights of what was stopped or begins anew, as they were then, and how long they have been going since: they go as softly as they would have.
    readonly List<(StageLight.Shining Light, double Since)> _going = [];
    readonly List<StageLight.Shining> _lit = [];
    readonly HashSet<string> _fading = [];
    // What was seen so far, over all battles: the log has each the first time (the end-to-end run reads it).
    readonly HashSet<string> _seen = new(StringComparer.Ordinal);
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
        var seen = !skipped || stage.Unmoved && !stage.Pace.Fast;
        void Once(string whom, string? by, params string[] names)
        {
            if (seen)
                Play(names, whom, by, stage.Unmoved);
        }
        // (A shot comes as its way leads, also as it lands and goes by.)
        void Blow(string moment, string whom, string by, Weapon weapon)
        {
            if (seen)
                Play(Moments.Blow(moment, weapon), whom, by, stage.Unmoved, slopes: beat.Ranged);
        }
        switch (cue.Kind)
        {
            case CueKind.Begins when beat.Fighter is { } fighter:
                if (beat.Kind == BeatKind.Meditate)
                    Once(fighter, null, Moments.Meditates);
                else if (beat.Kind == BeatKind.Stumble)
                    Once(fighter, null, Moments.Stumbles);
                else if (beat.Opening is StanceTaken { Stance: Stance.Evade })
                    Once(fighter, null, Moments.Evade);
                else if (beat.Kind == BeatKind.Flight)
                    foreach (var each in _figures.RunWith(fighter))
                    {
                        EndDaze(each.Fighter.Id, stage.Fought);
                        Once(each.Fighter.Id, null, Moments.Flees);
                    }
                return;
            case CueKind.Flies when !skipped && beat is { Fighter: { } fighter, Aim: { } aim }:
                if (beat.Parts[cue.Part].Weapon is { } weapon)
                    Play(Moments.Blow(Moments.Flies, weapon), aim, fighter, false, flies: cue.Lasts);
                else if (beat.Opening is ItemUsed thrown)
                    Play(Moments.Flask(Moments.Flies, thrown.Item.Id), aim, fighter, false, flies: cue.Lasts, thrown: true);
                return;
            case not CueKind.Shows:
                return;
        }
        var part = beat.Parts[cue.Part];
        // (What flew is there, to the frame. One blow is shown after the other, so no more than one thing flies.)
        foreach (var there in _playing.Where(playing => playing.Flies).ToList())
            Stop(there);
        // The trap that has just gone off, and what it does.
        TrapSprung? trap = null;
        string? KeyOf(Cause cause) => cause.Kind == CauseKind.Item ? stage.Fought?.Rules.Items.Get(cause.Id)?.ForgedSpec?.Masterwork : null;
        foreach (var e in part.Events)
        {
            if (trap is not null && CaughtBy(trap, e) is { } caught)
                Once(caught, trap.Fighter, Moments.Catches(trap.Trap));
            switch (e)
            {
                case StrikeLanded landed:
                    Blow(landed.Critical ? Moments.Critical : Moments.Hit, landed.Target, landed.Fighter, landed.Weapon);
                    if (landed.Weapon.Item?.ForgedSpec?.Masterwork is { } struckWith)
                        Once(landed.Target, landed.Fighter, Moments.Of(struckWith), Moments.Masterwork);
                    if (landed.Guarded)
                        Once(landed.Target, landed.Fighter, Moments.Guarded);
                    if (stage.Fought is { } battle && battle.Find(landed.Target) is { } wearer)
                        foreach (var worn in battle.Rules.Items.WornDefenseItems(wearer.Sheet).Select(item => item.ForgedSpec?.Masterwork).OfType<string>())
                            Once(landed.Target, landed.Fighter, Moments.Struck(worn));
                    break;
                case StrikeMissed missed:
                    Blow(Moments.Miss, missed.Target, missed.Fighter, missed.Weapon);
                    // (What its figure shows: the battle may have gone on.)
                    if (_figures.Of(missed.Target)?.Moves.Stance == Stance.Evade)
                        Once(missed.Target, missed.Fighter, Moments.Evaded);
                    break;
                // The weapon does something to another one too.
                case HpLost { Amount: > 0 } lost when part.Blow is StrikeLanded { Weapon.Item: { } weapon } blow && lost.Cause.Id == weapon.Id && lost.Fighter != blow.Target:
                    Once(lost.Fighter, blow.Fighter, Moments.Cleaved);
                    break;
                case ItemUsed used when beat.Thrown:
                    // (Also on whom it did nothing to: a mod's, whose every chance may fail.)
                    foreach (var struck in beat.StruckBy(cue.Part).Concat(used.Target is { } at ? [at] : []).Distinct())
                        Once(struck, used.Fighter, Moments.Flask(Moments.Breaks, used.Item.Id));
                    break;
                case StanceTaken { Stance: Stance.Guard, Again: false } taken:
                    Once(taken.Fighter, null, Moments.Guard);
                    break;
                case TrapSprung sprung:
                    trap = sprung;
                    // (One that goes off again is there again once all of it was seen.)
                    End(sprung.Fighter, Moments.Trap(sprung.Trap));
                    Once(sprung.Fighter, sprung.Attacker, Moments.Springs(sprung.Trap));
                    break;
                case Reacted { Reaction: var answer } when KeyOf(answer.Item) is { } key:
                    Once(answer.Attacker, answer.Fighter, Moments.ActsOf(key));
                    break;
                case Charged charged when KeyOf(charged.Cause) is { } key:
                    Once(charged.Fighter, null, Moments.Gathers(key));
                    break;
                case PowerReleased released when KeyOf(released.Cause) is { } key:
                    Once(released.Fighter, null, Moments.LetsGo(key));
                    break;
                case ElementsReacted reacted:
                    Once(reacted.Target, reacted.Fighter, Moments.Reaction(reacted.Reaction.Id));
                    // (As the numbers: also when nothing else is seen.)
                    stage.Float(new(reacted.Target, reacted.Reaction.Name, "reaction"), skipped);
                    break;
                case HpLost { Amount: > 0, Cause.Kind: CauseKind.Effect } lost when StatusOf(lost.Cause.Id) is { } id:
                    Once(lost.Fighter, null, Moments.Acts(id));
                    break;
                // (Not whoever drinks of what a status took from its bearer.)
                case HpRestored { Amount: > 0, Cause.Kind: CauseKind.Effect } got when StatusOf(got.Cause.Id) is { } id && !part.Events.Any(other => other is HpLost lost && lost.Cause == got.Cause):
                    Once(got.Fighter, null, Moments.Acts(id));
                    break;
                // (What dazes whoever has the turn isn't seen on them yet: GM5-200.)
                case EffectBegan began when Names(began.Effect).Any() && !_figures.DazesLater(began.Fighter, began.Effect.Effect):
                    Bear(began.Fighter, began.Effect, stage.Unmoved);
                    break;
                case EffectEnded { Effect.Effect: BattleEffect.Status status } ended:
                    End(ended.Fighter, status);
                    if (Paid(status, ended.Fighter, part.Events))
                        Once(ended.Fighter, null, Moments.Acts(status.Id));
                    break;
                case EffectCured { Effect.Effect: BattleEffect.Status status } cured:
                    End(cured.Fighter, status);
                    break;
                // What a masterwork puts on somebody ("equipment:<item>:mark").
                case EffectBegan began when began.Effect.Key.Split(':') is ["equipment", var item, ..] && KeyOf(new(CauseKind.Item, item, "")) is { } key:
                    Once(began.Fighter, began.Effect.By, Moments.ActsOf(key));
                    break;
                case EffectEnded ended when Lasting(ended.Effect) is { } name:
                    End(ended.Fighter, name);
                    break;
                case EffectCured cured when Lasting(cured.Effect) is { } name:
                    End(cured.Fighter, name);
                    break;
                case Fell fell:
                    EndAll(fell.Fighter);
                    Once(fell.Fighter, fell.By, Moments.Fall);
                    if (_figures.Of(fell.Fighter)?.Fighter.IsHero == true)
                        Last(fell.Fighter, Moments.Lies, stage.Unmoved);
                    break;
                case RoseAgain rose:
                    End(rose.Fighter, Moments.Lies);
                    Once(rose.Fighter, null, Moments.Rises);
                    break;
            }
        }
    }

    // "status:burning": burning (Battle.Statuses.cs keeps one of each kind on a fighter under that key).
    static string? StatusOf(string key) => key.StartsWith("status:", StringComparison.Ordinal) ? key["status:".Length..] : null;

    // What else is seen for as long as it is there: a trap that waits, the net over whoever it caught.
    static string? Lasting(TimedEffect timed) => timed.Effect switch
    {
        BattleEffect.Trap trap => Moments.Trap(trap.Kind),
        BattleEffect.Stun when timed.Key.StartsWith("trap:", StringComparison.Ordinal) => Moments.Holds(TrapKind.WeightedNet),
        _ => null,
    };

    // Whom a trap that has gone off does something to with this event: it is the event's cause, or lays an effect on them ("trap:<bearer>:smoke").
    static string? CaughtBy(TrapSprung trap, BattleEvent e) => e switch
    {
        HpLost lost when lost.Cause == trap.Cause => lost.Fighter,
        LossAwaits awaits when awaits.Cause == trap.Cause => awaits.Fighter,
        EffectBegan began when began.Effect.Key.StartsWith($"trap:{trap.Fighter}:", StringComparison.Ordinal) => began.Fighter,
        _ => null,
    };

    // What is seen of a status: its first stack's entry and each further one's beside it.
    static IEnumerable<string> Stacks(BattleEffect.Status status) => Enumerable.Range(1, Math.Max(1, status.Stacks)).Select(stack => Moments.Status(status.Id, stack));

    // All that is seen of an effect for as long as it is there.
    static IEnumerable<string> Names(TimedEffect timed) => timed.Effect is BattleEffect.Status status ? Stacks(status) : Lasting(timed) is { } name ? [name] : [];

    // Whether a status went with what it costs: the Action Points of a shock, the turn of a stun. (A steadfast fighter loses neither.)
    static bool Paid(BattleEffect.Status status, string fighter, List<BattleEvent> events) => events.Any(e =>
        status.Kind.ActionPoints > 0 && e is ActionPointsLost { Loss: ActionPointLoss.Shock } lost && lost.Fighter == fighter || status.Kind.Stuns && e is TurnLost turn && turn.Fighter == fighter);

    /// <summary>Everybody is as the battle has them: what lasts begins or ends with it.</summary>
    public void Settle(bool still)
    {
        foreach (var figure in _figures.All)
        {
            var fighter = figure.Fighter;
            var lasting = fighter.Alive ? fighter.Effects.Where(timed => !_figures.DazesLater(fighter.Id, timed.Effect)).SelectMany(Names).ToHashSet()
                : fighter.IsHero ? [Moments.Lies] : [];
            if (fighter is { Alive: true, Traits.Sparkling: true })
                lasting.Add(Moments.Sparkling);
            foreach (var over in _playing.Where(playing => playing.Fighter == fighter.Id && playing.Lasts && !lasting.Contains(playing.Name)).ToList())
                Stop(over);
            foreach (var name in lasting)
                Last(fighter.Id, name, still, already: true);
        }
    }

    /// <summary><paramref name="fighter"/> has come: what is seen of it from the first moment on.</summary>
    public void Come(Fighter fighter, bool still)
    {
        if (fighter.Traits.Sparkling)
            Last(fighter.Id, Moments.Sparkling, still);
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

    /// <summary>What is seen of <paramref name="effect"/> on <paramref name="fighter"/> begins, for as long as it is there.</summary>
    public void Bear(string fighter, TimedEffect effect, bool still = false)
    {
        foreach (var name in Names(effect))
            Last(fighter, name, still);
    }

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

    // The net and what else dazes go with the pose as a dazed one runs (GM5-196).
    void EndDaze(string fighter, Data.Battles.Battle? battle)
    {
        End(fighter, Moments.Holds(TrapKind.WeightedNet));
        foreach (var (id, status) in battle?.Rules.Elements.Statuses.Where(one => one.Value.Stuns) ?? [])
            for (var stack = 1; stack <= status.MostStacks; stack++)
                End(fighter, Moments.Status(id, stack));
    }

    void EndAll(string fighter)
    {
        foreach (var playing in _playing.Where(playing => playing.Fighter == fighter && playing.Lasts).ToList())
            Stop(playing);
    }

    // The first of the names there is an entry for. slopes: its drawings are turned as the way from whoever did it leads; flies:
    // it is on that way for so many seconds, thrown in an arc, until its blow is seen.
    void Play(string[] names, string fighter, string? by, bool still, bool already = false, bool slopes = false, double? flies = null, bool thrown = false)
    {
        if (_figures.Scene is not { } scene || _figures.Of(fighter) is not { } on)
            return;
        foreach (var name in names)
            if (Effect(name) is { } effect)
            {
                var from = _figures.Of(by) is { } other && other != on ? other : null;
                var side = from is not null && Math.Abs(from.Place.At.X - on.Place.At.X) > 1 ? Math.Sign(from.Place.At.X - on.Place.At.X) : on.Side;
                var way = from is not null && (slopes || flies is not null) ? new Way(from, on, side, flies, thrown) : null;
                if (flies is not null && way is null)
                    return;
                var playing = new Playing(this, name, effect, fighter, on, scene, side, way);
                _playing.Add(playing);
                if (_seen.Add(name))
                    Log.Info("Stage", $"seen: {name}");
                if (already)
                    playing.Begun();
                playing.Advance(0, still);
                return;
            }
    }

    // What belongs to a fighter's place and not to its body: a trap that waits there or goes off, and where it was as it leapt back.
    static bool Stays(string name) => Laid(name) || name is Moments.Evade or Moments.Evaded || name.StartsWith(Moments.Miss, StringComparison.Ordinal);

    // Of those a trap doesn't go with its bearer either who dashes to a foe, steps aside or flees.
    static bool Laid(string name) => name.StartsWith("trap-", StringComparison.Ordinal) && !name.EndsWith("-holds", StringComparison.Ordinal) && !name.EndsWith("-catches", StringComparison.Ordinal);

    // What is seen once and goes with the figure all the same: what a trap or a masterwork does to whoever struck, who is on the way home,
    // and the dust of a fall, which rises where the body comes to lie.
    static bool Along(string name) => name == Moments.Fall || name.EndsWith("-catches", StringComparison.Ordinal) || name.StartsWith(Moments.Masterwork, StringComparison.Ordinal) && name.EndsWith("-acts", StringComparison.Ordinal);

    /// <summary>The way of what flies from one figure to another, as both stand when it leaves; the stage's metres.</summary>
    sealed class Way
    {
        readonly Vector3 _from, _to;
        readonly float _fromSize, _toSize, _arc;

        /// <param name="side">Which way whoever shot stands.</param>
        /// <param name="takes">How long it flies, seconds; none: it is there.</param>
        public Way(StageFigure from, StageFigure to, int side, double? takes, bool thrown)
        {
            Takes = takes;
            // As large as whoever shot it, and smaller or larger as the place it comes to.
            (_fromSize, _toSize) = (from.Size * from.Ground.World.M11, from.Size * to.Ground.World.M11);
            Vector3 High(StageFigure figure, float aside) => figure.Body + new Vector3(side * aside, Aim, 0) * figure.Size * figure.Ground.World.M11;
            (_from, _to) = (High(from, -Leaves), High(to, Arrives));
            var way = BattleView.SeenAt(_to, 1, 1) - BattleView.SeenAt(_from, 1, 1);
            Slope = thrown ? 0 : MathF.Atan2(way.Y, MathF.Abs(way.X)) * 180 / MathF.PI;
            _arc = thrown ? Arc * _fromSize + ArcMore * Vector3.Distance(_from, _to) : 0;
        }

        public double? Takes { get; }

        /// <summary>How far it leads down as it is seen, degrees.</summary>
        public float Slope { get; }

        /// <summary>Where the feet of what flies would be after this share of the way, and how large it is there.</summary>
        public (Vector3 Place, float Size) At(float share)
        {
            var size = float.Lerp(_fromSize, _toSize, share);
            return (Vector3.Lerp(_from, _to, share) + new Vector3(0, _arc * 4 * share * (1 - share) - Aim * size, 0), size);
        }
    }

    // Its drawings go at once; the particles that fly already go on, and no more come.
    void Stop(Playing playing)
    {
        LetGo(playing);
        playing.Stop();
        _playing.Remove(playing);
        _leaving.Add(playing);
    }

    void LetGo(Playing playing)
    {
        foreach (var light in playing.Lights)
            _going.Add((light, 0));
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
        if (_playing.Count == 0 && _going.Count == 0 && !_changed)
            return;
        for (var i = _playing.Count - 1; i >= 0; i--)
            if (!_playing[i].Advance(seconds, still))
                Stop(_playing[i]);
        var shaken = Vector2.Zero;
        foreach (var playing in _playing)
            shaken += playing.Shaken;
        _figures.Shake(shaken);
        _changed = shaken != Vector2.Zero;
        Shine(seconds, still);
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

    // Sky and ground in all the lights there are. (Nothing may move: there is none, for the whole sky would leap to it and back.)
    void Shine(double seconds, bool still)
    {
        _lit.Clear();
        foreach (var playing in _playing)
            _lit.AddRange(playing.Lights);
        if (still)
            _going.Clear();
        for (var i = _going.Count - 1; i >= 0; i--)
        {
            var (light, since) = _going[i];
            if ((since += seconds) >= light.Light.Goes)
                _going.RemoveAt(i);
            else
            {
                _going[i] = (light, since);
                _lit.Add(light.CutOff(since));
            }
        }
        _figures.Shine(_figures.Light.Together(_lit, seconds));
    }

    // No light any more, at once.
    void Dark()
    {
        _going.Clear();
        _figures.Shine(_figures.Light.Together([], 0));
    }

    /// <summary>A fighter is gone, its place with it, and all that hung there.</summary>
    public void Remove(string fighter)
    {
        foreach (var playing in _playing.Where(playing => playing.Fighter == fighter && playing.Hangs))
            LetGo(playing);
        foreach (var on in new[] { _playing, _leaving })
            on.RemoveAll(playing => playing.Fighter == fighter && playing.Hangs);
        _fading.Remove(fighter);
    }

    /// <summary>The page is hidden: what is seen once is over. What lasts is there when it opens again.</summary>
    public void Hide()
    {
        foreach (var over in _playing.Where(playing => !playing.Lasts).Concat(_leaving))
            over.Remove();
        _playing.RemoveAll(playing => !playing.Lasts);
        _leaving.Clear();
        Dark();
        _held = 0;
    }

    /// <summary>The battle was left.</summary>
    public void Clear()
    {
        foreach (var playing in _playing.Concat(_leaving))
            playing.Remove();
        _playing.Clear();
        _leaving.Clear();
        Dark();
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
        readonly Way? _way;
        // The figure whose body it follows.
        readonly StageFigure? _goes;
        readonly int _side;
        double _time, _left;

        /// <param name="side">Which way X goes on the stage: 1 to the right.</param>
        /// <param name="way">The way it comes from whoever did it, if it is turned or flies as that leads.</param>
        public Playing(StageEffects owner, string name, StageEffect effect, string fighter, StageFigure on, SceneView scene, int side, Way? way = null)
        {
            // (What flies is seen for as long as it flies, whatever repeats.)
            (_owner, _effect, Name, Fighter, Lasts) = (owner, effect, name, fighter, effect.Repeats > 0 && way?.Takes is null);
            (_side, _way) = (side, way);
            _left = effect.StillFor;
            // What lasts goes where the figure goes (a trap: where its place goes); the rest stays where it happened.
            Hangs = Lasts || Along(name);
            var place = Laid(name) ? on.Home : on.Ground;
            _node = (Hangs ? place : scene.Root).Add("effect");
            _goes = Hangs && !Stays(name) ? on : null;
            if (!Hangs)
                _node.Translation = Stays(name) ? place.World.Translation : on.Body;
            _size = on.Size * (Hangs ? 1 : place.World.M11);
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

        /// <summary>It hangs on the figure and is gone with it.</summary>
        public bool Hangs { get; }

        /// <summary>It is on its way, until the blow it is for is seen.</summary>
        public bool Flies => _way?.Takes is not null;

        /// <summary>It is seen until what it shows is over.</summary>
        public bool Lasts { get; }

        /// <summary>The colour the figure leans toward now, and how far.</summary>
        public (Vector4 Colour, float Share) Tinted { get; private set; }

        /// <summary>How far the stage is shaken now, px.</summary>
        public Vector2 Shaken { get; private set; }

        /// <summary>The lights it throws on sky and ground now.</summary>
        public List<StageLight.Shining> Lights { get; } = [];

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
                    // (A light that is still there goes while it comes anew: together they are one that stays.)
                    _owner.LetGo(this);
                    _begun.RemoveWhere(part => part.At >= _effect.RepeatsFrom);
                }
            }
            if (_goes is { } body)
                _node.Translation = new(body.Leapt, 0, 0);
            if (_way is { Takes: { } takes } way)
            {
                var (place, size) = way.At((float)Math.Min(1, _time / takes));
                _node.SetLocal(place, Quaternion.Identity, new Vector3(size * _side, size, size));
            }
            Tinted = default;
            Shaken = default;
            Lights.Clear();
            foreach (var part in _effect.Parts)
                if (_time >= part.At)
                    Show(part, _time - part.At, still);
            foreach (var (part, node, pictures) in _drawn)
                Picture(part, node, pictures, _time - part.At, _way?.Slope ?? 0);
            return !Spent() || still || Lasts || Flies || _time < End;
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
                // (One that nobody saw begin, for nothing might move then, isn't seen later either: the sky would leap.)
                case StagePart.Light light when since < light.Lasts:
                    if (still)
                        _begun.Add(part);
                    else if (!_begun.Contains(part))
                        Lights.Add(StageLight.Shining.Of(light, since));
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

        static void Picture(StagePart.Drawn part, SceneNode node, SceneNode?[] pictures, double since, float slope)
        {
            var now = since < 0 ? -1 : (int)Math.Floor(since / part.Every + 1e-6);
            var shown = now >= 0 && now < pictures.Length * part.Rounds ? now % pictures.Length : -1;
            for (var i = 0; i < pictures.Length; i++)
                if (pictures[i] is { } picture)
                    picture.Hidden = i != shown;
            if (shown < 0)
                return;
            var share = (float)(since / (part.Every * part.Rounds * pictures.Length));
            var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (part.Angle + slope) * MathF.PI / 180);
            // (All of it turns about the height at which a shot arrives.)
            var place = part.Place + part.Moves * (float)since;
            if (slope != 0)
                place = Vector3.Transform(place - new Vector3(0, Aim, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, slope * MathF.PI / 180)) + new Vector3(0, Aim, 0);
            node.SetLocal(At(place), (part.Lies ? Lying : Facing) * turned, new Vector3(part.Size * float.Lerp(1, part.Grows, share)));
        }

        /// <summary>It is over: its drawings go at once, and no more particles come.</summary>
        public void Stop()
        {
            Tinted = default;
            Lights.Clear();
            foreach (var (emitter, _) in _emitters)
                emitter.EndStream();
            foreach (var (_, node, _) in _drawn)
                node.Remove();
        }

        /// <summary>Nothing of it is left on the stage.</summary>
        public void Remove() => _node.Remove();
    }
}
