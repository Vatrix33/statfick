using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;
using Statventure.UI.Style;

namespace Statventure.Game.Tests;

/// <summary>
/// The "Reforge" tab's behaviour (GM6 step B3; Docs/Game/Towns.md, "How it works"): what the anvil takes, choosing parts and paying,
/// the parts' cards, where the focus goes, what is forgotten when. That it looks like the old one is <see cref="ShopReferenceTests"/>', the
/// anvil's rules are <see cref="AnvilTests"/>'.
/// </summary>
public class AnvilTabTests
{
    const string Slot = "[data-reforge-slot]", Commit = "#reforge-button", Clear = "[data-reforge-clear]", List = "#shop-stock-list", Card = ".reforge-part-card";
    static string Sword => ShopWindow.Forged("longsword", 11);
    static string Part(int index) => ShopWindow.Part(index);

    static ShopWindow Smith(IEnumerable<string>? pack = null, (int, int, int)? purse = null, float width = 1440, float height = 950, float scale = 1, GearOwner[]? companions = null)
    {
        var w = new ShopWindow(width, height, scale, hero: ShopWindow.Hero(pack ?? ShopWindow.Arms, purse: purse));
        w.Towns.Companions = new ShopWindow.Party(companions ?? []);
        // With no pointer used, so the focus is the keyboard's until a test clicks.
        w.Open("blacksmith");
        w.Press("#shop-reforge-mode");
        return w;
    }

    /// <summary>Clicks a part on offer, scrolled to with the wheel.</summary>
    static void Pick(ShopWindow w, string material, string maker)
    {
        w.Option(material, maker).ScrollIntoView(ScrollAlign.Center);
        w.H.Frame();
        w.H.Click(ButtonOf(w.Option(material, maker)));
    }

