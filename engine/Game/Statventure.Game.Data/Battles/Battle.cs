using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

/// <summary>What a battle's rules read of the game's data and settings: the items' rules, the races, whether Limitless is on.</summary>
public sealed class BattleRules(ItemRules items, SheetContext sheets)
{
    public ItemRules Items { get; } = items;

    /// <summary>The sheet's context with the gear's part, outside a battle; a fighter's own is <see cref="Battle.ContextOf"/>'s.</summary>
    public SheetContext Sheets { get; } = items.Context(sheets);

    /// <summary>The creature a battle can call in by its enemy file's id, or none (GM9's enemies; nobody until then).</summary>
    public Func<string, Creature?> Creature { get; init; } = _ => null;

    /// <summary>All of them, for what calls one by chance (GM9; none until then).</summary>
    public Func<IEnumerable<Creature>> Creatures { get; init; } = () => [];

    /// <summary>What a sheet's classes give for a battle (GM8's classes; nothing until then).</summary>
    public Func<ActorSheet, ClassKit> Classes { get; init; } = _ => ClassKit.None;

    /// <summary>
    /// Whether something holds in the world around the battle, by <see cref="EffectCondition.World"/>'s names (the place and
    /// the time are GM4's, the Guild's quest GM10's; nothing until then).
    /// </summary>
    public Func<string, bool> World { get; init; } = _ => false;

    /// <summary>The kinds of weather.</summary>
    public BattleWeathers Weathers { get; init; } = BattleWeathers.None;

    /// <summary>A kind of weather by its id, as a battle has it, for one a save has kept; none: no such kind.</summary>
    public BattleWeather? Weather(string kind) => Weathers.Kinds.GetValueOrDefault(kind);

    /// <summary>The elements' statuses and reactions.</summary>
    public BattleElements Elements { get; init; } = BattleElements.None;

    /// <summary>The spells there are (GM7 step A8; none until step C3 hands the game's to its battles).</summary>
    public SpellCatalogue Spells { get; init; } = SpellCatalogue.None;

    /// <summary>For the tests alone: a spell with parts that no rule knows yet can be cast, and does the rest (<see cref="LaterSteps"/>).</summary>
    internal bool PlaysUnfinishedSpells { get; init; }
}

/// <summary>
/// A battle's state and its rules (GM5 steps A2 to A9; Docs/Game/Combat.md, "How the parts fit together"): who fights and
/// whose turn it is. It has no clock, no screen and no sound (GM5-P1): what is asked of it changes the state at once and
/// gives back what happened, in order (GM5-P2). A fighter's numbers are computed when asked (<see cref="ValuesOf"/> and its
/// kin, in Battle.Values.cs), so none can be out of date.
/// </summary>
public sealed partial class Battle
{
    readonly List<Fighter> _fighters;
    readonly Func<double> _random;
    readonly List<BattleEvent> _events = [];
    // What Banners of Kings give a side.
    readonly Dictionary<BattleSide, DefenseBanner> _banners = [];
    string? _current;

    // Whose turn is just starting: it isn't Current's yet.
    string? _starting;

    // A forecast: no draw is made and no chance comes true.
    bool _foretelling;

    // A copy to try something on.
    readonly bool _copied;

    // An action tried every way it can go (Mind/Battle.Tries.cs): the way it goes now stands in for the draws.
    Fork? _ways;

    // The Phoenix Plumes that have claimed a fallen hero, by their wearer's id.
    readonly Dictionary<string, Plume> _plumes = new(StringComparer.Ordinal);

    // The answers to damage not decided yet, the first asked first.
    readonly List<Reaction> _reactions = [];

    // How many were called in, and how many times a Fletcher broke Armor: for ids nobody has twice.
    int _summoned, _armorBreaks;

    // Whose first blow of the battle is being struck: all of that action counts as the first (First Light Pin).
    string? _firstStrike;

    // What must not set itself off again: a share of a Connected Balancer's, a spell a coat sends back, an answer to damage.
    bool _sharing, _reflecting, _reacting;

    /// <summary>
    /// A battle that starts now, everybody standing in the order given (the hero first, companions, enemies). The maxima of
    /// HP and Mana are fixed here for the whole battle, one fighter after another (the old <c>startRoster</c>, combat.js
    /// 6634–6641), and enemies start full; the others keep what they have. Nobody has the turn before <see cref="Start"/>.
    /// </summary>
    /// <param name="random">Every draw of the rules, 0 up to 1 (GM5-P3). Without it, a rule that draws throws.</param>
    /// <param name="weather">The weather where it is fought (GM5-P9); none: there is none (a cave, a house).</param>
    public Battle(BattleRules rules, IEnumerable<Fighter> fighters, Func<double>? random = null, BattleWeather? weather = null)
    {
        Rules = rules;
        _random = random ?? NoDraws;
        _fighters = [];
        TakeWeather(weather, null);
        foreach (var fighter in fighters)
            Join(fighter);
        if (_fighters.GroupBy(fighter => fighter.Id, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1) is { } twice)
            throw new ArgumentException($"two fighters have the id \"{twice.Key}\"", nameof(fighters));
        foreach (var fighter in _fighters)
        {
            fighter.Classes = ClassState.Of(rules.Classes(fighter.Sheet));
            GrowHide(fighter);
        }
        // In turn, each with the ones before it already fixed: a Lamia's envy looks at the others' maximum HP.
        foreach (var fighter in _fighters)
        {
            FixMaxima(fighter);
            if (fighter.Side == BattleSide.Enemies)
                Fill(fighter);
        }
    }

