using Statventure.Audio;
using Statventure.Records;

namespace Statventure.Tests.Audio;

/// <summary>
/// The map's and the weather's sounds (<see cref="MapSounds"/>), as the game's audio system plays them from the committed
/// audio.pak: those that sound once are over in their time, the held ones go on until they are let go, none is louder than its
/// part, and all that the open map can sound at once has room. That the pack holds each as its source is GameSoundsTests, how
/// each renders its fixture against Chromium (AudioFixtures.MapSound).
/// </summary>
public class MapSoundsTests
{
    const int Rate = 48000, Q = AudioGraph.RenderQuantumFrames;

    public static TheoryData<string> Once => new(MapSounds.All.Where(s => !s.Held).Select(s => s.Name));
    public static TheoryData<string> Held => new(MapSounds.All.Where(s => s.Held).Select(s => s.Name));

    /// <summary>Its time, and the quantum its last layer stops in: a filter may ring on until the nodes go at that quantum's end.</summary>
    static double Seconds(string name) => MapSounds.All.Single(s => s.Name == name).Seconds + Q / (double)Rate;

    /// <summary>The sources: playable patches in the JSON form the packer's extraction writes, held where the list says so, their layers over within their time.</summary>
    [Fact]
    public void TheSourcesAreTheChosenSounds()
    {
        foreach (var (name, held, seconds) in MapSounds.All)
        {
            var source = GameSounds.Source(name);
            var patch = RecordSerializer.FromJson<EffectPatch>(source);
            Assert.Empty(RecordChecks.Check(patch));
            Assert.Equal(RecordSerializer.ToJson(patch), source);
            Assert.True(held == patch.Held, name);
            Assert.InRange(patch.Layers.Max(l => (held ? 0 : l.Delay + l.Attack) + l.Length + 0.05), seconds - 0.02, seconds);
        }
        Assert.Empty(MapSounds.Names.Intersect(GameSounds.Names));
        Assert.Equal(MapSounds.All.Length, MapSounds.Names.Distinct().Count());
    }

    /// <summary>Played once by its name, a sound is heard, and is over with its voice released within its time.</summary>
    [Theory]
    [MemberData(nameof(Once))]
    public void OneThatSoundsOnceIsOverWithinItsTime(string name)
    {
        var map = new Map();
        map.System.Effects.Play(name);
        var sound = map.Render(Seconds(name) + 0.1);
        Assert.True(sound.Max(Math.Abs) > 0.01, name);
        Assert.InRange(Array.FindLastIndex(sound, s => s != 0) / 2 / (double)Rate, Seconds(name) - 0.05, Seconds(name));
        Assert.Equal(0, map.System.Effects.ActiveVoices);
    }

    /// <summary>
    /// A held one can't be played once. Started, it goes on evenly past its rise (each half second as loud as the last, within 1.5 dB);
    /// let go, it dies away and is over within its time.
    /// </summary>
    [Theory]
    [MemberData(nameof(Held))]
    public void AHeldOneGoesOnUntilItIsLetGo(string name)
    {
        var map = new Map();
        Assert.Throws<InvalidOperationException>(() => map.System.Effects.Play(name));
        var sound = map.System.Effects.Start(name);
        map.Render(3);
        var levels = Enumerable.Range(0, 6).Select(_ => Decibels(map.Render(0.5))).ToArray();
        Assert.InRange(levels.Max() - levels.Min(), 0, 1.5);
        Assert.False(sound.HasEnded);
        sound.Release();
        var end = map.Render(Seconds(name) + 0.1);
        Assert.True(sound.HasEnded);
        Assert.InRange(Array.FindLastIndex(end, s => s != 0) / 2 / (double)Rate, Seconds(name) - 0.05, Seconds(name));
        Assert.Equal(0, map.System.Effects.ActiveVoices);
    }

    /// <summary>
    /// At the first start's effects volume (60 %) no sound's peak passes −12 dBFS in any of eight draws, so beside the music it stays a part
    /// of the scene; the pack set down at an arrival, whose thud depends on the place in the noise, may reach −9, as the
    /// interface's presses and the battle's blows do.
    /// </summary>
    [Fact]
    public void NoneIsLouderThanItsPart()
    {
        foreach (var (name, held, seconds) in MapSounds.All)
            for (var seed = 1u; seed <= 8; seed++)
            {
                var map = new Map(effects: 0.6);
                map.System.Effects.Seed(seed);
                map.System.Effects.Start(name);
                Assert.True(Decibels([map.Render(held ? 3 : seconds).Max(Math.Abs)]) < (name == "arrival" ? -9 : -12), $"{name}, seed {seed}");
            }
    }

    /// <summary>
    /// The heaviest the open map gets (World.md, "How it works", C9): rain, gale and hail, each going sound started to the left and to
    /// the right, their drops and grains, a trot, thunder on thunder and a click a second. The going ones go on through all
    /// of it, and there is room to spare under the 32 voices.
    /// </summary>
    [Fact]
    public void AllAtOnceHasRoom()
    {
        var map = new Map();
        var effects = map.System.Effects;
        string[] going = ["rain", "rain-heavy", "wind", "wind-gale", "hail"];
        var held = going.SelectMany(name => new[] { effects.Start(name, 0.71, -0.8), effects.Start(name, 0.71, 0.8) }).ToArray();
        (string Name, double Every)[] timed = [("rain-drop", 1 / 28.0), ("hail-grain", 1 / 27.0), ("travel-hoof", 0.175), ("thunder", 2.2), ("destination-set", 1)];
        var next = new double[timed.Length];
        var most = 0;
        for (var frame = 0; frame < 10 * Rate; frame += Q)
        {
            for (var i = 0; i < timed.Length; i++)
                if (next[i] <= frame / (double)Rate)
                {
                    effects.Play(timed[i].Name);
                    next[i] += timed[i].Every;
                }
            map.Render(Q / (double)Rate);
            most = Math.Max(most, effects.ActiveVoices);
        }
        Assert.All(held, sound => Assert.False(sound.HasEnded, sound.Id));
        Assert.InRange(most, 15, 24);
    }

    static double Decibels(float[] samples) => 10 * Math.Log10(samples.Average(s => (double)s * s));

    /// <summary>The game's audio system on an offline graph, without music.</summary>
    sealed class Map
    {
        readonly float[] _quantum = new float[2 * Q];

        public AudioSystem System { get; } = new(new AudioGraph(Rate, 2), TestMusic.Library);

        public Map(double effects = 1)
        {
            System.EffectsVolume = effects;
            Render(0.05);
        }

        public float[] Render(double seconds)
        {
            var samples = new List<float>();
            for (var frame = 0; frame < seconds * Rate - 0.5; frame += Q)
            {
                System.RenderBuffer(_quantum);
                samples.AddRange(_quantum);
            }
            return [.. samples];
        }
    }
}
