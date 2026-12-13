using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Figures;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// What the hero's figure holds of its gear (GM3 step 16; Q1, Q100; Docs/Game/Arms.md, "How it works", step 16): the
/// weapons and the shield as the humanoid family's stand-ins, nothing else; and the sheet's live figure built again into
/// the same view when what it holds changes, its clock and its framing carried on, a gear it can't wear left off.
/// </summary>
[Collection("GPU")]
public class WornGearTests(GpuFixture gpu)
{
    static string Worn(ActorEquipment equipment) =>
        string.Join(" ", WornGear.Of(ItemRulesTests.Rules, DollScreenFixtures.Gear(equipment)).Items.Select(i => $"{i.Model.Split('/')[^1]}@{i.Socket}"));

    const string Dagger = "weapon-forged-dagger-20-hmbla-bbbor-dwman-s0";

    /// <summary>
    /// A weapon in the primary hand is the sword in the right hand; in the off hand, a one-handed weapon the sword in the
    /// left hand, a shield the shield on the left arm; a two-handed weapon the sword in the right hand alone; armour,
    /// artifacts and ids the data doesn't know nothing.
    /// </summary>
    [Fact]
    public void TheFigureHoldsItsWeaponsAndShieldAsTheStandIns()
    {
        Assert.Same(WornGear.None, WornGear.Of(ItemRulesTests.Rules, null));
        Assert.Same(WornGear.None, WornGear.Of(ItemRulesTests.Rules, DollScreenFixtures.Gear(new ActorEquipment())));
        Assert.Equal(("models/humanoid/gear/sword", "models/humanoid/gear/shield"), (WornGear.Sword, WornGear.Shield));
        Assert.NotNull(ItemRulesTests.Rules.Get(Dagger));
        Assert.Equal("sword@socket.hand.R shield@socket.shield.L", Worn(DollScreenFixtures.Full.Equipment));
        Assert.Equal("sword@socket.hand.R", Worn(DollScreenFixtures.TwoHanded.Equipment));
        Assert.Equal("sword@socket.hand.R sword@socket.hand.L", Worn(new ActorEquipment { PrimaryHand = DollScreenFixtures.Longsword, OffHand = Dagger }));
        Assert.Equal("sword@socket.hand.L", Worn(new ActorEquipment { OffHand = Dagger }));
        Assert.Equal("shield@socket.shield.L", Worn(new ActorEquipment { OffHand = DollScreenFixtures.KiteShield, Armor = DollScreenFixtures.FullPlate }));
        Assert.Equal("", Worn(new ActorEquipment { OffHand = DollScreenFixtures.FullPlate, Armor = DollScreenFixtures.FullPlate, Artifact1 = DollScreenFixtures.Bell }));
        Assert.Equal("sword@socket.hand.R", Worn(DollScreenFixtures.Unknown.Equipment));
        Assert.Equal("", Worn(new ActorEquipment { PrimaryHand = DollScreenFixtures.Bell }));
    }

    /// <summary>Two gears are the same when they wear the same, whatever their lists; the log says what is worn.</summary>
    [Fact]
    public void GearsAreTheSameByWhatTheyWearAndSaidSo()
    {
        var sword = new FigureItem(WornGear.Sword, "socket.hand.R");
        var shield = new FigureItem(WornGear.Shield, "socket.shield.L");
        Assert.True(WornGear.Same(null, WornGear.None));
        Assert.True(WornGear.Same(new FigureGear { Items = [sword, shield] }, new FigureGear { Items = new List<FigureItem> { sword, shield } }));
        Assert.False(WornGear.Same(new FigureGear { Items = [sword, shield] }, new FigureGear { Items = [shield, sword] }));
        Assert.False(WornGear.Same(new FigureGear { Items = [sword] }, WornGear.None));
        Assert.False(WornGear.Same(new FigureGear { Garments = ["a"] }, WornGear.None));
        Assert.True(WornGear.Same(new FigureGear { Colours = new Dictionary<string, string> { ["metal"] = "steel" } }, new FigureGear { Colours = new Dictionary<string, string> { ["metal"] = "steel" } }));
        Assert.False(WornGear.Same(new FigureGear { Colours = new Dictionary<string, string> { ["metal"] = "steel" } }, new FigureGear { Colours = new Dictionary<string, string> { ["metal"] = "gold" } }));
        Assert.False(WornGear.Same(new FigureGear { Colours = new Dictionary<string, string> { ["metal"] = "steel" } }, WornGear.None));
        Assert.Equal("", WornGear.Said(null));
        Assert.Equal("", WornGear.Said(WornGear.None));
        Assert.Equal("; wearing models/humanoid/gear/sword on socket.hand.R, models/humanoid/gear/shield on socket.shield.L", WornGear.Said(new FigureGear { Items = [sword, shield] }));
        Assert.Equal("; wearing cape, models/humanoid/gear/sword on socket.hand.R", WornGear.Said(new FigureGear { Garments = ["cape"], Items = [sword] }));
    }

