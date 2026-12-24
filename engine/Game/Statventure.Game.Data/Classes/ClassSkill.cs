using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Classes;

/// <summary>
/// Something a class can do in a battle (record <c>class.skill</c>; GM5 step A8; the old skills, combat.js 368–395 and 4572–4805): what it
/// costs, how often, on whom, and what it does. It runs for some turns, for some attacks, for the battle if it has effects that
/// stand and no end, or not at all: then it only does what its triggers say as it is used. Spells it runs for are GM7's.
/// </summary>
[Record("class.skill", 2)]
[Help("Something a class can do in a battle.")]
public sealed record ClassSkill
{
    /// <summary>An enemy, whom the user picks.</summary>
    public const string Enemy = "enemy";
    /// <summary>An ally, whom the user picks: not itself.</summary>
    public const string Ally = "ally";

    [Field(1)] [Help("Its id: the class's and its own (monk:stunning-strike).")] public string Id { get; init; } = "";
    [Field(2)] [Help("The name a player sees.")] public string Name { get; init; } = "";
    [Field(3)] [Help("The class it is of, by its id.")] public string ClassId { get; init; } = "";
    [Field(4)] [Help("Whom the user picks: an enemy, an ally, or nobody (empty).")] [Choices("", Enemy, Ally)] public string Target { get; init; } = "";
    [Field(5)] [Help("requiredTargetRaceIds: the one picked is of one of these races, by id (none: whoever it is).")] public IReadOnlyList<string> TargetRaces { get; init; } = [];
    [Field(6)] [Help("When it can be used (not set: always).")] public EffectCondition? While { get; init; }

    [Field(7)] [Help("What it costs.")] [Unit("AP")] public double ActionPoints { get; init; }
    [Field(8)] [Help("manaCostMaxPercent: the share of maximum Mana it costs.")] [Unit("%")] public double ManaPercent { get; init; }
    [Field(9)] [Help("hpCostPercent: the share of maximum HP it costs. The last HP is never paid; with only that left it can't be used.")] [Unit("%")] public double HpPercent { get; init; }
    [Field(10)] [Help("The Ki it costs.")] public int Ki { get; init; }
    [Field(11)] [Help("moneyCostSilver: the money it costs, in silver.")] public double Silver { get; init; }
    [Field(12)] [Help("An item it uses up, by its id (empty: none).")] public string Item { get; init; } = "";
    [Field(13)] [Help("minimumResource: the Blood Supplies its user must have (they aren't paid by this).")] public int BloodSupplies { get; init; }

    [Field(14)] [Help("How often in one battle (0: as often as it can be paid).")] public int UsesPerBattle { get; init; }
    [Field(15)] [Help("cooldownDays: how many days must pass until it can be used again (0: none; 1: once a day).")] [Unit("days")] public int RestDays { get; init; }
    [Field(16)] [Help("Once in each of the user's turns.")] public bool OncePerTurn { get; init; }
    [Field(17)] [Help("A die with so many sides is rolled and only its highest number works; otherwise the skill stays ready (0: no die).")] public int DieSides { get; init; }

    [Field(18)] [Help("How many of the user's turns it runs (0: turns don't end it).")] [Unit("turns")] public int Turns { get; init; }
    [Field(19)] [Help("The attribute that makes it run longer (empty: none).")] public string TurnsAttribute { get; init; } = "";
    [Field(20)] [Help("How many points of it add a turn.")] public double PointsPerTurn { get; init; } = 1;
    [Field(21)] [Help("For how many attacks it runs (0: attacks don't end it).")] [Unit("attacks")] public int Attacks { get; init; }
    [Field(22)] [Help("Only attacks with weapons of this type count for that, and only their hits do what it does with a hit: melee, ranged, bow, one-handed, one-handed-or-bow, unarmed or natural (empty: every weapon).")] public string WeaponType { get; init; } = "";

    [Field(23)] [Help("What stands while it runs.")] public IReadOnlyList<StandingEffect> Effects { get; init; } = [];
    [Field(24)] [Help("What it does as it is used, and when something happens while it runs.")] public IReadOnlyList<ClassTrigger> Triggers { get; init; } = [];

    /// <summary>What it has put on others ends as its user falls (World Saver's shield, GM5-61). What is on the user itself is out of the battle with it.</summary>
    [Field(25)] [Help("What it has put on others ends as its user falls (not set: it lasts its time all the same).")] public bool EndsWithUser { get; init; }

