using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.World;
using Statventure.Game.Data.World.Weather;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// What each kind of weather does in a battle as the world's files have it (GM5 step A7, GM5-202): the game's against the approved table, and how the
/// rules know them, a mod's too. What the rules make of the numbers is <see cref="BattleWeatherTests"/>'.
/// </summary>
public class BattleWeatherDataTests
{
    /// <summary>GM5-13's table with the answers to it (GM5-158, GM5-159, GM5-170), in the weathers' order; "every": every spell.</summary>
    static readonly (string Kind, string Name, string Does)[] Approved =
    [
        ("clear", "Clear", ""),
        ("overcast", "Overcast", ""),
        ("light-rain", "Light Rain", "water +5, fire -5"),
        ("heavy-rain", "Heavy Rain", "water +10, fire -10"),
        ("torrential-rain", "Torrential Rain", "water +20, fire -20"),
        ("thunderstorm", "Thunderstorm", "lightning +20, water +10, ranged weapons -15"),
        ("fog", "Fog", "dark +10, ranged weapons -20"),
        ("gale", "Gale", "wind +15, ranged weapons -20"),
        ("snowfall", "Snowfall", "ice +10, fire -5"),
        ("blizzard", "Blizzard", "ice +25, fire -15, speed -5, dexterity -5"),
        ("drought", "Drought", "fire +15, earth +10, ice -15, water -15"),
        ("sandstorm", "Sandstorm", "earth +15, wind +10, all weapons -15"),
        ("hail", "Hail", "ice +10, earth +10, ranged weapons -10"),
        ("frost", "Frost", "ice +10, water -10"),
        ("ashfall", "Ashfall", "fire +10, earth +5, water -5, nature -10"),
        ("heavy-ash", "Heavy Ash", "fire +20, earth +15, water -15, nature -20"),
        ("abyssal-gloom", "Abyssal Gloom", "dark +10, death +10, blood +10, holy -10"),
        ("spore-bloom", "Spore Bloom", "nature +15, healing +15"),
        ("marsh-miasma", "Marsh Miasma", "death +15, nature +10, healing -15"),
        ("mana-storm", "Mana Storm", "every +30, cost less +20, miss +5"),
        ("aurora", "Aurora", "holy +15, ice +10, cost less +10"),
        ("blood-moon", "Blood Moon", "blood +20, dark +15, holy -15"),
        ("starfall", "Starfall", "every +10"),
    ];

    // All a record says, in the table's words; an effect with more set than its number (and the weapons it is for) is none of the table's.
    static string Said(WeatherInBattle does)
    {
        static string Number(double percent) => percent.ToString("+0.##;-0.##", System.Globalization.CultureInfo.InvariantCulture);
        static string Effect(Effect effect) => effect switch
        {
            WeaponHitPercent hit when hit == new WeaponHitPercent { Amount = hit.Amount } => $"all weapons {Number(hit.Amount)}",
            WeaponHitPercent hit when hit == new WeaponHitPercent { WeaponType = "ranged", Amount = hit.Amount } => $"ranged weapons {Number(hit.Amount)}",
            StatPercent stat when stat == new StatPercent { Target = stat.Target, Amount = stat.Amount } => $"{stat.Target} {Number(stat.Amount)}",
            HealingReceivedPercent healing when healing == new HealingReceivedPercent { Amount = healing.Amount } => $"healing {Number(healing.Amount)}",
            SpellCostPercent cost when RecordSerializer.ToJson<Effect>(cost) == RecordSerializer.ToJson<Effect>(new SpellCostPercent { Amount = cost.Amount }) => $"cost less {Number(cost.Amount)}",
            IncomingSpellMissChance miss when miss == new IncomingSpellMissChance { Amount = miss.Amount } => $"miss {Number(miss.Amount)}",
            _ => effect.ToString(),
        };
        return string.Join(", ", does.SpellDamage.Select(spell => $"{spell.Key} {Number(spell.Value)}")
            .Concat(does.EverySpellDamage == 0 ? [] : [$"every {Number(does.EverySpellDamage)}"]).Concat(does.Effects.Select(Effect)));
    }

    [Fact]
    public void TheGamesKindsDoWhatTheApprovedTableSays()
    {
        Assert.Equal(Approved, TestWeatherInBattle.Game.Kinds.Values.Select(kind => (kind.Id, kind.Name, Said(kind.Does))));
        // Two change nothing, so their files say nothing of a battle.
        Assert.Equal(["clear", "overcast"], WorldDataTests.Committed.Weather.Where(kind => kind.Value.InBattle is null).Select(kind => kind.Key));
    }

