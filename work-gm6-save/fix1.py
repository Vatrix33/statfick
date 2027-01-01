T="/tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine/"
def r(f,old,new,n=1):
    s=open(T+f).read(); assert s.count(old)==n,(f,s.count(old),old); open(T+f,"w").write(s.replace(old,new))
G="Game/Statventure.Game/"; X="Tests/Statventure.Game.Tests/"
r(G+"Screens/Shops/TownShops.cs","""            State = save.Towns ?? new();
            if (save.World is { } world)
                _minutes = world.Minute;
""","""            State = save.Towns ?? new();
            // (Not the last one's: who has no world sets out.)
            _minutes = save.World?.Minute ?? FirstMinute;
""")
r(G+"Session/GameSession.Battle.cs","""    SaveGame WithBattle(SaveGame save) => Battle is { } battle ? save with { Battle = battle.ToState([HeroInBattle], BattlePage) } : save;
""","""    SaveGame WithBattle(SaveGame save)
    {
        if (Battle is not { } battle)
            return save;
        var state = battle.ToState([HeroInBattle], BattlePage);
        // What no save takes (data nobody checked can have brought it in) is fought to its end and not saved: the hero is.
        if (RecordChecks.Check(state) is [var problem, ..])
        {
            Log.Warning("Session", $"the battle can't be saved: {problem}");
            return save with { Battle = null };
        }
        return save with { Battle = state };
    }
""")
r(G+"Session/GameSession.cs","""        save = Corrected(file, save);
        if (RecordChecks.Check(save, _data, _data is null ? null : new DataKinds(_data)) is [var problem, ..])
""","""        save = Corrected(file, save);
        // (The battle's checks are made already. What it names and the data doesn't know does nothing in it: no reason to refuse the character.)
        if (RecordChecks.Check(save with { Battle = null }, _data, _data is null ? null : new DataKinds(_data)) is [var problem, ..])
""")
r(X+"Shops/TownShopsTests.cs","""        Assert.Equal(StockRules.Window(5_000.5), InTheFile(w).Towns!.Stocks.Settlements["alderkeep"].Window);
    }
""","""        Assert.Equal(StockRules.Window(5_000.5), InTheFile(w).Towns!.Stocks.Settlements["alderkeep"].Window);
        // One without a world has a new hero's hour, not the last one's.
        SheetHeroes.OpenNew(w.S);
        Assert.Equal((null, TownShops.FirstMinute), (w.S.Session.Current!.World, w.Towns.Minutes));
    }
""")
r(X+"Session/GameSessionBattleTests.cs","""    /// <summary>A hero without a look, as only a file""","""    /// <summary>A character file is opened whatever its battle names: a spell that waits may speak of a status whose mod is gone, and does nothing then.</summary>
    [Fact]
    public void ACharacterFileOpensWithABattleThatNamesWhatIsGone()
    {
        using var s = Opened();
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        var (save, file) = (InTheFile(s), s.H.Scratch["alrik.json"]);
        var waits = new TimedEffect("spell-0", "Hex", new BattleEffect.Trigger(new() { To = SpellPart.Self, At = SpellPart.Trigger.Struck, Turns = 2, Then = [CastScenes.Puts(SpellPart.Other, "a-mods-hex")] }, new("fire", 10, 5, 0))) { Ends = 9 };
        var battle = save.Battle! with { Fighters = [save.Battle.Fighters[0] with { Effects = [waits] }, save.Battle.Fighters[1]] };
        CharacterFile.Export(file, save with { Battle = battle });
        Assert.Equal(new ImportResult("ser-alrik-2", null), s.Session.Import(file));
        s.H.Frame();
        Assert.Equal(battle, InTheFile(s).Battle);
        Assert.Equal((true, true), (s.Screen.Showing, s.Battle.Find("player")!.Effects is [{ Effect: BattleEffect.Trigger }]));
        // The look names it too, and is looked at with the data as ever.
        CharacterFile.Export(file, save with { Look = save.Look! with { Body = "a-mods-body" } });
        Assert.StartsWith($"{GameSession.NotACharacterSave}: ", s.Session.Import(file).Problem);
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

    /// <summary>A hero without a look, as only a file""")
r(X+"Session/GameSessionBattleTests.cs","using Statventure.Game.Data.Battles;\n","using Statventure.Game.Data.Battles;\nusing Statventure.Game.Data.Magic;\n")