    /// <summary>Whether it runs at all once it is used: for turns, for attacks, or as long as something of it stands.</summary>
    public bool Runs => Turns > 0 || Attacks > 0 || Effects.Count > 0 || Triggers.Any(trigger => trigger.When != ClassTrigger.Use);

    internal IEnumerable<ClassTrigger> On(string moment) => Triggers.Where(trigger => trigger.When == moment);

    /// <summary>Whoever is asked for is there to be picked, and every moment can come.</summary>
    [Check]
    static void Usable(ClassSkill skill, CheckContext check)
    {
        for (var i = 0; i < skill.Triggers.Count; i++)
        {
            var (trigger, at) = (skill.Triggers[i], RecordPath.Root.Field("triggers").Index(i));
            var refused = trigger.When switch
            {
                ClassTrigger.BattleStart => "no skill has been used as the battle begins: it is a passive's",
                ClassTrigger.AfterAttack when skill.Attacks == 0 => "it runs for no attacks, so none it ran for is ever over",
                ClassTrigger.End when !skill.Runs => "it runs for nothing, so it never ends",
                _ => null,
            };
            if (refused is not null)
                check.Report(at.Field("when"), refused);
            if (trigger.When != ClassTrigger.Use)
                continue;
            for (var j = 0; j < trigger.Effects.Count; j++)
                if (trigger.Effects[j].Recipient == AppliedEffect.Target && skill.Target != Enemy || trigger.Effects[j].Recipient == AppliedEffect.FriendlyTarget && skill.Target != Ally)
                    check.Report(at.Field("effects").Index(j).Field("recipient"), "nobody of that side is picked: the skill's target says whom the user picks");
        }
        if (skill.TargetRaces.Count > 0 && skill.Target.Length == 0)
            check.Report(RecordPath.Root.Field("targetRaces"), "nobody is picked: the skill's target says whom the user picks");
    }

    /// <summary>Version 1 (GM5 step A8): what it put on others outlasts its user.</summary>
    [Record("class.skill", 1)]
    public sealed record V1
    {
        [Field(1)] public string Id { get; init; } = "";
        [Field(2)] public string Name { get; init; } = "";
        [Field(3)] public string ClassId { get; init; } = "";
        [Field(4)] public string Target { get; init; } = "";
        [Field(5)] public IReadOnlyList<string> TargetRaces { get; init; } = [];
        [Field(6)] public EffectCondition? While { get; init; }
        [Field(7)] public double ActionPoints { get; init; }
        [Field(8)] public double ManaPercent { get; init; }
        [Field(9)] public double HpPercent { get; init; }
        [Field(10)] public int Ki { get; init; }
        [Field(11)] public double Silver { get; init; }
        [Field(12)] public string Item { get; init; } = "";
        [Field(13)] public int BloodSupplies { get; init; }
        [Field(14)] public int UsesPerBattle { get; init; }
        [Field(15)] public int RestDays { get; init; }
        [Field(16)] public bool OncePerTurn { get; init; }
        [Field(17)] public int DieSides { get; init; }
        [Field(18)] public int Turns { get; init; }
        [Field(19)] public string TurnsAttribute { get; init; } = "";
        [Field(20)] public double PointsPerTurn { get; init; } = 1;
        [Field(21)] public int Attacks { get; init; }
        [Field(22)] public string WeaponType { get; init; } = "";
        [Field(23)] public IReadOnlyList<StandingEffect> Effects { get; init; } = [];
        [Field(24)] public IReadOnlyList<ClassTrigger> Triggers { get; init; } = [];

        /// <summary>Every field kept; what it put on others stays.</summary>
        public ClassSkill Upgrade() => new()
        {
            Id = Id, Name = Name, ClassId = ClassId, Target = Target, TargetRaces = TargetRaces, While = While, ActionPoints = ActionPoints,
            ManaPercent = ManaPercent, HpPercent = HpPercent, Ki = Ki, Silver = Silver, Item = Item, BloodSupplies = BloodSupplies,
            UsesPerBattle = UsesPerBattle, RestDays = RestDays, OncePerTurn = OncePerTurn, DieSides = DieSides, Turns = Turns,
            TurnsAttribute = TurnsAttribute, PointsPerTurn = PointsPerTurn, Attacks = Attacks, WeaponType = WeaponType, Effects = Effects,
            Triggers = Triggers,
        };
    }
}
