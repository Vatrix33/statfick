using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

// What classes do when something happens (GM5 step A8; Classes/ClassTrigger.cs), and what their effects do as they are put on somebody:
// the old useSkill's list of kinds (combat.js 4628–4793), a turn's start (930–1068), a battle's (6535–6567), a fall
// (1933–1978) and a low HP (3937–3961). A use and a hit fire in Battle.Skills.cs and Battle.ClassHits.cs.
public sealed partial class Battle
{
    /// <summary>The triggers a fighter's passives and running skills have for a moment, each with where it comes from, if its condition holds.</summary>
    List<(Cause Cause, ClassTrigger Trigger)> TriggersOf(Fighter fighter, string moment) =>
        [.. fighter.Classes.Kit.Passives.Select(passive => (Cause: Of(passive), passive.Triggers))
            .Concat(fighter.Classes.Running.Select(skill => (Cause: Of(skill), skill.Triggers)))
            .SelectMany(of => of.Triggers.Where(trigger => trigger.When == moment && Holds(trigger.While, fighter)).Select(trigger => (of.Cause, trigger)))];

    void FireAll(Fighter fighter, string moment, Fighter? target = null)
    {
        foreach (var (cause, trigger) in TriggersOf(fighter, moment))
            Fire(fighter, target, trigger, cause);
    }

    // Puts a trigger's effects on whoever they are for.
    void Fire(Fighter user, Fighter? target, ClassTrigger trigger, Cause cause, string foretelling = "")
    {
        var source = new Source(cause.Id, cause, false) { Foretelling = foretelling };
        foreach (var applied in trigger.Effects)
            if (TrapIn(applied.Effect) is not null)
                Apply(user, target, applied, source);
            else
            {
                var recipients = RecipientsOf(user, target, applied.Recipient).Where(one => trigger.Races.Count == 0 || IsOfRace(one, trigger.Races)).ToList();
                foreach (var recipient in recipients)
                    Give(user, recipient, applied, source);
                // A sweep is one attack, however many it struck. (That of a skill's use is over with all the skill did: UseSkill.)
                if (applied is { Effect: WeaponStrike, Recipient: AppliedEffect.AllEnemies } && recipients.Count > 0 && trigger.When != ClassTrigger.Use)
                    AttackMade(user);
            }
    }

    // Whom an effect is for. A target is only there if one was picked, struck or fell, an enemy for target, one of the user's side for
    // friendly-target; what is for one that isn't there is for nobody (ClassTrigger's check refuses it, but a battle goes on with any data).
    List<Fighter> RecipientsOf(Fighter user, Fighter? target, string recipient) => recipient switch
    {
        AppliedEffect.AllAllies => [.. AlliesOf(user)],
        AppliedEffect.AllEnemies => [.. WithinReachOf(user)],
        AppliedEffect.Summons => [.. AlliesOf(user).Where(ally => ally.SummonedBy is not null)],
        AppliedEffect.Target => target is { } enemy && enemy.Side != user.Side ? [enemy] : [],
        AppliedEffect.FriendlyTarget => target is { } friend && friend.Side == user.Side ? [friend] : [],
        _ => [user],
    };

