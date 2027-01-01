using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Settings;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The shops' windows (the Apothecary's too) attached as the game attaches it, over the sheet of the captures' hero (GM6 step B1's Ser Alrik, a human
/// of Level 30 in Alderkeep at 10:00), with the shops' seams a test sets: the place, the clock, the goods, and a world, without which there is no carriage.
/// </summary>
sealed class ShopWindow : IDisposable
{
    public static readonly ShopPlace Alderkeep = new(new("alderkeep", "alder-vale", CastleCity: true), "Alderkeep");
    public static readonly ShopPlace Millhaven = new(new("millhaven", "alder-vale", CastleCity: false), "Millhaven");
    public static readonly ShopPlace Ravenwatch = new(new("ravenwatch", "duskpine-forest", CastleCity: true), "Ravenwatch");

    /// <summary>What the window asked of the pictures, and the surfaces that show one.</summary>
    public sealed class RecordingViews : IItemViews
    {
        public Dictionary<UiElement, string> Shown { get; } = [];

        public void ShowStill(UiElement surface, GameItem item) => Shown.Add(surface, "still " + item.Id);
        public void ShowLarge(UiElement surface, GameItem item, LookHero? wearer) => Shown.Add(surface, $"large {item.Id} on {wearer?.Body}");
        public void Hide(UiElement surface) => Assert.True(Shown.Remove(surface), "a surface hidden that shows nothing");
    }

    /// <summary>What the windows told the cauldron's and the anvil's pictures, a line each time it was something new, and the surfaces that show one.</summary>
    public sealed class RecordingFixtures : IFixtureViews
    {
        public List<string> Told { get; } = [];
        public HashSet<UiElement> Shown { get; } = [];

        void Tell(UiElement surface, string what)
        {
            Shown.Add(surface);
            if (Told.LastOrDefault() != what)
                Told.Add(what);
        }

        static string Words(PotContents contents) => string.Join(", ", contents.In.Select(NameOf)) + (contents.Makes is { } made ? " → " + NameOf(made) : "");

        public void ShowPot(UiElement surface, PotContents contents) => Tell(surface, "pot: " + Words(contents));
        public void Brew(UiElement surface, PotContents contents) => Tell(surface, "brewed: " + Words(contents));
        public void ShowAnvil(UiElement surface, GameItem? piece, ForgeTables tables, LookHero? hero) => Tell(surface, "anvil: " + piece?.Name);
        public void ShowTable(UiElement surface) => Tell(surface, "table");
        public void Strike(UiElement surface) => Tell(surface, "struck");
        public void Hide(UiElement surface) => Shown.Remove(surface);
    }

    /// <summary>What the windows asked for of the rooms' pictures; a test says when one is there (<see cref="Come"/>).</summary>
    public sealed class RecordingRooms : IRoomPictures
    {
        readonly Dictionary<string, Action<bool>> _waiting = [];

        /// <summary>Whether a picture is there as soon as it is asked for.</summary>
        public bool AtOnce { get; set; }

        /// <summary>In order: "+ smithy-oak-day" asked for, "- smithy-oak-day" let go.</summary>
        public List<string> Told { get; } = [];

        static string Name(string path)
        {
            Assert.StartsWith("ui/images/rooms/", path);
            Assert.EndsWith(".jpg", path);
            return Path.GetFileNameWithoutExtension(path);
        }

        public void Load(string path, Action<bool> there)
        {
            Told.Add("+ " + Name(path));
            if (AtOnce)
                there(true);
            else
                Assert.True(_waiting.TryAdd(path, there), $"{path} asked for twice");
        }

        public void LetGo(string path)
        {
            Told.Add("- " + Name(path));
            _waiting.Remove(path);
        }

        public void Come(string name, bool there = true)
        {
            Assert.True(_waiting.Remove($"ui/images/rooms/{name}.jpg", out var told), $"nobody waits for {name}");
            told!(there);
        }

        /// <summary>What was told since the last look.</summary>
        public string Since()
        {
            var said = string.Join(", ", Told);
            Told.Clear();
            return said;
        }
    }

