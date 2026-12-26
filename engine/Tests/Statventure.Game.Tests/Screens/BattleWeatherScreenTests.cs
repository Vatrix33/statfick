using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Settings;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The weather on the battle's page (GM5-154; Docs/Game/Combat.md): beside the header while there is one, what it does under the
/// pointer and with the keyboard's focus, in the words of the kind's numbers. The numbers themselves are <see cref="BattleWeatherTests"/>'.
/// </summary>
public class BattleWeatherScreenTests
{
    static readonly Cause ControlWeather = new(CauseKind.Item, "spell", "Control Weather");

    static BattleScenes In(BattleWeather? weather, float width = 1440, float height = 960)
    {
        var s = new BattleScenes(width, height);
        s.Open(s.Hero());
        s.Fight([Enemy(1, "Bandit"), Enemy(2, "Archer")], weather: weather);
        s.Until("player");
        return s;
    }

    static UiElement? Weather(BattleScenes s) => s.H.Document.QuerySelector("#battle-weather");

    static string Name(BattleScenes s) => s.Text("#battle-weather .battle-weather-name");

    static bool Told(BattleScenes s) => s.Q("#battle-weather-does").GetBoundingClientRect().Height > 0;

    static List<string> Lines(BattleScenes s) => [.. s.Q("#battle-weather-does").ElementChildren.Select(line => line.TextContent)];

    static IReadOnlyList<string> Says(WeatherInBattle does)
    {
        using var s = new BattleScenes();
        return BattleTexts.Weather(new("made-up", "Made Up", does), s.Rules);
    }

    [Fact]
    public void ItIsBesideTheHeaderWhileThereIsOne()
    {
        using (var still = In(null))
        {
            Assert.Null(Weather(still));
            Assert.Equal(["combat-sheet-button", "", "combat-outcome"], still.Q(".combat-header").ElementChildren.Select(part => part.Id ?? ""));
        }
        using var s = In(TestWeatherInBattle.Of("fog"));
        Assert.Equal(["combat-sheet-button", "", "battle-weather", "combat-outcome"], s.Q(".combat-header").ElementChildren.Select(part => part.Id ?? ""));
        Assert.Equal("Fog", Name(s));
        Assert.Equal(["For everyone in the battle", "Dark spells deal 10% more damage", "−20% Accuracy with ranged weapons"], Lines(s));
        // Somebody changes it in the middle: at once with the page's other numbers, and the place's own again once theirs is over.
        var you = s.Battle.Find("player")!;
        s.Battle.Happened(() => s.Battle.SetWeather(you, TestWeatherInBattle.Of("heavy-rain"), 1, ControlWeather));
        Assert.Equal("Fog", Name(s));
        s.Press(s.Action("guard"));
        Assert.Equal("Heavy Rain", Name(s));
        // What it does and, as somebody made it, for how long (GM5-177), but not who. It was one turn, this one.
        Assert.Equal(["For everyone in the battle", "Water spells deal 10% more damage", "Fire spells deal 10% less damage", "1 turn left"], Lines(s));
        for (var turn = 0; turn < 3 && Name(s) != "Fog"; turn++)
        {
            Assert.Equal("Heavy Rain", s.Battle.Weather!.Name);
            s.Press(s.Action("end"));
            s.Until("player");
        }
        Assert.Equal(("Fog", "Fog"), (Name(s), s.Battle.Weather!.Name));
        Assert.Equal(["For everyone in the battle", "Dark spells deal 10% more damage", "−20% Accuracy with ranged weapons"], Lines(s));
        // The next battle is in a house.
        s.Session.LeaveBattle();
        s.H.Frame();
        s.Fight([Enemy(1, "Bandit")]);
        Assert.Null(Weather(s));
        s.Session.LeaveBattle();
        s.H.Frame();
        s.Fight([Enemy(1, "Bandit")], weather: TestWeatherInBattle.Of("overcast"));
        Assert.Equal("Overcast", Name(s));
        Assert.Equal(["For everyone in the battle", "Changes nothing in battle"], Lines(s));
    }

