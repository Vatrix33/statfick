using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Races;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// What the new hero's flow and the sheet say in the log (GM2 step 13; Docs/Game/Hero.md, "How it works", step 13), which
/// <c>end-to-end.sh</c> reads stage by stage: a look and a hero's numbers in one form (<see cref="HeroLines"/>), each of the
/// maker's changes with the look as it is then, the sheet shown and each of its actions with the hero's numbers, a
/// prompt's refused text with the bubble's words, and what each live view's panel shows. In the "Game log" collection
/// (the log's sink is one for the process).
/// </summary>
[Collection("Game log")]
public class HeroLinesTests
{
    static readonly LookHero Look = new()
    {
        Race = "human",
        Sex = LookNames.Male,
        Body = "human-male-strong",
        Preset = "human-male-3",
        // Neither map in the order the line gives them, and a key no list names (after them, ordinally).
        Parts = new Dictionary<string, string> { ["zz"] = "odd", ["beard"] = "beard-short", ["hair"] = "hair-crop", ["face"] = "face-human-male-2", ["aa"] = "odd" },
        Colours = new Dictionary<string, string> { ["eyes"] = "blue", ["zz"] = "odd", ["cloth"] = "madder", ["skin"] = "tan", ["hair"] = "black" },
    };

    [Fact]
    public void ALookIsOneTextWhateverItsMapsOrder()
    {
        Assert.Equal("human, male, body human-male-strong, preset human-male-3; face face-human-male-2, hair hair-crop, beard beard-short, aa odd, zz odd; " +
            "skin tan, hair black, eyes blue, cloth madder, zz odd", HeroLines.Look(Look));
        var reversed = Look with
        {
            Parts = Look.Parts.Reverse().ToDictionary(),
            Colours = Look.Colours.Reverse().ToDictionary(),
        };
        Assert.Equal(HeroLines.Look(Look), HeroLines.Look(reversed));
        // Without a preset (a rolled look, a figure): none named.
        Assert.StartsWith("human, male, body human-male-strong; face ", HeroLines.Look(Look with { Preset = null }), StringComparison.Ordinal);
    }

    [Fact]
    public void AHerosNumbersAreTheSheetsAsItWritesThem()
    {
        var hero = new ActorSheet
        {
            Level = 3,
            Experience = 12.5,
            FreePoints = 4,
            Hp = 20,
            Mana = 7,
            Attributes = AttributeSet.From(a => a == AttributeKeys.Strength ? 14 : a == AttributeKeys.Luck ? 9 : 11),
        };
        var values = ActorRules.Evaluate(hero, SheetContext.Plain, devMode: false);
        Assert.Equal($"level 3, EXP 12.5, 4 free points, HP 20/{values.MaxHp}, Mana 7/{values.MaxMana}; STR 14 VIT 11 MND 11 DEX 11 INT 11 WIS 11 SPD 11 LCK 9; " +
            "with the race STR 14 VIT 11 MND 11 DEX 11 INT 11 WIS 11 SPD 11 LCK 9", HeroLines.Numbers(hero, values));
        // The race's modifiers in the current values only (a hero of the shipped human: no modifiers; the tests' races).
        var withRace = values with { CurrentAttributes = new AttributeValues(16.5, 11, 11, 11, 11, 11, 11, 11) };
        Assert.EndsWith("; STR 14 VIT 11 MND 11 DEX 11 INT 11 WIS 11 SPD 11 LCK 9; with the race STR 16.5 VIT 11 MND 11 DEX 11 INT 11 WIS 11 SPD 11 LCK 11",
            HeroLines.Numbers(hero, withRace), StringComparison.Ordinal);
    }

