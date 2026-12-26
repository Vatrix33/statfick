using System.Collections;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Session;
using Statventure.Game.Settings;
using Statventure.Graphics;
using Statventure.Platform;
using Statventure.Records;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// One thing a player does (<see cref="PlayWorld.Do"/>), written so that it means the same when the steps before it are cut: what it is
/// done to is named by a selector, not by a number among what is there.
/// </summary>
/// <param name="Act">What: "click", "key", "wait" and so on.</param>
/// <param name="On">To what: a selector (with "@@n": the n-th it finds), a key's name, a command, a text.</param>
/// <param name="X">Seconds, a width, a share of the window's width, a number of its own kind.</param>
/// <param name="Y">A height, a share of the window's height.</param>
sealed record PlayStep(string Act, string On = "", double X = 0, double Y = 0)
{
    public override string ToString() => $"new(\"{Act}\", {JsonSerializer.Serialize(On)}, {X.ToString("R", CultureInfo.InvariantCulture)}, {Y.ToString("R", CultureInfo.InvariantCulture)})";
}

/// <summary>What a game played at random begins with, all of it from one seed.</summary>
sealed record PlaySetup(int Seed)
{
    /// <summary>What is looked at first: "battle", or a shop's kind, "apothecary", "pack".</summary>
    public string First { get; init; } = "battle";

    public float Width { get; init; } = 1440;
    public float Height { get; init; } = 950;
    public float Scale { get; init; } = 1;
    public double Zoom { get; init; }
    public GameTheme Theme { get; init; }
    public bool Dev { get; init; } = true;
    public bool Animated { get; init; } = true;
    public bool Fast { get; init; }
    public bool Slow { get; init; }
    public bool ReducedMotion { get; init; }
    public string Hero { get; init; } = "captures";
    public string Race { get; init; } = "human";
    public int Pack { get; init; } = 6;
    public int Purse { get; init; } = 1;
    public string Fight { get; init; } = "band";
    public int Companions { get; init; }
    public int Enemies { get; init; } = 2;
    public bool LongNames { get; init; }
    public string Place { get; init; } = "";
    public bool Carriage { get; init; }

    /// <summary>One of <see cref="DamagedMod.Kinds"/> over the game's data; "": the game's data alone.</summary>
    public string Mod { get; init; } = "";

    static T Pick<T>(System.Random random, params T[] of) => of[random.Next(of.Length)];

    /// <summary>The setup a seed gives.</summary>
    /// <param name="modded">With a damaged mod.</param>
    public static PlaySetup Of(int seed, string? first = null, bool modded = false)
    {
        var random = new System.Random(seed);
        var (width, height) = Pick(random, (1440f, 950f), (1440, 950), (820, 600), (820, 600), (1120, 700), (900, 1200), (1920, 1080), (2560, 1440));
        return new(seed)
        {
            First = first ?? Pick(random, "battle", "battle", "battle", "blacksmith", "tailor", "general", "apothecary", "apothecary", "pack"),
            Width = width, Height = height,
            Scale = Pick(random, 1, 1, 1, 1.25f, 1.65f),
            Zoom = Pick(random, 0, 0, 0, 0, .5, 1, -1, -2),
            Theme = Pick(random, GameTheme.Light, GameTheme.Dark),
            Dev = random.Next(5) > 0,
            Animated = random.Next(4) > 0, Fast = random.Next(4) == 0, Slow = random.Next(4) == 0, ReducedMotion = random.Next(8) == 0,
            Hero = Pick(random, "captures", "captures", "captures", "weak", "mighty", "staff", "rebuke", "bare", "hurt"),
            Race = Pick(random, "human", "human", "elf", "troll", "undead", "vampire", "lamia", "goliath", "hobbit"),
            Pack = Pick(random, 0, 1, 6, 6, 20, 60, 200),
            Purse = Pick(random, 0, 1, 1, 2, 2, 3),
            Fight = Pick(random, "band", "band", "test", "test", "scene", "scene", "scene", "many"),
            Companions = Pick(random, 0, 0, 1, 2, 3, 7),
            Enemies = Pick(random, 1, 1, 2, 2, 3, 4, 8, 12, 30, 50),
            LongNames = random.Next(6) == 0,
            Place = Pick(random, "", "alderkeep", "millhaven", "ravenwatch"),
            Carriage = random.Next(2) == 0,
            Mod = modded ? Pick(random, DamagedMod.Kinds) : "",
        };
    }
}

