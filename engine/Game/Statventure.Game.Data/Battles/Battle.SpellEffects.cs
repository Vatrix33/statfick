using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// What a spell changes for some turns that no attribute and no defence says, and what it does to turns and Action Points (GM7 step A24; Docs/Game/Magic.md, "Effects"): damage by its
// element, against one alone or of the next blows, misses, the maximum HP, who may flee, cast and be chosen. Each kind lasts as the data says it (BattleEffect.Held), and each has one place
// that asks it, here or called from where such a thing is asked already.
public sealed partial class Battle
{
    // ---------- Turns and Action Points ----------

    // Action Points at once to the one whose turn it is, or off somebody's next turn.
    void ChangePoints(Fighter fighter, int amount, Cause cause)
    {
        if (amount >= 0)
        {
            GiveBack(fighter, amount, cause);
            return;
        }
        // As roots take them, but in words of its own.
        TakeNext(fighter, -(double)amount, ActionPointLoss.Spell, cause);
    }

    // ---------- Damage ----------

    // What lasts on one makes damage of these elements larger, in percent (below 0: smaller). Of a blow's two elements each does it for its share, as with resistances; of a spell's the one
    // that is lowered least counts.
    double ElementTakenPercent(Fighter target, IReadOnlyList<string> elements, double secondShare = 0, HitKind? kind = null)
    {
        // A status, a poison or thorns are no attack: only what counts whatever it comes from counts for them.
        var wards = ClassEffects<IncomingElementDamagePercent>(target).Select(ward => ward.Effect).Where(ward => ward.AttackKinds.Count == 0 || kind is { } its && Counts(ward.AttackKinds, its)).ToList();
        if (wards.Count == 0 || elements.Count == 0)
            return 0;
        var each = elements.Select(element => wards.Where(ward => ward.Elements.Contains(element)).Sum(ward => ward.Amount)).ToList();
        return each is [var first, var second] && secondShare > 0 ? first * (1 - secondShare / 100) + second * (secondShare / 100) : each.Max();
    }

    // What makes every damage one takes larger or smaller, whatever it comes from: what says so without a limit (GM7-77). What is for so many hits is for hits alone.
    double AlwaysTakenPercent(Fighter target) => Total<BattleEffect.DamageTakenPercent>(target, effect => effect.Amount)
        + ClassTotal<IncomingAttackDamagePercent>(target, effect => effect is { AttackKinds.Count: 0, Hits: <= 0 } ? effect.Amount : 0);

    // Damage that is no hit's (a burn's, a poison's, a status's, an ally's share), by what lasts on one against all damage and against its elements; 1 at the least, if anything gets through at all.
    double OfNoHit(Fighter fighter, double amount, params IReadOnlyList<string> elements) => AlwaysTakenPercent(fighter) + ElementTakenPercent(fighter, elements) is var percent && (percent == 0 || amount < 1) ? amount
        : percent <= -100 ? 0 : Math.Max(1, SpellNumbers.Down(amount * (1 + percent / 100)));

    // What lasts on the striker for its damage to one alone (whoever put it there), or for its next attacks and spells. A share of a hit has in it what counts against everybody (GM5-9), and
    // what counts against one alone only where the hit it is a share of struck that one.
    double DealtPercent(Hit hit, Fighter target) => DealtBy(hit.By, hit.Kind, hit.Foreseen, hit.Toll).Sum(one => (one.Dealt.AgainstCaster ? one.By == target.Id && !hit.Struck.Contains(target) : !hit.Settled) ? one.Dealt.Amount : 0);

    // The same for what is no hit of its own (thorns, a trap, an Arrowtip Rain): only what counts against this one alone, whatever the kind of damage.
    double DealtToOnePercent(Fighter by, Fighter target) => DealtBy(by, HitKind.Extra, false, false).Sum(one => one.Dealt.AgainstCaster && one.By == target.Id ? one.Dealt.Amount : 0);