    [Fact]
    public void APromptsRefusedTextIsLoggedWithTheBubblesWords()
    {
        using var h = new GameUiHarness();
        var answer = h.Ui.Dialogs.Prompt("Name your character", "Character 1", "OK", Screens.Start.StartScreen.NameRefusal);
        h.Frame();
        var lines = GameTesting.CaptureLog(() =>
        {
            h.Q(".game-prompt-field").Value = "";
            h.Key("Enter", "Enter");
            h.Q(".game-prompt-field").Value = "say \"hi\" \\ there\t";
            h.Key("Enter", "Enter");
            h.Q(".game-prompt-field").Value = "Ser Brannoc";
            h.Key("Enter", "Enter");
        });
        Assert.Equal("Ser Brannoc", answer.IsCompletedSuccessfully ? answer.Result : null);
        Assert.Equal(
        [
            "Info [Ui] \"Name your character\" refused \"\": Your character needs a name.",
            "Info [Ui] \"Name your character\" refused \"say \\\"hi\\\" \\\\ there\t\": A name can't hold a tab or another control character.",
        ], lines.Where(l => l.Contains("[Ui]") && l.Contains("refused")));
    }

    [Fact]
    public void TheMakerSaysEachChangeWithTheLookAsItIsThen()
    {
        using var s = new HeroScreensHarness();
        s.NewHero();
        s.Run(HeroFlow.MakerCommand, HeroTestData.Human);
        var start = s.Maker.Look!.Preset;
        string Said(Action act)
        {
            var lines = GameTesting.CaptureLog(act);
            return string.Join(" | ", lines.Where(l => l.Contains("[Maker]")));
        }
        string Now() => HeroLines.Look(s.Maker.Look!);

        // Each line read after its action, with the look as the maker holds it then.
        void Says(string what, Action act)
        {
            var said = Said(act);
            Assert.Equal($"Info [Maker] {what}: {Now()}", said);
        }

        // The chosen preset again: nothing changes, nothing said; another preset: said with the look it gives.
        Assert.Equal("", Said(() => s.Click(s.Q($"[data-preset=\"{start}\"]"))));
        var other = s.Document.QuerySelectorAll("[data-preset]").Select(e => e.GetAttribute("data-preset")!).First(p => p != start);
        Says($"preset {other}", () => s.Click(s.Q($"[data-preset=\"{other}\"]")));
        Assert.Contains($", preset {other};", Now(), StringComparison.Ordinal);
        // The sex, the build, a part, a colour (its row opened first: opening says nothing).
        Says("sex female", () => s.Click(s.Q("[data-key=\"sex:female\"]")));
        Assert.StartsWith("human, female, body human-female-", Now(), StringComparison.Ordinal);
        var otherBuild = s.Row("build").Descendants().Where(e => e.GetAttribute("role") == "radio").Select(e => e.GetAttribute("data-value")!).First(b => b != s.Checked(s.Row("build")));
        Says($"build {otherBuild}", () => s.Click(s.Q($"[data-key=\"build:{otherBuild}\"]")));
        Assert.Contains($"body human-female-{otherBuild}", Now(), StringComparison.Ordinal);
        Assert.Equal("", Said(() => s.Click(s.Q("[data-key=\"head:part:hair\"]"))));
        var hair = s.Document.QuerySelectorAll("[data-key^=\"part:hair:\"]").Select(e => e.GetAttribute("data-value")!).First(v => v != s.Maker.Look!.Parts["hair"]);
        Says($"hair {hair}", () => s.Click(s.Q($"[data-key=\"part:hair:{hair}\"]")));
        Assert.Contains($"hair {hair}", Now(), StringComparison.Ordinal);
        Assert.Equal("", Said(() => s.Click(s.Q("[data-key=\"head:colour:skin\"]"))));
        var skin = s.Document.QuerySelectorAll("[data-key^=\"colour:skin:\"]").Select(e => e.GetAttribute("data-value")!).First(v => v != s.Maker.Look!.Colours["skin"]);
        Says($"colour skin {skin}", () => s.Click(s.Q($"[data-key=\"colour:skin:{skin}\"]")));
        Assert.Contains($"; skin {skin}", Now(), StringComparison.Ordinal);
        // An arrow key among a group's options is a click of the previous one: said the same way.
        s.Q($"[data-key=\"build:{otherBuild}\"]").Focus();
        var arrow = Said(() => s.Key("ArrowLeft"));
        var build = s.Checked(s.Row("build"));
        Assert.NotEqual(otherBuild, build);
        Assert.Equal($"Info [Maker] build {build}: {Now()}", arrow);
        // The random roll keeps its own line (GM2 step 8's).
        Assert.StartsWith("Info [Maker] a random look: human-", Said(() => s.Click(s.Q("#maker-random"))), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSheetSaysTheHeroWhenShownAndAfterEachActionDoneNotOneRefused()
    {
        using var s = new HeroScreensHarness(sheet: true);
        string Said(Action act) => string.Join(" | ", GameTesting.CaptureLog(act).Where(l => l.Contains("[Sheet]")));
        string Numbers() => HeroLines.Numbers(s.Session.Current!.Hero, ActorRules.Evaluate(s.Session.Current.Hero, HeroData.Of(s.Data).Context, s.H.Settings.DevMode));

        // Each line read after its action, with the hero's numbers as the sheet holds them then.
        void Says(string what, Action act)
        {
            var said = Said(act);
            Assert.Equal($"Info [Sheet] {what}: {Numbers()}", said);
        }

        // A control of the sheet's pressed (its click, wherever the page has it laid out), then a frame.
        void Press(string selector)
        {
            s.Q(selector).Click();
            s.H.Frame();
        }

        // Begin (the whole flow as the game runs it): the sheet shown with the hero and its look.
        var shown = Said(() =>
        {
            s.NewHero("Ser Brannoc");
            s.Click(s.Q("#races-choose"));
            s.Click(s.Q("#maker-begin"));
        });
        var save = s.Session.Current!;
        Assert.Equal(HeroTestData.Human, save.Hero.Race);
        Assert.Equal($"Info [Sheet] ser-brannoc shown: Ser Brannoc, human; {Numbers()}; look {HeroLines.Look(save.Look!)}", shown);
        Assert.StartsWith("level 1, EXP 0, 0 free points, HP ", Numbers(), StringComparison.Ordinal);

        // A "+" with no point outside Dev Mode is refused (the button disabled, the rule the same sheet back): nothing. So
        // is a level up without the EXP (a click dispatched to its disabled button all the same: the rule refuses it).
        Assert.Equal("", Said(() => s.Q(".stat-stepper[data-action=\"increase\"][data-stat=\"strength\"]").Click()));
        Assert.Equal("", Said(() => s.Q("#level-up-button").DispatchEvent(new Statventure.UI.Dom.UiEvent("click"))));
        Assert.Equal(1, s.Session.Current!.Hero.Level);
        // Dev Mode's level up, then a point spent, then the respec, Dev Mode's lower, and its raise with none left.
        s.H.Settings.DevMode = true;
        s.H.Frame();
        Says("level up", () => s.Click(s.Q("#level-up-button")));
        Assert.StartsWith("level 2, EXP 0, 5 free points, ", Numbers(), StringComparison.Ordinal);
        var strength = s.Session.Current!.Hero.Attributes[AttributeKeys.Strength];
        Says("a point spent on strength", () => Press(".stat-stepper[data-action=\"increase\"][data-stat=\"strength\"]"));
        Assert.StartsWith("level 2, EXP 0, 4 free points, ", Numbers(), StringComparison.Ordinal);
        Assert.Equal(strength + 1, s.Session.Current!.Hero.Attributes[AttributeKeys.Strength]);
        Says("respec", () => Press("#respec-button"));
        Says("luck lowered", () => Press(".stat-stepper[data-action=\"decrease\"][data-stat=\"luck\"]"));
        s.Session.Change(current => current with { Hero = current.Hero with { FreePoints = 0 } });
        Says("luck raised", () => Press(".stat-stepper[data-action=\"increase\"][data-stat=\"luck\"]"));

        // Opened again (Continue): shown again, the same hero.
        var slot = s.Session.CurrentSlot!;
        var before = Numbers();
        var again = Said(() =>
        {
            s.Session.Leave();
            s.Session.Open(slot);
            s.H.Frame();
        });
        Assert.Equal($"Info [Sheet] ser-brannoc shown: Ser Brannoc, human; {before}; look {HeroLines.Look(save.Look!)}", again);
    }
}

/// <summary>
/// What each live view's panel shows, in the log (GM2 step 13): a figure shown (built, built again or recoloured) with
/// its look, and an empty panel (no look: an enemy-only race's, Q69) once while it stays so for that race. On the GPU (a
/// device of its own: the log's collection runs alone).
/// </summary>
[Collection("Game log")]
public class HeroLinesFigureTests : IClassFixture<GpuFixture>
{
    readonly GpuFixture _gpu;

    public HeroLinesFigureTests(GpuFixture gpu) => _gpu = gpu;

    [Fact]
    public void EachPanelSaysWhatItShows()
    {
        using var data = new LiveViewData(emblems: false);
        using var s = new LiveScreens(_gpu.Device, data);
        // The sheet's panel (the new hero's carousel shows a figure of its own on the way: not looked at here).
        string Said(Action act) => string.Join(" | ", GameTesting.CaptureLog(act).Where(l => l.Contains("[Figures] #hero-view")));
        var look = LiveViewData.ManLook();

        // The sheet's hero: said once; shown again with the same look (a save of the hero, the same choices in other
        // maps): nothing.
        var hero = Said(() => s.ReadyHero(look));
        Assert.Equal($"Info [Figures] #hero-view: the human's figure, {HeroLines.Look(look with { Preset = null })}", hero);
        Assert.Equal("", Said(() =>
        {
            s.S.Session.Change(save => save with { Hero = save.Hero with { Experience = 1 } });
            s.H.Frame();
        }));
        var view = s.Surface.Sheet;
        Assert.Equal("", Said(() => s.Sheet.ShowFigure(view, "human", look with { Colours = look.Colours.Reverse().ToDictionary() })));
        // Other colours (recoloured in place) and another body (built again): each said.
        var skin = HeroData.Of(data.Data).Race("human")!.Swatches.First(w => w.Slot == "skin" && w.Name != look.Colours["skin"]).Name;
        var other = look with { Colours = new Dictionary<string, string>(look.Colours) { ["skin"] = skin } };
        Assert.Equal($"Info [Figures] #hero-view: the human's figure, {HeroLines.Look(other with { Preset = null })}", Said(() => s.Sheet.ShowFigure(view, "human", other)));
        var woman = LiveViewData.WomanLook();
        Assert.Equal($"Info [Figures] #hero-view: the human's figure, {HeroLines.Look(woman with { Preset = null })}", Said(() => s.Sheet.ShowFigure(view, "human", woman)));

        // No look: the panel empty, said once for the race; another race's empty panel said again; a figure, then empty again: said again.
        Assert.Equal("Info [Figures] #hero-view: no look for the goblin: the panel stays empty", Said(() => s.Sheet.ShowFigure(view, "goblin", null)));
        Assert.Equal("", Said(() => s.Sheet.ShowFigure(view, "goblin", null)));
        Assert.Equal("Info [Figures] #hero-view: no look for the orc: the panel stays empty", Said(() => s.Sheet.ShowFigure(view, "orc", null)));
        Assert.StartsWith("Info [Figures] #hero-view: the human's figure, ", Said(() => s.Sheet.ShowFigure(view, "human", look)), StringComparison.Ordinal);
        Assert.Equal("Info [Figures] #hero-view: no look for the orc: the panel stays empty", Said(() => s.Sheet.ShowFigure(view, "orc", null)));
        // Let go by its screen, then empty again: said again.
        s.Sheet.Hide(view);
        Assert.Equal("Info [Figures] #hero-view: no look for the orc: the panel stays empty", Said(() => s.Sheet.ShowFigure(view, "orc", null)));
    }
}