/// <summary>
/// The game's screens as the program attaches them, but for the race carousel and the maker (their commands aren't there), on a document
/// without a window, with a hero open: what the random player plays on.
/// </summary>
sealed class PlayWorld : IDisposable
{
    readonly ScratchFolder _folder = new();
    readonly BattleRules _rules;
    readonly (GpuDevice Device, LiveViewData Data)? _drawn;
    readonly System.Random _random;
    readonly Lazy<IReadOnlyList<(string Name, JsonElement Scene)>> _scenes = new(() => [.. SeededPlay.Scenes(7)]);
    int _fights;
    IReadOnlyList<string> _learned = [];

    /// <param name="drawn">With the battle's figures: the test's GPU, and the game's own data.</param>
    public PlayWorld(PlaySetup setup, (GpuDevice Device, LiveViewData Data)? drawn = null)
    {
        _drawn = drawn;
        // The races without a model yet have no figure to look for.
        if (drawn is not null && PresetOf(setup.Race) is null)
            setup = setup with { Race = "human" };
        Setup = setup;
        _random = new(setup.Seed * 31 + 7);
        var mod = _folder["mod.pak"];
        if (setup.Mod.Length > 0)
            DamagedMod.Write(mod, setup.Mod, setup.Seed);
        H = new GameUiHarness(setup.Width, setup.Height, setup.Scale, setup.Theme, extra: setup.Mod.Length > 0 ? mod : null, before: settings =>
        {
            settings.DevMode = setup.Dev;
            settings.ZoomLevel = setup.Zoom;
            (settings.CombatAnimations, settings.BattleSpeed, settings.BattlePace) = (setup.Animated, setup.Fast ? BattleSpeed.Instant : BattleSpeed.Normal, setup.Slow ? BattlePace.Slow : BattlePace.Fast);
        });
        Size(setup.Width, setup.Height);
        S = new ScreensHarness(H, stepTen: true);
        // Every seed has draws of its own.
        for (var i = 0; i < setup.Seed % 1009; i++)
            S.Parts.Random.Next();
        Shops = new ShopScreen(Towns);
        Apothecary = new ApothecaryScreen(Towns);
        foreach (var screen in new IGameScreen[] { Inventory, Catalogue, Shops, Apothecary, Battles })
            screen.Attach(S.Parts);
        // The race's seal leads to the carousel, which isn't here.
        var seal = S.Q("#race-select-button");
        seal.SetAttribute("tabindex", "-1");
        seal.SetStyle("pointer-events", "none");
        if (drawn is { } with)
        {
            Views = new SurfaceViews(Document);
            Battles.Stage.Figures = new(with.Device, Views, Document, () => with.Data.Data, Battles.Stage.Pace);
        }
        Towns.Busy = () => Session.InBattle;
        Towns.Place = PlaceOf(setup.Place);
        if (setup.Carriage)
            Towns.Carriage = new ShopWindow.Horse();
        Battles.Happened += (_, events) =>
        {
            Events.AddRange(events);
            HappenedAt = Now;
        };
        Session.Saved += () => Saves.Add(Session.Current!);
        Session.Opened += () => Openings++;
        _rules = Battles.Rules()!;
        H.Wait(1);
        Alive = Lives();
        SheetHeroes.Open(S, setup.LongNames ? "Ser Alrik Wolframius von und zu Hohenfels-Sturmwacht the Third of That Name" : "Ser Alrik", HeroOf(setup), LookOf(setup.Race));
        Towns.Learned = _learned;
        switch (setup.First)
        {
            case "battle":
                Fight();
                break;
            case "pack":
                H.Ui.Commands.Run(InventoryScreen.OpenCommand);
                break;
            case "apothecary":
                H.Ui.Commands.Run(ApothecaryScreen.OpenCommand);
                break;
            case var shop:
                H.Ui.Commands.Run(ShopScreen.OpenCommand, shop);
                break;
        }
        H.Frame();
        Saves.Clear();
    }