    [Fact]
    public void ItSaysWhatItDoesUnderThePointerAndWithTheKeyboard()
    {
        using var s = In(null);
        var you = s.Battle.Find("player")!;
        s.Battle.Happened(() => s.Battle.SetWeather(you, TestWeatherInBattle.Of("gale"), 1, ControlWeather));
        s.Press(s.Action("guard"));
        Assert.False(Told(s));
        s.H.Move(s.H.Middle(s.Q(".battle-weather-name")));
        Assert.True(Told(s));
        s.H.Move(new(5, 900));
        Assert.False(Told(s));
        // The next one after the header's button; what reads the page aloud finds the words by the same id.
        s.Q("#combat-sheet-button").Focus();
        s.H.Key("Tab", "Tab");
        Assert.True(Weather(s)!.IsFocused && Told(s));
        Assert.Equal("battle-weather-does", Weather(s)!.GetAttribute("aria-describedby"));
        // It keeps the focus while the page is written anew, and gives it back as it goes.
        s.Battle.Happened(() => s.Battle.SetWeather(you, TestWeatherInBattle.Of("hail"), 3, ControlWeather));
        s.Action("end").Click();
        s.H.Frame();
        Assert.Equal("Hail", Name(s));
        Assert.True(Weather(s)!.IsFocused && Told(s));
        for (var turn = 0; turn < 5 && Weather(s) is not null; turn++)
        {
            s.Until("player");
            s.Action("end").Click();
            s.H.Frame();
        }
        Assert.Null(Weather(s));
        Assert.True(s.Q("#combat-sheet-button").IsFocused);
    }

