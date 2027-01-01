using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// The turns (GM5 step A3; the old advance, expire, endTurn and predict, combat.js 930–1073, 1231–1321 and 1741–1751;
// Docs/Game/Survey/combat-rules-a.md, 3). What classes do as a turn starts is in Battle.ClassTriggers.cs, the bosses' part comes
// with GM13.
public sealed partial class Battle
{
    /// <summary>
    /// The battle begins: what classes do at its start, then what artifacts do, one bearer after another, then the first turn.
    /// Once only.
    /// </summary>
    public IReadOnlyList<BattleEvent> Start() => Happened(() =>
    {
        if (_fighters.Any(fighter => fighter.Turns > 0))
            throw new InvalidOperationException("the battle has started already");
        StartClasses();
        foreach (var fighter in _fighters)
            StartArtifacts(fighter);
        Tell(new BattleBegan());
        Advance();
    });

    /// <summary>Whose turn it is ends it, and the next one's starts. What is left of its Action Points is lost.</summary>
    public IReadOnlyList<BattleEvent> EndTurn() => Happened(() =>
    {
        Tell(new TurnEnded((Current ?? throw new InvalidOperationException("it is nobody's turn")).Id));
        Advance();
    });

    /// <summary>
    /// The ids of the next fighters to have a turn, in order, if everybody only ended theirs (GM5-17): the real rules on a
    /// copy, so whoever will fall as its turn starts is not in it, and whoever will act in spite of a stun is. What chance may
    /// do is left out. Shorter when nobody is left who could act, or where the battle surely ends.
    /// </summary>
    public IReadOnlyList<string> Forecast(int turns = 10)
    {
        var ahead = new Battle(this) { _foretelling = true };
        var order = new List<string>();
        while (Outcome is null && order.Count < turns)
        {
            ahead._events.Clear();
            ahead.Advance();
            if (ahead._current is not { } next)
                break;
            order.Add(next);
        }
        return order;
    }

    /// <summary>
    /// Pushes the fighter's turn meter on, or back below 0 (<c>shiftTurnMeter</c>): never to a turn by itself, and never back
    /// for one whose turn and Speed are locked (Peace and Balance).
    /// </summary>
    internal void PushMeter(Fighter fighter, double amount)
    {
        if (amount >= 0 || !SpeedLocked(fighter))
            fighter.Meter = Math.Min(TurnMeter.Pushed, Math.Max(0, fighter.Meter + amount));
    }

    bool SpeedLocked(Fighter fighter) => Rules.Sheets.Equipment(fighter.Sheet).SpeedLock;

    // The next one able to act gets the turn. Every turn lost brings a stun nearer its end, so somebody does in the end, as
    // long as one stands who can.
    void Advance()
    {
        (_current, ActionPoints) = (null, 0);
        while (NextFighter() is { } next)
        {
            // Whoever fell as this turn started may have been the last: then nobody's turn begins, and nothing more hurts
            // anybody (GM5-26; the old game went on to the next one's start).
            if (Begin(next) is not { } has)
                return;
            if (!has)
                continue;
            Tell(new TurnBegan(next.Id, ActionPoints));
            return;
        }
    }

    // A fighter's turn starts. Whether it can act in it, with its Action Points then; none: the battle is over.
    bool? Begin(Fighter fighter)
    {
        // A stun counts as it was before this turn's start took it off, so one of three turns costs three.
        var stunned = fighter.Stunned;
        var (sheltered, how) = HeldNow(fighter);
        _starting = fighter.Id;
        StartTurn(fighter);
        _starting = null;
        if (Verdict() is not null)
            return null;
        stunned |= fighter.Bears<BattleEffect.Stun>();
        sheltered |= HeldNow(fighter).Sheltered;
        if (!fighter.Alive)
            return false;
        if (fighter.Traits.StaysTurns < fighter.Turns)
        {
            SetHp(fighter, 0);
            Tell(new WentHome(fighter.Id));
            TakeAlong(fighter);
            return false;
        }
        if (fighter.Traits.Inert)
            return false;
        if (stunned && !fighter.Bears<BattleEffect.Steadfast>() || sheltered)
        {
            fighter.LastLostTurn = fighter.Turns;
            StretchRespites(fighter);
            Tell(new TurnLost(fighter.Id) { How = how });
            return false;
        }
        _current = fighter.Id;
        ActionPoints = StartingActionPoints(fighter);
        return true;
    }

