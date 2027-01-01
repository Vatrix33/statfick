using System.Numerics;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Settings;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Paint;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The looks of a battle as films to judge (GM5 step D1; not a check): with <c>STATVENTURE_BATTLE_LOOKS</c> set to a folder,
/// the stage's own frames of each sample, thirty a second, cut to the two who fight, as PNGs in a folder each; a
/// still at twice the size beside them. <c>STATVENTURE_BATTLE_LOOKS_ONLY</c>: a pattern for the names. The looks' data are read
/// from the development folder, so a change there needs no build.
/// </summary>
[Collection("GPU")]
public partial class BattleLooksFilms(GpuFixture gpu)
{
    static readonly Weapon Longsword = new("Longsword", "melee", 1, null);

    /// <summary>The window: a narrow one, whose two fighters stand close enough for a phone's picture.</summary>
    static readonly (int Width, int Height) Window = (1040, 950);

    /// <summary>What is cut out of the stage, px of the page at scale 1.</summary>
    readonly record struct Cut(int Left, int Top, int Width, int Height);

    /// <summary>The game's data as it ships, the development folder's over it, and <paramref name="over"/>'s over that.</summary>
    static VirtualFileSystem Data(string? over = null) => new([Mount.Pack(Path.Combine(TestPaths.Packs, "data.pak")), .. TestPaths.ModelsPacks.Select(Mount.Pack), Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")),
        .. over is null ? [] : new[] { Mount.Folder(over) }]);

    /// <summary>The page drawn again and again.</summary>
    sealed class Camera(StagedBattle b, int width, int height) : IDisposable
    {
        readonly UiPainter _painter = new(b.H.Document) { SurfaceTexture = b.Views.Texture, ImageTexture = b.H.Image };
        readonly Statventure.Canvas.Canvas _canvas = new(b.Device);
        readonly GpuImage _target = GpuImage.CreateRenderTarget(b.Device, width, height, Swapchain.PreferredFormat);

        public RgbaImage Take(Cut cut, int passes = 1)
        {
            for (var pass = 0; pass < passes; pass++)
            {
                var frame = b.Device.BeginFrame();
                b.Views.Update(frame);
                _canvas.Begin(width, height);
                _painter.Paint(_canvas);
                _canvas.Render(frame, _target);
                b.Device.EndFrame(frame);
                b.Device.WaitIdle();
            }
            var all = _target.ReadPixels();
            var pixels = new byte[cut.Width * cut.Height * 4];
            for (var y = 0; y < cut.Height; y++)
                Array.Copy(all, ((y + cut.Top) * width + cut.Left) * 4, pixels, y * cut.Width * 4, cut.Width * 4);
            return new(cut.Width, cut.Height, pixels);
        }

        public void Dispose()
        {
            _painter.Dispose();
            _canvas.Dispose();
            _target.Dispose();
        }
    }

    static void Report(StagedBattle b, params BattleEvent[] events)
    {
        b.Stage.Report(b.S.Battle, events);
        b.Stage.Render(b.S.Battle, b.S.Battle.Find("enemy-1"), b.S.Battle.Current);
    }

    static void Rest(StagedBattle b)
    {
        for (var i = 0; i < 2000 && !b.Stage.Idle; i++)
            b.H.Frame();
    }

    /// <summary>A dark stage, as a region's will be: a night sky and dark grass.</summary>
    static void Night(StagedBattle b)
    {
        b.H.Document.QuerySelector(".battle-scenery")!.SetStyle("background", "linear-gradient(#12182a, #3d4a68 47%)");
        b.Figures.Scene!.Root.Child("ground")!.Attachments.OfType<ModelInstance>().Single().Palette = new Palette(new Dictionary<string, string> { ["grass"] = "#2c3d38" });
        b.Figures.Light.Daylight = .45f;
    }

    /// <summary>Where the samples go and which are wanted; the data they are made of.</summary>
    sealed class Studio(GpuDevice device, string folder, string? over = null) : IDisposable
    {
        readonly LiveViewData _data = new(shipped: true);
        readonly VirtualFileSystem _files = Data(over);
        readonly string _only = Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_ONLY") ?? ".";

        public string Folder => folder;

        public VirtualFileSystem Files => _files;

        /// <summary>Films and stills; else stills alone.</summary>
        public bool Films { get; set; } = Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_STILLS") is null;

        public bool Wants(string name) => Regex.IsMatch(name, _only);

        public StagedBattle Stage(float scale = 1, (int Width, int Height)? window = null) =>
            new(device, (window ?? Window).Width, (window ?? Window).Height, GameTheme.Dark, data: _data, files: _files, scale: scale);

