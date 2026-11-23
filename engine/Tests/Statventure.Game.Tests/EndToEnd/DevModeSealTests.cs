using Statventure.Game.Screens.Races;

namespace Statventure.Game.Tests;

/// <summary>
/// Found by GM2 step 13's flow: the sheet's seal in Dev Mode (Q27) opened the race carousel below the sheet, out of sight,
/// where the flow's screens are each alone on the page (GM2 step 8: each hides itself before it runs the next one's
/// command; the carousel a section with no sheet under it, Q26). The sheet hides first now, and the carousel's way back
/// shows it again. On the game's real sheet, carousel and maker (<see cref="HeroScreensHarness"/>).
/// </summary>
public class DevModeSealTests
{
    [Fact]
    public void TheSealHidesTheSheetForTheCarouselAndTheCarouselsWayBackShowsIt()
    {
        using var s = new HeroScreensHarness(sheet: true);
        s.NewHero();
        s.Click(s.Q("#races-choose"));
        s.Click(s.Q("#maker-begin"));
        Assert.True(s.Sheet!.Showing);
        s.H.Settings.DevMode = true;
        s.H.Frame();

        // The seal: the carousel alone on the page, the sheet hidden (its page, its rail's room).
        s.Click(s.Q("#race-select-button"));
        Assert.True(s.Races.Showing);
        Assert.False(s.Sheet.Showing);
        Assert.True(s.Q("main.game-page").Hidden);
        Assert.False(s.Document.Body.HasClass(Screens.Sheet.SheetScreen.RailRoomClass));
        // The carousel's × (Dev Mode's change given up): the sheet again, the carousel hidden.
        s.Click(s.Q("#races-leave"));
        Assert.False(s.Races.Showing);
        Assert.True(s.Sheet.Showing);
        Assert.False(s.Q("main.game-page").Hidden);

        // Through the maker: the sheet stays hidden until Begin ("Use this look" for the hero's own race) shows it.
        s.Click(s.Q("#race-select-button"));
        s.Click(s.Q("#races-choose"));
        Assert.True(s.Maker.Showing);
        Assert.False(s.Sheet.Showing);
        s.Click(s.Q("#maker-begin"));
        Assert.True(s.Sheet.Showing);
        Assert.False(s.Maker.Showing || s.Races.Showing);

        // Outside Dev Mode the seal does nothing (disabled; a click dispatched to it all the same): the sheet stays.
        s.H.Settings.DevMode = false;
        s.H.Frame();
        s.Q("#race-select-button").DispatchEvent(new Statventure.UI.Dom.UiEvent("click"));
        Assert.True(s.Sheet.Showing);
        Assert.False(s.Races.Showing);
    }
}
