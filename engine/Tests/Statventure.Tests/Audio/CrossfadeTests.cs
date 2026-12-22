using Statventure.Audio;

namespace Statventure.Tests.Audio;

/// <summary>
/// The region crossfade's bookkeeping (Docs/Audio.md, "The region crossfade"): the themes crossed over from play on, each until
/// its own fade's end, and their buses are let go 1.8 s after it; a plain switch leaves them, a stop ends them all. What it sounds
/// like is held to the old game's music.js in the crossfade fixtures (MusicFixtures.cs) and by hand in ScheduledSoundTests.
/// </summary>
public class CrossfadeTests
{
    const float Rate = 11025;
    const int Q = AudioGraph.RenderQuantumFrames;

    static CompiledTheme Theme(string id, string layers) => Score.Compile(ThemeJson.Parse(
        $$"""{ "id": "{{id}}", "title": "{{id}}", "tempo": 480, "meter": [1, 1], "tonic": 60, "mode": "dorian", "room": "chamber", "sections": { "A": { "chords": "1", "layers": [{{layers}}] } }, "form": ["A"] }"""));

    /// <summary>A short drum every eighth of a second (its sources last under 0.1 s), and a theme with no note at all.</summary>
    static readonly CompiledTheme Beat = Theme("beat", """{ "t": "drums", "v": 0.7, "p": { "hat": "x" } }"""), Quiet = Theme("quiet", "");

    /// <summary>A soundtrack on its own graph (calls apply at once), scheduling before every quantum.</summary>
    sealed class Player
    {
        readonly AudioBus _bus = new(2, Q);
        public AudioGraph Graph { get; } = new(Rate, 2);
        public Soundtrack Music { get; }
        public List<float> Heard { get; } = [];

        public Player() => Music = new Soundtrack(Graph, Graph.Destination, TestMusic.Library);

        /// <summary>One quantum: the scheduling before it, <paramref name="look"/>, then its render.</summary>
        public void Quantum(Action? look = null)
        {
            Music.Schedule();
            look?.Invoke();
            Graph.RenderQuantum(_bus);
            Heard.AddRange(_bus.Channel(0).Data);
        }

        /// <summary>Every quantum that starts before <paramref name="time"/>.</summary>
        public void Until(double time, Action? look = null)
        {
            while (Graph.CurrentTime < time)
                Quantum(look);
        }

        /// <summary>The themes playing on in a crossfade, the buses connected and those waiting to be let go.</summary>
        public (int Fading, int Buses, int Faded) Counts => (Music.Fading, Music.Buses, Music.Faded);
    }

    [Fact]
    public void AThemeCrossedOverFromPlaysOnToItsFadesEndAndItsBusGoesLater()
    {
        var player = new Player();
        player.Music.Play("beat", Beat);
        player.Until(0.5);
        var at = player.Graph.CurrentTime;
        player.Music.Play("quiet", Quiet, crossfade: 1);
        Assert.Equal("quiet", player.Music.Theme);
        // Its notes go on through the fade, one every eighth of a second (sources end within a tenth), and none starts at its end or after.
        var sounding = new List<double>();
        player.Until(at + 1, () =>
        {
            Assert.Equal((1, 2, 1), player.Counts);
            if (player.Graph.ActiveSources > 0)
                sounding.Add(player.Graph.CurrentTime - at);
        });
        Assert.True(sounding[^1] > 0.9, $"the last note was at {sounding[^1]:F3} s of the crossfade");
        player.Quantum(() => Assert.Equal((0, 2, 1), player.Counts));
        player.Until(at + 1.1);
        Assert.Equal(0, player.Graph.ActiveSources);
        // The bus is let go at the first quantum 1.8 s after the fade.
        player.Until(at + 2.8, () => Assert.Equal((0, 2, 1), player.Counts));
        player.Quantum(() => Assert.Equal((0, 1, 0), player.Counts));
    }

