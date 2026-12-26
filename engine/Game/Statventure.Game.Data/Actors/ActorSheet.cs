using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Data.Actors;

/// <summary>
/// The actor record (<c>actor.sheet</c>; Docs/Game/Hero.md, "The actor record and its calculations", GM2-P1): what an
/// actor has, the hero now, companions (GM11) and every enemy (GM9) later, with no field asking which it is. The old
/// game's character record held it in about 45 globals and evaluated any actor by swapping them (<c>withActor</c>);
/// here it is one immutable value, and its rules are functions of it (<see cref="ActorRules"/>, GM2-P2). A new sheet is
/// the old <c>defaultCharacter</c>'s new hero: no race, Level 1, 10 in each attribute, one class point, 5 gold, HP 31
/// and Mana 20 (the maxima of those attributes: ⌊(15 + 5 + 5) × 1.25⌋ = 31; Hero.md's "HP 30" was wrong, the old
/// game's own code says 31: Reference/old-game/new-hero.json). Later milestones add their parts (equipment GM3, spells GM7, class
/// levels GM8, Limitless GM15) as new versions: version 2 (GM3 step 12) adds the gear (<see cref="ActorGear"/>), version 3
/// (GM7 step A23) the spells (<see cref="KnownSpell"/>). Held in the save (<c>save.game</c> v2, GM2 step 6), never an entry
/// of its own (<see cref="NotAPackKindAttribute"/>).
/// </summary>
[NotAPackKind]
[Help("A character's sheet: race, level, EXP, points, attributes, bonuses, HP, Mana, purse, gear and spells.")]
[Record("actor.sheet", 3)]
public sealed record ActorSheet
{
    /// <summary>The race's id (its entry <c>data/races/&lt;id&gt;</c>), or null while none is chosen.</summary>
    [Field(1)] [Help("The race's id, or none while the hero hasn't chosen one (the old raceId).")]
    public string? Race { get; init; }

    [Field(2)] [Help("The level, from 1 to the cap: 100, 200 with Limitless (the old level).")]
    public int Level { get; init; } = 1;

    [Field(3)] [Help("The EXP gathered toward the next level (the old exp).")]
    public double Experience { get; init; }

    [Field(4)] [Help("The free points not spent yet: 5 each level (the old availablePoints).")]
    public int FreePoints { get; init; }

    [Field(5)] [Help("The class points not spent yet: one to start and one each level up to 100 (the old perkPoints).")]
    public int ClassPoints { get; init; } = 1;

    [Field(6)] [Help("The stored attributes, before the race's modifiers (the old stats).")]
    public AttributeSet Attributes { get; init; } = AttributeSet.All(10);

    [Field(7)] [Help("The free points spent on each attribute, which a respec gives back (the old manualAllocations).")]
    public AttributeSet SpentPoints { get; init; } = AttributeSet.All(0);

    [Field(8)] [Help("The permanent percentage bonuses (the old permanentBonuses and permanentDefenseBonuses).")]
    public ActorBonuses Bonuses { get; init; } = new();

    [Field(9)] [Help("The current HP (the old currentHp).")]
    public int Hp { get; init; } = 31;

    [Field(10)] [Help("The current Mana (the old currentMana).")]
    public int Mana { get; init; } = 20;

    [Field(11)] [Help("The purse (the old currencies).")]
    public Purse Purse { get; init; } = new() { Gold = 5 };

    /// <summary>
    /// The gear (GM3-P30, as built by step 12): the pack, the five slots and the favourites; none (a new hero's: nothing
    /// carried, worn or starred) is <see cref="ActorGear.Empty"/>'s meaning. Null by default, so a sheet without gear writes
    /// no key and the save's layout, which holds the new hero's sheet as its default, stays version 2's
    /// (Docs/Game/Arms.md, "How it works", step 12). Read it through <see cref="GearOrEmpty"/>.
    /// </summary>
    [Field(12)] [Help("The gear: the items carried, what is worn and the favourites (the old inventory, equipment and favoriteItems); none: nothing.")]
    public ActorGear? Gear { get; init; }

    /// <summary>The gear, or <see cref="ActorGear.Empty"/> when the sheet has none.</summary>
    public ActorGear GearOrEmpty => Gear ?? ActorGear.Empty;

