using System.Globalization;
using Statventure.Audio;
using Statventure.Records;

namespace Statventure.Tests.Audio;

/// <summary>
/// A patch written as JSON (the fixtures' JavaScript reads the same text) is the patch's own JSON form
/// (Docs/Assets.md, step 6) without its type table: read here through the record serializer, so a key
/// left out keeps the record's default, which the script's own default then checks.
/// </summary>
internal static class EffectJson
{
    public const string Types = "\"$types\": { \"audio.effect\": 2, \"audio.effect-layer\": 1, \"audio.effect-filter\": 1, \"audio.effect-range\": 1 }, ";

    public static EffectPatch Parse(string json)
    {
        var body = json.TrimStart();
        Assert.StartsWith("{", body);
        return RecordSerializer.FromJson<EffectPatch>("{ " + Types + body[1..]);
    }
}

internal static partial class AudioFixtures
{
    /// <summary>
    /// SoundEffects' graph on Web Audio, with the same defaults, draws and voice limits (the old game has
    /// no effects to take this from, so this states the graph; what the fixtures check is that the
    /// engine's nodes render it as Chromium's do).
    /// </summary>
    const string EffectFunctions = """
        const fxNoise = (() => { const b = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate), d = b.getChannelData(0), r = mulberry(9001); for (let i = 0; i < d.length; i++) d[i] = r() * 2 - 1; return b; })();
        let fxHeld = null;
        const fxHeldNoise = () => { if (!fxHeld) { fxHeld = ctx.createBuffer(1, ctx.sampleRate * 12, ctx.sampleRate); const d = fxHeld.getChannelData(0), r = mulberry(9002); for (let i = 0; i < d.length; i++) d[i] = r() * 2 - 1; } return fxHeld; };
        const fxRandom = mulberry(7001);
        const fxVoices = [];
        const fxHz = value => Math.max(30, Math.min(ctx.sampleRate / 2 - 200, value));
        const fxDraw = range => range ? range.min + fxRandom() * (range.max - range.min) : 1;
        const fxSteal = voice => {
          const now = ctx.currentTime;
          voice.gain.gain.cancelAndHoldAtTime(now);
          voice.gain.gain.linearRampToValueAtTime(0, now + 0.005);
          for (const source of voice.sources) source.stop(now + 0.005);
          fxVoices.splice(fxVoices.indexOf(voice), 1);
        };
        const fxPlay = (id, patch, volume = 1, pan = 0, pitch = 1) => {
          pitch *= fxDraw(patch.pitch);
          const draw = fxDraw(patch.volume), gainOf = volume => (patch.level ?? 1) * volume * draw;
          const sound = { id, patch, volume, pan, pitch, gainOf, silentFrom: Infinity, voice: null };
          if (!patch.held || volume !== 0) fxSound(sound, volume);
          return sound;
        };
        const fxSound = (sound, volume) => {
          const { id, patch, pan, pitch, gainOf } = sound, maxVoices = patch.maxVoices ?? 4;
          while (fxVoices.filter(v => v.id === id).length >= maxVoices) fxSteal(fxVoices.find(v => v.id === id));
          while (fxVoices.length >= 32) fxSteal(fxVoices[0]);
          const when = ctx.currentTime;
          const voiceGain = ctx.createGain();
          voiceGain.gain.value = gainOf(volume);
          const panner = ctx.createStereoPanner();
          panner.pan.value = Math.max(-1, Math.min(1, pan));
          voiceGain.connect(panner);
          panner.connect(ctx.destination);
          const nodes = [voiceGain, panner], sources = [], layers = [];
          let left = patch.layers.length;
          for (const layer of patch.layers) {
            const attack = layer.attack ?? 0.002, start = when + (layer.delay ?? 0), stop = start + attack + layer.length + 0.05;
            let source;
            if (layer.source === "noise") {
              source = ctx.createBufferSource();
              source.buffer = patch.held ? fxHeldNoise() : fxNoise;
              source.loop = true;
              source.start(start, fxRandom() * (patch.held ? 9 : 1.5));
            } else {
              source = ctx.createOscillator();
              if (layer.source === "harmonics") source.setPeriodicWave(ctx.createPeriodicWave(new Float32Array(layer.harmonics.length), Float32Array.from(layer.harmonics)));
              else source.type = layer.source;
              source.frequency.setValueAtTime(fxHz((layer.frequency ?? 440) * pitch), start);
              if (layer.frequencyTo !== undefined) source.frequency.exponentialRampToValueAtTime(fxHz(layer.frequencyTo * pitch), start + (layer.sweepTime ?? layer.length * 0.6));
              source.start(start);
            }
            if (!patch.held) source.stop(stop);
            let head = source;
            if (layer.filter) {
              const f = layer.filter, filter = ctx.createBiquadFilter();
              filter.type = f.type;
              filter.frequency.setValueAtTime(fxHz(f.frequency * pitch), start);
              if (f.frequencyTo !== undefined) filter.frequency.exponentialRampToValueAtTime(fxHz(f.frequencyTo * pitch), start + (f.sweepTime ?? layer.length * 0.6));
              filter.Q.value = f.q ?? 1;
              if (f.gain !== undefined) filter.gain.value = f.gain;
              head.connect(filter);
              head = filter;
              nodes.push(filter);
            }
            const envelope = ctx.createGain();
            envelope.gain.setValueAtTime(0.0001, start);
            envelope.gain.linearRampToValueAtTime(layer.level ?? 1, start + attack);
            if (!patch.held) envelope.gain.setTargetAtTime(0, start + attack, layer.length / 4);
            head.connect(envelope);
            envelope.connect(voiceGain);
            nodes.push(source, envelope);
            sources.push(source);
            layers.push({ source, envelope: envelope.gain, start, stop: patch.held ? Infinity : stop, length: layer.length });
          }
          const voice = { id, gain: voiceGain, sources, layers, steady: gainOf(volume), steadyFrom: when };
          sound.voice = voice;
          fxVoices.push(voice);
          for (const source of sources) source.onended = () => {
            if (--left > 0) return;
            const index = fxVoices.indexOf(voice);
            if (index >= 0) fxVoices.splice(index, 1);
            for (const node of nodes) node.disconnect();
          };
        };

        """;

