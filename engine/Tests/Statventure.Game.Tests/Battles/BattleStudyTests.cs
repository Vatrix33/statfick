using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Tools.BattleStudy;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Tools.BattleStudy.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What the balance study counts (GM5 step E1; Tools/BattleStudy, Docs/Game/Combat.md, "The balance study"): what its casters do, how a fight is
/// told, what is compared with what, and which fights are taken. What comes out of it is no test's: it is what the study is for.
/// </summary>
public class BattleStudyTests
{
    static string Assets => Path.Combine(RaceOracle.Engine, "Assets");
    static readonly Lazy<StudyRules> LazyGame = new(() => StudyRules.Load(Assets));
    static StudyRules Game => LazyGame.Value;

    // ---------- What a caster does ----------

    // Level 40 with 50 Intelligence and Wisdom: the tier from level 40 does ⌊21 + 1.22 × 50 + 0.35 × 50⌋ = 99 for 75 Mana, the one before it 76 for 50.
    static (Battle Battle, Fighter Caster, Fighter Friend, Fighter Weak, Fighter Strong) Field(BattleWeather? weather = null)
    {
        var (caster, friend, weak, strong) = (Hero(), Friend(), Foe(id: "weak"), Foe(id: "strong"));
        // No draw is needed for a certain hit.
        var battle = new Battle(Rules, [caster, friend, weak, strong], () => 0, weather);
        battle.Start();
        Hurt(weak, 5000);
        Hurt(strong, 6000);
        return (battle, caster, friend, weak, strong);
    }

    static (bool Cast, List<BattleEvent> Happened) Cast(Battle battle, Spell spell, string? wanted = null, bool spreads = false, double draw = 0)
    {
        var happened = new List<BattleEvent>();
        return (spell.Cast(battle, wanted, spreads, () => draw, happened), happened);
    }

    [Theory]
    [InlineData(int.MaxValue, 75, 99)]
    [InlineData(75, 75, 99)]
    [InlineData(74, 50, 76)]
    [InlineData(12, 12, 28)]
    public void ACasterCastsTheBestTierItHasTheManaFor(int mana, int paid, double does)
    {
        var (battle, caster, _, weak, strong) = Field();
        caster.Sheet = caster.Sheet with { Mana = Math.Min(mana, caster.Sheet.Mana) };
        var before = (caster.Sheet.Mana, battle.ActionPoints);
        Assert.True(Cast(battle, new(Spell.Plain)).Cast);
        Assert.Equal((before.Mana - paid, before.ActionPoints - 3), (caster.Sheet.Mana, battle.ActionPoints));
        Assert.Equal((5000 - does, 6000), (weak.Sheet.Hp, strong.Sheet.Hp));
    }

    [Fact]
    public void WithoutTheManaOrTheActionPointsNothingHappens()
    {
        var (battle, caster, _, weak, _) = Field();
        Assert.True(Cast(battle, new(Spell.Plain)).Cast);
        var after = (caster.Sheet.Mana, battle.ActionPoints, weak.Sheet.Hp);
        Assert.False(Cast(battle, new(Spell.Plain)).Cast);
        Assert.Equal(after, (caster.Sheet.Mana, battle.ActionPoints, weak.Sheet.Hp));

        (battle, caster, _, weak, _) = Field();
        caster.Sheet = caster.Sheet with { Mana = 11 };
        Assert.False(Cast(battle, new(Spell.Plain)).Cast);
        Assert.Equal((11, 5.0, 5000), (caster.Sheet.Mana, battle.ActionPoints, weak.Sheet.Hp));
    }

