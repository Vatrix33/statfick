using System.Collections.Concurrent;

namespace Statventure.Audio;

/// <summary>
/// The game's sound effects (Docs/Audio.md, step 8, and "Held sounds"): patches registered by id and played on
/// the effects bus, dry, with a volume, pan and pitch from the caller and optional per-play ranges
/// drawn from a seeded mulberry32. Past a patch's voice limit, or the overall 32, the oldest voice
/// fades out over 5 ms and the new one plays. Calls are queued and applied by the audio thread before
/// its next quantum, like the music's; a finished voice's nodes are disconnected at the end of the
/// quantum its last layer ended in. <see cref="PlayAt"/> plays at a time on the audio clock: the voice is
/// made in the quantum its time falls in (the limits and the per-play draws then) and starts at its
/// sample (Docs/Scene.md, S6-C). <see cref="Start"/> plays a patch the game keeps hold of: its handle fades it to another
/// volume, lets it go or stops it, and a held patch (<see cref="EffectPatch.Held"/>) goes on until then.
/// </summary>
public sealed class SoundEffects
{
    /// <summary>The most voices sounding at once, over all patches.</summary>
    public const int MaxVoicesOverall = 32;
    /// <summary>The shortest fade, a stolen voice's too: 5 ms, without a click.</summary>
    internal const double ShortestFade = 0.005;

    /// <summary>The seconds of noise a held patch's layers loop: in the two of a short sound's a rain would pulse, the ear knowing them again.</summary>
    const int HeldNoiseSeconds = 12;

    /// <summary>A patch as registered, with what its voices need made beforehand; <paramref name="Noise"/> is what its noise layers loop.</summary>
    internal sealed record Registered(string Id, EffectPatch Patch, PeriodicWave?[] Waves, AudioBuffer Noise);

    /// <summary>A layer as it sounds: its source and envelope, when it starts and when it stops (a held one: not yet).</summary>
    internal sealed class SoundingLayer(EffectLayer layer, AudioScheduledSourceNode source, GainNode envelope, double start)
    {
        public EffectLayer Layer { get; } = layer;
        public AudioScheduledSourceNode Source { get; } = source;
        public GainNode Envelope { get; } = envelope;
        public double StartsAt { get; } = start;
        double _stopsAt = double.PositiveInfinity;

        /// <summary>Stops it at <paramref name="time"/>, unless it stops before.</summary>
        public void Stop(double time)
        {
            if (time >= _stopsAt)
                return;
            _stopsAt = time;
            Source.Stop(time);
        }
    }

    /// <summary>A sound's nodes while it sounds.</summary>
    internal sealed class Voice(PlayingSound sound, GainNode gain, List<SoundingLayer> layers)
    {
        public PlayingSound Sound { get; } = sound;
        public string Patch => Sound.Registered.Id;
        public GainNode Gain { get; } = gain;
        public List<SoundingLayer> Layers { get; } = layers;
        /// <summary>Whether it goes on by itself: a held patch's voice, until it is let go, stopped or stolen.</summary>
        public bool Held { get; private set; } = sound.Registered.Patch.Held;
        /// <summary>When a held voice's fade to nothing ends: its nodes go then.</summary>
        public double SilentFrom { get; set; } = double.PositiveInfinity;

        /// <summary>It ends by itself from here on.</summary>
        public void LetGo()
        {
            Held = false;
            SilentFrom = double.PositiveInfinity;
        }
    }

    readonly AudioGraph _graph;
    readonly AudioNode _bus;
    readonly AudioBuffer _noise;
    readonly Lazy<AudioBuffer> _heldNoise;
    readonly Action<Action> _dispatch;
    readonly ConcurrentDictionary<string, Registered> _patches = new();
    /// <summary>The voices that count, the oldest first (a stolen one no longer does).</summary>
    readonly List<Voice> _voices = [];
    readonly AudioSchedule _schedule;
    Mulberry32 _random = new(DefaultSeed);