    /// <summary>
    /// The spells it knows, in the order they were learned (GM7 step A23), each once. Null by default, as <see cref="Gear"/> is
    /// and for the same reason. One whose mod is gone stays here (GM7-P14); what can be shown or cast is what
    /// <see cref="SpellCatalogue.KnownBy"/> gives.
    /// </summary>
    [Field(13)] [Help("The spells known, in the order they were learned, each with its ranks (the old knownSpells, which had none); none: no spell.")]
    public IReadOnlyList<KnownSpell>? Spells { get; init; }

    /// <summary>The spells, or an empty list when the sheet has none.</summary>
    public IReadOnlyList<KnownSpell> SpellsOrEmpty => Spells ?? [];

    // Every field: a list equals another only when it is the same one, so the spells are compared one by one. A test finds a field left out.
    public bool Equals(ActorSheet? other) =>
        ReferenceEquals(this, other) || other is not null && (Race, Level, FreePoints, ClassPoints, Hp, Mana) == (other.Race, other.Level, other.FreePoints, other.ClassPoints, other.Hp, other.Mana)
            && Experience.Equals(other.Experience) && Attributes == other.Attributes && SpentPoints == other.SpentPoints && Bonuses == other.Bonuses
            && Purse == other.Purse && Gear == other.Gear && (Spells is null ? other.Spells is null : other.Spells is not null && Spells.SequenceEqual(other.Spells));

    public override int GetHashCode() => HashCode.Combine(Race, Level, Experience, Attributes, Hp, Purse, Gear, Spells?.Count);

    /// <summary>Version 1 (GM2 step 2): the sheet without the gear.</summary>
    [Record("actor.sheet", 1)]
    public sealed record V1
    {
        [Field(1)] public string? Race { get; init; }
        [Field(2)] public int Level { get; init; } = 1;
        [Field(3)] public double Experience { get; init; }
        [Field(4)] public int FreePoints { get; init; }
        [Field(5)] public int ClassPoints { get; init; } = 1;
        [Field(6)] public AttributeSet Attributes { get; init; } = AttributeSet.All(10);
        [Field(7)] public AttributeSet SpentPoints { get; init; } = AttributeSet.All(0);
        [Field(8)] public ActorBonuses Bonuses { get; init; } = new();
        [Field(9)] public int Hp { get; init; } = 31;
        [Field(10)] public int Mana { get; init; } = 20;
        [Field(11)] public Purse Purse { get; init; } = new() { Gold = 5 };

        /// <summary>Every field kept; no gear (a GM2 hero carries and wears nothing).</summary>
        public V2 Upgrade() => new()
        {
            Race = Race, Level = Level, Experience = Experience, FreePoints = FreePoints, ClassPoints = ClassPoints, Attributes = Attributes,
            SpentPoints = SpentPoints, Bonuses = Bonuses, Hp = Hp, Mana = Mana, Purse = Purse,
        };
    }

    /// <summary>Version 2 (GM3 step 12): the sheet without the spells.</summary>
    [Record("actor.sheet", 2)]
    public sealed record V2
    {
        [Field(1)] public string? Race { get; init; }
        [Field(2)] public int Level { get; init; } = 1;
        [Field(3)] public double Experience { get; init; }
        [Field(4)] public int FreePoints { get; init; }
        [Field(5)] public int ClassPoints { get; init; } = 1;
        [Field(6)] public AttributeSet Attributes { get; init; } = AttributeSet.All(10);
        [Field(7)] public AttributeSet SpentPoints { get; init; } = AttributeSet.All(0);
        [Field(8)] public ActorBonuses Bonuses { get; init; } = new();
        [Field(9)] public int Hp { get; init; } = 31;
        [Field(10)] public int Mana { get; init; } = 20;
        [Field(11)] public Purse Purse { get; init; } = new() { Gold = 5 };
        [Field(12)] public ActorGear? Gear { get; init; }

        /// <summary>Every field kept; no spells (nobody could learn one before).</summary>
        public ActorSheet Upgrade() => new()
        {
            Race = Race, Level = Level, Experience = Experience, FreePoints = FreePoints, ClassPoints = ClassPoints, Attributes = Attributes,
            SpentPoints = SpentPoints, Bonuses = Bonuses, Hp = Hp, Mana = Mana, Purse = Purse, Gear = Gear,
        };
    }
}
