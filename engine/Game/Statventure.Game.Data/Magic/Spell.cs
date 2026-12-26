using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// A spell (record <c>spell</c>, the kind at <c>data/spells</c>; GM7 step A3; Docs/Game/Magic.md, "How it works", step A3), by its id
/// (<c>fire-bolt-fire-damage</c>: the old game's, and the new ones like them). What it costs, whom its caster picks, how strong it is,
/// and its parts in the order they happen (<see cref="SpellPart"/>). Its text has places for the numbers (<see cref="SpellPlaces"/>), so
/// that book, tower and circle say what the caster would really do. The checks refuse what would leave a spell that can't be cast or
/// that promises what it doesn't do.
/// </summary>
[Kind("Spell", Folder)]
[Help("A spell: what it costs, whom it is for, how strong it is and what it does, part by part.")]
[Record("spell", 1)]
public sealed record Spell
{
    /// <summary>The spells' folder.</summary>
    public const string Folder = "data/spells";

    /// <summary><see cref="Kind"/>.</summary>
    public const string Damage = "damage", Support = "support", Summon = "summon";

    /// <summary><see cref="Target"/>: nobody is picked (it is for all of a side, or for the caster).</summary>
    public const string Nobody = "nobody";
    /// <summary>An enemy.</summary>
    public const string Enemy = "enemy";
    /// <summary>A living ally or the caster.</summary>
    public const string Ally = "ally";
    /// <summary>A living ally but not the caster.</summary>
    public const string OtherAlly = "other-ally";
    /// <summary>A fallen ally.</summary>
    public const string FallenAlly = "fallen-ally";
    /// <summary>A living or a fallen ally, or the caster (Phoenix Renewal does another thing for each).</summary>
    public const string AnyAlly = "any-ally";
    /// <summary>An enemy, a living ally or the caster (Dispel Magic does another thing for each).</summary>
    public const string EnemyOrAlly = "enemy-or-ally";

