import shutil
R='/tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine/Tests/Statventure.Game.Tests/'
def sub(p,a,b):
    p=R+p
    s=open(p,encoding='utf-8').read()
    assert s.count(a)==1,(p,a,s.count(a))
    open(p,'w',encoding='utf-8').write(s.replace(a,b))
shutil.copy('/tmp/claude-0/s/554588943032/scratchpad/work-gm6-save/weather/new/BattleWeatherDataTests.cs',R+'Battles/')
sub('Session/GameSessionTests.cs','    sealed class Player : IDisposable\n','    internal sealed class Player : IDisposable\n')
# scenes with the world
sub('Screens/BattleScenes.cs','''    public BattleScenes(float width = 1440, float height = 960, bool dev = true, bool played = false) : this(new GameUiHarness(width, height), dev, played) => _owned = true;
''','''    /// <param name="world">Whether the game's data has its world, and so its weathers and, for the hero, a place.</param>
    public BattleScenes(float width = 1440, float height = 960, bool dev = true, bool played = false, bool world = false)
        : this(new GameUiHarness(width, height, extra: world ? Path.Combine(TestPaths.Packs, "world.pak") : null), dev, played) => _owned = true;
''')
sub('Screens/BattleScenes.cs','''using Statventure.Game.Session;
using Statventure.UI.Dom;
''','''using Statventure.Game.Session;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;
''')
# the setup window
sub('Screens/BattleScreenTests.cs','''    [Theory]
    [InlineData("0")]
    [InlineData("51")]
    [InlineData("")]
    [InlineData("2.5")]
    public void ACountTheFieldDoesntTakeStartsNothing(string count)
''','''    /// <summary>The combat test's weather: none unless one is chosen, every kind but the clear sky, a mod's too; the battle is fought in it and its page says so.</summary>
    [Fact]
    public void TheCombatTestIsFoughtInTheWeatherChosen()
    {
        using var s = new BattleScenes(world: true);
        s.Open(s.Hero());
        s.Press("#combat-open-button");
        var select = s.Q("#combat-weather-select");
        Assert.Equal(["None", .. WorldDataTests.Committed.Weather.Values.Select(kind => kind.Name).Where(name => name != "Clear")], select.ElementChildren.Select(option => option.TextContent));
        Assert.Equal(23, select.ElementChildren.Count());
        Assert.Equal("", select.Value);
        Assert.Contains("Info [Battle] Ser Alrik against 1 × Adult Wolf", GameTesting.CaptureLog(() => s.Press("#combat-start")));
        Assert.Null(s.Battle.Weather);
        Assert.Null(s.H.Document.QuerySelector("#battle-weather"));
        s.Session.LeaveBattle();
        s.H.Frame();

        s.Press("#combat-open-button");
        select.Value = "blizzard";
        Assert.Contains("Info [Battle] Ser Alrik against 1 × Adult Wolf, Blizzard", GameTesting.CaptureLog(() => s.Press("#combat-start")));
        Assert.Same(s.Rules.Weather("blizzard"), s.Battle.Weather);
        Assert.Equal(["For everyone in the battle", "Ice spells deal 25% more damage", "Fire spells deal 15% less damage", "−5% Speed", "−5% Dexterity"],
            s.Q("#battle-weather-does").ElementChildren.Select(line => line.TextContent));
        Assert.Equal("Blizzard", s.Text("#battle-weather .battle-weather-name"));

        // Without a world there is nothing to choose.
        using var none = Opened();
        none.Press("#combat-open-button");
        Assert.Equal(["None"], none.Q("#combat-weather-select").ElementChildren.Select(option => option.TextContent));
        none.Press("#combat-start");
        Assert.Null(none.Battle.Weather);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("51")]
    [InlineData("")]
    [InlineData("2.5")]
    public void ACountTheFieldDoesntTakeStartsNothing(string count)
''')
sub('Screens/BattleOldScreenTests.cs','''            h.Document.Body.RemoveClass(GameWindows.ModalOpenClass);
''','''            h.Document.Body.RemoveClass(GameWindows.ModalOpenClass);
        // The choice of a weather is the port's own (GM5 step A7).
        if (name is "setup" or "setup-fallen")
            h.Q("#combat-weather-select").Parent!.Remove();
''')
# opened again
sub('Screens/BattleReopenTests.cs','''    static BattleScenes Opened(IReadOnlyList<string>? pack = null, string weapon = Sword)
    {
        var s = new BattleScenes();
''','''    static BattleScenes Opened(IReadOnlyList<string>? pack = null, string weapon = Sword, bool world = false)
    {
        var s = new BattleScenes(world: world);
''')
sub('Screens/BattleReopenTests.cs','''    static BattleScenes Again(BattleScenes s)
    {
        var (save, again) = (InTheFile(s), new BattleScenes());
''','''    static BattleScenes Again(BattleScenes s, bool world = false)
    {
        var (save, again) = (InTheFile(s), new BattleScenes(world: world));
''')
sub('Screens/BattleReopenTests.cs','''    /// <summary>What was heard isn't heard again as the page opens''','''    /// <summary>
    /// The weather a battle is fought in goes on with it, by its kind in the game's data: one somebody made for the turns it has left, then the place's
    /// own again. The kinds are the data's: one it no longer has (a mod's that was taken out) is none from then on (GM5-160).
    /// </summary>
    [Fact]
    public void TheWeatherGoesOn()
    {
        using var s = Opened(world: true);
        s.Fight([Enemy(1, "Bandit")], weather: s.Rules.Weather("fog"));
        s.Until("player");
        string Page(BattleScenes one) => one.Text("#battle-weather");
        using (var again = Again(s, world: true))
        {
            Assert.Same(again.Rules.Weather("fog"), again.Battle.Weather);
            Assert.StartsWith("Fog", Page(again), StringComparison.Ordinal);
            Assert.Equal(Page(s), Page(again));
        }
        s.Battle.Happened(() => s.Battle.SetWeather(s.Battle.Find("player")!, s.Rules.Weather("blizzard")!, 2, new(CauseKind.Item, "spell", "Control Weather")));
        s.Press(s.Action("guard"));
        using (var again = Again(s, world: true))
        {
            Assert.Equal(s.Battle.Weather, again.Battle.Weather);
            Assert.Equal(("player", s.Battle.WeatherTurnsLeft), (again.Battle.Weather!.By, again.Battle.WeatherTurnsLeft));
            Assert.Same(again.Rules.Weather("blizzard")!.Does, again.Battle.Weather.Does);
            Assert.EndsWith("2 turns left", Page(again), StringComparison.Ordinal);
            Assert.Equal(Page(s), Page(again));
            for (var turn = 0; turn < 4 && again.Battle.Weather!.Id != "fog"; turn++)
            {
                again.Press(again.Action("end"));
                again.Until("player");
            }
            Assert.Same(again.Rules.Weather("fog"), again.Battle.Weather);
        }
        // Here the data has no world: the battle goes on without a weather, and nothing else of it is lost.
        var save = InTheFile(s);
        using var gone = new BattleScenes();
        gone.H.Storage.Saves.Save("ser-alrik", save);
        var log = GameTesting.CaptureLog(() => Assert.True(gone.Session.Open("ser-alrik").Opened));
        Assert.Contains("Info [Session] ser-alrik: the battle corrected as the old game did", log);
        gone.H.Frame();
        Assert.Equal((true, null), (gone.Screen.Showing, gone.Battle.Weather));
        Assert.Equal(save.Battle! with { Weather = null }, gone.Session.Current!.Battle);
    }

    /// <summary>What was heard isn't heard again as the page opens''')