        /// <summary>
        /// A sample: from when to when it is filmed and every how many of the sixty frames a second, the moment of its still (seconds after the first thing is seen), and
        /// what happens at which second.
        /// </summary>
        public void Sample(string name, double from, double lasts, int step, double still, Cut cut, Action<StagedBattle> before, params (double At, Action<StagedBattle> Does)[] happens)
        {
            if (!Wants(name))
                return;
            foreach (var scale in Films ? new[] { 1, 2 } : [2])
            {
                using var b = Stage(scale);
                b.Fight(0, 1);
                before(b);
                Rest(b);
                b.H.Wait(1.5);
                using var camera = new Camera(b, Window.Width * scale, Window.Height * scale);
                var where = new Cut(cut.Left * scale, cut.Top * scale, cut.Width * scale, cut.Height * scale);
                var film = Path.Combine(folder, name);
                if (scale == 1)
                {
                    Directory.CreateDirectory(film);
                    foreach (var old in Directory.GetFiles(film))
                        File.Delete(old);
                    camera.Take(where, 3);
                }
                var (next, seen, frame) = (0, -1, 0);
                b.Stage.Show.Cued += (_, cue, _) => seen = seen < 0 && cue.Kind == CueKind.Shows ? frame : seen;
                for (; frame <= lasts * 60; frame++)
                {
                    while (next < happens.Length && happens[next].At * 60 <= frame)
                        happens[next++].Does(b);
                    b.H.Frame();
                    if (scale == 1 && frame >= from * 60 && frame % step == 0)
                        ImageFile.SavePng(Path.Combine(film, $"{frame:000}.png"), camera.Take(where));
                    if (scale == 2 && seen >= 0 && frame >= seen + still * 60)
                    {
                        ImageFile.SavePng(film + ".png", camera.Take(where, 3));
                        break;
                    }
                }
            }
        }

        public void Dispose()
        {
            _files.Dispose();
            _data.Dispose();
        }
    }

    static void Lose(StagedBattle b, double amount) => ElementScenes.Hurt(b.S.Battle.Find("enemy-1")!, b.S.Battle.Find("enemy-1")!.Sheet.Hp - amount);

