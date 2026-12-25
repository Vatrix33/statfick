using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Items;
using Statventure.Game.Figures;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// What a thing costs to show, beside a weapon (not a check; nothing without <c>STATVENTURE_THING_MEASURE</c>, a file to write to): the
/// time of a frame of one in the details, rocking, the time of every flask's still once, as a full list's, and the device memory of their
/// models. The models are those of <c>STATVENTURE_THING_MODELS</c>.
/// </summary>
public partial class ThingSamples
{
    long Allocated()
    {
        gpu.Device.WaitIdle();
        gpu.Device.Collect();
        Brutal.VulkanApi.Vma.VmaAllocatorEx.CalculateStatistics(gpu.Device.Allocator, out var statistics);
        return (long)statistics.Total.Statistics.AllocationBytes;
    }

    /// <summary>
    /// The middle time of a frame (milliseconds), of <paramref name="count"/> after some to warm up, and what the processor worked for
    /// one on all its cores together (it draws here itself; that hardly changes with what else the machine does).
    /// </summary>
    (double Wall, double Work) FrameOf(View3D view, int width, int height, float scale, int count, Action<int> next)
    {
        var times = new List<double>();
        var worked = TimeSpan.Zero;
        for (var i = -4; i < count; i++)
        {
            next(i);
            if (i == 0)
                worked = Environment.CpuUsage.TotalTime;
            var clock = Stopwatch.StartNew();
            var frame = gpu.Device.BeginFrame();
            view.Invalidate();
            view.Update(frame, width, height, scale);
            gpu.Device.EndFrame(frame);
            gpu.Device.WaitIdle();
            if (i >= 0)
                times.Add(clock.Elapsed.TotalMilliseconds);
        }
        var work = (Environment.CpuUsage.TotalTime - worked).TotalMilliseconds / count;
        times.Sort();
        return (times[times.Count / 2], work);
    }

    [Fact]
    public void Measured()
    {
        if (Setting("MEASURE") is not { } file || Setting("MODELS") is not { } models)
            return;
        using var data = new VirtualFileSystem([.. Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)]);
        using var things = new Things(gpu.Device, data, models);
        using var pictures = new ItemPictures(gpu.Device, () => data);
        const float scale = 1.5f;
        var lines = new List<string>();
        void Say(FormattableString line) => lines.Add(line.ToString(CultureInfo.InvariantCulture));

        // One in the details' box.
        foreach (var name in new[] { "potion-of-greater-health", "potion-of-ultimate-mana", "storm-ward", "viper-flask", "draught-of-haste", "bulwark-potion" })
        {
            var before = Allocated();
            var thing = things.Read(name);
            var memory = Allocated() - before;
            using var view = things.ViewOf(name, ItemPictureSize.Large, 0, 495, 288);
            var (wall, work) = FrameOf(view, 495, 288, scale, 16, i => view.Items = things.ItemsOf(name, ItemPictureSize.Large, 30 * MathF.Sin(i * 0.2f)));
            Say($"details {name}: {wall:F0} ms, work {work:F0} ms, {memory / 1024.0:F0} KiB, {thing.Model.Data.Meshes.Sum(m => m.Primitives.Sum(p => p.Indices.Length / 3))} triangles");
        }
        foreach (var (type, seed) in new[] { ("longsword", 11), ("greataxe", 2), ("compoundbow", 3), ("staff", 1) })
        {
            var before = Allocated();
            var scene = pictures.LiveScene(data, WeaponPicture(things, ShopWindow.Forged(type, seed)), ItemPictureSize.Large);
            var memory = Allocated() - before;
            using var view = new View3D(gpu.Device) { Background = null };
            var (wall, work) = FrameOf(view, 495, 288, scale, 16, i => scene.Show(view, 495, 288, i * 0.2));
            Say($"details {type}: {wall:F0} ms, work {work:F0} ms, {memory / 1024.0:F0} KiB, {view.Items.Sum(i => i.Mesh.IndexCount / 3)} triangles");
        }

        // A list of all the flasks' stills, each drawn once, and as many weapons.
        var flasks = things.Names.Where(name => things.Family(name) == "flasks").ToList();
        foreach (var name in flasks.Append(flasks[0]))
            things.Read(name);
        var held = Allocated();
        foreach (var name in flasks)
            things.Forget(name);
        held -= Allocated();
        foreach (var name in flasks)
            things.Read(name);
        using (var view = things.ViewOf(flasks[0], ItemPictureSize.Small, 0, 99, 63))
        {
            FrameOf(view, 99, 63, scale, 8, _ => { });
            var (clock, worked) = (Stopwatch.StartNew(), Environment.CpuUsage.TotalTime);
            foreach (var name in flasks)
            {
                view.Items = things.ItemsOf(name, ItemPictureSize.Small, 0);
                var frame = gpu.Device.BeginFrame();
                view.Invalidate();
                view.Update(frame, 99, 63, scale);
                gpu.Device.EndFrame(frame);
                gpu.Device.WaitIdle();
            }
            Say($"list of {flasks.Count} flasks: {clock.Elapsed.TotalMilliseconds:F0} ms, work {(Environment.CpuUsage.TotalTime - worked).TotalMilliseconds:F0} ms, {held / 1048576.0:F1} MiB");
        }
        var types = new[] { "longsword", "dagger", "greataxe", "greathammer", "compoundbow", "staff", "wand" };
        var start = Allocated();
        var weapons = Enumerable.Range(0, flasks.Count).Select(i => pictures.LiveScene(data, WeaponPicture(things, ShopWindow.Forged(types[i % types.Length], i)), ItemPictureSize.Small)).ToList();
        var arms = Allocated() - start;
        using (var view = new View3D(gpu.Device) { Background = null })
        {
            weapons[0].Show(view, 99, 63, 0);
            FrameOf(view, 99, 63, scale, 8, _ => { });
            var (clock, worked) = (Stopwatch.StartNew(), Environment.CpuUsage.TotalTime);
            foreach (var weapon in weapons)
            {
                weapon.Show(view, 99, 63, 0);
                var frame = gpu.Device.BeginFrame();
                view.Invalidate();
                view.Update(frame, 99, 63, scale);
                gpu.Device.EndFrame(frame);
                gpu.Device.WaitIdle();
            }
            Say($"list of {weapons.Count} weapons: {clock.Elapsed.TotalMilliseconds:F0} ms, work {(Environment.CpuUsage.TotalTime - worked).TotalMilliseconds:F0} ms, {arms / 1048576.0:F1} MiB");
        }
        File.WriteAllLines(file, lines);
    }
}
