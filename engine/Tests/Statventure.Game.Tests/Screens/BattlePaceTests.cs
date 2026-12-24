using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Settings;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>How fast a battle goes (GM5 step C5): the settings' pace and animations, and the stage's own "Speed up".</summary>
public class BattlePaceTests
{
    static BattleScenes Fighting(Action<GameSettings>? set = null, int speed = 400)
    {
        var h = new GameUiHarness(1440, 960);
        set?.Invoke(h.Settings);
        var s = new BattleScenes(h, settings: true);
        s.Open(s.Hero());
        s.Fight([Enemy(1, "Bandit", vitality: 200, speed: speed)]);
        return s;
    }

    static StagePace Pace(BattleScenes s) => s.Screen.Stage.Pace;

    static void Rest(BattleScenes s)
    {
        for (var i = 0; i < 2000 && !s.Screen.Stage.Idle; i++)
            s.H.Frame();
        Assert.True(s.Screen.Stage.Idle);
    }

    /// <summary>"Speed up" as the page has it, and its button's words.</summary>
    static void Button(BattleScenes s, bool on)
    {
        var button = s.Q("#battle-speed");
        Assert.Equal((on, on ? "true" : "false", on ? "Speed up is on: animations are skipped" : "Speed up: skip battle animations"),
            (button.HasClass("is-on"), button.GetAttribute("aria-pressed"), button.GetAttribute("title")));
    }

    [Theory]
    [InlineData(BattlePace.Fast, true, BattleSpeed.Normal)]
    [InlineData(BattlePace.Slow, true, BattleSpeed.Normal)]
    [InlineData(BattlePace.Fast, false, BattleSpeed.Normal)]
    [InlineData(BattlePace.Fast, true, BattleSpeed.Instant)]
    [InlineData(BattlePace.Slow, false, BattleSpeed.Instant)]
    public void ABattleBeginsAsTheSettingsSay(BattlePace pace, bool animations, BattleSpeed speed)
    {
        using var s = Fighting(settings => (settings.BattlePace, settings.CombatAnimations, settings.BattleSpeed) = (pace, animations, speed));
        Assert.Equal((pace == BattlePace.Slow, !animations, speed == BattleSpeed.Instant), (Pace(s).Slow, Pace(s).Still, Pace(s).Fast));
        Assert.Equal(!animations, s.H.Document.Body.HasClass("combat-animations-off"));
        Assert.Equal(!animations || speed == BattleSpeed.Instant, s.Q("#battle-stage").HasClass("is-instant"));
        Button(s, speed == BattleSpeed.Instant);
    }

    [Fact]
    public void SpeedUpIsPressedOnTheStageAndStaysAsItWasLeft()
    {
        using var s = Fighting(speed: 1);
        s.Until("player");
        Rest(s);
        s.Press(s.Action("attack"));
        Assert.False(s.Screen.Stage.Idle);
        s.Press("#battle-speed");
        s.H.Frame();
        Assert.Equal(BattleSpeed.Instant, s.H.Settings.BattleSpeed);
        Button(s, on: true);
        // What was playing is over, and nothing plays any more.
        Assert.True(s.Screen.Stage.Idle);
        Assert.True(s.Q("#battle-stage").HasClass("is-instant"));
        // The next battle, after a click elsewhere, is as fast.
        s.Session.LeaveBattle();
        s.H.Frame();
        s.Fight([Enemy(1, "Wolf", speed: 1)]);
        Button(s, on: true);
        s.Press("#battle-speed");
        Assert.Equal(BattleSpeed.Normal, s.H.Settings.BattleSpeed);
        Button(s, on: false);
        Assert.False(s.Q("#battle-stage").HasClass("is-instant"));
        Assert.False(Pace(s).Fast);
    }

    [Fact]
    public void AnEnemyThatWaitsActsAtOnceWhenItIsSpedUp()
    {
        using var s = Fighting(settings => (settings.BattlePace, settings.CombatAnimations) = (BattlePace.Slow, false));
        s.Theirs();
        Rest(s);
        // 2.4 s or 1.8 s before each action.
        var events = s.Events.Count;
        s.H.Wait(1);
        Assert.Equal(events, s.Events.Count);
        s.Press("#battle-speed");
        s.H.Frame();
        Assert.True(s.Events.Count > events);
    }

    [Fact]
    public void ThePaceAndTheAnimationsMayChangeInTheMiddleOfABattle()
    {
        using var s = Fighting(speed: 1);
        s.Until("player");
        Rest(s);
        s.H.Settings.BattlePace = BattlePace.Slow;
        Assert.True(Pace(s).Slow);
        s.H.Settings.CombatAnimations = false;
        Assert.True(Pace(s).Still);
        Assert.True(s.H.Document.Body.HasClass("combat-animations-off"));
        Assert.True(s.Q("#battle-stage").HasClass("is-instant"));
        s.H.Settings.CombatAnimations = true;
        s.H.Settings.BattlePace = BattlePace.Fast;
        Assert.Equal((false, false), (Pace(s).Slow, Pace(s).Still));
        Assert.False(s.H.Document.Body.HasClass("combat-animations-off"));
        Assert.False(s.Q("#battle-stage").HasClass("is-instant"));
        // Another setting is nothing to a battle.
        Pace(s).Slow = true;
        s.H.Settings.MusicVolume = 0.5;
        Assert.True(Pace(s).Slow);
    }

    [Fact]
    public void WithoutABattleTheSettingsAreOnlyKept()
    {
        using var h = new GameUiHarness(1440, 960);
        using var s = new BattleScenes(h, settings: true);
        h.Settings.BattleSpeed = BattleSpeed.Instant;
        s.Open(s.Hero());
        h.Settings.BattleSpeed = BattleSpeed.Normal;
        h.Frame();
        Assert.False(s.Screen.Showing);
        s.Fight([Enemy(1, "Bandit")]);
        Button(s, on: false);
    }
}