    /// <summary>The companions a test gives, as they were left by the last reforge.</summary>
    public sealed class Party(params GearOwner[] companions) : ICompanionGear
    {
        public IReadOnlyList<GearOwner> Now { get; private set; } = companions;
        public void Keep(IReadOnlyList<GearOwner> companions) => Now = companions;
    }

    public ShopWindow(float width = 1440, float height = 950, float scale = 1, GameTheme? theme = null, ActorSheet? hero = null, ShopPlace? place = null, string? extra = null)
        : this(new ScreensHarness(width, height, scale, theme, extra: extra), hero, place)
    {
    }

    /// <summary>The shops on a document that is there already (a screen fixture's).</summary>
    public ShopWindow(ScreensHarness harness, ActorSheet? hero = null, ShopPlace? place = null)
    {
        S = harness;
        Screen = new ShopScreen(Towns);
        Screen.Attach(S.Parts);
        (Screen.Views, Screen.Fixtures) = (Views, Fixtures);
        Apothecary = new ApothecaryScreen(Towns);
        Apothecary.Attach(S.Parts);
        (Apothecary.Views, Apothecary.Fixtures) = (Views, Fixtures);
        SheetHeroes.Open(S, "Ser Alrik", hero ?? Hero(), SheetHeroes.Look("human"));
        Towns.Place = place ?? Alderkeep;
        Towns.Minutes = 600;
        Towns.Rooms.Pictures = Rooms;
    }

    public ScreensHarness S { get; }
    public GameUiHarness H => S.H;
    public TownShops Towns { get; } = new();
    public ShopScreen Screen { get; }
    public ApothecaryScreen Apothecary { get; }

    /// <summary>What the open window's ids begin with.</summary>
    public string Prefix { get; private set; } = "shop";
    public RecordingViews Views { get; } = new();
    public RecordingFixtures Fixtures { get; } = new();
    public RecordingRooms Rooms { get; } = new();
    public UiDocument Document => S.Document;

    static ItemRules Rules => ItemRulesTests.Rules;

