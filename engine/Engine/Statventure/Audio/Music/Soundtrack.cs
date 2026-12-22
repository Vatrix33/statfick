using Statventure.Core;

namespace Statventure.Audio;

/// <summary>
/// The game's music (Docs/Audio.md, step 6): music.js's master chain (a gain of 0.58 × the volume
/// into a limiter), its themes performed by the composer port, and its switching: <see cref="Play"/>
/// fades the theme playing out over 0.55 s (and lets its bus go 1.8 s later) while the new one fades
/// in over 0.8 s, scheduling steps 0.2 s ahead. With a crossfade's length (music.js's 4 s from one region's
/// theme to another's) the theme playing plays on in its own score while it fades out over that time and
/// the new one fades in over the same. Themes are named by the old game's ids
/// ("alder-vale", "combat@alder-vale", a boss's id); which one plays, and how it changes, is the game's choice. The
/// themes and the composer's instruments come from a <see cref="MusicLibrary"/>. The
/// renderer calls <see cref="Schedule"/> before each render quantum (music.js runs it every 45 ms;
/// the notes come out the same, all of them being scheduled ahead of their time). Under an
/// <see cref="AudioSystem"/> the game's calls are queued and applied by the audio thread before its
/// next quantum (step 7's decision), "now" being the graph's time then. <see cref="PlayAt"/> and
/// <see cref="StopAt"/> make the same switch at a time on the audio clock, in the quantum it falls in,
/// "now" being that time (Docs/Scene.md, S6-B).
/// </summary>
public sealed class Soundtrack
{
    const double MasterLevel = 0.58;
    /// <summary>music.js's fades of a plain switch: the new theme's in, the old one's out.</summary>
    const double FadeIn = 0.8, FadeOut = 0.55;
    /// <summary>How long after a switch or a stop its old bus is let go: 1.8 s, after a crossfade that much more than its length.</summary>
    const double LetGo = 1.8;

    /// <summary>A performance with its own place in its score: the next step, when it starts, and when its last may (a crossfade's end).</summary>
    sealed class Playing(Performance performance, double firstStep)
    {
        public Performance Performance { get; } = performance;
        public GainNode Bus => Performance.Output;
        public double Next { get; private set; } = firstStep;
        public double Until { get; set; } = double.PositiveInfinity;
        double _step;

        /// <summary>music.js's schedule for the theme playing: one half a second behind goes on 40 ms from now.</summary>
        public void CatchUp(double now)
        {
            if (Next < now - 0.5)
                Next = now + 0.04;
        }

        /// <summary>Every step that starts within 0.2 s, and before <see cref="Until"/>.</summary>
        public void Advance(double now)
        {
            while (Next < Math.Min(now + 0.2, Until))
            {
                Performance.Step(_step, Next);
                Next += Performance.StepSeconds;
                _step++;
            }
        }
    }

    readonly GainNode _master;
    /// <summary>The faded buses waiting to be let go, each once.</summary>
    readonly List<(double Time, GainNode Bus)> _faded = [];
    readonly Action<Action>? _dispatch;
    readonly AudioSchedule _schedule;
    /// <summary>The composer's way to the graph for the library the audio thread plays (a new one after <see cref="Use"/>).</summary>
    GraphBuilder _builder;
    Func<string, PreparedRoom?>? _preparedRooms;
    /// <summary>The theme the game's last <see cref="Play(string, double)"/> asked for (null after <see cref="Stop"/>): what plays once its calls are applied.</summary>
    string? _requested;
    Playing? _playing;
    /// <summary>music.js's `fading`: the themes crossed over from, the oldest first, each playing on until its fade's end.</summary>
    readonly List<Playing> _fading = [];
    double _volume;

    /// <summary>Every theme's id, in the library's order (the old game's: regions, the battle theme and its regional arrangements, bosses).</summary>
    public IReadOnlyList<string> Themes => Library.Themes;

    /// <summary>The themes, instruments, percussion voices and rooms this plays.</summary>
    public MusicLibrary Library { get; private set; }