    void GrowHide(Fighter fighter)
    {
        if (fighter.Side == BattleSide.Enemies)
            fighter.NaturalArmor = Rules.Items.WornDefenseItems(fighter.Sheet).Count > 0 ? 0 : CombatRules.NaturalArmor(fighter.Sheet.Level);
    }

    // As they are without any weather: a summon's too, which comes in the middle of one, and one which others hold something for. And without what raises them for a while, which counts on top of what is fixed.
    void FixMaxima(Fighter fighter)
    {
        var (air, lasting) = (_air, fighter.Effects);
        (_air, _heldCounts, fighter.Effects) = (Air.Still, false, [.. lasting.Where(timed => !ChangesMaxHp(timed))]);
        var values = ValuesOf(fighter);
        (fighter.MaxHp, fighter.MaxMana) = (values.MaxHp, values.MaxMana);
        (_air, _heldCounts, fighter.Effects) = (air, true, lasting);
    }

    static void Fill(Fighter fighter) =>
        fighter.Sheet = fighter.Sheet with { Hp = JsNumbers.ToInt(MaximaOf(fighter).Hp), Mana = JsNumbers.ToInt(MaximaOf(fighter).Mana) };

    Battle(Battle other)
    {
        Rules = other.Rules;
        _random = NoDraws;
        _copied = true;
        _fighters = [.. other._fighters.Select(fighter => fighter.Copy())];
        _banners = new(other._banners);
        _plumes = new(other._plumes, StringComparer.Ordinal);
        _reactions = [.. other._reactions];
        (_current, ActionPoints) = (other._current, other.ActionPoints);
        (_summoned, _armorBreaks) = (other._summoned, other._armorBreaks);
        (Outcome, Spoils) = (other.Outcome, other.Spoils);
        (_sky, _set, _air) = (other._sky, other._set, other._air);
        _fields = other._fields;
    }

    static double NoDraws() => throw new InvalidOperationException("this battle has no random numbers: a preview, or a battle made without them, drew one");

    public BattleRules Rules { get; }

    /// <summary>Everybody, the fallen too, in the order they came.</summary>
    public IReadOnlyList<Fighter> Fighters => _fighters;

    /// <summary>Whose turn it is, or nobody's.</summary>
    public Fighter? Current => _current is { } id ? Find(id) : null;

    /// <summary>The Action Points <see cref="Current"/> has left.</summary>
    public double ActionPoints { get; private set; }

    /// <summary>The fighter with the id <paramref name="id"/>, or none.</summary>
    public Fighter? Find(string id) => _fighters.Find(fighter => fighter.Id == id);

    /// <summary>The living of the other side (the old <c>hostiles</c>).</summary>
    public IEnumerable<Fighter> FoesOf(Fighter fighter) => _fighters.Where(other => other.Alive && other.Side != fighter.Side);

    /// <summary>A copy to try something on (GM5-P6): nothing done to it reaches this battle, and it has no random numbers.</summary>
    public Battle Copy() => new(this);

    // Everything an action did, in order: the action, the answers to it, what the fallen pay, and the next turn if whoever had
    // this one fell in it. While a hero's answer is waited for nothing else can be done, and nothing at all once it is over.
    internal IReadOnlyList<BattleEvent> Happened(Action action, bool answering = false)
    {
        if (Outcome is not null)
            throw new InvalidOperationException("the battle is over");
        if (!answering && Waiting is { } reaction)
            throw new InvalidOperationException($"{reaction.Fighter}'s answer to damage comes first");
        _events.Clear();
        action();
        Began(null);
        DecideReactions();
        Reckon();
        // A try is over with its action: nobody's next turn is a part of it.
        while (_ways is null && Waiting is null && Current is { Alive: false })
        {
            Advance();
            DecideReactions();
            Reckon();
        }
        return [.. _events];
    }

    void Tell(BattleEvent happened) => _events.Add(happened);

    // A draw against a chance in percent, taken at 0 and 100 too (GM5-P4).
    internal bool Roll(double percent) => _ways is { } ways ? ways.Comes(CombatRules.Chance(percent) / 100) : !_foretelling && _random() * 100 < CombatRules.Chance(percent);
}
