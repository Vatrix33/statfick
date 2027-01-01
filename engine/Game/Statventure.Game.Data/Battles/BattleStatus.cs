using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// A status of one of the twelve elements (record <c>battle.status</c>, the kind at <c>data/battle/statuses</c>; GM5 step A6,
/// GM5-P11; Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md): what it does to whoever bears it. How likely it is, for how
/// many turns and how large what it takes or heals each turn, the spell that puts it on says (SP32; <see cref="StatusChance"/>).
/// The entry's name is its id. What each kind of thing it can do means is code (Battle.Statuses.cs).
/// </summary>
[Kind("Status", Folder)]
[Help("A status an element's spells put on somebody in battle. How likely it is and how many turns it lasts, each spell says.")]
[Record("battle.status", 1)]
public sealed record BattleStatus
{
    /// <summary>The statuses' folder.</summary>
    public const string Folder = "data/battle/statuses";

    /// <summary><see cref="EachTurn"/>: the spell hands nothing in.</summary>
    public const string Nothing = "nothing";
    /// <summary><see cref="EachTurn"/>: a share of the hit is lost again.</summary>
    public const string Damage = "damage";
    /// <summary><see cref="EachTurn"/>: a share of the healing comes again.</summary>
    public const string Healing = "healing";

    [Field(1)] [Help("Its name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("Its element: whoever resists it by 100 % or more can't have the status unless it does good, and what it takes is damage of this element.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string Element { get; init; } = "basic";
    [Field(3)] [Help("It does its bearer good: it is put on allies, no resistance and no immunity to harm keeps it off and no cure takes it away.")] public bool Helps { get; init; }
    [Field(4)] [Help("How many stacks of it one can have; each does all that is said here once more, and a new one starts its turns again.")] public int MostStacks { get; init; } = 1;
    [Field(5)] [Help("What each stack changes while it lasts, in percent.")] public IReadOnlyList<Effect> Effects { get; init; } = [];
    [Field(6)] [Help("What a spell hands in for each of the bearer's turns' starts: nothing, a share of its hit lost again (damage) or a share of its healing (healing). Of two the larger stays.")]
    [Choices(Nothing, Damage, Healing)]
    public string EachTurn { get; init; } = Nothing;
    [Field(7)] [Help("The share of its maximum HP the bearer loses at the start of each of its turns.")] [Unit("%")] public double MaxHpLossPercent { get; init; }
    [Field(8)] [Help("How much of the HP lost to it heals the one who put it on.")] [Unit("%")] public double CasterHealPercent { get; init; }
    [Field(9)] [Help("The Action Points the bearer's next turn starts without; with that the status is over, and nothing else ends it but a cure.")] [Unit("AP")] public double ActionPoints { get; init; }
    [Field(10)] [Help("The bearer is stunned while it lasts.")] public bool Stuns { get; init; }
    [Field(11)] [Help("The bearer can't try to flee.")] public bool HoldsFast { get; init; }
    [Field(12)] [Help("How many turns it lasts, unless a spell says how many (not set: the spell always says it).")] [Unit("turns")] public int? FixedTurns { get; init; }
    [Field(13)] [Help("What it turns into at its last stack (not set: nothing). It isn't put on one who has that.")] [References(typeof(BattleStatus))] public string? Becomes { get; init; }
    [Field(14)] [Help("What can't be put on the bearer for a while once this has run its time (not set: nothing).")] public BattleStatusRespite? Respite { get; init; }
    [Field(15)] [Help("Where it comes among the statuses: lower first, the same number by id. The game's are 10, 20, … in the elements' order.")] public int Order { get; init; }

    /// <summary>
    /// The kinds of effect a stack can hold: those that only change a number while they last. What acts by itself (a poison, a
    /// barrier, an immunity) is a status's own to say above, or none's.
    /// </summary>
    public static IReadOnlySet<Type> Kinds { get; } = new HashSet<Type>
    {
        typeof(StatPercent), typeof(AllStatsPercent), typeof(StatPermanentPercent), typeof(DefensePercent), typeof(DefensePermanentPercent),
        typeof(WeaponHitPercent), typeof(CritChancePercent), typeof(CritDamagePercent), typeof(ArmorPiercePercent), typeof(OutgoingAttackDamagePercent),
        typeof(EliteDamagePercent), typeof(IncomingWeaponDamagePercent), typeof(IncomingSpellDamagePercent), typeof(IncomingSpellMissChance),
        typeof(IncomingRaceDamagePercent), typeof(ElementResistancePercent), typeof(SpellPowerPercent), typeof(SpellCostPercent), typeof(HealingReceivedPercent),
    };

    /// <summary>A name, stacks, numbers that are some, effects that only change numbers, and no stacks of what is handed in.</summary>
    [Check]
    static void Usable(BattleStatus status, CheckContext check)
    {
        void At(string field, string message) => check.Report(RecordPath.Root.Field(field), message);
        if (JsValues.Trim(status.Name).Length == 0)
            At("name", "the status has no name");
        if (status.MostStacks < 1)
            At("mostStacks", "one has 1 stack of it or more");
        if (status is { MostStacks: > 1, EachTurn: not Nothing })
            At("mostStacks", "what a spell hands in doesn't stack: the larger stays");
        if (status.FixedTurns < 1)
            At("fixedTurns", "it lasts 1 turn or more");
        foreach (var (percent, field) in new[] { (status.MaxHpLossPercent, "maxHpLossPercent"), (status.CasterHealPercent, "casterHealPercent"), (status.ActionPoints, "actionPoints") })
            if (!(double.IsFinite(percent) && percent >= 0))
                At(field, $"the {field} is 0 or more, not {JsValues.ToJsString(percent)}");
        // A lost turn doesn't pay the Action Points, and only that would end it.
        if (status is { Stuns: true, ActionPoints: > 0 })
            At("stuns", "whoever it stuns has no turn that starts without its Action Points, so it would never end: one or the other");
        for (var i = 0; i < status.Effects.Count; i++)
        {
            var at = RecordPath.Root.Field("effects").Index(i);
            if (AppliedEffect.Values(status.Effects[i], at, check) is not null && !Kinds.Contains(status.Effects[i].GetType()))
                check.Report(at, $"{status.Effects[i].Type} does more than change a number: a stack can't hold it");
        }
    }
}

/// <summary>
/// What a status leaves its bearer when it has run its time (record <c>battle.status.respite</c>, a part of
/// <see cref="BattleStatus"/>): some statuses can't be put on it for a while (a Frozen one, thawed, can't be Chilled). One
/// ended before its time leaves none.
/// </summary>
[Record("battle.status.respite", 1)]
[Help("What can't be put on somebody for a while once a status has run its time.")]
public sealed record BattleStatusRespite
{
    [Field(1)] [Help("What the respite is called, as an effect on the bearer.")] public string Name { get; init; } = "";
    [Field(2)] [Help("The statuses that can't be put on the bearer.")] [References(typeof(BattleStatus))] public IReadOnlyList<string> Statuses { get; init; } = [];
    [Field(3)] [Help("For how many of the bearer's turns; one it loses doesn't count.")] [Unit("turns")] public int Turns { get; init; } = 1;

    /// <summary>A name, a status at least, for 1 turn or more.</summary>
    [Check]
    static void Usable(BattleStatusRespite respite, CheckContext check)
    {
        if (JsValues.Trim(respite.Name).Length == 0)
            check.Report(RecordPath.Root.Field("name"), "the respite has no name");
        if (respite.Statuses.Count == 0)
            check.Report(RecordPath.Root.Field("statuses"), "a respite is from a status at least");
        if (respite.Turns < 1)
            check.Report(RecordPath.Root.Field("turns"), "it lasts 1 turn or more");
    }
}
