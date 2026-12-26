using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Core;
using Statventure.Game.Data.Shops;
using Statventure.Game.Icons;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Settings;
using Statventure.Tests.Infrastructure;
using Statventure.Text;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The port's shop window against the old one (GM6 steps B2 and B3; Docs/Game/Towns.md, "How it works"): every state of Buy, Sell
/// and Reforge that step B1 captured in Chromium (<c>Golden/town-ui[@1.65].json.gz</c>) is brought about in the port's own window, with the
/// same hero and the same goods, and every element lies where the old one lay and every text says the same. What the port changes
/// is named: for all states in <see cref="ShopWindow.WithoutTheRoomsLayout"/>, <see cref="Compare"/>, <see cref="LikeTheOld"/> and <see cref="OldMessageLine"/>, for one state in its
/// <see cref="Scene.Says"/>.
/// </summary>
public partial class ShopReferenceTests
{
    /// <summary>How a state comes about: the shop, the hero, what is pressed.</summary>
    sealed record Scene(string Shop, string Tab = "buy")
    {
        public IReadOnlyList<string> Pack { get; init; } = [];
        public IReadOnlyList<string> Favourites { get; init; } = [];
        public (int Silver, int Gold, int Platinum)? Purse { get; init; }
        public ShopPlace? Place { get; init; }

        /// <summary>The state whose list the goods are read from, where a purchase changed this one's.</summary>
        public string? Shelf { get; init; }

        /// <summary>Nothing worn.</summary>
        public bool Bare { get; init; }

        public GearOwner[] Companions { get; init; } = [];

        /// <summary>The state whose elements' places are compared, where this one's are off for a reason that is gone.</summary>
        public string? Places { get; init; }

        /// <summary>What a class adds to a sale, in percent (GM8).</summary>
        public double Salesman { get; init; }

        public Action<ShopWindow>? Then { get; init; }

        /// <summary>The texts that are the port's own here, "old → new" in their order.</summary>
        public string[] Says { get; init; } = [];
    }

    // The pack's details say it so until the monsters have their names (GM9; Docs/Game/Arms.md, "The screens").
    const string Monster = "Against Monster or Undead enemies: crit chance +30 points, crit damage +25% → Against monster or Undead enemies: crit chance +30 points, crit damage +25%";

    // What is sold out isn't counted (fault T 16).
    const string OneLess = "9 weapons and armor pieces are on the racks. Staffs and wands are sold at the Magic Tower. Clothing is the Tailor's. → 8 weapons and armor pieces are on the racks. Staffs and wands are sold at the Magic Tower. Clothing is the Tailor's.";

    static readonly Scene SmithSells = new("blacksmith", "sell") { Pack = ShopWindow.Arms, Favourites = [ShopWindow.Dagger, ShopWindow.Shield] };

    // The two swords that the old anvil put in one row are two (GM6-10), so the pack has no second one here.
    static readonly Scene Anvil = new("blacksmith", "reforge") { Pack = ShopWindow.Arms };
    static readonly Scene Placed = Anvil with { Then = w => w.Lay(ShopWindow.Bow) };