    const uint DefaultSeed = 7001, HeldNoiseSeed = 9002;

    internal SoundEffects(AudioGraph graph, AudioNode bus, AudioBuffer noise, Action<Action> dispatch)
    {
        _graph = graph;
        _bus = bus;
        _noise = noise;
        _heldNoise = new(() =>
        {
            var random = new Mulberry32(HeldNoiseSeed);
            var buffer = new AudioBuffer(1, (int)(graph.SampleRate * HeldNoiseSeconds), graph.SampleRateF);
            foreach (ref var sample in buffer.GetChannelData(0).AsSpan())
                sample = (float)(random.Next() * 2 - 1);
            return buffer;
        });
        _dispatch = dispatch;
        _schedule = new AudioSchedule(graph);
    }

    /// <summary>Makes <paramref name="patch"/> playable as <paramref name="id"/> (a patch registered again replaces the old one for later plays).</summary>
    public void Register(string id, EffectPatch patch)
    {
        if (patch.Problem() is { } problem)
            throw new ArgumentException($"Effect '{id}' {problem}", nameof(patch));
        var waves = new PeriodicWave?[patch.Layers.Length];
        for (var i = 0; i < waves.Length; i++)
        {
            if (patch.Layers[i] is not { Source: EffectSource.Harmonics, Harmonics: { } harmonics })
                continue;
            // Made here, not on the audio thread, as the held patches' noise is: a periodic wave's tables take a while.
            var imag = harmonics.Select(h => (float)h).ToArray();
            waves[i] = _graph.CreatePeriodicWave(new float[imag.Length], imag);
        }
        _patches[id] = new Registered(id, patch, waves, patch.Held ? _heldNoise.Value : _noise);
    }

    /// <summary>Starts the generator behind the patches' ranges and noise offsets anew (for replays).</summary>
    public void Seed(uint seed) => _dispatch(() => _random = new Mulberry32(seed));

    /// <summary>Plays a registered patch once: <paramref name="volume"/> and <paramref name="pitch"/> as multipliers, <paramref name="pan"/> from −1 to 1.</summary>
    public void Play(string id, double volume = 1, double pan = 0, double pitch = 1)
    {
        var registered = Once(Checked(id, volume, pan, pitch));
        _dispatch(() => Begin(new PlayingSound(this, registered, volume, pan, pitch), _graph.CurrentTime));
    }

    /// <summary>
    /// Starts a registered patch as <see cref="Play"/> plays it, and gives its handle: it can be faded to another volume, let go
    /// and stopped. A held patch goes on until then; at volume 0 it is silent and costs nothing until it is faded up.
    /// </summary>
    public PlayingSound Start(string id, double volume = 1, double pan = 0, double pitch = 1)
    {
        var sound = new PlayingSound(this, Checked(id, volume, pan, pitch), volume, pan, pitch);
        _dispatch(() => Begin(sound, _graph.CurrentTime));
        return sound;
    }

    /// <summary>
    /// Plays a registered patch once at <paramref name="time"/> on the audio clock (<see cref="AudioSystem.Time"/>;
    /// a time past when the audio thread takes the call: at once), as <see cref="Play"/> would play it if it
    /// were called in that quantum, started at that sample: the limits and the per-play draws are the
    /// quantum's (S6-C). The handle cancels it until then.
    /// </summary>
    public ScheduledSound PlayAt(double time, string id, double volume = 1, double pan = 0, double pitch = 1)
    {
        if (!double.IsFinite(time))
            throw new ArgumentOutOfRangeException(nameof(time), time, "a time on the audio clock is a finite number");
        var registered = Once(Checked(id, volume, pan, pitch));
        var sound = NewSound(time);
        _dispatch(() => Schedule(sound, registered, volume, pan, pitch));
        return sound;
    }

