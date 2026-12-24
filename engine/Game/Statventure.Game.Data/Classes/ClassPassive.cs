using Statventure.Records;

namespace Statventure.Game.Data.Classes;

/// <summary>
/// What a class gives without being asked (record <c>class.passive</c>; GM5 step A8): effects that stand and what it does when something
/// happens. A rank's bare effects are one as well, named as the class.
/// </summary>
[Record("class.passive", 1)]
[Help("What a class gives without being asked.")]
public sealed record ClassPassive
{
    [Field(1)] [Help("Its id: the class's and its own (fencer:riposte).")] public string Id { get; init; } = "";
    [Field(2)] [Help("The name a player sees.")] public string Name { get; init; } = "";
    [Field(3)] [Help("What stands as long as its bearer has it.")] public IReadOnlyList<StandingEffect> Effects { get; init; } = [];
    [Field(4)] [Help("What it does when something happens.")] public IReadOnlyList<ClassTrigger> Triggers { get; init; } = [];

    /// <summary>No moment only a skill has.</summary>
    [Check]
    static void Always(ClassPassive passive, CheckContext check)
    {
        for (var i = 0; i < passive.Triggers.Count; i++)
            if (ClassTrigger.OfSkills.Contains(passive.Triggers[i].When))
                check.Report(RecordPath.Root.Field("triggers").Index(i).Field("when"), $"{passive.Triggers[i].When} is a skill's: a passive isn't used and doesn't end");
    }
}
