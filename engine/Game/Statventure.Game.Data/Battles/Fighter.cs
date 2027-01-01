using Statventure.Game.Data.Actors;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>The two sides of a battle.</summary>
public enum BattleSide
{
    /// <summary>The hero's.</summary>
    Party,

    /// <summary>The other.</summary>
    Enemies,
}

/// <summary>A fighter's stance (Guard and Evade), until its next turn; none most of the time.</summary>
public enum Stance
{
    None,

    /// <summary>More Armor, half the Evasion.</summary>
    Guard,

    /// <summary>More Evasion, half the Armor.</summary>
    Evade,
}

/// <summary>
/// What a fighter is beside its sheet (an enemy's file, GM9; the old <c>makeActor</c>'s fields): <see cref="None"/> for the
/// hero and companions. Never changed in a battle.
/// </summary>
[NotAPackKind]
[Record("battle.traits", 1)]
public sealed record FighterTraits
{
    public static FighterTraits None { get; } = new();

    /// <summary>Its Armor before anything worn (the old <c>baseArmor</c>); not set: everybody's 5.</summary>
    [Field(1)] public double? BaseArmor { get; init; }

    /// <summary>The natural weapon it strikes with when it holds none (<c>beast-claws</c> …: <see cref="Forge.ForgeRules.NaturalWeapon"/>), or none.</summary>
    [Field(2)] public string? NaturalWeapon { get; init; }

    /// <summary>The element of all its blows, whatever it strikes with (the old <c>attackElement</c>), or none: its weapon's.</summary>
    [Field(3)] public string? AttackElement { get; init; }

    /// <summary>Its own resistances in percent, by element (below 0: it is hurt more).</summary>
    [Field(4)] public IReadOnlyDictionary<string, double> Resistances { get; init; } = new Dictionary<string, double>();

    /// <summary>Its maximum HP raised by a percentage (the old <c>maxHpPercent</c>).</summary>
    [Field(5)] public double MaxHpPercent { get; init; }

    /// <summary>Its maximum Mana raised by a percentage (the old <c>maxManaPercent</c>).</summary>
    [Field(6)] public double MaxManaPercent { get; init; }

    /// <summary>A Sparkling enemy: twice the maximum HP (its attributes are raised in its sheet), far more EXP, a masterwork most of the time.</summary>
    [Field(7)] public bool Sparkling { get; init; }

    /// <summary>An Empowered enemy, a hunt's (its attributes are raised in its sheet): more EXP, and ingredients as a Sparkling one's.</summary>
    [Field(8)] public bool Empowered { get; init; }

    /// <summary>A boss, one of a kind (the old <c>unique</c>): poisons do half to it, and it leaves no artifact by chance.</summary>
    [Field(9)] public bool Boss { get; init; }

    /// <summary>Whether what is made for strong enemies works against it (Giantsbane Draught).</summary>
    public bool Elite => Boss || Empowered || Sparkling;

    /// <summary>What its fall is worth beside what its level gives and what it carries.</summary>
    [Field(10)] public Bounty Bounty { get; init; } = Bounty.Plain;

    /// <summary>The share of its maximum Mana it gets back as each of its turns starts (<c>turnStartManaPercent</c>).</summary>
    [Field(11)] public double TurnStartManaPercent { get; init; }

    /// <summary>It never acts and its artifacts do nothing: its turns only pass (a lich's phylactery).</summary>
    [Field(12)] public bool Inert { get; init; }

    /// <summary>How many turns of its own a summon stays; none: for the whole battle.</summary>
    [Field(13)] public int? StaysTurns { get; init; }

    /// <summary>It casts spells though its race can't (<see cref="Effects.SpellcastingDisabled"/>; the old <c>unlivingCaster</c>, a lich).</summary>
    [Field(14)] public bool CastsDespiteRace { get; init; }
}

/// <summary>Action Points a fighter will lose as its next turn starts, by what takes them, in the order they are taken; of what roots and what spells take only the larger counts.</summary>
[NotAPackKind]
[Record("battle.waiting-losses", 1)]
public sealed record WaitingLosses([property: Field(1)] double Roots = 0, [property: Field(2)] double Stagger = 0, [property: Field(3)] double Traps = 0,
    [property: Field(4)] double Spells = 0)
{
    public static WaitingLosses None { get; } = new();
}

/// <summary>Damage a fighter took: its element and the number of the fighter's own turn then.</summary>
[NotAPackKind]
[Record("battle.damage-taken", 1)]
public readonly record struct DamageTaken([property: Field(1)] string Element, [property: Field(2)] int Turn);

/// <summary>
/// One of those who fight (GM5 step A2; Docs/Game/Combat.md): its sheet, its side and what the battle has done to it. The
/// same for the hero, a companion, an enemy and a summon (GM2-P1): no rule asks which it is by anything but its side.
/// Its numbers in the battle are <see cref="Battle.ValuesOf"/>'s, never kept here.
/// </summary>
public sealed class Fighter(string id, string name, BattleSide side, ActorSheet sheet)
{
    /// <summary>Its id in the battle (<c>player</c>, <c>enemy-1</c> …), nobody else's.</summary>
    public string Id { get; } = id;

    /// <summary>What it is called: <see cref="PlainName"/>, with its <see cref="Number"/> if it has one ("Grey Wolf", "Grey Wolf 2").</summary>
    public string Name => Number is { } number ? $"{PlainName} {number}" : PlainName;

    /// <summary>Its name without a number, the same for all of a kind.</summary>
    public string PlainName { get; } = name;