    Registered Checked(string id, double volume, double pan, double pitch)
    {
        if (!_patches.TryGetValue(id, out var registered))
            throw new ArgumentException($"No effect '{id}'", nameof(id));
        if (!double.IsFinite(volume) || !double.IsFinite(pan) || !double.IsFinite(pitch) || !(pitch > 0))
            throw new ArgumentOutOfRangeException(nameof(pitch), "the volume, pan and pitch must be finite, the pitch above 0");
        return registered;
    }

    /// <summary>A held patch is refused where nothing could end it: only <see cref="Start"/> gives a handle.</summary>
    static Registered Once(Registered registered) => registered.Patch.Held
        ? throw new InvalidOperationException($"the effect '{registered.Id}' is held: it goes on until it is stopped, so it can't be played once")
        : registered;

    /// <summary>The patch registered as <paramref name="id"/> now, or null.</summary>
    internal Registered? Find(string id) => _patches.GetValueOrDefault(id);

    /// <summary>A handle for a play at <paramref name="time"/> (scheduled with <see cref="Schedule"/>).</summary>
    internal ScheduledSound NewSound(double time) => new(time, _schedule, _dispatch);

    /// <summary>On the audio thread: <paramref name="sound"/> plays <paramref name="registered"/> at its time.</summary>
    internal void Schedule(ScheduledSound sound, Registered registered, double volume, double pan, double pitch) =>
        _schedule.Add(sound, when => Begin(new PlayingSound(this, registered, volume, pan, pitch), when));

    /// <summary>On the audio thread, before each quantum: the plays whose time falls in it, then the held voices faded to nothing go.</summary>
    internal void BeforeQuantum()
    {
        _schedule.ApplyDue();
        var now = _graph.CurrentTime;
        for (var i = _voices.Count - 1; i >= 0; i--)
            if (_voices[i].SilentFrom <= now)
                Sleep(_voices[i], now);
    }

    /// <summary>Queues a handle's call, like every call.</summary>
    internal void Dispatch(Action action) => _dispatch(action);

    /// <summary>Plays waiting for their time (as the audio thread last applied the calls).</summary>
    internal int Pending => _schedule.Count;

    double Draw(EffectRange? range) => range == null ? 1 : range.Min + _random.Next() * (range.Max - range.Min);

    double ClampHz(double value) => Math.Max(30, Math.Min(_graph.SampleRate / 2 - 200, value));

    /// <summary>How many voices are sounding (as the audio thread last applied the calls).</summary>
    internal int ActiveVoices => _voices.Count;

    // ---------- On the audio thread ----------

    /// <summary>The oldest voice fades out over 5 ms from <paramref name="now"/> and stops; it no longer counts.</summary>
    void Steal(Voice voice, double now)
    {
        if (voice.Held)
            voice.Gain.Gain.LineTo(0, now, now + ShortestFade);
        else
        {
            // As since step 8, its renders pinned: the ramp starts at the gain's last event, the voice's start, so a voice older
            // than some milliseconds is cut nearly at once (Docs/Audio.md, "Held sounds", "Found").
            voice.Gain.Gain.CancelAndHoldAtTime(now);
            voice.Gain.Gain.LinearRampToValueAtTime(0, now + ShortestFade);
        }
        foreach (var layer in voice.Layers)
            layer.Source.Stop(now + ShortestFade);
        voice.LetGo();
        voice.Sound.IsEnding = true;
        _voices.Remove(voice);
    }

    /// <summary>A held voice faded to nothing: its nodes go at the end of this quantum; its sound waits to be faded up again.</summary>
    void Sleep(Voice voice, double now)
    {
        voice.Sound.Voice = null;
        foreach (var layer in voice.Layers)
            layer.Stop(now);
        _voices.Remove(voice);
    }

