using System.Runtime.CompilerServices;
using Statventure.Audio;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Records;

namespace Statventure.Tests.Audio;

/// <summary>
/// Sounds the game keeps hold of (Docs/Audio.md, "Held sounds"; GM4 step A8): held until they are let go or stopped, faded from
/// wherever they are at every quantum, costing nothing while they are silent, and kept from the voice limits. What the graph
/// sounds like is held to Chromium in the fixtures fx-held to fx-once-faded (EffectFixtures.cs).
/// </summary>
public class HeldSoundTests
{
    const float Rate = 22050;
    const int Q = AudioGraph.RenderQuantumFrames;
    const double Quantum = Q / (double)Rate;

    static readonly EffectPatch Hum = new() { Held = true, Layers = [new() { Source = EffectSource.Sine, Frequency = 1500, Attack = 0, Length = 0.2 }] };
    static readonly EffectPatch Once = new() { Layers = [new() { Source = EffectSource.Sine, Frequency = 1500, Attack = 0, Length = 3 }] };

    /// <summary>An audio system rendered by hand, its left channel kept.</summary>
    sealed class Player
    {
        readonly AudioBus _bus = new(2, Q);
        public AudioSystem System { get; } = new(new AudioGraph(Rate, 2), MusicLibrary.Empty);
        public SoundEffects Effects => System.Effects;
        public List<float> Heard { get; } = [];
        public int Quanta { get; private set; }

        public Player(params (string Id, EffectPatch Patch)[] patches)
        {
            foreach (var (id, patch) in patches)
                Effects.Register(id, patch);
        }

        public void Render(int quanta, Action? before = null)
        {
            for (var q = 0; q < quanta; q++)
            {
                before?.Invoke();
                System.BeforeQuantum();
                System.Graph.RenderQuantum(_bus);
                Heard.AddRange(_bus.Channel(0).Data);
                Quanta++;
            }
        }

        /// <summary>The voices that count and the sources that run.</summary>
        public (int Voices, int Sources) Costs => (Effects.ActiveVoices, System.Graph.ActiveSources);

        /// <summary>The loudest sample of the last <paramref name="quanta"/> quanta.</summary>
        public float Peak(int quanta = 4) => Heard.TakeLast(quanta * Q).Max(Math.Abs);
    }

    /// <summary>The gain at each sample of <paramref name="heard"/> over the same sound at volume 1, where that one is loud enough to divide by.</summary>
    static List<(int Frame, double Gain)> Gains(List<float> heard, List<float> plain) =>
        [.. Enumerable.Range(0, Math.Min(heard.Count, plain.Count)).Where(i => Math.Abs(plain[i]) > 0.2).Select(i => (i, heard[i] / (double)plain[i]))];

    /// <summary>A line begins at the value a parameter has when nothing was ever set on it (a gain's 1), too.</summary>
    [Fact]
    public void ALineBeginsAtAValueNeverSet()
    {
        var graph = new AudioGraph(Rate, 1);
        var gain = new GainNode(graph).Gain;
        gain.LineTo(0, 0, 4 * Quantum);
        var bus = new AudioBus(1, Q);
        Span<float> values = stackalloc float[Q];
        for (var q = 0; q < 6; q++)
        {
            gain.CalculateSampleAccurateValues(values);
            for (var i = 0; i < Q; i++)
                Assert.Equal(Math.Max(0, 1 - (q * Q + i) / (4.0 * Q)), values[i], 0.0001);
            graph.RenderQuantum(bus);
        }
    }

    [Fact]
    public void AHeldSoundGoesOnUntilItIsLetGo()
    {
        var player = new Player(("hum", Hum));
        var sound = player.Effects.Start("hum");
        Assert.Equal("hum", sound.Id);
        player.Render(2000);
        Assert.Equal((1, 1), player.Costs);
        Assert.Equal(player.Heard.Take(2000).Max(), player.Peak(), 0.01f);
        Assert.False(sound.HasEnded);
        // Let go it dies away over its length and is over 50 ms after, its nodes gone; let go again it is no longer.
        sound.Release();
        var length = (int)Math.Ceiling(0.25 / Quantum);
        player.Render(length / 2);
        sound.Release();
        player.Render(length - length / 2 - 1);
        Assert.InRange(player.Peak(1), 1e-6f, 0.05f);
        Assert.Equal((1, 1), player.Costs);
        Assert.False(sound.HasEnded);
        player.Render(2);
        Assert.Equal((0, 0), player.Costs);
        Assert.True(sound.HasEnded);
        player.Render(1);
        Assert.Equal(0, player.Peak(1));
    }

