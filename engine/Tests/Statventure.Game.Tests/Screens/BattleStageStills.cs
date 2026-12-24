using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Settings;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Paint;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The battle's page with its figures (GM5 step C4), on the test's GPU without a window: the stage given figures as the
/// program's window gives them, their data the game's own.
/// </summary>
sealed class StagedBattle : IDisposable
{
    readonly LiveViewData _data;
    readonly bool _owned;

    public StagedBattle(GpuDevice device, float width = 1440, float height = 950, GameTheme? theme = null, bool played = true, float scale = 1, LiveViewData? data = null, VirtualFileSystem? files = null)
    {
        Device = device;
        (_data, _owned) = (data ?? new LiveViewData(shipped: true), data is null);
        H = new GameUiHarness(width, height, scale, theme);
        S = new BattleScenes(H, played: played);
        Views = new SurfaceViews(H.Document);
        S.Screen.Stage.Figures = new(device, Views, H.Document, () => files ?? _data.Data, S.Screen.Stage.Pace);
    }

    public GpuDevice Device { get; }
    public GameUiHarness H { get; }
    public BattleScenes S { get; }
    public SurfaceViews Views { get; }
    public BattleStage Stage => S.Screen.Stage;
    public StageFigures Figures => Stage.Figures!;

    /// <summary>The hero against <paramref name="enemies"/> bandits, wolves and goblins with <paramref name="companions"/> at their side.</summary>
    public void Fight(int companions, int enemies)
    {
        SheetHeroes.Open(S.S, "Ser Alrik", S.Hero(), LookData.Read(_data.Data).Presets["human-male-1"].Look);
        var party = new[] { ("Mira Fenwick", "elf", Staff), ("Torvald", "dwarf", Sword), ("Osha", "goliath", Sword), ("Pip", "hobbit", null), ("Sereth", "dark-elf", Sword), ("Karsk", "lizardman", Sword), ("Nerida", "merfolk", Staff) };
        var kinds = new[] { "Bandit Captain", "Bandit", "Adult Wolf", "Goblin", "Highway Bandit", "Bandit Archer" };
        S.Fight([.. Enumerable.Range(0, companions).Select(i => S.Companion($"ally-{i + 1}", party[i % party.Length].Item1, party[i % party.Length].Item2, party[i % party.Length].Item3)),
            .. Enumerable.Range(0, enemies).Select(i => TestEnemies.Fighters(TestEnemies.All.Single(e => e.Name == kinds[i % kinds.Length]), 1).Single() is var one
                ? new Fighter($"enemy-{i + 1}", enemies > kinds.Length ? $"{one.Name} {i / kinds.Length + 1}" : one.Name, BattleSide.Enemies, one.Sheet) { Traits = one.Traits } : one)]);
    }

    /// <summary>The window's frame, painted as the program paints it.</summary>
    /// <param name="frames">So many times: a frame draws a few of the portraits' faces.</param>
    public RgbaImage Paint(int width, int height, int frames = 6)
    {
        using var painter = new UiPainter(H.Document) { SurfaceTexture = Views.Texture, ImageTexture = H.Image };
        using var canvas = new Statventure.Canvas.Canvas(Device);
        using var target = GpuImage.CreateRenderTarget(Device, width, height, Swapchain.PreferredFormat);
        for (var pass = 0; pass < frames; pass++)
        {
            var frame = Device.BeginFrame();
            Views.Update(frame);
            canvas.Begin(width, height);
            painter.Paint(canvas);
            canvas.Render(frame, target);
            Device.EndFrame(frame);
            Device.WaitIdle();
        }
        return new RgbaImage(width, height, target.ReadPixels());
    }

    public void Dispose()
    {
        Figures.Dispose();
        S.Dispose();
        H.Dispose();
        if (_owned)
            _data.Dispose();
        Device.WaitIdle();
        Device.Collect();
    }
}

/// <summary>The stage's stills for looking at (not a check): with <c>STATVENTURE_STAGE_STILLS</c> set to a folder, PNGs there of the sizes, themes and moments asked for.</summary>
[Collection("GPU")]
public class BattleStageStills(GpuFixture gpu)
{
    [Fact]
    public void Drawn()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_STAGE_STILLS") is not { Length: > 0 } folder)
            return;
        var only = Environment.GetEnvironmentVariable("STATVENTURE_STAGE_ONLY");
        using var data = new LiveViewData(shipped: true);
        void Still(string name, int width, int height, GameTheme theme, int companions, int enemies, Action<StagedBattle>? then = null)
        {
            if (only is not null && !System.Text.RegularExpressions.Regex.IsMatch(name, only))
                return;
            using var b = new StagedBattle(gpu.Device, width, height, theme, data: data);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            b.Fight(companions, enemies);
            var built = clock.ElapsedMilliseconds;
            b.H.Wait(1.5);
            then?.Invoke(b);
            ImageFile.SavePng(Path.Combine(folder, name + ".png"), b.Paint(width, height));
            File.AppendAllText(Path.Combine(folder, "times.txt"), $"{name}: {companions + 1 + enemies} fighters begun in {built} ms\n");
        }
        foreach (var (theme, width, height) in new[] { (GameTheme.Light, 1440, 950), (GameTheme.Dark, 820, 600) })
            foreach (var (companions, enemies) in new[] { (0, 1), (2, 3), (7, 8), (4, 45) })
                Still($"{companions + 1 + enemies}-{theme}-{width}".ToLowerInvariant(), width, height, theme, companions, enemies);
        void Until(StagedBattle b)
        {
            b.S.Until("player");
            while (!b.Stage.Idle)
                b.H.Frame();
        }
        Still("blow", 1440, 950, GameTheme.Dark, 2, 3, b =>
        {
            Until(b);
            b.S.Press(b.S.Action("attack"));
            b.H.Wait(33 / 60.0);
        });
        Still("dash", 1440, 950, GameTheme.Dark, 2, 3, b =>
        {
            Until(b);
            b.S.Press(b.S.Action("attack"));
            b.H.Wait(10 / 60.0);
        });
        void Falls(StagedBattle b, double after)
        {
            Until(b);
            b.S.Battle.Find("enemy-1")!.Sheet = b.S.Battle.Find("enemy-1")!.Sheet with { Hp = 1 };
            b.S.Press(b.S.Action("attack"));
            b.H.Wait(35 / 60.0 + after);
        }
        Still("lies", 1440, 950, GameTheme.Light, 2, 3, b => Falls(b, 1.2));
        // Whoever is marked: a boss, a Sparkling enemy, a stunned one, a summon.
        Still("marks", 1440, 950, GameTheme.Dark, 0, 1, b =>
        {
            b.S.Session.LeaveBattle();
            var sheet = Enemy(1, "").Sheet;
            b.S.Fight([new Fighter("enemy-1", "Bandit Captain", BattleSide.Enemies, sheet) { Traits = new() { Boss = true } }, new Fighter("enemy-2", "Goblin", BattleSide.Enemies, sheet) { Traits = new() { Sparkling = true } },
                new Fighter("enemy-3", "Bandit", BattleSide.Enemies, sheet) { Effects = [new("stun", "Stunned", new BattleEffect.Stun()) { Ends = 99 }] }, new Fighter("summon-1", "Grey Wolf", BattleSide.Party, sheet) { SummonedBy = "player" }]);
            b.H.Wait(1.5);
        });
        Still("fades", 1440, 950, GameTheme.Light, 2, 3, b => Falls(b, 34 / 60.0 + .9 + .3));
    }
}
