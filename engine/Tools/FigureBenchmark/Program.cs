using System.Diagnostics;
using Statventure.Core;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Tools.FigureBenchmark;

// Times the battle's figures (Docs/Renderer-3D.md, "Skinned meshes and shadow maps, what they cost"): one, four and sixteen
// geared figures at 1080p, the full level and the battle's (GM2-P20), alone, on a plain ground that receives their shadows
// and in a wood. Each frame is a new pose (not timed), recorded, submitted and waited for: the frame's time and, of it, the
// CPU's recording. Each number is the median over the runs of the mean over a run's frames.
// Usage: FigureBenchmark [--runs N] [--frames N] [--figures N[,N ...]] [--picture <folder>]
const int Width = 1920, Height = 1080, WarmUp = 10;
string? Value(string name) => Array.IndexOf(args, name) is >= 0 and var at && at + 1 < args.Length ? args[at + 1] : null;
var runs = int.Parse(Value("--runs") ?? "7");
var frames = int.Parse(Value("--frames") ?? "20");
int[] counts = [.. (Value("--figures") ?? "1,4,16").Split(',').Select(int.Parse)];
var engine = Environment.GetEnvironmentVariable("STATVENTURE_SOURCE") ?? throw new InvalidOperationException("run Tools/Scripts/figure-benchmark.sh (STATVENTURE_SOURCE isn't set)");
Log.Level = LogLevel.Warning;
using var device = GpuDevice.Create(new GpuDeviceOptions { Headless = true, ApplicationName = "Statventure figure benchmark" });
Console.WriteLine($"{Width} × {Height}, {runs} runs of {frames} frames after {WarmUp}; ms a frame (of it the CPU's recording)");
Console.WriteLine($"{"figures",-22}{"alone",20}{"on a plain ground",20}{"in the wood",20}");
foreach (var battle in new[] { false, true })
    foreach (var count in counts)
    {
        var line = $"{count + (battle ? ", battle level" : ", full level"),-22}";
        foreach (var ground in Enum.GetValues<FigureCrowd.Ground>())
        {
            using var crowd = new FigureCrowd(device, engine, count, ground, battle);
            var (frame, recording) = Measure(crowd);
            line += $"{$"{frame:F2} ({recording:F2})",20}";
            if (Value("--picture") is { } folder && crowd.View.Picture is { } picture)
                ImageFile.SavePng(Path.Combine(folder, $"figures-{count}{(battle ? "-battle" : "")}-{ground}.png"), new RgbaImage(Width, Height, picture.ReadPixels()));
        }
        Console.WriteLine(line);
    }

(double Frame, double Recording) Measure(FigureCrowd crowd)
{
    var watch = new Stopwatch();
    List<double> whole = [], recorded = [];
    for (var run = 0; run < runs; run++)
    {
        double all = 0, recording = 0;
        for (var i = run == 0 ? -WarmUp : 0; i < frames; i++)
        {
            crowd.Scene.Advance(1 / 60.0);
            watch.Restart();
            var frame = device.BeginFrame();
            crowd.View.Update(frame, Width, Height, 1);
            var record = watch.Elapsed.TotalMilliseconds;
            device.EndFrame(frame);
            device.WaitIdle();
            if (i < 0)
                continue;
            all += watch.Elapsed.TotalMilliseconds;
            recording += record;
        }
        whole.Add(all / frames);
        recorded.Add(recording / frames);
    }
    return (Median(whole), Median(recorded));
}

static double Median(List<double> values) => values.Order().ElementAt(values.Count / 2);