    /// <summary>
    /// Its number among everybody of its name in the battle, from 1 in the order they came; none: it has the name alone, or is a hero or
    /// companion. The battle gives it (GM5-133), to one already there as a second comes: a name can change once, in the middle of a battle.
    /// </summary>
    public int? Number { get; internal set; }

    public BattleSide Side { get; } = side;
    public FighterTraits Traits { get; init; } = FighterTraits.None;

    /// <summary>The id of who called it into the battle; none: it came by itself.</summary>
    public string? SummonedBy { get; init; }

    /// <summary>The id of the file it is made from: the creature a summon was called as, or the enemy it is (a spell that only some cast asks for it: <see cref="Magic.Spell.Casters"/>).</summary>
    public string? CalledAs { get; init; }

    /// <summary>The id of the spell that called it; none: something else did, or nobody. A spell can only have so many of its own stand at once (<see cref="Magic.SpellPart.Summon.MostActive"/>).</summary>
    public string? CalledWith { get; init; }

    /// <summary>One of the hero's own: the hero or a companion, no summon.</summary>
    public bool IsHero => Side == BattleSide.Party && SummonedBy is null;

    /// <summary>The sheet as it is now, its HP and Mana the battle's too.</summary>
    public ActorSheet Sheet { get; set; } = sheet;

    /// <summary>
    /// The maximum of HP: the battle's fixed one, set once everybody stands (<see cref="Battle"/>), until then none; with it what lasts on the fighter and raises
    /// or lowers it for a while. What is set is the fixed one.
    /// </summary>
    public double? MaxHp { get => FixedMaxHp is { } hp ? MaxHpWith(hp, Timed.MaxHpPercent) : null; internal set => FixedMaxHp = value; }

    /// <summary>The battle's fixed maximum of HP, without what lasts on the fighter: a save keeps this one.</summary>
    internal double? FixedMaxHp { get; private set; }

    /// <summary>A fixed maximum of HP higher or lower by so many percent; nobody's falls below 1 by it.</summary>
    internal static double MaxHpWith(double hp, double percent) => percent == 0 ? hp : Math.Max(Math.Min(hp, 1), Magic.SpellNumbers.Down(hp * (1 + percent / 100)));

    /// <summary>The battle's fixed maximum of Mana.</summary>
    public double? MaxMana { get; internal set; }

    /// <summary>
    /// The Armor of its hide (<see cref="CombatRules.NaturalArmor"/>): an enemy's that came without armour and shield, 0 for
    /// everyone else. Set as the battle starts, so armour lost later grows no hide.
    /// </summary>
    public double NaturalArmor { get; internal set; }

    /// <summary>Its turn meter: the turn is its as it reaches 1000 (<see cref="TurnMeter"/>).</summary>
    public double Meter { get; set; }

    /// <summary>How many turns of its own have started, lost ones too: 0 before the first.</summary>
    public int Turns { get; set; }

    /// <summary>The number of the last turn it lost to a stun, 0 if none.</summary>
    public int LastLostTurn { get; set; }

    /// <summary>
    /// What lasts on it, in the order it came (<see cref="Battle.Put"/> adds to it by the rules). Always replaced as a
    /// whole, never changed.
    /// </summary>
    public IReadOnlyList<TimedEffect> Effects
    {
        get;
        set
        {
            field = value;
            _timed = null;
        }
    } = [];

    TimedTotals? _timed;

    /// <summary>What the timed effects on it add up to.</summary>
    public TimedTotals Timed => _timed ??= TimedTotals.Of(Effects);

    public Stance Stance => Timed.Stance;

    /// <summary>A barrier that lasts until it is used up: it soaks damage before HP does.</summary>
    public double Barrier { get; set; }

    /// <summary>Everything that soaks damage before HP does: <see cref="Barrier"/> and what is left of those that end.</summary>
    public double BarrierTotal => Barrier + Effects.Sum(timed => timed.Effect is BattleEffect.TimedBarrier barrier ? barrier.Amount : 0);

    /// <summary>Action Points its next turn starts without.</summary>
    public WaitingLosses Waiting { get; set; } = WaitingLosses.None;

    /// <summary>What its classes give and what the battle has made of it, set as the battle takes it in.</summary>
    public ClassState Classes { get; internal set; } = ClassState.None;

    /// <summary>What it keeps count of from one blow to the next.</summary>
    public FighterTally Tally { get; internal set; } = FighterTally.None;

    /// <summary>What it remembers of its own actions, one no player leads (<see cref="Mind"/>).</summary>
    public MindMemory Memory { get; set; } = MindMemory.None;

    /// <summary>The HP it has lost to damage in this battle.</summary>
    public double DamageSum { get; internal set; }

    /// <summary>The last damage it took, at most thirty, the latest last.</summary>
    public IReadOnlyList<DamageTaken> DamageHistory { get; internal set; } = [];

    /// <summary>Whether it stands: HP above 0.</summary>
    public bool Alive => Sheet.Hp > 0;

    /// <summary>Whether a stun that isn't over takes its next turn (or did take this one).</summary>
    public bool Stunned => Effects.Any(timed => timed.Effect.Of<BattleEffect.Stun>().Any() && timed.Ends > Turns);

    /// <summary>Whether an effect of a kind is on it.</summary>
    public bool Bears<T>() where T : BattleEffect => Effects.Any(timed => timed.Effect.Of<T>().Any());

    /// <summary>A copy that changes apart from this one (GM5-P6): every part of a fighter is a value, so copying the fields is enough.</summary>
    public Fighter Copy() => (Fighter)MemberwiseClone();
}