    /// <summary>
    /// music.js's setupAudio for the composer's themes: master gain → DynamicsCompressor (−18 dB,
    /// knee 18, ratio 3, attack 6 ms, release 220 ms) → <paramref name="destination"/>. Exports
    /// (renderOffline) keep the original loudness whatever the volume. The old score engine's delay and
    /// hall are left out: no theme feeds them, so they only ever add zeros.
    /// </summary>
    internal Soundtrack(AudioGraph graph, AudioNode destination, MusicLibrary library, double volume = 1, bool export = false, Action<Action>? dispatch = null,
        Func<string, PreparedRoom?>? preparedRooms = null)
    {
        Library = library;
        _builder = new GraphBuilder(graph, library) { PreparedRooms = preparedRooms };
        _preparedRooms = preparedRooms;
        _dispatch = dispatch;
        _schedule = new AudioSchedule(graph);
        _volume = Math.Clamp(volume, 0, 1);
        _master = new GainNode(graph);
        _master.Gain.Value = (float)(MasterLevel * (export ? 1 : _volume));
        var limiter = new DynamicsCompressorNode(graph);
        limiter.Threshold.Value = -18;
        limiter.Knee.Value = 18;
        limiter.Ratio.Value = 3;
        limiter.Attack.Value = 0.006f;
        limiter.Release.Value = 0.22f;
        _master.Connect(limiter);
        limiter.Connect(destination);
    }

    AudioGraph Graph => _builder.Graph;

    /// <summary>The composer's two seconds of noise on this graph (the sound effects use it too).</summary>
    internal AudioBuffer Noise => ComposerKit.For(_builder).Noise;

    /// <summary>The theme playing (as the audio thread last applied the calls), or null. A theme fading out isn't the one playing.</summary>
    public string? Theme { get; private set; }

    /// <summary>Themes still playing on while they fade out in a crossfade (as the audio thread last applied the calls).</summary>
    internal int Fading => _fading.Count;

    /// <summary>Buses connected to the master gain: the theme playing's and every faded one's not let go yet.</summary>
    internal int Buses => _master.Input(0).Connections.Count;

    /// <summary>Faded buses waiting to be let go.</summary>
    internal int Faded => _faded.Count;

    /// <summary>
    /// A theme started or scheduled, logged when this is the music an <see cref="AudioSystem"/> plays (its calls go to the
    /// audio thread: <see cref="_dispatch"/>), the music a program's player hears. Not for the soundtracks made apart, which
    /// no one hears: <see cref="AudioSystem.WarmUp"/>'s throwaway graph (it plays three themes into it at every start),
    /// the offline renders, the tests' graphs.
    /// </summary>
    void Started(string line)
    {
        if (_dispatch != null)
            Log.Info("Audio", line);
    }

    /// <summary>Runs <paramref name="action"/> on the audio thread before its next quantum, or now without one.</summary>
    void Dispatch(Action action)
    {
        if (_dispatch != null)
            _dispatch(action);
        else
            action();
    }

    /// <summary>The volume, 0 to 1: the master gain ramps to 0.58 × it over 40 ms (music.js's setVolume).</summary>
    public double Volume
    {
        get => _volume;
        set
        {
            if (!double.IsFinite(value))
                return;
            var volume = _volume = Math.Clamp(value, 0, 1);
            Dispatch(() => ApplyVolume(volume));
        }
    }

    void ApplyVolume(double volume)
    {
        var now = Graph.CurrentTime;
        _master.Gain.CancelScheduledValues(now);
        _master.Gain.SetValueAtTime(_master.Gain.Value, now);
        _master.Gain.LinearRampToValueAtTime((float)(MasterLevel * volume), now + 0.04);
    }

    /// <summary>A performance of <paramref name="compiled"/> into the master gain, as renderOffline makes it.</summary>
    internal Performance Perform(CompiledTheme compiled) => new(_builder, compiled, _master);