    static void Focuses(ShopWindow w, string selector) => Assert.Same(w.Q(selector), w.Document.FocusedElement);
    static void Key(ShopWindow w, string key) => w.H.Key(key, key);
    static string Text(UiElement element) => string.Join(" ", element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    static UiElement In(UiElement element, string selector) => element.Descendants().First(e => e.Matches(selector));
    static UiElement ButtonOf(UiElement row) => In(row, "button");

    /// <summary>What lies on the anvil, as it reads: the piece, its parts, what it becomes, the cost, and why it can't be reforged.</summary>
    static string Stage(ShopWindow w)
    {
        if (w.S.Find(Slot) is { } slot)
            return Text(slot);
        string Of(string selector) => w.S.Find(selector) is { } element ? Text(element) : "";
        var changed = string.Concat(new[] { 1, 2 }.Where(index => w.Q(Part(index)).HasClass("is-changed")).Select(index => $" {index + 1}*"));
        Assert.Equal(Of(".reforge-reason").Length > 0, w.Q(Commit).IsDisabled);
        Assert.Equal(Of(".reforge-reason"), w.Q(Commit).GetAttribute("title") ?? "");
        return $"{Of(".reforge-piece-name")};{changed} {Of(".reforge-result")}; {Of(".reforge-cost strong")}; {Of(".reforge-reason")}";
    }

    static List<string> Pieces(ShopWindow w) => [.. w.Rows.Select(row => $"{ShopWindow.Name(row)}: {Text(row.Descendants().First(e => e.Tag == "small"))}")];

    // ---------- Which shops have one ----------

    [Fact]
    public void TheBlacksmithAndTheTailorHaveOneAndTheGeneralStoreNone()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([ShopWindow.Robe, ShopWindow.Bow]));
        w.Open("blacksmith", "reforge");
        w.Press(Slot);
        Assert.Equal([Sword, w.Now.GearOrEmpty.Equipment.Armor, ShopWindow.Bow], w.Rows.Select(row => row.GetAttribute("data-shop-entry")!.Split('|')[1]));
        w.Open("tailor", "reforge");
        w.Press(Slot);
        Assert.Equal([ShopWindow.Robe], w.Rows.Select(row => row.GetAttribute("data-shop-entry")!.Split('|')[1]));
        // An open one that becomes the General Store shows its first tab, and the anvil's can't be reached.
        w.Open("general");
        Assert.Equal("buy", w.Screen.Frame.Mode);
        w.Document.UpdateLayout();
        Assert.False(w.Q("#shop-reforge-mode").IsFocusable);
        w.Open("blacksmith");
        Assert.True(w.Q("#shop-reforge-mode").IsFocusable);
    }

    /// <summary>GM6-10, GM6-19, GM6-21: the worn ones first, each with a row of its own, then the spare; then the companions'.</summary>
    [Fact]
    public void ItListsEachPieceAndWhereItIs()
    {
        using var w = Smith([Sword, ShopWindow.Dagger, ShopWindow.Dagger, ShopWindow.Robe], companions: [ShopWindow.Torvald]);
        Assert.Equal("Click the anvil's free slot to choose a piece.", w.Q(List).TextContent);
        Assert.Equal(("Place a piece on the anvil", "false"), (Stage(w), w.Q(Slot).GetAttribute("aria-pressed")));
        w.Click(Slot);
        Assert.Equal(("Choose a piece from the list", "true"), (Stage(w), w.Q(Slot).GetAttribute("aria-pressed")));
        Assert.Equal(
        [
            "Empowered Damascus Steel Longsword: Uncommon Your pack · equipped", "Empowered Damascus Steel Longsword: Uncommon Your pack",
            "Fortified Dwarven Steel Full Plate: Uncommon Your pack · equipped", "Surehit Steel Dagger: Common Your pack · ×2",
            "Empowered Lumium Greataxe: Rare Torvald · worn", ShopWindow.NameOf(ShopWindow.Torvald.Gear.Equipment.Armor!) + ": " + Text(w.Rows[^1].Descendants().First(e => e.Tag == "small")),
        ], Pieces(w));
        // Each with its picture; the anvil itself has none yet.
        Assert.All(w.Rows, row => Assert.Equal("still " + row.GetAttribute("data-shop-entry")!.Split('|')[1], w.Views.Shown[In(row, "surface")]));
        Assert.Equal(w.Rows.Count, w.Views.Shown.Count);
        w.Click("#shop-sell-mode");
        Assert.All(w.Views.Shown.Keys, surface => Assert.NotNull(surface.Document));
    }

    [Fact]
    public void ItSaysWhenThereIsNothingToReforge()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero() with { Gear = new() { Items = [ShopWindow.Robe] } });
        w.Open("blacksmith", "reforge");
        Key(w, "Tab");
        w.Q(Slot).Focus();
        Key(w, "Enter");
        Assert.Equal("Nothing you or your companions carry can be reforged here.", w.Q(List).TextContent);
        Focuses(w, Slot);
    }

    // ---------- Reforging ----------

    [Fact]
    public void TheChosenPartsArePaidForAndTheNewPieceStaysOnTheAnvil()
    {
        using var w = Smith();
        w.Click(Slot);
        w.Click($"[data-reforge-piece=\"player|{ShopWindow.Bow}|spare\"]");
        Assert.Equal("Rare Critical Gold-Manyullin Alloy Compound Bow Your pack; ; 0 Silver; Choose a new part first.", Stage(w));
        Assert.Equal("Click part 2 or part 3 on the anvil to see every part that can take its place.", w.Q(List).TextContent);
        w.Click(Part(1));
        Pick(w, "Damascus Steel", "Dwarven");
        Assert.Equal("Rare Critical Gold-Manyullin Alloy Compound Bow Your pack; 2* New: Damascus Steel Reinforcement; 18 Gold; ", Stage(w));
        w.Click(Part(2));
        Pick(w, "Golden Thread", "Elven");
        var said = Stage(w);
        Assert.StartsWith("Rare Critical Gold-Manyullin Alloy Compound Bow Your pack; 2* 3* New: Damascus Steel Reinforcement, Golden Thread ", said);
        w.Click(Part(2));
        var before = w.Now;
        w.Click(Commit);
        // The purse, the pack, the count and the message; the new piece lies there, no part chosen and no list open.
        Assert.Equal("Click part 2 or part 3 on the anvil to see every part that can take its place.", w.Q(List).TextContent);
        var made = w.Now.GearOrEmpty.Items.Except(before.GearOrEmpty.Items).Single();
        Assert.Equal(before.GearOrEmpty.Items.Select(id => id == ShopWindow.Bow ? made : id), w.Now.GearOrEmpty.Items);
        var paid = ShopRules.WalletValue(before.Purse) - ShopRules.WalletValue(w.Now.Purse);
        Assert.Contains($"; {ShopRules.FormatPrice(paid)}; ", said);
        Assert.Equal(ShopRules.FormatPrice(ShopRules.WalletValue(w.Now.Purse)), w.Q("#shop-purse").TextContent);
        Assert.Equal(new ReforgeCounts(1, 1), w.Towns.Reforged);
        Assert.StartsWith("is-success: Critical Gold-Manyullin Alloy Compound Bow was reforged", w.Said);
        Assert.Equal($"Rare {ShopWindow.NameOf(made)} Your pack; ; 0 Silver; Choose a new part first.", Stage(w));
        Assert.Equal("Damascus Steel", Text(w.Q(Part(1) + " strong")));
        Assert.DoesNotContain(SoundNames.Refused, w.H.Sounds);
        // The next character begins at none.
        w.Click("#shop-modal .modal-close");
        SheetHeroes.Open(w.S, "Another", ShopWindow.Hero(), SheetHeroes.Look("human"));
        Assert.Equal(default, w.Towns.Reforged);
    }

    /// <summary>A worn piece reforged without the part that gave HP: the hero has no more than the maximum it leaves them.</summary>
    [Fact]
    public void TheHerosHpGoWithThePartThatGaveThem()
    {
        var plate = ShopWindow.Forged("full-plate", 4);
        using var w = new ShopWindow(hero: ShopWindow.Hero() with { Hp = 259, Gear = new() { Items = [plate], Equipment = new() { Armor = plate } } });
        Assert.Equal("259", w.S.Q("#hp-max").TextContent);
        w.Open("blacksmith").Press("#shop-reforge-mode");
        w.Lay(plate, slot: "Armor");
        w.Choose(1, "Linen", "Roundtable");
        w.Press(Commit);
        Assert.Equal("240", w.S.Q("#hp-max").TextContent);
        Assert.Equal(240, w.Now.Hp);
    }

    /// <summary>GM6-10: of the worn one and its spare, the row says which is reforged.</summary>
    [Fact]
    public void TheWornOneAndTheSpareAreTwo()
    {
        foreach (var (slot, place) in new[] { ("PrimaryHand", "Your pack · equipped"), ("spare", "Your pack") })
        {
            using var w = Smith([Sword]);
            w.Lay(Sword, slot: slot);
            w.Choose(1, "Iron", "Roundtable");
            w.Press(Commit);
            var gear = w.Now.GearOrEmpty;
            Assert.Equal(slot == "spare", gear.Equipment.PrimaryHand == Sword);
            Assert.Single(gear.Items, id => id == Sword);
            Assert.Contains(place + ";", Stage(w));
        }
    }

    [Fact]
    public void ACompanionsPieceIsReforgedForTheHerosCoins()
    {
        using var w = Smith(companions: [ShopWindow.Mira, ShopWindow.Torvald]);
        var (before, axe) = (w.Now, ShopWindow.Torvald.Gear.Equipment.PrimaryHand!);
        w.Lay(axe, "companion-torvald", "PrimaryHand");
        w.Choose(1, "Iron", "Roundtable");
        w.Press(Commit);
        Assert.Equal("is-success: Empowered Lumium Greataxe was reforged: Iron Pommel.", w.Said);
        Assert.Equal(before.GearOrEmpty, w.Now.GearOrEmpty);
        Assert.Equal(360, ShopRules.WalletValue(before.Purse) - ShopRules.WalletValue(w.Now.Purse));
        var now = w.Towns.Companions!.Now;
        Assert.Equal(ShopWindow.Mira.Gear.Items, now[0].Gear.Items);
        Assert.NotEqual(axe, now[1].Gear.Equipment.PrimaryHand);
        Assert.Contains("Torvald · worn;", Stage(w));
        // Its owner left, and nobody told the window: nothing is paid, and the anvil is free.
        w.Choose(1, "Steel", "Roundtable");
        w.Towns.Companions = null;
        w.H.Sounds.Clear();
        before = w.Now;
        var told = w.Fixtures.Told.Count;
        w.Q(Commit).Focus();
        w.Press(Commit);
        Assert.Equal("is-error: That piece is no longer there.", w.Said);
        Assert.Equal(["anvil: "], w.Fixtures.Told.Skip(told));
        Assert.Contains(SoundNames.Refused, w.H.Sounds);
        Assert.Same(before, w.Now);
        Assert.Equal("Place a piece on the anvil", Stage(w));
        Focuses(w, Slot);
        // Told, it is free at once.
        w.Towns.Companions = new ShopWindow.Party(ShopWindow.Torvald);
        w.Lay(axe, "companion-torvald", "PrimaryHand");
        w.Press(Part(1));
        w.Towns.Companions = null;
        w.Towns.Minutes = 13 * 60;
        Assert.Equal("Place a piece on the anvil", Stage(w));
        Assert.Equal("Click the anvil's free slot to choose a piece.", w.Q(List).TextContent);
        // What was chosen for it isn't for the next one.
        w.Towns.Companions = new ShopWindow.Party(ShopWindow.Torvald);
        w.Lay(axe, "companion-torvald", "PrimaryHand");
        w.Choose(1, "Iron", "Roundtable");
        w.Towns.Companions = null;
        w.Towns.Minutes = 25 * 60;
        w.Lay(ShopWindow.Bow);
        Assert.EndsWith("; 0 Silver; Choose a new part first.", Stage(w));
    }

    /// <summary>Fault A 21: why the button is off stands beside it, whatever the reason (<see cref="Stage"/> holds it to the button's own).</summary>
    [Fact]
    public void ItSaysWhyNothingCanBeReforged()
    {
        using var w = Smith(purse: (59, 3, 0));
        w.Lay(ShopWindow.Bow);
        Assert.EndsWith("; 0 Silver; Choose a new part first.", Stage(w));
        w.Choose(1, "Iron", "Roundtable");
        Assert.EndsWith("; 3 Gold · 60 Silver; You can't afford it.", Stage(w));
        // The reason is under the buttons, and the tab has no sale of everything.
        Assert.Same(w.Q(".reforge-actions").ElementChildren.Last(), w.Q(".reforge-reason"));
        Assert.True(w.Q("#shop-sell-unfavorited").Hidden);
        using var rich = Smith(purse: (60, 3, 0));
        rich.Lay(ShopWindow.Bow);
        rich.Choose(1, "Iron", "Roundtable");
        Assert.EndsWith("; 3 Gold · 60 Silver; ", Stage(rich));
        Assert.Null(rich.S.Find(".reforge-reason"));
    }

    // ---------- The parts on offer ----------

    [Fact]
    public void APartsListMarksWhatIsChosenAndClosesAgain()
    {
        using var w = Smith();
        w.Lay(ShopWindow.Bow);
        w.Click(Part(1));
        Assert.Equal((true, "true", "false"), (w.Q(Part(1)).HasClass("is-choosing"), w.Q(Part(1)).GetAttribute("aria-pressed"), w.Q(Part(2)).GetAttribute("aria-pressed")));
        Marks("Steel", "Elven");
        var count = w.Rows.Count;
        // Pointed at, another isn't marked, and nothing on the anvil changes.
        var stage = w.Q(Part(1));
        w.Option("Steel", "Roundtable").ScrollIntoView(ScrollAlign.Center);
        w.H.Frame();
        w.H.Move(w.H.Middle(w.Option("Steel", "Roundtable")));
        Marks("Steel", "Elven");
        Assert.Same(stage, w.Q(Part(1)));
        Pick(w, "Steel", "Roundtable");
        w.Click(Part(1));
        Marks("Steel", "Roundtable");
        Assert.Equal(count, w.Rows.Count);
        // Its own part again, and nothing is changed.
        Pick(w, "Steel", "Elven");
        Assert.EndsWith("Your pack; ; 0 Silver; Choose a new part first.", Stage(w));
        w.Click(Part(1));
        Pick(w, "Steel", "Elven");
        Assert.EndsWith("Your pack; ; 0 Silver; Choose a new part first.", Stage(w));
        w.Click(Part(1));
        w.Click(Part(1));
        Assert.Empty(w.Rows);
        Assert.False(w.Q(Part(1)).HasClass("is-choosing"));
        // The main part has no list.
        w.Click(Part(0));
        Assert.Empty(w.Rows);

        void Marks(string material, string maker)
        {
            var chosen = w.Option(material, maker);
            Assert.Equal([chosen], w.Rows.Where(row => row.HasClass("is-previewed")));
            Assert.Equal([chosen], w.Rows.Where(row => In(row, ".shop-row-price").TextContent == "Chosen"));
            Assert.Equal([chosen], w.Rows.Where(row => ButtonOf(row).TextContent == "Keep"));
        }
    }

    /// <summary>GM6-57: the part whose list is open has the ember outline alone, with the keyboard on it too; the keyboard's own ring is another.</summary>
    [Fact]
    public void ThePartWhoseListIsOpenIsOutlinedOnce()
    {
        using var w = Smith();
        w.Lay(ShopWindow.Bow);
        Focuses(w, Part(1));
        var ring = Outline(1);
        Assert.Equal(("Solid", 3f, 3f), ring);
        Key(w, "Enter");
        w.H.Frame();
        Focuses(w, Part(1));
        Assert.True(w.Q(Part(1)).HasClass("is-choosing"));
        Assert.Equal(("Solid", 2f, 1f), Outline(1));
        Key(w, "Enter");
        w.H.Frame();
        Assert.Equal(ring, Outline(1));

        (string, float, float) Outline(int index) => w.Q(Part(index)).Style! is var style ? (style.OutlineStyle.ToString(), style.OutlineWidth, style.OutlineOffset) : default;
    }

    /// <summary>Loot can have parts that no anvil has (Outlaw's): then none on offer is the chosen one.</summary>
    [Fact]
    public void AnOwnPartThatIsNotOnOfferLeavesNoneMarked()
    {
        var (forge, random) = (ItemRulesTests.Rules.Forge, ShopWindow.Mulberry32(1));
        var sword = Enumerable.Range(0, 1000).Select(_ => forge.Generate(new() { Type = "longsword", Level = 30, Source = "loot", Maker = "outlaw" }, random))
            .First(made => made.Parts.All(part => part!.Maker == "outlaw"));
        using var w = Smith([forge.Encode(sword)]);
        w.Lay(forge.Encode(sword));
        w.Press(Part(1));
        Assert.DoesNotContain(w.Rows, row => row.HasClass("is-previewed") || ButtonOf(row).TextContent == "Keep");
        ButtonOf(w.Rows[^1]).Click();
        w.H.Frame();
        w.Press(Part(1));
        Assert.Single(w.Rows, row => row.HasClass("is-previewed"));
        w.Press(Part(2));
        Assert.DoesNotContain(w.Rows, row => row.HasClass("is-previewed") || ButtonOf(row).TextContent == "Keep");
    }

    [Fact]
    public void AnotherListBeginsAtItsTop()
    {
        using var w = Smith();
        w.Lay(ShopWindow.Bow);
        w.Press(Part(1));
        w.Q(List).ScrollTop = 300;
        // Goods that come leave it where it is.
        w.Towns.Minutes = 13 * 60;
        w.H.Frame();
        Assert.Equal(300, w.Q(List).ScrollTop);
        w.Press(Part(2));
        Assert.Equal(0, w.Q(List).ScrollTop);
    }

    /// <summary>
    /// Fault T 5: the words of a part have all the room beside its price and its button; in a narrow window, where price and button have a line of
    /// their own (GM6 step C2), the row's whole width.
    /// </summary>
    [Theory]
    [InlineData(1440, 950)]
    [InlineData(820, 600)]
    public void TheWordsOfAPartHaveTheRowsWidth(int width, int height)
    {
        using var w = Smith(width: width, height: height);
        w.Lay(ShopWindow.Bow);
        w.Press(Part(1));
        w.Document.UpdateLayout();
        foreach (var row in w.Rows)
        {
            var (words, price, button) = (Rect(".shop-row-main"), Rect(".shop-row-price"), Rect(".shop-row-actions"));
            var inside = row.GetBoundingClientRect();
            if (width > 1240)
            {
                Assert.Equal(inside.Width - 5 - 20 - 20 - price.Width - button.Width, words.Width, 0.1);
                Assert.True(words.Right < price.Left);
            }
            else
            {
                Assert.Equal(inside.Width - 5 - 20, words.Width, 0.1);
                Assert.True(words.Bottom < price.Top && words.Bottom < button.Top);
                Assert.Equal(inside.Right - 11, button.Right, 0.1);
            }
            Assert.True(price.Right < button.Left && button.Right < inside.Right);
            Assert.True(words.Width > 250, $"{words.Width}");

            Statventure.Core.RectF Rect(string selector) => In(row, selector).GetBoundingClientRect();
        }
    }

    /// <summary>GM6-55: a piece that keeps its name says which parts are new, in the message's words; one that doesn't, what it becomes.</summary>
    [Fact]
    public void APieceThatKeepsItsNameShowsItsNewParts()
    {
        const string axe = "weapon-forged-greataxe-20-hfdam-elque-abrei-s0";
        using var w = Smith([axe]);
        string Line() => Text(w.Q(".reforge-result"));
        w.Lay(axe);
        Assert.Null(w.S.Find(".reforge-result"));
        w.Choose(1, "Iron", "Roundtable");
        Assert.Equal("New: Iron Pommel", Line());
        w.Choose(2, "Boreum", "Dwarven");
        Assert.Equal("New: Iron Pommel, Boreum Long Handle", Line());
        Assert.Equal("Iron Pommel, Boreum Long Handle", Text(w.Q(".reforge-result strong")));
        w.Choose(1, "Quenchwood", "Elven");
        Assert.Equal("New: Boreum Long Handle", Line());
        w.Choose(2, "Reinforced Wood", "Abyss");
        Assert.Null(w.S.Find(".reforge-result"));
        w.Choose(1, "Quenchwood", "Dwarven");
        Assert.Equal("New: Quenchwood Pommel by Dwarven", Line());
        w.Choose(1, "Quenchwood", "Elven");
        w.Choose(2, "Quenchwood", "Elven");
        Assert.Equal("Becomes Uncommon Empowered Damascus Steel Greataxe", Line());
    }

    /// <summary>GM6-20: beside a changed inscription a plainer handle makes the reforge cheaper: the saving, and under it what it all costs. Only a caster's anvil has such (GM7).</summary>
    [Fact]
    public void APartThatSavesSaysWhatItAllCosts()
    {
        var staff = "weapon-forged-staff-20-abhem1-ctbir-elblk";
        using var w = Institute(staff, out var frame, out var press);
        press(Part(2));
        press("#institute-stock-list .reforge-option:not(.is-previewed) button");
        press(Part(1));
        var prices = frame.List.ElementChildren.Select(row => In(row, ".shop-row-price")).ToList();
        Assert.Contains(prices, price => price.TextContent == "−10 Gold · 80 SilverTotal 7 Gold · 20 Silver" && price.ElementChildren.Single() is { Tag: "small", TextContent: "Total 7 Gold · 20 Silver" });
        Assert.All(prices, price => Assert.Equal(price.TextContent.StartsWith('−'), price.ElementChildren.Any()));
        // Small, on a line of its own under the saving.
        var saving = prices.First(price => price.ElementChildren.Any());
        var total = saving.ElementChildren.Single();
        Assert.Equal(11, total.Style!.FontSize);
        Assert.True(total.GetBoundingClientRect().Top > saving.GetBoundingClientRect().Top + saving.Style!.FontSize, $"{total.GetBoundingClientRect()} {saving.GetBoundingClientRect()}");
    }

    /// <summary>GM6-55: a staff's rarity is its handle's, which its name doesn't say: another is shown before the new parts.</summary>
    [Fact]
    public void ANewRarityIsShownWithTheNewParts()
    {
        const string staff = "weapon-forged-staff-20-abhem1-ctbir-elblk";
        using var w = Institute(staff, out var frame, out var press);
        press(Part(1));
        var before = In(frame.Layer, ".reforge-piece-name .rarity-tag").TextContent;
        var seen = new HashSet<bool>();
        foreach (var key in frame.List.ElementChildren.Where(row => !row.HasClass("is-previewed")).Select(row => row.GetAttribute("data-shop-entry")).ToList())
        {
            if (frame.List.ElementChildren.All(row => row.GetAttribute("data-shop-entry") != key))
                press(Part(1));
            var row = frame.List.ElementChildren.Single(row => row.GetAttribute("data-shop-entry") == key);
            var (rarity, material) = (In(row, ".rarity-tag").TextContent, ShopWindow.Name(row));
            press($"[data-reforge-choose=\"{key}\"]");
            Assert.StartsWith(rarity == before ? $"New: {material} " : $"New: {rarity} {material} ", Text(In(frame.Layer, ".reforge-result")));
            seen.Add(rarity == before);
        }
        Assert.Equal(2, seen.Count);
    }

    // ---------- The anvil's picture ----------

    const string Picture = ".reforge-anvil-art";

    /// <summary>
    /// The anvil's picture is told what lies there (GM6-88) and of a reforge (GM6-90), and of nothing else: a part that is only chosen isn't
    /// in it yet. The surface stays the same one, so what moves on it goes on; the window lets it go.
    /// </summary>
    [Fact]
    public void ThePictureIsToldWhatLiesOnTheAnvil()
    {
        using var w = Smith(purse: (0, 0, 60));
        var picture = w.Q(Picture);
        List<string> Since(int told) => [.. w.Fixtures.Told.Skip(told)];
        Assert.Equal(["anvil: "], w.Fixtures.Told);
        w.Click(Slot);
        w.Lay(Sword, slot: "PrimaryHand");
        var before = ItemRulesTests.Rules.Get(Sword)!.Name;
        Assert.Equal(["anvil: " + before], Since(1));
        w.Choose(1, "Damascus Steel", "Dwarven");
        Assert.Equal(2, w.Fixtures.Told.Count);
        w.Click(Commit);
        var after = Text(w.Q(".reforge-piece-name"));
        var told = Since(2);
        Assert.Equal(2, told.Count);
        Assert.StartsWith("anvil: ", told[0]);
        Assert.Contains(told[0]["anvil: ".Length..], after);
        Assert.NotEqual("anvil: " + before, told[0]);
        Assert.Equal("struck", told[1]);
        // At once the next one, while the hammer still strikes.
        w.Choose(1, "Steel", "Dwarven");
        Assert.True(w.Q(Part(1)).HasClass("is-changed"));
        Assert.Same(picture, w.Q(Picture));
        Assert.Equal("true", picture.GetAttribute("aria-hidden"));
        w.Click(Clear);
        Assert.Equal("anvil: ", w.Fixtures.Told[^1]);
        Assert.Equal([picture], w.Fixtures.Shown);
        w.Click("#shop-buy-mode");
        Assert.Empty(w.Fixtures.Shown);
        w.Click("#shop-reforge-mode");
        Assert.Equal([w.Q(Picture)], w.Fixtures.Shown);
        w.Screen.Frame.Close();
        w.H.Frame();
        Assert.Empty(w.Fixtures.Shown);
    }

    /// <summary>At the Tailor's her table is there, whatever is chosen, and each word for the place says so (GM6-91).</summary>
    [Fact]
    public void TheTailorWorksAtATable()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero(ShopWindow.Clothes));
        w.Open("tailor", "reforge");
        Assert.Equal("On the table", w.Q("#shop-list-title").TextContent);
        Assert.Equal("Place a piece on the table", Stage(w));
        Assert.Equal("Click the table's free slot to choose a piece.", w.Q(List).TextContent);
        w.Lay(ShopWindow.Robe);
        Assert.Equal("Click part 2 or part 3 on the table to see every part that can take its place.", w.Q(List).TextContent);
        Assert.Equal("Take it off the table", w.Q(Clear).TextContent);
        w.Press(Part(2));
        Assert.NotEmpty(w.Rows);
        Assert.Equal(["table"], w.Fixtures.Told);
        Assert.DoesNotContain("anvil", w.Q("#shop-modal").TextContent, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The picture is large (GM6-89), and low in a low window; there and here all three parts and Reforge show without scrolling. (Where a
    /// narrow window has the list above, the panel was too low for them already.)
    /// </summary>
    [Theory]
    [InlineData(1440, 950, 1f, 420, 150)]
    [InlineData(1280, 720, 1f, 420, 150)]
    [InlineData(1100, 660, 1f, 420, 88)]
    [InlineData(1100, 660, 1.65f, 420, 88)]
    [InlineData(820, 600, 1f, 350, 88)]
    public void EverythingOnTheAnvilShows(int width, int height, float scale, int wide, int high)
    {
        using var w = Smith(width: width, height: height, scale: scale);
        w.Lay(Sword, slot: "PrimaryHand");
        var (panel, picture) = (w.Q("#shop-detail").GetBoundingClientRect(), w.Q(Picture).GetBoundingClientRect());
        Assert.Equal(high, picture.Height, 0.7f);
        Assert.Equal(wide, picture.Width, 0.7f);
        if (width < 900)
            return;
        Assert.True(picture.Top >= panel.Top && picture.Bottom <= panel.Bottom && picture.Left >= panel.Left && picture.Right <= panel.Right, $"{picture} in {panel}");
        w.Choose(1, "Damascus Steel", "Dwarven");
        foreach (var selector in new[] { Part(0), Part(1), Part(2), Commit })
        {
            var place = w.Q(selector).GetBoundingClientRect();
            Assert.True(place.Top >= panel.Top && place.Bottom <= panel.Bottom, $"{selector}: {place} in {panel}");
        }
    }

    /// <summary>The Institute's anvil (GM7) with a staff on it; <paramref name="press"/> clicks what is in its window.</summary>
    static ShopWindow Institute(string staff, out ShopFrame frame, out Action<string> press)
    {
        var w = new ShopWindow(hero: ShopWindow.Hero([staff]));
        var window = frame = new ShopFrame(w.S.Parts.Ui, w.Towns.Rooms, "institute", "Close", "Tabs", [new("reforge", "Reforge")]);
        var tab = new AnvilTab(w.S.Parts.Ui, frame, w.Towns, (_, _) => { }) { Kind = ForgeAnvil.Institute };
        frame.Open(null, () => tab.Render());
        press = selector =>
        {
            In(window.Layer, selector).Click();
            w.H.Frame();
        };
        press(Slot);
        press($"[data-reforge-piece=\"player|{staff}|spare\"]");
        return w;
    }

    // ---------- The parts' cards ----------

    /// <summary>GM6-34: a card is all about its part, over the window and whole in it, under its part or, where there is no room, above.</summary>
    [Theory]
    [InlineData(1440, 950, 1f)]
    [InlineData(1440, 950, 1.65f)]
    [InlineData(820, 600, 1f)]
    [InlineData(820, 600, 1.65f)]
    public void APartsCardLiesOverTheWindow(int width, int height, float scale)
    {
        using var w = Smith(width: width, height: height, scale: scale);
        w.Lay(ShopWindow.Bow);
        // No part has the keyboard's focus, only the pointer.
        w.Q("#shop-modal .modal-close").Focus();
        var above = 0;
        foreach (var (index, says) in new[] { (0, "Gold-Manyullin Alloy"), (1, "Steel"), (2, "Steel Thread") })
        {
            // As far down as it goes, then with the part at the panel's top.
            foreach (var align in new[] { ScrollAlign.End, ScrollAlign.Start })
            {
                w.H.Move(w.H.Middle(w.Q("#shop-title")));
                Assert.Null(w.S.Find(Card));
                var part = w.Q(Part(index));
                part.ScrollIntoView(align);
                w.H.Frame();
                w.H.Move(w.H.Middle(part));
                var card = w.Q(Card);
                Assert.Equal(says, card.ElementChildren.First().TextContent);
                Assert.Same(w.Screen.Frame.Layer, card.Parent);
                Assert.Equal(card.Id, part.GetAttribute("aria-describedby"));
                w.Document.UpdateLayout();
                var (at, under) = (card.GetBoundingClientRect(), part.GetBoundingClientRect());
                Assert.True(at.Top >= 0 && at.Bottom <= height && at.Right <= width, $"{index}: {at}");
                // Its place is the old one's within the part's border (one pixel of the screen).
                var border = 1 / scale;
                if (at.Top > under.Top)
                    Assert.Equal(under.Bottom - border + 4, at.Top, 0.05);
                else
                {
                    Assert.Equal(under.Top + border - 4, at.Bottom, 0.05);
                    Assert.True(under.Bottom - border + 4 + at.Height > height - 8);
                    above++;
                }
                // Under the last part it would stick out of a narrow window: there it is 8 px off the right edge.
                Assert.Equal(MathF.Min(under.Left + border, width - 8 - at.Width), at.Left, 0.05);
                Assert.Equal(MathF.Max(240, under.Width - 2 * border), at.Width, 0.05);
                // What lies under it can be pressed through it; the card is on top all the same.
                Assert.False(OnTheCard());
                card.SetStyle("pointer-events", "auto");
                w.Document.UpdateLayout();
                Assert.True(OnTheCard());
                card.SetStyle("pointer-events", null);

                bool OnTheCard()
                {
                    var hit = w.Document.HitTest(at.Center * w.Document.Zoom)!.Value.Element;
                    return hit == card || hit.Parent == card;
                }
            }
        }
        Assert.Equal(height == 600, above > 0);
    }

    [Fact]
    public void TheCardIsThePointersPartsElseTheKeyboards()
    {
        using var w = Smith();
        w.Lay(ShopWindow.Bow);
        Shows(1);
        w.H.Move(w.H.Middle(w.Q(Part(2))));
        Shows(2);
        // Within the part, the card stays the same one.
        w.H.Move(w.H.Middle(w.Q(Part(2) + " strong")));
        Shows(2);
        w.H.Move(w.H.Middle(w.Q(".reforge-note, .reforge-cost")));
        Shows(1);
        Key(w, "Tab");
        Shows(2);
        // The button beside it has none.
        Key(w, "Tab");
        Shows(null);
        w.Q(Part(0)).Focus();
        Shows(0);
        // The main part keeps the focus when the stage is written again, though it never changes.
        w.Towns.Minutes = 13 * 60;
        w.H.Frame();
        Shows(0);
        // Focused by a click, a part shows its card only while the pointer is on it.
        w.Click(Part(1));
        Shows(1);
        w.H.Move(w.H.Middle(w.Q("#shop-title")));
        Shows(null);

        void Shows(int? index)
        {
            Assert.Equal(index is null ? [] : new[] { Text(w.Q(Part(index.Value) + " strong")) }, w.Document.Root.Descendants().Where(e => e.HasClass("reforge-part-card")).Select(card => Text(card.ElementChildren.First())));
            Assert.Equal(index is null ? [] : new[] { w.Q(Part(index.Value)) }, w.Document.Root.Descendants().Where(e => e.HasAttribute("aria-describedby") && e.HasClass("reforge-part")));
        }
    }

    [Fact]
    public void EscapeClosesTheCardThenTheWindow()
    {
        using var w = Smith();
        w.Lay(ShopWindow.Bow);
        Assert.NotNull(w.S.Find(Card));
        Key(w, "Escape");
        Assert.Null(w.S.Find(Card));
        Assert.Null(w.Q(Part(1)).GetAttribute("aria-describedby"));
        Assert.True(w.Screen.IsOpen);
        Focuses(w, Part(1));
        // It stays closed while the stage is written again, and comes back with the next part.
        w.Towns.Minutes = 13 * 60;
        w.H.Frame();
        Assert.Null(w.S.Find(Card));
        Key(w, "Tab");
        Assert.NotNull(w.S.Find(Card));
        // The next part's is written again with the stage.
        w.Towns.Minutes = 25 * 60;
        w.H.Frame();
        Assert.Equal(w.Q(Card).Id, w.Q(Part(2)).GetAttribute("aria-describedby"));
        w.H.Key("Tab", "Tab", Statventure.Platform.KeyModifiers.Shift);
        Assert.Equal("Steel", w.Q(Card).ElementChildren.First().TextContent);
        Key(w, "Escape");
        Key(w, "Escape");
        Assert.False(w.Screen.IsOpen);
        // Another shop opened over a card, or the same one again, shows none.
        foreach (var leave in new Action[] { () => { }, w.Screen.Frame.Close })
        {
            w.Open("blacksmith");
            w.Press("#shop-reforge-mode");
            w.Lay(ShopWindow.Bow);
            Assert.NotNull(w.S.Find(Card));
            leave();
            w.Open("tailor");
            Assert.Null(w.S.Find(Card));
        }
    }

    [Fact]
    public void TheCardGoesWithItsPart()
    {
        // A low window, whose stage scrolls.
        using var w = Smith(width: 1000, height: 560);
        w.Lay(ShopWindow.Bow);
        var detail = w.Q("#shop-detail");
        detail.ScrollTop = 20;
        w.H.Frame();
        Placed();
        detail.ScrollTop = 45;
        w.H.Frame();
        Placed();
        w.Document.SetViewport(960, 540);
        w.H.Frame();
        Placed();
        // In a window of any height it is 8 px off the lower edge, and below its part where there is room.
        var (below, above) = (0, 0);
        for (var height = 540; height < 840; height += 5)
        {
            w.Document.SetViewport(960, height);
            w.H.Frame();
            Placed();
            var (at, part) = (w.Q(Card).GetBoundingClientRect(), w.Q(Part(1)).GetBoundingClientRect());
            Assert.True(at.Bottom <= height - 8 && (at.Top > part.Top || part.Bottom + 3 + at.Height > height - 8), $"{height}: {at} {part}");
            _ = at.Top > part.Top ? below++ : above++;
        }
        Assert.True(below > 0 && above > 0, $"{below} {above}");
        // Where there is room neither below nor above, it stays in the window.
        w.Document.SetViewport(960, 170);
        w.H.Frame();
        w.Q(Part(1)).ScrollIntoView(ScrollAlign.Center);
        w.H.Frame();
        Assert.Equal(8, w.Q(Card).GetBoundingClientRect().Top, 0.05);
        // Out of the panel's sight it isn't shown, and it comes back with it. (No window makes the panel that low any more: GM6 step C2.)
        w.Document.SetViewport(960, 440);
        detail.SetStyle("max-height", "120px");
        w.H.Frame();
        detail.ScrollTop = 0;
        w.H.Frame();
        Assert.True(w.Q(Part(1)).GetBoundingClientRect().Top > detail.GetBoundingClientRect().Bottom);
        Assert.Equal(Visibility.Hidden, w.Q(Card).Style!.Visibility);
        detail.ScrollTop = 180;
        w.H.Frame();
        Placed();
        detail.SetStyle("max-height", null);
        // Nor where the whole window scrolls, as a narrow one does; and Escape then has no card to close.
        w.Document.SetViewport(800, 280);
        w.H.Frame();
        w.Q(Part(1)).ScrollIntoView(ScrollAlign.Center);
        w.H.Frame();
        Placed();
        var hall = w.Q("#shop-modal .shop-hall");
        w.Document.SetViewport(800, 200);
        hall.ScrollTop = 0;
        w.H.Frame();
        Assert.True(detail.GetBoundingClientRect().Top > hall.GetBoundingClientRect().Bottom);
        Assert.Equal(Visibility.Hidden, w.Q(Card).Style!.Visibility);
        Key(w, "Escape");
        Assert.False(w.Screen.IsOpen);

        void Placed()
        {
            w.Document.UpdateLayout();
            var (at, part) = (w.Q(Card).GetBoundingClientRect(), w.Q(Part(1)).GetBoundingClientRect());
            Assert.Equal(part.Left + 1, at.Left, 0.05);
            Assert.True(MathF.Abs(at.Top - part.Bottom - 3) < 0.05f || MathF.Abs(part.Top - 3 - at.Bottom) < 0.05f, $"{at} {part}");
            Assert.Equal(Visibility.Visible, w.Q(Card).Style!.Visibility);
        }
    }

    // ---------- The keyboard ----------

    /// <summary>Fault T 7: a whole reforge by the keyboard, the focus always on something that can be pressed.</summary>
    [Fact]
    public void AReforgeNeedsNoMouse()
    {
        using var w = Smith();
        w.Q("#shop-reforge-mode").Focus();
        // The anvil's slot is the next control.
        Key(w, "Tab");
        Focuses(w, Slot);
        Key(w, "Enter");
        Focuses(w, Slot);
        Key(w, "Tab");
        Assert.Same(w.Rows[0], RowOrButton(w));
        while (w.Rows.First(row => RowOrButton(w) is { } on && (on == row || on.Parent!.Parent == row)).GetAttribute("data-shop-entry")!.Split('|')[1] != ShopWindow.Bow || RowOrButton(w).Tag != "button")
            Key(w, "Tab");
        Key(w, " ");
        Focuses(w, Part(1));
        Key(w, "Enter");
        Focuses(w, Part(1));
        ButtonOf(w.Option("Iron", "Roundtable")).Focus();
        Key(w, "Enter");
        Focuses(w, Part(1));
        // The card is the new part's.
        Assert.Equal("Iron", w.Q(Card).ElementChildren.First().TextContent);
        w.Q(Commit).Focus();
        Key(w, "Enter");
        Assert.StartsWith("is-success: ", w.Said);
        // The button is off again.
        Assert.True(w.Q(Commit).IsDisabled);
        Focuses(w, Part(1));
        w.Q(Part(2)).Focus();
        Key(w, "Enter");
        Focuses(w, Part(2));
        Key(w, "Enter");
        Assert.Empty(w.Rows);
        Focuses(w, Part(2));
        w.Q(Clear).Focus();
        Key(w, "Enter");
        Focuses(w, Slot);

        static UiElement RowOrButton(ShopWindow w) => w.Document.FocusedElement!;
    }

    /// <summary>What the window itself moves the keyboard's focus to is in view too: a piece placed from the list hands it to its first part.</summary>
    [Fact]
    public void APlacedPiecesFirstPartIsInView()
    {
        using var w = Smith();
        w.Document.SetViewport(960, 440);
        w.H.Frame();
        w.Q(Slot).Focus();
        Key(w, "Enter");
        ButtonOf(w.Rows.First(row => row.GetAttribute("data-shop-entry")!.Split('|')[1] == ShopWindow.Bow)).Focus();
        var detail = w.Q("#shop-detail");
        Assert.Equal(0, detail.ScrollTop);
        Key(w, "Enter");
        Focuses(w, Part(1));
        var (at, view) = (w.Q(Part(1)).GetBoundingClientRect(), detail.GetBoundingClientRect());
        Assert.True(detail.ScrollTop > 0);
        // The scrolling stops at whole pixels.
        Assert.True(at.Top >= view.Top - 0.5 && at.Bottom <= view.Bottom + 0.5, $"{at} in {view}");
    }

    /// <summary>What the keyboard reaches in the list is in view, and what is written again or pressed with the mouse stays where it is.</summary>
    [Fact]
    public void TheListFollowsTheKeyboard()
    {
        using var w = Smith();
        w.Lay(ShopWindow.Bow);
        w.Press(Part(1));
        w.Rows[0].Focus();
        for (var press = 0; press < w.Rows.Count * 2 - 1; press++)
        {
            Key(w, "Tab");
            var (at, list) = (w.Document.FocusedElement!.GetBoundingClientRect(), w.Q(List).GetBoundingClientRect());
            Assert.True(at.Top >= list.Top - 0.5f && at.Bottom <= list.Bottom + 0.5f, $"{press}: {at} in {list}");
        }
        Assert.Same(ButtonOf(w.Rows[^1]), w.Document.FocusedElement);
        Assert.True(w.Q(List).ScrollTop > 0);
        // A list written again stays where the wheel left it, though the focus is out of sight.
        w.Q(List).ScrollTop = 0;
        w.Towns.Minutes = 13 * 60;
        w.H.Frame();
        Assert.Same(ButtonOf(w.Rows[^1]), w.Document.FocusedElement);
        Assert.Equal(0, w.Q(List).ScrollTop);
        // The mouse's focus scrolls nothing.
        w.Q(List).ScrollTop = 20;
        w.H.Frame();
        w.H.Click(w.Rows[0].GetBoundingClientRect() is var first ? new Vector2(first.Left + 20, first.Bottom - 5) : default);
        Assert.Same(w.Rows[0], w.Document.FocusedElement);
        Assert.Equal(20, w.Q(List).ScrollTop);
    }

    // ---------- What is kept, what is forgotten ----------

    [Fact]
    public void GoodsThatComeLeaveTheAnvilAsItIs()
    {
        using var w = Smith();
        w.Lay(ShopWindow.Bow);
        w.Choose(1, "Damascus Steel", "Dwarven");
        w.Press(Part(2));
        var (before, rows) = (Stage(w), w.Rows.Count);
        w.Q(Commit).Focus();
        w.Towns.Minutes = 13 * 60;
        w.H.Frame();
        Assert.Equal("New goods have arrived.", w.Said);
        Assert.Equal((before, rows), (Stage(w), w.Rows.Count));
        Focuses(w, Commit);
    }

    /// <summary>Fault T 3: what lay on an anvil lies on no other, nor there again.</summary>
    [Fact]
    public void AnotherTabOrShopOrVisitBeginsWithAnEmptyAnvil()
    {
        using var w = Smith();
        foreach (var leave in new Action[]
        {
            () => w.Press("#shop-reforge-mode"),
            () =>
            {
                w.Press("#shop-buy-mode");
                Assert.Null(w.S.Find(Part(1)));
                Assert.Null(w.S.Find(Card));
                w.Press("#shop-reforge-mode");
            },
            () => w.Open("tailor", "reforge"),
            () => w.Open("blacksmith", "reforge"),
            () =>
            {
                w.Screen.Frame.Close();
                w.Open("blacksmith", "reforge");
            },
            () => w.Press(Clear),
        })
        {
            if (w.Screen.Frame.Mode != "reforge" || w.Q("#shop-eyebrow").TextContent.EndsWith("TAILOR", StringComparison.Ordinal))
                w.Open("blacksmith", "reforge");
            w.Lay(ShopWindow.Bow);
            w.Choose(1, "Damascus Steel", "Dwarven");
            w.Press(Part(2));
            leave();
            // The Tailor's is a table (GM6-91).
            var on = w.Q("#shop-eyebrow").TextContent.EndsWith("TAILOR", StringComparison.Ordinal) ? "table" : "anvil";
            Assert.Equal($"Place a piece on the {on}", Stage(w));
            Assert.Equal($"Click the {on}'s free slot to choose a piece.", w.Q(List).TextContent);
            Assert.Null(w.S.Find(Card));
        }
        // No part chosen before is chosen for the next piece.
        w.Lay(ShopWindow.Bow);
        Assert.EndsWith("; 0 Silver; Choose a new part first.", Stage(w));
        // Nor is a list left open.
        w.Press(Clear);
        w.Press(Slot);
        Assert.NotEmpty(w.Rows);
        w.Press("#shop-sell-mode");
        w.Press("#shop-reforge-mode");
        Assert.Empty(w.Rows);
        Assert.Equal("Place a piece on the anvil", Stage(w));
    }
}
