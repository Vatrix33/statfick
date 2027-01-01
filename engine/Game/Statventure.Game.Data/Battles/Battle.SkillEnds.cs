using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

/// <summary>What ends a skill, or what it did, before its time: its user's hand (GM5-62) and its user's fall (GM5-61).</summary>
public sealed partial class Battle
{
    /// <summary>
    /// Why the one whose turn it is can't stop its skill <paramref name="skill"/>, by its id; none: it can. It costs nothing, and no
    /// class forbids it: a skill that forbids everything else could never be stopped.
    /// </summary>
    public Refusal? WhyNotStopSkill(string skill) =>
        Waiting is not null ? Refusal.AnswerFirst
        : Current is not { Alive: true } user ? Refusal.NotItsTurn
        : user.Classes.Kit.Skill(skill) is null ? Refusal.NotItsSkill
        : user.Classes.Of(skill).Running ? null : Refusal.SkillRunsNot;

    /// <summary>
    /// The one whose turn it is stops one of its running skills (GM5-62). It is as if it had run out: what comes as it ends comes now, it
    /// was used and rests as long, and what it has put on somebody stays its own time. What only the blow it waited for could bring
    /// (<see cref="Waits"/>) doesn't come. No action to foretell. One that can't be stopped (<see cref="WhyNotStopSkill"/>) throws.
    /// </summary>
    public IReadOnlyList<BattleEvent> StopSkill(string skill) => Happened(() =>
    {
        var user = Pay(0, WhyNotStopSkill(skill), $"stopping the skill {skill}");
        var stopped = user.Classes.Kit.Skill(skill)!;
        Tell(new SkillStopped(user.Id, Of(stopped)));
        EndSkill(user, stopped, follows: !Waits(stopped));
    });

    // Neither turns nor attacks end it, only the damage it waits for (World Saver): what its end brings is that damage's.
    static bool Waits(ClassSkill skill) => skill is { Turns: 0, Attacks: 0 } && skill.Effects.Any(standing => standing.Effect is NextDamageUnreducible or NextDamageOverload);

    // Who fell or went home takes along what some of its skills have put on others (ClassSkill.EndsWithUser); the weather it set and its fields stay.
    void TakeAlong(Fighter gone)
    {
        foreach (var skill in gone.Classes.Kit.Skills.Where(skill => skill.EndsWithUser))
            foreach (var other in _fighters)
                End(other, timed => timed.By == gone.Id && IsOf(timed, skill));
        HandOnWeather(gone);
        HandOnFields(gone);
    }
}