    /// <summary>
    /// Plays <paramref name="themeId"/> from its start (music.js's sync when the desired theme changes):
    /// the old bus fades out, the new performance's bus fades in from 0 over 0.8 s, its first step 60 ms
    /// from now. Playing the theme that is playing does nothing. A theme the library doesn't have is an
    /// <see cref="ArgumentException"/>. The music an <see cref="AudioSystem"/> plays logs it, "[Audio] theme &lt;id&gt;
    /// started" (GM1-P21: a program's log says every theme it starts, so a check can read that none was).
    /// <para>
    /// With <paramref name="crossfade"/> seconds above 0 the theme playing isn't cut short: its bus is held and ramped to 0
    /// over that time while it plays on in its own score, and the new performance's bus fades in from 0 over the same (music.js's
    /// `fadeOut`, 4 s from one region to another). Themes already fading out from an earlier crossfade go on fading, whatever
    /// is played next (a battle's plain switch too); only <see cref="Stop"/> ends them all. With nothing playing there is
    /// nothing to cross over from: a plain start. A crossfade's line in the log ends "started, crossing over in &lt;crossfade&gt; s".
    /// </para>
    /// </summary>
    public void Play(string themeId, double crossfade = 0)
    {
        RequireLength(crossfade);
        if (Library.Compiled(themeId) is not { } compiled)
            throw new ArgumentException($"No theme '{themeId}'", nameof(themeId));
        Started($"theme {themeId} started{Crossing(_requested is null ? 0 : crossfade)}");
        // If the worker is still preparing this room (just after start), the caller waits for it, not the audio thread.
        _preparedRooms?.Invoke(compiled.Room);
        _requested = themeId;
        Dispatch(() => Play(themeId, compiled, crossfade: crossfade));
    }

    static void RequireLength(double crossfade)
    {
        if (!double.IsFinite(crossfade) || crossfade < 0)
            throw new ArgumentOutOfRangeException(nameof(crossfade), crossfade, "a crossfade's length is a finite number of seconds, 0 or more");
    }

    static string Crossing(double crossfade) => crossfade > 0 ? FormattableString.Invariant($", crossing over in {crossfade:0.###} s") : "";

    /// <summary>
    /// <see cref="Play(string, double)"/> at <paramref name="time"/> on the audio clock (<see cref="AudioSystem.Time"/>; a
    /// time past when the audio thread takes the call: at once): in the quantum it falls in, music.js's fades
    /// from that time (the old bus held there and ramped to 0 over 0.55 s, the new one from 0 to 1 over 0.8 s,
    /// its first step 60 ms after it); the theme playing then does nothing. The handle cancels it until then. The music
    /// an <see cref="AudioSystem"/> plays logs it, "[Audio] theme &lt;id&gt; scheduled at &lt;time&gt; s" (GM1-P21).
    /// With a <paramref name="crossfade"/> above 0, <see cref="Play(string, double)"/>'s crossfade from that time.
    /// </summary>
    public ScheduledSound PlayAt(double time, string themeId, double crossfade = 0)
    {
        if (!double.IsFinite(time))
            throw new ArgumentOutOfRangeException(nameof(time), time, "a time on the audio clock is a finite number");
        RequireLength(crossfade);
        var compiled = Prepared(themeId);
        Started($"theme {themeId} scheduled at {time:0.###} s{Crossing(crossfade)}");
        var sound = NewSound(time);
        Dispatch(() => Schedule(sound, themeId, compiled, crossfade));
        return sound;
    }

    /// <summary><see cref="Stop"/> at <paramref name="time"/> on the audio clock: the theme playing then fades out from that time.</summary>
    public ScheduledSound StopAt(double time)
    {
        if (!double.IsFinite(time))
            throw new ArgumentOutOfRangeException(nameof(time), time, "a time on the audio clock is a finite number");
        var sound = NewSound(time);
        Dispatch(() => ScheduleStop(sound));
        return sound;
    }

    /// <summary>The theme compiled, its room ready (an <see cref="ArgumentException"/> for a theme the library hasn't).</summary>
    internal CompiledTheme Prepared(string themeId)
    {
        if (Library.Compiled(themeId) is not { } compiled)
            throw new ArgumentException($"No theme '{themeId}'", nameof(themeId));
        _preparedRooms?.Invoke(compiled.Room);
        return compiled;
    }

    internal ScheduledSound NewSound(double time) => new(time, _schedule, Dispatch);

