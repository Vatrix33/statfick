using System.Numerics;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.Things;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Shops;
using Statventure.Records;
using Statventure.Render3D;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The cauldron and the anvil living in their windows (GM6 step C3; Docs/Game/Towns.md, "How it works"): what is in the picture when, what
/// moves and for how long, that nothing waits for it, and that at rest nothing is drawn. How they look is <see cref="ThingGoldenTests"/>'.
/// </summary>
[Collection("GPU")]
public class FixtureViewTests(GpuFixture gpu) : IDisposable
{
    const string Health = "consumable-potion-of-greater-health", Mint = "ingredient-meadowmint";
    static readonly string[] Three = ["redcap-berry", "troll-blood", "old-growth-amber"];
    static string Herb(string name) => "ingredient-" + name;
    static string Sword => ShopWindow.Forged("longsword", 11);

    readonly LiveViewData _data = new(shipped: true);

    public void Dispose() => _data.Dispose();

    LiveShop Brewing(params string[] recipes)
    {
        var shop = new LiveShop(gpu.Device, _data.Data, hero: ShopWindow.Hero([.. Three.SelectMany(name => Enumerable.Repeat(Herb(name), 3)), .. Enumerable.Repeat(Mint, 4)]));
        shop.W.Towns.Learned = recipes;
        shop.W.OpenApothecary("brewing");
        return shop;
    }

    LiveShop Reforging(string kind = "blacksmith", IEnumerable<string>? pack = null)
    {
        var shop = new LiveShop(gpu.Device, _data.Data, hero: ShopWindow.Hero(pack ?? ShopWindow.Arms, purse: (75, 40, 60)));
        shop.W.Open(kind, "reforge");
        return shop;
    }

    // ---------- The cauldron ----------

    /// <summary>The picture has the pot with its brew and ladle, what lies in the boxes, and a fire as soon as that is something.</summary>
    [Fact]
    public void ThePotHoldsWhatLiesInTheBoxes()
    {
        using var shop = Brewing();
        string[] all = [ThingLooks.Cauldron, ThingLooks.Brew, ThingLooks.Ladle, ThingLooks.Fire, .. Three.Select(Herb), Mint];
        IReadOnlyList<string> In() => shop.In(shop.Pot, all);
        string[] empty = [ThingLooks.Cauldron, ThingLooks.Brew, ThingLooks.Ladle], cooking = [.. empty, ThingLooks.Fire];
        Assert.Equal(empty, In());
        shop.Put(Three[0]);
        Assert.Equal([.. cooking, Herb(Three[0])], In());
        shop.Put(Three[0], "meadowmint");
        Assert.Equal([.. cooking, Herb(Three[0]), Herb(Three[0]), Mint], In());
        shop.W.Press("[data-cauldron-slot=\"0\"]");
        Assert.Equal([.. cooking, Herb(Three[0]), Mint], In());
        shop.W.Press("[data-cauldron-clear]");
        Assert.Equal(empty, In());
    }

    /// <summary>Three that a known recipe asks for have the colour of what they make; the same three unknown stay the murk they mix to (GM6-86).</summary>
    [Fact]
    public void TheBrewTellsOnlyAKnownRecipe()
    {
        Vector4 Brew(params string[] recipes)
        {
            using var shop = Brewing(recipes);
            shop.Put(Three);
            return shop.ColourIn(shop.Pot, ThingLooks.Brew, "brew");
        }
        var potion = ThingLooks.Of(_data.Data, Health)!.Brew!;
        var murk = BrewColours.Of([.. Three.Select(name => ThingLooks.Of(_data.Data, Herb(name))!.Brew)], null);
        Assert.NotEqual(potion, murk);
        Assert.Equal(Colors.LinearFromHex(potion), Brew(Health));
        Assert.Equal(Colors.LinearFromHex(murk), Brew());
        // Another recipe known tells nothing about these three.
        Assert.Equal(Colors.LinearFromHex(murk), Brew("consumable-potion-of-lesser-mana"));
    }