    /// <summary>The first caster spreads the status, the other looks for one who has it; of several the weakest, and the weakest of all if there is none.</summary>
    [Theory]
    [InlineData("strong", false, "strong")]
    [InlineData("strong", true, "weak")]
    [InlineData("weak", true, "strong")]
    [InlineData("", false, "weak")]
    [InlineData("weak strong", true, "weak")]
    [InlineData("weak strong", false, "weak")]
    public void ItLooksForTheStatusItNeeds(string bearers, bool spreads, string struck)
    {
        foreach (var status in new[] { "chilled", "frozen" })
        {
            var (battle, _, _, weak, strong) = Field();
            foreach (var foe in new[] { weak, strong }.Where(foe => bearers.Split(' ').Contains(foe.Id)))
                Bear(foe, For(9, new BattleEffect.Status(status, Rules.Elements.Statuses[status], 1, 1, 0, [])));
            string Struck(string? wanted) => Assert.Single(Cast(battle, new(Spell.Plain), wanted, spreads).Happened.OfType<HpLost>()).Fighter;
            Assert.Equal(struck, Struck("chilled"));
            // One who needs none takes the weakest, whatever it has.
            battle.EndTurn();
            while (battle.Current!.Id != "hero")
                battle.EndTurn();
            Assert.Equal("weak", Struck(null));
        }
    }

    [Fact]
    public void AtAllItDoesThreeQuarters()
    {
        var (battle, _, friend, weak, strong) = Field();
        var full = friend.Sheet.Hp;
        Cast(battle, new(Spell.Plain) { AtAll = true });
        Assert.Equal((5000 - 74, 6000 - 74, full), (weak.Sheet.Hp, strong.Sheet.Hp, friend.Sheet.Hp));
    }

    [Theory]
    [InlineData(0.69, true)]
    [InlineData(0.70, false)]
    public void AHealerHealsWhoIsWoundedAndElseStrikesWithNothingMore(double whole, bool heals)
    {
        var (battle, _, friend, weak, _) = Field();
        Hurt(friend, Math.Floor(friend.MaxHp!.Value * whole) + (heals ? 0 : 1));
        var hp = friend.Sheet.Hp;
        Cast(battle, new(Spell.Plain, Sure("blessed") with { Amount = 1 }) { Heals = true });
        Assert.Equal((heals, !heals), (friend.Sheet.Hp > hp, weak.Sheet.Hp < 5000));
        Assert.Equal((heals ? "blessed" : "", ""), (Borne(friend), Borne(weak)));
    }

    /// <summary>A Mana Storm's twentieth that fails is paid for all the same.</summary>
    [Theory]
    [InlineData(0.04, 0)]
    [InlineData(0.05, 1)]
    public void ASpellCanFail(double draw, int hits)
    {
        var (battle, caster, _, weak, _) = Field(TestWeatherInBattle.Of("mana-storm"));
        var mana = caster.Sheet.Mana;
        Assert.True(Cast(battle, new(Spell.Plain), draw: draw).Cast);
        Assert.Equal((mana - 60, 2.0, hits == 0), (caster.Sheet.Mana, battle.ActionPoints, weak.Sheet.Hp == 5000));
    }

    // ---------- A fight ----------

    const string Wand = "weapon-forged-wand-8-ctjad1-ctmoo-hfblk", Mail = "armor-forged-splint-mail-8-abdam-ctsca-hmste-s0";

    static string Fighter(string more, int all = 25) =>
        $$"""{"race": "human", "level": 8, "attributes": {"strength": {{all}}, "vitality": {{all}}, "mind": {{all}}, "dexterity": {{all}}, "intelligence": {{all}}, "wisdom": {{all}}, "speed": {{all}}, "luck": {{all}}}, {{more}}}""";

    static readonly string Caster = Fighter($$"""
        "equipment": {"primaryHand": "{{Wand}}", "armor": "{{Mail}}"}, "items": ["consumable-potion-of-lesser-health"], "casts": true
        """);

    static readonly string Beast = Fighter("""
        "name": "Beast", "equipment": {}, "naturalWeapon": "beast-claws", "baseArmor": 3, "attackElement": "fire", "resistances": {"ice": 40}, "maxHpPercent": 20
        """, 20);