    [Fact]
    public void WhereNothingCouldEndItAHeldPatchIsRefused()
    {
        var player = new Player(("hum", Hum));
        const string problem = "the effect 'hum' is held: it goes on until it is stopped, so it can't be played once";
        Assert.Equal(problem, Assert.Throws<InvalidOperationException>(() => player.Effects.Play("hum")).Message);
        Assert.Equal(problem, Assert.Throws<InvalidOperationException>(() => player.Effects.PlayAt(1, "hum")).Message);
        player.Render(1);
        Assert.Equal((0, 0), player.Costs);
        Assert.Throws<ArgumentException>(() => player.Effects.Start("nothing"));
        Assert.Throws<ArgumentOutOfRangeException>(() => player.Effects.Start("hum", pitch: 0));
        var sound = player.Effects.Start("hum");
        foreach (var wrong in new[] { double.NaN, double.PositiveInfinity })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => sound.FadeTo(wrong, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => sound.FadeTo(1, wrong));
            Assert.Throws<ArgumentOutOfRangeException>(() => sound.Stop(wrong));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => sound.FadeTo(1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => sound.Stop(-1));
    }

    /// <summary>A sound started and never touched is what Play plays, sample for sample (the handle costs a one-shot nothing).</summary>
    [Fact]
    public void StartedAndLeftAloneAPatchThatSoundsOnceIsWhatPlayPlays()
    {
        var patch = Once with { Pitch = new(0.8, 1.2), Volume = new(0.5, 1), Layers = [Once.Layers[0], new() { Source = EffectSource.Noise, Length = 0.3 }] };
        Player played = new(("a", patch)), started = new(("a", patch));
        played.Effects.Play("a", 0.7, -0.4, 1.3);
        var sound = started.Effects.Start("a", 0.7, -0.4, 1.3);
        // Letting go is for held ones: it changes nothing.
        started.Render(10);
        sound.Release();
        played.Render(600);
        started.Render(590);
        Assert.Equal(played.Heard, started.Heard);
        Assert.True(sound.HasEnded);
    }

    [Fact]
    public void AFadeIsAStraightLineFromWhereItIs()
    {
        Player player = new(("hum", Hum)), plain = new(("hum", Hum));
        plain.Effects.Start("hum");
        plain.Render(300);
        var sound = player.Effects.Start("hum", 0.5);
        player.Render(50);
        sound.FadeTo(1, 0.4);
        player.Render(30);
        // Turned round inside the fade.
        sound.FadeTo(0.2, 0.3);
        player.Render(220);
        double turn = 0.5 + 0.5 * (30 * Quantum / 0.4);
        foreach (var (frame, gain) in Gains(player.Heard, plain.Heard))
        {
            var up = (frame / (double)Rate - 50 * Quantum) / 0.4;
            var down = (frame / (double)Rate - 80 * Quantum) / 0.3;
            var expected = up < 0 ? 0.5 : down < 0 ? 0.5 + 0.5 * up : down < 1 ? turn + (0.2 - turn) * down : 0.2;
            Assert.Equal(expected, gain, 0.0005);
        }
    }