    public PlaySetup Setup { get; }
    public GameUiHarness H { get; }
    public ScreensHarness S { get; }
    public TownShops Towns { get; } = new();
    public InventoryScreen Inventory { get; } = new();
    public CatalogueScreen Catalogue { get; } = new();
    public ShopScreen Shops { get; }
    public ApothecaryScreen Apothecary { get; }
    public BattleScreen Battles { get; } = new();

    /// <summary>What the battle's figures are drawn in; none without them.</summary>
    public SurfaceViews? Views { get; }

    /// <summary>The rules of the items there are here.</summary>
    public ItemRules Rules => _rules.Items;

    public GameSession Session => S.Session;
    public UiDocument Document => H.Document;

    /// <summary>How often a character was opened (a battle isn't kept over that yet).</summary>
    public int Openings { get; private set; }

    /// <summary>The document's clock, seconds.</summary>
    public double Now => Document.EventLoop.Time;

    /// <summary>What the rules reported in the step that is checked, and when something was reported last.</summary>
    public List<BattleEvent> Events { get; } = [];
    public double HappenedAt { get; private set; }

    /// <summary>The character's saves in the step that is checked, in order.</summary>
    public List<SaveGame> Saves { get; } = [];

    /// <summary>What lives in the document before a character is open: its timers, what animates with its frames, the body's children.</summary>
    public string Alive { get; }

    /// <summary>The same now.</summary>
    public string Lives()
    {
        const BindingFlags inside = BindingFlags.Instance | BindingFlags.NonPublic;
        int Count(object of, string field) => ((ICollection)of.GetType().GetField(field, inside)!.GetValue(of)!).Count;
        return $"{Count(Document.EventLoop, "_timers")} timers, {Count(Document, "_frameClients")} frame clients, {Document.Body.ElementChildren.Count()} parts of the page";
    }

    static ShopPlace? PlaceOf(string id) => id switch { "alderkeep" => ShopWindow.Alderkeep, "millhaven" => ShopWindow.Millhaven, "ravenwatch" => ShopWindow.Ravenwatch, _ => null };

    // ---------- Who plays ----------

    static ItemRules Items => ItemRulesTests.Rules;
    static readonly Lazy<IReadOnlyList<string>> Everything = new(() =>
    [
        .. Items.Catalogue.Consumables.Keys.Order(StringComparer.Ordinal), .. Items.Catalogue.Ingredients.Keys.Order(StringComparer.Ordinal), .. Items.Catalogue.Artifacts.Keys.Order(StringComparer.Ordinal),
    ]);
    static readonly string[] Forged = ["longsword", "dagger", "staff", "greathammer", "kite-shield", "robe", "coat", "garb", "compoundbow", "full-plate", "buckler", "leather-armor", "rapier", "crossbow"];

    string Something(int level)
    {
        switch (_random.Next(5))
        {
            case 0:
                return ShopWindow.Forged(Forged[_random.Next(Forged.Length)], _random.Next(12), Math.Clamp(level, 1, 40));
            case 1:
                return Items.Catalogue.Artifacts.Keys.Order(StringComparer.Ordinal).ElementAt(_random.Next(Items.Catalogue.Artifacts.Count));
            case 2:
                return new[] { ShopWindow.Offer, "ingredient-meadowmint", "ingredient-redcap-berry", "ingredient-riverreed", "ingredient-blood-crystal", BattleScenes.Health, BattleScenes.Mana, BattleScenes.Trap }[_random.Next(8)];
            default:
                return Everything.Value[_random.Next(Everything.Value.Count)];
        }
    }

