using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Saves;
using Statventure.Game.Session;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Storage;
using Statventure.Tests.Infrastructure;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The battle the open character is in (GM5 step C2): who may enter, what is saved and when, what ends it, and what becomes of the one a
/// save has (GM5-2, GM6-202). That its page is there again as it was is <see cref="BattleReopenTests"/>'.
/// </summary>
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
        // (Opened again, the character is back in it.)
        s.Session.Open(slot);
        Assert.Equal(page.Target, s.Session.BattlePage.Target);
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
        // Not twice.
        s.Session.LeaveBattle(hero => hero with { Hp = 2 });
        Assert.Equal((1, 3), (saves, s.Saved.Hp));
        // Where nothing is taken the end is saved.
        s.Session.EnterBattle(Battle(s));
        saves = 0;
        s.Session.LeaveBattle();
        Assert.Equal((1, null), (saves, InTheFile(s).Battle));
    }

    // ---------- The battle in the save (GM6-202) ----------

    static SaveGame InTheFile(BattleScenes s) => s.H.Storage.Saves.Load<SaveGame>(s.Session.CurrentSlot!).Value!;

    /// <summary>The character's file written by hand, and opened.</summary>
    static IReadOnlyList<string> OpenFile(BattleScenes s, Func<SaveGame, SaveGame> how)
    {
        var (slot, save) = (s.Session.CurrentSlot!, how(InTheFile(s)));
        s.Session.Leave();
        s.H.Storage.Saves.Save(slot, save);
        return GameTesting.CaptureLog(() =>
        {
            Assert.True(s.Session.Open(slot).Opened);
            s.H.Frame();
        });
    }

    /// <summary>Everything that happens in a battle is in the file with the hero, in one save, as soon as it has happened: a game that is gone the next moment loses nothing.</summary>
    [Fact]
    public void EveryActionIsInTheFileAsItIsDone()
    {
        using var s = Opened();
        var (saves, actions) = (0, 0);
        s.Session.Saved += () =>
        {
            saves++;
            var save = s.Session.Current!;
            Assert.Equal(save, InTheFile(s));
            // (The battle's end is the last of them.)
            if (s.Session.Battle is not { } battle)
                return;
            Assert.Equal(battle.Find("player")!.Sheet.Hp, save.Hero.Hp);
            Assert.Null(BattleWhole.Difference(battle.ToState(["player"], s.Session.BattlePage), save.Battle));
        };
        s.Screen.Happened += (_, _) => actions++;
        s.Fight([Enemy(1, "Bandit", strength: 60), Enemy(2, "Wolf", strength: 60)], draw: 0.3);
        for (var i = 0; i < 300 && s.Battle.Outcome is null; i++)
            if (s.Battle.Current!.IsHero)
                s.Press(s.Action(s.Battle.ActionPoints > 1 ? "attack" : "end"));
            else
                s.Wait();
        Assert.NotNull(s.Battle.Outcome);
        Assert.InRange(actions, 6, 300);
        Assert.Equal(actions, saves);
        Assert.Equal(s.Battle.Outcome, InTheFile(s).Battle!.Outcome);
    }

    /// <summary>What nothing happened with, a target chosen, is saved as the character is left, and in a character file.</summary>
    [Fact]
    public void TheTargetChosenLastIsSavedAsTheCharacterIsLeft()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit"), Enemy(2, "Wolf")]);
        s.Until("player");
        var target = s.Screen.Page.Target == "enemy-1" ? "enemy-2" : "enemy-1";
        s.Press(s.Actor(target));
        Assert.NotEqual(target, InTheFile(s).Battle!.Page.Target);
        Assert.True(s.Session.Export(s.H.Scratch["alrik.json"]));
        Assert.Equal(target, CharacterFile.Import<SaveGame>(s.H.Scratch["alrik.json"]).Battle!.Page.Target);
        var slot = s.Session.CurrentSlot!;
        // The open character opened once more, as it is.
        Assert.True(s.Session.Open(slot).Opened);
        Assert.Equal(target, s.Session.BattlePage.Target);
        s.Session.Leave();
        Assert.Equal(target, s.H.Storage.Saves.Load<SaveGame>(slot).Value!.Battle!.Page.Target);
        s.Session.Open(slot);
        s.H.Frame();
        Assert.Equal(target, s.Screen.Page.Target);
    }

    /// <summary>Once a battle is over the sheet can be changed while its result still waits: what was done there stays, and the result too.</summary>
    [Fact]
    public void WhatIsDoneWithTheSheetAfterABattleStays()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")], draw: 0.01);
        s.Until("player");
        s.Press(s.Action("run"));
        Assert.Equal(BattleOutcome.Escaped, s.Battle.Outcome);
        s.Session.Change(save => save with { Hero = save.Hero with { FreePoints = 7, Purse = new() { Gold = 3 } } });
        var hero = s.Saved;
        Assert.True(s.Session.Export(s.H.Scratch["alrik.json"]));
        Assert.Equal(hero, CharacterFile.Import<SaveGame>(s.H.Scratch["alrik.json"]).Hero);
        var slot = s.Session.CurrentSlot!;
        s.Session.Leave();
        s.Session.Open(slot);
        s.H.Frame();
        Assert.Equal((hero, BattleOutcome.Escaped), (s.Saved, s.Battle.Outcome));
        Assert.Equal(hero, s.Battle.Find("player")!.Sheet);
        s.Session.LeaveBattle();
        Assert.Equal(hero, s.Saved);
    }

    /// <summary>The spoils are offered until they are answered, and given once: the file never has them taken and still to be taken.</summary>
    [Fact]
    public void TheSpoilsAreTakenInOneSaveWithTheBattlesEnd()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit", pack: [Viper])], draw: 0.01);
        s.Until("player");
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 1 };
        s.Press(s.Action("attack"));
        int Vipers(SaveGame save) => save.Hero.GearOrEmpty.Items.Count(item => item == Viper);
        Assert.Equal((0, 1), (Vipers(InTheFile(s)), InTheFile(s).Battle!.Spoils.Loot.Count(loot => loot.Item == Viper)));
        var seen = new List<(int, bool)>();
        s.Session.Saved += () => seen.Add((Vipers(InTheFile(s)), InTheFile(s).Battle is null));
        s.Press("#combat-loot-keep");
        Assert.Equal([(1, true)], seen);
        var slot = s.Session.CurrentSlot!;
        s.Session.Leave();
        s.Session.Open(slot);
        s.H.Frame();
        Assert.Equal((1, null, false), (Vipers(s.Session.Current!), s.Session.Battle, s.Screen.Showing));
    }

    /// <summary>What of a battle can't go on is dropped as the character is opened, with a line in the log, and everything else stays: the hero as the last action left them, held to their sheet again.</summary>
    [Fact]
    public void ABattleThatCantGoOnIsDroppedAndNothingElse()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        Assert.Contains("Info [Battle] Ser Alrik is back in the battle", OpenFile(s, save => save));
        Assert.NotNull(s.Session.Battle);
        var before = InTheFile(s);
        FighterState[] fighters = [.. before.Battle!.Fighters];
        var others = new Dictionary<string, BattleState>
        {
            ["nobody to fight"] = before.Battle with { Fighters = [fighters[0]] },
            ["nobody's turn"] = before.Battle with { Current = "somebody" },
            ["no hero"] = before.Battle with { Fighters = [fighters[0] with { Id = "somebody", Sheet = before.Hero }, fighters[1]], Current = "somebody" },
            ["the hero an enemy"] = before.Battle with { Fighters = [fighters[0] with { Side = BattleSide.Enemies }, fighters[1] with { Side = BattleSide.Party }] },
            ["the hero called by another"] = before.Battle with { Fighters = [fighters[0] with { SummonedBy = "ally" }, fighters[1], fighters[1] with { Id = "ally", Side = BattleSide.Party }] },
        };
        foreach (var (what, battle) in others)
        {
            var log = OpenFile(s, _ => before with { Battle = battle, Hero = before.Hero with { Mana = 99_999 } });
            Assert.True(log.Contains("Info [Session] ser-alrik: the battle can't go on, it is dropped"), what);
            Assert.Contains("Info [Session] ser-alrik: HP or Mana above the sheet's maximum held to it as the old game did", log);
            Assert.DoesNotContain(log, line => line.Contains("is back in the battle", StringComparison.Ordinal) || line.Contains("numbers out of range", StringComparison.Ordinal));
            Assert.Equal((what, null, false), (what, s.Session.Battle, s.Screen.Showing));
            Assert.Equal(before with { Battle = null, Hero = before.Hero with { Mana = s.Saved.Mana } }, s.Session.Current);
            Assert.InRange(s.Saved.Mana, 1, 9_999);
        }
        // The file has it until the next save, so that a look costs nothing.
        Assert.NotNull(InTheFile(s).Battle);
        s.Session.Change(save => save with { Name = "Ser Alrik II" });
        Assert.Null(InTheFile(s).Battle);
    }

    /// <summary>A battle with something wrong goes on put right, with a line in the log; one that is sound has none, and its hero keeps what the battle lets them have.</summary>
    [Fact]
    public void ABrokenBattleGoesOnPutRight()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        // (A battle's maximum can be above the sheet's: an envious demon's, a class's.)
        var you = s.Battle.Find("player")!;
        you.Sheet = you.Sheet with { Hp = 1 };
        s.Session.SaveBattle();
        var sound = InTheFile(s);
        var more = sound with
        {
            Hero = sound.Hero with { Hp = (int)you.MaxHp!.Value + 50 }, Battle = sound.Battle! with { Fighters = [sound.Battle.Fighters[0] with { MaxHp = you.MaxHp.Value + 50 }, sound.Battle.Fighters[1]] },
        };
        var log = OpenFile(s, _ => more);
        Assert.Equal(more, s.Session.Current);
        Assert.Equal(you.MaxHp.Value + 50, s.Battle.Find("player")!.Sheet.Hp);
        Assert.DoesNotContain(log, line => line.Contains("corrected", StringComparison.Ordinal) || line.Contains("held to it", StringComparison.Ordinal) || line.Contains("dropped", StringComparison.Ordinal));
        log = OpenFile(s, _ => sound with { Battle = sound.Battle! with { ActionPoints = -5, Page = sound.Battle.Page with { Target = "nobody" } } });
        Assert.Contains("Info [Session] ser-alrik: the battle corrected as the old game did", log);
        Assert.Equal(0, s.Battle.ActionPoints);
        Assert.Null(s.Session.Current!.Battle!.Fighters[0].Sheet);
        Assert.Equal(sound.Hero, s.Saved);
    }

    /// <summary>A character file is opened whatever its battle names: a spell that waits may speak of a status whose mod is gone, and does nothing then.</summary>
    [Fact]
    public void ACharacterFileOpensWithABattleThatNamesWhatIsGone()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        var file = s.H.Scratch["alrik.json"];
        var save = InTheFile(s) with { Look = LookData.Read(s.H.Document.Files).Presets["human-male-1"].Look };
        var waits = new TimedEffect("spell-0", "Hex", new BattleEffect.Trigger(new() { To = SpellPart.Self, At = SpellPart.Trigger.Struck, Turns = 2, Then = [CastScenes.Puts(SpellPart.Other, "a-mods-hex")] }, new("fire", 10, 5, 0))) { Ends = 9 };
        var battle = save.Battle! with { Fighters = [save.Battle.Fighters[0] with { Effects = [waits] }, save.Battle.Fighters[1]] };
        CharacterFile.Export(file, save with { Battle = battle });
        Assert.Equal(new ImportResult("ser-alrik-2", null), s.Session.Import(file));
        s.H.Frame();
        Assert.Equal(battle, InTheFile(s).Battle);
        Assert.Equal((true, true), (s.Screen.Showing, s.Battle.Find("player")!.Effects is [{ Effect: BattleEffect.Trigger }]));
        // The look names it too, and is looked at with the data as ever.
        CharacterFile.Export(file, save with { Look = save.Look! with { Body = "a-mods-body" } });
        Assert.Contains("a-mods-body", s.Session.Import(file).Problem);
    }

    /// <summary>
    /// A battle that has become one no save takes (data nobody checked: a weapon held that isn't carried) is fought all the same: every action saves
    /// the hero, the log says what is missing, and no older state of the battle stays beside them.
    /// </summary>
    [Fact]
    public void ABattleNoSaveTakesIsFoughtAndTheHeroSaved()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        Assert.NotNull(InTheFile(s).Battle);
        var (you, bandit) = (s.Battle.Find("player")!, s.Battle.Find("enemy-1")!);
        (you.Sheet, bandit.Sheet) = (you.Sheet with { Hp = 77 }, bandit.Sheet with { Gear = new() { Equipment = new() { PrimaryHand = Sword } } });
        var log = GameTesting.CaptureLog(() => s.Press(s.Action("guard")));
        Assert.Contains(log, line => line.StartsWith("Warning [Session] the battle can't be saved: ", StringComparison.Ordinal) && line.Contains(Sword, StringComparison.Ordinal));
        Assert.Equal((77, null), (InTheFile(s).Hero.Hp, InTheFile(s).Battle));
        Assert.NotNull(s.Session.Battle);
        Assert.True(s.Session.Export(s.H.Scratch["alrik.json"]));
        Assert.Equal(InTheFile(s), CharacterFile.Import<SaveGame>(s.H.Scratch["alrik.json"]));
        var slot = s.Session.CurrentSlot!;
        s.Session.Leave();
        Assert.True(s.Session.Open(slot).Opened);
        Assert.Equal((77, null), (s.Saved.Hp, s.Session.Battle));
    }

    /// <summary>One who has no world yet, for its data couldn't be read, gets one and keeps the battle and the towns.</summary>
    [Fact]
    public void AWorldMadeLaterCostsNeitherBattleNorTowns()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        // (The scenes' data has no world.)
        var save = InTheFile(s) with { Towns = new() { ItemsSold = 3 } };
        Assert.Null(save.World);
        s.H.Storage.Saves.Save("bram", save);
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Pack(Path.Combine(TestPaths.Packs, "world.pak"))]);
        var session = new GameSession(s.H.Storage, s.H.Settings, data);
        Assert.True(session.Open("bram").Opened);
        Assert.NotNull(session.Current!.World);
        Assert.Equal(save with { World = session.Current.World }, session.Current);
        Assert.Equal(session.Current, s.H.Storage.Saves.Load<SaveGame>("bram").Value);
    }

    /// <summary>A hero without a look, as only a file written by hand has one in a battle, is finished first: the battle waits for the next opening.</summary>
    [Fact]
    public void ABattleWaitsForAHeroWhoIsntFinished()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        var sound = InTheFile(s);
        OpenFile(s, _ => sound with { Look = null });
        Assert.Contains("open-races", s.S.Ran);
        Assert.Equal((null, false), (s.Session.Battle, s.Screen.Showing));
        s.Session.Change(save => save with { Look = sound.Look });
        OpenFile(s, save => save);
        Assert.Equal(sound, s.Session.Current);
        Assert.True(s.Screen.Showing);
    }

    /// <summary>
    /// One start with data that can't be read costs no battle: the character opens without it, whatever is done with them keeps it in the
    /// file, and with the data right again they are in it.
    /// </summary>
    [Fact]
    public void ABattleWaitsWhereTheDataCantBeRead()
    {
        using var s = new BattleScenes();
        s.Open(s.Hero([Health]));
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        var slot = s.Session.CurrentSlot!;
        s.Session.Leave();
        var was = s.H.Storage.Saves.Load<SaveGame>(slot).Value!;
        foreach (var broken in new[] { false, true })
        {
            // The game's data with a race that is none, or no data at all.
            using var folder = new ScratchFolder();
            Directory.CreateDirectory(folder["data/races"]);
            File.WriteAllText(folder["data/races/human.json"], RecordSerializer.ToJson(WorldDataTests.Committed.Seasons["spring"]));
            using var data = broken ? new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(folder.Root)]) : null;
            var session = new GameSession(s.H.Storage, s.H.Settings, data);
            var log = GameTesting.CaptureLog(() => Assert.True(session.Open(slot).Opened));
            Assert.Equal(broken, log.Any(line => line.Contains("the races can't be read", StringComparison.Ordinal)));
            Assert.DoesNotContain(log, line => line.Contains("dropped", StringComparison.Ordinal));
            Assert.Null(session.Battle);
            Assert.NotNull(session.Current!.Battle);
            session.Change(save => save with { Hero = save.Hero with { Purse = new() { Gold = broken ? 2 : 1 } } });
            session.Leave();
            Assert.Equal(was.Battle, s.H.Storage.Saves.Load<SaveGame>(slot).Value!.Battle);
        }
        s.Session.Open(slot);
        s.H.Frame();
        Assert.True(s.Screen.Showing);
        Assert.Equal(was with { Hero = was.Hero with { Purse = new() { Gold = 2 } } }, s.Session.Current);
    }

    /// <summary>The battle's page leaves it waiting too: no page shows, and the field isn't cleared.</summary>
    [Fact]
    public void ThePageDoesntDropABattleItHasNoRulesFor()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        var save = InTheFile(s);
        using var plain = new ScreensHarness();
        var screen = new Screens.Battle.BattleScreen();
        screen.Attach(plain.Parts);
        plain.H.Storage.Saves.Save("ser-alrik", save);
        Assert.True(plain.Session.Open("ser-alrik").Opened);
        plain.H.Frame();
        Assert.Equal((false, null), (screen.Showing, plain.Session.Battle));
        Assert.Equal(save, plain.Session.Current);
    }

    /// <summary>Should the page find no going on with a battle the session let through, it is taken out of the save: the next start doesn't try it again.</summary>
    [Fact]
    public void ABattleThePageCantOpenIsClearedFromTheSave()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        var save = InTheFile(s);
        // (Broken behind the session's back, before the page looks.)
        using var h = new GameUiHarness();
        using var other = new ScreensHarness(h, data: true, before: session => session.Opened += () =>
            session.Change(one => one with { Battle = one.Battle! with { Fighters = [one.Battle.Fighters[0]] } }));
        var screen = new Screens.Battle.BattleScreen();
        screen.Attach(other.Parts);
        other.H.Storage.Saves.Save("ser-alrik", save);
        Assert.Contains("Info [Battle] Ser Alrik's battle can't go on: it is dropped", GameTesting.CaptureLog(() => Assert.True(other.Session.Open("ser-alrik").Opened)));
        Assert.Equal((false, null), (screen.Showing, other.Session.Battle));
        Assert.Equal(save with { Battle = null }, other.H.Storage.Saves.Load<SaveGame>("ser-alrik").Value);
    }

    /// <summary>A battle the record's checks refuse could never be saved again, nor anything else of the character with it: it goes, where there are no rules to put it right too.</summary>
    [Fact]
    public void ABattleNoSaveCouldHoldGoesWithoutRulesToo()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        var save = InTheFile(s);
        var (you, bandit) = (save.Battle!.Fighters[0], save.Battle.Fighters[1]);
        s.H.Storage.Saves.Save("bram", save with { Battle = save.Battle with { Fighters = [you, bandit with { Sheet = bandit.Sheet! with { Gear = new() { Equipment = new() { PrimaryHand = Sword } } } }] } });
        s.H.Storage.Saves.Save("wren", save);
        var session = new GameSession(s.H.Storage, s.H.Settings);
        Assert.Contains("Info [Session] bram: the battle can't go on, it is dropped", GameTesting.CaptureLog(() => Assert.True(session.Open("bram").Opened)));
        Assert.Equal(save with { Battle = null }, session.Current);
        session.Change(one => one with { Name = "Bram" });
        Assert.DoesNotContain(GameTesting.CaptureLog(() => session.Open("wren")), line => line.Contains("dropped", StringComparison.Ordinal));
        // What its page can't open again is cleared by hand.
        var saves = 0;
        session.Saved += () => saves++;
        session.LeaveBattle();
        session.LeaveBattle();
        Assert.Equal((1, null), (saves, session.Current!.Battle));
        Assert.Equal(session.Current, s.H.Storage.Saves.Load<SaveGame>("wren").Value);
    }
}
