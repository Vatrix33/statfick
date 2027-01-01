using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Figures;
using Statventure.Game.Random;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Session;
using Statventure.Game.Sounds;
using Statventure.Packs;
using Statventure.UI.Dom;
using Statventure.UI.Style;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The battle's screen (GM5 step C2; Docs/Game/Combat.md, "How it works"): the page over a battle, its targets and
/// actions with the reason why one can't be done, the pickers, the question after damage, the rewards, Dev Mode's combat
/// test, whoever acts by itself. The rules' own numbers are the battle tests'; what the sheet and the inventory lock is
/// <see cref="BattleLockTests"/>'.
/// </summary>
public class BattleScreenTests
{
    static BattleScenes Opened(IReadOnlyList<string>? pack = null)
    {
        var s = new BattleScenes();
        s.Open(s.Hero(pack));
        return s;
    }

    /// <summary>The open hero's turn against two, the first of them close to falling.</summary>
    static BattleScenes Two(IReadOnlyList<string>? pack = null, double draw = 0.01)
    {
        var s = Opened(pack);
        s.Fight([Enemy(1, "Bandit"), Enemy(2, "Archer")], draw);
        s.Until("player");
        return s;
    }

    static string? Why(BattleScenes s, string action) => s.Action(action) is var button && button.HasAttribute("disabled") ? button.GetAttribute("title") ?? "no reason" : null;

    static bool Open(BattleScenes s, string id) => s.H.Ui.Windows.Layers.Any(layer => layer.Id == id);

    // ---------- The page ----------

    [Fact]
    public void ABattleEnteredTakesTheSheetsPlaceBegunAndOneLeftGivesItBack()
    {
        using var s = Opened();
        var body = s.H.Document.Body;
        Assert.True(s.Q("#combat-view").Hidden);
        Assert.False(s.Screen.Showing);
        s.Q("#combat-view").SetAttribute("data-was", "here");
        s.H.Document.ScrollPosition = new Vector2(0, 300);

        var battle = s.Fight([Enemy(1, "Bandit")]);
        Assert.True(s.Screen.Showing && !s.Q("#combat-view").Hidden && body.HasClass("in-combat-view"));
        Assert.Equal(Vector2.Zero, s.H.Document.ScrollPosition);
        Assert.Equal(1, s.Events.OfType<BattleBegan>().Count());
        Assert.NotNull(battle.Current);
        // The sheet's page is gone, its rail's room too.
        Assert.Equal(0, s.Q("#page-title").OffsetWidth);
        Assert.Equal(12, s.Q("#combat-view").OffsetLeft);

        s.Session.LeaveBattle();
        s.H.Frame();
        Assert.False(s.Screen.Showing || body.HasClass("in-combat-view"));
        Assert.Empty(s.H.Document.QuerySelectorAll("[data-combat-target]"));
        Assert.True(s.Q("#page-title").OffsetWidth > 0);
    }

    [Fact]
    public void TheRulesBelowSayWhatIsTrueNow()
    {
        using var s = Opened();
        var rules = s.Text(".combat-rules");
        Assert.Contains("Enemies go on while you are on your character sheet or in a window.", rules);
        Assert.EndsWith("Equipment and attributes can't be changed during a battle.", rules);
        Assert.DoesNotContain("pauses enemy actions", rules);
        Assert.DoesNotContain("always hit", rules);
    }

    [Fact]
    public void AWindowTooLowForTheBattleShowsItFromItsTop()
    {
        using var s = new BattleScenes(1440, 500);
        s.Open(s.Hero());
        var document = s.H.Document;
        document.ScrollPosition = new Vector2(0, 200);
        s.Fight([Enemy(1, "Bandit")]);
        Assert.Equal(Vector2.Zero, document.ScrollPosition);
        document.ScrollPosition = new Vector2(0, 200);
        Assert.Equal(200, document.ScrollPosition.Y);
        s.Q("#combat-sheet-button").Click();
        s.H.Frame();
        Assert.Equal(Vector2.Zero, document.ScrollPosition);
    }

    [Fact]
    public void ABattleThatHasBegunIsShownAsItStands()
    {
        // As one taken from a save is (step A11): not begun a second time.
        using var s = Opened();
        var battle = new Battle(s.Rules, [s.You, Enemy(1, "Bandit")], () => 0.5);
        battle.Start();
        var turns = battle.Fighters.Sum(fighter => fighter.Turns);
        s.Session.EnterBattle(battle);
        s.H.Frame();
        Assert.Empty(s.Events);
        Assert.Equal(turns, battle.Fighters.Sum(fighter => fighter.Turns));
        Assert.Equal(battle.Current!.Name, s.Text("#battle-turn-list .is-now .battle-turn-name"));

        // One that stands at an enemy's turn goes on from there.
        s.Session.LeaveBattle();
        battle = new Battle(s.Rules, [s.You, Enemy(1, "Bandit")], () => 0.5);
        battle.Start();
        while (battle.Current!.IsHero)
            battle.EndTurn();
        var chosen = Mind.Choices(battle)[0];
        s.Session.EnterBattle(battle);
        s.Wait();
        Assert.Equal(chosen.Key, battle.Find("enemy-1")!.Memory.History.Single().Key);
    }

