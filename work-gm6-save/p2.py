def sub(p,*prs):
    s=open(p).read()
    for a,b in prs:
        assert s.count(a)==1,(p,a,s.count(a))
        s=s.replace(a,b)
    open(p,'w').write(s)
T='/tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine/Tests/Statventure.Game.Tests/'
sub(T+'Shops/TownShopsTests.cs',
('''using Statventure.Game.Data.Shops;
''','''using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
'''),
('''using Statventure.Game.Screens.Shops;
''','''using Statventure.Game.Screens.Shops;
using Statventure.UI.Dom;
'''),
('''/// sold, potion brewed and piece reforged counted once, and of the goods only those of now.
''','''/// sold, potion brewed and piece reforged counted once, and of the goods only those of now; and that the save has it (GM6-202), goods too
/// that were only looked at.
'''),
('''        Assert.True(w.Towns.StockUpApothecary());
        Assert.Equal((0, 1), (w.Towns.Stocks.Settlements.Count, w.Towns.Stocks.Apothecaries.Count));
    }
''','''        Assert.True(w.Towns.StockUpApothecary());
        Assert.Equal((0, 1), (w.Towns.Stocks.Settlements.Count, w.Towns.Stocks.Apothecaries.Count));
    }

    // ---------- In the save (GM6-202) ----------

    static SaveGame InTheFile(ShopWindow w) => w.H.Storage.Saves.Load<SaveGame>(w.S.Session.CurrentSlot!).Value!;

    /// <summary>What is saved from now on, in order.</summary>
    static List<SaveGame> Saves(ShopWindow w)
    {
        var saves = new List<SaveGame>();
        w.S.Session.Saved += () => saves.Add(w.S.Session.Current!);
        return saves;
    }

    /// <summary>The character left, and opened from the file.</summary>
    static void Again(ShopWindow w, string? slot = null)
    {
        slot ??= w.S.Session.CurrentSlot!;
        w.S.Session.Leave();
        w.H.Frame();
        Assert.True(w.S.Session.Open(slot).Opened);
        w.H.Frame();
    }

    /// <summary>Goods that were only looked at are on the shelves at the next start too: they are drawn once in their twelve hours (fault T 1).</summary>
    [Fact]
    public void GoodsThatWereOnlyLookedAtAreKept()
    {
        using var w = new ShopWindow();
        var (before, saves) = (w.S.Session.Current!, Saves(w));
        w.Open("blacksmith");
        // Saved as they are laid out, in one save, and nothing else with them.
        Assert.Equal(before with { Towns = w.Towns.State }, Assert.Single(saves));
        Assert.Equal(saves[0], InTheFile(w));
        Assert.NotEmpty(w.Towns.Stocks.Settlements["alderkeep"].Blacksmith);
        var smiths = w.Lines;
        // The tailor's came with them; another look at goods that are there saves nothing.
        w.Open("tailor");
        w.Open("blacksmith");
        Assert.Single(saves);
        w.OpenApothecary();
        Assert.Equal(2, saves.Count);
        var (hers, towns) = (w.Lines, w.Towns.State);

        Again(w);
        Assert.Equal(towns, w.Towns.State);
        Assert.NotSame(towns, w.Towns.State);
        w.Open("blacksmith");
        Assert.Equal(smiths, w.Lines);
        w.OpenApothecary();
        Assert.Equal(hers, w.Lines);
        Assert.Equal(2, saves.Count);
        // Twelve hours on there are others.
        w.Towns.Minutes = 720;
        w.Open("blacksmith");
        Assert.NotEqual(smiths, w.Lines);
        Assert.Equal(w.Towns.State, InTheFile(w).Towns);
    }

    /// <summary>Saving goods that are shown already doesn't write the window anew under the pointer.</summary>
    [Fact]
    public void TheWindowIsntWrittenTwiceForItsGoods()
    {
        using var w = new ShopWindow();
        w.Screen.Open(ShopKind.Blacksmith);
        var row = w.Rows[0];
        Assert.Null(w.S.Session.Current!.Towns);
        w.H.Frame();
        Assert.NotNull(w.S.Session.Current!.Towns);
        Assert.Same(row, w.Rows[0]);
        // Any other change does, and the goods' own no more.
        w.S.Session.Change(save => save with { Hero = save.Hero with { Purse = new() } });
        Assert.NotSame(row, w.Rows[0]);
        w.H.Key("Escape", "Escape");
        w.Apothecary.Open();
        UiElement Potion() => w.Q("#apothecary-stock-list").ElementChildren.First();
        row = Potion();
        w.H.Frame();
        Assert.Same(row, Potion());
        w.S.Session.Change(save => save with { Hero = save.Hero with { Purse = new() { Gold = 9 } } });
        Assert.NotSame(row, Potion());
    }

    /// <summary>What is paid and what is got for it, on the shelf, in the pack, in the recipes and in the counts, is one save: each thing a shop does, and the file as it then is.</summary>
    [Fact]
    public void EverythingAShopDoesIsOneSaveOfTheHeroAndTheTowns()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([.. ShopWindow.Arms, Mint, Berry, Reed], purse: (0, 0, 90)));
        w.Open("blacksmith");
        var (hero, towns, saves) = (w.Now, w.Towns.State, Saves(w));
        void One(string what, Action act)
        {
            saves.Clear();
            act();
            var saved = Assert.Single(saves);
            Assert.True(saved == InTheFile(w) && saved.Towns == w.Towns.State, what);
            Assert.True(saved.Hero != hero && saved.Towns != towns, what);
            (hero, towns) = (saved.Hero, saved.Towns!);
        }

        One("a purchase", () => w.Press("[data-buy-item]"));
        w.Click("#shop-sell-mode");
        One("a sale", () => w.Click($"[data-sell-item=\\"{ShopWindow.Dagger}\\"]"));
        w.Click("#shop-reforge-mode");
        w.Lay(ShopWindow.Bow);
        w.Choose(1, "Damascus Steel", "Dwarven");
        One("a reforge", () => w.Click("#reforge-button"));
        w.OpenApothecary();
        (hero, towns) = (w.Now, w.Towns.State);
        One("her potions", () => w.Press("[data-buy-item]"));
        w.Click("#apothecary-recipes-mode");
        One("a recipe", () => w.Press("[data-learn-recipe]"));
        w.Click("#apothecary-brewing-mode");
        w.Click($"[data-use-recipe=\\"{Health}\\"]");
        One("a potion", () => w.Click(Brew));
        Assert.Equal((1, 1, 1, 1, 1), (towns.ItemsSold, towns.PotionsBrewed, towns.ItemsReforged, towns.BowsReforged, towns.Recipes.Count));
        Assert.Contains(towns.Stocks.Settlements["alderkeep"].Blacksmith, ware => ware.Quantity == 0);

        // All of it there again, and known: the recipe isn't taught twice.
        Again(w);
        Assert.Equal((hero, towns), (w.Now, w.Towns.State));
        w.OpenApothecary("recipes");
        Assert.DoesNotContain(w.Rows, row => row.GetAttribute("data-shop-entry") == towns.Recipes[0] && !row.HasClass("is-sold-out"));
        Assert.True(w.Towns.Look()!.Alchemy.Known(w.Towns.Learned).Contains(towns.Recipes[0]));
    }

    [Fact]
    public void EveryCharacterHasTownsOfTheirOwn()
    {
        using var w = new ShopWindow();
        w.Open("blacksmith");
        var (his, slot) = (w.Towns.State, w.S.Session.CurrentSlot!);
        SheetHeroes.OpenNew(w.S);
        Assert.Equal((new TownState(), null), (w.Towns.State, w.S.Session.Current!.Towns));
        w.Open("blacksmith");
        var hers = w.Towns.State;
        Assert.NotEqual(his, hers);
        Assert.Equal(hers, InTheFile(w).Towns);
        Again(w, slot);
        Assert.Equal(his, w.Towns.State);
        // Goods drawn for one who is left the same moment are nobody else's.
        w.Towns.Minutes = 720;
        w.Screen.Open(ShopKind.Tailor);
        Again(w, "mira-of-the-vale");
        Assert.Equal((hers, hers), (w.Towns.State, InTheFile(w).Towns));
    }

    /// <summary>The shops' hour is the one the character was saved at.</summary>
    [Fact]
    public void TheHourIsTheWorldsAsACharacterIsOpened()
    {
        using var w = new ShopWindow();
        w.S.Session.Change(save => save with { World = new() { Minute = 5_000.5 } });
        Assert.Equal(600, w.Towns.Minutes);
        Again(w);
        Assert.Equal(5_000.5, w.Towns.Minutes);
        w.Open("blacksmith");
        Assert.Equal(StockRules.Window(5_000.5), InTheFile(w).Towns!.Stocks.Settlements["alderkeep"].Window);
    }

    /// <summary>The settlement the hero stands in, for the map's steps: a castle city or not, its region's; none on the road, nor in a keep that lets nobody in but Vampires.</summary>
    [Fact]
    public void ThePlaceIsTheSettlementTheHeroStandsIn()
    {
        var continent = WorldDataTests.Continent;
        var start = WorldState.New(continent, 1);
        ShopPlace? In(string region, string place, params string[] classes)
        {
            var at = continent.Region(region).Record.Places.Single(one => one.Id == place).At;
            return ShopPlace.Of(continent, start.At(continent, continent.Region(region).ToContinent(at)), classes.Length == 0 ? null : classes.ToHashSet());
        }
        Assert.Equal(ShopWindow.Alderkeep, ShopPlace.Of(continent, start));
        Assert.Equal(ShopWindow.Alderkeep, In("alder-vale", "alderkeep"));
        Assert.Equal(ShopWindow.Millhaven, In("alder-vale", "millhaven"));
        Assert.Equal(ShopWindow.Ravenwatch, In("duskpine-forest", "ravenwatch"));
        // A step out of the gate, on the road.
        Assert.Null(ShopPlace.Of(continent, start.At(continent, new(start.Position.X + 60, start.Position.Y))));
        Assert.Null(In("bloodstone-coast", "nocturne-keep"));
        Assert.Null(In("bloodstone-coast", "nocturne-keep", "paladin"));
        Assert.Equal(new ShopPlace(new("nocturne-keep", "bloodstone-coast", CastleCity: true, Vampiric: true), "Nocturne Keep"), In("bloodstone-coast", "nocturne-keep", "vampire"));
    }
'''),
)
sub(T+'Session/GameSessionTests.cs',
('''    /// <summary>A character left in a battle (GM5 step C2) is in none when it is opened again, for none is saved yet, and in the same world.</summary>
    [Fact]
    public void ACharacterLeftInABattleOpensInTheSameWorldWithoutIt()
''','''    /// <summary>A character left in a battle has it in the save (GM6-202) with the same world. (That it goes on: <see cref="GameSessionBattleTests"/>; here the data has no items, so it waits.)</summary>
    [Fact]
    public void ACharacterLeftInABattleOpensInTheSameWorldWithIt()
'''),
('''        Assert.Null(player.Session.Battle);
        Assert.Equal(before.World, player.Session.Current!.World);
    }
''','''        Assert.Null(player.Session.Battle);
        Assert.Equal(before with { Battle = player.Session.Current!.Battle }, player.Session.Current);
        Assert.Equal(["player", "enemy-1"], player.Session.Current.Battle!.Fighters.Select(fighter => fighter.Id));
    }

    /// <summary>GM4's characters (version 3: with a world) open with everything kept, in no battle and never in a town; their file is kept as they are first written.</summary>
    [Theory]
    [InlineData(".rec")]
    [InlineData(".json")]
    public void AVersion3CharacterOpensWithEverythingKept(string form)
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var travelling = LibraryRecordLayoutTests.Travelling;
        var file = Statventure.Storage.SaveFile.Wrap(LibraryRecords.Read("save.game", "ser-alrik-travelling", ".rec"));
        if (form == ".rec")
        {
            player.Put("ser-alrik", ".dat", file);
            Assert.True(player.Session.Open("ser-alrik").Opened);
        }
        else
        {
            File.WriteAllBytes(player["alrik.json"], LibraryRecords.Read("save.game", "ser-alrik-travelling", form));
            Assert.Equal(new ImportResult("ser-alrik", null), player.Session.Import(player["alrik.json"]));
        }
        Assert.Equal(travelling, player.Session.Current);
        Assert.Equal((null, null, null), (travelling.Battle, travelling.Towns, travelling.World!.LastRestKm));
        player.Session.Change(s => s with { World = s.World!.Rested() });
        player.Session.Leave();
        Assert.Equal(travelling with { World = travelling.World.Rested() }, player.Read("ser-alrik").Value);
        if (form == ".rec")
            Assert.Equal(file, player.Bytes("ser-alrik", ".dat.version-3"));
    }

    /// <summary>The towns with something wrong open corrected, with a line of their own in the log; a mod's goods that are gone cost nothing else.</summary>
    [Fact]
    public void TheTownsAreCorrectedAsACharacterIsOpened()
    {
        using var data = new Statventure.Packs.VirtualFileSystem([Statventure.Packs.Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        using var player = new Player(data);
        var towns = TownStateTests.Visited;
        var sound = new SaveGame { Name = "Vela", Hero = new Data.Actors.ActorSheet { Race = "human", Hp = 5, Mana = 5 }, Towns = towns };
        player.Put("vela", ".dat", Statventure.Storage.SaveFile.Write(sound));
        var log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("vela").Opened));
        Assert.Equal(sound, player.Session.Current);
        Assert.DoesNotContain(log, line => line.Contains("corrected", StringComparison.Ordinal));
        var (id, shelves) = towns.Stocks.Settlements.First();
        var broken = sound with
        {
            Name = "Hal", Towns = towns with { PotionsBrewed = -3, Stocks = towns.Stocks.With(id, shelves with { General = [new() { Item = "consumable-a-mods-lantern", Quantity = 2 }, .. shelves.General] }) },
        };
        player.Put("hal", ".dat", Statventure.Storage.SaveFile.Write(broken));
        log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("hal").Opened));
        Assert.Equal(broken with { Towns = towns with { PotionsBrewed = 0 } }, player.Session.Current);
        Assert.Equal(["Info [Session] hal: the towns' goods, recipes or counts corrected"], log.Where(line => line.Contains("corrected", StringComparison.Ordinal)));
        // Without the game's data the goods can't be told from a mod's: they stay.
        using var plain = new Player();
        plain.Put("hal", ".dat", Statventure.Storage.SaveFile.Write(broken));
        plain.Session.Open("hal");
        Assert.Equal(broken with { Towns = broken.Towns with { PotionsBrewed = 0 } }, plain.Session.Current);
    }
'''),
)
