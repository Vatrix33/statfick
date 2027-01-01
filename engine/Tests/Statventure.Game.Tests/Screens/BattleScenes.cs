using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Session;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The battle's screen over a hero's sheet, with the inventory and the catalogue (GM5 step C2), for its tests and
/// fixtures: Ser Alrik, or another hero, in Dev Mode or not, and the fighters of a battle as step C1's captures of the old
/// screen have them (<c>Reference/battle-capture.js</c>): the hero of Level 30, two companions, bandits.
/// </summary>
sealed class BattleScenes : IDisposable
{
    public const string Sword = "weapon-forged-longsword-30-hflum-rtiro-rtpin-s2", Plate = "armor-forged-full-plate-30-dwbla-dwboi-hmsca-s0";
    public const string Staff = "weapon-forged-staff-30-cttop1-ctegw-imcyn", Rebuke = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred";
    public const string Health = "consumable-potion-of-greater-health", Mana = "consumable-potion-of-greater-mana", Barkskin = "consumable-barkskin-tonic",
        Viper = "consumable-viper-flask", Corrosive = "consumable-corrosive-flask", Blinding = "consumable-blinding-powder", Trap = "consumable-spring-trap", Camp = "consumable-camping-supplies";

    readonly bool _owned;

    /// <param name="world">Whether the game's data has its world, and so its weathers and, for the hero, a place.</param>
    public BattleScenes(float width = 1440, float height = 960, bool dev = true, bool played = false, bool world = false)
        : this(new GameUiHarness(width, height, extra: world ? Path.Combine(TestPaths.Packs, "world.pak") : null), dev, played) => _owned = true;

    /// <summary>The screens on <paramref name="h"/>'s document, which stays the caller's.</summary>
    /// <param name="settings">Whether the stage goes by the settings as they are.</param>
    public BattleScenes(GameUiHarness h, bool dev = true, bool played = false, bool settings = false)
    {
        h.Settings.DevMode = dev;
        S = new ScreensHarness(h, data: true);
        Inventory.Attach(S.Parts);
        Catalogue.Attach(S.Parts);
        Screen.Attach(S.Parts);
        Screen.Happened += (_, events) => Events.AddRange(events);
        // Without combat animations what happens is shown at once; the stage's own tests play it.
        if (!settings)
            Screen.Stage.Pace.Still = !played;
        h.Frame();
    }

    public ScreensHarness S { get; }
    public BattleScreen Screen { get; } = new();
    public InventoryScreen Inventory { get; } = new();
    public CatalogueScreen Catalogue { get; } = new();

    /// <summary>What the rules reported so far.</summary>
    public List<BattleEvent> Events { get; } = [];

    public GameUiHarness H => S.H;
    public GameSession Session => S.Session;
    public Battle Battle => S.Session.Battle ?? throw new InvalidOperationException("no battle");
    public ActorSheet Saved => S.Session.Current!.Hero;

    public UiElement Q(string selector) => H.Q(selector);
    public UiElement Action(string name) => Q($"#combat-actions [data-action=\"{name}\"]");
    public UiElement Actor(string id) => Q($"#battle-field [data-combat-target=\"{id}\"]");
    public string Text(string selector) => Q(selector).TextContent;

    /// <summary>A press with the pointer, and the frame after it.</summary>
    public void Press(UiElement element)
    {
        H.Click(element);
        H.Frame();
    }

    public void Press(string selector) => Press(Q(selector));

    /// <summary>An item used from the picker (its button's own click: the entry may be below the list's fold).</summary>
    public void Use(string item)
    {
        Press("#combat-item-button");
        Q($"[data-combat-ability=\"{item}\"]").Click();
        H.Frame();
    }

    /// <summary>The hero of step C1's captures: Level 30 with its attributes, a longsword and a full plate, HP and Mana full.</summary>
    public ActorSheet Hero(IReadOnlyList<string>? pack = null, string weapon = Sword, int level = 30, int strength = 60, int vitality = 84, int speed = 40) =>
        Full(new ActorSheet
        {
            Race = "human",
            Level = level,
            Attributes = Attributes(strength, vitality, 52, 48, 50, 40, speed, 26),
            Purse = new(),
            Gear = new ActorGear { Items = [weapon, Plate, .. pack ?? []], Equipment = new() { PrimaryHand = weapon, Armor = Plate } },
        });

    static AttributeSet Attributes(params int[] numbers) => AttributeSet.From(key => numbers[AttributeKeys.All.ToList().IndexOf(key)]);

    ActorSheet Full(ActorSheet sheet)
    {
        var context = Rules.Items.Context(Rules.Sheets);
        return ActorRules.RestoreBoth(sheet, context);
    }