    [Field(1)] [Help("Its name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("Its element: its damage is of it, reactions follow it, and what makes an element's spells stronger or cheaper counts for it.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string Element { get; init; } = "basic";
    [Field(3)] [Help("Its tier. A Magic Tower teaches those its wizards know, from the hero's level on that a tier asks.")] [Limits(1, 100)] public int Tier { get; init; } = 1;
    [Field(4)] [Help("What sort of spell it is: damage, support or summon. Its symbol, the filters, and what a caster's stone or ink strengthens go by it.")]
    [Choices(Damage, Support, Summon)]
    public string Kind { get; init; } = Damage;
    [Field(5)] [Help("Whom the caster picks: nobody (nobody), an enemy (enemy), a living ally or itself (ally), an ally but not itself (other-ally), a fallen ally (fallen-ally), any of these three (any-ally), an enemy, an ally or itself (enemy-or-ally).")]
    [Choices(Nobody, Enemy, Ally, OtherAlly, FallenAlly, AnyAlly, EnemyOrAlly)]
    public string Target { get; init; } = Enemy;
    [Field(6)] [Help("The Action Points it costs.")] [Unit("AP")] [Limits(1, 100)] public int ActionPoints { get; init; } = 3;
    [Field(7)] [Help("The Mana it costs.")] [Unit("Mana")] [Limits(0, 1_000_000)] public int Mana { get; init; }
    [Field(8)] [Help("The share of its maximum HP the caster pays for it as well (not set: none).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? HpPercent { get; init; }
    [Field(9)] [Help("How much dearer in Mana it gets with each cast of it in a row (not set: it doesn't).")] [Unit("%")] [Limits(0, 1000, MinExclusive = true)] public double? RepeatManaPercent { get; init; }
    [Field(10)] [Help("How many fallen enemies it uses up; without them it can't be cast (not set: none). One that summons out of the fallen says so in that part instead.")] [Limits(1, 100)] public int? UsesFallen { get; init; }
    [Field(11)] [Help("What learning it costs at a tower.")] [Unit("silver")] [Limits(0, 1_000_000_000)] public int PriceSilver { get; init; }
    [Field(12)] [Help("Its power, [X] in its text: a base and a part of two attributes of its caster (not set: it has none, and no part can ask for a share of it).")] public SkillPower? Power { get; init; }
    [Field(13)] [Help("What it does, in this order.")] public IReadOnlyList<SpellPart> Parts { get; init; } = [];
    [Field(14)] [Help("What it does instead in each season of the battle, for a caster who turns the seasons (not set: always the same).")] public IReadOnlyList<SpellSeason>? Seasons { get; init; }
    [Field(15)] [Help("A Dragonbreath: what a Dragonkin's breath does counts for it. The part that weakens says so (weakening).")] public bool Dragonbreath { get; init; }
    [Field(16)] [Help("What the Augmentation Circle offers for it: power, penetration, strength, duration, chance, mana, and for a summon vitality, might, speed.")]
    [Choices(AugmentPower, AugmentPenetration, AugmentStrength, AugmentDuration, AugmentChance, AugmentMana, AugmentVitality, AugmentMight, AugmentSpeed)]
    public IReadOnlyList<string> Augments { get; init; } = [];
    [Field(17)] [Help("Its text. {power} is its own power, and only that (how much stronger the next spell gets, a powerPercent, is {1.power}, with the number of the part); {turns}, {chance}, {share} … the number of the first part that has one, {2.turns} the second part's, {2.1.turns} that of the first part inside the second, {autumn.turns} a season's.")]
    public string Description { get; init; } = "";
    [Field(18)] [Help("The only ones who can cast it: enemies, by id (not set: everybody who knows it).")] public IReadOnlyList<string>? Casters { get; init; }
    [Field(19)] [Help("The Magic Towers teach it.")] public bool InShops { get; init; } = true;
    [Field(20)] [Help("The catalogue shows it.")] public bool InCatalogue { get; init; } = true;
    [Field(21)] [Help("Where it comes among the spells: lower first, the same number by id. The game's are 10, 20, … in the old order, with room for the new ones.")] public int Order { get; init; }

    /// <summary>The nine things a spell can offer the Augmentation Circle (SP14).</summary>
    public const string AugmentPower = "power", AugmentPenetration = "penetration", AugmentStrength = "strength", AugmentDuration = "duration", AugmentChance = "chance",
        AugmentMana = "mana", AugmentVitality = "vitality", AugmentMight = "might", AugmentSpeed = "speed";

    /// <summary>Those nine in the order of the approved list (Spell-Augmentation.md, 5).</summary>
    public static IReadOnlyList<string> AllAugments { get; } =
        [AugmentPower, AugmentPenetration, AugmentStrength, AugmentDuration, AugmentChance, AugmentMana, AugmentVitality, AugmentMight, AugmentSpeed];

    /// <summary>Every list of parts it has, with where it lies: its own, or each season's.</summary>
    internal IEnumerable<(RecordPath At, IReadOnlyList<SpellPart> Parts)> PartLists =>
        [(RecordPath.Root.Field("parts"), Parts), .. (Seasons ?? []).Select((season, i) => (RecordPath.Root.Field("seasons").Index(i).Field("parts"), season.Parts))];

    /// <summary>A name, something it does, and every part one that this spell can do.</summary>
    [Check]
    static void Usable(Spell spell, CheckContext check)
    {
        if (JsValues.Trim(spell.Name).Length == 0)
            check.Report(RecordPath.Root.Field("name"), "the spell has no name");
        if (spell.Power is { } power)
        {
            var at = RecordPath.Root.Field("power");
            foreach (var (attribute, field) in new[] { (power.Primary, "primary"), (power.Secondary, "secondary") })
                if (attribute.Length > 0 && !AttributeKeys.All.Contains(attribute))
                    check.Report(at.Field(field), $"\"{attribute}\" isn't an attribute: {string.Join(", ", AttributeKeys.All)}");
        }
        if (spell.PartLists.All(list => list.Parts.Count == 0))
            check.Report(RecordPath.Root.Field("parts"), "it does nothing: give it a part");
        if (spell.Seasons is { } seasons)
        {
            if (spell.Parts.Count > 0)
                check.Report(RecordPath.Root.Field("parts"), "its seasons say what it does: these parts would never happen");
            foreach (var season in SpellSeason.All)
                if (seasons.Count(one => one.Season == season) is var times and not 1)
                    check.Report(RecordPath.Root.Field("seasons"), times == 0 ? $"what does it do in {season}?" : $"{season} is there {times} times");
        }
        foreach (var (at, problem) in SpellRules.Problems(spell))
            check.Report(at, problem);
        foreach (var place in SpellPlaces.In(spell.Description).Distinct())
            if (SpellPlaces.Problem(spell, place) is { } problem)
                check.Report(RecordPath.Root.Field("description"), problem);
        SpellRules.AgainstTheData(spell, check);
    }
}

/// <summary>What a spell does in one season of a battle (record <c>spell.season</c>, a part of <see cref="Spell"/>; Juila's Wheel of the Year).</summary>
[Record("spell.season", 1)]
[Help("What a spell does in one season of the battle.")]
public sealed record SpellSeason
{
    public const string Spring = "spring", Summer = "summer", Autumn = "autumn", Winter = "winter";

    /// <summary>The four, in their order.</summary>
    public static IReadOnlyList<string> All { get; } = [Spring, Summer, Autumn, Winter];

    [Field(1)] [Help("The season.")] [Choices(Spring, Summer, Autumn, Winter)] public string Season { get; init; } = Spring;
    [Field(2)] [Help("What the spell is called then, beside its name.")] public string Name { get; init; } = "";
    [Field(3)] [Help("What it does then, in this order.")] public IReadOnlyList<SpellPart> Parts { get; init; } = [];

    /// <summary>A name, and something it does.</summary>
    [Check]
    static void Usable(SpellSeason season, CheckContext check)
    {
        if (JsValues.Trim(season.Name).Length == 0)
            check.Report(RecordPath.Root.Field("name"), "the season's spell has no name");
        if (season.Parts.Count == 0)
            check.Report(RecordPath.Root.Field("parts"), "it does nothing: give it a part");
    }
}