    /// <summary>A sound begins at <paramref name="when"/> (the quantum's start, or a scheduled time in it): its draws, then its voice (a held one's at volume 0: once it is faded up).</summary>
    void Begin(PlayingSound sound, double when)
    {
        var patch = sound.Registered.Patch;
        sound.Pitch *= Draw(patch.Pitch);
        sound.VolumeDraw = Draw(patch.Volume);
        if (!patch.Held || sound.Volume != 0)
            Sound(sound, sound.Volume, when);
    }

    /// <summary><see cref="PlayingSound.FadeTo"/>. A held sound faded to 0 lets its nodes go once it is there, and gets new ones when it is faded up.</summary>
    internal void Fade(PlayingSound sound, double volume, double seconds)
    {
        var now = _graph.CurrentTime;
        var end = now + Math.Max(seconds, ShortestFade);
        if (sound.IsEnding || volume == sound.Volume && end >= sound.FadeEndsAt)
            return;
        sound.Volume = volume;
        sound.FadeEndsAt = end;
        if (sound.Voice is null)
            Sound(sound, 0, now);
        var voice = sound.Voice!;
        voice.Gain.Gain.LineTo(sound.Gain(volume), now, end);
        voice.SilentFrom = voice.Held && volume == 0 ? end : double.PositiveInfinity;
    }

    /// <summary><see cref="PlayingSound.Release"/>: each layer dies away over its length from now; one that hasn't started never does.</summary>
    internal void Release(PlayingSound sound)
    {
        if (sound.IsEnding)
            return;
        if (sound.Voice is not { } voice)
        {
            End(sound);
            return;
        }
        // One that sounds once, or is let go already, ends by itself.
        if (!voice.Held)
            return;
        voice.LetGo();
        var now = _graph.CurrentTime;
        foreach (var layer in voice.Layers)
            if (layer.StartsAt > now)
                layer.Stop(now);
            else
            {
                layer.Envelope.Gain.SetTargetAtTime(0, layer.Envelope.Gain.Hold(now), layer.Layer.Length / 4);
                layer.Stop(now + layer.Layer.Length + 0.05);
            }
    }

    /// <summary><see cref="PlayingSound.Stop"/>: of two stops the one that ends sooner holds.</summary>
    internal void Stop(PlayingSound sound, double seconds)
    {
        var now = _graph.CurrentTime;
        var end = now + Math.Max(seconds, ShortestFade);
        if (sound.IsEnding && end >= sound.StopEndsAt)
            return;
        if (sound.Voice is not { } voice)
        {
            End(sound);
            return;
        }
        sound.IsEnding = true;
        sound.StopEndsAt = end;
        voice.LetGo();
        voice.Gain.Gain.LineTo(0, now, end);
        foreach (var layer in voice.Layers)
            layer.Stop(end);
    }

    static void End(PlayingSound sound)
    {
        sound.IsEnding = true;
        sound.HasEnded = true;
    }