    ActorSheet HeroOf(PlaySetup setup)
    {
        var level = setup.Hero switch { "weak" => 1, "mighty" => 60, _ => 30 };
        AttributeSet attributes = setup.Hero switch
        {
            "weak" => AttributeSet.From(_ => 10),
            "mighty" => AttributeSet.From(_ => 400),
            _ => new() { Strength = 60, Vitality = 84, Mind = 52, Dexterity = 48, Intelligence = 50, Wisdom = 40, Speed = 40, Luck = 26 },
        };
        var weapon = setup.Hero switch { "staff" => BattleScenes.Staff, "rebuke" => BattleScenes.Rebuke, "bare" or "weak" => null, _ => BattleScenes.Sword };
        var armour = setup.Hero is "bare" or "weak" ? null : BattleScenes.Plate;
        var pack = new List<string>();
        while (pack.Count < setup.Pack)
            pack.AddRange(Enumerable.Repeat(Something(level), 1 + (_random.Next(3) == 0 ? _random.Next(4) : 0)));
        // Who goes to an Apothecary can brew something there.
        if (setup.First == "apothecary")
        {
            var recipes = Items.Catalogue.Recipes.OrderBy(one => one.Key, StringComparer.Ordinal).ToList();
            _learned = [.. Enumerable.Range(0, 5).Select(_ => recipes[_random.Next(recipes.Count)]).Where((_, at) => at < setup.Seed % 7).Select(one => one.Key).Distinct()];
            foreach (var recipe in _learned.Take(3))
                pack.AddRange(Items.Catalogue.Recipes[recipe].Ingredients.Concat(Items.Catalogue.Recipes[recipe].Ingredients));
        }
        string? Artifact() => _random.Next(3) == 0 ? Items.Catalogue.Artifacts.Keys.Order(StringComparer.Ordinal).ElementAt(_random.Next(Items.Catalogue.Artifacts.Count)) : null;
        var worn = new ActorEquipment { PrimaryHand = weapon, Armor = armour, Artifact1 = Artifact(), Artifact2 = Artifact() };
        if (worn.Artifact1 == worn.Artifact2)
            worn = worn with { Artifact2 = null };
        var sheet = new ActorSheet
        {
            Race = setup.Race, Level = level, Attributes = attributes,
            Purse = setup.Purse switch { 0 => new(), 1 => new() { Silver = 75, Gold = 40, Platinum = 1 }, 2 => new() { Silver = 5, Gold = 3, Platinum = 99 }, _ => new() { Silver = 99, Gold = 99, Platinum = 1_000_000 } },
            Gear = new ActorGear
            {
                Items = [.. new[] { weapon, armour, worn.Artifact1, worn.Artifact2 }.OfType<string>(), .. pack], Equipment = worn,
                Favourites = [.. pack.Distinct().Where(_ => _random.Next(5) == 0)],
            },
        };
        sheet = ActorRules.RestoreBoth(sheet, _rules.Sheets);
        return setup.Hero == "hurt" ? sheet with { Hp = 1, Mana = 0 } : sheet;
    }

    // ---------- Battles ----------

    static readonly string[] Races = ["elf", "dwarf", "goliath", "hobbit", "dark-elf", "lizardman", "merfolk"];
    static readonly string[] Names = ["Mira Fenwick", "Torvald", "Osha", "Pip", "Sereth", "Karsk", "Nerida"];

    // One the figures can be built from, where there are figures.
    LookHero LookOf(string race) => PresetOf(race)?.Look ?? SheetHeroes.Look(race);

    LookPreset? PresetOf(string race) => _drawn is { } drawn ? LookData.Read(drawn.Data.Data).Presets.Values.FirstOrDefault(preset => preset.Look.Race == race) : null;

    ActorSheet Full(ActorSheet sheet) => ActorRules.RestoreBoth(sheet, _rules.Sheets);

    IReadOnlyList<string> Carries(int least) => [.. Enumerable.Range(0, least + _random.Next(4)).Select(_ => Something(20))];

    Fighter Companion(int number)
    {
        var weapon = number % 2 == 0 ? BattleScenes.Staff : BattleScenes.Sword;
        return new($"ally-{number + 1}", (Setup.LongNames ? "The Honourable " : "") + Names[number % Names.Length] + (Setup.LongNames ? " of the Seven Silver Fountains" : ""), BattleSide.Party, Full(new ActorSheet
        {
            Race = Races[number % Races.Length], Level = 28, Attributes = AttributeSet.From(_ => 30 + _random.Next(40)), Purse = new(),
            Gear = new() { Items = [weapon, .. Carries(1)], Equipment = new() { PrimaryHand = weapon } },
        }));
    }

    Fighter Enemy(int number) => new($"enemy-{number + 1}", (Setup.LongNames && number % 2 == 0 ? "Abominable Three-Headed Swamp Bandit Captain Extraordinaire" : new[] { "Bandit", "Bandit", "Highway Bandit Archer", "Goblin", "Imp" }[_random.Next(5)]),
        BattleSide.Enemies, new ActorSheet
        {
            Race = "human", Level = 1 + _random.Next(30), Attributes = AttributeSet.From(_ => 5 + _random.Next(40)), Purse = new() { Silver = _random.Next(100) },
            Gear = new() { Items = Carries(0) },
        }) { Traits = new() { Boss = _random.Next(12) == 0, Sparkling = _random.Next(12) == 0 } };