    IEnumerable<(DamageDealtPercent Dealt, string? By)> DealtBy(Fighter by, HitKind kind, bool foreseen, bool toll)
    {
        foreach (var timed in by.Effects.Where(timed => timed.Effect is BattleEffect.Held { Hits: null }).Concat(toll ? [] : NextOf(by, foreseen)))
            if (timed.Effect is BattleEffect.Held { Effect: DamageDealtPercent dealt } && Counts(dealt.AttackKinds, kind))
                yield return (dealt, timed.By);
    }

    // What the one who acts had for its next attacks and spells as it began, and what it has struck with since, hit or miss.
    readonly List<TimedEffect> _forNext = [];
    readonly List<HitKind> _struckWith = [];

    static bool IsForNext(TimedEffect timed) => timed.Effect is BattleEffect.Held { Hits: not null, Effect: DamageDealtPercent };

    // What waits for the attack or the spell that somebody's damage is part of: all that was there as it began, for the whole of it. Thorns, a bomb, a toll and what a turn's start brings are part of none.
    IEnumerable<TimedEffect> NextOf(Fighter by, bool foreseen) => foreseen ? by.Effects.Where(IsForNext) : _acting == by.Id ? _forNext : [];

    void Strikes(Fighter by, HitKind kind)
    {
        if (_acting == by.Id)
            _struckWith.Add(kind);
    }

    // The action before is over: one that struck, hit or miss, is one of those that such an effect was for, however many it struck. What the action itself put on its fighter is for the next.
    void CountAction(Fighter? begins)
    {
        if (_forNext.Count > 0 && _acting is { } acting && Find(acting) is { } fighter)
            fighter.Effects = [.. fighter.Effects.SelectMany<TimedEffect, TimedEffect>(timed =>
                timed.Effect is not BattleEffect.Held { Effect: DamageDealtPercent dealt } held || !_forNext.Exists(next => ReferenceEquals(next, timed)) || !_struckWith.Any(kind => Counts(dealt.AttackKinds, kind)) ? [timed]
                    : held.Hits is > 1 and var hits ? [timed with { Effect = held with { Hits = hits - 1 } }] : [])];
        _forNext.Clear();
        _struckWith.Clear();
        if (begins is not null)
            _forNext.AddRange(begins.Effects.Where(IsForNext));
    }

    // ---------- Misses ----------

    // The chance that an attack or a spell which would hit one misses all the same.
    double MissChance(Fighter target, HitKind kind) => ClassTotal<IncomingAttackMissChance>(target, misses => kind == HitKind.Spell ? misses.AttackKinds.Contains(NameOf(kind)) ? misses.Amount : 0
        : Counts(misses.AttackKinds, kind) ? misses.Amount : 0);

    // One draw, where there is such a chance.
    bool Eludes(Fighter target, Weapon weapon) => MissChance(target, KindOf(weapon)) is > 0 and var chance && Roll(chance);

    // ---------- The maximum HP ----------

    static bool ChangesMaxHp(TimedEffect timed) => timed.Effect is BattleEffect.Held { Effect: MaxHpPercent };

    // HP above a maximum that has fallen are lost. That is no damage: nothing keeps it off and nothing answers it.
    void LoseSurplus(Fighter fighter, Cause cause)
    {
        var most = Math.Max(1, MaximaOf(fighter).Hp);
        var over = fighter.Sheet.Hp - most;
        if (!fighter.Alive || over <= 0)
            return;
        SetHp(fighter, most);
        Tell(new HpLost(fighter.Id, over, 0, null, cause, null));
    }

    // ---------- Who may do what, and to whom ----------

    /// <summary>What keeps a fighter from fleeing: a status that holds it, or a spell's effect; none: nothing does. It holds nobody else: another of the side can still try for all.</summary>
    public static TimedEffect? HeldBy(Fighter fighter) =>
        fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Status { Kind.HoldsFast: true } or BattleEffect.Held { Effect: FleeDisabled });

    // What forbids it to cast, beside what forbids it to act.
    IEnumerable<Cause> SilencersOf(Fighter fighter) => ClassEffects<SpellcastingDisabled>(fighter).Select(silence => silence.Cause);

    // Whether what strikes one alone can't choose it (Shadow Step); what strikes everybody reaches it.
    bool IsOutOfReach(Fighter fighter) => ClassEffects<Untargetable>(fighter).Any();
}