    /// <summary>
    /// A started sound's calls on Web Audio (PlayingSound's), stated as the graph is: a fade is a hold and a straight line (a value
    /// that was already steady set anew where the line starts, which a hold leaves out: AudioParam.LineTo), a held
    /// sound faded to 0 gives its nodes up at the first quantum past the fade's end and gets new ones when it is faded up, a
    /// release is a hold and the layer's decay. fxHold is AudioParam.Hold: one rounding step later where the quantum's time,
    /// times the rate, rounds below its first frame.
    /// </summary>
    const string HeldFunctions = """
        const fxBits = new BigInt64Array(1), fxTime = new Float64Array(fxBits.buffer);
        const fxHold = (param, now) => {
          if (now * ctx.sampleRate < Math.round(now * ctx.sampleRate)) { fxTime[0] = now; fxBits[0]++; now = fxTime[0]; }
          param.cancelAndHoldAtTime(now);
          return now;
        };
        const fxSounds = [];
        const fxStart = (...call) => { const sound = fxPlay(...call); fxSounds.push(sound); return sound; };
        const fxRamp = (sound, gain, seconds) => {
          const now = ctx.currentTime, end = now + Math.max(seconds, 0.005), voice = sound.voice, held = fxHold(voice.gain.gain, now);
          if (voice.steadyFrom < held) voice.gain.gain.setValueAtTime(voice.steady, held);
          voice.gain.gain.linearRampToValueAtTime(gain, end);
          voice.steady = gain;
          voice.steadyFrom = end;
          return end;
        };
        const fxFadeTo = (sound, volume, seconds) => {
          if (!sound.voice) fxSound(sound, 0);
          const end = fxRamp(sound, sound.gainOf(volume), seconds);
          sound.silentFrom = volume === 0 ? end : Infinity;
        };
        const fxRelease = sound => {
          const now = ctx.currentTime;
          for (const layer of sound.voice.layers) {
            if (layer.start <= now) layer.envelope.setTargetAtTime(0, fxHold(layer.envelope, now), layer.length / 4);
            layer.source.stop(layer.start <= now ? now + layer.length + 0.05 : now);
          }
        };
        const fxStop = (sound, seconds) => {
          const end = fxRamp(sound, 0, seconds);
          for (const layer of sound.voice.layers) layer.source.stop(Math.min(layer.stop, end));
        };
        quantum(() => {
          for (const sound of fxSounds)
            if (sound.silentFrom <= ctx.currentTime) {
              for (const source of sound.voice.sources) source.stop(ctx.currentTime);
              fxVoices.splice(fxVoices.indexOf(sound.voice), 1);
              sound.voice = null;
              sound.silentFrom = Infinity;
            }
        });

        """;