    /// <summary>Two casters against two beasts, a case the study could have.</summary>
    static readonly StudyCase Two = StudyCase.Read($$"""
        [{"set": "caster", "party": "none", "level": 1, "heroes": [], "foes": []}, {"set": "casters", "party": "two mages", "level": 8, "heroes": [{{Caster}}, {{Caster}}], "foes": [{{Beast}}, {{Beast}}]}]
        """)[1];

    [Fact]
    public void ACaseIsReadWhole()
    {
        Assert.Equal((1, "casters", "two mages", 8, 2, 2), (Two.Index, Two.Set, Two.Party, Two.Level, Two.Heroes.Count, Two.Foes.Count));
        var (hero, foe) = (Two.Heroes[0], Two.Foes[1]);
        Assert.Equal((null, true, "human", 8, 25), (hero.Name, hero.Casts, hero.Sheet.Race, hero.Sheet.Level, hero.Sheet.Attributes["luck"]));
        Assert.Equal((Wand, null, Mail), (hero.Sheet.Gear.Equipment.PrimaryHand, hero.Sheet.Gear.Equipment.OffHand, hero.Sheet.Gear.Equipment.Armor));
        Assert.Equal(["consumable-potion-of-lesser-health", Wand, Mail], hero.Sheet.Gear.Items);
        Assert.Equal(("Beast", false, 3.0, "beast-claws", "fire", 20.0), (foe.Name, foe.Casts, foe.Traits.BaseArmor, foe.Traits.NaturalWeapon, foe.Traits.AttackElement, foe.Traits.MaxHpPercent));
        Assert.Equal(40, foe.Traits.Resistances["ice"]);
        // What is held in both hands is one item.
        var archer = StudyCase.Read($$"""
            [{"set": "fighters", "party": "bow", "level": 8, "heroes": [{{Fighter($$"""
            "equipment": {"primaryHand": "{{ClassScenes.Bow}}", "offHand": "{{ClassScenes.Bow}}"}
            """)}}], "foes": []}]
            """)[0].Heroes[0];
        Assert.Equal([ClassScenes.Bow], archer.Sheet.Gear.Items);
        Assert.False(archer.Casts);
    }

    static Setting Plainly(BattleWeather? weather = null) => new(Game.Rules, weather, new Spell(Spell.Plain));

    [Fact]
    public void TheSameSeedIsTheSameFight()
    {
        var fights = Enumerable.Range(1, 8).Select(seed => Fight.Play(Two, Plainly(), seed)).ToList();
        Assert.Equal(fights, Enumerable.Range(1, 8).Select(seed => Fight.Play(Two, Plainly(), seed)));
        Assert.True(fights.Distinct().Count() > 4, "other seeds are other fights");
        Assert.NotEqual(fights, Enumerable.Range(1, 8).Select(seed => Fight.Play(Two with { Index = 2 }, Plainly(), seed)));
        Assert.All(fights, fight => Assert.True(fight is { Ended: true, Actions: < Fight.Longest, Turns: > 0 } && (fight.Won ? fight is { Foes: 0, Party: > 0 and <= 1 } : fight is { Party: 0, Foes: > 0 and <= 1 }), $"{fight}"));
        Assert.Equal(2, fights.Select(fight => fight.Won).Distinct().Count());
        // The weather is there: a hail nobody shoots in changes nothing, one with every number of the storm does.
        Assert.NotEqual(fights, Enumerable.Range(1, 8).Select(seed => Fight.Play(Two, Plainly(TestWeatherInBattle.Of("blizzard")), seed)));
    }

    /// <summary>What each reaction's row is made of brings that reaction about, and not without it: the first caster casts the one spell, the second the other.</summary>
    [Fact]
    public void ThePairOfEachReactionSetsItOff()
    {
        var study = new Study(Game, (_, _, _) => []);
        Assert.NotEmpty(Game.Rules.Elements.Reactions);
        foreach (var (id, reaction) in Game.Rules.Elements.Reactions)
        {
            var setting = study.SettingOf(reaction);
            Assert.Equal(2, setting.Spells.Count);
            // The first of a few fights in which it comes about, and the same one without it.
            var seed = Enumerable.Range(1, 12).FirstOrDefault(seed => Fight.Play(Two, setting, seed).Reactions > 0);
            Assert.True(seed > 0, id);
            Assert.True(Fight.Play(Two, setting with { Rules = Game.Without(id) }, seed).Reactions == 0, $"{id} without it");
        }
    }