    public BattleRules Rules => Screen.Rules()!;

    /// <summary>Ser Alrik with <paramref name="hero"/>, his sheet open.</summary>
    public string Open(ActorSheet hero, string name = "Ser Alrik") => SheetHeroes.Open(S, name, hero, SheetHeroes.Look("human"));

    /// <summary>The open hero's fighter.</summary>
    public Fighter You => new(GameSession.HeroInBattle, "You", BattleSide.Party, Saved);

    /// <summary>One of C1's two companions, or a third.</summary>
    public Fighter Companion(string id, string name, string race, string? weapon = Staff, int speed = 36, int vitality = 84, int? hp = null)
    {
        var sheet = Full(new ActorSheet
        {
            Race = race, Level = 28, Attributes = Attributes(24, vitality, 80, 48, 78, 40, speed, 26), Purse = new(),
            Gear = new ActorGear { Items = weapon is null ? [] : [weapon], Equipment = new() { PrimaryHand = weapon } },
        });
        return new(id, name, BattleSide.Party, hp is { } left ? sheet with { Hp = left } : sheet);
    }

    public Fighter Mira(int? hp = null) => Companion("ally-1", "Mira Fenwick", "elf", hp: hp);
    public Fighter Torvald => Companion("ally-2", "Torvald", "dwarf", weapon: Sword, speed: 24, vitality: 96);

    /// <summary>An enemy without gear, of the attributes given.</summary>
    public static Fighter Enemy(int number, string name, int level = 10, int strength = 20, int vitality = 30, int speed = 20, FighterTraits? traits = null, IReadOnlyList<string>? pack = null) =>
        new($"enemy-{number}", name, BattleSide.Enemies, new ActorSheet
        {
            Race = "human", Level = level, Attributes = Attributes(strength, vitality, 20, 20, 20, 20, speed, 20), Purse = new(),
            Gear = new ActorGear { Items = pack ?? [] },
        }) { Traits = traits ?? FighterTraits.None };

    /// <summary>C1's band: a captain and three bandits, two of one name, whom the battle numbers.</summary>
    public static Fighter[] Band => [Enemy(1, "Bandit Captain", 15, 47, 44, 34), Enemy(2, "Highway Bandit Archer", 10, 24, 33, 28), Enemy(3, "Highway Bandit", 10, 35, 33, 25), Enemy(4, "Highway Bandit", 10, 35, 33, 25)];

    /// <summary>The open hero enters a battle, every draw <paramref name="draw"/>, the open hero first.</summary>
    /// <param name="rules">Whose creatures can be called; none: the screen's own, which know nobody yet (GM9).</param>
    public Battle Fight(IEnumerable<Fighter> others, double draw = 0.5, BattleRules? rules = null, BattleWeather? weather = null)
    {
        var battle = new Battle(rules ?? Rules, others.Prepend(You), () => draw, weather);
        Session.EnterBattle(battle);
        H.Frame();
        return battle;
    }

    /// <summary>Turns pass, the player's ended by the button, until it is <paramref name="id"/>'s.</summary>
    public void Until(string id)
    {
        for (var i = 0; i < 200; i++)
        {
            if (Battle.Outcome is not null)
                throw new InvalidOperationException($"the battle ended: {Battle.Outcome}");
            if (Battle.Current?.Id == id)
                return;
            if (Battle.Current!.IsHero)
                Press(Action("end"));
            else
                Wait();
        }
        throw new InvalidOperationException($"never {id}'s turn");
    }

    /// <summary>The player's turns ended by the button until somebody acts who isn't theirs.</summary>
    public void Theirs()
    {
        for (var i = 0; i < 20 && Battle.Current!.IsHero; i++)
            Press(Action("end"));
        if (Battle.Current!.IsHero)
            throw new InvalidOperationException("the enemies never get a turn");
    }

    /// <summary>Seconds before each action of a fighter that acts by itself, with nothing animated.</summary>
    public const double Pause = 0.65;

    /// <summary>The time an enemy takes before it acts passes, with nothing animated: the frame that shows what happened, and the pause.</summary>
    public void Wait() => H.Wait(Pause + 0.04);

    /// <summary>Nothing moves, as with the old game's combat animations off, and the pointer rests where no hover look shows.</summary>
    public void Still()
    {
        H.Document.Body.AddClass("combat-animations-off");
        H.Document.FocusedElement?.Blur();
        H.Move(new Vector2(2, 2));
        H.Frame();
    }

    public void Dispose()
    {
        S.Dispose();
        if (_owned)
            H.Dispose();
    }
}