    /// <summary>The name of the clear sky is no thing's (GM5-155). Under it a battle has no weather, as the map says nothing of it (GM4-29); Overcast is one that changes nothing.</summary>
    [Fact]
    public void TheClearSkyIsTheOneThatIsntThere()
    {
        var game = TestWeatherInBattle.Game;
        Assert.Equal([("clear", "the Clear Weather")], game.Kinds.Values.Where(kind => kind.Called is not null).Select(kind => (kind.Id, kind.Called)));
        Assert.Equal(Approved.Select(kind => kind.Kind).Skip(1), game.OfTheOpen.Select(kind => kind.Id));
        Assert.Null(game.InTheOpen("clear"));
        Assert.All(Approved.Skip(1), kind => Assert.Same(game.Kinds[kind.Kind], game.InTheOpen(kind.Kind)));
        Assert.Null(game.InTheOpen("no-such-weather"));
        // Somebody can call it up over rain (GM7).
        var rules = new BattleRules(OldScenes.Rules.Items, OldScenes.Rules.Sheets) { Weathers = game };
        Assert.Equal(("Clear", ""), (rules.Weather("clear")!.Name, Said(rules.Weather("clear")!.Does)));
        Assert.Same(game.Kinds["fog"], rules.Weather("fog"));
        Assert.Null(rules.Weather("no-such-weather"));
        Assert.Null(OldScenes.Rules.Weather("fog"));
    }

    /// <summary>A mod's weather is one of them by its file alone, in its place in the order. One of the game's that a mod changes is the mod's whole: what it leaves out is gone (GM5-202).</summary>
    [Fact]
    public void AModsWeathersAreKnownToo()
    {
        using var world = new TestWorld();
        world.Write("world/weather/ember-rain", new WorldWeather
        {
            Name = "Ember Rain", Order = 145, EasesTo = "ashfall",
            InBattle = new() { SpellDamage = new Dictionary<string, double> { ["fire"] = 30 }, Effects = [new StatPercent { Target = "luck", Amount = -5 }] },
        });
        world.Write("world/weather/fog", new WorldWeather { Name = "Sea Fog", Order = 70, InBattle = new() { EverySpellDamage = -5 } });
        world.Write("world/weather/gale", WorldDataTests.Committed.Weather["gale"] with { InBattle = null });
        var changed = Approved.ToList();
        changed[6] = ("fog", "Sea Fog", "every -5");
        changed[7] = ("gale", "Gale", "");
        changed.Insert(14, ("ember-rain", "Ember Rain", "fire +30, luck -5"));
        foreach (var kinds in new[] { BattleWeathers.Load(world.Data), BattleWeathers.Read(world.Data) })
            Assert.Equal(changed, kinds.Kinds.Values.Select(kind => (kind.Id, kind.Name, Said(kind.Does))));

        // One that can't be read, or that says of a battle what no weather can do, keeps out itself alone.
        world.Write("world/weather/ember-rain", new WorldWeather { Name = "Ember Rain", Order = 145, InBattle = new() { Effects = [new PoisonDot { Amount = 5 }] } });
        world.Write("world/weather/gale", WorldDataTests.Committed.Seasons["spring"]);
        changed.RemoveAt(14);
        changed.RemoveAt(7);
        Assert.Equal(changed, BattleWeathers.Read(world.Data).Kinds.Values.Select(kind => (kind.Id, kind.Name, Said(kind.Does))));
        Assert.Throws<DataFileException>(() => BattleWeathers.Load(world.Data));
    }

    /// <summary>Which of them is the clear sky is the continent's to say, a mod's too.</summary>
    [Fact]
    public void WhichIsTheClearSkyIsTheContinentsToSay()
    {
        using var world = new TestWorld();
        world.Write(WorldNames.Continent, WorldDataTests.Committed.Continent! with { Clear = "aurora" });
        var kinds = BattleWeathers.Read(world.Data);
        Assert.Equal([("aurora", "the Aurora Weather")], kinds.Kinds.Values.Where(kind => kind.Called is not null).Select(kind => (kind.Id, kind.Called)));
        Assert.Equal((null, "Clear"), (kinds.InTheOpen("aurora"), kinds.InTheOpen("clear")?.Name));
        // Without a world there are none, and no battle fails for it.
        using var none = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        Assert.Empty(BattleWeathers.Read(none).Kinds);
        Assert.Null(BattleWeathers.Read(none).InTheOpen("fog"));
    }