    /// <summary>
    /// The one whose turn comes next, everybody's meter run on to it; none when nobody stands who could act. If all of those
    /// have lost all their Speed they are taken as equally quick, so a battle can't stand still.
    /// </summary>
    Fighter? NextFighter()
    {
        // Whoever's own Phoenix Plume will raise them keeps their place.
        var standing = _fighters.Where(fighter => fighter.Alive || RisesAtItsTurn(fighter)).ToList();
        if (standing.All(fighter => fighter.Traits.Inert))
            return null;
        var speeds = standing.Select(MeterSpeedOf).ToArray();
        if (!standing.Where((fighter, i) => !fighter.Traits.Inert && speeds[i] > 0).Any())
            for (var i = 0; i < speeds.Length; i++)
                speeds[i] = standing[i].Traits.Inert ? speeds[i] : 1;
        // Turns that only pass come no more often than this for each one somebody can act in, however quick the thing is.
        var quickest = standing.Zip(speeds).Max(one => one.First.Traits.Inert ? 0 : one.Second);
        for (var i = 0; i < speeds.Length; i++)
            if (standing[i].Traits.Inert)
                speeds[i] = Math.Min(speeds[i], quickest * MostIdleTurns);
        var meters = standing.Select(fighter => fighter.Meter).ToArray();
        var next = TurnMeter.Next(meters, speeds);
        for (var i = 0; i < meters.Length; i++)
            standing[i].Meter = meters[i];
        return standing[next];
    }

    // Far beyond any thing's real Speed: only so that no broken save and no mod can make a battle stand still.
    const double MostIdleTurns = 1000;

    // How fast the fighter's turn meter fills: its Speed, and what classes give for this alone (1237).
    internal double MeterSpeedOf(Fighter fighter) => AttributesOf(fighter).Speed * (1 + ClassTotal<TurnMeterGainPercent>(fighter, effect => effect.Amount) / 100);

    // The Action Points a turn starts with: what waits to be taken off is taken now, in its order, and an Hourglass of Haste
    // adds to the first turn after it, above the usual number too.
    double StartingActionPoints(Fighter fighter)
    {
        var points = ActionPointsOf(fighter);
        var waiting = fighter.Waiting;
        var shock = EndShocks(fighter);
        if ((waiting != WaitingLosses.None || shock > 0) && fighter.Bears<BattleEffect.Steadfast>())
            Tell(new FootingKept(fighter.Id));
        else
            foreach (var (loss, amount) in new[] { (ActionPointLoss.Roots, waiting.Roots), (ActionPointLoss.Spell, waiting.Spells), (ActionPointLoss.Stagger, waiting.Stagger), (ActionPointLoss.Traps, waiting.Traps), (ActionPointLoss.Shock, shock) })
                if (amount > 0)
                {
                    points = Math.Max(0, points - amount);
                    Tell(new ActionPointsLost(fighter.Id, amount, loss));
                }
        fighter.Waiting = WaitingLosses.None;
        if (fighter.Turns == 1)
            foreach (var (item, haste) in ArtifactEffects<FirstTurnAp>(fighter))
            {
                points += haste.Amount;
                Tell(new ActionPointsGained(fighter.Id, haste.Amount, Of(item)));
            }
        return points;
    }