    /// <summary>The open hero enters a battle, as an encounter will begin one: whatever window is open. Nothing when they are in one, or can't fight.</summary>
    public bool Fight()
    {
        if (Session.Current is not { Hero.Hp: > 0 } save || Session.Battle is not null || _rules is null)
            return false;
        _fights++;
        var you = new Fighter(GameSession.HeroInBattle, "You", BattleSide.Party, save.Hero);
        Func<double> draws = _random.NextDouble;
        switch (Setup.Fight)
        {
            case "test":
                var enemy = TestEnemies.All[_random.Next(TestEnemies.All.Count)];
                Session.EnterBattle(new Battle(_rules, TestEnemies.Fighters(enemy, Setup.Enemies, _rules.Items, draws).Prepend(you), draws));
                break;
            case "scene":
                Battle battle;
                do
                {
                    var scene = OfTheHero(_scenes.Value[_random.Next(_scenes.Value.Count)].Scene, save.Hero.Race!);
                    battle = SeededPlay.Start(scene, SeededPlay.RulesOf(scene), _random, draws);
                }
                while (battle.Outcome is not null);
                Session.EnterBattle(battle);
                break;
            default:
                Session.EnterBattle(new Battle(_rules, [you, .. Enumerable.Range(0, Setup.Companions).Select(Companion), .. Enumerable.Range(0, Setup.Enemies).Select(Enemy)], draws));
                break;
        }
        HappenedAt = Now;
        return true;
    }

    // The scene's hero is of the open one's race, whose look the save has.
    static JsonElement OfTheHero(JsonElement scene, string race)
    {
        var form = JsonNode.Parse(scene.GetRawText())!;
        form["party"]![0]!["race"] = race;
        return form.Deserialize<JsonElement>();
    }

    // ---------- Doing ----------