    /// <summary>
    /// On the audio thread: <paramref name="sound"/> switches to the theme at its time. Its compiled theme is the
    /// library's when it was made (a reload before its time doesn't change it); once applied it is what the
    /// game's last call asked for, as for <see cref="Play(string, double)"/>.
    /// </summary>
    internal void Schedule(ScheduledSound sound, string themeId, CompiledTheme compiled, double crossfade = 0) => _schedule.Add(sound, when =>
    {
        _requested = themeId;
        Play(themeId, compiled, when, crossfade);
    });

    /// <summary>On the audio thread, now (a sequence's music cue at a skip, Q28): the switch to the theme (null: the stop) with the usual fades, as the game's call.</summary>
    internal void ApplyNow(string? themeId, CompiledTheme? compiled)
    {
        _requested = themeId;
        if (themeId is null)
            StopNow();
        else
            Play(themeId, compiled!);
    }

    /// <summary>On the audio thread: <paramref name="sound"/> stops the music at its time.</summary>
    internal void ScheduleStop(ScheduledSound sound) => _schedule.Add(sound, when =>
    {
        _requested = null;
        StopNow(when);
    });

    /// <summary>
    /// Plays <paramref name="library"/> from now on (the data reloaded; Docs/Assets.md, S9-D), on the game's
    /// thread: later calls use it at once; the theme playing restarts from its start with the new data,
    /// through the switch <see cref="Play(string, double)"/> makes, when its music changed (its theme, or any
    /// instrument, percussion voice or room: <see cref="MusicLibrary.SameMusic"/>); else, or when the new
    /// library hasn't that theme, it plays on as it was.
    /// </summary>
    internal void Use(MusicLibrary library, Func<string, PreparedRoom?>? preparedRooms)
    {
        var builder = new GraphBuilder(Graph, library) { PreparedRooms = preparedRooms };
        // The composer's noise now, not on the audio thread (as for the first library).
        ComposerKit.For(builder);
        var themeId = _requested;
        var restart = themeId is not null && !Library.SameMusic(library, themeId) ? library.Compiled(themeId) : null;
        if (restart is not null)
            preparedRooms?.Invoke(restart.Room);
        Library = library;
        _preparedRooms = preparedRooms;
        Dispatch(() =>
        {
            _builder = builder;
            if (restart is null)
                return;
            // Played again from its start, as a switch from the theme playing.
            Theme = null;
            Play(themeId!, restart);
        });
    }

    /// <summary>
    /// <see cref="Play(string, double)"/> of a compiled theme (the tests' small themes), at <paramref name="at"/> (by default the
    /// quantum's start): music.js's sync.
    /// </summary>
    internal void Play(string themeId, CompiledTheme compiled, double? at = null, double crossfade = 0)
    {
        if (themeId == Theme)
            return;
        var now = at ?? Graph.CurrentTime;
        var fadeIn = FadeIn;
        if (_playing is { } old)
            if (crossfade > 0)
            {
                Fade(old.Bus, now, crossfade, crossfade + LetGo);
                old.Until = now + crossfade;
                _fading.Add(old);
                fadeIn = crossfade;
            }
            else
                Retire(old.Bus, now);
        _playing = new Playing(new Performance(_builder, compiled, _master), now + 0.06);
        _playing.Bus.Gain.SetValueAtTime(0, now);
        _playing.Bus.Gain.LinearRampToValueAtTime(1, now + fadeIn);
        Theme = themeId;
        Advance();
    }

    /// <summary>Fades out the theme playing and every one still fading from a crossfade, over 0.55 s (music.js's stop).</summary>
    public void Stop()
    {
        _requested = null;
        Dispatch(() => StopNow());
    }

    /// <summary>The music's stop at <paramref name="at"/> (by default the quantum's start).</summary>
    internal void StopNow(double? at = null)
    {
        var now = at ?? Graph.CurrentTime;
        foreach (var fading in _fading)
            Retire(fading.Bus, now);
        _fading.Clear();
        if (_playing is { } old)
            Retire(old.Bus, now);
        _playing = null;
        Theme = null;
    }

