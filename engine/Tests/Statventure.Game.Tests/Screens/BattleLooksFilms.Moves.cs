using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

// The two moves that waited for Blender: whoever is raised gets up (GM5-92), a spear in both hands thrusts (GM5-144), each beside what
// the stage does without it. STATVENTURE_BATTLE_LOOKS_CLIPS: the clip library that has them (make-humanoid.sh clips' .glb; without it
// stand-ins, NewerClips); a rises.json beside it is the look of whoever is raised.
public partial class BattleLooksFilms
{
    /// <summary>How much larger than the page these are filmed, and on how large a page: no larger than one fight needs.</summary>
    const float MovesScale = 1.5f;

    static readonly (int Width, int Height) MovesWindow = (720, 760);

    static readonly (string Name, string Preset, string Weapon, string? Shield)[] Raised =
    [
        ("man-sword", "human-male-1", Sword30, "armor-forged-kite-shield-30-dwvul-rtste-hfsha-s1"), ("goliath-greatsword", "goliath-female-1", "weapon-forged-greatsword-1-elste-elque-elque-s0", null),
        ("hobbit-staff", "hobbit-male-1", "weapon-forged-staff-30-cttop1-ctegw-imcyn", null),
    ];

    static readonly (string Name, string Preset, string Weapon)[] Thrusting =
    [
        ("man-spear", "human-male-1", "weapon-forged-spear-1-hfiro-bboak-hfoak-s0"), ("elf-lance", "elf-female-1", "weapon-forged-lance-1-rtdam-hfste-dwoak-s0"),
        ("goliath-spear", "goliath-female-1", "weapon-forged-spear-1-hfiro-bboak-hfoak-s0"),
    ];