    /// <summary>A window over the battle, to choose an item or with what was won, covers the weather as it does all of the page.</summary>
    [Fact]
    public void AWindowCoversIt()
    {
        using var s = In(TestWeatherInBattle.Of("fog"));
        void Covered(string window, bool covers)
        {
            var at = s.H.Middle(s.Q(".battle-weather-name"));
            var top = s.H.Document.HitTest(at)!.Value.Element;
            Assert.Equal((!covers, covers), (top.IsDescendantOf(Weather(s)!), top.IsDescendantOf(s.Q(window))));
            s.H.Move(new(5, 900));
            s.H.Move(at);
            Assert.Equal(!covers, Told(s));
        }
        Covered("#combat-ability-picker", covers: false);
        s.Press("#combat-item-button");
        Covered("#combat-ability-picker", covers: true);
        s.H.Key("Escape", "Escape");
        s.H.Frame();
        Covered("#combat-ability-picker", covers: false);
        foreach (var enemy in s.Battle.Fighters.Where(fighter => fighter.Side == BattleSide.Enemies))
            enemy.Sheet = enemy.Sheet with { Hp = 0 };
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 1 };
        s.Press(s.Action("attack"));
        s.H.Wait(1);
        Assert.Equal(BattleOutcome.Victory, s.Battle.Outcome);
        Covered("#combat-loot-modal", covers: true);
    }

    /// <summary>In every size of the window, in both themes: the header is no higher for it, and all it says is in the window and over the stage.</summary>
    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(1280, 720)]
    [InlineData(820, 600)]
    [InlineData(640, 600)]
    [InlineData(420, 700)]
    public void AllItSaysIsInTheWindow(int width, int height)
    {
        foreach (var theme in new[] { GameTheme.Light, GameTheme.Dark })
        {
            float High(BattleWeather? weather)
            {
                using var h = new GameUiHarness(width, height, theme: theme);
                using var s = new BattleScenes(h);
                s.Open(s.Hero());
                s.Fight([Enemy(1, "Bandit")], weather: weather);
                s.Until("player");
                if (weather is not null)
                {
                    // One somebody made: it says for how long too.
                    s.Battle.Happened(() => s.Battle.SetWeather(s.Battle.Find("player")!, weather, 12, ControlWeather));
                    s.Action("guard").Click();
                    s.H.Frame();
                    Assert.Equal("12 turns left", Lines(s)[^1]);
                    s.H.Move(s.H.Middle(s.Q(".battle-weather-name")));
                    var (label, box) = (Weather(s)!.GetBoundingClientRect(), s.Q("#battle-weather-does").GetBoundingClientRect());
                    Assert.True(box.X >= 0 && box.X + box.Width <= width && box.Y + box.Height <= height, $"{box} in {width} × {height}");
                    Assert.True(box.Y >= label.Y + label.Height);
                    Assert.True(box.Y + box.Height > s.Q("#battle-stage").GetBoundingClientRect().Y);
                    // Beside how the battle goes, over neither it nor the title.
                    foreach (var other in new[] { "#combat-outcome", "#combat-sheet-button" }.Select(id => s.Q(id).GetBoundingClientRect()))
                        Assert.True(label.X + label.Width <= other.X || other.X + other.Width <= label.X, $"{label} over {other}");
                }
                return s.Q(".combat-header").GetBoundingClientRect().Height;
            }
            var without = High(null);
            // The longest line there is, the longest name, and what a mod may have.
            foreach (var weather in new[] { TestWeatherInBattle.Of("abyssal-gloom"), TestWeatherInBattle.Of("torrential-rain"), new("x", "Storm of Embers", new() { Effects = [new EliteDamagePercent { Amount = 12.5 }, .. AttributeKeys.All.Select(key => new StatPercent { Target = key, Amount = -5 })] }) })
                Assert.Equal(without, High(weather), .01);
        }
    }

    /// <summary>GM5-177: how long a weather somebody made still lasts, as whole turns of whoever counts them (GM5-153: another of the side once its maker has fallen).</summary>
    [Fact]
    public void ItSaysForHowLongIfSomebodyMadeIt()
    {
        var (maker, foe) = (ElementScenes.Hero(), ElementScenes.Foe());
        var table = new ElementScenes.Table(ElementScenes.Rules, TestWeatherInBattle.Of("fog"), maker, ElementScenes.Friend(), foe);
        string? Lasts() => BattleTexts.WeatherLasts(table.Battle);
        Assert.Null(Lasts());
        table.Do(battle => battle.Happened(() => battle.SetWeather(maker, TestWeatherInBattle.Of("gale"), 3, ControlWeather)));
        List<string?> said = [Lasts()];
        while (table.Battle.Weather!.Id == "gale")
        {
            table.Do(battle => battle.EndTurn());
            if (said[^1] != Lasts())
                said.Add(Lasts());
        }
        Assert.Equal(["3 turns left", "2 turns left", "1 turn left", "Less than 1 turn left", null], said);
        Assert.Equal((4, maker), (maker.Turns, table.Battle.Current));
        // Its maker's fall changes nothing in the words.
        table.Do(battle => battle.Happened(() => battle.SetWeather(maker, TestWeatherInBattle.Of("gale"), 3, ControlWeather)));
        table.UntilNextTurnOf(foe);
        Assert.Equal("2 turns left", Lasts());
        ElementScenes.Hurt(maker, 1);
        table.Strike(ElementScenes.HitOf(foe, "fire"), maker);
        Assert.Equal((false, "2 turns left"), (maker.Alive, Lasts()));
        Assert.EndsWith("<span>2 turns left</span></span>", BattleMarkup.WeatherSays(table.Battle.Weather!, table.Battle), StringComparison.Ordinal);
        Assert.DoesNotContain("hero", BattleMarkup.WeatherSays(table.Battle.Weather!, table.Battle), StringComparison.Ordinal);
    }

    [Fact]
    public void EveryKindIsSaidInPlainWords()
    {
        var said = new Dictionary<string, string[]>
        {
            ["clear"] = ["Changes nothing in battle"],
            ["overcast"] = ["Changes nothing in battle"],
            ["light-rain"] = ["Water spells deal 5% more damage", "Fire spells deal 5% less damage"],
            ["heavy-rain"] = ["Water spells deal 10% more damage", "Fire spells deal 10% less damage"],
            ["torrential-rain"] = ["Water spells deal 20% more damage", "Fire spells deal 20% less damage"],
            ["thunderstorm"] = ["Lightning spells deal 20% more damage", "Water spells deal 10% more damage", "−15% Accuracy with ranged weapons"],
            ["fog"] = ["Dark spells deal 10% more damage", "−20% Accuracy with ranged weapons"],
            ["gale"] = ["Wind spells deal 15% more damage", "−20% Accuracy with ranged weapons"],
            ["snowfall"] = ["Ice spells deal 10% more damage", "Fire spells deal 5% less damage"],
            ["blizzard"] = ["Ice spells deal 25% more damage", "Fire spells deal 15% less damage", "−5% Speed", "−5% Dexterity"],
            ["drought"] = ["Fire spells deal 15% more damage", "Earth spells deal 10% more damage", "Ice and Water spells deal 15% less damage"],
            ["sandstorm"] = ["Earth spells deal 15% more damage", "Wind spells deal 10% more damage", "−15% Accuracy"],
            ["hail"] = ["Ice and Earth spells deal 10% more damage", "−10% Accuracy with ranged weapons"],
            ["frost"] = ["Ice spells deal 10% more damage", "Water spells deal 10% less damage"],
            ["ashfall"] = ["Fire spells deal 10% more damage", "Earth spells deal 5% more damage", "Water spells deal 5% less damage", "Nature spells deal 10% less damage"],
            ["heavy-ash"] = ["Fire spells deal 20% more damage", "Earth spells deal 15% more damage", "Water spells deal 15% less damage", "Nature spells deal 20% less damage"],
            ["abyssal-gloom"] = ["Dark, Death and Blood spells deal 10% more damage", "Holy spells deal 10% less damage"],
            ["spore-bloom"] = ["Nature spells deal 15% more damage", "+15% healing received"],
            ["marsh-miasma"] = ["Death spells deal 15% more damage", "Nature spells deal 10% more damage", "−15% healing received"],
            ["mana-storm"] = ["Spells deal 30% more damage", "Spells cost 20% less Mana", "Spells miss 5% of the time"],
            ["aurora"] = ["Holy spells deal 15% more damage", "Ice spells deal 10% more damage", "Spells cost 10% less Mana"],
            ["blood-moon"] = ["Blood spells deal 20% more damage", "Dark spells deal 15% more damage", "Holy spells deal 15% less damage"],
            ["starfall"] = ["Spells deal 10% more damage"],
        };
        Assert.Equal(TestWeatherInBattle.Kinds.Keys, said.Keys);
        using var s = new BattleScenes();
        Assert.All(said, kind => Assert.Equal(kind.Value, BattleTexts.Weather(TestWeatherInBattle.Of(kind.Key), s.Rules)));
    }

    /// <summary>What only a mod's kind has: every spell's percentage beside an element's (the two are added), and each effect a weather may hold.</summary>
    [Fact]
    public void AModsKindIsSaidToo()
    {
        Assert.Equal(["Fire spells deal 25% more damage", "Ice spells deal the usual damage", "All other spells deal 10% more damage"],
            Says(new() { EverySpellDamage = 10, SpellDamage = new Dictionary<string, double> { ["ice"] = -10, ["fire"] = 15, ["wind"] = 0 } }));
        Assert.Equal(["Spells deal 12.5% less damage"], Says(new() { EverySpellDamage = -12.5 }));
        var words = new Dictionary<Effect, string>
        {
            [new StatPercent { Target = "luck", Amount = 5 }] = "+5% Luck",
            [new AllStatsPercent { Amount = -5 }] = "−5% to every attribute",
            [new StatPermanentPercent { Target = "strength", Amount = 5 }] = "+5% Strength",
            [new DefensePercent { Target = "evasion", Amount = -30 }] = "−30% Evasion",
            [new DefensePermanentPercent { Target = "armor", Amount = 5 }] = "+5% Armor",
            [new WeaponHitPercent { WeaponType = "melee", Amount = 10 }] = "+10% Accuracy with melee weapons",
            [new CritChancePercent { Amount = 5 }] = "+5% critical hit chance",
            [new CritDamagePercent { Amount = 5 }] = "+5% critical damage",
            [new ArmorPiercePercent { Amount = 5 }] = "Weapon attacks ignore 5% of Armor",
            [new OutgoingAttackDamagePercent { Amount = -5 }] = "Attacks and spells deal 5% less damage",
            [new OutgoingAttackDamagePercent { Amount = 5, AttackKinds = ["ranged"] }] = "+5% ranged damage dealt",
            [new OutgoingAttackDamagePercent { Amount = 5, AttackKinds = ["melee", "ranged"] }] = "+5% weapon damage dealt",
            [new EliteDamagePercent { Amount = 5 }] = "+5% damage to bosses, Empowered and Sparkling enemies",
            [new IncomingWeaponDamagePercent { Amount = 5 }] = "+5% weapon damage taken",
            [new IncomingSpellDamagePercent { Amount = 5 }] = "+5% spell damage taken",
            [new IncomingSpellDamagePercent { Amount = 5, Element = "holy" }] = "+5% Holy spell damage taken",
            [new IncomingSpellMissChance { Amount = 5 }] = "Spells miss 5% of the time",
            [new IncomingRaceDamagePercent { Amount = 5, RaceIds = ["dark-elf"] }] = "Damage taken from Dark Elf +5%",
            [new ElementResistancePercent { Amount = 5, Elements = ["fire", "ice"] }] = "+5% Fire and Ice resistance",
            [new SpellPowerPercent { Amount = 5 }] = "+5% spell power",
            [new SpellPowerPercent { Amount = 5, Element = "wind" }] = "+5% power for Wind spells",
            [new SpellCostPercent { Amount = -5, Element = "fire" }] = "Fire spells cost 5% more Mana",
            [new HealingReceivedPercent { Amount = 5 }] = "+5% healing received",
        };
        // (Every kind a weather may hold; what does more isn't said, since it does nothing.)
        Assert.Equal(BattleStatus.Kinds.OrderBy(kind => kind.Name), words.Keys.Select(effect => effect.GetType()).Append(typeof(StatPercent)).Append(typeof(WeaponHitPercent)).Distinct().OrderBy(kind => kind.Name));
        Assert.Equal(words.Values, Says(new() { Effects = [.. words.Keys, new TurnStartAp { Amount = 1 }] }));
    }
}