    /// <summary>
    /// A brew is stirred for 1.2 seconds: what lay in it melts and what it made comes up, whatever is done meanwhile. What is laid in
    /// while it works lies in the pot when it is over.
    /// </summary>
    [Fact]
    public void ABrewShowsWhatWasBrewedAndThenWhatLiesThere()
    {
        using var shop = Brewing(Health);
        string[] all = [.. Three.Select(Herb), Health, Mint];
        shop.Put(Three);
        // A few bubbles at rest, many more while it is stirred.
        Assert.Equal(3, shop.In(shop.Pot, ThingLooks.Bubble).Count);
        shop.W.Press("[data-cauldron-brew]");
        Assert.Contains("Greater Health", shop.W.Said);
        Assert.Equal(3, shop.In(shop.Pot, all).Count(name => name != Health));
        shop.Play(0.3);
        Assert.InRange(shop.In(shop.Pot, ThingLooks.Bubble).Count, 5, 10);
        // Nothing waits: the next one goes in at once.
        shop.Put("meadowmint");
        Assert.Contains("Meadowmint", shop.W.Q("[data-cauldron-slot=\"0\"]").TextContent);
        Assert.Equal([.. Three.Select(Herb)], shop.In(shop.Pot, all));
        shop.Play(0.55);
        Assert.Equal([Health], shop.In(shop.Pot, all));
        Assert.InRange(shop.Pot.At!.Value, 0.8, 0.95);
        shop.Play(0.5);
        Assert.Null(shop.Pot.At);
        Assert.Equal([Mint], shop.In(shop.Pot, all));
    }

    /// <summary>A second brew while the first is still being stirred begins anew.</summary>
    [Fact]
    public void ASecondBrewBeginsAnew()
    {
        using var shop = Brewing(Health);
        shop.Put(Three);
        shop.W.Press("[data-cauldron-brew]");
        shop.Play(0.6);
        shop.Put(Three);
        shop.W.Press("[data-cauldron-brew]");
        Assert.InRange(shop.Pot.At!.Value, 0, 0.05);
        shop.Play(1);
        Assert.NotNull(shop.Pot.At);
        shop.Play(0.4);
        Assert.Null(shop.Pot.At);
    }

    /// <summary>At rest the pot is drawn once for each change, however long the window stands open; while it brews every frame is a new picture.</summary>
    [Fact]
    public void AtRestNothingIsDrawnAgain()
    {
        using var shop = Brewing(Health);
        shop.Play(0.2);
        var view = shop.Pot.View;
        Assert.Equal(1, view.RenderCount);
        shop.Put(Three);
        shop.Play(0.5);
        Assert.Equal(2, view.RenderCount);
        // The window written again with the same in the boxes.
        shop.Pot.Show(new PotContents([.. Three.Select(Herb)], Health));
        shop.Play(0.1);
        Assert.Equal(2, view.RenderCount);
        // In a narrower place: once, seen from farther off, so that it is whole.
        (Vector3, Vector3, float, float) From() => (view.Camera.Position, view.Camera.Target, view.Camera.VerticalFieldOfView, view.Camera.OrthographicHeight);
        var seen = From();
        shop.PotSurface.SetStyle("width", "120px");
        shop.Play(0.1);
        Assert.Equal(3, view.RenderCount);
        Assert.NotEqual(seen, From());
        shop.PotSurface.SetStyle("width", null);
        shop.Play(0.1);
        Assert.Equal(4, view.RenderCount);
        Assert.Equal(seen, From());
        shop.W.Press("[data-cauldron-brew]");
        shop.Play(1);
        Assert.InRange(view.RenderCount, 62, 66);
        shop.Play(0.5);
        var over = view.RenderCount;
        shop.Play(0.5);
        Assert.Equal(over, view.RenderCount);
    }