    /// <summary>A fade that ends just where a quantum starts is over in that quantum (music.js keeps a theme while its end is still to come).</summary>
    [Fact]
    public void AFadeEndingAtAQuantumsStartIsOverThere()
    {
        var player = new Player();
        player.Music.Play("beat", Beat);
        player.Until(0.3);
        var at = player.Graph.CurrentTime;
        var end = at;
        while (at + (end - at) != end || end - at < 0.5)
            end = (Math.Round(end * Rate) + Q) / Rate;
        player.Music.Play("quiet", Quiet, crossfade: end - at);
        player.Until(end, () => Assert.Equal(1, player.Music.Fading));
        Assert.Equal(end, player.Graph.CurrentTime);
        player.Quantum(() => Assert.Equal(0, player.Music.Fading));
    }

    [Fact]
    public void EachThemeFadesToItsOwnEnd()
    {
        var player = new Player();
        player.Music.Play("beat", Beat);
        player.Until(0.3);
        var first = player.Graph.CurrentTime;
        player.Music.Play("quiet", Quiet, crossfade: 2);
        player.Until(first + 0.5);
        var second = player.Graph.CurrentTime;
        // Back to the first theme, sooner over than the one before; its earlier playing isn't the one playing.
        player.Music.Play("beat", Beat, crossfade: 0.5);
        Assert.Equal(("beat", (2, 3, 2)), (player.Music.Theme, player.Counts));
        // The theme playing asked for again: nothing.
        player.Music.Play("beat", Beat, crossfade: 3);
        player.Music.Play("beat", Beat);
        Assert.Equal((2, 3, 2), player.Counts);
        player.Until(second + 0.5, () => Assert.Equal((2, 3, 2), player.Counts));
        player.Until(first + 2, () => Assert.Equal((1, 3, 2), player.Counts));
        // The second's bus goes 0.5 + 1.8 s after its switch, the first's 2 + 1.8 s after its own.
        player.Until(second + 2.3, () => Assert.Equal((0, 3, 2), player.Counts));
        player.Until(first + 3.8, () => Assert.Equal((0, 2, 1), player.Counts));
        player.Quantum(() => Assert.Equal((0, 1, 0), player.Counts));
    }

    /// <summary>A battle's plain switch ends the newer theme in 0.55 s; the older one fades on.</summary>
    [Fact]
    public void APlainSwitchLeavesTheOlderThemeFading()
    {
        var player = new Player();
        player.Music.Play("beat", Beat);
        player.Until(0.3);
        var at = player.Graph.CurrentTime;
        player.Music.Play("quiet", Quiet, crossfade: 1);
        player.Until(at + 0.2);
        player.Music.Play("fight", Quiet);
        Assert.Equal(("fight", (1, 3, 2)), (player.Music.Theme, player.Counts));
        player.Until(at + 0.7);
        Assert.Equal((1, 3, 2), player.Counts);
        var notes = 0;
        player.Until(at + 1, () => notes = Math.Max(notes, player.Graph.ActiveSources));
        Assert.True(notes > 0, "the older theme plays no more notes");
        player.Quantum(() => Assert.Equal((0, 3, 2), player.Counts));
    }

    /// <summary>A stop ends every theme in 0.55 s: no more notes, and every bus let go 1.8 s after it, a fading one's no later.</summary>
    [Fact]
    public void AStopEndsEveryTheme()
    {
        var player = new Player();
        player.Music.Play("beat", Beat);
        player.Until(0.3);
        player.Music.Play("quiet", Quiet, crossfade: 3);
        player.Until(0.6);
        player.Music.Play("beat", Beat, crossfade: 3);
        player.Until(1.2);
        var at = player.Graph.CurrentTime;
        Assert.Equal((2, 3, 2), player.Counts);
        player.Music.Stop();
        Assert.Null(player.Music.Theme);
        // Each bus waits once.
        player.Until(at + 0.55, () => Assert.Equal((0, 3, 3), player.Counts));
        // The fades end on time: silence but for the limiter's look-ahead.
        player.Until(at + 0.57);
        var before = player.Heard.Count;
        player.Until(at + 1.8, () => Assert.Equal((0, 3, 3), player.Counts));
        Assert.All(player.Heard.Skip(before), sample => Assert.Equal(0, sample));
        Assert.Equal(0, player.Graph.ActiveSources);
        player.Quantum(() => Assert.Equal((0, 0, 0), player.Counts));
    }