    static readonly Dictionary<string, Scene> Scenes = new()
    {
        ["smith-buy"] = new("blacksmith"),
        ["smith-buy-dark"] = new("blacksmith"),
        ["smith-buy-end"] = new("blacksmith")
        {
            Then = w =>
            {
                ToEnd(w, "#shop-stock-list");
                Point(w, w.Rows[^1]);
                ToEnd(w, "#shop-detail");
            },
        },
        ["smith-poor"] = new("blacksmith") { Place = ShopWindow.Millhaven, Purse = (0, 0, 0) },
        ["smith-bought"] = new("blacksmith")
        {
            Shelf = "smith-buy",
            Then = w => w.Press("[data-buy-item]"),
            Says = [OneLess],
        },
        ["smith-offer"] = new("blacksmith") { Place = ShopWindow.Ravenwatch, Says = [Monster] },
        ["smith-offer-bought"] = new("blacksmith")
        {
            Place = ShopWindow.Ravenwatch, Shelf = "smith-offer", Pack = [.. Enumerable.Repeat("key-item-blood-crystal", 6)],
            Then = w => w.Press("[data-buy-item]"),
            Says = [OneLess, Monster],
        },
        ["smith-sell"] = SmithSells,
        ["smith-sell-favorites"] = SmithSells with { Pack = [ShopWindow.Dagger, ShopWindow.Dagger, ShopWindow.Dagger, ShopWindow.Shield] },
        ["smith-sell-empty"] = new("blacksmith", "sell") { Pack = [ShopWindow.Robe] },
        // One favourite is asked for too (GM6-7), which no picture shows.
        ["smith-sold"] = SmithSells with { Then = w => PressAndAgree(w, $"[data-sell-item=\"{ShopWindow.Dagger}\"]") },
        ["smith-sold-copies"] = SmithSells with { Then = w => PressAndAgree(w, $"[data-sell-all-item=\"{ShopWindow.Dagger}\"]") },
        ["smith-sold-rest"] = SmithSells with { Then = w => PressAndAgree(w, "#shop-sell-unfavorited") },
        ["smith-small"] = new("blacksmith"),
        ["smith-sell-small"] = SmithSells,
        ["smith-sell-narrow"] = SmithSells,
        ["anvil-empty"] = Anvil,
        ["anvil-pieces"] = Anvil with
        {
            Pack = [.. ShopWindow.Arms.Skip(1)], Companions = [ShopWindow.Mira, ShopWindow.Torvald], Then = w => w.Press("[data-reforge-slot]"),
            // The spare one has a row of its own (GM6-10).
            Says = [" Your pack · equipped · ×2 →  Your pack · equipped"],
        },
        ["anvil-nothing"] = Anvil with { Bare = true, Pack = [ShopWindow.Robe], Then = w => w.Press("[data-reforge-slot]") },
        ["anvil-placed"] = Placed,
        // The old card was cut off by the panel and gave it a scrollbar; the port's lies over the window (GM6-34), and is TheCardIsTheOldOne's.
        ["anvil-card"] = Placed with
        {
            Places = "anvil-placed",
            Then = w =>
            {
                w.Lay(ShopWindow.Bow);
                w.Q(ShopWindow.Part(0)).Focus();
            },
        },
        ["anvil-options"] = Anvil with
        {
            Then = w =>
            {
                w.Lay(ShopWindow.Bow);
                w.Press(ShopWindow.Part(1));
            },
        },
        ["anvil-options-dark"] = Anvil with
        {
            Then = w =>
            {
                w.Lay(ShopWindow.Bow);
                w.Press(ShopWindow.Part(2));
                w.Q("#shop-stock-list .is-previewed").ScrollIntoView(ScrollAlign.Center);
            },
        },
        ["anvil-chosen"] = Anvil with
        {
            Then = w =>
            {
                w.Lay(ShopWindow.Bow);
                w.Choose(1, "Damascus Steel", "Dwarven");
            },
        },
        ["anvil-poor"] = Anvil with
        {
            Purse = (59, 3, 0),
            Then = w =>
            {
                w.Lay(ShopWindow.Bow);
                w.Choose(1, "Damascus Steel", "Dwarven");
                w.Choose(2, "Golden Thread", "Elven");
            },
        },
        ["anvil-reforged"] = Anvil with
        {
            Companions = [ShopWindow.Mira, ShopWindow.Torvald],
            Then = w =>
            {
                w.Lay(ShopWindow.Torvald.Gear.Equipment.PrimaryHand!, "companion-torvald", "PrimaryHand");
                w.Choose(1, "Reinforced Wood", "Abyss");
                w.Press("#reforge-button");
            },
            // The name stays, so the changed part is told (GM6-35).
            Says = ["Empowered Lumium Greataxe was reforged into Empowered Lumium Greataxe for 18 Gold. → Empowered Lumium Greataxe was reforged: Reinforced Wood Pommel."],
        },
        ["anvil-small"] = Placed with
        {
            Then = w =>
            {
                w.Lay(ShopWindow.Bow);
                // The keyboard's focus is on part 2 now, which the port brings into view (fault T 7).
                (w.Q("#shop-modal .shop-hall").ScrollTop, w.Q("#shop-detail").ScrollTop) = (0, 0);
            },
        },
        ["tailor-buy"] = new("tailor"),
        ["tailor-sell-dark"] = new("tailor", "sell") { Pack = [.. ShopWindow.Clothes, ShopWindow.Bow], Favourites = [ShopWindow.Robe] },
        ["tailor-sold"] = new("tailor", "sell") { Pack = ShopWindow.Clothes, Then = w => PressAndAgree(w, $"[data-sell-all-item=\"{ShopWindow.Forged("coat", 1)}\"]") },
        ["tailor-anvil"] = new("tailor", "reforge")
        {
            Pack = ShopWindow.Clothes,
            Then = w =>
            {
                w.Lay(ShopWindow.Robe);
                w.Press(ShopWindow.Part(2));
            },
            // The Tailor works at a table (GM6-91).
            Says = ["Take it off the anvil → Take it off the table", "On the anvil → On the table"],
        },
        ["general-buy"] = new("general"),
        ["general-bought"] = new("general")
        {
            Shelf = "general-buy", Purse = (0, 0, 7),
            Then = w =>
            {
                while (!w.Q("[data-buy-item]").IsDisabled)
                    w.Press("[data-buy-item]");
                w.Press("[data-buy-carriage]");
            },
            Says = ["8 wares for the road are on the shelves. → 7 wares for the road are on the shelves."],
        },
        ["general-poor-dark"] = new("general") { Place = ShopWindow.Millhaven, Purse = (0, 0, 0), Then = w => Point(w, w.Rows[^1]) },
        ["general-sell"] = new("general", "sell")
        {
            Pack = ShopWindow.Wares, Salesman = 20,
            Then = w => Point(w, w.Q($"[data-shop-entry=\"{ShopWindow.Crown}\"]")),
            // The details show what the hero gets, not the plain half (fault T 8).
            Says = ["1 Platinum · 90 Gold → 2 Platinum · 28 Gold"],
        },
    };