    /// <summary>Where nothing may move, a brew shows what it made at once and as long, in one picture that stands still.</summary>
    [Fact]
    public void WithoutMotionABrewIsOneStillPicture()
    {
        using var shop = Brewing(Health);
        shop.Unmoved = true;
        shop.Put(Three);
        shop.Draw();
        var before = shop.Pot.View.RenderCount;
        shop.W.Press("[data-cauldron-brew]");
        Assert.Equal([Health], shop.In(shop.Pot, [.. Three.Select(Herb), Health]));
        shop.Play(1);
        Assert.Equal(before + 1, shop.Pot.View.RenderCount);
        shop.Play(0.4);
        Assert.Equal(before + 2, shop.Pot.View.RenderCount);
        Assert.Empty(shop.In(shop.Pot, [.. Three.Select(Herb), Health]));
    }

    /// <summary>Movements switched off in the middle of one: the pot shows at once what stands still for it, and the hammer goes.</summary>
    [Fact]
    public void AMovementEndsWhereNothingMayMoveAnyMore()
    {
        using (var shop = Brewing(Health))
        {
            shop.Put(Three);
            shop.W.Press("[data-cauldron-brew]");
            shop.Play(0.3);
            string[] all = [.. Three.Select(Herb), Health];
            Assert.DoesNotContain(Health, shop.In(shop.Pot, all));
            shop.Unmoved = true;
            Assert.Equal([Health], shop.In(shop.Pot, all));
            var drawn = shop.Pot.View.RenderCount;
            shop.Play(0.5);
            Assert.Equal(drawn, shop.Pot.View.RenderCount);
            shop.Play(0.5);
            Assert.Empty(shop.In(shop.Pot, all));
        }
        using (var shop = Reforging())
        {
            shop.W.Lay(ShopWindow.Dagger);
            Reforge(shop);
            shop.Play(0.2);
            Assert.NotEmpty(shop.In(shop.Anvil, ThingLooks.Hammer));
            shop.Unmoved = true;
            Assert.Empty(shop.In(shop.Anvil, ThingLooks.Hammer, ThingLooks.Spark));
        }
    }

    /// <summary>A mod's model without a mesh, which its check lets pass, isn't seen, and nothing else is the worse for it.</summary>
    [Fact]
    public void AModelWithoutAMeshIsNotSeen()
    {
        const string empty = "ingredient-empty";
        var model = new ModelData { Nodes = [], Meshes = [], Materials = [], Skins = [], Roots = [] };
        Assert.Empty(RecordChecks.Check(model));
        using var data = new LiveViewData(shipped: true, extra: new Dictionary<string, object> { [ThingLooks.PathOf(empty)] = new ThingLook { Model = "models/things/empty/model" }, ["models/things/empty/model"] = model });
        using var shop = new LiveShop(gpu.Device, data.Data);
        shop.W.OpenApothecary("brewing");
        string[] all = [ThingLooks.Cauldron, ThingLooks.Fire, Mint];
        var log = GameTesting.CaptureLog(() =>
        {
            shop.Pot.Show(new PotContents([empty, Mint]));
            Assert.Equal(all, shop.In(shop.Pot, all));
        });
        Assert.Contains(log, line => line.Contains(empty, StringComparison.Ordinal));
        shop.W.H.Key("Escape", "Escape");
        shop.Play(0.1);
        Assert.Equal(0, shop.Pictures.Items.Pictures.Shelf.Rented);
    }

    /// <summary>What a mod adds without a look takes part without being seen: it leaves the water as it is, and what it makes doesn't come up.</summary>
    [Fact]
    public void WhatHasNoLookIsNotSeen()
    {
        using var shop = Brewing();
        var pot = shop.Pot;
        pot.Show(new PotContents(["ingredient-of-a-mod"]));
        string[] all = [ThingLooks.Cauldron, ThingLooks.Fire];
        Assert.Equal(all, shop.In(pot, all));
        Assert.Equal(Colors.LinearFromHex(BrewColours.Water), shop.ColourIn(pot, ThingLooks.Brew, "brew"));
        pot.Show(new PotContents(["ingredient-of-a-mod", Mint, Mint], "consumable-of-a-mod"));
        Assert.Equal(Colors.LinearFromHex(BrewColours.Of([null, .. Enumerable.Repeat(ThingLooks.Of(_data.Data, Mint)!.Brew, 2)], null)), shop.ColourIn(pot, ThingLooks.Brew, "brew"));
        pot.Brew(new PotContents(["ingredient-of-a-mod"], "consumable-of-a-mod"));
        shop.Play(1);
        Assert.Equal(all, shop.In(pot, all));
    }