    /// <summary>The second caster goes for whoever the first has set alight, not for the other one.</summary>
    [Fact]
    public void TheSecondCasterAnswersTheFirst()
    {
        var steam = new Study(Game, (_, _, _) => []).SettingOf(Game.Rules.Elements.Reactions["steam"]);
        Assert.Equal(("none", "burning", "water", 0, "burning"), (steam.Spells[0].Element, steam.Spells[0].Statuses.Single().Status, steam.Spells[1].Element, steam.Spells[1].Statuses.Count, steam.Wanted));
        // 49 in twenty fights, and 20 of one who goes for whoever doesn't burn.
        var reactions = Enumerable.Range(1, 20).Sum(seed => Fight.Play(Two, steam, seed).Reactions);
        Assert.True(reactions > 35, $"{reactions}");
    }

    // ---------- What is counted ----------

    static Outcome Ended(double party, double foes, int turns = 10) => new(true, party > 0, party, foes, turns, turns, 0);

    [Fact]
    public void AComparisonIsOfTheSameFightsOneByOne()
    {
        Outcome[] without = [Ended(0.5, 0), Ended(0, 0.4), Ended(0, 0.2, 20), new(false, false, 0.3, 0.3, 40, 600, 0)];
        Outcome[] with = [Ended(0.5, 0), Ended(0.1, 0, 8), Ended(0, 0.1, 20), Ended(0.6, 0)];
        var worth = Comparison.Of(with, without);
        // HP: 0, +50, +10, +60; won: 0, +100, 0, +50 (one cut off is half won).
        Assert.Equal((4, 30.0, 37.5, 1), (worth.Fights, Math.Round(worth.Hp.Mean, 9), worth.Odds.Mean, worth.Same));
        Assert.Equal(Math.Sqrt((30 * 30 + 20 * 20 + 20 * 20 + 30 * 30) / 3.0 / 4), worth.Hp.Error, 9);
        // 48 turns of 80; one and a half of four won without it.
        Assert.Equal((-40.0, 37.5), (worth.Length, worth.WonBefore));
    }

    [Fact]
    public void AnErrorIsTheMeans()
    {
        Assert.Equal((2.5, Math.Sqrt(5 / 3.0 / 4)), (Measured.Of([1, 2, 3, 4]).Mean, Measured.Of([1, 2, 3, 4]).Error));
        Assert.Equal(new(7, 0), Measured.Of([7]));
        Assert.Equal(("+2.3 ± 0.4", "−0.1 ± 0.0", "+0.0 ± 0.0"), (Study.Text(new(2.34, 0.41)), Study.Text(new(-0.06, 0)), Study.Text(new(0, 0))));
    }

    /// <summary>Of each party and level those nearest to even, and none that always ends the same way.</summary>
    [Fact]
    public void EvenFightsCanGoEitherWay()
    {
        static (StudyCase, IReadOnlyList<Outcome>) Tried(int index, string party, int level, params Outcome[] outcomes) => (new(index, "fighters", party, level, [], []), outcomes);
        var (won, lost, narrowly) = (Ended(0.9, 0), Ended(0, 0.9), Ended(0.2, 0));
        (StudyCase, IReadOnlyList<Outcome>)[] tried =
        [
            Tried(0, "a", 1, won, won, won, won), Tried(1, "a", 1, won, lost, won, lost), Tried(2, "a", 1, won, won, won, lost), Tried(3, "a", 1, lost, won, lost, won), Tried(4, "a", 1, lost, lost, lost, won),
            // Always won, but by little: still open.
            Tried(5, "b", 1, narrowly, narrowly), Tried(6, "b", 1, won, won),
            // Another level of the same party has its own; of two won as often the one with less between the sides.
            Tried(7, "a", 2, lost, lost), Tried(8, "a", 2, won, Ended(0, 0.1)), Tried(9, "a", 2, narrowly, Ended(0, 0.1)),
        ];
        Assert.Equal([1, 5, 9], EvenFights.Of(tried, 1).Select(one => one.Index));
        Assert.Equal([1, 3, 5, 8, 9], EvenFights.Of(tried, 2).Select(one => one.Index));
        Assert.Equal([1, 2, 3, 5, 8, 9], EvenFights.Of(tried, 3).Select(one => one.Index));
    }

