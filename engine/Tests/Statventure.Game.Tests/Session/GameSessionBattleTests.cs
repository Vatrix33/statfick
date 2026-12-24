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
        hero.Sheet = hero.Sheet with { Hp = 7, Gear = hero.Sheet.GearOrEmpty with { Items = [Sword, Plate] } };
        s.Session.SaveBattle();
        Assert.Equal(7, s.Saved.Hp);
        Assert.Equal([Sword, Plate], s.Saved.GearOrEmpty.Items);
        Assert.Equal([Health], s.Saved.GearOrEmpty.Favourites);
    }
}