    /// <summary>Closed, neither window holds a picture or a model, in the middle of a movement too; the anvil's goes when another tab is shown.</summary>
    [Fact]
    public void AClosedWindowLetsItsPicturesGo()
    {
        using var shop = Brewing(Health);
        var shelf = shop.Pictures.Items.Pictures.Shelf;
        shop.Put(Three);
        shop.W.Press("[data-cauldron-brew]");
        shop.Play(0.2);
        var (pot, view) = (shop.PotSurface, shop.Pot);
        Assert.True(shelf.Rented > 0);
        shop.W.H.Key("Escape", "Escape");
        var at = view.At;
        shop.Play(0.1);
        Assert.Equal(at, view.At);
        Assert.Null(shop.Pictures.Fixtures.In(pot));
        Assert.Equal(0, shelf.Rented);

        shop.W.Towns.Place = ShopWindow.Millhaven;
        shop.W.Open("blacksmith", "reforge");
        shop.W.Press("[data-reforge-slot]");
        var anvil = shop.AnvilSurface;
        Assert.NotNull(shop.Pictures.Fixtures.In(anvil));
        shop.W.Click("#shop-sell-mode");
        Assert.Null(shop.Pictures.Fixtures.In(anvil));
        shop.W.Click("#shop-reforge-mode");
        Assert.NotNull(shop.Pictures.Fixtures.In(shop.AnvilSurface));
        shop.W.H.Key("Escape", "Escape");
        shop.Play(0.1);
        Assert.Null(shop.Pictures.Fixtures.In(anvil));
        Assert.Equal(0, shelf.Rented);
    }

    // ---------- The anvil ----------

    /// <summary>The anvil is empty until a piece is chosen; then the hero's own lies there, whatever parts are being tried; reforged, the new one (GM6-88).</summary>
    [Fact]
    public void ThePieceBeingReforgedLiesOnTheAnvil()
    {
        using var shop = Reforging();
        shop.Draw();
        Assert.Null(shop.Anvil.Piece);
        Assert.Equal(1, shop.Anvil.View.RenderCount);
        var bare = shop.Anvil.View.Items.Count;
        shop.W.Lay(ShopWindow.Dagger);
        shop.Draw();
        Assert.Equal(ShopWindow.Dagger, shop.Anvil.Piece?.Id);
        Assert.Equal(bare + shop.Anvil.Laid.Count, shop.Anvil.View.Items.Count);
        Assert.NotEmpty(shop.Anvil.Laid);

        shop.W.Press(ShopWindow.Part(1));
        var option = shop.W.Rows.First(row => !row.HasClass("is-previewed"));
        option.Descendants().First(e => e.Tag == "button").Click();
        shop.Play(0.2);
        Assert.NotNull(shop.W.S.Find(".reforge-result"));
        Assert.Equal((ShopWindow.Dagger, 2), (shop.Anvil.Piece?.Id, shop.Anvil.View.RenderCount));

        var before = shop.Anvil.Laid.ToList();
        shop.W.Press("#reforge-button");
        shop.Draw();
        Assert.NotEqual(ShopWindow.Dagger, shop.Anvil.Piece?.Id);
        Assert.Contains(shop.Anvil.Piece!.Id, shop.W.Now.Gear!.Items);
        Assert.False(before.Select(item => (item.Mesh, item.Color)).SequenceEqual(shop.Anvil.Laid.Select(item => (item.Mesh, item.Color))));

        shop.W.Press("[data-reforge-clear]");
        shop.Play(1);
        Assert.Equal((null, bare), (shop.Anvil.Piece, shop.Anvil.View.Items.Count));
    }

