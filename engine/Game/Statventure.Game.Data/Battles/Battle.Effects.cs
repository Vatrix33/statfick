using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// Effects that last (GM5 step A3; the old applyTimedEffects, combat.js 4492–4526; Docs/Game/Survey/combat-rules-a.md, 6).
public sealed partial class Battle
{
    /// <summary>
    /// Puts a lasting effect on a fighter, by the rules: nothing on the fallen, nothing harmful on one immune to it (but what
    /// can't be prevented), no stun on the steadfast and those whom none holds, and what a ward washes away is gone at once. The same source's same effect is replaced, and one stun at most is
    /// there: the longer (GM5-8); what holds in a way of its own lies beside it. Gives whether it took hold.
    /// </summary>
    internal bool Put(Fighter fighter, TimedEffect effect)
    {
        var stun = effect.Effect is BattleEffect.Stun;
        if (stun && effect.Ends is null)
            throw new ArgumentException($"the stun \"{effect.Key}\" has no end", nameof(effect));
        if (!fighter.Alive || Refuses(fighter, effect))
            return false;
        if (stun && fighter.Effects.Any(other => HoldsAlike(other, effect) && other.Ends >= effect.Ends))
            return false;
        if (WashedAway(fighter, effect))
            return false;
        if (_with is var (barrier, _))
            effect = effect with { With = barrier };
        fighter.Effects = [.. fighter.Effects.Where(other => stun ? !HoldsAlike(other, effect)
            : other.Key != effect.Key || !other.Effect.Slot.Equals(effect.Effect.Slot)), effect];
        Tell(new EffectBegan(fighter.Id, effect) { Turns = effect.Ends is null ? null : TurnsLeft(fighter, effect) });
        if (ChangesMaxHp(effect))
            LoseSurplus(fighter, Of(effect));
        if (effect.Effect is BattleEffect.Held { Effect: StatusFullAt })
            FillUp(fighter, effect.By, Of(effect));
        return true;
    }

    // Whether the fighter can't have an effect: a harmful one that can be kept off, on one immune to those, a stun on the
    // steadfast or one whose class is immune to it, or a status it withstands.
    bool Refuses(Fighter fighter, TimedEffect effect) =>
        effect.Effect.Harmful && !effect.Unpreventable && RefusesDebuffs(fighter) || effect.Effect is BattleEffect.Stun { Given: false } && CannotBeStunned(fighter)
        || effect.Effect is BattleEffect.Status status && Withstands(fighter, status, effect.Unpreventable);

    bool CannotBeStunned(Fighter fighter) => fighter.Bears<BattleEffect.Steadfast>() || ClassEffects<StunImmunity>(fighter).Any();

    // Puts an effect on a fighter; whoever can't have it says so.
    void Afflict(Fighter fighter, TimedEffect effect, Cause cause)
    {
        if (!Put(fighter, effect) && fighter.Alive && Refuses(fighter, effect))
            Tell(new EffectRefused(fighter.Id, effect, cause));
    }

    // Takes a harmful effect away before its time, and with it what held as long as it lasted.
    void Wash(Fighter fighter, TimedEffect harmful, Cause cause)
    {
        fighter.Effects = [.. fighter.Effects.Where(timed => !ReferenceEquals(timed, harmful))];
        Tell(new EffectCured(fighter.Id, harmful, cause));
        var last = new List<Last>();
        if (HasCompany(harmful))
            EndCompany(fighter, harmful.Key, last);
        PlayLast(last);
    }

    /// <summary>An effect as it is put on a bearer now, to last so many turns.</summary>
    internal TimedEffect Lasting(Fighter bearer, string key, string name, BattleEffect effect, double turns, Fighter? by) =>
        new(key, name, effect) { Ends = EndsAfter(bearer, effect, JsNumbers.ToInt(JsValues.ToInteger(turns))), By = by?.Id };

    /// <summary>Whether nothing harmful takes hold on the fighter: its race's gift (the Satyr's) or an elixir's.</summary>
    bool RefusesDebuffs(Fighter fighter) => fighter.Bears<BattleEffect.DebuffImmune>() || RaceEffects<DebuffImmunity>(fighter).Any();