    /// <summary>With nothing playing there is nothing to cross over from: the start is the plain one, at first and after a stop, as music.js's.</summary>
    [Fact]
    public void WithNothingPlayingACrossfadeIsAPlainStart()
    {
        List<float> Heard(double crossfade)
        {
            var player = new Player();
            player.Music.Play("beat", Beat, crossfade: crossfade);
            Assert.Equal((0, 1, 0), player.Counts);
            player.Until(0.9);
            player.Music.Stop();
            player.Until(1.6);
            player.Music.Play("beat", Beat, crossfade: crossfade);
            Assert.Equal(0, player.Music.Fading);
            player.Until(2.5);
            return player.Heard;
        }
        var plain = Heard(0);
        Assert.Contains(plain, sample => sample != 0);
        Assert.Equal(plain, Heard(4));
    }

    /// <summary>The game's calls through the audio system: a crossfade now is the one at that quantum's time, both unlike the plain switch.</summary>
    [Fact]
    public void TheAudioSystemsMusicCrossesOver()
    {
        const int At = 40;
        float[] Render(Action<Soundtrack>? first, Action<Soundtrack>? then)
        {
            var system = new AudioSystem(new AudioGraph(Rate, 2), TestMusic.Library);
            system.Music.Play("alder-vale");
            first?.Invoke(system.Music);
            var bus = new AudioBus(2, Q);
            var heard = new List<float>();
            for (var q = 0; q < 150; q++)
            {
                if (q == At)
                    then?.Invoke(system.Music);
                system.BeforeQuantum();
                Assert.Equal(q < At ? "alder-vale" : "verdant-reach", system.Music.Theme);
                system.Graph.RenderQuantum(bus);
                heard.AddRange(bus.Channel(0).Data);
            }
            return [.. heard];
        }
        var now = Render(null, music => music.Play("verdant-reach", 1.2));
        Assert.Equal(now, Render(music => music.PlayAt(At * Q / (double)Rate, "verdant-reach", 1.2), null));
        Assert.NotEqual(now, Render(null, music => music.Play("verdant-reach")));
    }

    /// <summary>
    /// The data reloaded during a crossfade: the theme playing restarts with the plain switch when its music changed, the one
    /// fading plays on as it was.
    /// </summary>
    [Fact]
    public void AReloadLeavesTheFadingThemes()
    {
        static ThemeSpec Small(string id, double tempo) => new()
        {
            Id = id, Title = id, Tempo = tempo, Meter = [1, 1], Tonic = 60, Mode = "dorian", Room = "chamber",
            Sections = new Dictionary<string, SectionSpec> { ["A"] = new() { Chords = "1 | 5", Layers = [new() { Type = "pad", Instrument = "violins", Octave = 0, Velocity = 0.7, Voices = 2 }] } },
            Form = ["A"],
        };
        static MusicLibrary Library(params ThemeSpec[] themes) =>
            new(themes, TestMusic.Library.Instruments, TestMusic.Library.Percussion, TestMusic.Library.Rooms, new Dictionary<string, EffectPatch>());
        var system = new AudioSystem(new AudioGraph(Rate, 2), Library(Small("x", 120), Small("y", 100)));
        var bus = new AudioBus(2, Q);
        void Quanta(int count)
        {
            for (var q = 0; q < count; q++)
            {
                system.BeforeQuantum();
                system.Graph.RenderQuantum(bus);
            }
        }
        system.Music.Play("x");
        Quanta(20);
        system.Music.Play("y", 2);
        Quanta(20);
        Assert.Equal((1, 2), (system.Music.Fading, system.Music.Buses));
        // The fading theme's music changed too: it isn't the one playing, so nothing of it restarts.
        system.Reload(Library(Small("x", 90), Small("y", 150)));
        Quanta(20);
        Assert.Equal(("y", 1, 3), (system.Music.Theme, system.Music.Fading, system.Music.Buses));
        // The 2 s of the crossfade are 172.3 quanta: over in the 173rd.
        Quanta(20 + 172 - 60);
        Assert.Equal(1, system.Music.Fading);
        Quanta(2);
        Assert.Equal(0, system.Music.Fading);
    }