    [Fact]
    public void TheTurnListHasWhoActsNowAndTheTenNext()
    {
        using var s = Two();
        var items = s.Q("#battle-turn-list").ElementChildren.ToList();
        Assert.Equal(11, items.Count);
        Assert.Equal(["Now", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10"], items.Select(item => item.ElementChildren.Last().TextContent));
        Assert.Equal(s.Battle.Forecast(10).Prepend("player").Select(id => s.Battle.Find(id)!.Name), items.Select(item => item.ElementChildren.ElementAt(1).TextContent));
        Assert.True(items[0].HasClass("is-now") && items[0].HasClass("team-ally"));
        Assert.All(items.Skip(1), item => Assert.False(item.HasClass("is-now")));
        Assert.All(items, item => Assert.Equal(item.ElementChildren.ElementAt(1).TextContent != "You", item.HasClass("team-enemy")));
    }

    [Theory]
    [InlineData("You", "Y")]
    [InlineData("Bandit Captain", "BC")]
    [InlineData("Goblin 2", "G2")]
    [InlineData("Highway Bandit 12", "H12")]
    [InlineData("ysolde the Unforgiving", "YT")]
    [InlineData("  ", "")]
    public void APortraitHasTheFirstLettersOrTheNumber(string name, string initials) => Assert.Equal(initials, BattleMarkup.Initials(name));

    [Fact]
    public void PlatesAndCardsShowTheFightersAsTheyAre()
    {
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit"), Enemy(2, "Wyrm", traits: new() { Boss = true }), Enemy(3, "Imp", traits: new() { Sparkling = true })]);
        s.Until("player");
        Assert.Equal(["player", "ally-1", "enemy-1", "enemy-2", "enemy-3"], s.Q("#battle-field").ElementChildren.Select(actor => actor.GetAttribute("data-combat-target")));
        Assert.Equal(["player", "ally-1"], s.Q("#combat-player").ElementChildren.Select(card => card.GetAttribute("data-combat-target")));
        var (you, mira) = (s.Actor("player"), s.Actor("ally-1"));
        Assert.True(you.HasClass("team-ally") && you.HasClass("is-current") && !mira.HasClass("is-current"));
        Assert.True(s.Actor("enemy-2").HasClass("is-unique") && s.Actor("enemy-3").HasClass("is-sparkling") && !s.Actor("enemy-1").HasClass("is-unique"));
        Assert.True(s.Actor("enemy-1").HasClass("team-enemy") && s.Actor("enemy-1").HasClass("is-targeted"));

        // Hurt to a third: the bar, red below, the numbers on the card and in the words for a screen reader.
        var hero = s.Battle.Find("player")!;
        UiElement Bar(UiElement actor, string kind) => actor.Descendants().Single(e => e.HasClass("battle-bar") && e.HasClass(kind));
        hero.Sheet = hero.Sheet with { Hp = (int)(hero.MaxHp!.Value * .4) };
        s.Press(you);
        Assert.False(Bar(you, "hp").HasClass("is-low"));
        hero.Sheet = hero.Sheet with { Hp = (int)(hero.MaxHp!.Value * .25), Mana = 47 };
        s.Press(you);
        Assert.True(Bar(you, "hp").HasClass("is-low"));
        Assert.False(Bar(mira, "hp").HasClass("is-low"));
        Assert.StartsWith("scalex(0.2", Bar(you, "hp").ElementChildren.Single().GetStyle("transform"));
        Assert.Equal("scalex(0.5)", Bar(you, "mp").ElementChildren.Single().GetStyle("transform"));
        Assert.DoesNotContain(s.Actor("enemy-1").Descendants(), e => e.HasClass("mp"));
        Assert.Equal($"Target You, {hero.Sheet.Hp} of {hero.MaxHp} HP, 47 of 94 Mana", you.GetAttribute("aria-label"));
        Assert.Equal("Target Bandit", s.Actor("enemy-1").GetAttribute("aria-label"));
        var card = s.Q("#combat-player [data-combat-target=\"player\"]");
        Assert.Contains($"HP {hero.Sheet.Hp} / {hero.MaxHp}", card.TextContent);
        Assert.Contains("Mana 47 / 94", card.TextContent);
        Assert.Contains("Human · Level 30", card.TextContent);
        Assert.Contains("Elf · Level 28", s.Q("#combat-player [data-combat-target=\"ally-1\"]").TextContent);
        Assert.Equal((hero.Sheet.Hp.ToString(), hero.MaxHp.ToString()), (card.Descendants().First(e => e.Tag == "progress").GetAttribute("value"), card.Descendants().First(e => e.Tag == "progress").GetAttribute("max")));
    }

    [Fact]
    public void WhatIsOnAFighterStandsOverItAndOnTheCardWithItsTurnsLeft()
    {
        using var s = Two([Barkskin, Health]);
        s.Press(s.Actor("player"));
        s.Use(Barkskin);
        s.Press(s.Action("guard"));
        UiElement[] Icons(string id) => [.. s.Actor(id).Descendants().Where(e => e.HasClass("battle-status"))];
        string Card() => s.Q("#combat-player .combat-buffs").TextContent;
        Assert.Equal(["battle-status kind-buff", "battle-status kind-guard"], Icons("player").Select(e => e.ClassName));
        Assert.Equal(["Barkskin Tonic · 3 turns", "Guard"], Icons("player").Select(e => e.GetAttribute("title")));
        Assert.Equal("Barkskin Tonic · 3 turns · Guard", Card());
        Assert.Equal(Card(), s.Q("#combat-player .combat-buffs").GetAttribute("title"));

        // What hasn't changed isn't made anew: the pointer may rest on it.
        var icon = Icons("player")[0];
        s.Press(s.Actor("enemy-2"));
        Assert.Same(icon, Icons("player")[0]);

        // Each of the hero's turns takes one; the stance goes as the next begins; the last is one turn, not "1 turn(s)".
        var hero = s.Battle.Find("player")!;
        void Turn()
        {
            var turns = hero.Turns;
            s.Press(s.Action("end"));
            while (hero.Turns == turns)
                s.Wait();
        }
        Turn();
        Assert.Equal("Barkskin Tonic · 2 turns", Card());
        Turn();
        Assert.Equal("Barkskin Tonic · 1 turn", Card());
        Turn();
        Assert.Empty(s.H.Document.QuerySelectorAll("#combat-player .combat-buffs"));

        // Six icons at most; each kind its own.
        var foe = s.Battle.Find("enemy-1")!;
        foe.Effects = [new("stun", "Stunned", new BattleEffect.Stun()) { Ends = foe.Turns + 2 }, new("evade", "Evade", new BattleEffect.Stanced(Stance.Evade)), new("trap", "Spring Trap", new BattleEffect.Trap(TrapKind.Spring, 1, 1, 1)),
            new("weak", "Weak", new BattleEffect.DamagePercent(-20)), new("strong", "Strong", new BattleEffect.DamagePercent(20)), new("a", "A", new BattleEffect.DamagePercent(20)), new("b", "B", new BattleEffect.DamagePercent(20))];
        s.Press(s.Actor("enemy-1"));
        Assert.Equal(["stun", "evade", "trap", "debuff", "buff", "buff"], Icons("enemy-1").Select(e => e.ClassName.Replace("battle-status kind-", "", StringComparison.Ordinal)));
        Assert.Equal("Spring Trap · Armed", Icons("enemy-1")[2].GetAttribute("title"));
        Assert.True(s.Actor("enemy-1").HasClass("is-stunned"));
    }

    [Fact]
    public void AFallenEnemyIsGoneAndTheOthersKeepTheirPlacesAFallenCompanionStays()
    {
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit", vitality: 1), Enemy(2, "Archer")], draw: 0.01);
        s.Until("player");
        var (archer, hero) = (s.Actor("enemy-2"), s.Q("#combat-player [data-combat-target=\"player\"]"));
        s.Battle.Find("ally-1")!.Sheet = s.Battle.Find("ally-1")!.Sheet with { Hp = 0 };
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 1 };
        // Who lies there can't be chosen: the one chosen before stays the target.
        s.Press(archer);
        s.Press("#combat-player [data-combat-target=\"ally-1\"]");
        Assert.True(archer.HasClass("is-targeted"));
        s.Press(s.Actor("enemy-1"));
        s.Press(s.Action("attack"));
        Assert.Contains(s.Events, e => e is Fell { Fighter: "enemy-1" });
        Assert.Equal(["player", "ally-1", "enemy-2"], s.Q("#battle-field").ElementChildren.Select(actor => actor.GetAttribute("data-combat-target")));
        // The same elements as before, so nothing that moves or has the focus begins anew.
        Assert.Same(archer, s.Actor("enemy-2"));
        Assert.Same(hero, s.Q("#combat-player [data-combat-target=\"player\"]"));
        // Its place stays free, as on the old stage (its capture "fallen").
        var place = BattlePlaces.Of(BattleSide.Enemies, [1, 1], s.Q("#battle-stage").ClientWidth, s.Q("#battle-stage").ClientHeight)[1];
        Assert.Equal(place.Left, float.Parse(archer.GetStyle("left")!.Replace("px", "", StringComparison.Ordinal), System.Globalization.CultureInfo.InvariantCulture), 2);
        // The one left is the target now; the companion lies there.
        Assert.True(archer.HasClass("is-targeted"));
        var mira = s.Actor("ally-1");
        Assert.True(mira.HasClass("is-fallen") && mira.HasAttribute("disabled"));
        Assert.Equal("Mira Fenwick, 0 of 219 HP, 148 of 148 Mana, fallen", mira.GetAttribute("aria-label"));
    }

    [Fact]
    public void ASummonHasACardWhileItStands()
    {
        using var s = Opened();
        var wolf = new Fighter("summon-1", "Grey Wolf", BattleSide.Party, Enemy(9, "").Sheet) { SummonedBy = "player" };
        s.Fight([wolf, Enemy(1, "Bandit")]);
        s.Until("player");
        Assert.True(s.Actor("summon-1").HasClass("is-summoned") && !s.Actor("player").HasClass("is-summoned"));
        Assert.Contains("Summoned ally", s.Q("#combat-player [data-combat-target=\"summon-1\"]").TextContent);
        wolf.Sheet = wolf.Sheet with { Hp = 0 };
        s.Press(s.Actor("player"));
        Assert.Empty(s.H.Document.QuerySelectorAll("[data-combat-target=\"summon-1\"]"));
    }

    /// <summary>The window made smaller and the Tab key pressed at once: the focus goes to a fighter who is still where the wider stage had them, and the stage stays where it is.</summary>
    [Fact]
    public void TheStageStaysInItsPlaceWhereverTheFocusGoes()
    {
        using var b = new BattleScenes(1120, 700, played: true);
        b.Open(b.Hero());
        b.Fight(Enumerable.Range(1, 30).Select(number => BattleScenes.Enemy(number, $"Bandit {number}")));
        b.H.Wait(1);
        b.Actor("enemy-29").Focus();
        // (The stage hears of its new size a frame later, and the fighters take 0.4 s.)
        b.H.Document.SetViewport(820, 600);
        b.H.Frame();
        b.H.Frame();
        var beyond = 0;
        foreach (var number in Enumerable.Range(1, 10))
        {
            b.H.Key("Tab", "Tab");
            var (stage, actor, log) = (b.Q("#battle-stage"), b.H.Document.FocusedElement!.GetBoundingClientRect(), b.Q("#battle-log").GetBoundingClientRect());
            beyond += actor.X > stage.GetBoundingClientRect().Right ? 1 : 0;
            Assert.Equal((0, 0), (stage.ScrollLeft, stage.ScrollTop));
            Assert.Equal(stage.GetBoundingClientRect().X + 1, log.X, 1f);
        }
        Assert.True(beyond > 0);
    }

    /// <summary>
    /// GM5-133: a golem comes to the hero's aid (Titanfall) where one of its name stands already, on the other side or on theirs. From then on it
    /// has its number wherever its name is shown; what the log told before stays as it was told.
    /// </summary>
    [Theory]
    [InlineData(BattleSide.Enemies)]
    [InlineData(BattleSide.Party)]
    public void WhoeverStoodThereAloneHasANumberOnceAnotherOfItsNameComes(BattleSide side)
    {
        const string golem = "Steelguard Golem", titanfall = "artifact-titanfall-artifact";
        using var s = new BattleScenes();
        // Nobody falls: they have all the HP they need.
        var (sheet, stands) = (s.Hero([titanfall, Health], weapon: Rebuke, vitality: 900), Enemy(9, "", vitality: 900).Sheet);
        s.Open(sheet with { Gear = sheet.Gear! with { Equipment = sheet.Gear.Equipment with { Artifact1 = titanfall } } });
        var first = side == BattleSide.Enemies ? Enemy(1, golem, strength: 120, vitality: 900) : new Fighter("summon-9", golem, side, stands) { SummonedBy = "player" };
        var rules = new BattleRules(s.Rules.Items, s.Rules.Sheets) { Elements = s.Rules.Elements, Creature = id => id == "steelguard-golem-level-35" ? new(id, golem, stands, FighterTraits.None) : null };
        s.Fight(side == BattleSide.Enemies ? [first] : [first, Enemy(1, "Bandit", strength: 120, vitality: 900)], rules: rules);
        var hero = s.Battle.Find("player")!;
        // Every blow is the hero's.
        hero.Effects = [new("taunt", "Taunt", new BattleEffect.Held(new TauntChance { Amount = 100 }))];

        // Whatever happens until something has, nobody answering a blow.
        void Go(Func<bool> until)
        {
            for (var i = 0; i < 200 && !until(); i++)
                if (s.Battle.Waiting is not null)
                    s.Press("#combat-reaction-decline");
                else if (s.Battle.Current!.IsHero)
                    s.Press(s.Action("end"));
                else
                    s.Wait();
            Assert.True(until());
        }
        // Everything that shows a fighter's name, but for the card's.
        void Called(Fighter who, string name, string initials)
        {
            var plate = s.Actor(who.Id);
            Assert.Equal((name, name), (plate.GetAttribute("title"), plate.Descendants().Single(e => e.HasClass("battle-actor-name")).TextContent));
            Assert.Matches($"^Target {name}(,|$)", plate.GetAttribute("aria-label"));
            var turns = s.Q("#battle-turn-list").ElementChildren.Where(turn => turn.ElementChildren.First().GetAttribute("data-face") == who.Id).ToList();
            Assert.NotEmpty(turns);
            Assert.All(turns, turn => Assert.Equal((initials, name), (turn.ElementChildren.First().TextContent, turn.ElementChildren.ElementAt(1).TextContent)));
        }
        void Carded(string id, string name, string initials)
        {
            var card = s.Q($"#combat-player [data-combat-target=\"{id}\"]");
            Assert.Equal(($"Target {name}", name, initials), (card.GetAttribute("aria-label"), card.Descendants().Single(e => e.Tag == "h2").TextContent, card.Descendants().Single(e => e.HasClass("battle-initials")).TextContent));
        }
        void Aimed(string name)
        {
            Go(() => s.Battle.Current == hero && s.Battle.Waiting is null);
            s.Press(s.Actor(first.Id));
            s.Press("#combat-item-button");
            Assert.EndsWith($" · {name} targeted", s.Text("#combat-picker-resources"));
            s.Press("#combat-ability-picker .modal-close");
        }
        List<string> Log() => [.. s.Q("#battle-log-history").ElementChildren.Select(line => line.TextContent)];

        Aimed(golem);
        Called(first, golem, "SG");
        if (side == BattleSide.Party)
            Carded(first.Id, golem, "SG");
        Go(() => Log().Contains($"{golem}'s turn — 5 AP."));
        Assert.Empty(s.Events.OfType<Summoned>());

        // The next blow that hurts the hero brings the other one.
        hero.Sheet = hero.Sheet with { Hp = (int)(hero.MaxHp!.Value / 2) + 1 };
        Go(() => s.Events.OfType<Summoned>().Any());
        var second = s.Battle.Find("summon-1")!;
        Called(first, golem + " 1", "S1");
        Called(second, golem + " 2", "S2");
        Carded(second.Id, golem + " 2", "S2");
        if (side == BattleSide.Party)
            Carded(first.Id, golem + " 1", "S1");
        else
        {
            Assert.EndsWith($" power to {golem} 1?", s.Text("#combat-reaction-description"));
            Assert.StartsWith($"{golem} 1's turn · ", s.Text("#combat-turn-status"));
        }
        Assert.Equal((1, 0), (Log().Count(line => line == $"You summon {golem} 2 with Titanfall."), Log().Count(line => line == $"{golem} 1's turn — 5 AP.")));
        Assert.Contains($"{golem}'s turn — 5 AP.", Log());

        hero.Sheet = hero.Sheet with { Hp = (int)hero.MaxHp.Value };
        Go(() => Log().Contains($"{golem} 1's turn — 5 AP.") && Log().Contains($"{golem} 2's turn — 5 AP."));
        Assert.Contains($"{golem}'s turn — 5 AP.", Log());
        Aimed(golem + " 1");
    }

    [Fact]
    public void ANarrowStageHasTheSmallTurnListAndTheFightersMove()
    {
        using var s = new BattleScenes(820, 600);
        s.Open(s.Hero());
        s.Fight([Enemy(1, "Bandit")]);
        var stage = s.Q("#battle-stage");
        Assert.False(stage.HasClass("is-compact"));
        Assert.Equal("150px", stage.GetStyle("--turn-width"));
        var left = s.Actor("enemy-1").GetStyle("left");
        stage.SetAttribute("style", "width: 700px");
        s.H.Frame();
        s.H.Frame();
        Assert.True(stage.HasClass("is-compact"));
        Assert.Equal("58px", stage.GetStyle("--turn-width"));
        Assert.NotEqual(left, s.Actor("enemy-1").GetStyle("left"));
    }

    // ---------- Targets and actions ----------

    [Fact]
    public void TheFirstEnemyIsTheTargetUntilAnotherIsPressedOnTheStageOrOnACard()
    {
        using var s = Two();
        string Targets() => string.Join(" ", s.H.Document.QuerySelectorAll("[data-combat-target].is-targeted").Select(e => e.GetAttribute("data-combat-target")));
        Assert.Equal("enemy-1", Targets());
        s.Press(s.Actor("enemy-2"));
        Assert.Equal("enemy-2", Targets());
        Assert.Equal(("true", "false"), (s.Actor("enemy-2").GetAttribute("aria-pressed"), s.Actor("enemy-1").GetAttribute("aria-pressed")));
        s.Press(s.Action("attack"));
        Assert.Contains(s.Events, e => e is AttackBegan { Target: "enemy-2" });

        // The hero, by the card: with the pointer, with Enter and with Space. The page doesn't scroll by the Space.
        var card = s.Q("#combat-player [data-combat-target=\"player\"]");
        s.Press(card);
        Assert.Equal("player player", Targets());
        foreach (var key in new[] { ("Enter", "Enter"), (" ", "Space") })
        {
            s.Press(s.Actor("enemy-1"));
            card.Focus();
            Assert.False(s.H.Key(key.Item1, key.Item2));
            s.H.Frame();
            Assert.Equal("player player", Targets());
        }
        s.Press(s.Actor("enemy-1"));
        card.Focus();
        s.H.Key("a", "KeyA");
        Assert.Equal("enemy-1", Targets());
    }

    /// <summary>A turn ended by the keyboard: the button greys out and loses the focus, and has it again when the player acts next (GM5-73).</summary>
    [Theory]
    [InlineData("#combat-actions [data-action=end]")]
    [InlineData("#combat-item-button")]
    [InlineData("#combat-spell-button")]
    public void TheBarsButtonHasTheFocusAgainOnThePlayersNextTurn(string selector)
    {
        using var s = Two();
        var button = s.Q(selector);
        void PlayOn()
        {
            Assert.False(s.Battle.Current!.IsHero);
            for (var i = 0; i < 50 && !s.Battle.Current!.IsHero; i++)
                s.Wait();
            Assert.True(s.Battle.Current!.IsHero);
        }
        void End()
        {
            button.Focus();
            // A fast hero can have two turns in a row: the button isn't grey between them, and keeps the focus.
            while (s.Battle.Current!.IsHero)
            {
                Assert.Same(button, s.H.Document.FocusedElement);
                if (button == s.Action("end"))
                    s.H.Key("Enter", "Enter");
                else
                    s.Action("end").Click();
            }
            // The frame that writes the bar, and the one after it, which takes the focus from what can't have it.
            s.H.Frame();
            s.H.Frame();
            Assert.Null(s.H.Document.FocusedElement);
        }

        End();
        PlayOn();
        Assert.Same(button, s.H.Document.FocusedElement);

        // What the player went to in the meantime keeps it, and the button doesn't take it later either.
        End();
        var card = s.Q("#combat-player [data-combat-target=\"player\"]");
        card.Focus();
        PlayOn();
        Assert.Same(card, s.H.Document.FocusedElement);
        card.Blur();
        s.Actor("enemy-2").Click();
        s.H.Frame();
        Assert.Null(s.H.Document.FocusedElement);

        // A battle that is over leaves nothing to the next.
        End();
        s.Session.LeaveBattle();
        s.H.Frame();
        s.H.Document.FocusedElement?.Blur();
        s.Fight([Enemy(1, "Bandit")]);
        while (!s.Battle.Current!.IsHero)
            s.Wait();
        Assert.Null(s.H.Document.FocusedElement);
    }

    /// <summary>A window opened while the enemies act: the bar's button doesn't take the focus behind it, where a key would press it unseen, but has it once the window is closed.</summary>
    [Fact]
    public void TheBarsButtonHasTheFocusAgainOnlyOnceNoWindowIsOpen()
    {
        using var s = Two();
        var end = s.Action("end");
        end.Focus();
        while (s.Battle.Current!.IsHero)
            s.H.Key("Enter", "Enter");
        s.H.Frame();
        s.H.Frame();
        Assert.Null(s.H.Document.FocusedElement);
        var window = s.H.Layer("over-the-battle");
        s.H.Ui.Windows.Open(window);
        s.H.Frame();
        // The pointer pressed where nothing takes the focus.
        s.H.Document.FocusedElement!.Blur();
        while (!s.Battle.Current!.IsHero)
            s.Wait();
        Assert.False(end.IsDisabled);
        Assert.Null(s.H.Document.FocusedElement);
        s.H.Ui.Windows.Close(window);
        Assert.Same(end, s.H.Document.FocusedElement);
    }

    [Fact]
    public void EveryActionDoesWhatItSaysAndPaysForIt()
    {
        using var s = Two([Health]);
        Assert.Equal(["Attack2 AP", "Guard2 AP", "Evade2 AP", "Meditate4 AP", "Run1 AP", "End turnFinish acting"],
            s.Q("#combat-actions").ElementChildren.Select(button => button.TextContent[1..]));
        Assert.Equal(("5 / 5", "Your turn · 5 / 5 AP", "Combat active"), (s.Text("#combat-ap"), s.Text("#combat-turn-status"), s.Text("#combat-outcome")));
        Assert.Equal(s.Battle.LoadoutOf(s.Battle.Current!).Primary.Name, s.Text("#combat-equipped-weapon"));
        s.Press(s.Action("guard"));
        Assert.Equal(Stance.Guard, s.Battle.Current!.Stance);
        Assert.Equal(("3 / 5", "Your turn · 3 / 5 AP"), (s.Text("#combat-ap"), s.Text("#combat-turn-status")));
        s.Press(s.Action("evade"));
        Assert.Equal((Stance.Evade, 1.0), (s.Battle.Current!.Stance, s.Battle.ActionPoints));
        s.Press(s.Action("end"));
        s.Until("player");
        s.Press(s.Action("meditate"));
        Assert.Contains(s.Events, e => e is Meditated { Fighter: "player" });
        // The draw 0.01 gets away.
        s.Press(s.Action("run"));
        Assert.Equal(BattleOutcome.Escaped, s.Battle.Outcome);
    }

    [Fact]
    public void WhatCantBeDoneIsGreyAndSaysWhy()
    {
        using var s = Two([Barkskin]);
        string[] all = ["attack", "guard", "evade", "meditate", "run", "end"];
        Assert.All(all, action => Assert.Null(Why(s, action)));
        Assert.All(all, action => Assert.False(s.Action(action).HasAttribute("title")));

        s.Press(s.Action("guard"));
        Assert.Equal("You need 4 AP, you have 3", Why(s, "meditate"));
        Assert.Null(Why(s, "attack"));
        s.Press(s.Action("evade"));
        Assert.Equal(["You need 2 AP, you have 1", "You need 2 AP, you have 1", "You need 2 AP, you have 1", "You need 4 AP, you have 1", null, null], all.Select(action => Why(s, action)));
        // The spells and the items stay open to be read; each entry says what it needs.
        Assert.False(s.Q("#combat-spell-button").HasAttribute("disabled") || s.Q("#combat-item-button").HasAttribute("disabled"));

        // One of the party: what strikes needs an enemy, before it needs Action Points.
        s.Press(s.Actor("player"));
        Assert.Equal("Choose an enemy", Why(s, "attack"));

        // A grey button does nothing, pressed by the pointer or by the page.
        var before = s.Events.Count;
        s.Press(s.Action("meditate"));
        s.Action("meditate").Click();
        Assert.Equal(before, s.Events.Count);

        // Nothing left: only the turn's end.
        s.Use(Barkskin);
        Assert.Equal("You need 1 AP, you have 0", Why(s, "run"));
        Assert.Null(Why(s, "end"));

        // Somebody else's turn.
        s.Theirs();
        Assert.All(all, action => Assert.Equal("It isn't your turn", Why(s, action)));
        Assert.Equal("It isn't your turn", s.Q("#combat-spell-button").GetAttribute("title"));
        Assert.True(s.Q("#combat-spell-button").HasAttribute("disabled") && s.Q("#combat-item-button").HasAttribute("disabled"));
        Assert.Equal($"{s.Battle.Current!.Name}'s turn · 5 / 5 AP", s.Text("#combat-turn-status"));
        s.Until("player");
        Assert.All(all.Except(["attack"]), action => Assert.Null(Why(s, action)));
        Assert.False(s.Q("#combat-item-button").HasAttribute("title"));
    }

    [Fact]
    public void WhoIsRootedReadsWhyTheyCantFleeAndAnotherCanTry()
    {
        // GM5 step A6: the elements' statuses are the game's data, which the screen hands to the rules.
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit"), Enemy(2, "Archer")], draw: 0.01);
        s.Until("player");
        void Put(string by, string on, string element, string status)
        {
            s.Battle.Happened(() => s.Battle.StrikeWith(ElementScenes.HitOf(s.Battle.Find(by)!, element, 5), [s.Battle.Find(on)!], new(ElementScenes.Sure(status, 9))));
            s.Press(s.Actor("enemy-1"));
        }
        Assert.Null(Why(s, "run"));
        s.Battle.Find("player")!.Effects = [new("weak", "Weak", new BattleEffect.DamagePercent(-20))];
        Put("enemy-1", "player", "nature", "rooted");
        Assert.Equal("You can't flee while Rooted", Why(s, "run"));
        Assert.Contains("Rooted · 9 turns", s.Text("#combat-player [data-combat-target=\"player\"] .combat-buffs"));
        Assert.Null(Why(s, "guard"));

        // Frozen is a stun, and looks like one.
        Put("player", "enemy-2", "ice", "frozen");
        Assert.Equal("battle-status kind-stun", s.Actor("enemy-2").Descendants().Single(e => e.HasClass("battle-status")).ClassName);
        Assert.True(s.Actor("enemy-2").HasClass("is-stunned"));

        s.Until("ally-1");
        Assert.Null(Why(s, "run"));
    }

    [Fact]
    public void AModsBadStatusCostsOnlyItself()
    {
        using var folder = new ScratchFolder();
        var mod = new PackWriter();
        mod.AddRecord("data/battle/statuses/broken", new BattleReaction { Name = "Broken" });
        mod.Write(folder["mod.pak"]);
        using var h = new GameUiHarness(1440, 960, extra: folder["mod.pak"]);
        using var s = new BattleScenes(h);
        s.Open(s.Hero());
        Assert.True(s.Screen.StartTest(TestEnemies.All[0], 1));
        Assert.False(s.Rules.Elements.Statuses.ContainsKey("broken"));
        Assert.True(s.Rules.Elements.Statuses.ContainsKey("rooted"));
    }

    /// <summary>A mod's name without a space in it, longer than the line it stands in.</summary>
    [Fact]
    public void AWordLongerThanItsLineGoesOnInTheNext()
    {
        using var s = Two();
        var window = s.H.Layer("a-window");
        s.H.Ui.Windows.Open(window);
        foreach (var place in new[] { s.Q("#combat-view"), window })
        {
            var text = place.Append("p", null, new string('W', 200));
            text.SetStyle("width", "200px");
            s.H.Frame();
            Assert.True(text.ScrollWidth <= text.ClientWidth, $"{place.Id}: {text.ScrollWidth} in {text.ClientWidth}");
        }
    }

    [Fact]
    public void AReasonShowsAsATooltipOverTheGreyButton()
    {
        using var s = Two();
        s.Press(s.Action("guard"));
        s.H.Move(s.H.Middle(s.Action("meditate")));
        s.H.Wait(1);
        Assert.Equal("You need 4 AP, you have 3", s.Text("sv-tooltip"));
    }

    [Fact]
    public void AttackSaysWhatTheWeaponInHandCosts()
    {
        using var s = Opened();
        s.Fight([s.Companion("ally-1", "Mira Fenwick", "elf", weapon: null), Enemy(1, "Bandit")]);
        string Price() => s.Action("attack").ElementChildren.Last().TextContent;
        s.Until("ally-1");
        Assert.Equal("1 AP", Price());
        s.Until("player");
        Assert.Equal("2 AP", Price());
    }

    [Fact]
    public void ACompanionsTurnIsThePlayersToo()
    {
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit")]);
        s.Until("ally-1");
        Assert.Equal("Mira Fenwick's turn · 5 / 5 AP", s.Text("#combat-turn-status"));
        Assert.Equal(s.Battle.LoadoutOf(s.Battle.Find("ally-1")!).Primary.Name, s.Text("#combat-equipped-weapon"));
        s.Press(s.Action("guard"));
        Assert.Equal(Stance.Guard, s.Battle.Find("ally-1")!.Stance);
        Assert.Equal("3 / 5", s.Text("#combat-ap"));
        // They wait for the player as the hero does.
        var before = s.Events.Count;
        s.H.Wait(5);
        Assert.Equal(before, s.Events.Count);
    }

    [Fact]
    public void AfterEveryActionTheHeroIsSavedAndTheListenersHear()
    {
        using var s = Two([Health]);
        var order = new List<string>();
        s.Session.Saved += () => order.Add("saved");
        s.Screen.Happened += (battle, events) => order.Add($"{events[0].GetType().Name} {s.Text("#combat-ap")}");
        s.Press(s.Action("guard"));
        // Before the page is written: whoever shows it slowly is behind, never the rules.
        Assert.Equal(["saved", "StanceTaken 5 / 5"], order);
        s.Battle.Current!.Sheet = s.Battle.Current.Sheet with { Hp = 100 };
        s.Press(s.Actor("player"));
        s.Use(Health);
        Assert.Equal(s.Battle.Find("player")!.Sheet.Hp, s.Saved.Hp);
        Assert.DoesNotContain(Health, s.Saved.GearOrEmpty.Items);
    }

    // ---------- Whoever acts by itself ----------

    [Fact]
    public void AnEnemyDoesWhatItHoldsBestAMomentLaterWhileItCanThenEndsItsTurn()
    {
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit"), Enemy(2, "Archer")]);
        s.Theirs();
        var enemy = s.Battle.Current!;
        var before = s.Events.Count;
        s.H.Wait(BattleScenes.Pause - 0.1);
        Assert.Equal(before, s.Events.Count);
        // One action at a time, each what the rules would choose for it (step A10), until nothing is worth doing.
        var deeds = 0;
        for (; Mind.Choices(s.Battle).FirstOrDefault() is { } best; deeds++)
        {
            Assert.Equal(deeds, enemy.Memory.History.Count);
            s.H.Wait(deeds == 0 ? 0.12 : BattleScenes.Pause + 0.02);
            Assert.Equal((best.Key, best.Tactics.AtEnemy ? best.Target : enemy.Memory.Focus), (enemy.Memory.History[^1].Key, enemy.Memory.Focus));
            Assert.DoesNotContain(s.Events, e => e is TurnEnded ended && ended.Fighter == enemy.Id);
        }
        Assert.Contains(enemy.Memory.History, deed => deed.Kind == ChoiceKind.Attack);
        Assert.InRange(deeds, 2, 5);
        s.Wait();
        Assert.Contains(s.Events, e => e is TurnEnded ended && ended.Fighter == enemy.Id);
    }

    [Theory]
    [InlineData("the sheet")]
    [InlineData("a window over the sheet")]
    [InlineData("a window over the battle")]
    public void EnemiesGoOnWhateverThePlayerLooksAtUpToTheirTurn(string looksAt)
    {
        // GM5-51: at the same pace.
        using var s = Two(draw: 0.5);
        s.Theirs();
        if (looksAt != "a window over the battle")
            s.Press("#combat-sheet-button");
        var layer = s.H.Layer("something");
        if (looksAt != "the sheet")
            s.H.Ui.Windows.Open(layer);
        var before = s.Events.Count;
        s.H.Wait(BattleScenes.Pause - 0.2);
        Assert.Equal(before, s.Events.Count);
        s.H.Wait(0.25);
        Assert.True(s.Events.Count > before);
        Assert.Equal(s.Battle.Find("player")!.Sheet.Hp, s.Saved.Hp);
        for (var i = 0; i < 60 && !s.Battle.Current!.IsHero; i++)
            s.Wait();
        Assert.Equal("player", s.Battle.Current!.Id);
        before = s.Events.Count;
        s.H.Wait(5);
        Assert.Equal(before, s.Events.Count);
        // Nothing opened or closed by itself.
        Assert.Equal(looksAt == "the sheet" ? [] : [layer], s.H.Ui.Windows.Layers);
        Assert.Equal(looksAt == "a window over the battle", s.Screen.Showing);
    }

    [Fact]
    public void GoingToTheSheetAndBackMakesNobodyWaitLonger()
    {
        using var s = Two(draw: 0.5);
        s.Theirs();
        var before = s.Events.Count;
        s.H.Wait(0.3);
        s.Press("#combat-sheet-button");
        s.Press("#combat-view-toggle");
        s.H.Wait(0.1);
        Assert.Equal(before, s.Events.Count);
        s.H.Wait(0.25);
        Assert.True(s.Events.Count > before);
    }

    // ---------- Called back from the sheet (GM5-53) ----------

    /// <summary>What the sheet's button to the battle says, and whether it pulses.</summary>
    static (string Text, bool Pulses) Sign(BattleScenes s) => (s.Text("#combat-view-toggle"), s.Q("#combat-view-toggle").Style!.AnimationName.Contains("combat-pulse"));

    /// <summary>Time passes, whatever the player looks at, until the battle needs them.</summary>
    static void UntilCalled(BattleScenes s)
    {
        for (var i = 0; i < 60 && s.Battle is { Outcome: null, Waiting: null, Current.IsHero: false }; i++)
            s.Wait();
        s.H.Frame();
    }

    [Fact]
    public void TheSheetsButtonSaysWhenItIsThePlayersTurn()
    {
        using var s = Two(draw: 0.5);
        Assert.False(s.Q("#combat-view-toggle").IsFocused);
        s.Press("#combat-sheet-button");
        Assert.Equal(("Your turn", true), Sign(s));
        s.Press("#combat-view-toggle");
        s.Theirs();
        s.Press("#combat-sheet-button");
        // The way back has the focus, and keeps it whatever it says.
        Assert.Same(s.Q("#combat-view-toggle"), s.H.Document.FocusedElement);
        Assert.Equal(("Return to combat", false), Sign(s));
        s.Wait();
        Assert.Equal(("Return to combat", false), Sign(s));
        UntilCalled(s);
        Assert.Equal(("Your turn", true), Sign(s));
        Assert.Same(s.Q("#combat-view-toggle"), s.H.Document.FocusedElement);
        s.H.Key("Enter", "Enter");
        Assert.True(s.Screen.Showing);
        Assert.Same(s.Q("#combat-sheet-button"), s.H.Document.FocusedElement);
        Assert.Empty(s.H.Ui.Windows.Layers);
    }

    [Fact]
    public void AFocusNobodyHadIsntGivenWhenThePageChanges()
    {
        using var s = Two(draw: 0.5);
        s.H.Document.FocusedElement?.Blur();
        s.Q("#combat-sheet-button").Click();
        s.H.Frame();
        Assert.Null(s.H.Document.FocusedElement);
        s.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        s.H.Frame();
        Assert.True(s.Screen.Showing);
        Assert.Null(s.H.Document.FocusedElement);
    }

    [Fact]
    public void ACompanionsTurnCallsThePlayerByName()
    {
        using var s = Opened();
        s.Fight([s.Mira(), Enemy(1, "Bandit")]);
        s.Until("ally-1");
        s.Press("#combat-sheet-button");
        // As the banner over the field has it (GM5-69).
        Assert.Equal(("Mira Fenwick's turn", true), Sign(s));
    }

    [Fact]
    public void TheQuestionAfterDamageWaitsForThePlayerToComeBack()
    {
        using var s = new BattleScenes();
        s.Open(s.Hero(weapon: Rebuke));
        s.Fight([Enemy(1, "Bandit Captain", strength: 120)]);
        s.Theirs();
        s.Press("#combat-sheet-button");
        var layer = s.H.Layer("something");
        s.H.Ui.Windows.Open(layer);
        UntilCalled(s);
        Assert.NotNull(s.Battle.Waiting);
        Assert.Equal([layer], s.H.Ui.Windows.Layers);
        Assert.Equal(("Retaliate?", true), Sign(s));
        s.H.Ui.Windows.Close(layer);
        s.H.Wait(2);
        Assert.Empty(s.H.Ui.Windows.Layers);
        s.Press("#combat-view-toggle");
        Assert.True(Open(s, "combat-reaction-modal"));
        Assert.Same(s.Q("#combat-reaction-use"), s.H.Document.FocusedElement);
        s.Press("#combat-reaction-decline");
        Assert.Null(s.Battle.Waiting);
    }

    [Fact]
    public void OverTheBattlesPageAWindowIsClosedBeforeTheQuestionComes()
    {
        using var s = new BattleScenes();
        s.Open(s.Hero(weapon: Rebuke));
        s.Fight([Enemy(1, "Bandit Captain", strength: 120)]);
        s.Theirs();
        var (lower, upper) = (s.H.Layer("lower"), s.H.Layer("upper"));
        s.H.Ui.Windows.Open(lower);
        s.H.Ui.Windows.Open(upper);
        UntilCalled(s);
        Assert.NotNull(s.Battle.Waiting);
        s.H.Ui.Windows.Close(upper);
        Assert.Equal([lower], s.H.Ui.Windows.Layers);
        s.H.Ui.Windows.Close(lower);
        Assert.True(Open(s, "combat-reaction-modal"));
    }

    /// <summary>At the sheet, a battle that a wolf of the hero's (or the enemy, when it is a defeat) decides with its next blow.</summary>
    static BattleScenes Deciding(bool won)
    {
        var s = Opened();
        var wolf = new Fighter("summon-1", "Grey Wolf", BattleSide.Party, Enemy(9, "").Sheet) { SummonedBy = "player" };
        s.Fight(won ? [wolf, Enemy(1, "Bandit", speed: 1)] : [Enemy(1, "Bandit")], draw: 0.01);
        s.Until("player");
        var weak = s.Battle.Find(won ? "enemy-1" : "player")!;
        weak.Sheet = weak.Sheet with { Hp = 1 };
        s.Theirs();
        s.Press("#combat-sheet-button");
        return s;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheEndIsShownWhenThePlayerComesBack(bool won)
    {
        using var s = Deciding(won);
        UntilCalled(s);
        Assert.Equal(won ? BattleOutcome.Victory : BattleOutcome.Defeat, s.Battle.Outcome);
        s.H.Wait(2);
        Assert.Empty(s.H.Ui.Windows.Layers);
        Assert.False(s.Screen.Showing);
        Assert.Equal(("Battle over", true), Sign(s));
        s.Press("#combat-view-toggle");
        Assert.True(Open(s, won ? "combat-loot-modal" : "combat-result-modal"));
        s.Press(won ? "#combat-loot-keep" : "#combat-result-continue");
        Assert.Null(s.Session.Battle);
        Assert.Equal(("Return to combat", false), Sign(s));
        Assert.True(s.Q("#combat-view-toggle").HasAttribute("disabled"));
    }

    [Fact]
    public void ReturningToTheBattleClosesTheWindowsOverTheSheet()
    {
        using var s = Two();
        s.Press("#combat-sheet-button");
        s.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        s.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        s.H.Frame();
        Assert.Empty(s.H.Ui.Windows.Layers);
        Assert.True(s.Screen.Showing);

        // Where it shows already there is nothing to do: what is open over it stays.
        var layer = s.H.Layer("something");
        s.H.Ui.Windows.Open(layer);
        s.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        Assert.Equal([layer], s.H.Ui.Windows.Layers);
    }

    // ---------- The pickers ----------

    [Fact]
    public void ThePickerListsWhatIsCarriedWithItsCopiesAndWhyOneCantBeUsed()
    {
        using var s = Opened([Health, Viper, Health, Trap, Camp, Trap, "ingredient-glowcap"]);
        s.Fight([Enemy(1, "Bandit")]);
        s.Until("player");
        s.Press("#combat-item-button");
        Assert.True(Open(s, "combat-ability-picker"));
        Assert.Equal(("Use an item", "5 AP remaining · 94 Mana · Traps 0/1 · Bandit targeted"), (s.Text("#combat-ability-title"), s.Text("#combat-picker-resources")));
        (string, string, string, string?)[] Entries() => [.. s.Q("#combat-ability-list").ElementChildren.Select(entry =>
        {
            var button = entry.ElementChildren.Last();
            return (entry.Descendants().Single(e => e.Tag == "strong").TextContent, entry.Descendants().Single(e => e.Tag == "small").TextContent,
                button.TextContent + (button.HasAttribute("disabled") ? "!" : ""), button.GetAttribute("title"));
        })];
        // Camping Supplies and what isn't a consumable are no battle's.
        Assert.Equal([("Potion of Greater Health", "×2 owned · 1 AP", "Choose yourself or an ally!", null), ("Viper Flask", "×1 owned · 1 AP", "Throw", null), ("Spring Trap", "×2 owned · 1 AP", "Use", null)], Entries());
        Assert.Contains("Heals 75 HP", s.Text("#combat-ability-list"));

        // Used: the window closes, the button that opened it has the focus again; the second trap finds no place (the old
        // check's "trap": combat.js, trapLimitOf).
        s.Q($"[data-combat-ability=\"{Trap}\"]").Click();
        s.H.Frame();
        Assert.False(Open(s, "combat-ability-picker"));
        Assert.Same(s.Q("#combat-item-button"), s.H.Document.FocusedElement);
        Assert.Contains(s.Events, e => e is ItemUsed { Fighter: "player" });
        s.Press("#combat-item-button");
        Assert.Equal(("×1 owned · 1 AP", "Trap limit reached (1/1)!"), (Entries()[2].Item2, Entries()[2].Item3));
        Assert.Contains("Traps 1/1", s.Text("#combat-picker-resources"));

        // Closed by its button, its backdrop and Escape.
        s.Press("#combat-ability-picker .modal-close");
        Assert.Empty(s.H.Ui.Windows.Layers);
        s.Press("#combat-item-button");
        s.H.Click(new Vector2(5, 5));
        Assert.Empty(s.H.Ui.Windows.Layers);
        s.Press("#combat-item-button");
        s.H.Key("Escape", "Escape");
        Assert.Empty(s.H.Ui.Windows.Layers);

        // A friend chosen it is the flask's turn to refuse; without Action Points everything that would do.
        s.Press(s.Actor("player"));
        s.Press("#combat-item-button");
        Assert.Equal(["Use", "Choose an enemy!", "Trap limit reached (1/1)!"], Entries().Select(entry => entry.Item3));
        s.H.Key("Escape", "Escape");
        s.Press(s.Action("guard"));
        s.Press(s.Action("guard"));
        s.Press("#combat-item-button");
        Assert.Equal(("Not enough AP!", "You need 1 AP, you have 0"), (Entries()[0].Item3, Entries()[0].Item4));
    }

    [Fact]
    public void WithNothingToChooseFromThePickersSaySo()
    {
        using var s = Two();
        s.Press("#combat-item-button");
        Assert.Equal("No usable items in your inventory.", s.Text("#combat-ability-list"));
        s.H.Key("Escape", "Escape");
        s.Press("#combat-spell-button");
        Assert.Equal(("Choose a spell", "No spells learned yet.", "5 AP remaining · 94 Mana · Bandit targeted"), (s.Text("#combat-ability-title"), s.Text("#combat-ability-list"), s.Text("#combat-picker-resources")));
        EndBehindIt(s);
        Assert.StartsWith("It isn't your turn", s.Text("#combat-picker-resources"));
        s.H.Key("Escape", "Escape");
        s.Until("player");
        s.Theirs();
        s.Q("#combat-item-button").Click();
        Assert.Empty(s.H.Ui.Windows.Layers);
    }

    // The hero's turns ended by the button's own click: the pointer can't reach it under a window.
    static void EndBehindIt(BattleScenes s)
    {
        for (var i = 0; i < 20 && s.Battle.Current!.IsHero; i++)
            s.Action("end").Click();
        s.H.Frame();
        Assert.False(s.Battle.Current!.IsHero);
    }

    [Fact]
    public void APickerStaysWhenTheTurnIsOverAndItsButtonsSayWhyNot()
    {
        // The enemies carry a flask too: it isn't theirs that the player could throw.
        using var s = Opened([Health, Viper]);
        s.Fight([Enemy(1, "Bandit", pack: [Viper]), Enemy(2, "Archer", pack: [Viper])]);
        s.Until("player");
        s.Press("#combat-item-button");
        UiElement Button(string item) => s.Q($"[data-combat-ability=\"{item}\"]");
        (string, bool) State(string item) => (Button(item).TextContent, Button(item).HasAttribute("disabled"));
        Assert.Equal(("Throw", false), State(Viper));
        Button(Viper).Focus();
        // Another target: written anew, and the focus is where it was.
        s.Actor("enemy-2").Click();
        s.H.Frame();
        Assert.Contains("Archer targeted", s.Text("#combat-picker-resources"));
        Assert.Same(Button(Viper), s.H.Document.FocusedElement);
        s.Battle.Current!.Sheet = s.Battle.Current.Sheet with { Gear = s.Battle.Current.Sheet.GearOrEmpty with { Items = [Sword, Plate, Health, Viper, Viper] } };
        s.Actor("enemy-1").Click();
        s.H.Frame();
        Assert.Contains("×2 owned", s.Text("#combat-ability-list"));
        Assert.Same(Button(Viper), s.H.Document.FocusedElement);

        EndBehindIt(s);
        Assert.True(Open(s, "combat-ability-picker"));
        Assert.All(new[] { Health, Viper }, item => Assert.Equal(("It isn't your turn", true), State(item)));
        Assert.StartsWith("It isn't your turn · 94 Mana · Traps 0/1", s.Text("#combat-picker-resources"));
        // What had the focus can't have it any more: the window's × has.
        Assert.Same(s.Q("#combat-ability-picker .modal-close"), s.H.Document.FocusedElement);
        Button(Viper).Click();
        Assert.DoesNotContain(s.Events, e => e is ItemUsed);

        // The enemies go on behind it, and with the next turn its buttons are back.
        UntilCalled(s);
        Assert.True(Open(s, "combat-ability-picker"));
        Assert.Equal(("Throw", false), State(Viper));
        Button(Viper).Click();
        s.H.Frame();
        Assert.Contains(s.Events, e => e is ItemUsed { Fighter: "player" });
        Assert.Empty(s.H.Ui.Windows.Layers);
    }

    // ---------- The question after damage ----------

    static BattleScenes Asked()
    {
        var s = new BattleScenes();
        s.Open(s.Hero(weapon: Rebuke));
        s.Fight([Enemy(1, "Bandit Captain", strength: 120)]);
        for (var i = 0; i < 60 && s.Battle.Waiting is null; i++)
            if (s.Battle.Current!.IsHero)
                s.Press(s.Action("end"));
            else
                s.Wait();
        Assert.NotNull(s.Battle.Waiting);
        s.H.Frame();
        return s;
    }

    [Theory]
    [InlineData("use")]
    [InlineData("decline")]
    [InlineData("close")]
    [InlineData("Escape")]
    [InlineData("Enter")]
    public void TheQuestionWaitsForItsAnswer(string answer)
    {
        using var s = Asked();
        var asked = s.Battle.Waiting!;
        Assert.True(Open(s, "combat-reaction-modal"));
        Assert.Same(s.Q("#combat-reaction-use"), s.H.Document.FocusedElement);
        Assert.Equal("Greater Hellish Rebuke · You", s.Text("#combat-reaction-title"));
        Assert.Equal($"You took {BattleTexts.Number(asked.Damage)} damage. Return {BattleTexts.Number(asked.Power)} Fire power to Bandit Captain?", s.Text("#combat-reaction-description"));
        Assert.Equal(("50 Mana · 94 available · 0 AP", "Retaliate · 50 Mana"), (s.Text("#combat-reaction-cost"), s.Text("#combat-reaction-use")));
        Assert.Equal("Answer the question first", Why(s, "attack"));
        // It waits; the backdrop answers nothing.
        s.H.Wait(5);
        s.H.Click(new Vector2(5, 5));
        Assert.Same(asked, s.Battle.Waiting);
        s.Q("#combat-reaction-use").Focus();

        if (answer is "Escape" or "Enter")
        {
            s.H.Key(answer, answer);
            s.H.Frame();
        }
        else
            s.Press($"#combat-reaction-{answer}");
        Assert.Null(s.Battle.Waiting);
        Assert.False(Open(s, "combat-reaction-modal"));
        var used = answer is "use" or "Enter";
        Assert.Equal(used ? 44 : 94, s.Battle.Find("player")!.Sheet.Mana);
        Assert.Equal(used ? 44 : 94, s.Saved.Mana);
        Assert.Equal(used, s.Events.Any(e => e is Reacted));
        // The enemy goes on.
        var before = s.Events.Count;
        s.Wait();
        Assert.True(s.Events.Count > before);
    }

    /// <summary>With "Speed up" the next question comes a frame after the answer: a double click on "Decline" answers only the one it was meant for (GM5-189).</summary>
    [Fact]
    public void ADoubleClickAnswersOneQuestion()
    {
        using var s = new BattleScenes();
        s.H.Settings.BattleSpeed = Settings.BattleSpeed.Instant;
        s.Open(s.Hero(weapon: Rebuke, vitality: 200));
        s.Fight([Enemy(1, "Bandit Captain", strength: 60, speed: 200)]);
        for (var i = 0; i < 60 && s.Battle.Waiting is null; i++)
            if (s.Battle.Current!.IsHero)
                s.Press(s.Action("end"));
            else
                s.H.Frame();
        var first = s.Battle.Waiting!;
        s.H.Frame();
        var at = s.H.Middle(s.Q("#combat-reaction-decline"));
        s.H.Click(at);
        // (Well within the 0.4 s of a double click.)
        for (var i = 0; i < 15 && !Open(s, "combat-reaction-modal"); i++)
            s.H.Frame();
        var second = s.Battle.Waiting;
        // (It may be the very same: as much damage once more.)
        Assert.True(second is not null && !ReferenceEquals(second, first) && Open(s, "combat-reaction-modal"), "no second question in the same moment");
        s.H.Click(at);
        Assert.Same(second, s.Battle.Waiting);
        s.H.Wait(.6);
        s.H.Click(at);
        Assert.NotSame(second, s.Battle.Waiting);
    }

    [Fact]
    public void AQuestionInTheHerosOwnTurnComesBeforeEverythingElse()
    {
        using var s = new BattleScenes();
        s.Open(s.Hero(weapon: Rebuke));
        s.Fight([Enemy(1, "Bandit Captain")]);
        s.Until("player");
        s.Battle.Happened(() => s.Battle.StrikeWith(ElementScenes.HitOf(s.Battle.Find("enemy-1")!, "fire", 20), [s.Battle.Find("player")!], new()));
        Assert.True(s.Battle is { Waiting: not null, Current.IsHero: true });
        s.Session.SaveBattle();
        s.Press(s.Actor("player"));
        Assert.All(new[] { "attack", "guard", "run", "end" }, action => Assert.Equal("Answer the question first", Why(s, action)));
        Assert.Equal("Answer the question first", s.Q("#combat-item-button").GetAttribute("title"));
        s.Press("#combat-sheet-button");
        Assert.Equal(("Retaliate?", true), Sign(s));
    }

    // ---------- The end ----------

    /// <summary>A battle won by the hero's first blow; <paramref name="loot"/> is what the enemy carried.</summary>
    static BattleScenes Won(IReadOnlyList<string>? loot = null, bool party = false)
    {
        var s = Opened([Health]);
        Fighter[] others = party ? [s.Mira(), s.Torvald] : [];
        s.Fight([.. others, Enemy(1, "Bandit", pack: loot, speed: 1)], draw: 0.01);
        s.Until("player");
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 1 };
        s.Press(s.Action("attack"));
        Assert.Equal(BattleOutcome.Victory, s.Battle.Outcome);
        return s;
    }

    /// <summary>In a low window the rewards' buttons stay in sight, whatever stands above them; the loot has the room of one row at least, and all of it can be scrolled to (Escape doesn't close this window).</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(2, false)]
    public void TheRewardsButtonsStayInSightInALowWindow(int zoom, bool items)
    {
        using var s = new BattleScenes(820, 600);
        s.Open(s.Hero());
        s.H.Settings.ZoomLevel = zoom;
        s.Fight([s.Mira(), s.Torvald, s.Companion("ally-3", "Anneliese of the Long Marches", "elf"), Enemy(1, "Bandit", pack: items ? [Sword, Staff, Plate] : [], speed: 1)], draw: 0.01);
        s.Until("player");
        s.Battle.Find("enemy-1")!.Sheet = s.Battle.Find("enemy-1")!.Sheet with { Hp = 1 };
        s.Action("attack").Click();
        s.H.Wait(1);
        Assert.True(Open(s, "combat-loot-modal"));
        var (dialog, list, keep) = (s.Q("#combat-loot-modal section"), s.Q("#combat-loot-list"), s.Q("#combat-loot-keep"));
        // (By the player's wheel too, not by the program alone.)
        foreach (var scrolls in new[] { dialog, list }.Where(box => box.ScrollHeight > box.ClientHeight))
            Assert.Equal(Overflow.Auto, scrolls.Style!.OverflowY);
        foreach (var end in new[] { false, true })
        {
            if (end)
                (dialog.ScrollTop, list.ScrollTop) = (dialog.ScrollHeight, list.ScrollHeight);
            s.H.Frame();
            var (box, button) = (dialog.GetBoundingClientRect(), keep.GetBoundingClientRect());
            Assert.True(box.Bottom <= 600 / s.H.Document.Zoom && button.Bottom < box.Bottom - 8 && button.Y > box.Y, $"{button} in {box}");
        }
        // At its end the last of the loot stands whole above the buttons.
        var last = list.ElementChildren.Last().GetBoundingClientRect();
        Assert.True(last.Height > 20 && last.Bottom <= s.Q("#combat-loot-modal .combat-loot-actions").GetBoundingClientRect().Y + 1 && last.Y >= dialog.GetBoundingClientRect().Y && last.Y >= list.GetBoundingClientRect().Y, $"{last.Y} to {last.Bottom}, the list {list.GetBoundingClientRect().Y} to {list.GetBoundingClientRect().Bottom}, the buttons from {s.Q("#combat-loot-modal .combat-loot-actions").GetBoundingClientRect().Y}, scrolled {list.ScrollTop} of {list.ScrollHeight - list.ClientHeight}, {dialog.ScrollTop} of {dialog.ScrollHeight - dialog.ClientHeight}");
        s.Press(keep);
        Assert.Null(s.Session.Battle);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheRewardsShowWhatWasWonAndTheLootIsTakenOrLeftOnce(bool keep)
    {
        // The old check runCombatRewardChecks: EXP and money are the hero's as the last enemy falls, the loot by the answer,
        // each once.
        using var s = Won([Sword, Viper, Viper]);
        var (battle, spoils) = (s.Battle, s.Battle.Spoils);
        Assert.True(Open(s, "combat-loot-modal"));
        Assert.Equal(3, spoils.Loot.Count);
        Assert.Equal(($"{BattleTexts.Number(spoils.Learned["player"])} EXP", ShopRules.FormatPrice(spoils.Silver)), (s.Text("#combat-loot-exp"), s.Text("#combat-loot-money")));
        Assert.Equal("Experience and money have already been added. Choose whether to keep the items below.", s.Text("#combat-loot-note"));
        Assert.Equal(["Empowered Lumium Longswordrare · weapon×1", "Viper Flaskuncommon · consumable×2"], s.Q("#combat-loot-list").ElementChildren.Select(item => item.TextContent));
        Assert.Equal(spoils.Learned["player"], s.Saved.Experience);
        Assert.Equal([Sword, Plate, Health], s.Saved.GearOrEmpty.Items);
        var purse = s.Saved.Purse;
        Assert.True(purse.Silver + purse.Gold > 0);
        Assert.Same(s.Q("#combat-loot-keep"), s.H.Document.FocusedElement);
        Assert.Equal($"Victory — all enemies defeated. {BattleTexts.Number(spoils.Learned["player"])} EXP earned. {ShopRules.FormatPrice(spoils.Silver)} found.", s.Text("#combat-outcome"));

        // Escape could only mean one of the two, so it means none.
        s.H.Key("Escape", "Escape");
        s.H.Click(new Vector2(5, 5));
        s.H.Frame();
        Assert.True(Open(s, "combat-loot-modal"));
        Assert.False(s.Q("#combat-loot-discard").Hidden);

        s.Press(keep ? "#combat-loot-keep" : "#combat-loot-discard");
        s.Q("#combat-loot-keep").Click();
        Assert.Null(s.Session.Battle);
        Assert.False(s.Screen.Showing);
        Assert.Empty(s.H.Ui.Windows.Layers);
        Assert.Equal(keep ? [Sword, Plate, Health, Sword, Viper, Viper] : [Sword, Plate, Health], s.Saved.GearOrEmpty.Items);
        Assert.Equal((battle.Spoils.Learned["player"], purse), (s.Saved.Experience, s.Saved.Purse));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithoutLootThereIsOnlyContinue(bool escape)
    {
        using var s = Won();
        Assert.True(s.Q("#combat-loot-discard").Hidden);
        Assert.Equal(("Continue", "Experience and money have already been added.", "The enemies carried no usable items."), (s.Text("#combat-loot-keep"), s.Text("#combat-loot-note"), s.Text("#combat-loot-list")));
        if (escape)
        {
            s.H.Key("Escape", "Escape");
            s.H.Frame();
        }
        else
            s.Press("#combat-loot-keep");
        Assert.Null(s.Session.Battle);
        Assert.False(s.Screen.Showing);
        Assert.Equal([Sword, Plate, Health], s.Saved.GearOrEmpty.Items);
    }

    [Fact]
    public void EachHeroHasTheirOwnExperience()
    {
        using var s = Won(party: true);
        var learned = s.Battle.Spoils.Learned;
        Assert.Equal([$"You {BattleTexts.Number(learned["player"])} EXP", $"Mira Fenwick {BattleTexts.Number(learned["ally-1"])} EXP", $"Torvald {BattleTexts.Number(learned["ally-2"])} EXP"],
            s.Q("#combat-loot-exp").ElementChildren.Select(line => line.TextContent));
    }

    /// <summary>The result's window is left as <paramref name="how"/> says: the battle is over, the sheet shows.</summary>
    static void Continue(BattleScenes s, string how)
    {
        // The backdrop leaves nothing.
        s.H.Click(new Vector2(5, 5));
        s.H.Frame();
        Assert.True(Open(s, "combat-result-modal"));
        s.Q("#combat-result-continue").Focus();
        if (how == "press")
            s.Press("#combat-result-continue");
        else
        {
            s.H.Key(how, how);
            s.H.Frame();
        }
        Assert.Null(s.Session.Battle);
        Assert.False(s.Screen.Showing);
        Assert.Empty(s.H.Ui.Windows.Layers);
        Assert.False(s.H.Ui.Commands.IsEnabled(BattleScreen.OpenCommand));
    }

    [Theory]
    [InlineData("press")]
    [InlineData("Enter")]
    [InlineData("Escape")]
    public void AfterAnEscapeAWindowSaysSoAndLeavesTheBattle(string how)
    {
        using var s = Two();
        s.Press(s.Action("run"));
        var chance = s.Events.OfType<EscapeTried>().Single().Chance;
        Assert.Equal($"Escaped — you fled the battle ({BattleTexts.Number(chance)}% chance).", s.Text("#combat-outcome"));
        Assert.Equal(s.Text("#combat-outcome"), s.Text("#combat-turn-status"));
        Assert.Equal("0 / 5", s.Text("#combat-ap"));
        Assert.All(s.Q("#combat-actions").ElementChildren, button => Assert.Equal("The battle is over", button.GetAttribute("title")));
        Assert.All(s.Q("#battle-field").ElementChildren, actor => Assert.True(actor.HasAttribute("disabled")));
        Assert.Equal(["YYouNow"], s.Q("#battle-turn-list").ElementChildren.Select(item => item.TextContent));
        // Nothing is locked any more; the hero is free.
        Assert.False(s.Session.InBattle);
        Assert.Equal(["combat-result-modal"], s.H.Ui.Windows.Layers.Select(layer => layer.Id));
        Assert.Equal(("Escaped", s.Text("#combat-outcome")), (s.Text("#combat-result-eyebrow"), s.Text("#combat-result-text")));
        Assert.Same(s.Q("#combat-result-continue"), s.H.Document.FocusedElement);
        Continue(s, how);
    }

    [Theory]
    [InlineData("press")]
    [InlineData("Enter")]
    [InlineData("Escape")]
    public void ADefeatSaysSoAndTheHeroIsAtZero(string how)
    {
        using var s = Two();
        s.Battle.Find("player")!.Sheet = s.Battle.Find("player")!.Sheet with { Hp = 1 };
        s.Press(s.Action("end"));
        for (var i = 0; i < 60 && s.Battle.Outcome is null; i++)
            if (s.Battle.Current!.IsHero)
                s.Press(s.Action("end"));
            else
                s.Wait();
        Assert.Equal("Defeat — your party has fallen.", s.Text("#combat-outcome"));
        Assert.Equal(0, s.Saved.Hp);
        Assert.True(s.Actor("player").HasClass("is-fallen"));
        Assert.Equal(["combat-result-modal"], s.H.Ui.Windows.Layers.Select(layer => layer.Id));
        Assert.Equal(("Defeat", "Defeat — your party has fallen."), (s.Text("#combat-result-eyebrow"), s.Text("#combat-result-text")));
        Assert.Same(s.Q("#combat-result-continue"), s.H.Document.FocusedElement);
        Continue(s, how);
    }

    [Fact]
    public void ClosingTheCharacterEndsTheBattlesPage()
    {
        using var s = Two();
        s.Press("#combat-item-button");
        s.Session.Leave();
        s.H.Frame();
        Assert.Null(s.Session.Battle);
        Assert.False(s.Screen.Showing || s.H.Document.Body.HasClass("in-combat-view"));
        Assert.Empty(s.H.Ui.Windows.Layers);
        s.H.Wait(3);
    }

    [Fact]
    public void ACharacterClosedDuringTheEnemiesTurnIsLeftAtThat()
    {
        using var s = Two(draw: 0.5);
        s.Theirs();
        s.Press("#combat-sheet-button");
        var before = s.Events.Count;
        s.Session.Leave();
        s.H.Wait(3);
        Assert.Equal(before, s.Events.Count);
        Assert.Null(s.Session.Battle);
    }

    // ---------- Dev Mode's combat test ----------

    [Fact]
    public void TheCombatTestSetsUpABattle()
    {
        using var s = Opened();
        s.Press("#combat-open-button");
        Assert.True(Open(s, "combat-setup"));
        var select = s.Q("#combat-enemy-select");
        Assert.Same(select, s.H.Document.FocusedElement);
        Assert.Equal(["Adult Wolf", "Bandit", "Bandit Archer", "Bandit Captain", "Goblin", "Highway Bandit"], select.ElementChildren.Select(option => option.TextContent));
        Assert.Equal("1", s.Q("#combat-enemy-quantity").Value);
        select.Value = "4";
        s.Q("#combat-enemy-quantity").Value = "3";
        s.Press("#combat-start");
        Assert.True(s.Screen.Showing);
        Assert.Empty(s.H.Ui.Windows.Layers);
        Assert.Equal(["You", "Goblin 1", "Goblin 2", "Goblin 3"], s.Battle.Fighters.Select(fighter => fighter.Name));
        Assert.Equal("Combat begins against Goblin ×3.", s.Q("#battle-log-history").ElementChildren.First().TextContent);
        Assert.Equal(["player", "enemy-1", "enemy-2", "enemy-3"], s.Battle.Fighters.Select(fighter => fighter.Id));

        // While it lasts the sheet's button is grey, and the command shows the battle.
        s.Press("#combat-sheet-button");
        Assert.True(s.Q("#combat-open-button").HasAttribute("disabled"));
        s.H.Ui.Commands.Run(BattleScreen.SetupCommand);
        Assert.True(s.Screen.Showing);
        Assert.False(Open(s, "combat-setup"));
    }

    /// <summary>The combat test's weather: none unless one is chosen, every kind but the clear sky, a mod's too; the battle is fought in it and its page says so.</summary>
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
    {
        using var s = Opened();
        s.Press("#combat-open-button");
        s.Q("#combat-enemy-quantity").Value = count;
        s.Press("#combat-start");
        Assert.Null(s.Session.Battle);
        Assert.True(Open(s, "combat-setup"));
    }

    [Fact]
    public void TheCombatTestIsDevModesAndNeedsALivingHero()
    {
        using var s = Opened();
        s.Session.Change(save => save with { Hero = save.Hero with { Hp = 0 } });
        s.Press("#combat-open-button");
        Assert.Equal("Restore some HP before starting combat.", s.Text("#combat-setup-status"));
        Assert.True(s.Q("#combat-start").HasAttribute("disabled"));
        Assert.False(s.Screen.StartTest(TestEnemies.All[0], 1));
        s.H.Key("Escape", "Escape");
        s.Session.Change(save => save with { Hero = save.Hero with { Hp = 5 } });
        s.Press("#combat-open-button");
        Assert.Equal("", s.Text("#combat-setup-status"));
        Assert.False(s.Q("#combat-start").HasAttribute("disabled"));
        s.Press("#combat-setup .modal-close");
        Assert.False(Open(s, "combat-setup"));
        Assert.False(s.Screen.StartTest(TestEnemies.All[0], 0) || s.Screen.StartTest(TestEnemies.All[0], 51));

        s.H.Settings.DevMode = false;
        s.H.Frame();
        Assert.False(s.H.Ui.Commands.IsEnabled(BattleScreen.SetupCommand));
        Assert.Equal(0, s.Q("#combat-open-button").OffsetWidth);
        using var none = new BattleScenes();
        Assert.False(none.H.Ui.Commands.IsEnabled(BattleScreen.SetupCommand));
    }

    [Fact]
    public void EveryTestEnemyIsMadeOfWhatTheDataHas()
    {
        using var s = Opened();
        Assert.Equal(TestEnemies.All.OrderBy(enemy => enemy.Name, StringComparer.Ordinal), TestEnemies.All);
        foreach (var enemy in TestEnemies.All)
        {
            Assert.NotNull(ActorRules.RaceOf(enemy.Sheet, s.Rules.Sheets));
            Assert.All(enemy.Sheet.GearOrEmpty.Items, item => Assert.NotNull(s.Rules.Items.Get(item)));
            Assert.True(s.Screen.StartTest(enemy, 1));
            var fighter = s.Battle.Find("enemy-1")!;
            Assert.Equal((enemy.Name, true), (fighter.Name, fighter.Alive));
            // Nothing of it is a placeholder any more, and every blow that lands is felt (GM5-186).
            Assert.DoesNotContain(fighter.Sheet.GearOrEmpty.Items, id => s.Rules.Items.Get(id)!.Forge is ForgePlaceholderItem);
            Assert.All(s.Battle.OutlookOf(fighter, s.Battle.Find("player")!), strike => Assert.True(strike.Damage > 1, $"{enemy.Name}: {strike.Damage}"));
            Assert.Equal((fighter.MaxHp, fighter.MaxMana), (fighter.Sheet.Hp, fighter.Sheet.Mana));
            // It strikes with what it holds, or with its claws.
            Assert.NotEqual("Unarmed", s.Battle.LoadoutOf(fighter).Primary.Name);
            Assert.Equal(enemy.Traits.NaturalWeapon is not null, s.Battle.LoadoutOf(fighter).Primary.Item is null || s.Battle.LoadoutOf(fighter).Primary.Name.Contains("Claws", StringComparison.Ordinal));
            s.Session.LeaveBattle();
        }
    }

    /// <summary>
    /// Each of the test's enemies has gear of its own, forged as the battle begins (GM5-186): of the kinds its placeholders name, about its
    /// level, in the same hands, so that its figure holds what it held; the same draws forge the same.
    /// </summary>
    [Fact]
    public void TheTestsEnemiesComeWithForgedGear()
    {
        var items = ItemRulesTests.Rules;
        static TestEnemy Of(string name) => TestEnemies.All.Single(enemy => enemy.Name == name);
        IReadOnlyList<ActorSheet> Armed(string name, int count, ulong seed) => [.. TestEnemies.Fighters(Of(name), count, items, new GameRandom(seed).Next).Select(fighter => fighter.Sheet)];
        foreach (var enemy in TestEnemies.All)
        {
            var before = enemy.Sheet.GearOrEmpty;
            var (hands, levels, weapons) = (new HashSet<string?>(), new HashSet<double>(), new HashSet<string>());
            foreach (var sheet in Armed(enemy.Name, 50, 5))
            {
                var gear = sheet.GearOrEmpty;
                Assert.Equal(enemy.Sheet with { Gear = null }, sheet with { Gear = null });
                Assert.True(WornGear.Same(WornGear.Of(items, before), WornGear.Of(items, gear)));
                // What it wears is what it carries, and all of it.
                Assert.Equal(new[] { gear.Equipment.PrimaryHand, gear.Equipment.OffHand, gear.Equipment.Armor }.OfType<string>().Distinct().Order(StringComparer.Ordinal), gear.Items.Order(StringComparer.Ordinal));
                foreach (var (was, now) in new[] { (before.Equipment.PrimaryHand, gear.Equipment.PrimaryHand), (before.Equipment.OffHand, gear.Equipment.OffHand), (before.Equipment.Armor, gear.Equipment.Armor) })
                {
                    Assert.Equal(was is null, now is null);
                    if (was is null)
                        continue;
                    var (kinds, spec) = (((ForgePlaceholderItem)items.Get(was)!.Forge!).ForgedAs, items.Get(now)!.ForgedSpec!);
                    Assert.Contains(spec.Type, kinds);
                    Assert.InRange(spec.Level, Math.Max(1, enemy.Sheet.Level - 1), enemy.Sheet.Level + 3);
                    levels.Add(spec.Level);
                }
                hands.Add(gear.Equipment.PrimaryHand);
                weapons.UnionWith(gear.Items.Select(id => items.Get(id)!.ForgedSpec!.Type));
            }
            if (before.Items.Count == 0)
                continue;
            Assert.True(hands.Count > 25, $"{enemy.Name}: {hands.Count} weapons among 50");
            Assert.Equal(enemy.Sheet.Level == 1 ? 4 : 5, levels.Count);
            Assert.Equal(before.Items.SelectMany(id => ((ForgePlaceholderItem)items.Get(id)!.Forge!).ForgedAs).Distinct().Order(StringComparer.Ordinal), weapons.Order(StringComparer.Ordinal));
        }
        Assert.Equal(Armed("Bandit", 3, 9), Armed("Bandit", 3, 9));
        Assert.NotEqual(Armed("Bandit", 3, 9), Armed("Bandit", 3, 10));
    }

    /// <summary>The test's battle draws its enemies' gear from the game's chance: two starts with the same chance are the same battle, one with another isn't.</summary>
    [Fact]
    public void TheCombatTestCanBeRepeated()
    {
        string[] Begun(int drawn)
        {
            using var s = Opened();
            for (var i = 0; i < drawn; i++)
                s.S.Parts.Random.Next();
            Assert.True(s.Screen.StartTest(TestEnemies.All.Single(enemy => enemy.Name == "Bandit"), 3));
            return [.. s.Battle.Fighters.Where(fighter => fighter.Side == BattleSide.Enemies).SelectMany(fighter => fighter.Sheet.GearOrEmpty.Items)];
        }
        Assert.Equal(9, Begun(0).Length);
        Assert.Equal(Begun(0), Begun(0));
        Assert.NotEqual(Begun(0), Begun(1));
    }
}