    /// <summary>
    /// The number of the bearer's own turn at whose start an effect put on it now ends, so that it lasts <paramref name="turns"/>
    /// turns, 1 at the least (GM5-16): that many whole turns of the bearer. Put on in the bearer's own turn, that turn is the
    /// first of them. What strikes, heals, stuns or gives Action Points as a turn starts does so that many times.
    /// </summary>
    internal int EndsAfter(Fighter bearer, BattleEffect effect, int turns)
    {
        var starting = _starting == bearer.Id;
        return TurnIn(bearer, Math.Max(1L, turns) + effect switch
        {
            // A turn's start takes these before it ends them, so the start they end at is the last that counts; the turn that is
            // just starting is a stun's first.
            BattleEffect.Stun or BattleEffect.Status { Kind.Stuns: true } or BattleEffect.Rest => starting ? -1 : 0,
            BattleEffect.Burn or BattleEffect.Poison or BattleEffect.Regeneration or BattleEffect.DelayedLoss or BattleEffect.Status { ActsEachTurn: true }
                or BattleEffect.Held { Effect: TurnStartMaxHpLossPercent or TurnStartRestorePercent }
                or BattleEffect.Trigger { Part.At: SpellPart.Trigger.TurnStart } => 0,
            // Given after a turn's start has ended what is over: a turn that has started gave its own already.
            BattleEffect.TurnActionPoints => starting ? 0 : 1,
            _ => WholeTurns(bearer),
        });
    }

    /// <summary>
    /// The number of a fighter's own turn that is so many after the one it has now, <see cref="BattleState.Longest"/> at the most: the largest numbers a
    /// mod may write would turn round, and what was to last longest would be over at once.
    /// </summary>
    internal static int TurnIn(Fighter fighter, long turns) => fighter.Turns + (int)Math.Min(turns, BattleState.Longest);

    // Whether the next turn's start is still that of the first whole turn: not in the bearer's own turn, which is the first itself.
    int WholeTurns(Fighter bearer) => _starting == bearer.Id || _current == bearer.Id ? 0 : 1;

    /// <summary>
    /// What a battle's start does by the artifacts worn (<c>triggerArtifactBattleStart</c>, 657–684), before anybody's first
    /// turn.
    /// </summary>
    void StartArtifacts(Fighter wearer)
    {
        if (!wearer.Alive)
            return;
        foreach (var (item, horn) in ArtifactEffects<BattleStartWeaponPowerPercent>(wearer).ToList())
            Put(wearer, Lasting(wearer, $"artifact:{wearer.Id}:warcry", item.Name, new BattleEffect.WeaponDamagePercent(horn.Amount), horn.DurationTurns, wearer));
        var phials = ArtifactEffects<BattleStartBarrierPercent>(wearer).ToList();
        if (phials.Count > 0)
        {
            wearer.Barrier = Math.Max(wearer.Barrier, Math.Floor(MaximaOf(wearer).Hp * phials.Sum(phial => phial.Effect.Amount) / 100));
            Tell(new BarrierRaised(wearer.Id, wearer.Barrier, Of(phials[0].Item)));
        }
        foreach (var (item, pin) in ArtifactEffects<BattleStartPartyStatsPercent>(wearer).ToList())
            foreach (var ally in _fighters.Where(other => other.Side == wearer.Side).ToList())
                Put(ally, Lasting(ally, $"artifact:{wearer.Id}:rally", item.Name, new BattleEffect.AttributePercent(null, pin.Amount), pin.DurationTurns, wearer));
        foreach (var (item, banner) in ArtifactEffects<PartyDamageArmorPercent>(wearer).ToList())
        {
            var before = _banners.GetValueOrDefault(wearer.Side);
            _banners[wearer.Side] = new(before.Damage + banner.Amount, before.Armor + (banner.Armor ?? 0));
            Tell(new BannerRaised(wearer.Id, wearer.Side, banner.Amount, banner.Armor ?? 0, Of(item)));
        }
    }
}