    /// <summary>The captures' draws (mulberry32, <c>Reference/town-capture.js</c>).</summary>
    public static Func<double> Mulberry32(int seed) => () =>
    {
        unchecked
        {
            seed += 0x6d2b79f5;
            var t = (uint)((seed ^ (int)((uint)seed >> 15)) * (1 | seed));
            t = (t + (uint)((int)(t ^ (t >> 7)) * (int)(61 | t))) ^ t;
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    };

    /// <summary>A forged piece as the captures' <c>forged(type, seed)</c> makes it.</summary>
    public static string Forged(string type, int seed, int level = 30) => Rules.Forge.Encode(Rules.Forge.Tables.Weapons.ContainsKey(type)
        ? Rules.Forge.Generate(new() { Type = type, Level = level, Source = "shop" }, Mulberry32(seed))
        : Rules.Forge.GenerateArmor(new() { Type = type, Level = level, Source = "shop" }, Mulberry32(seed)));

    public static string Dagger => Forged("dagger", 8);
    public static string Shield => Forged("kite-shield", 13);
    public static string Robe => Forged("robe", 4);
    public static string Bow => Forged("compoundbow", 3);

    /// <summary>The Bloody Mary that Ravenwatch's smith gives for Blood Crystals.</summary>
    public const string Offer = "weapon-masterwork-bloody-mary-30-bbmyt-bbmyt-hmmyt-s0";

    internal static IEnumerable<string> Some(int count, string id) => Enumerable.Repeat(id, count);

    /// <summary>The captures' packs: arms (a second of the sword that is worn, three daggers alike, a robe no smith takes), clothes, and wares for the road.</summary>
    public static IReadOnlyList<string> Arms => [Forged("longsword", 11), Bow, .. Some(3, Dagger), Forged("staff", 1), Forged("greathammer", 4), Shield, Robe];
    public static IReadOnlyList<string> Clothes => [Robe, .. Some(2, Forged("coat", 1)), Forged("garb", 2), Forged("robe", 1)];
    public static IReadOnlyList<string> Wares => [.. Some(3, "consumable-camping-supplies"), .. Some(2, "consumable-spring-trap"), "consumable-spell-rune-trap", Crown, "artifact-copper-clover-artifact"];
    public const string Crown = "artifact-crown-of-the-archmagus-artifact";

    /// <summary>The captures' companions, of Level 28, with what they wear.</summary>
    public static GearOwner Mira => Companion("companion-mira", "Mira Fenwick", Forged("compoundbow", 4, 28), Forged("robe", 1, 28));
    public static GearOwner Torvald => Companion("companion-torvald", "Torvald", Forged("greataxe", 2, 28), Forged("full-plate", 3, 28));

    static GearOwner Companion(string id, string name, string weapon, string armor) =>
        new(id, name, new() { Items = [weapon, armor], Equipment = new() { PrimaryHand = weapon, Armor = armor } });

    /// <summary>The captures' hero, a longsword and a full plate worn; <paramref name="pack"/> beside them.</summary>
    public static ActorSheet Hero(IEnumerable<string>? pack = null, IReadOnlyList<string>? favourites = null, (int Silver, int Gold, int Platinum)? purse = null)
    {
        var worn = new ActorEquipment { PrimaryHand = Forged("longsword", 11), Armor = Forged("full-plate", 11) };
        var (silver, gold, platinum) = purse ?? (75, 40, 1);
        return new()
        {
            Race = "human", Level = 30, Hp = 100, Mana = 100,
            Attributes = new() { Strength = 60, Vitality = 84, Mind = 52, Dexterity = 48, Intelligence = 50, Wisdom = 40, Speed = 40, Luck = 26 },
            Purse = new() { Silver = silver, Gold = gold, Platinum = platinum },
            Gear = new() { Items = [worn.PrimaryHand, worn.Armor, .. pack ?? []], Equipment = worn, Favourites = favourites ?? [] },
        };
    }

    public ActorSheet Now => S.Session.Current!.Hero;

    /// <summary>Gives the open hero a world, with the carriage or without: one can be bought then.</summary>
    public ShopWindow InAWorld(WorldCarriage? carriage = null)
    {
        S.Session.Change(save => save with { World = new() { Carriage = carriage } });
        return this;
    }

    /// <summary>Puts goods on a shop's shelf here, as made in the window of now.</summary>
    public void Stock(ShopKind shop, params (string Id, int Left)[] goods)
    {
        var entries = goods.Select(good => new ShopEntry { Item = good.Id, Quantity = good.Left }).ToList();
        var here = Towns.Place!.Settlement.Id;
        var stock = Towns.Stocks.Settlements.GetValueOrDefault(here) ?? new() { Window = StockRules.Window(Towns.Minutes) };
        Towns.Stocks = Towns.Stocks.With(here, shop switch
        {
            ShopKind.Blacksmith => stock with { Blacksmith = entries },
            ShopKind.Tailor => stock with { Tailor = entries },
            _ => stock with { General = entries },
        });
    }

    /// <summary>Lays a piece on the anvil with two presses: its free slot, then the piece.</summary>
    public void Lay(string id, string owner = "player", string slot = "spare")
    {
        Press("[data-reforge-slot]");
        Press($"[data-reforge-piece=\"{owner}|{id}|{slot}\"]");
    }

    public static string Part(int index) => $"[data-reforge-part=\"{index}\"]";

    /// <summary>The row of a part on offer, named as it reads: "Damascus Steel", "Dwarven".</summary>
    public UiElement Option(string material, string maker) =>
        Rows.Single(row => row.HasClass("reforge-option") && Name(row) == material && row.Descendants().First(e => e.Tag == "small").TextContent.Contains(maker));

    /// <summary>Opens a part's list and chooses a part of it, with two presses.</summary>
    public void Choose(int index, string material, string maker)
    {
        Press(Part(index));
        Option(material, maker).Descendants().First(e => e.Tag == "button").Click();
        H.Frame();
    }

    /// <summary>
    /// Takes off what the painted rooms change in the windows' layout (GM6 step C2: the panels over the lower half, the line about the goods
    /// on a dark strip, side by side in the small window, a line of its own for a price: GM6-45, GM6-113, GM6-114), so that all else can be
    /// compared with the old window; <see cref="ShopRoomLayoutTests"/> has the rooms' own.
    /// </summary>
    public void WithoutTheRoomsLayout() => Document.RemoveStylesheet(Document.Styles.Sheets.Single(sheet => sheet.Name == ShopFrame.RoomsStylesheet));

    /// <summary>Opens a shop as the map's button will, on a tab.</summary>
    public ShopWindow Open(string shop, string tab = "buy")
    {
        Prefix = "shop";
        H.Ui.Commands.Run(ShopScreen.OpenCommand, shop);
        H.Frame();
        if (tab != "buy")
            Choose($"#shop-{tab}-mode");
        return this;
    }

    // The first window's tab at once; a later one's when it can't be a double click's second press any more (GM5-189).
    bool _chosen;
    void Choose(string tab)
    {
        if (_chosen)
            H.Wait(0.6);
        _chosen = true;
        Click(tab);
    }

    /// <summary>Puts goods and recipes on the Apothecary's shelf here, as made in the window of now.</summary>
    public void Stock(ApothecaryStock hers) =>
        Towns.Stocks = Towns.Stocks.With(Towns.Place!.Settlement.Id, hers with { Window = StockRules.Window(Towns.Minutes) });

    /// <summary>Opens the Apothecary's window as the map's button will, on a tab.</summary>
    public ShopWindow OpenApothecary(string tab = "potions")
    {
        Prefix = "apothecary";
        H.Ui.Commands.Run(ApothecaryScreen.OpenCommand);
        H.Frame();
        if (tab != "potions")
            Choose($"#apothecary-{tab}-mode");
        return this;
    }

    public UiElement Q(string selector) => S.Q(selector);

    /// <summary>A click with the pointer in the middle of what the selector names.</summary>
    public void Click(string selector)
    {
        H.Click(Q(selector));
        H.Frame();
    }

    /// <summary>A press as the captures' script makes it: the click alone, no pointer over the list.</summary>
    public void Press(string selector)
    {
        Q(selector).Click();
        H.Frame();
    }

    /// <summary>Answers the question on the screen with its button (<c>accept</c>, <c>cancel</c>); what it asked.</summary>
    public string Answer(bool yes = true)
    {
        var asked = Q(".game-dialog-question").TextContent;
        H.Click(Q(yes ? ".game-dialog-accept" : ".game-dialog-cancel"));
        for (var frame = 0; frame < 4; frame++)
            H.Frame();
        return asked;
    }

    public bool Asks => S.Find(".game-dialog-question") is not null;

    public List<UiElement> Rows => [.. Q($"#{Prefix}-stock-list").ElementChildren.Where(e => e.HasClass("shop-row"))];

    /// <summary>The rows' names, their buttons' words behind them, "(off)" where one can't be pressed.</summary>
    public List<string> Lines => [.. Rows.Select(row => Name(row) + ": " + string.Join(", ", row.Descendants().Where(e => e.Tag == "button").Select(b => b.TextContent + (b.IsDisabled ? " (off)" : ""))))];

    public static string Name(UiElement row) => row.Descendants().First(e => e.Tag == "strong").TextContent;

    public static string NameOf(string id) => Rules.GetOrUnavailable(id).Name;

    /// <summary>The message under the panels with its kind: "is-success: Sold …".</summary>
    public string Said => string.Join(" ", Q($"#{Prefix}-status").Classes.Where(c => c.StartsWith("is-", StringComparison.Ordinal))) is { Length: > 0 } kind
        ? $"{kind}: {Q($"#{Prefix}-status").TextContent}" : Q($"#{Prefix}-status").TextContent;

    /// <summary>The line above the details, and the name of what they are of.</summary>
    public string Shown => Q($"#{Prefix}-detail").ElementChildren.FirstOrDefault() is { } first && first.HasClass("shop-detail-note")
        ? $"{Q($"#{Prefix}-detail h3").TextContent}: {first.TextContent}" : Q($"#{Prefix}-detail").TextContent;

    public void Dispose() => S.Dispose();
}