    // What happens as a fighter's turn starts, in the old order. Once it has fallen nothing more does (GM5-7).
    void StartTurn(Fighter fighter)
    {
        LiftCover(fighter);
        TurnPage(fighter);
        fighter.Turns++;
        WaitDebuffs(fighter);
        SecondWind(fighter);
        KiReturns(fighter);
        if (fighter.Traits.TurnStartManaPercent > 0)
            RestoreMana(fighter, MaximaOf(fighter).Mana * fighter.Traits.TurnStartManaPercent / 100, new(CauseKind.Nature, fighter.Id, fighter.Name));
        RaceRestores(fighter);
        ClassesTurnStart(fighter);
        foreach (var timed in On<BattleEffect.Burn>(fighter))
            if (fighter.Turns >= timed.Begins)
            {
                string[] elements = timed.Effect.Element is { } element ? [element] : [];
                Lose(fighter, OfNoHit(fighter, Share(MaximaOf(fighter).Hp, timed.Effect.Percent), elements), elements, timed.Cause, timed.By);
            }
        foreach (var timed in On<BattleEffect.Poison>(fighter))
            Lose(fighter, OfNoHit(fighter, PoisonDamage(fighter, timed.Effect, timed.By), "nature"), ["nature"], timed.Cause, timed.By);
        RenewFields(fighter);
        SufferStatuses(fighter);
        foreach (var timed in On<BattleEffect.Regeneration>(fighter))
        {
            if (timed.Effect.Hp > 0)
                Heal(fighter, Share(MaximaOf(fighter).Hp, timed.Effect.Hp), timed.Cause, timed.By);
            if (timed.Effect.Mana > 0)
                RestoreMana(fighter, Share(MaximaOf(fighter).Mana, timed.Effect.Mana), timed.Cause);
        }
        foreach (var timed in On<BattleEffect.DelayedLoss>(fighter))
            if (timed.Ends <= fighter.Turns)
                Lose(fighter, Share(fighter.Sheet.Hp, timed.Effect.Percent), [], timed.Cause, timed.By);
        AtMoment(fighter, SpellPart.Trigger.TurnStart);
        RaisePlume(fighter);
        Artifacts(fighter);
        CallStars(fighter);
        EndEffects(fighter);
        EndWeatherOf(fighter);
        EndFieldsOf(fighter);
        EndSkills(fighter);
        TurnSeason(fighter);
    }

    // The effects of a kind on the fighter as they are now, each with who caused it.
    List<(T Effect, int Begins, int? Ends, Cause Cause, Fighter? By)> On<T>(Fighter fighter) where T : BattleEffect =>
        [.. fighter.Effects.Where(timed => timed.Effect is T).Select(timed => ((T)timed.Effect, timed.Begins, timed.Ends, Of(timed), timed.By is { } id ? Find(id) : null))];

    // A cover ends as its owner's turn starts; one whose owner has fallen, as its bearer's does.
    void LiftCover(Fighter fighter)
    {
        foreach (var other in _fighters)
            End(other, timed => timed.UntilTurnOf is { } owner && (owner == fighter.Id || other == fighter && Find(owner) is not { Alive: true }));
    }

    void SecondWind(Fighter fighter)
    {
        var maximum = MaximaOf(fighter).Hp;
        foreach (var (item, wind) in ArtifactEffects<LowHpTurnStartHealPercent>(fighter))
            if (fighter.Sheet.Hp < maximum * wind.ThresholdPercent / 100)
                Heal(fighter, Share(maximum, wind.Amount), Of(item), fighter);
    }

    // The Troll's Creature of Gluttony: not while the damage it can't bear is a few turns old.
    void RaceRestores(Fighter fighter)
    {
        if (ActorRules.RaceOf(fighter.Sheet, Rules.Sheets) is not { } race)
            return;
        foreach (var effect in race.Passive.Effects.OfType<TurnStartRestorePercent>().Where(effect => effect.Hp > 0))
            if (!IsBurnt(fighter, effect))
                Heal(fighter, Share(MaximaOf(fighter).Hp, effect.Hp), new(CauseKind.Race, fighter.Sheet.Race!, race.Passive.Name), fighter);
    }

