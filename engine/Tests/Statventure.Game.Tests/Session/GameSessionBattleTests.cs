using Statventure.Game.Data.Battles;
using Statventure.Game.Session;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>The battle the open character is in (GM5 step C2): who may enter, what is saved, what ends it.</summary>
public class GameSessionBattleTests
{
    static BattleScenes Opened()
    {
        var s = new BattleScenes();
        s.Open(s.Hero([Health]));
        return s;
    }

    static Battle Battle(BattleScenes s, string hero = GameSession.HeroInBattle, BattleSide side = BattleSide.Party) =>
        new(s.Rules, [new Fighter(hero, "You", side, s.Saved), Enemy(1, "Bandit")], () => 0.5);

    [Fact]
    public void OnlyAnOpenCharacterEntersOneBattleWithItsHero()
    {
        using var s = Opened();
        var changes = 0;
        s.Session.BattleChanged += () => changes++;
        Assert.Throws<ArgumentException>(() => s.Session.EnterBattle(Battle(s, "somebody")));
        Assert.Null(s.Session.Battle);
        var battle = Battle(s);
        s.Session.EnterBattle(battle);
        Assert.Same(battle, s.Session.Battle);
        Assert.True(s.Session.InBattle);
        Assert.Throws<InvalidOperationException>(() => s.Session.EnterBattle(Battle(s)));
        Assert.Equal(1, changes);
        s.Session.LeaveBattle();
        s.Session.LeaveBattle();
        Assert.Equal(2, changes);
        Assert.False(s.Session.InBattle);
        s.Session.Leave();
        Assert.Throws<InvalidOperationException>(() => s.Session.EnterBattle(battle));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACharacterClosedOrDeletedIsInNoBattle(bool delete)
    {
        using var s = Opened();
        var slot = s.Session.CurrentSlot!;
        s.Session.EnterBattle(Battle(s));
        // The battle is gone when the listeners hear it.
        Battle? seen = s.Session.Battle;
        s.Session.Closed += () => seen = s.Session.Battle;
        if (delete)
            s.Session.Delete(slot);
        else
            s.Session.Leave();
        Assert.Null(seen);
        Assert.False(s.Session.InBattle);
    }

    [Fact]
    public void TheHeroIsSavedAsTheBattleHasThemWithTheSavesFavourites()
    {
        using var s = Opened();
        s.Session.SaveBattle();
        s.Session.EnterBattle(Battle(s));
        var hero = s.Session.Battle!.Find(GameSession.HeroInBattle)!;
        s.Session.Change(save => save with { Hero = save.Hero with { Gear = save.Hero.GearOrEmpty with { Favourites = [Health] } } });
        hero.Sheet = hero.Sheet with { Hp = 7, Gear = hero.Sheet.GearOrEmpty with { Items = [Sword, Plate, Health] } };
        s.Session.SaveBattle();
        Assert.Equal(7, s.Saved.Hp);
        Assert.Equal([Sword, Plate, Health], s.Saved.GearOrEmpty.Items);
        Assert.Equal([Health], s.Saved.GearOrEmpty.Favourites);
        // The last one drunk, its star goes with it (fault T 12).
        hero.Sheet = hero.Sheet with { Gear = hero.Sheet.GearOrEmpty with { Items = [Sword, Plate] } };
        s.Session.SaveBattle();
        Assert.Empty(s.Saved.GearOrEmpty.Favourites);
    }

    /// <summary>What the battle's page showed goes with the battle, not with the character (step A11).</summary>
    [Fact]
    public void TheBattlesPageIsKeptWithTheBattle()
    {
        using var s = Opened();
        var page = new BattlePage { Target = "enemy-1", EscapeChance = 5, Log = [new(LineKind.Hit, "You hit.")] };
        // Begun, and the hero's turn: the screen has nothing to do with it by itself.
        Battle Begun()
        {
            var battle = Battle(s);
            battle.Start();
            Assert.True(battle.Current!.IsHero);
            return battle;
        }

        s.Session.EnterBattle(Begun(), page);
        Assert.Same(page, s.Session.BattlePage);
        s.Session.SaveBattle();
        Assert.Same(page, s.Session.BattlePage);
        s.Session.SaveBattle(BattlePage.Empty);
        Assert.Same(BattlePage.Empty, s.Session.BattlePage);
        s.Session.SaveBattle(page);
        s.Session.LeaveBattle();
        Assert.Same(BattlePage.Empty, s.Session.BattlePage);
        s.Session.EnterBattle(Begun(), page);
        var slot = s.Session.CurrentSlot!;
        s.Session.Leave();
        Assert.Same(BattlePage.Empty, s.Session.BattlePage);
        s.Session.Open(slot);
        s.Session.EnterBattle(Begun(), page);
        s.Session.Delete(slot);
        Assert.Same(BattlePage.Empty, s.Session.BattlePage);
        // Without a battle there is nothing to keep.
        s.Session.SaveBattle(page);
        Assert.Same(BattlePage.Empty, s.Session.BattlePage);
    }

    [Fact]
    public void WhatTheHeroTakesAlongIsSavedAsTheBattleEnds()
    {
        using var s = Opened();
        s.Session.EnterBattle(Battle(s));
        var (saves, inBattle) = (0, new List<bool>());
        s.Session.Saved += () =>
        {
            saves++;
            inBattle.Add(s.Session.Battle is not null);
        };
        s.Session.LeaveBattle(hero => hero with { Hp = 3 });
        Assert.Equal((1, 3), (saves, s.Saved.Hp));
        Assert.Equal([false], inBattle);
        // Not twice, and nothing to save where nothing is taken.
        s.Session.LeaveBattle(hero => hero with { Hp = 2 });
        Assert.Equal((1, 3), (saves, s.Saved.Hp));
        s.Session.EnterBattle(Battle(s));
        saves = 0;
        s.Session.LeaveBattle();
        Assert.Equal(0, saves);
    }
}