    /// <summary>What a piece on the anvil is made of is given back when it is taken off, when another one lies there, and with the window.</summary>
    [Fact]
    public void WhatLayOnTheAnvilIsGivenBack()
    {
        using var shop = Reforging();
        var shelf = shop.Pictures.Items.Pictures.Shelf;
        shop.Draw();
        var bare = shelf.Rented;
        shop.W.Lay(ShopWindow.Dagger);
        shop.Draw();
        var laid = shelf.Rented;
        Assert.True(laid > bare);
        Reforge(shop);
        shop.Play(1);
        // As many parts as before; and by now the hammer and the sparks.
        Assert.InRange(shelf.Rented, laid, laid + 2);
        var moved = shelf.Rented - laid;
        shop.W.Press("[data-reforge-clear]");
        Assert.Equal(bare + moved, shelf.Rented);
        shop.W.Lay(Sword);
        Assert.True(shelf.Rented > bare + moved);
        shop.W.H.Key("Escape", "Escape");
        shop.Play(0.1);
        Assert.Equal(0, shelf.Rented);
    }

    static void Reforge(LiveShop shop)
    {
        shop.W.Press(ShopWindow.Part(1));
        shop.W.Rows.First(row => !row.HasClass("is-previewed")).Descendants().First(e => e.Tag == "button").Click();
        shop.W.H.Frame();
        shop.W.Press("#reforge-button");
    }

    /// <summary>
    /// A reforge is two blows of the hammer with sparks, 0.9 seconds, over whatever is done meanwhile (GM6-90): the stage written anew in
    /// between keeps the picture. A second one begins anew.
    /// </summary>
    [Fact]
    public void AReforgeIsTwoBlows()
    {
        using var shop = Reforging();
        shop.W.Lay(ShopWindow.Dagger);
        string[] all = [ThingLooks.Hammer];
        Assert.Empty(shop.In(shop.Anvil, all));
        Reforge(shop);
        Assert.Contains("is-success", shop.W.Said);
        var (surface, view, sparks) = (shop.AnvilSurface, shop.Anvil, new List<bool>());
        for (var frame = 0; frame < 51; frame++)
        {
            shop.Play(1 / 60.0);
            if (frame == 20)
                shop.W.Press(ShopWindow.Part(2));
            Assert.Same(surface, shop.AnvilSurface);
            Assert.Same(view, shop.Anvil);
            Assert.Equal(all, shop.In(view, all));
            sparks.Add(shop.In(view, ThingLooks.Spark).Count > 0);
        }
        // They fly twice, from each blow on.
        Assert.Equal(2, Enumerable.Range(1, sparks.Count - 1).Count(i => sparks[i] && !sparks[i - 1]) + (sparks[0] ? 1 : 0) + (sparks[20..34].All(flies => flies) ? 1 : 0));
        Reforge(shop);
        Assert.InRange(view.At!.Value, 0, 0.05);
        shop.Play(1);
        Assert.Null(view.At);
        Assert.Empty(shop.In(view, ThingLooks.Hammer, ThingLooks.Spark));
        var over = view.View.RenderCount;
        shop.Play(0.5);
        Assert.Equal(over, view.View.RenderCount);
    }

    /// <summary>Where nothing may move there is no hammer, only the piece with its new part.</summary>
    [Fact]
    public void WithoutMotionTheHammerStaysAway()
    {
        using var shop = Reforging();
        shop.Unmoved = true;
        shop.W.Lay(ShopWindow.Dagger);
        Reforge(shop);
        Assert.Contains("is-success", shop.W.Said);
        Assert.Null(shop.Anvil.At);
        Assert.NotEqual(ShopWindow.Dagger, shop.Anvil.Piece?.Id);
        Assert.Empty(shop.In(shop.Anvil, ThingLooks.Hammer, ThingLooks.Spark));
    }

