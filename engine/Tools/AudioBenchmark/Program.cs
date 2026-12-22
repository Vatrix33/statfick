// Times the audio engine as the game runs it (Docs/Audio.md, step 7): each theme played through the
// AudioSystem's mixer at 48 kHz, its steps scheduled 0.2 s ahead before each quantum, for one pass of
// its form plus 4.5 s; every quantum's render time against the real-time budget (128 frames:
// 2.67 ms). Arguments name themes (all by default); see Tools/Scripts/audio-benchmark.sh for the other modes.
// The music is the repo's audio.pak (engine/Assets/Packs/).
using System.Diagnostics;
using Statventure.Audio;
using Statventure.Packs;

const int Rate = 48000;
var music = RepoMusic();
var budget = AudioGraph.RenderQuantumFrames * 1000.0 / Rate;
if (args.Contains("--effects"))
{
    // A theme with effects on top: a two-layer patch started every 20 ms, voices at the overall limit.
    var id = args.First(a => a != "--effects");
    foreach (var run in new[] { "warm-up", "theme alone", "with 32 voices" })
    {
        var system = new AudioSystem(new AudioGraph(Rate, 2), music);
        system.RoomsReady.Wait();
        for (var i = 0; i < 40; i++)
            system.Effects.Register($"p{i}", new EffectPatch
            {
                Layers = [
                    new EffectLayer { Source = EffectSource.Sine, Frequency = 200 + 40 * i, FrequencyTo = 100, Length = 1 },
                    new EffectLayer { Source = EffectSource.Noise, Filter = new EffectFilter { Type = EffectFilterType.Bandpass, Frequency = 1000 + 100 * i, Q = 3 }, Level = 0.3, Length = 1 },
                ],
                Level = 0.05,
            });
        system.Music.Play(id);
        var bus = new AudioBus(2, AudioGraph.RenderQuantumFrames);
        var times = new List<double>();
        var quanta = 30 * Rate / AudioGraph.RenderQuantumFrames;
        for (var q = 0; q < quanta; q++)
        {
            if (run == "with 32 voices" && q % 8 == 0)
                system.Effects.Play($"p{q / 8 % 40}");
            var begin = Stopwatch.GetTimestamp();
            system.BeforeQuantum();
            system.Graph.RenderQuantum(bus);
            times.Add((Stopwatch.GetTimestamp() - begin) * 1000.0 / Stopwatch.Frequency);
        }
        var sorted = times.Order().ToArray();
        Console.WriteLine($"{id}, {run}: mean {times.Average():F3} ms, p99 {sorted[(int)(0.99 * sorted.Length)]:F3}, p99.9 {sorted[(int)(0.999 * sorted.Length)]:F3}, max {sorted[^1]:F3}, over budget {times.Count(t => t > budget)} of {times.Count}, voices {system.Effects.ActiveVoices}");
    }
    return;
}
if (args.Contains("--held"))
{
    // A theme with eight held sounds on top (Docs/Audio.md, "Held sounds"): noise in two bands and a tone each, as rain, wind or
    // waves, each asked for another volume sixty times a second, as distances and strengths change; then the eight silent.
    var id = args.FirstOrDefault(a => a != "--held") ?? "alder-vale";
    foreach (var run in new[] { "warm-up", "theme alone", "with 8 held sounds", "with the 8 silent" })
    {
        var system = new AudioSystem(new AudioGraph(Rate, 2), music);
        system.RoomsReady.Wait();
        var sounds = new PlayingSound[8];
        for (var i = 0; i < sounds.Length; i++)
        {
            system.Effects.Register($"held{i}", new EffectPatch
            {
                Held = true,
                Layers = [
                    new EffectLayer { Source = EffectSource.Noise, Filter = new EffectFilter { Type = EffectFilterType.Lowpass, Frequency = 400 + 100 * i }, Attack = 0.5, Level = 0.5, Length = 1 },
                    new EffectLayer { Source = EffectSource.Noise, Filter = new EffectFilter { Type = EffectFilterType.Bandpass, Frequency = 2000 + 300 * i, Q = 2 }, Attack = 0.5, Level = 0.3, Length = 1 },
                    new EffectLayer { Source = EffectSource.Sine, Frequency = 60 + 10 * i, Attack = 0.5, Level = 0.2, Length = 1 },
                ],
                Level = 0.05,
            });
            if (run != "theme alone")
                sounds[i] = system.Effects.Start($"held{i}", run == "with the 8 silent" ? 0 : 0.5);
        }
        system.Music.Play(id);
        var bus = new AudioBus(2, AudioGraph.RenderQuantumFrames);
        var times = new List<double>();
        var quanta = 60 * Rate / AudioGraph.RenderQuantumFrames;
        for (var q = 0; q < quanta; q++)
        {
            var begin = Stopwatch.GetTimestamp();
            if (run is "warm-up" or "with 8 held sounds" && q % 6 == 0)
                for (var i = 0; i < sounds.Length; i++)
                    sounds[i].FadeTo(0.5 + 0.4 * Math.Sin(q / 200.0 + i), 1 / 30.0);
            system.BeforeQuantum();
            system.Graph.RenderQuantum(bus);
            times.Add((Stopwatch.GetTimestamp() - begin) * 1000.0 / Stopwatch.Frequency);
        }
        var sorted = times.Order().ToArray();
        Console.WriteLine($"{id}, {run}: mean {times.Average():F3} ms, p99 {sorted[(int)(0.99 * sorted.Length)]:F3}, p99.9 {sorted[(int)(0.999 * sorted.Length)]:F3}, max {sorted[^1]:F3}, over budget {times.Count(t => t > budget)} of {times.Count}, voices {system.Effects.ActiveVoices}");
    }
    return;
}
if (args.Contains("--crossfade"))
{
    // A journey through the themes (the 17 regions' by default), a border crossed every 12 s, three times round, then one
    // crossed every second: each quantum timed, by how many themes it plays at once (Docs/Audio.md, "The region crossfade").
    string[] regions = [.. args.Where(a => a != "--crossfade")];
    if (regions.Length == 0)
        regions = [.. music.Themes.TakeWhile(t => t != "combat")];
    Statventure.Core.Log.Level = Statventure.Core.LogLevel.Warning; // not a line for each border
    Travel(1, 3, []);
    foreach (var (every, rounds) in new[] { (12.0, 3), (1.0, 6) })
    {
        var byThemes = new SortedDictionary<int, List<double>>();
        var behind = Travel(every, rounds, byThemes);
        Console.WriteLine($"{regions.Length} themes, a crossfade of 4 s every {every:0} s (budget {budget:F2} ms a quantum); at most {behind:F1} ms behind real time (about 21 ms are queued):");
        foreach (var (themesAtOnce, times) in byThemes)
        {
            var sorted = times.Order().ToArray();
            double P(double q) => sorted[Math.Min(sorted.Length - 1, (int)(q * sorted.Length))];
            Console.WriteLine($"  {themesAtOnce} at once: {times.Count,7} quanta, mean {times.Average():F3} ms, p99 {P(0.99):F3}, p99.9 {P(0.999):F3}, max {sorted[^1]:F3}, over budget {times.Count(t => t > budget)}");
        }
    }
    return;

    // Also how far the quanta over their budget put the thread behind real time at worst, each catching up on the ones before.
    double Travel(double every, int rounds, SortedDictionary<int, List<double>> byThemes)
    {
        double behind = 0, worst = 0;
        var system = new AudioSystem(new AudioGraph(Rate, 2), music);
        system.RoomsReady.Wait();
        var bus = new AudioBus(2, AudioGraph.RenderQuantumFrames);
        var stay = (int)(every * Rate / AudioGraph.RenderQuantumFrames);
        for (var q = 0; q < stay * rounds * regions.Length; q++)
        {
            if (q % stay == 0)
                system.Music.Play(regions[q / stay % regions.Length], 4);
            var begin = Stopwatch.GetTimestamp();
            system.BeforeQuantum();
            var atOnce = 1 + system.Music.Fading;
            system.Graph.RenderQuantum(bus);
            var time = (Stopwatch.GetTimestamp() - begin) * 1000.0 / Stopwatch.Frequency;
            if (!byThemes.TryGetValue(atOnce, out var times))
                byThemes[atOnce] = times = [];
            times.Add(time);
            behind = Math.Max(0, behind + time - budget);
            worst = Math.Max(worst, behind);
        }
        return worst;
    }
}
if (args.Contains("--live"))
{
    // Plays through the real default device, silently (the master bus at 0), and counts underruns.
    var rest = args.Where(a => a != "--live").ToArray();
    var seconds = rest.Length > 1 ? double.Parse(rest[1], System.Globalization.CultureInfo.InvariantCulture) : 20;
    using var live = new AudioSystem(music);
    live.Post(() => live.MasterGain.SetValueAtTime(0, live.Graph.CurrentTime));
    Thread.Sleep(1500); // the rooms and the warm-up
    live.Music.Play(rest[0]);
    var started = live.Graph.CurrentTime;
    var clock = Stopwatch.StartNew();
    // Switch themes every 4 s (two performances cross-fade each time).
    var others = rest.Skip(2).ToArray();
    for (var i = 0; clock.Elapsed.TotalSeconds < seconds; i++)
    {
        Thread.Sleep(TimeSpan.FromSeconds(Math.Min(4, Math.Max(0, seconds - clock.Elapsed.TotalSeconds))));
        if (others.Length > 0 && clock.Elapsed.TotalSeconds < seconds)
        {
            Console.WriteLine($"  {clock.Elapsed.TotalSeconds:F3} s: playing {others[i % others.Length]}");
            live.Music.Play(others[i % others.Length]);
        }
    }
    var times = live.RecentQuantumMilliseconds().Order().ToArray();
    Console.WriteLine($"{rest[0]} live for {clock.Elapsed.TotalSeconds:F1} s on {(live.HasDevice ? "a device" : "no device")} at {live.SampleRate} Hz: " +
        $"graph advanced {live.Graph.CurrentTime - started:F2} s, underruns {live.Underruns}, last 4096 quanta max {times[^1]:F2} ms, p99 {times[(int)(0.99 * times.Length)]:F2} ms");
    return;
}
if (args.Contains("--start"))
{
    var warm = args.Contains("--warm");
    args = [.. args.Where(a => a != "--warm")];
    if (warm)
    {
        var warmer = new AudioSystem(new AudioGraph(Rate, 2), music);
        warmer.WarmUp();
    }
    // What starting a theme costs: the room's impulse response, its convolver, the first steps.
    foreach (var id in args.Where(a => a != "--start"))
        for (var run = 0; run < 3; run++)
        {
            var graph = new AudioGraph(Rate, 2);
            var system = new AudioSystem(graph, music);
            system.RoomsReady.Wait();
            var t0 = Stopwatch.GetTimestamp();
            system.Music.Play(id);
            system.BeforeQuantum();
            var t1 = Stopwatch.GetTimestamp();
            var convolver = new ConvolverNode(graph);
            var room = new AudioBuffer(2, (int)(4.8 * Rate), Rate);
            var t2 = Stopwatch.GetTimestamp();
            convolver.Buffer = room;
            var t3 = Stopwatch.GetTimestamp();
            double Ms(long a, long b) => (b - a) * 1000.0 / Stopwatch.Frequency;
            Console.WriteLine($"{id} run {run}: Play + first schedule {Ms(t0, t1):F2} ms (rooms prepared); a 4.8 s stereo convolver set up on the spot {Ms(t2, t3):F2} ms");
        }
    return;
}
var split = args.Contains("--split");
args = [.. args.Where(a => a != "--split")];
var themes = args.Length > 0 ? args : [.. music.Themes];
// Warm up the JIT on one theme.
Measure(themes[0], 2);
Console.WriteLine($"{"theme",-30} {"seconds",8} {"mean ms",8} {"p99 ms",8} {"p99.9",8} {"max ms",8} {"over budget",12} {"GCs 0/1/2",12}  (budget {budget:F2} ms a quantum)");
var all = new List<double>();
foreach (var id in themes)
{
    int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
    var (seconds, times) = Measure(id, double.PositiveInfinity, split);
    all.AddRange(times);
    Report(id, seconds, times, $"{GC.CollectionCount(0) - g0}/{GC.CollectionCount(1) - g1}/{GC.CollectionCount(2) - g2}");
}
Report("all", all.Count * AudioGraph.RenderQuantumFrames / (double)Rate, all, "");