    /// <summary>The hero's sword hits the enemy.</summary>
    static void Hurt(StagedBattle b, double amount, bool critical)
    {
        Lose(b, amount);
        Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", Longsword, false, critical),
            new HpLost("enemy-1", amount, 0, null, new Cause(CauseKind.Item, "longsword", "Longsword"), "player"));
    }

    [Fact]
    public void Taken()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS") is not { Length: > 0 } folder || Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_ONLY") == "costs")
            return;
        using var studio = new Studio(gpu.Device, folder);
        var two = new Cut(215, 130, 540, 380);
        var foe = new Cut(400, 150, 390, 330);
        void Nothing(StagedBattle b) { }
        var burning = new TimedEffect("status:burning", "Burning", new BattleEffect.Status("burning", BattleElementsRecordTests.Game.Statuses["burning"], 1, 1, 0, []));
        void Burn(StagedBattle b)
        {
            b.S.Battle.Find("enemy-1")!.Effects = [burning];
            Report(b, new EffectBegan("enemy-1", burning));
        }
        void Smoulder(StagedBattle b)
        {
            Lose(b, 14);
            Report(b, new HpLost("enemy-1", 14, 0, "fire", new Cause(CauseKind.Effect, "status:burning", "Burning"), null));
        }
        void Steam(StagedBattle b)
        {
            Lose(b, 52);
            b.S.Battle.Find("enemy-1")!.Effects = [];
            Report(b, new HpLost("enemy-1", 52, 0, "water", new Cause(CauseKind.Item, "spell", "Water Jet"), "player"),
                new ElementsReacted("player", "enemy-1", new Cause(CauseKind.Effect, "steam", "Steam"), ["burning"], 0), new EffectCured("enemy-1", burning, new Cause(CauseKind.Effect, "steam", "Steam")));
        }
        void Kill(StagedBattle b)
        {
            ElementScenes.Hurt(b.S.Battle.Find("enemy-1")!, 0);
            Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", Longsword, false, false),
                new HpLost("enemy-1", 61, 0, null, new Cause(CauseKind.Item, "longsword", "Longsword"), "player"), new Fell("enemy-1", "player"));
        }
        void Fall(StagedBattle b)
        {
            ElementScenes.Hurt(b.S.Battle.Find("player")!, 0);
            Report(b, new AttackBegan("enemy-1", "player", 3), new StrikeLanded("enemy-1", "player", Longsword, false, false),
                new HpLost("player", 61, 0, null, new Cause(CauseKind.Item, "longsword", "Longsword"), "enemy-1"), new Fell("player", "enemy-1"));
        }

        studio.Sample("1-hit", .1, 2, 2, .1, two, Nothing, (.1, b => Hurt(b, 46, false)));
        studio.Sample("2-critical", .1, 2.2, 2, .12, two, Nothing, (.1, b => Hurt(b, 118, true)));
        studio.Sample("3-miss", .1, 2, 2, .1, two, Nothing, (.1, b => Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Longsword, false))));
        studio.Sample("4-burning", .1, 2.6, 3, 1.1, foe, Nothing, (.2, Burn), (1.5, Smoulder));
        studio.Sample("5-steam", .1, 2.3, 2, .4, two, Burn, (.1, b => b.Figures.Of("player")!.Moves.Play(BattleMove.Cast)), (.65, Steam));
        studio.Sample("6-fall", .5, 3.5, 3, .95, two, Nothing, (.1, Kill));
        studio.Sample("7-lies", .5, 2.8, 3, 1.8, new(130, 130, 540, 380), Nothing, (.1, Fall));
        // Stills alone: a dark stage, a blow without movement, the icon over a fighter at two of the interface's scales.
        studio.Films = false;
        studio.Sample("4-night", 0, 3.2, 2, 1.1, foe, Night, (.3, Burn), (1.9, Smoulder));
        studio.Sample("8-calm", 0, 1, 2, .1, two, b => b.H.Document.Styles.SetEnvironment(b.H.Document.Styles.Environment with { ReducedMotion = true }), (.1, b => Hurt(b, 46, false)));
        foreach (var scale in new[] { 1, 1.65f })
            if (studio.Wants("icon"))
            {
                using var b = studio.Stage(scale);
                b.Fight(0, 1);
                Burn(b);
                Rest(b);
                b.H.Wait(1.5);
                using var camera = new Camera(b, (int)(Window.Width * scale), (int)(Window.Height * scale));
                var (left, top) = b.Stage.Actors["enemy-1"].Part("battle-status").GetBoundingClientRect() is var at ? (at.X + at.Width / 2, at.Y + at.Height / 2) : default;
                ImageFile.SavePng(Path.Combine(folder, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"icon-{scale}.png")),
                    camera.Take(new((int)((left - 48) * scale), (int)((top - 30) * scale), (int)(96 * scale), (int)(90 * scale)), 4));
            }
    }

    /// <summary>What sixteen fighters cost a frame who all burn, or bear four statuses each, beside none: written to <c>costs.txt</c> in the same folder.</summary>
    [Fact]
    public void Costs()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS") is not { Length: > 0 } folder || Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_ONLY") != "costs")
            return;
        using var data = new LiveViewData(shipped: true);
        using var files = Data();
        // (Every status but the good one and the frozen, whose bearers are few.)
        string[] each = [.. BattleElementsRecordTests.Game.Statuses.Keys.Except(["blessed", "frozen"])];
        List<string> lines = [];
        using var b = new StagedBattle(gpu.Device, 1440, 950, data: data, files: files);
        b.Fight(7, 8);
        Rest(b);
        foreach (var (what, many) in Enumerable.Repeat(new[] { ("none", 0), ("burning", 1), ("four", 4) }, 3).SelectMany(round => round))
        {
            foreach (var fighter in b.S.Battle.Fighters)
                fighter.Effects = [];
            b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
            foreach (var (i, fighter) in b.S.Battle.Fighters.Index())
                fighter.Effects = [.. Enumerable.Range(0, many).Select(k => Bears(many == 1 ? "burning" : each[(i + k * 3) % each.Length]))];
            b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
            b.H.Wait(1.5);
            var (own, scene, drawn) = (new List<double>(), new List<double>(), new List<double>());
            var garbage = 0L;
            for (var i = 0; i < 60; i++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var before = GC.GetAllocatedBytesForCurrentThread();
                b.Figures.Effects.Advance(1 / 60.0, false);
                garbage += GC.GetAllocatedBytesForCurrentThread() - before;
                own.Add(clock.Elapsed.TotalMilliseconds);
                clock.Restart();
                b.Figures.Scene!.Advance(1 / 60.0);
                scene.Add(clock.Elapsed.TotalMilliseconds);
                if (i % 6 != 0)
                    continue;
                clock.Restart();
                var frame = b.Device.BeginFrame();
                b.Views.Update(frame);
                b.Device.EndFrame(frame);
                b.Device.WaitIdle();
                drawn.Add(clock.Elapsed.TotalMilliseconds);
            }
            static double Middle(List<double> of) => of.Order().ElementAt(of.Count / 2);
            lines.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{what,-7} {b.Figures.Effects.Count} seen: its own {Middle(own):0.000} ms and {garbage / 60} bytes, the scene {Middle(scene):0.0} ms, drawn {Middle(drawn):0} ms, {b.Figures.Scene!.View.Items.Count} items"));
        }
        File.WriteAllLines(Path.Combine(folder, "costs.txt"), lines);
    }
}
