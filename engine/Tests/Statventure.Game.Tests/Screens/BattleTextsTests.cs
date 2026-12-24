using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Screens.Battle;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>The battle screen's words and places (GM5 step C2), what <see cref="BattleScreenTests"/> doesn't meet.</summary>
public class BattleTextsTests
{
    const string Seventh = "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1", Dagger = "weapon-forged-dagger-30-hflum-rtiro-rtpin-s2";

    /// <summary>
    /// Where the old stage puts a drawn human (its <c>layout</c> run on such boxes: 91 × 114.6, the feet at 31.5, 110.6): the
    /// formations, more than eight, a narrow stage's smaller turn list.
    /// </summary>
    [Theory]
    [InlineData(BattleSide.Party, 0, 1, 1406, 535, 330.32, 181.57, 161.6, 203.51, 55.94, 196.41, 65)]
    [InlineData(BattleSide.Enemies, 1, 2, 1406, 535, 825.22, 236.96, 167.13, 210.48, 109.28, 203.13, 92)]
    [InlineData(BattleSide.Party, 2, 3, 1406, 535, 227.9, 269.73, 151.53, 190.83, 52.45, 184.17, 98)]
    [InlineData(BattleSide.Enemies, 3, 4, 1406, 535, 888.64, 211.59, 146.36, 184.32, 95.7, 177.89, 70)]
    [InlineData(BattleSide.Enemies, 4, 5, 1406, 535, 947.4, 264.98, 132.72, 167.14, 86.78, 161.31, 86)]
    [InlineData(BattleSide.Enemies, 6, 7, 1406, 535, 1044.84, 247.17, 117.09, 147.46, 76.56, 142.31, 70)]
    [InlineData(BattleSide.Enemies, 11, 12, 1406, 535, 1105.02, 293.84, 120.34, 151.55, 78.68, 146.26, 92)]
    [InlineData(BattleSide.Enemies, 8, 9, 1406, 535, 1110.81, 166.57, 111.48, 140.39, 72.89, 135.49, 32)]
    [InlineData(BattleSide.Enemies, 2, 9, 1406, 535, 763.89, 192.02, 113.25, 142.62, 74.05, 137.65, 44)]
    [InlineData(BattleSide.Party, 0, 1, 760, 300, 154.63, 101.82, 90.62, 114.12, 31.37, 110.13, 65)]
    [InlineData(BattleSide.Enemies, 0, 1, 759, 300, 417.54, 101.82, 90.62, 114.12, 59.25, 110.13, 65)]
    public void TheFightersStandWhereTheOldStagePutThem(BattleSide side, int index, int count, float width, float height, double left, double top, double wide, double high, double feetX, double feetY, int depth)
    {
        var place = BattlePlaces.Of(side, index, count, width, height);
        double[] expected = [left, top, wide, high, feetX, feetY], actual = [place.Left, place.Top, place.Width, place.Height, place.Feet.X, place.Feet.Y];
        Assert.All(expected.Zip(actual), pair => Assert.Equal(pair.First, pair.Second, 0.02));
        Assert.Equal(depth, place.Depth);
    }

    [Fact]
    public void WhatTheArmourGatheredStandsOnTheCardAndTwoWeaponsInTheBar()
    {
        using var s = new BattleScenes();
        var hero = s.Hero(level: 40);
        s.Open(hero with { Gear = hero.GearOrEmpty with { Items = [Dagger, Dagger, Seventh], Equipment = new() { PrimaryHand = Dagger, OffHand = Dagger, Armor = Seventh } } });
        s.Fight([Enemy(1, "Bandit", strength: 90)], draw: 0.01);
        Assert.Empty(s.Battle.GatheredBy(s.Battle.Find("player")!));
        s.Theirs();
        s.Wait();
        s.Wait();
        var gathered = Assert.Single(s.Battle.GatheredBy(s.Battle.Find("player")!));
        Assert.Equal(new Gathered("Flawless Seventh Cycle", 2, 7, 20), gathered);
        Assert.Equal("Flawless Seventh Cycle · 2/7 charges · +20% next damage", s.Text("#combat-player .combat-buffs"));
        Assert.Matches("^(.+ Dagger) \\+ \\1 \\(off-hand\\)$", s.Text("#combat-equipped-weapon"));
    }

    /// <summary>What a class forbids says so on the button and in the pickers (step A8's refusal; the same words for whoever has the turn).</summary>
    [Fact]
    public void WhatAClassForbidsSaysSo()
    {
        var kit = new ClassKit
        {
            Passives = [new() { Id = "pacifist", Name = "Pacifist", Effects = [new() { Effect = new ActionRestriction { AllowedActions = [ActionRestriction.Guard, ActionRestriction.Item] } }] }],
        };
        using var s = new BattleScenes();
        s.Open(s.Hero());
        // The bandit is of Level 10.
        var rules = new BattleRules(s.Rules.Items, s.Rules.Sheets) { Classes = sheet => sheet.Level == 30 ? kit : ClassKit.None };
        s.Session.EnterBattle(new Battle(rules, [s.You, Enemy(1, "Bandit")], () => 0.5));
        s.H.Frame();
        Assert.True(s.Battle.Current!.IsHero);
        const string Forbidden = "A class or a skill forbids it";
        Assert.Equal([Forbidden, null, Forbidden, Forbidden, Forbidden, null], new[] { "attack", "guard", "evade", "meditate", "run", "end" }.Select(action => s.Action(action).GetAttribute("title")));
    }

    [Theory]
    // One that ends with the bearer's tenth turn: during its eighth three are left (8, 9, 10), after it two.
    [InlineData(10, 8, true, 3)]
    [InlineData(10, 8, false, 2)]
    [InlineData(10, 10, true, 1)]
    [InlineData(10, 10, false, null)]
    [InlineData(null, 3, true, null)]
    public void AnEffectsTurnsAreItsBearersWholeOnes(int? ends, int turns, bool acting, int? left)
    {
        using var s = new BattleScenes();
        var bearer = Enemy(1, "Bandit");
        s.Open(s.Hero());
        s.Fight([bearer]);
        while (bearer.Turns < turns)
            s.Battle.EndTurn();
        var effect = new TimedEffect("weak", "Weak", new BattleEffect.DamagePercent(-20)) { Ends = ends is { } end ? end + 1 : null };
        Assert.Equal(left, BattleTexts.TurnsLeft(effect, bearer, acting));
    }
}