    // What only a class does. Whether it was one of those.
    bool GiveOfClass(Fighter user, Fighter fighter, AppliedEffect applied, Source source, double turns)
    {
        var cause = source.Cause;
        switch (applied.Effect)
        {
            case StunFor:
                Afflict(fighter, Lasting(fighter, $"{source.Key}:stun", cause.Name, new BattleEffect.Stun(), turns, user), cause);
                return true;
            case ClassPoison poison:
                Afflict(fighter, Lasting(fighter, $"{source.Key}:poison", cause.Name, PoisonOf(user, source.Of(poison.Amount), source.Of(poison.PercentMaxHp)), turns, user), source);
                return true;
            case DuelLock:
                Challenge(user, fighter, turns, source);
                return true;
            case GuardAlly:
                Guard(user, fighter, turns, source);
                return true;
            case AllStatsPercentPerBloodSupply frenzy:
                if (user.Classes.BloodSupplies is > 0 and var drunk)
                {
                    ChangeBloodSupplies(user, -drunk, cause);
                    Afflict(fighter, Lasting(fighter, source.Key, cause.Name, new BattleEffect.AttributePercent(null, drunk * frenzy.Amount), turns, user), source);
                }
                return true;
            case SkillDamage damage:
                Hurt(new(Math.Floor(PowerOf(user, damage.Power, cause)) + EachHitMore(user), damage.Elements.Count > 0 ? damage.Elements : BasicLight, HitKind.Spell, user, cause) { Charge = LetGo(user) }, fighter);
                return true;
            case SkillHeal heal:
                HealAs(user, fighter, Math.Floor(PowerOf(user, heal.Power, cause) + EachHitMore(user)), cause);
                return true;
            case SkillMana mana:
                RestoreMana(fighter, CombatRules.Restored(PowerOf(user, mana.Power, cause), MaximaOf(fighter).Mana, mana.MaxPercent), cause);
                return true;
            case DamageMaxManaPercent smite:
                Hurt(new(MaximaOf(user).Mana * Math.Max(0, smite.Amount) / 100, smite.Elements.Count > 0 ? smite.Elements : [Physical], HitKind.Extra, user, cause) { Charge = LetGo(user) }, fighter);
                return true;
            case WeaponStrike strike:
                StrikeBySkill(user, fighter, strike, applied.Recipient == AppliedEffect.AllEnemies, cause);
                return true;
            case ShiftTurnMeter shift:
                Push(fighter, shift.Amount, cause);
                return true;
            case Dispel dispel:
                foreach (var helpful in fighter.Effects.Where(IsEnhancement).Take(JsNumbers.ToInt(dispel.Amount)).ToList())
                {
                    fighter.Effects = [.. fighter.Effects.Where(timed => !ReferenceEquals(timed, helpful))];
                    Tell(new EffectDispelled(fighter.Id, helpful, cause));
                }
                return true;
            case StealWeapon:
                Steal(user, fighter, cause);
                return true;
            case GainBloodSupplies supplies:
                ChangeBloodSupplies(fighter, JsNumbers.ToInt(supplies.Amount), cause);
                return true;
            case SetResources set:
                Set(fighter, set, cause);
                return true;
            case RefreshSkills:
                Refresh(fighter, cause);
                return true;
            case SpreadAffliction:
                Spread(user, fighter, cause);
                return true;
            case MarkTarget mark:
                Mark(user, fighter, mark, source);
                return true;
            case PredictAction foretelling:
                Put(fighter, new($"foretold:{user.Id}", cause.Name, new BattleEffect.Foretold(source.Foretelling, foretelling.DefensePercent, foretelling.DamageTakenPercent, foretelling.Turns, foretelling.WrongDefensePercent)) { By = user.Id });
                return true;
            case ReadIntent:
                ReadMind(user, fighter, cause);
                return true;
            case RaiseStandard standard:
                Raise(user, standard, cause);
                return true;
            case SummonCreature called:
                for (var i = 0; i < Math.Max(1, called.Count); i++)
                    if (called.MostActive is not { } most || _fighters.Count(other => other.Alive && other.SummonedBy == fighter.Id && other.CalledAs == called.Creature) < most)
                        Summon(fighter, called.Creature, 100, cause, called.StatsPercent);
                return true;
            case SummonAnimals animals:
                CallAnimals(fighter, animals, cause);
                return true;
            default:
                return false;
        }
    }

    // A skill's own power: a base and a part of two attributes, then what makes its class's skills stronger (4562–4571).
    double PowerOf(Fighter user, SkillPower power, Cause cause)
    {
        var classId = user.Classes.Kit.Skill(cause.Id)?.ClassId ?? "";
        return Math.Max(0, power.With(AttributesOf(user)))
            * (1 + ClassTotal<SkillPowerPercent>(user, effect => effect.ClassId.Length == 0 || effect.ClassId == classId ? effect.Amount : 0) / 100);
    }

    // What makes its bearer stronger for some turns: what a dispel can take. What a fighter does or is (a stance, a season, a trap it
    // laid, a duel) isn't among it, nor what nothing takes away.
    static bool IsEnhancement(TimedEffect timed) => !timed.Effect.Harmful && !timed.Incurable && timed.Effect is BattleEffect.AttributePercent or BattleEffect.PermanentAttributePercent
        or BattleEffect.DefensePercent or BattleEffect.PermanentDefensePercent or BattleEffect.DefenseFlat or BattleEffect.SpellPowerPercent or BattleEffect.WeaponDamagePercent
        or BattleEffect.DamagePercent or BattleEffect.SpellDamagePercent;

    void Push(Fighter fighter, double amount, Cause cause)
    {
        var before = fighter.Meter;
        PushMeter(fighter, amount);
        if (fighter.Meter != before)
            Tell(new MeterPushed(fighter.Id, fighter.Meter - before, cause));
    }