void Report(string name, double seconds, List<double> times, string gcs)
{
    var sorted = times.Order().ToArray();
    double P(double q) => sorted[Math.Min(sorted.Length - 1, (int)(q * sorted.Length))];
    var over = times.Count(t => t > budget);
    Console.WriteLine($"{name,-30} {seconds,8:F1} {times.Average(),8:F3} {P(0.99),8:F3} {P(0.999),8:F3} {sorted[^1],8:F3} {over,12} {gcs,12}");
}

(double Seconds, List<double> Times) Measure(string id, double limitSeconds, bool split = false)
{
    var system = new AudioSystem(new AudioGraph(Rate, 2), music);
    system.RoomsReady.Wait();
    system.Music.Play(id);
    var seconds = Math.Min(limitSeconds, Soundtrack.OfflineLength(music, id, Rate) / (double)Rate);
    var quanta = (int)(seconds * Rate / AudioGraph.RenderQuantumFrames);
    var bus = new AudioBus(2, AudioGraph.RenderQuantumFrames);
    var times = new List<double>(quanta);
    double worstSchedule = 0, worstRender = 0;
    int scheduleOver = 0, renderOver = 0;
    for (var q = 0; q < quanta; q++)
    {
        var begin = Stopwatch.GetTimestamp();
        system.BeforeQuantum();
        var middle = Stopwatch.GetTimestamp();
        system.Graph.RenderQuantum(bus);
        var end = Stopwatch.GetTimestamp();
        double schedule = (middle - begin) * 1000.0 / Stopwatch.Frequency, render = (end - middle) * 1000.0 / Stopwatch.Frequency;
        worstSchedule = Math.Max(worstSchedule, schedule);
        worstRender = Math.Max(worstRender, render);
        if (schedule > budget / 2) scheduleOver++;
        if (render > budget / 2) renderOver++;
        times.Add(schedule + render);
    }
    if (split)
        Console.WriteLine($"  {id}: scheduling worst {worstSchedule:F2} ms ({scheduleOver} over half the budget), rendering worst {worstRender:F2} ms ({renderOver} over half)");
    return (seconds, times);
}

/// <summary>The repo's committed audio.pak (engine/Assets/Packs/), found above the tool's folder, and the music in it.</summary>
static MusicLibrary RepoMusic()
{
    for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
    {
        var pack = Path.Combine(folder.FullName, "Assets", "Packs", "audio.pak");
        if (File.Exists(pack))
        {
            using var data = new VirtualFileSystem([Mount.Pack(pack)]);
            return MusicLibrary.Load(data);
        }
    }
    throw new FileNotFoundException("No Assets/Packs/audio.pak above " + AppContext.BaseDirectory);
}