    internal static void ToEnd(ShopWindow w, string selector)
    {
        w.Q(selector).ScrollTop = 100000;
        w.H.Frame();
    }

    internal static void Point(ShopWindow w, UiElement row) => w.H.Move(w.H.Middle(row));

    /// <summary>A press takes the focus, so the details are the pressed row's; then "Sell".</summary>
    internal static void PressAndAgree(ShopWindow w, string selector)
    {
        w.Q(selector).Focus();
        w.Press(selector);
        w.Press(".game-dialog-accept");
        for (var frame = 0; frame < 4; frame++)
            w.H.Frame();
    }

    // ---------- The captures ----------

    internal static readonly Dictionary<float, Lazy<JsonElement>> Captures = new[] { 1f, 1.65f }.ToDictionary(scale => scale, scale => new Lazy<JsonElement>(() =>
    {
        var path = Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, $"town-ui{(scale == 1 ? "" : "@" + scale.ToString(CultureInfo.InvariantCulture))}.json.gz");
        using var stream = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
        return JsonDocument.Parse(stream).RootElement;
    }));

    internal static JsonElement Captured(float scale, string name) => Captures[scale].Value.GetProperty("states").EnumerateArray().Single(state => state.GetProperty("name").GetString() == name);

    /// <summary>A captured page as elements, each with where it lay, each text with where its lines lay (CSS px).</summary>
    internal sealed class OldPage
    {
        readonly Dictionary<UiNode, IReadOnlyList<RectF>> _places = [];

        public OldPage(JsonElement state)
        {
            var document = new UiDocument(NoFonts);
            Markup.SetInnerHtml(document.Body, state.GetProperty("markup").GetString()!);
            Window = document.QuerySelector(".modal-layer")!;
            List<UiElement> elements = [document.Root, document.Body, .. document.Body.Descendants()];
            var boxes = state.GetProperty("elements").EnumerateArray().ToList();
            Assert.Equal(boxes.Count, elements.Count);
            foreach (var (element, box) in elements.Zip(boxes))
                if (box.ValueKind == JsonValueKind.Array)
                    _places[element] = [Rect(box, 1)];
            var texts = state.GetProperty("texts").EnumerateArray().ToList();
            var nodes = Texts(document.Body).ToList();
            Assert.Equal(texts.Count, nodes.Count);
            foreach (var (node, text) in nodes.Zip(texts))
                _places[node] = [.. text.EnumerateArray().Skip(1).Select(rect => Rect(rect, 0)).Where(rect => rect.Width > 0 || rect.Height > 0)];
        }

        static readonly FontLibrary NoFonts = new();

        public UiElement Window { get; }

        public IReadOnlyList<RectF> this[UiNode node] => _places.GetValueOrDefault(node, []);

        static RectF Rect(JsonElement row, int at) => new(row[at].GetSingle(), row[at + 1].GetSingle(), row[at + 2].GetSingle(), row[at + 3].GetSingle());

        static IEnumerable<UiText> Texts(UiElement element) => element.Children.SelectMany(child => child is UiText text ? [text] : child is UiElement inner ? Texts(inner) : []);
    }

    public static TheoryData<float, string> States
    {
        get
        {
            var data = new TheoryData<float, string>();
            foreach (var scale in Captures.Keys)
                foreach (var name in Scenes.Keys)
                    data.Add(scale, name);
            return data;
        }
    }

    [Fact]
    public void EveryCapturedStateOfTheThreeShopsIsHere() => Assert.Equal(
        Captures[1].Value.GetProperty("states").EnumerateArray().Select(state => state.GetProperty("name").GetString()!).Where(name => ShopStates().IsMatch(name)), Scenes.Keys);

    [GeneratedRegex("^(smith|anvil|tailor|general)-")]
    private static partial Regex ShopStates();

    // ---------- The port's window ----------

    /// <summary>
    /// In the old window the line for messages was lower while it was empty, and the first message pushed the panels up by 9.5 px;
    /// the port keeps its room free (fault A 22). For a state without a message the page gets the old line back.
    /// </summary>
    internal const string OldMessageLine = ":root .shop-hall .shop-status { min-height: 26px; }";

    internal static ShopWindow Show(float scale, string name, bool likeTheOld = true)
    {
        var (scene, state) = (Scenes[name], Captured(scale, name));
        var viewport = state.GetProperty("viewport");
        var dark = name.EndsWith("-dark", StringComparison.Ordinal);
        var hero = ShopWindow.Hero(scene.Pack, scene.Favourites, scene.Purse);
        if (scene.Bare)
            hero = hero with { Gear = new() { Items = scene.Pack } };
        var w = new ShopWindow(viewport[0].GetSingle(), viewport[1].GetSingle(), scale, dark ? GameTheme.Dark : GameTheme.Light,
            hero, scene.Place);
        w.Document.AddStylesheet(Captures[scale].Value.GetProperty("freeze").GetString()!, "freeze");
        w.Document.AddStylesheet(Captures[scale].Value.GetProperty("flat").GetString()!, "flat");
        if (likeTheOld)
        {
            w.WithoutTheRoomsLayout();
            w.Document.AddStylesheet(OldOptions, "old options");
            if (viewport[0].GetSingle() <= 1240)
                w.Document.AddStylesheet(OldNarrowRows, "old narrow rows");
        }
        w.Towns.Carriage = new ShopWindow.Horse();
        w.Towns.Bonuses = new(SalePercent: scene.Salesman);
        w.Towns.Companions = new ShopWindow.Party(scene.Companions);
        if (scene.Tab == "buy")
            w.Stock(scene.Shop switch { "blacksmith" => ShopKind.Blacksmith, "tailor" => ShopKind.Tailor, _ => ShopKind.General }, GoodsOf(Captured(scale, scene.Shelf ?? name)));
        else
            // The line under the heading counts what is on offer: as many as there were.
            w.Stock(scene.Shop switch { "blacksmith" => ShopKind.Blacksmith, "tailor" => ShopKind.Tailor, _ => ShopKind.General },
                [.. Enumerable.Repeat((ShopWindow.Dagger, 1), int.Parse(Count().Match(state.GetProperty("markup").GetString()!).Groups[1].Value, CultureInfo.InvariantCulture))]);
        w.Open(scene.Shop);
        if (scene.Tab != "buy")
            w.Press($"#shop-{scene.Tab}-mode");
        scene.Then?.Invoke(w);
        if (likeTheOld)
            LikeTheOld(w, state);
        w.H.Frame();
        return w;
    }

    /// <summary>
    /// Puts what is the port's own in every state back as it was, so that all around it can be compared: the words about the next
    /// goods (a countdown now, GM6-26, shorter than the old line, and without capitals, GM6-67), why nothing can be sold at once, which the button says itself
    /// (GM6-43), where the pieces are to choose from, why nothing can be reforged before a part is chosen (a line of its own now, fault A 21), what a
    /// piece that keeps its name becomes (its new parts now, GM6-55), what a trap is called in its details ("Trap" now, GM6-75, GM6-78), what the rows call a consumable, where
    /// its picture stands, and the line for messages.
    /// </summary>
    static void LikeTheOld(ShopWindow w, JsonElement state)
    {
        // In a narrow window the list isn't on the left.
        if (w.S.Find("[data-reforge-slot]") is { TextContent: "Choose a piece from the list" } slot)
            slot.TextContent = "Choose a piece from the list on the left";
        if (w.S.Find(".reforge-reason") is { TextContent: "Choose a new part first." } reason)
            reason.Remove();
        if (w.S.Find(".reforge-result") is { } result && result.TextContent.StartsWith("New: ", StringComparison.Ordinal))
        {
            var old = Result().Match(state.GetProperty("markup").GetString()!).Groups[1].Value;
            Assert.Contains($"<strong>{w.Q(".reforge-piece-name").Children.OfType<UiText>().Select(text => text.Text.Trim()).Single(text => text.Length > 0)}</strong>", old);
            Markup.SetInnerHtml(result, old);
        }
        Assert.Equal("New goods in 2 hours", w.Q("#shop-refresh").TextContent);
        w.Q("#shop-refresh").TextContent = Refresh().Match(state.GetProperty("markup").GetString()!).Groups[1].Value;
        w.Q("#shop-refresh").SetAttribute("style", "text-transform: uppercase");
        if (w.Q("#shop-sell-unfavorited") is { TextContent: "No non-favorites to sell" } nothing)
            nothing.TextContent = "Sell all non-favorites";
        PictureAbove(w.Q("#shop-detail"));
        if (state.GetProperty("markup").GetString()!.Contains("<p class=\"eyebrow\">CONSUMABLE</p>", StringComparison.Ordinal))
        {
            var (over, badge) = (w.Q("#shop-detail .spell-detail-heading .eyebrow"), w.Q("#shop-detail .spell-badges > span:last-child"));
            Assert.Equal(("TRAP", "Trap"), (over.TextContent, badge.TextContent));
            (over.TextContent, badge.TextContent) = ("CONSUMABLE", "Consumable");
            var line = w.Q("#shop-detail .spell-badges").NextElementSibling!;
            Assert.Equal("Trap · 1 AP in battle", line.TextContent);
            line.TextContent = "Consumable · 1 AP in combat";
        }
        OldRows(w.Q("#shop-modal"));
        if (w.Q("#shop-status").TextContent.Length == 0)
            w.Document.AddStylesheet(OldMessageLine, "old message line");
    }

    /// <summary>The picture of a consumable or an ingredient stood above its details; now it is in them, as the pack's (GM6-85).</summary>
    internal static void PictureAbove(UiElement detail)
    {
        if (detail.Descendants().FirstOrDefault(e => e.HasClass("goods-art")) is not { } picture)
            return;
        Assert.True(picture.Parent!.HasClass("item-detail"));
        picture.Remove();
        detail.InsertBefore(picture, detail.ElementChildren.First(e => e.HasClass("item-detail")));
    }

    /// <summary>The rows say of a consumable what it is used as, as the pack does (GM6-77): the old words, "Consumable" alone, put back; how many rows had more.</summary>
    internal static int OldRows(UiElement window)
    {
        var rows = window.Descendants().Where(e => e.HasAttribute("data-shop-entry")).SelectMany(row => row.Descendants().Where(e => e.Tag == "small")).SelectMany(e => e.Children.OfType<UiText>())
            .Where(text => Used().IsMatch(text.Text)).ToList();
        foreach (var text in rows)
            text.Text = Used().Replace(text.Text, "Consumable");
        return rows.Count;
    }

    [GeneratedRegex("Consumable · (Potion|Poison|Trap|Supplies)")]
    private static partial Regex Used();

    /// <summary>The words of a part on offer were squeezed into the place of a picture it hasn't got (fault T 5), and the anvil was a small drawing (GM6-89).</summary>
    const string OldOptions = ":root .shop-row.reforge-option { grid-template-columns: 66px minmax(0, 1fr) auto auto; } .reforge-anvil-art { width: 160px; height: 88px; } .reforge-option .shop-row-main { overflow-wrap: normal; }";

    /// <summary>In a window hardly wide enough for two lists the price stood beside the words, which had no room (GM6-140).</summary>
    internal const string OldNarrowRows = """
        :is(#shop-stock-list, #apothecary-stock-list) .shop-row:not(.reforge-option) { display: grid; }
        .shop-row:not(.reforge-option) .shop-row-main { max-width: none; min-width: 0; }
        .shop-row:not(.reforge-option) .shop-row-main small { width: auto; min-width: auto; }
        .shop-row-end { display: contents; }
        """;

    [GeneratedRegex("<p class=\"reforge-result\">(.+?)</p>")]
    private static partial Regex Result();

    [GeneratedRegex("id=\"shop-refresh\">([^<]+)<")]
    private static partial Regex Refresh();

    [GeneratedRegex("id=\"shop-description\">(\\d+) ")]
    private static partial Regex Count();

    /// <summary>The goods a captured list shows, with how many are left.</summary>
    internal static (string, int)[] GoodsOf(JsonElement state) =>
        [.. new OldPage(state).Window.Descendants().Where(e => e.HasAttribute("data-shop-entry")).Select(row => (row.GetAttribute("data-shop-entry")!,
            Available().Match(row.TextContent) is { Success: true } several ? int.Parse(several.Groups[1].Value, CultureInfo.InvariantCulture) : 1))];

    [GeneratedRegex("×(\\d+) available")]
    private static partial Regex Available();

    // ---------- The comparison ----------

    /// <summary>
    /// The differences between the old window and the port's (<paramref name="mine"/>, the open window's layer): elements in their order, where they lie (within half a CSS px, as
    /// the layout's own reference tests), and the texts; those that say something else go to <paramref name="says"/>. What the
    /// port has otherwise in every state: a picture box where the old window had a drawing, and an artifact's picture and its badge
    /// once (GM6-32); a part's card isn't in the part (<see cref="TheCardIsTheOldOne"/>).
    /// </summary>
    internal static List<string> Compare(OldPage old, UiElement mine, List<string> says)
    {
        var problems = new List<string>();
        var lines = LaidOut.TextFragments(mine.Document!);
        const float Gap = 12;
        Elements(old.Window, mine, 0);
        return problems;

        void Elements(UiElement was, UiElement now, float up)
        {
            var name = $"{was.Tag}.{was.ClassName.Replace(' ', '.')} \"{Regex.Replace(was.TextContent.Trim(), "\\s+", " ") switch { { Length: > 30 } text => text[..30], var text => text }}\"";
            if (was.Tag != now.Tag && !(was.Tag == "svg" && now.Tag == "surface"))
            {
                problems.Add($"{name} is a {now.Tag}.{now.ClassName}");
                return;
            }
            // A picture's box in place of a drawing: what it stands in is compared.
            if (now.Tag == "surface")
                return;
            if (old[was] is [var place])
            {
                var box = LaidOut.ElementRect(now);
                Places(name, [place], [new(box.X, box.Y, box.Width, box.Height - (now.ElementChildren.Any(HasGap) ? Gap * mine.Document!.Zoom : 0))], up);
            }
            // The room comes with its pictures; the captures leave out what is inside a drawing.
            if (was.HasClass("shop-scene") || was.Tag == "svg")
                return;
            var (before, after) = (Shown(was), Shown(now));
            var (words, own) = (Words(was), Words(now));
            if (words.Count != own.Count)
                problems.Add($"{name}: {words.Count} texts, here {own.Count}");
            foreach (var (one, other) in words.Zip(own))
                if (one.Text != other.Text)
                    says.Add($"{one.Text} → {other.Text}");
                else
                    Places($"{name}'s text", [.. old[one]], [.. lines.GetValueOrDefault(other) ?? []], up, IsSign(one.Text));
            var kept = new List<(UiElement Element, float Up)>();
            foreach (var child in before)
            {
                if (child.PreviousElementSibling is { TextContent: "Artifact" } && child.TextContent == "Artifact")
                    continue;
                if (child.HasClass("goods-art") && was.Descendants().Any(e => e.HasClass("artifact-art")))
                    // What stands below it moves up by its room.
                    up += old[child.NextElementSibling!][0].Y - old[child][0].Y;
                else
                    kept.Add((child, up));
            }
            if (kept.Count != after.Count)
                problems.Add($"{name}: {kept.Count} elements, here {after.Count}");
            var gap = 0f;
            foreach (var (child, here) in kept.Zip(after))
            {
                if (HasGap(here))
                    gap = Gap;
                Elements(child.Element, here, child.Up - gap);
            }
        }

        // The gap between the badges and an artifact's picture, which the old game hadn't (GM6-136).
        static bool HasGap(UiElement element) => element.HasClass("artifact-art") && element.PreviousElementSibling?.HasClass("spell-badges") == true;

        // A sign is one of the game's own icons, whose line has another height than the old font's: its middle is compared.
        static bool IsSign(string text) => text.Trim().EnumerateRunes().All(rune => GameIcons.Table.ContainsKey(rune.Value));

        void Places(string name, List<RectF> were, List<RectF> are, float up, bool sign = false)
        {
            // An ellipsized line: Chromium reports the whole hidden piece, then the cut one.
            for (var i = were.Count - 2; i >= 0; i--)
                if (were[i].X == were[i + 1].X && were[i].Y == were[i + 1].Y && were[i].Width > were[i + 1].Width)
                    were.RemoveAt(i);
            var zoom = mine.Document!.Zoom;
            var places = are.Select(rect => new RectF(rect.X / zoom, rect.Y / zoom + up, rect.Width / zoom, rect.Height / zoom)).ToList();
            if (sign && were.Count == places.Count)
                places = [.. places.Zip(were, (rect, sized) => new RectF(rect.X, rect.Center.Y - sized.Height / 2, rect.Width, sized.Height))];
            if (were.Count != places.Count || were.Zip(places).Any(pair => Off(pair.First, pair.Second) > 0.5f))
                problems.Add($"{name}: [{string.Join(", ", places.Select(Says))}], was [{string.Join(", ", were.Select(Says))}]");
        }

        static string Says(RectF r) => string.Create(CultureInfo.InvariantCulture, $"{r.X:0.##} {r.Y:0.##} {r.Width:0.##} × {r.Height:0.##}");

        static float Off(RectF a, RectF b) => new[] { a.X - b.X, a.Y - b.Y, a.Width - b.Width, a.Height - b.Height }.Max(MathF.Abs);
        // The frame around a row's price and buttons has no box of its own here.
        static List<UiElement> Shown(UiElement element) =>
            [.. element.ElementChildren.SelectMany(child => child.HasClass("shop-row-end") ? child.ElementChildren : [child]).Where(child => !child.Hidden && !child.HasClass("reforge-part-card"))];
        static List<UiText> Words(UiElement element) => [.. element.Children.OfType<UiText>().Where(text => !string.IsNullOrWhiteSpace(text.Text))];
    }

    [Theory]
    [MemberData(nameof(States))]
    public void TheWindowIsTheOldOne(float scale, string name)
    {
        using var w = Show(scale, name);
        var says = new List<string>();
        var problems = Compare(new OldPage(Captured(scale, Scenes[name].Places ?? name)), w.Q("#shop-modal"), says);
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(20)) + "\nsays: " + string.Join("\n", says));
        Assert.Equal(Scenes[name].Says, says);
    }

    /// <summary>The main part's card says what the old one said, as large and as far below its part (GM6-34: but whole, over the window).</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(1.65f)]
    public void TheCardIsTheOldOne(float scale)
    {
        using var w = Show(scale, "anvil-card", likeTheOld: false);
        var old = new OldPage(Captured(scale, "anvil-card"));
        var was = old.Window.Descendants().Single(e => e.HasClass("reforge-part-card"));
        var card = w.Q(".reforge-part-card");
        Assert.Equal(was.ElementChildren.Select(line => (line.Tag, line.TextContent)), card.ElementChildren.Select(line => (line.Tag, line.TextContent)));
        // The old panel's scrollbar made the part, and with it the card, narrower.
        var zoom = w.Document.Zoom;
        RectF Now(UiElement element) => LaidOut.ElementRect(element) is var r ? new(r.X / zoom, r.Y / zoom, r.Width / zoom, r.Height / zoom) : default;
        var (part, oldPart) = (Now(w.Q(ShopWindow.Part(0))), old[was.Parent!][0]);
        void Same(float expected, float now, string what) => Assert.True(MathF.Abs(expected - now) <= 0.5f, $"{what}: {now}, was {expected}");
        foreach (var (line, theirs) in card.ElementChildren.Prepend(card).Zip(was.ElementChildren.Prepend(was)))
        {
            var (now, then) = (Now(line), old[theirs][0]);
            Same(then.X - oldPart.X, now.X - part.X, $"{line.Tag}'s left");
            Same(then.Y - oldPart.Y, now.Y - part.Y, $"{line.Tag}'s top");
            Same(oldPart.Width - then.Width, part.Width - now.Width, $"{line.Tag}'s width");
            Same(then.Height, now.Height, $"{line.Tag}'s height");
        }
        var lines = LaidOut.TextFragments(w.Document);
        foreach (var (words, theirs) in card.ElementChildren.Zip(was.ElementChildren))
            Same(old[theirs.Children[0]].Single().Width, lines[(UiText)words.Children[0]].Single().Width / zoom, $"the words of {words.Tag}");
    }
}
