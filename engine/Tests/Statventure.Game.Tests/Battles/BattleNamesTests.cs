using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>Who is called what in a battle (GM5-133): everybody of one name has a number, in the order they came. What the screen makes of it: BattleScreenTests.</summary>
public class BattleNamesTests
{
    const string Wolf = "Grey Wolf";

    static Fighter Called(string id, string name, BattleSide side = BattleSide.Enemies, string? summonedBy = null, FighterTraits? traits = null, string? artifact = null)
    {
        var made = One(id, side, 20, worn: new() { PrimaryHand = Sword, Artifact1 = artifact }, summonedBy: summonedBy, traits: traits);
        return new(id, name, side, made.Sheet) { Traits = made.Traits, SummonedBy = summonedBy };
    }

    static string[] Names(Battle battle) => [.. battle.Fighters.Select(fighter => fighter.Name)];

    static string[] Names(params Fighter[] fighters) => Names(new Battle(Rules, fighters));

    // A skill of the hero's calls the creature of a name; nothing is known of it but that.
    static readonly ClassSkill Calls = Does(Self(new SummonCreature { Creature = "wolf-level-5" }));

    static ClassTable Table(params Fighter[] fighters)
    {
        var table = new ClassTable(RulesWith(null, new Creature("wolf-level-5", Wolf, One("wolf", BattleSide.Party, 1).Sheet, FighterTraits.None)), fighters);
        table.Begin();
        return table;
    }

    [Fact]
    public void EverybodyOfOneNameHasANumber()
    {
        // Alone, a name has none; what is only alike is another name.
        Assert.Equal(["hero", "Bandit", "Sparkling Bandit", "Bandit Archer"], Names(Hero(), Called("a", "Bandit"), Called("b", "Sparkling Bandit"), Called("c", "Bandit Archer")));
        // In the order they came, whoever stands between them.
        Assert.Equal(["hero", "Bandit 1", "Grey Wolf 1", "Bandit 2", "Goblin", "Grey Wolf 2", "Bandit 3"],
            Names(Hero(), Called("a", "Bandit"), Called("b", Wolf), Called("c", "Bandit"), Called("d", "Goblin"), Called("e", Wolf), Called("f", "Bandit")));
        // Both sides count together.
        Assert.Equal(["hero", "Grey Wolf 1", "Grey Wolf 2"], Names(Hero(), Called("a", Wolf, BattleSide.Party, "hero"), Called("b", Wolf)));
        // What the name is without it, and the number, for whoever wants one of them.
        var (one, two) = (Called("a", Wolf), Called("b", Wolf));
        Assert.Equal((Wolf, Wolf, null), (one.Name, one.PlainName, one.Number));
        _ = new Battle(Rules, [Hero(), one, two]);
        Assert.Equal((Wolf, 1, Wolf, 2), (one.PlainName, one.Number, two.PlainName, two.Number));
        // In another battle it counts anew.
        _ = new Battle(Rules, [Hero(), two]);
        Assert.Equal((Wolf, null), (two.Name, two.Number));
    }

    [Fact]
    public void AHeroesNameIsThePlayers()
    {
        // Two companions of one name, and one like an enemy's: they keep it, and give nobody a number.
        Assert.Equal(["hero", "Bandit", "Bandit", "Bandit"], Names(Hero(), Called("a", "Bandit", BattleSide.Party), Called("b", "Bandit", BattleSide.Party), Called("c", "Bandit")));
        Assert.Equal(["Bandit 1", "Bandit", "Bandit 2", "Bandit"], Names(Called("a", "Bandit"), Called("b", "Bandit", BattleSide.Party), Called("c", "Bandit"), Called("d", "Bandit", BattleSide.Party)));
    }

    [Fact]
    public void WhoeverWasAloneHasANumberOnceASecondComes()
    {
        var table = Table(Hero(Skills(Calls)), Called("a", Wolf));
        Assert.Equal(["hero", "Grey Wolf"], Names(table.Battle));
        table.Use();
        Assert.Equal(["hero", "Grey Wolf 1", "Grey Wolf 2"], Names(table.Battle));
        table.Use();
        Assert.Equal(["hero", "Grey Wolf 1", "Grey Wolf 2", "Grey Wolf 3"], Names(table.Battle));
        // Nobody there: the first that is called has the name alone.
        table = Table(Hero(Skills(Calls)), Called("a", "Bandit"));
        table.Use();
        Assert.Equal(["hero", "Bandit", "Grey Wolf"], Names(table.Battle));
    }