    readonly record struct EffectPlay(double Time, string Id, double Volume = 1, double Pan = 0, double Pitch = 1);

    /// <summary>Patches by id and plays at given times, in Chromium and on the audio system's effects.</summary>
    static AudioFixture Fx(string name, double seconds, (string Id, string Json)[] patches, EffectPlay[] plays, double tolerance)
    {
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var script = EffectFunctions + string.Concat(patches.Select((p, i) => $"const patch{i} = {p.Json};\n")) + string.Concat(plays.Select(play =>
        {
            var index = Array.FindIndex(patches, p => p.Id == play.Id);
            var call = $"fxPlay(\"{play.Id}\", patch{index}, {N(play.Volume)}, {N(play.Pan)}, {N(play.Pitch)})";
            return play.Time == 0 ? call + ";\n" : $"at({N(play.Time)}, () => {call});\n";
        }));
        return F(name, 2, (int)Math.Ceiling(seconds * 22050), 22050, script, r =>
        {
            var system = new AudioSystem(r.G, TestMusic.Library);
            foreach (var (id, json) in patches)
                system.Effects.Register(id, EffectJson.Parse(json));
            foreach (var play in plays)
                if (play.Time == 0)
                    system.Effects.Play(play.Id, play.Volume, play.Pan, play.Pitch);
                else
                    r.Suspend(play.Time, () => system.Effects.Play(play.Id, play.Volume, play.Pan, play.Pitch));
            system.BeforeQuantum();
            r.EveryQuantum.Add(system.BeforeQuantum);
        }, tolerance) with { Quanta = true };
    }

