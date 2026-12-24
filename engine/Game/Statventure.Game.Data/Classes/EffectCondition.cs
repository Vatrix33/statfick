using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Classes;

/// <summary>
/// When something of a class counts (record <c>class.condition</c>; GM5 step A8): everything it names must hold, and what it doesn't name
/// doesn't matter. It is always asked of the one whose class it is, whoever the effect reaches. The old game had one kind of
/// effect for each such case (<c>conditional-…</c> with its <c>condition</c>, <c>fencer-…</c>, <c>artifact-count-…</c>,
/// <c>daylight-…</c>, <c>journey-…</c>, <c>quest-defense-…</c>, <c>stance-…</c>; app.js 936–968).
/// </summary>
[Record("class.condition", 1)]
[Help("When something counts: everything set here must hold for the one whose class it is.")]
public sealed record EffectCondition
{
    /// <summary>A stance (<see cref="Stance"/>): Guard, Evade, or either of them.</summary>
    public const string Guard = "guard", Evade = "evade", AnyStance = "any";

    /// <summary>What the world has to say (<see cref="World"/>); a battle asks for it (<see cref="Battles.BattleRules.World"/>).</summary>
    public const string River = "river", Forest = "forest", TravelQuest = "travel-quest", Journey = "journey", Day = "day", Night = "night";

    [Field(1)] [Help("Armour of one of these types is worn: heavy, medium, light, clothing or shield (none: whatever is worn).")] public IReadOnlyList<string> ArmorTypes { get; init; } = [];
    [Field(2)] [Help("No armour of these types is worn.")] public IReadOnlyList<string> NotArmorTypes { get; init; } = [];
    [Field(3)] [Help(EffectHelp.WeaponType)] public string WeaponType { get; init; } = "";
    [Field(4)] [Help("Fights with one sword or rapier in one hand and nothing in the other.")] public bool Fencer { get; init; }
    [Field(5)] [Help("An enemy of one of these races stands: " + "races by id (none: whoever it is).")] public IReadOnlyList<string> EnemyRaces { get; init; } = [];
    [Field(6)] [Help("At least so many enemies stand (0: any number).")] public int EnemiesAtLeast { get; init; }
    [Field(7)] [Help("At most so many enemies can fight it (0: any number); a duel leaves one.")] public int EnemiesAtMost { get; init; }
    [Field(8)] [Help("No ally stands beside it but what was summoned.")] public bool Alone { get; init; }
    [Field(9)] [Help("Its HP are below this share of the maximum (0: whatever they are).")] [Unit("%")] public double HpBelowPercent { get; init; }
    [Field(10)] [Help("It guards, evades, or either (empty: whatever it does).")] [Choices("", Guard, Evade, AnyStance)] public string Stance { get; init; } = "";
    [Field(11)] [Help("At least so many artifacts are worn (0: any number).")] public int ArtifactsAtLeast { get; init; }
    [Field(12)] [Help("Where and when: by a river, in a forest, on a travelling quest of the Guild, on a long journey without rest, by day (6 to 18 o'clock) or by night (empty: anywhere, anytime).")]
    [Choices("", River, Forest, TravelQuest, Journey, Day, Night)] public string World { get; init; } = "";

    /// <summary>Whether it asks what is held.</summary>
    internal bool AsksForWeapon => WeaponType.Length > 0 || Fencer;

    /// <summary>Whether it asks whom the bearer can fight.</summary>
    internal bool AsksForOpponents => EnemiesAtMost > 0;
}