    [Fact]
    public void Moves()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS") is not { Length: > 0 } folder || Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_ONLY") is null or "costs")
            return;
        using var over = new ScratchFolder();
        var library = Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_CLIPS") is { Length: > 0 } glb ? ModelData.Load(glb) : NewerClips.Library;
        void Write(string path, string json)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(over.Root, path))!);
            File.WriteAllText(Path.Combine(over.Root, path), json);
        }
        Write(LiveHeroViews.ClipsPath + ".json", RecordSerializer.ToJson(library));
        using var studio = new Studio(gpu.Device, folder, over.Root);
        var models = new List<Model>();
        var plume = new Cause(CauseKind.Item, "phoenix", "Phoenix Plume");
        var (alone, two) = (new Cut(12, 150, 340, 270), new Cut(80, 120, 460, 300));

        void Rises(Studio on, string name, (string Name, string Preset, string Weapon, string? Shield) who, bool gets) =>
            Film(on, name, 1.8, alone, b =>
            {
                Dress(b, on.Files, who.Preset, who.Weapon, who.Shield, models);
                if (gets)
                    b.Figures.Newer.Add(BattleFigure.GetsUp);
                b.S.Battle.Find("player")!.Sheet = b.S.Battle.Find("player")!.Sheet with { Hp = 0 };
                Report(b, new Fell("player", "enemy-1"));
            }, (.3, b =>
            {
                b.S.Battle.Find("player")!.Sheet = b.S.Battle.Find("player")!.Sheet with { Hp = 100 };
                Report(b, new RoseAgain("player", 100, plume));
            }));
        foreach (var who in Raised)
        {
            Rises(studio, $"up-{who.Name}", who, gets: true);
            Rises(studio, $"up-{who.Name}-old", who, gets: false);
        }
        foreach (var who in Thrusting)
            foreach (var thrusts in new[] { true, false })
                Film(studio, $"both-{who.Name}{(thrusts ? "" : "-old")}", 2, two, b =>
                {
                    Dress(b, studio.Files, who.Preset, who.Weapon, null, models);
                    if (thrusts)
                        b.Figures.Newer.Add(WeaponMoves.BothHandsThrust);
                }, (.2, b => Report(b, Struck(b, "player", "enemy-1", 46))));
        if (Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_CLIPS") ?? "") ?? "", "rises.json") is var rises && File.Exists(rises))
        {
            Write(StageEffect.Folder + "/" + StageEffects.Moments.Rises + ".json", File.ReadAllText(rises));
            using var drawn = new Studio(gpu.Device, folder, over.Root);
            foreach (var who in Raised)
                Rises(drawn, $"up-{who.Name}-drawn", who, gets: true);
        }
        gpu.Device.WaitIdle();
        foreach (var model in models)
            model.Dispose();
    }

    /// <summary>
    /// The hero as <paramref name="preset"/> looks, with <paramref name="weapon"/> as it is forged, not the stage's stand-in, and with <paramref name="shield"/>,
    /// in a battle with <paramref name="others"/> (none: an enemy).
    /// </summary>
    static void Dress(StagedBattle b, VirtualFileSystem files, string preset, string weapon, string? shield, List<Model> models, IReadOnlyList<Fighter>? others = null)
    {
        b.Stage.HeroLook = () => LookData.Read(files).Presets[preset].Look;
        b.S.Session.LeaveBattle();
        b.S.Session.Change(save =>
        {
            var hero = b.S.Hero(weapon: weapon);
            return shield is null ? save with { Hero = hero } : save with { Hero = hero with { Gear = hero.Gear! with { Items = [.. hero.Gear.Items, shield], Equipment = hero.Gear.Equipment with { OffHand = shield } } } };
        });
        b.S.Fight(others ?? [BattleScenes.Enemy(1, "Bandit Captain", 15, 47, 44, 34)]);
        // (Its own items, and those it has again when it stands at once in a new body.)
        var figure = b.Figures.Of("player")!;
        var items = figure.Actor.Items;
        var item = (ForgeWeaponItem)Held(b, "player").Item!.Forge!;
        var held = items.Single(one => one.Socket.Name == "socket.hand.R");
        var forged = ItemFigures.Weapon(ItemRulesTests.Rules.Forge.Tables, item, held.Socket.Name, ItemModels.Game);
        Model Load(string path)
        {
            models.Add(Model.Load(b.Device, files, path));
            return models[^1];
        }
        items[items.IndexOf(held)] = figure.Built.Actor.Items[figure.Built.Actor.Items.IndexOf(held)] = new ActorItem(Load(forged.Model), held.Socket)
        {
            Palette = forged.Palette, Scale = held.Scale,
            Parts = [.. forged.Parts.Select(p => new ItemPart(Load(p.Model), p.Join, p.On) { Palette = p.Palette, Aim = p.Aim, WhileFollowed = p.WhileFollowed })],
        };
    }

    /// <summary>A sample of a move: thirty frames a second from the first on.</summary>
    static void Film(Studio studio, string name, double lasts, Cut cut, Action<StagedBattle> before, params (double At, Action<StagedBattle> Does)[] happens)
    {
        if (!studio.Wants(name))
            return;
        using var b = studio.Stage(MovesScale, MovesWindow);
        b.Fight(0, 1);
        before(b);
        Rest(b);
        b.H.Wait(1.5);
        using var camera = new Camera(b, (int)(MovesWindow.Width * MovesScale), (int)(MovesWindow.Height * MovesScale));
        int Px(int at) => (int)(at * MovesScale);
        var where = new Cut(Px(cut.Left), Px(cut.Top), Px(cut.Width), Px(cut.Height));
        var film = Path.Combine(studio.Folder, name);
        Directory.CreateDirectory(film);
        foreach (var old in Directory.GetFiles(film))
            File.Delete(old);
        camera.Take(where, 3);
        var next = 0;
        for (var frame = 0; frame <= lasts * 60; frame++)
        {
            while (next < happens.Length && happens[next].At * 60 <= frame)
                happens[next++].Does(b);
            b.H.Frame();
            if (frame % 2 == 0)
                ImageFile.SavePng(Path.Combine(film, $"{frame:000}.png"), camera.Take(where));
        }
    }
}