    /// <summary>What a step names; none: it isn't there now.</summary>
    public UiElement? Find(string on)
    {
        var parts = on.Split("@@");
        var found = Document.QuerySelectorAll(parts[0]);
        return parts.Length == 1 ? found.FirstOrDefault() : found.ElementAtOrDefault(int.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    /// <summary>Whether an element is laid out and can be seen, scrolled to or not.</summary>
    public static bool Laid(UiElement element) => element is { Box: not null, Style: not null } && element.OffsetWidth > 0 && element.OffsetHeight > 0 && element.Style.Visibility == UI.Style.Visibility.Visible;

    /// <summary>The window's size, window units.</summary>
    public Vector2 Window { get; private set; }

    void Size(float width, float height)
    {
        Window = new(width, height);
        Document.SetViewport(width, height, Still);
    }

    bool Still { get; set; }

    Vector2? Reach(string on)
    {
        if (Find(on) is not { } element || !Laid(element))
            return null;
        var at = H.Middle(element);
        if (at.X >= 0 && at.Y >= 0 && at.X < Window.X && at.Y < Window.Y && HitAt(at) is { } hit && (hit == element || hit.IsDescendantOf(element)))
            return at;
        // As a player scrolls there with the wheel, which moves only what has a bar.
        var still = element.Ancestors().Where(up => up.Style is { OverflowY: UI.Style.Overflow.Hidden }).Select(up => (up, up.ScrollTop, up.ScrollLeft)).ToList();
        element.ScrollIntoView(ScrollAlign.Nearest, mode: ScrollMode.Instant);
        foreach (var (up, top, left) in still)
            (up.ScrollTop, up.ScrollLeft) = (top, left);
        at = H.Middle(element);
        return at.X >= 0 && at.Y >= 0 && at.X < Window.X && at.Y < Window.Y ? at : null;
    }

    public UiElement? HitAt(Vector2 at) => Document.HitTest(at * Document.DeviceScale)?.Element;

    static string CodeOf(string key) => key switch { " " => "Space", { Length: 1 } => "Key" + key.ToUpperInvariant(), _ => key };

    /// <summary>What lay under the last press: something else than was aimed at, where that is covered (the narrow window's drawer has a shade).</summary>
    public UiElement? Pressed { get; private set; }

    void Press(Vector2 at)
    {
        Pressed = HitAt(at);
        H.Input.PointerMove(at);
        H.Input.PointerDown(at, MouseButton.Left);
        H.Input.PointerUp(at, MouseButton.Left);
    }

    void Key(string on, int repeats = 0)
    {
        var parts = on.Split('+', on == "+" ? 1 : int.MaxValue);
        var modifiers = parts[..^1].Aggregate(KeyModifiers.None, (held, one) => held | (one == "Shift" ? KeyModifiers.Shift : KeyModifiers.Control));
        H.Input.KeyDown(parts[^1], CodeOf(parts[^1]), modifiers);
        for (var i = 0; i < repeats; i++)
        {
            H.Wait(.03);
            H.Input.KeyDown(parts[^1], CodeOf(parts[^1]), modifiers, repeat: true);
        }
        H.Input.KeyUp(parts[^1], CodeOf(parts[^1]), modifiers);
    }

    /// <summary>Does a step, and lets a frame pass; false: there was nothing to do it to.</summary>
    public bool Do(PlayStep step)
    {
        var at = new Vector2((float)step.X * (Window.X - 1), (float)step.Y * (Window.Y - 1));
        switch (step.Act)
        {
            case "click" or "twice" or "click-key":
                if (Reach(step.On.Split("&&")[0]) is not { } there)
                    return false;
                Press(there);
                if (step.Act == "twice")
                    Press(there);
                if (step.Act == "click-key")
                    Key(step.On.Split("&&")[1]);
                break;
            case "point":
                Press(at);
                break;
            case "hover":
                if (Reach(step.On) is not { } over)
                    return false;
                H.Input.PointerMove(over);
                break;
            case "drag":
                if (Reach(step.On) is not { } from)
                    return false;
                H.Input.PointerMove(from);
                H.Input.PointerDown(from, MouseButton.Left);
                H.Frame();
                H.Input.PointerMove(at);
                H.Frame();
                H.Input.PointerUp(at, MouseButton.Left);
                break;
            case "wheel":
                H.Input.PointerMove(at);
                H.Input.Wheel(at, new Vector2(0, step.On == "up" ? -300 : 300));
                break;
            case "leave":
                H.Input.PointerLeave();
                break;
            case "focus":
                if (Find(step.On) is not { IsFocusable: true } can || can.Style is not { IsInert: false })
                    return false;
                can.Focus();
                break;
            case "key":
                Key(step.On);
                break;
            case "hold":
                Key(step.On, repeats: 12);
                break;
            case "right":
                if (Reach(step.On) is not { } other)
                    return false;
                H.Input.PointerMove(other);
                H.Input.PointerDown(other, MouseButton.Right);
                H.Input.PointerUp(other, MouseButton.Right);
                break;
            case "keys":
                // Two keys in one frame.
                foreach (var key in step.On.Split("&&"))
                    Key(key);
                break;
            case "type":
                foreach (var letter in step.On)
                    Key(letter.ToString());
                break;
            case "value":
                // A select's choice, a number's.
                var (what, value) = (step.On.Split("&&")[0], step.On.Split("&&")[1]);
                if (Find(what) is not { } field || !Laid(field) || field.IsDisabled)
                    return false;
                field.Value = value;
                field.DispatchEvent(new UiEvent("input", bubbles: true, cancelable: false));
                field.DispatchEvent(new UiEvent("change", bubbles: true, cancelable: false));
                break;
            case "wait":
                H.Wait(step.X);
                break;
            case "size":
                Size((float)step.X, (float)step.Y);
                break;
            case "still":
                Still = !Still;
                Size(Window.X, Window.Y);
                break;
            case "run":
                var words = step.On.Split(' ', 2);
                if (!H.Ui.Commands.Run(words[0], words.ElementAtOrDefault(1)))
                    return false;
                break;
            case "set":
                switch (step.On)
                {
                    case "pace":
                        H.Settings.BattlePace = H.Settings.BattlePace == BattlePace.Slow ? BattlePace.Fast : BattlePace.Slow;
                        break;
                    case "speed":
                        H.Settings.BattleSpeed = H.Settings.BattleSpeed == BattleSpeed.Instant ? BattleSpeed.Normal : BattleSpeed.Instant;
                        break;
                    case "animations":
                        H.Settings.CombatAnimations = !H.Settings.CombatAnimations;
                        break;
                    case "theme":
                        H.Settings.Theme = H.Settings.Theme == GameTheme.Dark ? GameTheme.Light : GameTheme.Dark;
                        break;
                    case "dev":
                        H.Settings.DevMode = !H.Settings.DevMode;
                        break;
                    case "zoom":
                        H.Settings.ZoomLevel = step.X;
                        break;
                }
                break;
            case "clock":
                Towns.Minutes += step.X;
                break;
            case "place":
                Towns.Place = PlaceOf(step.On);
                break;
            case "fight":
                if (!Fight())
                    return false;
                break;
            case "draw":
                if (_drawn is not { } drawn)
                    return false;
                var frame = drawn.Device.BeginFrame();
                Views!.Update(frame);
                drawn.Device.EndFrame(frame);
                break;
            case "reopen":
                // The game ended in the middle of the battle, and begun again.
                if (Setup.Fight == "scene" || Battles.State() is not { } state)
                    return false;
                var (saved, slot, hero) = (RecordSerializer.ToBinary(state), Session.CurrentSlot!, Session.Current!.Hero);
                Session.Leave();
                H.Frame();
                Session.Open(slot);
                // (A save that holds its battle will keep its hero as the battle left them, above the sheet's maximum too.)
                Session.Change(save => save with { Hero = hero });
                if (!Battles.Reopen(RecordSerializer.FromBinary<BattleState>(saved)))
                    throw new InvalidOperationException("the battle can't go on where it was saved");
                break;
            case "away":
                // The program's window loses the system's focus, and has it again.
                H.Input.WindowBlur();
                H.Frame();
                H.Input.WindowFocus();
                break;
            case "end":
                // The game is left, by the menu's way: the start screen.
                // (A battle's question or result comes again as long as it isn't answered.)
                for (var i = 0; i < 9 && H.Ui.Windows.CloseTop(); i++)
                {
                }
                H.Ui.Commands.Run(StatFickGame.StartCommand);
                // (The log's lines have a timer of nine seconds.)
                H.Wait(10);
                break;
            case "minimize":
                Document.SetHidden(true);
                H.Wait(step.X);
                Document.SetHidden(false);
                break;
            default:
                throw new ArgumentException($"no such step: {step.Act}");
        }
        H.Frame();
        // A new character would go to the carousel and the maker, which aren't here: it has a race and a look at once.
        if (Session.Current is { Look: null })
        {
            Session.Change(save => ScreensHarness.Ready(save) is var ready ? ready with { Hero = Full(ready.Hero), Look = LookOf(ready.Hero.Race!) } : save);
            H.Ui.Commands.Run(Screens.Sheet.SheetScreen.OpenCommand);
            H.Frame();
        }
        return true;
    }

    /// <summary>A selector that finds just this element, and will find it again when other things have changed.</summary>
    public string? Name(UiElement element)
    {
        if (element.Id is { Length: > 0 } id)
            return $"#{id}";
        string? Within(UiElement? from) => from?.Ancestors().FirstOrDefault(up => up.Id is { Length: > 0 })?.Id;
        var root = Within(element) is { } above ? $"#{above} " : "";
        foreach (var attribute in element.Attributes)
            if (attribute.Key.StartsWith("data-", StringComparison.Ordinal) && !attribute.Value.Contains('"'))
            {
                var selector = $"{root}{element.Tag}[{attribute.Key}=\"{attribute.Value}\"]";
                if (Document.QuerySelectorAll(selector).Take(2).ToList() is [var only] && only == element)
                    return selector;
            }
        var plain = $"{root}{element.Tag}" + string.Concat(element.Classes.Where(one => !one.StartsWith("is-", StringComparison.Ordinal)).Take(1).Select(one => "." + one));
        var index = Document.QuerySelectorAll(plain).TakeWhile(other => other != element).Count();
        return index == 0 ? plain : $"{plain}@@{index}";
    }

    public void Dispose()
    {
        Battles.Stage.Figures?.Dispose();
        S.Dispose();
        H.Dispose();
        _folder.Dispose();
        if (_drawn is not { Device: var device })
            return;
        device.WaitIdle();
        device.Collect();
    }
}