    /// <summary>A started sound's calls at given times, in Chromium and on the audio system's effects.</summary>
    static AudioFixture Held(string name, double seconds, string json, double volume, params (double Time, HeldCall Call, double Volume, double Seconds)[] calls)
    {
        var script = EffectFunctions + HeldFunctions + FormattableString.Invariant($"const sound = fxStart(\"a\", {json}, {volume:R});\n") + string.Concat(calls.Select(c =>
            FormattableString.Invariant($"at({c.Time:R}, () => {c.Call switch
            {
                HeldCall.Fade => FormattableString.Invariant($"fxFadeTo(sound, {c.Volume:R}, {c.Seconds:R})"),
                HeldCall.Release => "fxRelease(sound)",
                _ => FormattableString.Invariant($"fxStop(sound, {c.Seconds:R})"),
            }});\n")));
        return F(name, 2, (int)Math.Ceiling(seconds * 22050), 22050, script, r =>
        {
            var system = new AudioSystem(r.G, TestMusic.Library);
            system.Effects.Register("a", EffectJson.Parse(json));
            var sound = system.Effects.Start("a", volume);
            foreach (var c in calls)
                r.Suspend(c.Time, () =>
                {
                    if (c.Call == HeldCall.Fade)
                        sound.FadeTo(c.Volume, c.Seconds);
                    else if (c.Call == HeldCall.Release)
                        sound.Release();
                    else
                        sound.Stop(c.Seconds);
                });
            system.BeforeQuantum();
            r.EveryQuantum.Add(system.BeforeQuantum);
        }, Exact) with { Quanta = true };
    }

    enum HeldCall { Fade, Release, Stop }

    static IEnumerable<AudioFixture> HeldSounds()
    {
        // Held past the end of its noise (twelve seconds, the first layer's from 8.7 s on: it begins again after 3.3), then let go: each
        // layer dies away over its length.
        yield return Held("fx-held", 4.2, """{ "held": true, "level": 0.7, "layers": [{ "source": "noise", "filter": { "type": "lowpass", "frequency": 900 }, "attack": 0.4, "level": 0.6, "length": 0.4 }, { "source": "noise", "filter": { "type": "bandpass", "frequency": 1500, "frequencyTo": 2500, "sweepTime": 0.5, "q": 2 }, "attack": 0.1, "delay": 0.2, "level": 0.3, "length": 0.2 }] }""", 1,
            (3.5, HeldCall.Release, 0, 0));
        // Faded up, turned round inside that fade, then asked for a new volume at every quantum as a distance would, and stopped.
        const double Quantum = 128 / 22050.0;
        yield return Held("fx-held-fades", 1.6, """{ "held": true, "layers": [{ "source": "sine", "frequency": 220, "attack": 0.02, "length": 0.3 }, { "source": "noise", "filter": { "type": "lowpass", "frequency": 2000 }, "attack": 0.05, "level": 0.3, "length": 0.3 }], "volume": { "min": 0.7, "max": 0.9 } }""", 0.5,
            [(0.3, HeldCall.Fade, 1, 0.3), (0.4, HeldCall.Fade, 0.2, 0.2),
             .. Enumerable.Range(121, 70).Select(q => (q * Quantum - 0.001, HeldCall.Fade, 0.2 + 0.8 * Math.Sin((q - 120) / 70.0 * Math.PI), 1 / 60.0)),
             (1.2, HeldCall.Stop, 0, 0.1)]);
        // Started silent, faded up, to nothing (its nodes go) and up again, as new; let go while a layer still rises and the last hasn't begun.
        yield return Held("fx-held-sleep", 1.4, """{ "held": true, "layers": [{ "source": "noise", "filter": { "type": "lowpass", "frequency": 1200 }, "attack": 0.2, "length": 0.3 }, { "source": "triangle", "frequency": 330, "attack": 0.01, "delay": 0.15, "level": 0.5, "length": 0.2 }] }""", 0,
            (0.1, HeldCall.Fade, 1, 0.1), (0.5, HeldCall.Fade, 0, 0.1), (0.75, HeldCall.Fade, 0.8, 0.05), (0.87, HeldCall.Release, 0, 0));
        // One that sounds once, as a thunder does, faded while it dies away and stopped before its end.
        yield return Held("fx-once-faded", 1.2, """{ "layers": [{ "source": "noise", "filter": { "type": "lowpass", "frequency": 500, "frequencyTo": 80 }, "attack": 0.02, "length": 1.5 }, { "source": "sine", "frequency": 60, "attack": 0.05, "level": 0.6, "length": 0.4 }] }""", 1,
            (0.2, HeldCall.Fade, 0.3, 0.3), (0.35, HeldCall.Fade, 0.9, 0.1), (0.6, HeldCall.Stop, 0, 0.3));
    }

    static IEnumerable<AudioFixture> Effects()
    {
        // A layer and a filter on all their defaults.
        yield return Fx("fx-defaults", 0.4, [("a", """{ "layers": [{ "source": "triangle", "filter": { "type": "lowpass", "frequency": 2000 }, "length": 0.1 }] }""")], [new(0, "a")], Exact);
        // Tones: a sine sweeping down and a delayed triangle; square and sawtooth with an explicit sweep time.
        yield return Fx("fx-tones", 0.8, [("a", """{ "layers": [{ "source": "sine", "frequency": 880, "frequencyTo": 220, "attack": 0.004, "length": 0.4 }, { "source": "triangle", "frequency": 330, "delay": 0.1, "level": 0.5, "length": 0.3 }] }""")], [new(0, "a")], Exact);
        yield return Fx("fx-waves", 0.7, [("a", """{ "layers": [{ "source": "square", "frequency": 220, "frequencyTo": 440, "sweepTime": 0.05, "level": 0.4, "length": 0.2 }, { "source": "sawtooth", "frequency": 110, "delay": 0.15, "level": 0.5, "length": 0.3 }], "level": 0.6 }""")], [new(0, "a")], Exact);
        // Harmonics through a filter that sweeps.
        yield return Fx("fx-harmonics", 0.7, [("a", """{ "layers": [{ "source": "harmonics", "harmonics": [0, 1, 0.5, 0.25, 0.1], "frequency": 262, "filter": { "type": "lowpass", "frequency": 4000, "frequencyTo": 400, "sweepTime": 0.3, "q": 3 }, "length": 0.4 }] }""")], [new(0, "a")], Exact);
        // Noise: bandpass sweeping, highpass, a boosted peak, a shelf; two patches overlapping.
        yield return Fx("fx-noise", 0.9, [
            ("a", """{ "layers": [{ "source": "noise", "filter": { "type": "bandpass", "frequency": 2000, "frequencyTo": 500, "q": 4 }, "length": 0.3 }, { "source": "noise", "filter": { "type": "highpass", "frequency": 5000 }, "attack": 0.001, "level": 0.5, "length": 0.03 }] }"""),
            ("b", """{ "layers": [{ "source": "noise", "filter": { "type": "peaking", "frequency": 800, "q": 2, "gain": 9 }, "level": 0.3, "length": 0.2 }, { "source": "noise", "filter": { "type": "lowshelf", "frequency": 300, "gain": -6 }, "level": 0.2, "delay": 0.05, "length": 0.2 }] }"""),
        ], [new(0, "a"), new(0.25, "b")], Exact);
        // A ringing filter: the voice's cleanup at the end of its last quantum cuts what still rings.
        yield return Fx("fx-cleanup", 0.5, [("a", """{ "layers": [{ "source": "noise", "filter": { "type": "bandpass", "frequency": 700, "q": 40 }, "level": 3, "length": 0.02 }] }""")], [new(0, "a")], Exact);
        // The caller's volume, pan and pitch (a filter's frequency scales too, noise's doesn't).
        yield return Fx("fx-play-arguments", 0.9, [("a", """{ "layers": [{ "source": "sine", "frequency": 500, "frequencyTo": 250, "length": 0.15 }, { "source": "noise", "filter": { "type": "bandpass", "frequency": 1500, "q": 2 }, "level": 0.4, "length": 0.1 }] }""")], [new(0, "a", 0.5, -0.7, 1.5), new(0.3, "a", 1, 0.4, 0.5), new(0.6, "a", 0.8, 3, 1)], Exact);
        // Per-play ranges: the pitch's draw, the volume's, then each noise layer's offset.
        yield return Fx("fx-variation", 0.9, [("a", """{ "layers": [{ "source": "triangle", "frequency": 600, "length": 0.1 }, { "source": "noise", "filter": { "type": "highpass", "frequency": 3000 }, "level": 0.3, "length": 0.05 }], "pitch": { "min": 0.8, "max": 1.25 }, "volume": { "min": 0.4, "max": 1 } }""")], [new(0, "a"), new(0.25, "a"), new(0.5, "a")], Exact);
        // Noise looping past the end of its two seconds: a long layer from an offset near the end (the first draw is 1.45 s, so it wraps after 0.55 s).
        yield return Fx("fx-noise-long", 1.5, [("a", """{ "layers": [{ "source": "noise", "filter": { "type": "lowpass", "frequency": 1200 }, "level": 0.5, "length": 1.3 }, { "source": "noise", "filter": { "type": "highpass", "frequency": 4000 }, "level": 0.2, "length": 1.3 }] }""")], [new(0, "a")], Exact);
        // Frequencies past the rate's Nyquist less 200 Hz are clamped, as the composer clamps them, also after the pitch.
        yield return Fx("fx-clamped", 0.5, [("a", """{ "layers": [{ "source": "sine", "frequency": 9000, "frequencyTo": 20000, "sweepTime": 0.1, "level": 0.3, "length": 0.2 }, { "source": "noise", "filter": { "type": "lowpass", "frequency": 9000 }, "level": 0.2, "length": 0.2 }] }""")], [new(0, "a", 1, 0, 1.5)], Exact);
        // A patch's limit: the third play makes the first fade out over 5 ms.
        yield return Fx("fx-patch-limit", 0.8, [("a", """{ "layers": [{ "source": "sine", "frequency": 440, "length": 0.6 }], "maxVoices": 2, "level": 0.4 }""")], [new(0, "a"), new(0.05, "a", 1, 0, 1.25), new(0.1, "a", 1, 0, 1.5)], ShuffledSums);
        // The overall limit: 34 patches in turn, the oldest fading as the 33rd and 34th start.
        var many = Enumerable.Range(0, 34).Select(i => ($"p{i}", $$"""{ "layers": [{ "source": "sine", "frequency": {{200 + i * 37}}, "length": 0.5 }], "level": 0.05 }""")).ToArray();
        yield return Fx("fx-overall-limit", 0.8, many, [.. Enumerable.Range(0, 34).Select(i => new EffectPlay(i * 0.006, $"p{i}"))], ShuffledSums);
        foreach (var name in GameSounds.Names)
            yield return GameSound(name);
        foreach (var (name, held, soundsFor) in MapSounds.All)
            yield return MapSound(name, held, soundsFor);
    }

    /// <summary>
    /// A sound of the map or the weather (GM4 step C9, named as the sound), from the committed audio.pak as <see cref="GameSound"/>'s are.
    /// One that sounds once plays to its end; a held one is started and let go after 0.6 s, while its layers still rise, and rendered to
    /// 1 s (that it goes on and loops its noise is fx-held's). 48 kHz; the held ones and the long low ones, thunder and the boat's
    /// swell, at 22,050 Hz, which keeps their renders small.
    /// </summary>
    static AudioFixture MapSound(string name, bool held, double soundsFor)
    {
        const double LetGo = 0.6;
        var rate = held || soundsFor > 1.5 ? 22050 : 48000;
        var json = GameSounds.Source(name).Trim();
        var layers = RecordSerializer.FromJson<EffectPatch>(json).Layers.Length;
        var script = EffectFunctions + (held ? HeldFunctions : "") + FormattableString.Invariant($"const patch0 = {json};\n")
            + (held ? FormattableString.Invariant($"const sound = fxStart(\"{name}\", patch0, 1);\nat({LetGo:R}, () => fxRelease(sound));\n") : $"fxPlay(\"{name}\", patch0, 1, 0, 1);\n");
        return F(name, 2, (int)Math.Ceiling((held ? 1 : soundsFor + 0.05) * rate), rate, script, r =>
        {
            var system = new AudioSystem(r.G, TestMusic.Library);
            var sound = system.Effects.Start(name);
            if (held)
                r.Suspend(LetGo, sound.Release);
            system.BeforeQuantum();
            r.EveryQuantum.Add(system.BeforeQuantum);
        }, layers <= 2 ? Exact : ShuffledSums) with { Quanta = true };
    }

    /// <summary>
    /// A game sound (GM1 step 4's, GM2 step 12's and GM3 step 17's, named as the sound): Chromium plays its source's patch
    /// (engine/Assets/Audio/effects/) once at volume 1; the engine plays the patch its audio system registered under that
    /// name from the committed audio.pak, as the game plays it. 48 kHz, the PC's device rate, so its highs are in the render; 0.05 s past the
    /// 0.3 s each may last (the brew 1.2 s). Exact with up to two layers; three or more sum at the voice's gain in Chromium's changing
    /// order, so step 6's shuffled-sums rule.
    /// </summary>
    static AudioFixture GameSound(string name)
    {
        const int Rate = 48000;
        var json = GameSounds.Source(name).Trim();
        var layers = RecordSerializer.FromJson<EffectPatch>(json).Layers.Length;
        var script = EffectFunctions + $"const patch0 = {json};\nfxPlay(\"{name}\", patch0, 1, 0, 1);\n";
        return F(name, 2, (int)Math.Round(Rate * (GameSounds.MaxSeconds(name) + 0.05)), Rate, script, r =>
        {
            var system = new AudioSystem(r.G, TestMusic.Library);
            system.Effects.Play(name);
            system.BeforeQuantum();
            r.EveryQuantum.Add(system.BeforeQuantum);
        }, layers <= 2 ? Exact : ShuffledSums) with { Quanta = true };
    }
}