# the layout's fixture and version 1
sub('World/WorldRecordTests.cs','''        LibraryRecords.Ensure("every-field", new WorldCover { Name''','''        // GM5 step A7's: what it does in a battle (world.weather 2).
        LibraryRecords.Ensure("every-field-in-battle", InBattle);
        LibraryRecords.Ensure("every-field", new WorldCover { Name''')
s=open(R+'World/WorldRecordTests.cs',encoding='utf-8').read()
a='''        LibraryRecords.Ensure("every-field", new WorldWeather
        {
            Name = "Every Field", Order = 7'''
i=s.index(a); j=s.index('        });\n',i)+len('        });\n')
block=s[i:j]
body=block[block.index('        {\n'):block.rindex('        });')]
s=s[:i]+'        LibraryRecords.Ensure("every-field", Weather); // (version 1)\n'+s[j:]
k=s.index('    /// <summary>A fixture of each kind with everything set')
s=s[:k]+'''    /// <summary>A weather with every field of version 1 set.</summary>
    static WorldWeather Weather => new()
    {
        Name = "Every Field", Order = 7, Rank = 3, EasesTo = "overcast", Elsewhere = "snowfall", Front = new() { RadiusLow = 40, RadiusHigh = 90, SpeedLow = 8, SpeedHigh = 16, LifeLow = 24, LifeHigh = 60 }, Lasts = new() { Least = 0.5, Usual = 1, Most = 3 },
        RoadSpeed = 0.95, OffRoadSpeed = 0.8, Heights = [new() { Above = 0.6, Becomes = "snowfall" }], Look = "rain", Sound = "rain",
    };

    static WorldWeather InBattle => Weather with { InBattle = new() { SpellDamage = new Dictionary<string, double> { ["ice"] = 25, ["fire"] = -15.5 }, EverySpellDamage = 5, Effects = [new StatPercent { Target = "speed", Amount = -10 }] } };

    /// <summary>A weather from before GM5-202 (a mod's file or pack) keeps everything and changes nothing in a battle.</summary>
    [Fact]
    public void AWeatherOfVersion1KeepsEverythingAndChangesNothingInABattle()
    {
        foreach (var form in new[] { ".rec", ".json" })
        {
            Assert.Contains(("world.weather", 1), LibraryRecords.Table("world.weather", "every-field", form));
            var read = (WorldWeather)LibraryRecords.Load("world.weather", "every-field", form);
            Assert.Null(read.InBattle);
            Assert.Equal(RecordSerializer.ToJson(Weather), RecordSerializer.ToJson(read));
            Assert.Contains(("world.weather", 2), LibraryRecords.Table("world.weather", "every-field-in-battle", form));
            Assert.Equal(RecordSerializer.ToJson(InBattle), RecordSerializer.ToJson((WorldWeather)LibraryRecords.Load("world.weather", "every-field-in-battle", form)));
        }
        // What it left out is as it was.
        var least = (WorldWeather)RecordSerializer.FromJson(typeof(WorldWeather), """{ "$types": { "world.weather": 1 }, "name": "Least" }"""u8.ToArray());
        Assert.Equal(RecordSerializer.ToJson(new WorldWeather { Name = "Least" }), RecordSerializer.ToJson(least));
    }

'''+s[k:]
open(R+'World/WorldRecordTests.cs','w',encoding='utf-8').write(s)
# a mod's
print(body)
