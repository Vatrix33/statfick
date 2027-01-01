using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// What a spell's hits have beyond their size, and what comes of them (GM7 step A9; Docs/Game/Magic.md, "A cast, in order", 8, and "Effects"): the element
// its target resists least, what is passed by, drains, Mana burnt or stolen, statuses that change or are spent, good effects ended or stolen, and an attack
// with the weapon in hand (the old weapon-charge-all-enemies, combat.js 4100–4115).
public sealed partial class Battle
{
    sealed partial class Casting
    {
        /// <summary>The damage its hits did to each, so far.</summary>
        public Dictionary<Fighter, double> DealtTo { get; } = [];

        /// <summary>The element each resists least, as a hit first asked for it.</summary>
        public Dictionary<Fighter, string> Weakest { get; } = [];
    }

    // Whose barriers the hit that is landing passes by.
    Fighter? _pastBarriersOf;

    // What the hits did, in all and to each.
    static void Count(Casting cast, IReadOnlyList<Fighter> struck, IReadOnlyList<double> lost)
    {
        if (cast.OfTheBlow)
        {
            (cast.OfTheBlow, cast.Dealt) = (false, 0);
            cast.DealtTo.Clear();
        }
        foreach (var (one, damage) in struck.Zip(lost))
            cast.DealtTo[one] = cast.DealtTo.GetValueOrDefault(one) + damage;
        cast.Dealt += lost.Sum();
        cast.Done = cast.Dealt;
    }

    // The element a hit has against this one: its own, the spell's, or the one of the twelve this one resists least, by what the battle shows as the hit
    // begins; one draw among those that are resisted equally little (GM7-21).
    string ElementOf(Casting cast, SpellPart.Damage hit, Fighter one)
    {
        if (hit.Element != SpellPart.Damage.LeastResisted)
            return hit.Element ?? cast.Numbers.Spell.Element;
        if (cast.Weakest.TryGetValue(one, out var known))
            return known;
        var all = ItemNames.SpellElements.Select(element => (Element: element, Resistance: ResistanceOf(one, element, spell: true))).ToList();
        var least = all.Min(element => element.Resistance);
        return cast.Weakest[one] = Pick([.. all.Where(element => element.Resistance == least)]).Element;
    }

    // The status a part puts on this one: the one it names, or that of the element the hit had that it comes with (Holy's own would heal: GM7-48).
    string StatusFor(Casting cast, int at, SpellPart.PutStatus status, Fighter one) => status.Status
        ?? SpellPart.PutStatus.StatusOfElement.GetValueOrDefault(cast.Parts.Take(at + 1).OfType<SpellPart.Damage>().LastOrDefault() is { } hit ? ElementOf(cast, hit, one) : cast.Numbers.Spell.Element, "");

    /// <summary>
    /// What a status goes by that no immunity keeps off, where the hit it comes with costs nothing because its element is resisted wholly: what the hit
    /// would have cost without that resistance (The First Flame, GM7-63); 0: the hit does something, or nothing asks.
    /// </summary>
    double Unresisted(Hit hit, Fighter target, SpellTouch touch) =>
        hit.Power > 0 && touch.Statuses.Any(status => status is { Unpreventable: true, SharePercent: > 0 }) && Landing(hit, target) == 0 ? Landing(hit with { Penetration = double.PositiveInfinity }, target) : 0;

    // The caster regains a share of the damage the hits before did to those its condition holds for, one sum of all of them.
    void Drain(Casting cast, SpellPart.Drain drain)
    {
        var damage = cast.DealtTo.Where(struck => Holds(drain.When, struck.Key, cast)).Sum(struck => struck.Value);
        if (damage <= 0 || drain.Chance is { } chance && !Roll(chance))
            return;
        Heal(cast.Caster, SpellNumbers.Down(Drained(cast.Caster, damage * (drain.Percent ?? 0) / 100)), cast.Cause, cast.Caster);
        RestoreMana(cast.Caster, SpellNumbers.Down(damage * (drain.ManaPercent ?? 0) / 100), cast.Cause);
    }

    // Whoever was struck loses Mana, a share of the damage they took. No more than they had goes to who steals it.
    void BurnMana(Casting cast, SpellPart.ManaBurn burn, Fighter one)
    {
        var taken = TakeMana(one, SpellNumbers.Down(cast.DealtTo.GetValueOrDefault(one) * burn.Percent / 100), cast.Cause, cast.Caster);
        if (burn.Steals)
            RestoreMana(cast.Caster, taken, cast.Cause);
    }

    // A status somebody has lasts longer, starts its turns again or takes more for the rest of them, whoever put it there. It never gets shorter.
    void Change(SpellPart.ChangeStatus change, Fighter one)
    {
        if (StatusOn(one, change.Status) is not { Effect: BattleEffect.Status status } there)
            return;
        // Stronger only once, however often it is asked for (GM7-83); one put on anew is another.
        var (more, times) = (change.MoreTurns ?? 0, status.Strengthened ? 1 : change.Strength ?? 1);
        // One that no turn ends has no turns to change.
        int? ends = there.Ends is not { } now ? null : TurnIn(one, (long)Math.Max(now, change.Renews is true ? EndsAfter(one, status, status.Turns) : now) - one.Turns + more);
        if (ends == there.Ends && times == 1)
            return;
        var changed = there with
        {
            Ends = ends,
            Effect = StatusOf(status.Id, status.Kind, status.Stacks, status.Strength * times, SpellNumbers.Down(status.Amount * times), one) with { Turns = status.Turns + more, Strengthened = status.Strengthened || times != 1 },
        };
        one.Effects = [.. one.Effects.Select(timed => ReferenceEquals(timed, there) ? changed : timed)];
        Tell(new EffectBegan(one.Id, changed) { Turns = ends is null ? null : TurnsLeft(one, changed) });
    }