    [Fact]
    public void TheFallenKeepTheirNumbersAndNobodyHasOneAgain()
    {
        var table = Table(Hero(Skills(Calls)), Called("a", Wolf), Called("b", Wolf), Called("c", Wolf));
        Hurt(table.Battle.Find("b")!, 0);
        Hurt(table.Battle.Find("c")!, 0);
        table.Use();
        Assert.Equal(["hero", "Grey Wolf 1", "Grey Wolf 2", "Grey Wolf 3", "Grey Wolf 4"], Names(table.Battle));
        // One alone that fell was the first all the same.
        table = Table(Hero(Skills(Calls)), Called("a", Wolf), Called("b", "Bandit"));
        Hurt(table.Battle.Find("a")!, 0);
        table.Use();
        Assert.Equal(["hero", "Grey Wolf 1", "Bandit", "Grey Wolf 2"], Names(table.Battle));
    }

    [Fact]
    public void WhoeverWentHomeKeepsItsNumberToo()
    {
        var guest = Called("a", Wolf, BattleSide.Party, "hero", traits: new() { StaysTurns = 1 });
        var table = Table(Hero(Skills(Calls)), guest, Foe());
        for (var i = 0; i < 40 && guest.Alive; i++)
            table.UntilTurnOf(table.Battle.Find("hero")!);
        Assert.False(guest.Alive);
        table.Use();
        Assert.Equal(["hero", "Grey Wolf 1", "foe", "Grey Wolf 2"], Names(table.Battle));
    }

    [Fact]
    public void BattleStandardsAreCountedLikeEverybody()
    {
        var table = Table(Hero(Skills(Does(Self(new RaiseStandard())))), Foe());
        table.Use();
        Assert.Equal(["hero", "foe", "Battle Standard"], Names(table.Battle));
        table.Use();
        Assert.Equal(["hero", "foe", "Battle Standard 1", "Battle Standard 2"], Names(table.Battle));
    }

    [Fact]
    public void WhatIsTriedOnACopyNamesNobodyInTheBattle()
    {
        var table = Table(Hero(Skills(Calls)), Called("a", Wolf));
        var copy = table.Battle.Copy();
        copy.UseSkill("test:skill");
        Assert.Equal(["hero", "Grey Wolf 1", "Grey Wolf 2"], Names(copy));
        Assert.Equal(["hero", "Grey Wolf"], Names(table.Battle));
        // A copy has the names of the battle it is of, and counts on from there.
        table.Use();
        copy = table.Battle.Copy();
        copy.UseSkill("test:skill");
        Assert.Equal(["hero", "Grey Wolf 1", "Grey Wolf 2", "Grey Wolf 3"], Names(copy));
        Assert.Equal(["hero", "Grey Wolf 1", "Grey Wolf 2"], Names(table.Battle));
    }

    /// <summary>Whoever leads itself tries its blows on copies, where one may call somebody: nobody has a number before it is struck.</summary>
    [Fact]
    public void WhoeverThinksAboutABlowNamesNobody()
    {
        var titanfall = new Creature("steelguard-golem-level-35", Wolf, One("wolf", BattleSide.Party, 1).Sheet, FighterTraits.None);
        var (hero, foe) = (Called("hero", "You", BattleSide.Party, artifact: "artifact-titanfall-artifact"), Called("foe", Wolf));
        var table = new ClassTable(RulesWith(null, titanfall), hero, foe);
        table.Begin();
        if (table.Battle.Current != foe)
            table.UntilTurnOf(foe);
        Hurt(hero, Math.Floor(hero.MaxHp!.Value / 2) + 1);
        Assert.Contains(table.Battle.WaysOf(trying => trying.Attack(trying.Find("hero")!)), way => Names(way.After) is ["You", "Grey Wolf 1", "Grey Wolf 2"]);
        Assert.NotEmpty(Mind.Choices(table.Battle));
        Assert.Equal(["You", "Grey Wolf"], Names(table.Battle));
        table.Do(battle => battle.Attack(hero), Lands);
        Assert.Equal(["You", "Grey Wolf 1", "Grey Wolf 2"], Names(table.Battle));
    }
}