    /// <summary>
    /// Gives <paramref name="sound"/> a voice starting at <paramref name="when"/>. Past its patch's limit the patch's oldest is
    /// stolen; past the overall one the oldest that isn't held, while there is one: a click doesn't end the rain.
    /// </summary>
    void Sound(PlayingSound sound, double volume, double when)
    {
        var registered = sound.Registered;
        var patch = registered.Patch;
        while (_voices.Count(v => v.Patch == registered.Id) >= patch.MaxVoices)
            Steal(_voices.First(v => v.Patch == registered.Id), when);
        while (_voices.Count >= MaxVoicesOverall)
            Steal(_voices.Find(v => !v.Held) ?? _voices[0], when);

        var pitch = sound.Pitch;
        var gain = new GainNode(_graph);
        gain.Gain.Value = sound.Gain(volume);
        var panner = new StereoPannerNode(_graph);
        panner.Pan.Value = (float)Math.Max(-1, Math.Min(1, sound.Pan));
        gain.Connect(panner);
        panner.Connect(_bus);
        var nodes = new List<AudioNode> { gain, panner };
        var layers = new List<SoundingLayer>();
        for (var i = 0; i < patch.Layers.Length; i++)
        {
            var layer = patch.Layers[i];
            var start = when + layer.Delay;
            AudioScheduledSourceNode source;
            if (layer.Source == EffectSource.Noise)
            {
                // From anywhere in its first three quarters (1.5 of a short sound's 2 s, as the composer's voices).
                var noise = new AudioBufferSourceNode(_graph) { Buffer = registered.Noise, Loop = true };
                noise.Start(start, _random.Next() * (patch.Held ? 0.75 * HeldNoiseSeconds : 1.5));
                source = noise;
            }
            else
            {
                var oscillator = new OscillatorNode(_graph);
                if (registered.Waves[i] is { } wave)
                    oscillator.SetPeriodicWave(wave);
                else
                    oscillator.Type = layer.Source switch
                    {
                        EffectSource.Square => OscillatorType.Square,
                        EffectSource.Sawtooth => OscillatorType.Sawtooth,
                        EffectSource.Triangle => OscillatorType.Triangle,
                        _ => OscillatorType.Sine,
                    };
                oscillator.Frequency.SetValueAtTime((float)ClampHz(layer.Frequency * pitch), start);
                if (layer.FrequencyTo is { } to)
                    oscillator.Frequency.ExponentialRampToValueAtTime((float)ClampHz(to * pitch), start + (layer.SweepTime ?? layer.Length * 0.6));
                oscillator.Start(start);
                source = oscillator;
            }
            AudioNode head = source;
            if (layer.Filter is { } spec)
            {
                var filter = new BiquadFilterNode(_graph) { Type = (BiquadFilterType)(int)spec.Type };
                filter.Frequency.SetValueAtTime((float)ClampHz(spec.Frequency * pitch), start);
                if (spec.FrequencyTo is { } filterTo)
                    filter.Frequency.ExponentialRampToValueAtTime((float)ClampHz(filterTo * pitch), start + (spec.SweepTime ?? layer.Length * 0.6));
                filter.Q.Value = (float)spec.Q;
                if (spec.Gain is { } decibels)
                    filter.Gain.Value = (float)decibels;
                head.Connect(filter);
                head = filter;
                nodes.Add(filter);
            }
            var envelope = new GainNode(_graph);
            envelope.Gain.SetValueAtTime(0.0001f, start);
            envelope.Gain.LinearRampToValueAtTime((float)layer.Level, start + layer.Attack);
            head.Connect(envelope);
            envelope.Connect(gain);
            nodes.Add(source);
            nodes.Add(envelope);
            var sounding = new SoundingLayer(layer, source, envelope, start);
            if (!patch.Held)
            {
                envelope.Gain.SetTargetAtTime(0, start + layer.Attack, layer.Length / 4);
                sounding.Stop(start + layer.Attack + layer.Length + 0.05);
            }
            layers.Add(sounding);
        }
        var voice = new Voice(sound, gain, layers);
        sound.Voice = voice;
        _voices.Add(voice);
        // Over with its last layer: the nodes go at the end of the quantum it ended in.
        var left = layers.Count;
        foreach (var layer in layers)
            layer.Source.Ended += _ =>
            {
                if (--left > 0)
                    return;
                _voices.Remove(voice);
                foreach (var node in nodes)
                    node.Disconnect();
                // A held sound faded to nothing waits to be faded up; any other is over.
                if (sound.Voice == voice)
                {
                    sound.Voice = null;
                    End(sound);
                }
            };
    }
}

/// <summary>
/// A sound the game started and keeps hold of (<see cref="SoundEffects.Start"/>; Docs/Audio.md, "Held sounds"). Its calls are
/// queued like every call and applied before the next quantum; once it is over, or taken by the voice limits, they do nothing.
/// </summary>
public sealed class PlayingSound
{
    readonly SoundEffects _effects;
    bool _hasEnded;