    /// <summary>
    /// A volume asked for anew at every quantum, as a distance does every frame: over 1500 quanta (the old game's holds lost
    /// their value at about 1 in 14) the gain never steps, and it follows what is asked.
    /// </summary>
    [Fact]
    public void AVolumeThatChangesAtEveryQuantumIsFollowedWithoutAStep()
    {
        Player player = new(("hum", Hum)), plain = new(("hum", Hum));
        plain.Effects.Start("hum");
        plain.Render(1500);
        double Asked(int quantum) => 0.6 + 0.35 * Math.Sin(quantum / 40.0);
        var sound = player.Effects.Start("hum", Asked(0));
        player.Render(1500, () => sound.FadeTo(Asked(player.Quanta), 1 / 60.0));
        var last = (Frame: 0, Gain: Asked(0));
        foreach (var now in Gains(player.Heard, plain.Heard).Skip(1))
        {
            // The wave asks for at most 0.35/40 a quantum; the line toward it is never steeper than its distance over a sixtieth.
            Assert.True(Math.Abs(now.Gain - last.Gain) < 0.0005 * (now.Frame - last.Frame) + 0.0005, $"the gain steps from {last} to {now}");
            Assert.Equal(Asked(now.Frame / Q), now.Gain, 0.04);
            last = now;
        }
    }

    /// <summary>Two fades asked for before the same quantum: the last one holds, from where the sound is.</summary>
    [Fact]
    public void OfTwoFadesInOneQuantumTheLastHolds()
    {
        Player player = new(("hum", Hum)), plain = new(("hum", Hum));
        plain.Effects.Start("hum");
        plain.Render(300);
        var sound = player.Effects.Start("hum");
        for (var i = 0; i < 100; i++)
        {
            // Every other time inside the fade before; at 100 different quanta, whose times round either way.
            sound.FadeTo(0, 2 * Quantum);
            sound.FadeTo(i % 2 == 0 ? 0.5 : 1, 4 * Quantum);
            player.Render(3);
        }
        Assert.Equal((1, 1), player.Costs);
        var last = 1.0;
        foreach (var (frame, gain) in Gains(player.Heard, plain.Heard))
        {
            // A line toward the volume asked for, a quarter of the way short when it is turned round.
            var (i, along) = (frame / (3 * Q), frame % (3 * Q) / (4.0 * Q));
            if (i > 0 && frame % (3 * Q) < 4)
                last = gain;
            Assert.Equal(last + ((i % 2 == 0 ? 0.5 : 1) - last) * along, gain, 0.005);
        }
    }

    [Fact]
    public void AskedAgainForTheSameVolumeTheSoonerFadeHolds()
    {
        Player player = new(("hum", Hum)), plain = new(("hum", Hum));
        plain.Effects.Start("hum");
        plain.Render(300);
        var sound = player.Effects.Start("hum");
        // Asked at every quantum it still arrives on time.
        player.Render(100, () => sound.FadeTo(0.4, 50 * Quantum));
        // A shorter one is taken.
        sound.FadeTo(1, 80 * Quantum);
        player.Render(20);
        sound.FadeTo(1, 20 * Quantum);
        player.Render(180);
        double At(int quantum) => Gains(player.Heard, plain.Heard).First(g => g.Frame >= quantum * Q).Gain;
        Assert.Equal(0.7, At(25), 0.02);
        Assert.Equal(0.4, At(50), 0.001);
        Assert.Equal(0.4, At(99), 0.001);
        Assert.Equal(0.55, At(120), 0.02);
        Assert.Equal(1, At(140), 0.001);
    }