    /// <summary>
    /// A theme switched away from while it still fades in fades from where it is at every quantum: the port's one departure from
    /// the old game (the user's GM4-19, 2026-12-22). In the old game's music.js in Chromium 152, whose buses were fed a constant
    /// and switched at every quantum of a fade-in (GM4 step A2), it falls silent at once at the quanta whose time, read back as
    /// frames, rounds below their first frame: at a battle's switch in the 0.8 s fade-in (the lists), at a border's in the 4 s
    /// one, begun a quantum after the start (their count). Blink's own hold, ported line for line, loses the value at the
    /// same quanta; the hold the soundtrack uses at none.
    /// </summary>
    [Theory]
    [InlineData(48000, new[] { 27, 49, 54, 61, 98, 101, 108, 115, 122, 196, 199, 202, 213, 216, 227, 230, 233, 244, 247 }, 78, 43)]
    [InlineData(44100, new[] { 15, 23, 30, 46, 53, 60, 92, 106, 120, 184, 197, 199, 212, 225, 227, 240, 253, 255 }, 82, 41)]
    public void ASwitchInsideAFadeInAlwaysFadesWhereTheOldGameCutAtSomeQuanta(int rate, int[] cut, int cutInACrossfade, int cutTwice)
    {
        // Each switch on a gain of its own, all on one graph, each gain's values taken every quantum up to its switch.
        List<int> Cut(Action<AudioParam, double> hold, int begin, double fadeIn, double fadeOut)
        {
            var graph = new AudioGraph(rate, 1);
            var bus = new AudioBus(1, Q);
            for (var q = 0; q < begin; q++)
                graph.RenderQuantum(bus);
            var last = begin + (int)Math.Floor(fadeIn * rate / Q) - 2;
            var gains = new Dictionary<int, AudioParam>();
            for (var at = begin + 2; at <= last; at++)
            {
                var gain = gains[at] = new AudioParam(graph, 1);
                gain.SetValueAtTime(0, graph.CurrentTime);
                gain.LinearRampToValueAtTime(1, graph.CurrentTime + fadeIn);
            }
            var result = new List<int>();
            Span<float> values = stackalloc float[Q];
            for (var q = begin; q <= last; q++)
            {
                if (gains.Remove(q, out var switched))
                {
                    var before = switched.IntrinsicValue;
                    hold(switched, graph.CurrentTime);
                    switched.LinearRampToValueAtTime(0, graph.CurrentTime + fadeOut);
                    switched.CalculateSampleAccurateValues(values);
                    if (values[1] == 0 && values[Q - 1] == 0)
                        result.Add(q);
                    else
                    {
                        // From where it was, down along the fade's line.
                        Assert.InRange(values[0] - before, 0, 0.0001);
                        Assert.Equal(before * (1 - (Q - 1) / (fadeOut * rate)), values[Q - 1], 1e-4);
                    }
                }
                foreach (var gain in gains.Values)
                    gain.CalculateSampleAccurateValues(values);
                graph.RenderQuantum(bus);
            }
            return result;
        }
        static void Blinks(AudioParam gain, double now) => gain.CancelAndHoldAtTime(now);
        static void Ours(AudioParam gain, double now) => gain.Hold(now);
        Assert.Equal(cut, Cut(Blinks, 0, 0.8, 0.55));
        Assert.Equal(cutInACrossfade, Cut(Blinks, 1, 4, 4).Count);
        Assert.Empty(Cut(Ours, 0, 0.8, 0.55));
        Assert.Empty(Cut(Ours, 1, 4, 4));
        // Changed twice before the same quantum (two borders in one frame, a battle's end and a border): the last fade holds, from
        // where it is, where Blink's second hold loses the value at twice as many quanta.
        static void BlinksTwice(AudioParam gain, double now)
        {
            gain.CancelAndHoldAtTime(now);
            gain.LinearRampToValueAtTime(0, now + 4);
            gain.CancelAndHoldAtTime(now);
        }
        static void OursTwice(AudioParam gain, double now)
        {
            gain.Hold(now);
            gain.LinearRampToValueAtTime(0, now + 4);
            gain.Hold(now);
        }
        Assert.Equal(cutTwice, Cut(BlinksTwice, 0, 0.8, 0.55).Count);
        Assert.Empty(Cut(OursTwice, 0, 0.8, 0.55));
        Assert.Empty(Cut(OursTwice, 1, 4, 4));
    }
}