    // A status that takes HP each turn takes all it has left at once, and is over. Like a reaction that does so, it heals nobody but a Bloodmoon Chalice's bearer (GM5-18, GM5-41).
    void Spend(Casting cast, SpellPart.SpendStatus spend, Fighter one)
    {
        if (StatusOn(one, spend.Status) is not { Effect: BattleEffect.Status status } there)
            return;
        var rest = TollOf(one, there) * TurnsLeft(one, there) * (1 + (spend.MorePercent ?? 0) / 100);
        Drink(cast.Caster, Lose(one, OfNoHit(one, SpellNumbers.Down(rest), status.Kind.Element), [status.Kind.Element], cast.Cause, cast.Caster));
        if (one.Alive && Bears(one, there))
            Wash(one, there, cast.Cause);
    }

    // What a spell can end or steal (GM7-81), and a class's skill end (GM7-106): everything helpful that was put on somebody, a barrier, HP each turn, a ward, a charge and an answer too. Not what nothing takes away (a season's), a status
    // (Blessed, or what a thawed one is spared), what a fighter does or is (a stance, a guard, a trap it laid, a duel, a foretelling), nor a taunt, which helps the others. What holds as long as a barrier stands is
    // no buff of its own: it goes where the barrier goes.
    static bool IsBuff(TimedEffect timed) => !timed.Effect.Harmful && !timed.Incurable && timed.With is null && timed.Effect is not (BattleEffect.Status or BattleEffect.StatusWard { LostTurnsDontCount: true } or BattleEffect.Season
        or BattleEffect.Stanced or BattleEffect.Guarded or BattleEffect.Trap or BattleEffect.Duel or BattleEffect.Foretold or BattleEffect.Held { Effect: TauntChance });

    // Good effects end, the newest first. Stolen, the caster has them for as many turns as were left.
    void Dispel(Casting cast, SpellPart.Dispel dispel, Fighter one)
    {
        var caster = cast.Caster;
        var good = one.Effects.Where(IsBuff).Reverse().Take(dispel.Amount ?? int.MaxValue).ToList();
        // A hit has done something without it; what comes later says nothing of finding none.
        if (good.Count == 0 && !cast.Struck.Contains(one) && cast.At is null)
            Tell(new NothingToDispel(one.Id, cast.Cause));
        var last = new List<Last>();
        foreach (var timed in good)
        {
            var stolen = Take(timed, null);
            if (!HasCompany(timed))
                continue;
            // What holds as long as a barrier stands or a hold lasts, and what waits for its end, goes with it: to the thief, if they bear it now, or it is over.
            if (stolen is not null && Bears(caster, stolen))
                foreach (var its in one.Effects.Where(its => its.With == TieOf(one.Id, timed.Key)).ToList())
                    Take(its, TieOf(caster.Id, timed.Key));
            EndCompany(one, timed.Key, last);
        }
        PlayLast(last);

        // Gives what the caster would have of it; none: nobody has it any more.
        TimedEffect? Take(TimedEffect timed, string? with)
        {
            var stolen = dispel.Steals ? timed with { Ends = timed.Ends is null ? null : EndsAfter(caster, timed.Effect, TurnsLeft(one, timed)), By = caster.Id, With = with } : null;
            one.Effects = [.. one.Effects.Where(other => !ReferenceEquals(other, timed))];
            Tell(new EffectDispelled(one.Id, timed, cast.Cause) { StolenBy = stolen is null ? null : caster.Id });
            if (stolen is not null)
                Afflict(caster, stolen, new Source(timed.Key, cast.Cause) { NeverWorse = true });
            if (ChangesMaxHp(timed))
                LoseSurplus(one, Of(timed));
            return stolen;
        }
    }

    // An attack with the weapon in the first hand on each it is for, one attack however many it strikes, as a skill's sweep is; one that lands also does
    // damage of the spell's element, a share of the weapon's power.
    void AttackWith(Casting cast, SpellPart.WeaponAttack attack)
    {
        var (caster, weapon) = (cast.Caster, LoadoutOf(cast.Caster).Primary);
        var (ranForIt, factor) = (AttackersOf(caster, weapon), FocusOf(caster));
        foreach (var foe in RecipientsOf(cast, attack))
        {
            if (!caster.Alive || !foe.Alive)
                continue;
            // Whoever guards somebody may step in; whom the spell is meant for alone was asked before it began.
            var struck = attack.To == SpellPart.Target ? foe : Redirected(caster, foe, KindOf(weapon));
            if (!Strike(caster, struck, weapon, false, factor, LetGo(caster), out var stopped))
            {
                Missed(caster, struck, weapon);
                continue;
            }
            cast.Struck.Add(struck);
            if (!stopped && caster.Alive && attack.WeaponPercent > 0)
                Count(cast, [struck], [Hurt(new(NumbersOf(caster, weapon).Power * factor * attack.WeaponPercent / 100, [cast.Numbers.Spell.Element], HitKind.Extra, caster, cast.Cause) { Charge = LetGo(caster) }, struck, out stopped)]);
            cast.Landed(struck, stopped);
        }
        AttackOver(caster, weapon, ranForIt);
    }
}