    internal PlayingSound(SoundEffects effects, SoundEffects.Registered registered, double volume, double pan, double pitch)
    {
        _effects = effects;
        Registered = registered;
        Volume = volume;
        Pan = pan;
        Pitch = pitch;
    }

    /// <summary>The patch it plays, by its id.</summary>
    public string Id => Registered.Id;

    /// <summary>Whether it is over, as the audio thread last left it (a held sound faded to nothing isn't: it can be faded up again).</summary>
    public bool HasEnded
    {
        get => Volatile.Read(ref _hasEnded);
        internal set => Volatile.Write(ref _hasEnded, value);
    }

    /// <summary>
    /// Fades it to <paramref name="volume"/> (as <see cref="SoundEffects.Play"/>'s: 1 is the patch as it is made) in a straight line
    /// over <paramref name="seconds"/> (5 ms at least), from wherever it is, also inside another fade: called every frame with
    /// the volume a distance or a storm's strength asks for, it follows without a click. Asked again for the volume it is
    /// going to, it takes the fade that ends sooner. A held sound faded to 0 costs nothing from then on, and starts anew
    /// when it is faded up.
    /// </summary>
    public void FadeTo(double volume, double seconds)
    {
        if (!double.IsFinite(volume))
            throw new ArgumentOutOfRangeException(nameof(volume), volume, "a volume is a finite number");
        RequireLength(seconds);
        _effects.Dispatch(() => _effects.Fade(this, volume, seconds));
    }

    /// <summary>Lets a held sound go: each layer dies away over its length, as the patch is made. Any other does so by itself.</summary>
    public void Release() => _effects.Dispatch(() => _effects.Release(this));

    /// <summary>Stops it, held or not: it fades to nothing in a straight line over <paramref name="seconds"/> (5 ms at least) and is over.</summary>
    public void Stop(double seconds = SoundEffects.ShortestFade)
    {
        RequireLength(seconds);
        _effects.Dispatch(() => _effects.Stop(this, seconds));
    }

    static void RequireLength(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0)
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "a fade's length is a finite number of seconds, 0 or more");
    }

    // ---------- The audio thread's ----------

    internal SoundEffects.Registered Registered { get; }
    internal double Pan { get; }
    /// <summary>The caller's pitch, times the patch's draw once it began.</summary>
    internal double Pitch { get; set; }
    /// <summary>The volume it has or is fading to.</summary>
    internal double Volume { get; set; }
    /// <summary>When the last fade ends.</summary>
    internal double FadeEndsAt { get; set; } = double.NegativeInfinity;
    /// <summary>The patch's draw for this sound's loudness, made once as it began.</summary>
    internal double VolumeDraw { get; set; } = 1;
    /// <summary>Its nodes, while it sounds.</summary>
    internal SoundEffects.Voice? Voice { get; set; }
    /// <summary>Stopped, stolen or over: nothing changes it but a sooner stop.</summary>
    internal bool IsEnding { get; set; }
    /// <summary>When a stop's fade ends.</summary>
    internal double StopEndsAt { get; set; } = double.NegativeInfinity;

    /// <summary>The gain that is <paramref name="volume"/> of this sound.</summary>
    internal float Gain(double volume) => (float)(Registered.Patch.Level * volume * VolumeDraw);
}

/// <summary>
/// An actor's sounds (step 8): a table from clip event name to effect, played when the actor's animator
/// delivers the event, at the pan and volume the game sets here.
/// </summary>
public sealed class ActorSounds(SoundEffects effects)
{
    /// <summary>Event name → effect id; events not in the table play nothing.</summary>
    public Dictionary<string, string> Table { get; } = [];
    public double Pan { get; set; }
    public double Volume { get; set; } = 1;

    internal void OnEvent(string name)
    {
        if (Table.TryGetValue(name, out var effect))
            effects.Play(effect, Volume, Pan);
    }
}