    /// <summary>At the Tailor's a table stands there, with nothing on it and no hammer, and the words call it so (GM6-91).</summary>
    [Fact]
    public void TheTailorHasATable()
    {
        using var shop = Reforging("tailor", ShopWindow.Clothes);
        string[] all = [ThingLooks.Anvil, ThingLooks.Table, ThingLooks.Hammer, ThingLooks.Spark];
        Assert.Equal([ThingLooks.Table], shop.In(shop.Anvil, all));
        var bare = shop.Anvil.View.Items.Count;
        shop.W.Lay(ShopWindow.Robe);
        Reforge(shop);
        Assert.Contains("is-success", shop.W.Said);
        Assert.Equal([ThingLooks.Table], shop.In(shop.Anvil, all));
        Assert.Equal((bare, null), (shop.Anvil.View.Items.Count, shop.Anvil.At));
        // The next shop's window has its own.
        shop.W.Open("blacksmith", "reforge");
        Assert.Equal([ThingLooks.Anvil], shop.In(shop.Anvil, all));
        // One place asked for the table after the anvil shows the table.
        shop.Pictures.Fixtures.ShowTable(shop.AnvilSurface);
        Assert.Equal([ThingLooks.Table], shop.In(shop.Anvil, all));
    }

    /// <summary>In a low window the picture is small and its lines are the small pictures' thin ones, by the page's pixels, not the screen's; in a high one they are thicker.</summary>
    [Theory]
    [InlineData(900, 1, false)]
    [InlineData(900, 1.65f, false)]
    [InlineData(600, 1, true)]
    [InlineData(600, 1.65f, true)]
    public void ALowPictureHasThinLines(int height, float scale, bool thin)
    {
        using var shop = new LiveShop(gpu.Device, _data.Data, height: height, scale: scale, hero: ShopWindow.Hero(ShopWindow.Arms, purse: (75, 40, 60)));
        shop.W.Open("blacksmith", "reforge");
        shop.Draw();
        Assert.Equal(thin ? 88 : 150, shop.AnvilSurface.GetBoundingClientRect().Height, 1);
        var style = shop.Anvil.View.Style;
        var small = ItemPictureRules.StyleOf(style, ItemPictureSize.Small);
        Assert.Equal((thin, thin), (style.OutlineWidth <= small.OutlineWidth, style.InnerWidth <= small.InnerWidth));
    }

    /// <summary>Every kind of weapon and shield lies on the anvil's face, about as large as a smith's, within the picture; armour has no model of its own to lie there.</summary>
    [Fact]
    public void EveryWeaponAndShieldLiesOnTheAnvil()
    {
        using var shop = Reforging();
        var (tables, seen) = (ItemRulesTests.Rules.Forge.Tables, 0);
        var wrong = new List<string>();
        foreach (var type in tables.Weapons.Where(one => string.IsNullOrEmpty(one.Value.OnlyMaker)).Select(one => one.Key).Concat(tables.Armors.Keys))
            foreach (var seed in new[] { 1, 2, 3 })
            {
                shop.Anvil.Show(null, tables);
                shop.Anvil.Show(ItemRulesTests.Rules.GetOrUnavailable(ShopWindow.Forged(type, seed)), tables);
                var lies = shop.Anvil.Laid;
                if (tables.Armors.TryGetValue(type, out var armour) && armour.Category != "shield")
                {
                    if (lies.Count > 0)
                        wrong.Add($"{type}: shown");
                    continue;
                }
                seen++;
                Vector3 low = new(float.MaxValue), high = new(float.MinValue);
                foreach (var one in lies)
                    for (var corner = 0; corner < 8; corner++)
                    {
                        var (min, max) = (one.Mesh.BoundsMin, one.Mesh.BoundsMax);
                        var p = Vector3.Transform(new((corner & 1) == 0 ? min.X : max.X, (corner & 2) == 0 ? min.Y : max.Y, (corner & 4) == 0 ? min.Z : max.Z), one.Model) / 0.05f;
                        (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p));
                    }
                var length = high.X - low.X;
                if (lies.Count == 0 || low.X < -2.2f || high.X > 2.6f || length is < 2.3f or > 5 || low.Y > 1.63f || high.Y < 1.6f || (low.Z + high.Z) / 2 is < -0.6f or > 0.6f)
                    wrong.Add($"{type} {seed}: {low} to {high}");
            }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.True(seen > 30, $"only {seen}");
    }
}