    void ChangeBloodSupplies(Fighter fighter, int amount, Cause cause)
    {
        var left = Math.Max(0, int.CreateSaturating((long)fighter.Classes.BloodSupplies + amount));
        if (left == fighter.Classes.BloodSupplies)
            return;
        Tell(new BloodSuppliesChanged(fighter.Id, left - fighter.Classes.BloodSupplies, left, cause));
        fighter.Classes = fighter.Classes with { BloodSupplies = left };
    }

    // The weapon in the first hand, else the off hand's, goes into the thief's pack, whatever other copies there are.
    void Steal(Fighter thief, Fighter from, Cause cause)
    {
        if (Rules.Items.WornWeapons(from.Sheet).FirstOrDefault() is not { Droppable: true } weapon)
            return;
        var gear = from.Sheet.GearOrEmpty;
        var worn = gear.Equipment;
        foreach (var slot in new[] { EquipmentSlot.PrimaryHand, EquipmentSlot.OffHand })
            if (worn[slot] == weapon.Id)
                worn = worn.With(slot, null);
        from.Sheet = from.Sheet with { Gear = gear.Without(weapon.Id) with { Equipment = worn } };
        thief.Sheet = thief.Sheet with { Gear = thief.Sheet.GearOrEmpty.With(weapon.Id) };
        Tell(new WeaponStolen(thief.Id, from.Id, weapon.Id, cause));
    }

    // HP and Mana become a number. More HP come as healing, with all that makes healing larger or smaller (1050–1056).
    void Set(Fighter fighter, SetResources set, Cause cause)
    {
        if (set.Hp is { } hp && fighter.Alive)
        {
            var left = Math.Max(0, Math.Floor(hp));
            if (left > fighter.Sheet.Hp)
                HealAs(fighter, fighter, left - fighter.Sheet.Hp, cause);
            else if (fighter.Sheet.Hp - left is > 0 and var lost)
            {
                SetHp(fighter, left);
                Tell(new HpLost(fighter.Id, lost, 0, null, cause, null));
                Settle(fighter, [], null);
            }
        }
        if (set.Mana is not { } mana || !fighter.Alive)
            return;
        var change = Math.Clamp(Math.Floor(mana), 0, MaximaOf(fighter).Mana) - fighter.Sheet.Mana;
        if (change > 0)
            RestoreMana(fighter, change, cause);
        else
            TakeMana(fighter, -change, cause, null);
    }

