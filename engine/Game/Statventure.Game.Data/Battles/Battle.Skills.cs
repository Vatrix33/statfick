using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

// Skills as actions (GM5 step A8; the old useSkill and skillReady, combat.js 368–395 and 4572–4805; Docs/Game/Survey/
// combat-rules-b.md, 3). What one does is data (Classes/ClassSkill.cs): it is paid for, its triggers for a use fire, and then it
// runs for as long as it says. What it does while it runs is read where the passives are (Battle.Classes.cs).
public sealed partial class Battle
{
    /// <summary>
    /// Why the one whose turn it is can't use its skill <paramref name="skill"/>, by its id, on <paramref name="target"/>; none: it can.
    /// </summary>
    /// <param name="foretelling">What the target will do first in its next turn (<see cref="Foretellable"/>), for a skill that foretells it.</param>
    public Refusal? WhyNotUseSkill(string skill, Fighter? target = null, string? foretelling = null)
    {
        if (WhyNotAct(0, ActionRestriction.Skill) is { } why)
            return why;
        var user = Current!;
        if (user.Classes.Kit.Skill(skill) is not { } used)
            return Refusal.NotItsSkill;
        var (state, sheet) = (user.Classes.Of(skill), user.Sheet);
        if (state.Running)
            return Refusal.SkillRuns;
        if (used.UsesPerBattle > 0 && state.Uses >= used.UsesPerBattle || used.OncePerTurn && state.UsedInTurn == user.Turns && user.Turns > 0 || user.Classes.Resting.Contains(skill))
            return Refusal.SkillUsedUp;
        if (!Holds(used.While, user))
            return Refusal.SkillNotNow;
        if (used.Target switch
            {
                ClassSkill.Enemy => target is null || !OpponentsOf(user).Contains(target),
                ClassSkill.Ally => target is null || target == user || !AlliesOf(user).Contains(target),
                _ => IsForSummonsAlone(used) && RecipientsOf(user, null, AppliedEffect.Summons).Count == 0,
            } || used.TargetRaces.Count > 0 && (target is null || !IsOfRace(target, used.TargetRaces)))
            return Refusal.NoTarget;
        if (Foretells(used) && !Foretellable.Contains(foretelling))
            return Refusal.NothingForetold;
        if (used.Item.Length > 0 && !sheet.GearOrEmpty.Items.Contains(used.Item))
            return Refusal.NotCarried;
        if (used.HpPercent > 0 && sheet.Hp <= 1)
            return Refusal.TooFewHp;
        if (sheet.Mana < ManaCostOf(user, used))
            return Refusal.TooLittleMana;
        if (user.Classes.Ki < used.Ki)
            return Refusal.TooLittleKi;
        if (user.Classes.BloodSupplies < used.BloodSupplies)
            return Refusal.TooFewBloodSupplies;
        if (ShopRules.WalletValue(sheet.Purse) < used.Silver)
            return Refusal.TooLittleMoney;
        return WhyNotAct(used.ActionPoints, ActionRestriction.Skill);
    }

    /// <summary>The Mana a skill costs its user now.</summary>
    public double ManaCostOf(Fighter user, ClassSkill skill) => Math.Floor(MaximaOf(user).Mana * Math.Max(0, skill.ManaPercent) / 100);

    static bool Foretells(ClassSkill skill) => skill.On(ClassTrigger.Use).Any(trigger => trigger.Effects.Any(applied => applied.Effect is PredictAction));

    // Everything it does is for the summons of its user's side: without one there is nobody to use it on.
    static bool IsForSummonsAlone(ClassSkill skill) =>
        skill.Effects.Count == 0 && skill.On(ClassTrigger.Use).SelectMany(trigger => trigger.Effects).ToList() is { Count: > 0 } all && all.All(applied => applied.Recipient == AppliedEffect.Summons);