    static LiveFigure FigureIn(LiveHeroViews views, Statventure.UI.Dom.UiElement surface) =>
        Assert.IsType<LiveFigure>(views.ViewIn(surface));

    /// <summary>
    /// The sheet's figure with other gear is built again into the same view: the plan's items the gear's, on the clock it
    /// had, framed as without them (taking up a shield doesn't move the figure in its panel), logged with what it wears;
    /// the same gear again builds nothing; another colour of the look keeps the gear; gear the data can't give (a model it
    /// hasn't) is logged and the figure shown without it.
    /// </summary>
    [Fact]
    public void AChangeOfGearBuildsTheFigureAgainInPlace()
    {
        using var data = new LiveViewData();
        using var s = new LiveScreens(gpu.Device, data);
        var look = LiveViewData.ManLook();
        s.ReadyHero(look);
        var surface = s.Surface.Sheet;
        var live = FigureIn(s.Sheet, surface);
        var bare = live.Figure!;
        Assert.Same(WornGear.None, live.Gear);
        Assert.Empty(live.Actor!.Items);
        s.H.Wait(0.5);
        var camera = live.View.Camera;
        var armed = new FigureGear { Items = [new FigureItem(WornGear.Sword, "socket.hand.R"), new FigureItem(WornGear.Shield, "socket.shield.L")] };
        var time = live.Actor!.Animator.Time;
        var said = GameTesting.CaptureLog(() => s.Sheet.ShowFigure(surface, "human", look, armed)).Where(l => l.Contains("[Figures]", StringComparison.Ordinal)).ToList();
        Assert.Same(live, FigureIn(s.Sheet, surface));
        Assert.NotSame(bare, live.Figure);
        Assert.Equal(armed.Items, live.Figure!.Plan.Items);
        Assert.Equal(2, live.Actor!.Items.Count);
        Assert.Same(armed, live.Gear);
        Assert.Equal(time, live.Actor.Animator.Time, 9);
        Assert.Equal("stand", live.Actor.Animator.Machine!.StateOf("base"));
        Assert.Equal([$"Info [Figures] #hero-view: the human's figure, {Screens.Races.HeroLines.Look(look)}{WornGear.Said(armed)}"], said);
        s.H.Frame();
        Assert.Equal(camera.Position, live.View.Camera.Position);
        Assert.Equal(camera.Target, live.View.Camera.Target);
        Assert.Equal(camera.OrthographicHeight, live.View.Camera.OrthographicHeight);
        Assert.NotEqual(Portraits.CameraFor(Portraits.RestPoints(live.Actor), -45, live.Size.Width, live.Size.Height).OrthographicHeight,
            Portraits.CameraFor(Portraits.RestPoints(live.Actor, items: false), -45, live.Size.Width, live.Size.Height).OrthographicHeight);
        // The same gear, in other lists: nothing built.
        var figure = live.Figure;
        s.Sheet.ShowFigure(surface, "human", look, new FigureGear { Items = [.. armed.Items] });
        Assert.Same(figure, live.Figure);
        // Another colour of the same look: the palette in place, the gear kept.
        Assert.NotEqual("Rust", look.Colours["cloth"]);
        s.Sheet.ShowFigure(surface, "human", look with { Colours = new Dictionary<string, string>(look.Colours) { ["cloth"] = "Rust" } }, armed);
        Assert.Same(figure, live.Figure);
        Assert.Equal("Rust", live.Look!.Colours["cloth"]);
        Assert.Equal(2, live.Actor!.Items.Count);
        Assert.Same(armed, live.Gear);
        // The gear taken off: built again without it.
        s.Sheet.ShowFigure(surface, "human", look, WornGear.None);
        Assert.NotSame(figure, live.Figure);
        Assert.Empty(live.Actor!.Items);
        Assert.Same(WornGear.None, live.Gear);
        // A model the data hasn't: logged, the figure without it (and asked again, the same: nothing built twice).
        var missing = new FigureGear { Items = [new FigureItem("models/humanoid/gear/nothing-here", "socket.hand.R")] };
        said = GameTesting.CaptureLog(() => s.Sheet.ShowFigure(surface, "human", look, missing)).Where(l => l.Contains("[Figures]", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, said.Count);
        Assert.StartsWith("Warning [Figures] #hero-view: the human's gear can't be worn (", said[0], StringComparison.Ordinal);
        Assert.EndsWith("): the figure shown without it", said[0], StringComparison.Ordinal);
        Assert.Equal($"Info [Figures] #hero-view: the human's figure, {Screens.Races.HeroLines.Look(look)}", said[1]);
        Assert.Same(live, FigureIn(s.Sheet, surface));
        Assert.Empty(live.Actor!.Items);
        Assert.Same(WornGear.None, live.Gear);
    }
}