    // The fallen's first poison or lowered defence goes to the first of the others, for the turns it had left; whose it was it stays.
    void Spread(Fighter owner, Fighter fallen, Cause cause)
    {
        if (fallen.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Poison or BattleEffect.DefensePercent { Amount: < 0 } or BattleEffect.DefenseFlat { Amount: < 0 }) is not { Ends: { } ends } affliction
            || FoesOf(owner).FirstOrDefault(other => other != fallen) is not { } next)
            return;
        // As many whole turns as the fallen would still have had (EndsAfter, turned around).
        var left = Math.Max(1, ends - EndsAfter(fallen, affliction.Effect, 1) + 1);
        Afflict(next, affliction with { Key = $"{cause.Id}:{owner.Id}", Ends = EndsAfter(next, affliction.Effect, left) }, cause);
    }

    // One mark of a kind at a time: the marker's own, or their side's.
    void Mark(Fighter user, Fighter target, MarkTarget mark, Source source)
    {
        foreach (var foe in FoesOf(user).ToList())
            End(foe, timed => timed.Effect is BattleEffect.Mark other && other.Shared == mark.Shared && (mark.Shared ? timed.By is { } id && Find(id)?.Side == user.Side : timed.By == user.Id));
        Put(target, new($"{source.Key}:mark", source.Cause.Name, new BattleEffect.Mark(mark.DamagePercent, mark.HitPercent, mark.Shared, mark.TurnAdvance, mark.Shared ? null : source.Key))
            { By = user.Id, Unpreventable = true, Incurable = true });
    }

    // The marked one fell by the marker: the skill can be used again at once (refreshHunterMark, 2266–2275).
    void Unmark(Fighter fallen, Fighter by)
    {
        if (fallen.Effects.Select(timed => timed is { Effect: BattleEffect.Mark { Skill: { } skill } } && timed.By == by.Id ? skill : null).OfType<string>().FirstOrDefault() is not { } marked)
            return;
        by.Classes = by.Classes.Refresh(marked);
        Tell(new SkillsRefreshed(by.Id, by.Classes.Kit.Skill(marked) is { } mark ? Of(mark) : new(CauseKind.Class, marked, "")));
    }

    /// <summary>The creature id a Battle Standard has (<see cref="Fighter.CalledAs"/>): it is nobody's enemy file.</summary>
    public const string StandardId = "battle-standard";

    // A banner beside its bearer (4745–4759): it can be struck down, never has a turn, and what it gives is a passive of its own, so it is
    // gone with it.
    void Raise(Fighter bearer, RaiseStandard standard, Cause cause)
    {
        if (_fighters.Count >= MostFighters)
            return;
        var sheet = new ActorSheet { Level = bearer.Sheet.Level, Attributes = AttributeSet.All(10) with { Vitality = 1, Speed = 0 } };
        var kit = new ClassKit
        {
            Passives = [new() { Id = cause.Id, Name = cause.Name, Effects = [new() { Recipient = StandingEffect.AllAllies, Effect = new OutgoingAttackDamagePercent { Amount = standard.DamagePercent } }] }],
        };
        var raised = new Fighter(IdOfSummon(++_summoned), "Battle Standard", bearer.Side, sheet)
        {
            Traits = new() { BaseArmor = 0, Inert = true }, SummonedBy = bearer.Id, CalledAs = StandardId, Classes = ClassState.Of(kit),
            MaxHp = Math.Max(1, Math.Floor(MaximaOf(bearer).Hp * Math.Max(1, standard.HpPercent) / 100)), MaxMana = 0,
        };
        Fill(raised);
        Join(raised);
        Tell(new Summoned(raised.Id, bearer.Id, cause));
    }

    // Beasts by chance, of all creatures there are: one draw for each that comes.
    void CallAnimals(Fighter summoner, SummonAnimals animals, Cause cause)
    {
        if (_foretelling)
            return;
        var highest = animals.LevelFactor > 0 ? Math.Max(1, Math.Floor(summoner.Sheet.Level * animals.LevelFactor)) : double.PositiveInfinity;
        var able = Rules.Creatures().Where(creature => creature.Sheet.Level >= animals.MinimumLevel && creature.Sheet.Level <= Math.Min(highest, animals.MaximumLevel ?? double.PositiveInfinity)
            && (animals.RaceIds.Count == 0 || creature.Sheet.Race is { } race && animals.RaceIds.Contains(race)) && Rules.Classes(creature.Sheet).Has(animals.ClassId)).ToList();
        for (var i = 0; i < Math.Max(1, animals.Count) && able.Count > 0; i++)
            Summon(summoner, Pick(able).Id, 100, cause);
    }

    // ---------- The moments ----------

    // A battle begins: everybody's passives, before anybody's artifacts (6654).
    void StartClasses()
    {
        foreach (var fighter in _fighters)
            if (KiMaximumOf(fighter) is > 0 and var ki)
                fighter.Classes = fighter.Classes with { Ki = ki };
        foreach (var fighter in _fighters.ToList())
            if (fighter.Alive)
                FireAll(fighter, ClassTrigger.BattleStart);
    }

    /// <summary>The most Ki a fighter has: a share of its level, 1 at the least; 0 without the gift.</summary>
    public double KiMaximumOf(Fighter fighter) =>
        ClassTotal<KiPoolPercentLevel>(fighter, effect => Math.Max(0, effect.Amount)) is > 0 and var percent ? Math.Max(1, Math.Floor(fighter.Sheet.Level * percent / 100)) : 0;

    // A turn starts: whom it struck in its last one is remembered.
    static void TurnPage(Fighter fighter) =>
        fighter.Classes = fighter.Classes with { StruckLastTurn = fighter.Classes.StruckThisTurn, StruckThisTurn = [] };

    void KiReturns(Fighter fighter)
    {
        if (!fighter.Alive)
            return;
        foreach (var (effect, cause, _) in ClassEffects<KiRegenTurns>(fighter).ToList())
            if (fighter.Turns % Math.Max(1, effect.Turns) == 0 && KiMaximumOf(fighter) - fighter.Classes.Ki is > 0 and var missing)
            {
                var gained = Math.Min(missing, Math.Max(1, Math.Floor(effect.Amount)));
                fighter.Classes = fighter.Classes with { Ki = fighter.Classes.Ki + gained };
                Tell(new KiRestored(fighter.Id, gained, fighter.Classes.Ki, cause));
            }
    }

    // What classes give back as a turn starts, whoever's (Leader's rally, a Cleric's), each by itself; then a Vampire's Blood Supply;
    // then what a skill costs its user every turn it runs.
    void ClassesTurnStart(Fighter fighter)
    {
        foreach (var (effect, cause, by) in ClassEffects<TurnStartRestorePercent>(fighter).ToList())
        {
            if (effect.Hp > 0 && !IsBurnt(fighter, effect))
                Heal(fighter, Share(MaximaOf(fighter).Hp, effect.Hp), cause, by);
            if (effect.Mana > 0)
                RestoreMana(fighter, Share(MaximaOf(fighter).Mana, effect.Mana), cause);
        }
        foreach (var (effect, cause, _) in ClassEffects<BloodSupplyTurnRestore>(fighter).ToList())
            if (fighter.Alive && fighter.Classes.BloodSupplies > 0)
            {
                ChangeBloodSupplies(fighter, -1, cause);
                if (effect.Hp > 0)
                    Heal(fighter, Share(MaximaOf(fighter).Hp, effect.Hp), cause, fighter);
                if (effect.Mana > 0)
                    RestoreMana(fighter, Share(MaximaOf(fighter).Mana, effect.Mana), cause);
            }
        foreach (var (effect, cause, _) in ClassEffects<TurnStartMaxHpLossPercent>(fighter).ToList())
            Lose(fighter, Share(MaximaOf(fighter).Hp, effect.Amount), [], cause, null, leaves: effect.LeavesLastHp ? 1 : 0);
    }

    // Damage has left somebody low: a passive's help, once a day (3937–3961). If nobody can come it isn't used up.
    void ClassesAnswerLowHp(Fighter fighter)
    {
        foreach (var (cause, trigger) in TriggersOf(fighter, ClassTrigger.LowHp))
        {
            if (fighter.Classes.Resting.Contains(cause.Id) || !IsWounded(fighter, trigger.ThresholdPercent))
                continue;
            // It rests before it does anything: that may hurt its bearer again.
            var before = _events.Count;
            fighter.Classes = fighter.Classes.Rest(cause.Id);
            Fire(fighter, null, trigger, cause);
            if (_events.Count == before)
                fighter.Classes = fighter.Classes.Wake(cause.Id);
        }
    }

    // Somebody fell: their Standards with them, then what it is to who called them, or to those who fought them.
    void ClassesAnswerFall(Fighter fallen, Fighter? by, Fighter? killer)
    {
        foreach (var standard in _fighters.Where(other => other.Alive && other.SummonedBy == fallen.Id && other.CalledAs == StandardId).ToList())
        {
            SetHp(standard, 0);
            Tell(new Fell(standard.Id, null));
        }
        if (by is not null)
            Unmark(fallen, by);
        if (fallen.SummonedBy is { } caller)
        {
            if (Find(caller) is { Alive: true } summoner)
                FireAll(summoner, ClassTrigger.SummonFalls);
            return;
        }
        if (killer is { Alive: true })
            FireAll(killer, ClassTrigger.Kill, fallen);
        foreach (var foe in FoesOf(fallen).ToList())
            FireAll(foe, ClassTrigger.EnemyFalls, fallen);
    }

    // ---------- Foretelling ----------

    // The first thing a fighter does in its turn shows whether somebody foretold it (recordTurnAction, 1704–1728).
    void Acted(Fighter fighter, string action)
    {
        foreach (var timed in fighter.Effects.Where(timed => timed.Effect is BattleEffect.Foretold).ToList())
        {
            fighter.Effects = [.. fighter.Effects.Where(other => !ReferenceEquals(other, timed))];
            if (timed.By is not { } id || Find(id) is not { Alive: true } teller)
                continue;
            var foretold = (BattleEffect.Foretold)timed.Effect;
            var right = foretold.Action == (action is ActionRestriction.Guard or ActionRestriction.Evade ? Defend : action);
            Tell(new ForetellingTold(teller.Id, fighter.Id, action, right, Of(timed)));
            var (percent, turns) = right ? (foretold.Defense, foretold.Turns) : (foretold.WrongDefense, 1);
            foreach (var defense in DefenseKeys.All)
                Put(teller, Lasting(teller, "foretelling", timed.Name, new BattleEffect.DefensePercent(defense, percent), turns, teller));
            if (right && foretold.DamageTaken != 0)
                Put(teller, Lasting(teller, "foretelling", timed.Name, new BattleEffect.DamageTakenPercent(foretold.DamageTaken), turns, teller));
        }
    }

    /// <summary>What can be foretold of somebody's next turn: an attack, a spell, a skill, an item, Meditate, or that they defend (Guard or Evade).</summary>
    public const string Defend = "defend";

    public static IReadOnlyList<string> Foretellable { get; } =
        [ActionRestriction.Attack, ActionRestriction.Spell, ActionRestriction.Skill, Defend, ActionRestriction.Meditate, ActionRestriction.Item];
}