    [Fact]
    public void SilentItCostsNothingUntilItIsFadedUp()
    {
        var player = new Player(("hum", Hum with { Pitch = new(0.5, 2) }));
        player.Effects.Seed(3);
        var sound = player.Effects.Start("hum", 0);
        player.Render(50);
        Assert.Equal((0, 0), player.Costs);
        Assert.False(sound.HasEnded);
        sound.FadeTo(1, 0.05);
        player.Render(50);
        Assert.Equal((1, 1), player.Costs);
        int Crossings() => player.Heard.TakeLast(20 * Q).Zip(player.Heard.TakeLast(20 * Q - 1)).Count(p => p.First < 0 && p.Second >= 0);
        var pitch = Crossings();
        Assert.InRange(pitch, 100, 400);
        // Faded to nothing its nodes go once it is there, not before.
        sound.FadeTo(0, 10 * Quantum);
        player.Render(10);
        Assert.Equal((1, 1), player.Costs);
        player.Render(1);
        Assert.Equal((0, 0), player.Costs);
        player.Render(100);
        Assert.Equal(0, player.Peak(100));
        Assert.False(sound.HasEnded);
        // It comes back as the same sound: the pitch it drew when it was started.
        sound.FadeTo(1, 0.05);
        player.Render(50);
        Assert.Equal((1, 1), player.Costs);
        Assert.Equal(pitch, Crossings(), 1.0);
        // Turned round before it is silent it keeps its nodes.
        sound.FadeTo(0, 10 * Quantum);
        player.Render(9);
        sound.FadeTo(1, 10 * Quantum);
        player.Render(30);
        Assert.Equal((1, 1), player.Costs);
        Assert.Equal(Math.Sqrt(0.5), player.Peak(), 0.01);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StoppedItFadesAndIsOver(bool held)
    {
        Player player = new(("a", held ? Hum : Once)), plain = new(("a", held ? Hum : Once));
        plain.Effects.Start("a");
        plain.Render(60);
        var sound = player.Effects.Start("a");
        double Gain() => Gains(player.Heard, plain.Heard)[^1].Gain;
        player.Render(20);
        sound.Stop(40 * Quantum);
        player.Render(20);
        Assert.Equal(0.5, Gain(), 0.01);
        // A later stop changes nothing, nor does a fade or letting go; a sooner one is taken.
        sound.Stop(100 * Quantum);
        sound.FadeTo(0.9, 0);
        sound.Release();
        player.Render(5);
        Assert.Equal(0.375, Gain(), 0.01);
        sound.Stop(5 * Quantum);
        player.Render(4);
        Assert.False(sound.HasEnded);
        player.Render(1);
        Assert.True(sound.HasEnded);
        Assert.Equal((0, 0), player.Costs);
        // What is over stays so.
        sound.FadeTo(0.8, 0);
        sound.Stop();
        player.Render(10);
        Assert.Equal((0, 0), player.Costs);
        Assert.Equal(0, player.Peak(10));
    }

    /// <summary>A stop's fade longer than the sound itself doesn't make it longer.</summary>
    [Fact]
    public void AStopLaterThanItsOwnEndLeavesItsEnd()
    {
        var player = new Player(("a", Once with { Layers = [Once.Layers[0] with { Length = 0.2 }] }));
        var sound = player.Effects.Start("a");
        player.Render(5);
        sound.Stop(3);
        player.Render((int)Math.Ceiling(0.25 / Quantum) - 6);
        Assert.False(sound.HasEnded);
        player.Render(2);
        Assert.True(sound.HasEnded);
        Assert.Equal((0, 0), player.Costs);
    }

    /// <summary>Stopped with nothing said, or at once, it ends in 5 ms, and so does the shortest fade: never at once, which would click.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheShortestFadeIsFiveMilliseconds(bool atOnce)
    {
        Player player = new(("hum", Hum)), plain = new(("hum", Hum));
        plain.Effects.Start("hum");
        plain.Render(60);
        var sound = player.Effects.Start("hum");
        player.Render(20);
        sound.FadeTo(0.5, 0);
        player.Render(20);
        if (atOnce)
            sound.Stop(0);
        else
            sound.Stop();
        player.Render(20);
        foreach (var (frame, gain) in Gains(player.Heard, plain.Heard))
        {
            var fade = Math.Clamp((frame / (double)Rate - 20 * Quantum) / 0.005, 0, 1);
            var stop = Math.Clamp((frame / (double)Rate - 40 * Quantum) / 0.005, 0, 1);
            Assert.Equal((1 - 0.5 * fade) * (1 - stop), gain, 0.001);
        }
        Assert.True(sound.HasEnded);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EndedWhileSilentItIsOverAtOnce(bool release)
    {
        var player = new Player(("hum", Hum));
        var sound = player.Effects.Start("hum", 0);
        player.Render(1);
        if (release)
            sound.Release();
        else
            sound.Stop(1);
        sound.FadeTo(1, 0);
        player.Render(2);
        Assert.True(sound.HasEnded);
        Assert.Equal((0, 0), player.Costs);
    }

    [Fact]
    public void LetGoALayerThatHasNotBegunNeverSounds()
    {
        var player = new Player(("a", Hum with { Layers = [Hum.Layers[0] with { Length = 0.05 }, Hum.Layers[0] with { Delay = 0.25 }] }));
        var sound = player.Effects.Start("a");
        // Let go at 0.12 s, the second would begin before the end of its length from then.
        player.Render(20);
        sound.Release();
        player.Render(200);
        Assert.True(sound.HasEnded);
        Assert.Equal(0, player.Peak(180));
    }

    /// <summary>A flood of clicks doesn't end the rain: past 32 voices the oldest that isn't held goes; among held ones alone, the oldest.</summary>
    [Fact]
    public void TheOverallLimitTakesAHeldSoundLast()
    {
        var player = new Player(("hum", Hum), ("many", Hum with { MaxVoices = 100 }), ("click", Once with { MaxVoices = 100 }));
        var first = player.Effects.Start("hum");
        for (var i = 0; i < 80; i++)
            player.Effects.Play("click");
        player.Render(5);
        Assert.Equal((SoundEffects.MaxVoicesOverall, SoundEffects.MaxVoicesOverall), player.Costs);
        Assert.False(first.HasEnded);
        for (var i = 0; i < SoundEffects.MaxVoicesOverall - 1; i++)
            player.Effects.Start("many");
        player.Render(5);
        Assert.Equal((SoundEffects.MaxVoicesOverall, SoundEffects.MaxVoicesOverall), player.Costs);
        Assert.False(first.HasEnded);
        player.Effects.Start("many");
        player.Render(5);
        Assert.True(first.HasEnded);
        // Let go it is one like any other: the oldest goes first again.
        player = new Player(("hum", Hum with { Layers = [Hum.Layers[0] with { Length = 9 }] }), ("click", Once with { MaxVoices = 100 }));
        first = player.Effects.Start("hum");
        first.Release();
        for (var i = 0; i < SoundEffects.MaxVoicesOverall; i++)
            player.Effects.Play("click");
        player.Render(5);
        Assert.True(first.HasEnded);
    }

    [Fact]
    public void APatchsOwnLimitTakesItsOldestHeldOne()
    {
        var player = new Player(("hum", Hum with { MaxVoices = 2 }));
        var sounds = Enumerable.Range(0, 3).Select(_ => player.Effects.Start("hum")).ToArray();
        player.Render(5);
        Assert.Equal([true, false, false], sounds.Select(s => s.HasEnded));
        Assert.Equal((2, 2), player.Costs);
        // Taken by the limit it is over: it can't be faded up again.
        sounds[0].FadeTo(0.5, 0);
        player.Render(5);
        Assert.Equal((2, 2), player.Costs);
    }

    /// <summary>Taken by a limit it fades to nothing in 5 ms from where it is, also when a fade is asked for right after.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TakenByALimitItFadesInFiveMilliseconds(bool fadedAfter)
    {
        Player player = new(("hum", Hum with { MaxVoices = 1 })), plain = new(("hum", Hum));
        plain.Effects.Start("hum");
        plain.Render(60);
        var sound = player.Effects.Start("hum");
        player.Render(20);
        // One that nobody hears takes its place.
        player.Effects.Start("hum", 1e-9);
        if (fadedAfter)
            sound.FadeTo(0.5, 1);
        player.Render(20);
        foreach (var (frame, gain) in Gains(player.Heard, plain.Heard))
            Assert.Equal(1 - Math.Clamp((frame / (double)Rate - 20 * Quantum) / 0.005, 0, 1), gain, 0.001);
        Assert.True(sound.HasEnded);
        Assert.Equal((1, 1), player.Costs);
    }

    /// <summary>With the volume at 0 (the setting, mute) it goes on unheard, as the music does, and is where it would have been when the volume comes back.</summary>
    [Fact]
    public void MutedItGoesOn()
    {
        Player player = new(("hum", Hum)), plain = new(("hum", Hum));
        foreach (var p in new[] { player, plain })
            p.Effects.Start("hum");
        plain.Render(300);
        player.Render(50);
        player.System.EffectsVolume = 0;
        player.Render(100);
        Assert.Equal(0, player.Peak(50));
        Assert.Equal((1, 1), player.Costs);
        player.System.EffectsVolume = 1;
        player.Render(150);
        Assert.Equal(plain.Heard.TakeLast(100 * Q), player.Heard.TakeLast(100 * Q));
    }

    /// <summary>The data read again (a mod's change) reaches the next start; what sounds keeps the patch it began with.</summary>
    [Fact]
    public void RegisteredAgainItGoesOnAsItBegan()
    {
        Player player = new(("hum", Hum)), plain = new(("hum", Hum));
        foreach (var p in new[] { player, plain })
            p.Effects.Start("hum");
        plain.Render(100);
        player.Render(50);
        player.Effects.Register("hum", Once);
        player.Render(50);
        Assert.Equal(plain.Heard, player.Heard);
        player.Effects.Play("hum");
    }

    /// <summary>A held noise doesn't come round every two seconds as a short sound's does (a rain would pulse): it is its own, twelve seconds long.</summary>
    [Theory]
    [InlineData(true, 12)]
    [InlineData(false, 2)]
    public void AHeldNoiseTakesTwelveSecondsToComeRound(bool held, int seconds)
    {
        var player = new Player(("a", new() { Held = held, Layers = [new() { Source = EffectSource.Noise, Attack = 0, Length = 1000 }] }));
        player.Effects.Start("a");
        player.Render((int)(14 / Quantum));
        // How alike a second of it is to the one a given time later (1: the same but for its loudness).
        double Alike(int later)
        {
            var one = player.Heard.Skip((int)Rate / 2).Take((int)Rate).ToArray();
            var other = player.Heard.Skip((int)Rate / 2 + later * (int)Rate).Take((int)Rate).ToArray();
            return one.Zip(other).Sum(p => p.First * (double)p.Second) / Math.Sqrt(one.Sum(v => v * (double)v) * other.Sum(v => v * (double)v));
        }
        Assert.Equal(1, Alike(seconds), 0.001);
        for (var later = 1; later < seconds; later++)
            Assert.InRange(Math.Abs(Alike(later)), 0, 0.05);
    }

    static string OldSounds([CallerFilePath] string path = "") => Path.Combine(Path.GetDirectoryName(path)!, "..", "Data", "Audio", "sounds-of-version-1.pak");

    /// <summary>
    /// A mod made before held sounds: its pack, packed by the packer as it was then (audio.effect version 1), has a sound of the
    /// game's and one of its own. Both load through the upgrade, as patches that sound once, and sound as they did.
    /// </summary>
    [Fact]
    public void AModsPackOfVersionOneSoundsAsItDid()
    {
        using (var pack = PackFile.Open(OldSounds()))
            foreach (var entry in new[] { "audio/effects/temple-bell", "audio/effects/ui-press" })
            {
                RecordSerializer.ReadBinary(typeof(EffectPatch), pack.Read(entry), out var session);
                Assert.Equal(1, session.Entries.Single(e => e.Family.Name == "audio.effect").Version);
            }
        using var data = new VirtualFileSystem([Mount.Pack(TestMusic.Pack), Mount.Pack(OldSounds())]);
        var library = MusicLibrary.Load(data);
        var bell = library.Effects["temple-bell"];
        RecordAssert.Equal(new EffectPatch
        {
            Layers =
            [
                new() { Source = EffectSource.Harmonics, Frequency = 311, Harmonics = [0, 1, 0.45, 0.3, 0.12], Attack = 0.004, Level = 0.6, Length = 0.9 },
                new() { Source = EffectSource.Noise, Filter = new() { Type = EffectFilterType.Bandpass, Frequency = 2400, Q = 1.5 }, Attack = 0.001, Level = 0.4, Length = 0.03 },
            ],
            Level = 0.7, MaxVoices = 2, Pitch = new(0.95, 1.05), Held = false,
        }, bell);
        RecordAssert.Equal(TestMusic.Library.Effects["ui-press"], library.Effects["ui-press"]);
        Assert.False(TestMusic.Library.Effects["ui-press"].Held);
        var player = new Player(("bell", bell));
        player.Effects.Play("bell");
        player.Render(300);
        Assert.Contains(player.Heard, v => Math.Abs(v) > 0.05);
        Assert.Equal((0, 0), player.Costs);
    }
}
