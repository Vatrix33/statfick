using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

// Effects that last (GM5 step A3; the old applyTimedEffects, combat.js 4492–4526; Docs/Game/Survey/combat-rules-a.md, 6).
public sealed partial class Battle
{
    /// <summary>
    /// Puts a lasting effect on a fighter, by the rules: nothing on the fallen, nothing harmful on one immune to it (but what
    /// can't be prevented), no stun on the steadfast. The same source's same effect is replaced, and one stun at most is
    /// there: the longer (GM5-8). Gives whether it took hold.
    /// </summary>
    internal bool Put(Fighter fighter, TimedEffect effect)
    {
        var stun = effect.Effect is BattleEffect.Stun;
        if (stun && effect.Ends is null)
            throw new ArgumentException($"the stun \"{effect.Key}\" has no end", nameof(effect));
        if (!fighter.Alive || effect.Effect.Harmful && !effect.Unpreventable && RefusesDebuffs(fighter) || stun && fighter.Bears<BattleEffect.Steadfast>())
            return false;
        if (stun && fighter.Effects.Any(other => other.Effect is BattleEffect.Stun && other.Ends >= effect.Ends))
            return false;
        fighter.Effects = [.. fighter.Effects.Where(other => stun ? other.Effect is not BattleEffect.Stun
            : other.Key != effect.Key || !other.Effect.Slot.Equals(effect.Effect.Slot)), effect];
        Tell(new EffectBegan(fighter.Id, effect));
        return true;
    }

    /// <summary>Whether nothing harmful takes hold on the fighter: its race's gift (the Satyr's) or an elixir's.</summary>
    bool RefusesDebuffs(Fighter fighter) => fighter.Bears<BattleEffect.DebuffImmune>() || RaceEffects<DebuffImmunity>(fighter).Any();

    // The number of the fighter's own turn at whose start something put on it now ends after so many turns. In someone else's
    // turn that covers what is left until the last of them starts; in its own, this turn is the first.
    static int EndsAfter(Fighter fighter, int turns) => fighter.Turns + Math.Max(1, turns);

    /// <summary>
    /// What a battle's start does by the artifacts worn (<c>triggerArtifactBattleStart</c>, 657–684). It comes before
    /// anybody's first turn, so a turn more makes an effect last its bearer's first turns whole.
    /// </summary>
    void StartArtifacts(Fighter wearer)
    {
        if (!wearer.Alive)
            return;
        foreach (var (item, horn) in ArtifactEffects<BattleStartWeaponPowerPercent>(wearer).ToList())
            Put(wearer, new($"artifact:{wearer.Id}:warcry", item.Name, new BattleEffect.WeaponDamagePercent(horn.Amount))
                { Ends = EndsAfter(wearer, JsNumbers.ToInt(JsValues.ToInteger(horn.DurationTurns)) + 1), By = wearer.Id });
        var phials = ArtifactEffects<BattleStartBarrierPercent>(wearer).ToList();
        if (phials.Count > 0)
        {
            wearer.Barrier = Math.Max(wearer.Barrier, Math.Floor(MaximaOf(wearer).Hp * phials.Sum(phial => phial.Effect.Amount) / 100));
            Tell(new BarrierRaised(wearer.Id, wearer.Barrier, Of(phials[0].Item)));
        }
        foreach (var (item, pin) in ArtifactEffects<BattleStartPartyStatsPercent>(wearer).ToList())
            foreach (var ally in _fighters.Where(other => other.Alive && other.Side == wearer.Side).ToList())
                Put(ally, new($"artifact:{wearer.Id}:rally", item.Name, new BattleEffect.AttributePercent(null, pin.Amount))
                    { Ends = EndsAfter(ally, JsNumbers.ToInt(JsValues.ToInteger(pin.DurationTurns)) + 1), By = wearer.Id });
        foreach (var (item, banner) in ArtifactEffects<PartyDamageArmorPercent>(wearer).ToList())
        {
            var before = _banners.GetValueOrDefault(wearer.Side);
            _banners[wearer.Side] = new(before.Damage + banner.Amount, before.Armor + (banner.Armor ?? 0));
            Tell(new BannerRaised(wearer.Id, wearer.Side, banner.Amount, banner.Armor ?? 0, Of(item)));
        }
    }
}