    /// <summary>A status is held against the same spell whose chance is 0, a weather against the same spell in none, a reaction against the rules without it.</summary>
    [Fact]
    public void EachRowIsHeldAgainstItsOwnBase()
    {
        var asked = new List<(string Key, string Set, Setting Setting)>();
        // With what is asked about the party keeps half of its HP, without it nothing.
        var study = new Study(Game, (key, set, setting) =>
        {
            asked.Add((key, set, setting));
            var there = setting.Weather is not null || setting.Rules.Elements.Reactions.Count == Game.Rules.Elements.Reactions.Count && (setting.Spells.Count == 2 || setting.Spells[0].Statuses.Any(status => status.Chance > 0));
            return [there ? Ended(0.5, 0) : Ended(0, 0.5), Ended(1, 0)];
        });
        // One of the two fights is turned from half lost to half won.
        const string all = "+50.0 ± 50.0";

        var row = Assert.Single(study.RowsOf("statuses", ["burning"]));
        Assert.Equal("Burning", row.Name);
        Assert.Equal([all, all, all, all, all, all, all], row.Cells);
        Assert.Equal(["caster 100", "caster 0", "caster 20", "caster 0", "casters 100", "casters 0", "against 100", "against 0"], asked.Select(one => $"{one.Set} {one.Setting.Spells.Single().Statuses.Single().Chance}"));
        Assert.All(asked, one => Assert.Equal(("none", "burning", 2.0, 15.0, false), (one.Setting.Spells[0].Element, one.Setting.Spells[0].Statuses[0].Status, one.Setting.Spells[0].Statuses[0].Turns, one.Setting.Spells[0].Statuses[0].SharePercent, one.Setting.Spells[0].Heals)));

        asked.Clear();
        Assert.Single(study.RowsOf("statuses", ["blessed"]));
        Assert.All(asked, one => Assert.True(one.Setting.Spells[0].Heals));

        asked.Clear();
        row = Assert.Single(study.RowsOf("weathers", ["torrential-rain"]));
        Assert.Equal(["Torrential Rain", "–", "–", "–", $"{all} (water)", $"{all} (fire)"], [row.Name, .. row.Cells]);
        Assert.Equal(["water torrential-rain", "water ", "fire torrential-rain", "fire "], asked.Select(one => $"{one.Setting.Spells.Single().Element} {one.Setting.Weather?.Id}"));
        Assert.All(asked, one => Assert.Equal("caster", one.Set));

        asked.Clear();
        row = Assert.Single(study.RowsOf("weathers", ["hail"]));
        Assert.Equal([all, all, "+0.0 %", $"{all} (ice)", "–"], row.Cells);
        Assert.Equal(["fighters", "fighters", "caster", "caster"], asked.Select(one => one.Set));

        // One that raises every spell is played with a plain one that has an element, since what has none is no spell to it.
        asked.Clear();
        row = Assert.Single(study.RowsOf("weathers", ["starfall"]));
        Assert.Equal(["–", "–", "–", $"{all} (basic)", "–"], row.Cells);
        Assert.All(asked, one => Assert.Equal(("caster", "basic"), (one.Set, one.Setting.Spells.Single().Element)));

        asked.Clear();
        row = Assert.Single(study.RowsOf("reactions", ["steam"]));
        Assert.Equal(["Steam", all, all, "0.00", "1 of 2"], [row.Name, .. row.Cells]);
        Assert.Equal([true, false], asked.Select(one => one.Setting.Rules.Elements.Reactions.ContainsKey("steam")));
        Assert.All(asked, one => Assert.Equal(("casters", Game.Rules.Elements.Statuses.Count), (one.Set, one.Setting.Rules.Elements.Statuses.Count)));

        // Without a name everything the data has.
        Assert.Equal(Game.Rules.Elements.Statuses.Count, study.RowsOf("statuses", []).Count());
        Assert.Equal(Game.Rules.Elements.Reactions.Count, study.RowsOf("reactions", []).Count());
        Assert.Equal(TestWeatherInBattle.Kinds.Count, study.RowsOf("weathers", []).Count());
        Assert.All(Study.Tables, table => Assert.All(study.RowsOf(table.Key, []), one => Assert.Equal(table.Value.Count, one.Cells.Count + 1)));
    }