    /// <summary>
    /// The one whose turn it is uses a skill: it is paid for, may need luck (<see cref="ClassSkill.DieSides"/>), does what it does as
    /// it is used and runs. One that can't be used (<see cref="WhyNotUseSkill"/>) throws, and nothing was drawn or paid.
    /// </summary>
    public IReadOnlyList<BattleEvent> UseSkill(string skill, Fighter? target = null, string? foretelling = null) => Happened(() =>
    {
        var used = Current?.Classes.Kit.Skill(skill);
        var user = Pay(used?.ActionPoints ?? 0, WhyNotUseSkill(skill, target, foretelling), $"the skill {skill}");
        var cause = Of(used!);
        if (used!.Target == ClassSkill.Enemy && Redirected(user, target!, attack: null) is var struck && (used.TargetRaces.Count == 0 || IsOfRace(struck, used.TargetRaces)))
            target = struck;
        Tell(new SkillUsed(user.Id, used.Target.Length > 0 ? target!.Id : null, cause, ActionPoints));
        TakeMana(user, ManaCostOf(user, used), cause, user);
        if (used.Silver > 0)
            user.Sheet = user.Sheet with { Purse = ShopRules.Spend(user.Sheet.Purse, used.Silver)! };
        var state = user.Classes.Of(skill) with { UsedInTurn = user.Turns };
        user.Classes = user.Classes.With(skill, state) with { Ki = user.Classes.Ki - used.Ki };
        Acted(user, ActionRestriction.Skill);
        if (used.DieSides > 0)
        {
            var roll = 1 + Index(used.DieSides);
            Tell(new DieRolled(user.Id, roll, used.DieSides, cause));
            if (roll < used.DieSides)
                return;
        }
        if (used.Item.Length > 0)
            UseUp(user, used.Item);
        BleedFor(user, used.HpPercent, cause);
        var turns = used.Turns == 0 ? 0 : TurnsOf(user, used);
        user.Classes = user.Classes.With(skill, state with { Running = used.Runs, Ends = turns > 0 ? user.Turns + turns : null, AttacksLeft = used.Attacks > 0 ? used.Attacks : null, Uses = state.Uses + 1 });
        if (used.RestDays > 0)
            user.Classes = user.Classes.Rest(skill);
        Began(user);
        foreach (var trigger in used.On(ClassTrigger.Use))
            if (Holds(trigger.While, user))
                Fire(user, target, trigger, cause, foretelling ?? "");
        // A sweep over all enemies is one attack: it uses up one of those that running skills wait for, however many it struck.
        if (used.On(ClassTrigger.Use).Any(trigger => trigger.Effects.Any(applied => applied is { Effect: WeaponStrike, Recipient: AppliedEffect.AllEnemies })))
            AttackOver(user, LoadoutOf(user).Primary, AttackersOf(user, LoadoutOf(user).Primary));
    });

    /// <summary>How many of its user's turns a skill would run now, as many as anything lasts at the most (<see cref="TurnIn"/>); 0: no turn ends it.</summary>
    public int TurnsOf(Fighter user, ClassSkill skill) => skill.Turns == 0 ? 0 : (int)Math.Min(BattleState.Longest, (long)skill.Turns
        + (AttributeValues.Has(skill.TurnsAttribute) ? JsNumbers.ToInt(AttributesOf(user)[skill.TurnsAttribute] / Math.Max(1, skill.PointsPerTurn)) : 0));

    // A share of the maximum HP paid for a skill or a spell: never the last one. No barrier pays it, and it counts as damage taken (4762–4768). Gives what was paid.
    double BleedFor(Fighter user, double percent, Cause cause)
    {
        var paid = Math.Min(user.Sheet.Hp - 1, Math.Floor(MaximaOf(user).Hp * Math.Max(0, percent) / 100));
        if (paid <= 0)
            return 0;
        SetHp(user, user.Sheet.Hp - paid);
        user.DamageSum += paid;
        Tell(new HpLost(user.Id, paid, 0, null, cause, user.Id));
        return paid;
    }

    // An item a skill uses up leaves the pack; of what is worn no more stays than there are copies, the first slots first.
    void UseUp(Fighter fighter, string item)
    {
        var gear = fighter.Sheet.GearOrEmpty.Without(item);
        foreach (var slot in EquipmentSlots.All.Reverse())
            if (gear.Equipment[slot] == item && Rules.Items.RequiredCounts(gear.Equipment).Single(worn => worn.Id == item).Count > gear.Count(item))
                gear = gear with { Equipment = gear.Equipment.With(slot, null) };
        fighter.Sheet = fighter.Sheet with { Gear = gear };
    }

