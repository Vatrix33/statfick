using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Settings;

namespace Statventure.Game.Tests;

/// <summary>
/// The battle screen's fixtures (GM5 step C2; Docs/Game/Combat.md, "How it is checked"): the states of step C1's captures
/// that the port has and that show something of their own, as the port shows them, in the game's first window (1440 × 960)
/// or as large as they need, each in one theme, nothing moving. The figures and the ground come with step C4, the log with C3.
/// </summary>
sealed class BattleScreenFixtures : IGameScreenFixtures
{
    public const int Width = 1440, Height = 960;

    static GameScreenFixture Of(string name, GameTheme theme, Action<BattleScenes> scene, int width = Width, int height = Height, string? under = null) =>
        new($"battle-{name}-{theme.ToString().ToLowerInvariant()}", width, height, theme, Masks: [SheetScreenFixtures.SealMask], Setup: h =>
        {
            var s = new BattleScenes(h);
            scene(s);
            s.Still();
            if (under is null)
                return;
            // The pointer rests on this until its tooltip shows.
            s.H.Move(s.H.Middle(s.Q(under)));
            s.H.Wait(1);
        });

    static void Two(BattleScenes s)
    {
        s.Open(s.Hero());
        s.Fight([BattleScenes.Enemy(1, "Bandit", 4, 21, 18, 13), BattleScenes.Enemy(2, "Bandit Archer", 4, 13, 14, 15)]);
        s.Until("player");
    }

    static void Company(BattleScenes s, IReadOnlyList<string>? pack = null, int? mira = null)
    {
        s.Open(s.Hero(pack));
        s.Fight([s.Mira(mira), s.Torvald, .. BattleScenes.Band]);
        s.Until("player");
    }

    static void Items(BattleScenes s)
    {
        Company(s, [BattleScenes.Health, BattleScenes.Health, BattleScenes.Health, BattleScenes.Mana, BattleScenes.Barkskin, BattleScenes.Viper, BattleScenes.Viper, BattleScenes.Trap, BattleScenes.Trap, BattleScenes.Camp]);
        s.Use(BattleScenes.Trap);
        s.Press("#combat-item-button");
    }

    /// <summary>What is on fighters as icons: a stance and a tonic on the hero, four kinds on an enemy, a trap on the hero's side.</summary>
    static void Statuses(BattleScenes s)
    {
        Company(s, [BattleScenes.Viper, BattleScenes.Corrosive, BattleScenes.Blinding, BattleScenes.Barkskin, BattleScenes.Trap], mira: 1);
        s.Battle.Find("ally-1")!.Sheet = s.Battle.Find("ally-1")!.Sheet with { Hp = 0 };
        var foe = s.Battle.Find("enemy-1")!;
        foe.Effects = [new("stun", "Stunned", new BattleEffect.Stun()) { Ends = foe.Turns + 2 }, new("weak", "Weakened", new BattleEffect.DamagePercent(-20)) { Ends = foe.Turns + 1 }];
        foreach (var item in new[] { BattleScenes.Viper, BattleScenes.Corrosive, BattleScenes.Trap })
            s.Use(item);
        s.Press(s.Action("guard"));
        s.Until("player");
        s.Press(s.Actor("player"));
        s.Use(BattleScenes.Barkskin);
        s.Press(s.Action("guard"));
        s.Press(s.Actor("enemy-1"));
    }

    static void Over(BattleScenes s, BattleOutcome outcome, IReadOnlyList<Fighter>? party = null, IReadOnlyList<string>? loot = null)
    {
        s.Open(outcome == BattleOutcome.Defeat ? s.Hero(level: 6, vitality: 1, speed: 1) : s.Hero(strength: 300));
        s.Fight([.. party ?? [], outcome == BattleOutcome.Defeat ? BattleScenes.Enemy(1, "Mountain Wyrm", 60, 900, 400, 90) : BattleScenes.Enemy(1, "Bandit Captain", 15, 20, 1, 1, pack: loot)], draw: outcome == BattleOutcome.Victory ? 0.2 : 0.01);
        for (var i = 0; i < 400 && s.Battle.Outcome is null; i++)
        {
            if (!s.Battle.Current!.IsHero)
                s.Wait();
            else if (outcome == BattleOutcome.Escaped)
                s.Press(s.Action("run"));
            else if (outcome == BattleOutcome.Victory && !s.Action("attack").HasAttribute("disabled"))
                s.Press(s.Action("attack"));
            else
                s.Press(s.Action("end"));
        }
        Assert.Equal(outcome, s.Battle.Outcome);
        s.H.Frame();
    }

