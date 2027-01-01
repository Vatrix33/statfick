using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

// What a fighter does by itself (GM5 step A5; the old stance, meditate and run, combat.js 4806–4836;
// Docs/Game/Survey/combat-rules-a.md, 4.9). Each is allowed also where it does nothing (GM5-10): Guard while guarding,
// Meditate with all its Mana. The count of stances for a class's unlocks comes with GM8.
public sealed partial class Battle
{
    /// <summary>The Action Points Guard and Evade cost.</summary>
    public const double StanceCost = 2;

    /// <summary>The Action Points Meditate costs.</summary>
    public const double MeditateCost = 4;

    /// <summary>The Action Points an attempt to run costs.</summary>
    public const double RunCost = 1;

    /// <summary>Why the one whose turn it is can't guard; none: it can.</summary>
    public Refusal? WhyNotGuard => WhyNotAct(StanceCost, ActionRestriction.Guard);

    /// <summary>Why the one whose turn it is can't evade; none: it can.</summary>
    public Refusal? WhyNotEvade => WhyNotAct(StanceCost, ActionRestriction.Evade);

    /// <summary>Why the one whose turn it is can't meditate; none: it can.</summary>
    public Refusal? WhyNotMeditate => WhyNotAct(MeditateCost, ActionRestriction.Meditate);

    /// <summary>Why the one whose turn it is can't try to run; none: it can.</summary>
    public Refusal? WhyNotRun => WhyNotAct(0, ActionRestriction.Run) ?? (HeldBy(Current!) is not null ? Refusal.HeldFast : WhyNotAct(RunCost, ActionRestriction.Run));

    /// <summary>The one whose turn it is guards until its next turn, in place of any stance before.</summary>
    public IReadOnlyList<BattleEvent> Guard() => Happened(() => Stand(Stance.Guard, WhyNotGuard));

    /// <summary>The one whose turn it is evades until its next turn, in place of any stance before.</summary>
    public IReadOnlyList<BattleEvent> Evade() => Happened(() => Stand(Stance.Evade, WhyNotEvade));

    void Stand(Stance stance, Refusal? why)
    {
        var fighter = Pay(StanceCost, why, stance.ToString());
        Tell(new StanceTaken(fighter.Id, stance, ActionPoints) { Again = fighter.Stance == stance });
        Acted(fighter, stance == Stance.Guard ? ActionRestriction.Guard : ActionRestriction.Evade);
        Put(fighter, Lasting(fighter, "stance", stance.ToString(), new BattleEffect.Stanced(stance), 1, fighter));
    }

    /// <summary>The one whose turn it is meditates: Mana by its maximum, its Mind and its Luck.</summary>
    public IReadOnlyList<BattleEvent> Meditate() => Happened(() =>
    {
        var fighter = Pay(MeditateCost, WhyNotMeditate, nameof(Meditate));
        Tell(new Meditated(fighter.Id, ActionPoints));
        Acted(fighter, ActionRestriction.Meditate);
        var values = ValuesOf(fighter);
        RestoreMana(fighter, CombatRules.Meditation(values.MaxMana, values.Attributes.Mind, values.Attributes.Luck), new(CauseKind.Nature, fighter.Id, fighter.Name));
    });

    /// <summary>The chance in percent that <paramref name="fighter"/> gets its side out of the battle: against the quickest of those within its reach.</summary>
    public double EscapeChanceOf(Fighter fighter)
    {
        var own = ValuesOf(fighter).Attributes;
        return CombatRules.EscapeChance(own.Speed, own.Luck, WithinReachOf(fighter).Select(foe => ValuesOf(foe).Attributes.Speed).Append(0).Max());
    }

    /// <summary>
    /// The one whose turn it is, the hero or one of theirs, tries to run with the whole side: one draw against
    /// <see cref="EscapeChanceOf"/>. If it succeeds the battle is over (<see cref="BattleOutcome.Escaped"/>).
    /// </summary>
    public IReadOnlyList<BattleEvent> Run() => Happened(() =>
    {
        var fighter = Pay(RunCost, WhyNotRun, nameof(Run));
        Acted(fighter, ActionRestriction.Run);
        var chance = EscapeChanceOf(fighter);
        var escaped = Roll(chance);
        Tell(new EscapeTried(fighter.Id, chance, escaped, ActionPoints));
        if (escaped)
            End(BattleOutcome.Escaped);
    });
}
