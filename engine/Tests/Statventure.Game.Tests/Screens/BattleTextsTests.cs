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

    static ClassPassive Forbids(string name, params string[] allowed) =>
        new() { Id = $"test:{name}", Name = name, Effects = [new() { Effect = new ActionRestriction { AllowedActions = allowed } }] };

    /// <summary>
    /// What a class or a skill forbids says which of them does, on the button (GM5-74), the first of several that forbid that very
    /// action; one without a name is told in general.
    /// </summary>
    [Fact]
    public void WhatAClassForbidsSaysSo()
    {
        var kit = new ClassKit
        {
            Passives =
            [
                Forbids("Pacifist", ActionRestriction.Attack, ActionRestriction.Guard, ActionRestriction.Item, ActionRestriction.Run),
                Forbids("Berserker", ActionRestriction.Guard, ActionRestriction.Item, ActionRestriction.Run),
                Forbids("", ActionRestriction.Attack, ActionRestriction.Guard, ActionRestriction.Meditate),
            ],
        };
        using var s = new BattleScenes();
        s.Open(s.Hero());
        // The bandit is of Level 10.
        var rules = new BattleRules(s.Rules.Items, s.Rules.Sheets) { Classes = sheet => sheet.Level == 30 ? kit : ClassKit.None };
        s.Session.EnterBattle(new Battle(rules, [s.You, Enemy(1, "Bandit")], () => 0.5));
        s.H.Frame();
        Assert.True(s.Battle.Current!.IsHero);
        const string Nameless = "A class or a skill forbids it";
        Assert.Equal(["Berserker forbids it", null, "Pacifist forbids it", "Pacifist forbids it", Nameless, null], new[] { "attack", "guard", "evade", "meditate", "run", "end" }.Select(action => s.Action(action).GetAttribute("title")));
        // An item in the picker says it the same way.
        Assert.Equal(Nameless, BattleTexts.Use(new Data.Items.ItemConsumable(), Refusal.Forbidden, s.Battle, s.Battle.Current));
    }

    /// <summary>Images say how many there still are, before their turns (Ice Mirror, GM7 step A11).</summary>
    [Theory]
    [InlineData(2, 3, "Ice Mirror · 2 images · 3 turns")]
    [InlineData(1, 1, "Ice Mirror · 1 image · 1 turn")]
    [InlineData(1, null, "Ice Mirror · 1 image")]
    public void ImagesSayHowManyThereAre(int images, int? turns, string named)
    {
        var hero = ElementScenes.Hero();
        Assert.Equal(named, BattleTexts.Effect(new("spell:x", "Ice Mirror", new BattleEffect.Images(50, images)) { Ends = hero.Turns + turns }, hero, acting: true));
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

    /// <summary>A charge on a weapon says how many attacks it still has, and the turns it has besides, if it has any (GM7 step A10).</summary>
    [Theory]
    [InlineData(3, null, "Arcane Infusion · 3 attacks")]
    [InlineData(1, null, "Arcane Infusion · 1 attack")]
    [InlineData(null, 2, "Arcane Infusion · 2 turns")]
    [InlineData(2, 1, "Arcane Infusion · 2 attacks · 1 turn")]
    public void AChargeSaysItsAttacks(int? attacks, int? turns, string named)
    {
        var hero = ElementScenes.Hero();
        Assert.Equal(named, BattleTexts.Effect(new("spell:x", "Arcane Infusion", new BattleEffect.Charge(new(), new("basic", 10, 5, 0)) { Left = attacks }) { Ends = hero.Turns + turns }, hero, acting: true));
    }

    /// <summary>All that a spell gave whom it called is one of the six icons, with the spell's name once, so that it hides nothing that comes later (GM7 step A14).</summary>
    [Fact]
    public void WhatASpellGaveWhomItCalledIsOneIcon()
    {
        var beast = ElementScenes.Hero();
        TimedEffect Of(string key, string name, int i) => new(key, name, new BattleEffect.DamagePercent(i + 1));
        beast.Effects = [.. Enumerable.Range(0, 7).Select(i => Of($"{Battle.OfSummon}giant", "Summon - Giant", i)), Of("spell:war-cry", "War Cry", 7), Of("spell:war-cry", "War Cry", 8)];
        Assert.Equal(["Summon - Giant", "War Cry", "War Cry"], System.Text.RegularExpressions.Regex.Matches(BattleMarkup.Statuses(beast, acting: true), "title=\"([^\"]*)\"").Select(found => found.Groups[1].Value));
    }
}