    static bool IsBurnt(Fighter fighter, TurnStartRestorePercent effect)
    {
        var stopping = JsValues.ToLowerCase(effect.UnlessDamagedByElement);
        var turns = Math.Max(0, JsValues.ToInteger(effect.LookbackTurns));
        return stopping.Length > 0 && fighter.DamageHistory.Any(damage => damage.Element == stopping && fighter.Turns - damage.Turn <= turns);
    }

    // A poison with a share of the maximum always does something, a resisted one too; its owner's artifacts strengthen it.
    double PoisonDamage(Fighter fighter, BattleEffect.Poison poison, Fighter? owner)
    {
        var damage = Math.Max(0, poison.Amount) + Math.Floor(MaximaOf(fighter).Hp * Math.Max(0, poison.PercentMaxHp) / 100);
        if (poison.Resisted)
            damage = Math.Floor(damage * Math.Clamp(1 - ResistanceOf(fighter, "nature", false) / 100, 0, 2));
        if (poison.PercentMaxHp > 0 && damage == 0)
            damage = 1;
        return damage * (1 + ArtifactDamagePercent(owner, fighter) / 100);
    }

    // The worn artifacts' part (artifactTurnStart, 629–656).
    void Artifacts(Fighter fighter)
    {
        var vials = ArtifactEffects<TurnStartHealPercent>(fighter).ToList();
        if (vials.Count > 0)
            Heal(fighter, Share(MaximaOf(fighter).Hp, vials.Sum(vial => vial.Effect.Amount)), Of(vials[0].Item), fighter);
        var stones = ArtifactEffects<TurnStartManaPercent>(fighter).ToList();
        if (stones.Count > 0)
            RestoreMana(fighter, Share(MaximaOf(fighter).Mana, stones.Sum(stone => stone.Effect.Amount)), Of(stones[0].Item));
        foreach (var (item, bead) in ArtifactEffects<TurnStartCleanseChance>(fighter))
        {
            var harmful = fighter.Effects.Where(timed => timed.Curable).ToList();
            if (!fighter.Alive || harmful.Count == 0 || !Roll(bead.Amount))
                continue;
            Wash(fighter, harmful[(int)Math.Floor(_random() * harmful.Count)], Of(item));
            break;
        }
    }

    // What is over ends: an Undying Draught heals as it goes, an elixir takes its toll.
    void EndEffects(Fighter fighter)
    {
        var last = new List<Last>();
        foreach (var timed in End(fighter, timed => timed.Ends <= fighter.Turns, last))
        {
            if (timed.Effect is BattleEffect.Undying { HealPercent: > 0 } draught)
                Heal(fighter, Share(MaximaOf(fighter).Hp, draught.HealPercent), Of(timed), fighter);
            foreach (var after in timed.Aftermath)
                Put(fighter, new($"{timed.Name}:aftermath", after.Name ?? $"{timed.Name} (toll)", after.Effect) { Ends = EndsAfter(fighter, after.Effect, after.Turns), By = timed.By, Unpreventable = true });
        }
        PlayLast(last);
    }

    // What waited for the end of one of them is noted for whoever asks for it; else it plays at once.
    List<TimedEffect> End(Fighter fighter, Func<TimedEffect, bool> over, List<Last>? last = null)
    {
        var ended = fighter.Effects.Where(over).ToList();
        if (ended.Count > 0)
            fighter.Effects = [.. fighter.Effects.Where(timed => !over(timed))];
        foreach (var timed in ended.Where(_ => fighter.Alive))
            Tell(new EffectEnded(fighter.Id, timed));
        if (ended.FindLast(ChangesMaxHp) is { } raised)
            LoseSurplus(fighter, Of(raised));
        var ends = last ?? [];
        foreach (var held in ended.Where(HasCompany))
            EndCompany(fighter, held.Key, ends);
        if (last is null)
            PlayLast(ends);
        return ended;
    }
}
