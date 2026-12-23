using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// A reaction of two elements (record <c>battle.reaction</c>, the kind at <c>data/battle/reactions</c>; GM5 step A6, GM5-P11;
/// Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md): what a spell of one element sets off on whoever it hits while they bear
/// a status of another. The entry's name is its id. What each kind of thing it can do means, and in which order, is code
/// (Battle.Reactions.cs).
/// </summary>
[Kind("Reaction", Folder)]
[Help("What a spell of an element sets off when it hits somebody who bears a status it reacts with.")]
[Record("battle.reaction", 1)]
public sealed record BattleReaction
{
    /// <summary>The reactions' folder.</summary>
    public const string Folder = "data/battle/reactions";

    /// <summary><see cref="DamagePer"/>: once, however many of the statuses are there.</summary>
    public const string Hit = "hit";
    /// <summary><see cref="DamagePer"/>: for each different status.</summary>
    public const string Status = "status";
    /// <summary><see cref="DamagePer"/>: for each stack of them.</summary>
    public const string Stack = "stack";

    [Field(1)] [Help("Its name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("The element of the spells that set it off.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string Element { get; init; } = "basic";
    [Field(3)] [Help("The statuses it reacts with: one of them on the target is enough (none named: any status).")] [References(typeof(BattleStatus))]
    public IReadOnlyList<string> Statuses { get; init; } = [];
    [Field(4)] [Help("What the hit does more.")] [Unit("%")] public double DamagePercent { get; init; }
    [Field(5)] [Help("Whether that counts once for the hit, for each different status it reacts with, or for each stack of them.")] [Choices(Hit, Status, Stack)]
    public string DamagePer { get; init; } = Hit;
    [Field(6)] [Help("The most the hit does more (not set: no limit).")] [Unit("%")] public double? MostDamagePercent { get; init; }
    [Field(7)] [Help("The statuses it reacts with end.")] public bool Ends { get; init; }
    [Field(8)] [Help("Any spell of the element, also one that heals or helps, ends them on somebody of its caster's side.")] public bool EndsOnAllies { get; init; }
    [Field(9)] [Help("The Action Points the target's next turn starts without.")] [Unit("AP")] public double ActionPoints { get; init; }
    [Field(10)] [Help("What it leaves on the target for the turns below, under the reaction's name.")] public IReadOnlyList<Effect> Effects { get; init; } = [];
    [Field(11)] [Help("How many turns that lasts, and a certain status whose turns the spell doesn't say.")] [Unit("turns")] public int Turns { get; init; } = 1;
    [Field(12)] [Help("A status the target gets for certain, whatever the spell's chance, for the spell's turns (not set: none).")] [References(typeof(BattleStatus))]
    public string? Certain { get; init; }
    [Field(13)] [Help("A status of the spell's own that gets more stacks: the reaction comes about only when that one takes hold, after the hit (not set: none).")] [References(typeof(BattleStatus))]
    public string? Feeds { get; init; }
    [Field(14)] [Help("How many stacks more.")] public int MoreStacks { get; init; }
    [Field(15)] [Help("The statuses spread to every other enemy, as strong and with the turns left.")] public bool Spreads { get; init; }
    [Field(16)] [Help("Every other enemy with one of the statuses is struck for this share of the damage.")] [Unit("%")] public double OthersPercent { get; init; }
    [Field(17)] [Help("A status everybody struck gets for certain, the target too (not set: none).")] [References(typeof(BattleStatus))] public string? StruckGet { get; init; }
    [Field(18)] [Help("What the statuses would still take in the turns they have left is dealt at once; nobody is healed by it as they are turn by turn.")] public bool DealsRest { get; init; }
    [Field(19)] [Help("How much of the damage dealt heals the caster.")] [Unit("%")] public double CasterHealPercent { get; init; }
    [Field(20)] [Help("Where it comes among the reactions: lower first, the same number by id. The game's are 10, 20, … in the elements' order.")] public int Order { get; init; }

    /// <summary>A name, numbers that are some, effects that last, and stacks where a status is fed and only there.</summary>
    [Check]
    static void Usable(BattleReaction reaction, CheckContext check)
    {
        void At(string field, string message) => check.Report(RecordPath.Root.Field(field), message);
        if (JsValues.Trim(reaction.Name).Length == 0)
            At("name", "the reaction has no name");
        foreach (var (amount, field) in new[]
        {
            (reaction.DamagePercent, "damagePercent"), (reaction.MostDamagePercent ?? 0, "mostDamagePercent"), (reaction.ActionPoints, "actionPoints"),
            (reaction.OthersPercent, "othersPercent"), (reaction.CasterHealPercent, "casterHealPercent"),
        })
            if (!(double.IsFinite(amount) && amount >= 0))
                At(field, $"the {field} is 0 or more, not {JsValues.ToJsString(amount)}");
        if (reaction.Turns < 1)
            At("turns", "it lasts 1 turn or more");
        if ((reaction.Feeds is not null) != (reaction.MoreStacks > 0))
            At("moreStacks", "a status that is fed gets 1 stack more at least, and no other does");
        if (reaction is { Feeds: not null, DamagePercent: not 0 })
            At("damagePercent", "a reaction that feeds a status comes after the hit: it makes that no larger");
        for (var i = 0; i < reaction.Effects.Count; i++)
        {
            var at = RecordPath.Root.Field("effects").Index(i);
            if (AppliedEffect.Values(reaction.Effects[i], at, check) is false)
                check.Report(at, $"{reaction.Effects[i].Type} acts at once: what a reaction leaves lasts for turns");
        }
    }
}