    public IEnumerable<GameScreenFixture> Fixtures =>
    [
        Of("turn", GameTheme.Light, Two),
        Of("small-window", GameTheme.Light, Two, 820, 600),
        Of("party", GameTheme.Dark, s => Company(s), height: 1200),
        // A grey button's reason (GM5-19).
        Of("refused", GameTheme.Dark, s =>
        {
            Company(s);
            s.Press(s.Action("guard"));
        }, height: 1200, under: "[data-action=\"meditate\"]"),
        Of("statuses", GameTheme.Light, Statuses, height: 1200),
        Of("items", GameTheme.Light, Items),
        Of("reaction", GameTheme.Dark, React),
        Of("victory-party", GameTheme.Dark, s => Over(s, BattleOutcome.Victory, [s.Mira(), s.Torvald], [BattleScenes.Plate])),
        Of("escaped", GameTheme.Light, s => Over(s, BattleOutcome.Escaped)),
        Of("setup", GameTheme.Dark, s =>
        {
            s.Open(s.Hero());
            s.H.Ui.Commands.Run(BattleScreen.SetupCommand);
        }),
        // The sheet and the inventory during a battle (GM5-11, GM5-15), after something was tried; the sheet calls the player back (GM5-53).
        Of("paused", GameTheme.Light, s =>
        {
            Two(s);
            s.Press("#combat-sheet-button");
            s.Press(s.Q("[data-unequip-slot=\"primaryHand\"]"));
        }, height: 1400),
        Of("paused-inventory", GameTheme.Dark, s =>
        {
            s.Open(s.Hero([InventoryItems.Weapon]));
            s.Fight([BattleScenes.Enemy(1, "Bandit", 4, 21, 18, 13)]);
            s.Until("player");
            s.Press("#combat-sheet-button");
            s.H.Ui.Commands.Run(Game.Screens.Inventory.InventoryScreen.OpenCommand);
        }),
        // The history pinned open, a line of every kind but the result's (step C3); the toasts are in the pictures of the stage. "Speed up" is on (C5).
        Of("log", GameTheme.Dark, s =>
        {
            Company(s, [BattleScenes.Health]);
            Cause haste = new(CauseKind.Class, "x", "Haste"), melt = new(CauseKind.Reaction, "melt", "Melt");
            s.Screen.StageLog.Take(s.Battle,
            [
                new FootingKept("player"), new StrikeMissed("enemy-1", "ally-1", new("Longsword", "longsword", 1, null), false), new HpLost("enemy-1", 23, 8, "fire", haste, "player"), new HpRestored("ally-1", 40, haste, null),
                new ElementsReacted("ally-1", "enemy-2", melt, ["chilled"], 40), new Fell("enemy-2", "ally-1"), new TurnBegan("player", 5),
            ]);
            s.Screen.StageLog.ShowAll();
            s.Press("#battle-log-pin");
            s.Press("#battle-speed");
        }, height: 1200),
    ];

    /// <summary>States without a picture, which differ from the others' by a few words: <see cref="BattleOldScreenTests"/> compares their layout with the old page's.</summary>
    public static IEnumerable<GameScreenFixture> WithoutPicture =>
    [
        Of("fast", GameTheme.Dark, s =>
        {
            Two(s);
            s.Press("#battle-speed");
        }),
        Of("items-empty", GameTheme.Dark, s =>
        {
            Two(s);
            s.Press("#combat-item-button");
        }),
        Of("spells-empty", GameTheme.Light, s =>
        {
            Two(s);
            s.Press("#combat-spell-button");
        }),
        Of("victory-empty", GameTheme.Light, s => Over(s, BattleOutcome.Victory)),
        Of("defeat", GameTheme.Dark, s => Over(s, BattleOutcome.Defeat)),
        Of("setup-fallen", GameTheme.Light, s =>
        {
            s.Open(s.Hero() with { Hp = 0 });
            s.H.Ui.Commands.Run(BattleScreen.SetupCommand);
        }),
    ];

    static void React(BattleScenes s)
    {
        s.Open(s.Hero(weapon: BattleScenes.Rebuke));
        s.Fight([BattleScenes.Enemy(1, "Bandit Captain", 15, 60, 44, 34)]);
        for (var i = 0; i < 100 && s.Battle.Waiting is null; i++)
            if (s.Battle.Current!.IsHero)
                s.Press(s.Action("end"));
            else
                s.Wait();
        Assert.NotNull(s.Battle.Waiting);
        s.H.Frame();
    }
}