    // ---------- What the session's battles get ----------

    /// <summary>The game's data and its world, and over them a mod's folder.</summary>
    static VirtualFileSystem Data(string? mod = null, bool world = true) => new(
    [
        Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), .. world ? [Mount.Pack(Path.Combine(TestPaths.Packs, "world.pak"))] : Array.Empty<Mount>(),
        .. mod is null ? [] : new[] { Mount.Folder(mod) },
    ]);

    static void Write(ScratchFolder folder, string path, object record)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(folder[path])!);
        File.WriteAllBytes(folder[path + ".json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
    }

    [Fact]
    public void TheGamesBattlesKnowEveryKind()
    {
        using var mod = new ScratchFolder();
        Write(mod, "world/weather/ember-rain", new WorldWeather { Name = "Ember Rain", Order = 145, InBattle = new() { EverySpellDamage = 7 } });
        using var data = Data(mod.Root);
        using var player = new GameSessionTests.Player(data);
        var rules = player.Session.RulesOfBattles()!;
        Assert.All(Approved, kind => Assert.Equal((kind.Name, kind.Does), (rules.Weather(kind.Kind)!.Name, Said(rules.Weather(kind.Kind)!.Does))));
        Assert.Equal("every +7", Said(rules.Weather("ember-rain")!.Does));
        Assert.Equal("the Clear Weather", rules.Weather("clear")!.Called);
    }

    /// <summary>A battle on the map begins in the weather that is over the hero just then: in the Stormwake Hills always one of the rains (WX15), under a clear sky none.</summary>
    [Fact]
    public void ABattleInTheOpenBeginsInTheWeatherOfItsPlace()
    {
        using var data = Data();
        using var player = new GameSessionTests.Player(data);
        Assert.Null(player.Session.WeatherForABattle());
        player.Session.New("Ser Alrik");
        var (sky, continent) = (WeatherRecords.Rules(WorldDataTests.Committed), WorldDataTests.Continent);
        foreach (var region in new[] { "alder-vale", "stormwake-hills" })
        {
            var met = new List<string?>();
            foreach (var (seed, hours) in from seed in new ulong[] { 7, 8 } from hours in Enumerable.Range(0, 60) select (seed, 13 * hours))
            {
                var at = continent.Region(region) is var there ? there.ToContinent(there.Record.Start) : default;
                player.Session.Change(save => save with { World = (save.World! with { Seed = seed, Minute = 60.0 * hours }).At(continent, at) });
                var (weather, kind) = (player.Session.WeatherForABattle(), sky.WeatherAt(seed, new(at.X, at.Y), 60.0 * hours).Kind.Id);
                Assert.Equal(kind == "clear" ? null : kind, weather?.Id);
                Assert.Same(weather is null ? null : player.Session.RulesOfBattles()!.Weather(kind), weather);
                // Nobody made it: it stays as long as the battle.
                Assert.Equal((null, null), (weather?.By, weather?.Ends));
                met.Add(weather?.Id);
            }
            Assert.Equal(region == "alder-vale", met.Contains(null));
            Assert.True(met.Distinct().Count() > 3, $"{region}: {string.Join(", ", met.Distinct())}");
        }
    }

    /// <summary>Where there is no world, or its weather can't be worked out, a battle has none, and begins.</summary>
    [Fact]
    public void WithoutAWorldABattleHasNoWeather()
    {
        using (var data = Data(world: false))
        using (var player = new GameSessionTests.Player(data))
        {
            player.Session.New("Ser Alrik");
            Assert.Null(player.Session.Current!.World);
            Assert.Null(player.Session.WeatherForABattle());
        }
        using var mod = new ScratchFolder();
        Write(mod, "world/climates/alder-vale", WorldDataTests.Committed.Seasons["spring"]);
        using var broken = Data(mod.Root);
        using var other = new GameSessionTests.Player(broken);
        other.Session.New("Ser Alrik");
        Assert.NotNull(other.Session.Current!.World);
        var log = GameTesting.CaptureLog(() => Assert.Equal((null, null), (other.Session.WeatherForABattle(), other.Session.WeatherForABattle())));
        Assert.StartsWith("Warning [Session] the weather can't be read: ", Assert.Single(log), StringComparison.Ordinal);
        Assert.NotNull(other.Session.RulesOfBattles()!.Weather("fog"));
    }
}