    /// <summary>music.js's retire at <paramref name="now"/>: 0.55 s, let go 1.8 s later.</summary>
    void Retire(GainNode bus, double now) => Fade(bus, now, FadeOut, LetGo);

    /// <summary>
    /// The one way a bus fades out, music.js's retire and fadeOut at <paramref name="now"/>: held where it is, ramped to 0 over
    /// <paramref name="seconds"/>, disconnected <paramref name="letGo"/> seconds from now. Held while it still fades in (or
    /// out) at a quantum's start whose time, read back as frames, rounds below the quantum's first frame (about 1 in 14), Blink
    /// loses the value and the bus is silent at once: the old game's way in Chromium, measured (Docs/Audio.md, "The region crossfade").
    /// </summary>
    void Fade(GainNode bus, double now, double seconds, double letGo)
    {
        bus.Gain.CancelAndHoldAtTime(now);
        bus.Gain.LinearRampToValueAtTime(0, now + seconds);
        // A stop during a crossfade lets its fading buses go sooner than their crossfade would.
        _faded.RemoveAll(f => f.Bus == bus);
        _faded.Add((now + letGo, bus));
    }

    /// <summary>
    /// Before each render quantum, on the thread that renders: applies the switches and stops at a time
    /// that fall in this quantum (each at its time), lets the faded buses go that are due (at the first quantum
    /// boundary at or after their time) and schedules every step that starts within 0.2 s (music.js's
    /// schedule), the fading themes' first.
    /// </summary>
    internal void Schedule()
    {
        _schedule.ApplyDue();
        Advance();
    }

    /// <summary>Switches and stops at a time waiting for it (as the audio thread last applied the calls).</summary>
    internal int Pending => _schedule.Count;

    /// <summary>The buses due let go, then every step that starts within 0.2 s: each fading theme's (none from its fade's end on, which drops it), the theme playing's.</summary>
    void Advance()
    {
        var now = Graph.CurrentTime;
        for (var i = 0; i < _faded.Count;)
            if (Math.Ceiling(Math.Floor(_faded[i].Time * Graph.SampleRateF) / AudioGraph.RenderQuantumFrames) * AudioGraph.RenderQuantumFrames <= Graph.CurrentSampleFrame)
            {
                _faded[i].Bus.Disconnect();
                _faded.RemoveAt(i);
            }
            else
                i++;
        for (var i = 0; i < _fading.Count;)
        {
            _fading[i].Advance(now);
            if (_fading[i].Until > now)
                i++;
            else
                _fading.RemoveAt(i);
        }
        if (_playing == null)
            return;
        _playing.CatchUp(now);
        _playing.Advance(now);
    }

    /// <summary>The length of music.js's renderOffline of a theme: one pass of the form plus 4.5 s of tail.</summary>
    internal static int OfflineLength(MusicLibrary library, string themeId, float sampleRate)
    {
        var compiled = library.Compiled(themeId) ?? throw new ArgumentException($"No theme '{themeId}'", nameof(themeId));
        return (int)Math.Ceiling((compiled.TotalSteps * compiled.StepSeconds + 4.5) * sampleRate);
    }

    /// <summary>
    /// music.js's renderOffline: a stereo offline graph at <paramref name="sampleRate"/>, the master
    /// chain at export loudness, every step of one pass of the form scheduled at 0.05 + n · stepSeconds
    /// up front, rendered for <see cref="OfflineLength"/> frames.
    /// </summary>
    internal static float[][] RenderOffline(MusicLibrary library, string themeId, float sampleRate = 44100, Random? summingOrder = null)
    {
        var compiled = library.Compiled(themeId) ?? throw new ArgumentException($"No theme '{themeId}'", nameof(themeId));
        var graph = new AudioGraph(sampleRate, 2) { SummingOrder = summingOrder };
        var soundtrack = new Soundtrack(graph, graph.Destination, library, export: true);
        var performance = soundtrack.Perform(compiled);
        for (var index = 0; index < compiled.TotalSteps; index++)
            performance.Step(index, 0.05 + index * compiled.StepSeconds);
        return graph.RenderOffline(OfflineLength(library, themeId, sampleRate));
    }
}