    /// <summary>How long a status of the study's spells lasts and what it hands in, until GM7's say it; and what the reactions' two spells bring.</summary>
    [Fact]
    public void TheSpellsStatusesAreAsLongAsTheSimplestSpells()
    {
        Assert.Equal("exposed 2 0, burning 2 15, soaked 2 0, cracked 3 0, off-balance 2 0, shocked 1 0, chilled 2 0, frozen 1 0, blessed 2 20, hexed 3 0, rooted 2 0, withered 2 0, bleeding 3 0",
            string.Join(", ", Game.Rules.Elements.Statuses.Select(status => Study.ChanceOf(status.Key, status.Value, 100)).Select(chance => $"{chance.Status} {chance.Turns} {chance.SharePercent}")));
        var study = new Study(Game, (_, _, _) => []);
        string Pair(string reaction)
        {
            var setting = study.SettingOf(Game.Rules.Elements.Reactions[reaction]);
            return string.Join(" then ", setting.Spells.Select(spell => $"{spell.Element}{(spell.AtAll ? " at all" : "")}{string.Concat(spell.Statuses.Select(chance => $" {chance.Status} {chance.Chance}"))}"));
        }
        Assert.Equal("none at all soaked 100 then lightning", Pair("electrocute"));
        Assert.Equal("none soaked 100 then ice chilled 50", Pair("flash-freeze"));
        Assert.Equal("none cracked 100 then nature rooted 20", Pair("overgrowth"));
        Assert.Equal("none soaked 100 then basic", Pair("resonance"));
    }

    /// <summary>A proposal is a folder with the changed entries.</summary>
    [Fact]
    public void AFolderOfChangesLiesOverTheData()
    {
        var folder = Directory.CreateTempSubdirectory("battle-study-");
        try
        {
            void Change(string under, string entry, string was, string now)
            {
                var (path, text) = (Path.Combine(folder.FullName, entry), File.ReadAllText(Path.Combine(Assets, under, entry)));
                Assert.Contains(was, text);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, text.Replace(was, now));
            }
            Change("Data", "data/battle/statuses/shocked.json", "\"actionPoints\": 2,", "\"actionPoints\": 3,");
            Change("World", "world/weather/fog.json", "\"dark\": 10", "\"dark\": 25");
            var proposed = StudyRules.Load(Assets, folder.FullName);
            Assert.Equal(Game.Weathers.Select(weather => weather.Id), proposed.Weathers.Select(weather => weather.Id));
            Assert.Equal([("fog", 10.0, 25.0)], Game.Weathers.Zip(proposed.Weathers, (was, now) => (was.Id, was.Does.SpellDamageOf(["dark"]), now.Does.SpellDamageOf(["dark"]))).Where(kind => kind.Item2 != kind.Item3));
            var changed = proposed.Rules.Elements;
            Assert.Equal((2.0, 3.0), (Game.Rules.Elements.Statuses["shocked"].ActionPoints, changed.Statuses["shocked"].ActionPoints));
            Assert.Equal(Game.Rules.Elements.Statuses.Keys, changed.Statuses.Keys);
            Assert.Equal(Game.Rules.Elements.Reactions.Keys, changed.Reactions.Keys);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