    // A strike that is part of a skill, without an attack's price: over all enemies whoever guards somebody may step in.
    void StrikeBySkill(Fighter user, Fighter target, WeaponStrike strike, bool sweep, Cause cause)
    {
        if (!user.Alive || !target.Alive)
            return;
        var weapon = LoadoutOf(user).Primary;
        if (sweep)
            target = Redirected(user, target, KindOf(weapon));
        var percent = strike.ThresholdPercent > 0 && IsWounded(target, strike.ThresholdPercent) ? strike.ThresholdPowerPercent : strike.PowerPercent;
        // As with an attack, one that strikes an image is made all the same, and nobody answers it.
        var image = !sweep && IsCaught(user, target, weapon, cause);
        var landed = !image && Strike(user, target, weapon, false, FocusOf(user) * Math.Max(0, 1 + percent / 100), LetGo(user), out _, strike.HitPercent);
        if (!landed && !image)
            Missed(user, target, weapon);
        if (!sweep)
            AttackMade(user);
        if (landed)
            GiveBack(user, strike.RefundAp, cause);
        else if (strike.MissEndsTurn && _current == user.Id && ActionPoints > 0)
        {
            Tell(new TurnForfeited(user.Id, ActionPoints, cause));
            ActionPoints = 0;
        }
    }

    // ---------- While they run ----------

    // The running skills an attack with this weapon is one of those they run for.
    List<ClassSkill> AttackersOf(Fighter fighter, Weapon weapon) =>
        [.. fighter.Classes.Running.Where(skill => fighter.Classes.Of(skill.Id).AttacksLeft is not null && WeaponFit.Fits(skill.WeaponType, weapon.Item))];

    // An attack with the first weapon is over: each skill that ran for it has one fewer to go (consumeSkill, 1765–1776).
    void SpendAttack(Fighter fighter, Weapon weapon)
    {
        fighter.Tally = fighter.Tally.Mark(FighterTally.FirstAttackMade);
        foreach (var skill in AttackersOf(fighter, weapon))
        {
            var state = fighter.Classes.Of(skill.Id);
            fighter.Classes = fighter.Classes.With(skill.Id, state with { AttacksLeft = state.AttacksLeft - 1 });
            if (state.AttacksLeft <= 1)
                EndSkill(fighter, skill);
        }
    }

    void AttackOver(Fighter fighter, Weapon weapon, List<ClassSkill> ranForIt)
    {
        SpendAttack(fighter, weapon);
        AttackMade(fighter);
        Aftermath(fighter, ranForIt);
    }

    // What the skills an attack was made with leave behind, hit or miss.
    void Aftermath(Fighter fighter, List<ClassSkill> ranForIt)
    {
        foreach (var skill in ranForIt)
            foreach (var trigger in skill.On(ClassTrigger.AfterAttack))
                if (Holds(trigger.While, fighter))
                    Fire(fighter, null, trigger, Of(skill));
    }

    // A running skill is over, by its turns, its attacks, what it waited for or its user's hand.
    void EndSkill(Fighter fighter, ClassSkill skill, bool follows = true)
    {
        var state = fighter.Classes.Of(skill.Id);
        if (!state.Running)
            return;
        fighter.Classes = fighter.Classes.With(skill.Id, state with { Running = false, Ends = null, AttacksLeft = null });
        // (Of the fallen nothing is told, as of an effect that ends on them: GM5-7.)
        if (fighter.Alive)
            Tell(new SkillEnded(fighter.Id, Of(skill)));
        foreach (var trigger in skill.On(ClassTrigger.End))
            if (follows && fighter.Alive && Holds(trigger.While, fighter))
                Fire(fighter, null, trigger, Of(skill));
    }

    // The skill something came from has done what it ran for; a passive stays.
    void RunOut(Fighter fighter, Cause cause)
    {
        if (fighter.Classes.Kit.Skill(cause.Id) is { } skill)
            EndSkill(fighter, skill);
    }

    // The skills whose turns are over as their user's turn starts (1045–1068).
    void EndSkills(Fighter fighter)
    {
        foreach (var skill in fighter.Classes.Running.Where(skill => fighter.Classes.Of(skill.Id).Ends <= fighter.Turns).ToList())
            EndSkill(fighter, skill);
    }

    // All its other skills are as if they had not been used, and what they put on their user is gone (4629–4636).
    void Refresh(Fighter fighter, Cause cause)
    {
        foreach (var skill in fighter.Classes.Kit.Skills.Where(skill => skill.Id != cause.Id))
        {
            fighter.Classes = fighter.Classes.Refresh(skill.Id);
            End(fighter, timed => IsOf(timed, skill));
            foreach (var foe in FoesOf(fighter))
                End(foe, timed => timed is { Effect: BattleEffect.Mark mark } && mark.Skill == skill.Id && timed.By == fighter.Id);
        }
        Tell(new SkillsRefreshed(fighter.Id, cause));
    }

    static bool IsOf(TimedEffect timed, ClassSkill skill) => timed.Key == skill.Id || timed.Key.StartsWith(skill.Id + ":", StringComparison.Ordinal);
}
