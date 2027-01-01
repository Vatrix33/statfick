using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// What spells leave waiting (GM7 step A10; Docs/Game/Magic.md, "Effects"; the old next-melee-attack, unarmed-bonus-damage and melee-retaliation, combat.js 2391–2415 and
// 2720–2737): a charge on the weapon, what the next spell gets, and parts that wait for a moment: a turn's start, a blow or a miss they answer, a status somebody puts on an enemy.
// What waits plays its parts as a cast does (Battle.SpellParts.cs), by a Casting of its own that knows the moment.
public sealed partial class Battle
{
    /// <summary>The moment a part plays at that waited for one.</summary>
    /// <param name="Bearer">Whom it waited on.</param>
    /// <param name="Other">The other one of the moment: the enemy who struck, whoever was struck or healed; none: there is none.</param>
    /// <param name="Kind">The kind of the blow or the spell; none: it has to do with none.</param>
    /// <param name="Owner">Whose spell it was.</param>
    /// <param name="Place">Which part of that spell waited.</param>
    sealed record Moment(Fighter Bearer, Fighter? Other, HitKind? Kind, Fighter? Owner, int Place)
    {
        /// <summary>It is a strike of the spell's own, only later (Ball Lightning): it may miss, set off reactions and be answered as the cast's own (GM7-23).</summary>
        public bool Strikes { get; init; }

        /// <summary>It lies on an enemy, or its bearer has fallen: what it takes is a toll as Burning's is, which goes on when its caster has fallen (GM5-7).</summary>
        public bool Toll { get; init; }

        /// <summary>Its bearer has fallen: what it does then is a burst, which sets off reactions as the cast's strikes do (GM7-104).</summary>
        public bool Falls { get; init; }
    }

    sealed partial class Casting
    {
        /// <summary>The moment it plays at; none: the spell is being cast.</summary>
        public Moment? At { get; init; }

        /// <summary>Whether the damage it counts is still the blow's it waited for. From its own first hit on it is its own ("heals you for half of what they take").</summary>
        public bool OfTheBlow { get; set; }

        /// <summary>A caster who has fallen does nothing more; what lies on an enemy goes on.</summary>
        public bool GoesOn => Caster.Alive || At is { Toll: true };
    }

    // Those that are playing: none sets itself off again, so no two answers call each other without an end.
    readonly HashSet<(string Bearer, string Key, object Slot)> _playing = [];

    // The charges that went off in the attack that is being made: they are used up as it is over, however many it struck.
    readonly HashSet<(string Bearer, string Key, object Slot)> _discharged = [];

    // The statuses everybody bore as an attacker's first of them went off: what those of this attack react with, so that none meets what the same attack has just put there.
    readonly Dictionary<string, Dictionary<Fighter, HashSet<string>>> _borne = [];

    static (string, string, object) NameOf(Fighter bearer, TimedEffect timed) => (bearer.Id, timed.Key, timed.Effect.Slot);

    // Whose doing a lasting effect is, whether they stand or not.
    Fighter? OwnerOf(TimedEffect timed) => timed.By is { } id ? Find(id) : null;

    static Cause SpellOf(TimedEffect timed) => new(CauseKind.Spell, new[] { OfSpell, OfSummon }.FirstOrDefault(begins => timed.Key.StartsWith(begins, StringComparison.Ordinal)) is { } begins ? timed.Key[begins.Length..] : timed.Key, timed.Name);

    const string OfSpell = "spell:";

    // Another state of an effect that lies on somebody, or none any more, without a word: it did its work.
    static void Swap(Fighter bearer, TimedEffect timed, BattleEffect? now) =>
        bearer.Effects = [.. bearer.Effects.SelectMany<TimedEffect, TimedEffect>(other => !ReferenceEquals(other, timed) ? [other] : now is null ? [] : [timed with { Effect = now }])];

    // ---------- Left by a spell ----------

    // A part that waits is put on one it is for, with the numbers of this cast.
    void LeaveWaiting(Casting cast, SpellPart part, Fighter one, Source source)
    {
        // Inside another one that waits it has a place of its own.
        var place = PlaceOf(cast, part) + (cast.At is { } at ? (at.Place + 1) * 100 : 0);
        var numbers = new CastNumbers(cast.Numbers.Spell.Element, cast.Numbers.Power, cast.Numbers.Mana, place) { Penetration = cast.Numbers.ChargePenetration };
        BattleEffect effect = part switch
        {
            SpellPart.Trigger trigger => new BattleEffect.Trigger(trigger, numbers) { Left = trigger.Uses, Harms = one.Side != cast.Caster.Side },
            SpellPart.Charge charge => new BattleEffect.Charge(charge, numbers) { Left = charge.Attacks },
            _ => new BattleEffect.NextSpell((SpellPart.NextSpell)part, place),
        };
        // Without turns only its attacks end it, or the barrier it goes with, which it outlasts on nobody; what waits for that one's end waits as long as it stands.
        var turns = part.ForTurns ?? (part is SpellPart.Trigger { At: SpellPart.Trigger.Ends } ? null : _with?.Turns);
        var timed = Lasting(one, source.Key, cast.Cause.Name, effect, turns ?? 1, cast.Caster);
        Afflict(one, turns is null ? timed with { Ends = null } : timed, source);
    }

    // The place of a part among those of its cast that wait, those that go with a barrier or a hold too: what the same spell leaves on one fighter more than once lies side by side by it, with what has come back
    // to its caster too.
    static int PlaceOf(Casting cast, SpellPart part)
    {
        static bool IsIn(SpellPart part, SpellPart one) => ReferenceEquals(part, one) || Left(one).Any(left => ReferenceEquals(left, part));
        static IEnumerable<SpellPart> Left(SpellPart one) => CompanyOf(one) is { Count: > 0 } company ? company.SelectMany(Left) : Remains(one) ? [one] : [];
        var at = cast.Parts.TakeWhile(other => !IsIn(part, other)).Count();
        var before = cast.Places?[at] ?? cast.Parts.Take(at).Sum(other => Left(other).Count());
        // (A strike that comes back alone is none of its cast's, and leaves nothing.)
        return at == cast.Parts.Count || ReferenceEquals(cast.Parts[at], part) ? before : before + Left(cast.Parts[at]).TakeWhile(left => !ReferenceEquals(left, part)).Count();
    }

    static bool Remains(SpellPart part) => part is SpellPart.Trigger or SpellPart.Charge or SpellPart.NextSpell && !WaitsForAStep(part);

    // The cast of what waited, as it plays now. Conditions are asked as everybody is at this moment.
    Casting Played(TimedEffect timed, CastNumbers cast, IReadOnlyList<SpellPart> parts, Fighter caster, Fighter? target, Moment moment) =>
        new(caster, new() { Spell = new() { Name = timed.Name, Element = cast.Element, Mana = cast.Mana }, Power = cast.Power }, parts, SpellOf(timed), target, parts.Any(Asks) ? new Battle(this) : this) { At = moment };

    // ---------- Moments ----------

    /// <summary>
    /// A moment comes for somebody: what waits on them for it plays, what came first first, then what a field and what one who was called holds for them. The fallen do nothing (GM5-7) but what
    /// they do as they fall, and nobody answers one who has fallen.
    /// </summary>
    /// <param name="amount">What the blow or the spell took, or what was healed: what a share of it is a share of.</param>
    /// <param name="only">Which of those that wait for such a moment it is one for (a status, an element); none: all.</param>
    void AtMoment(Fighter bearer, string moment, Fighter? other = null, HitKind? kind = null, double amount = 0, Func<SpellPart.Trigger, bool>? only = null)
    {
        var (answers, falls) = (moment is SpellPart.Trigger.Struck or SpellPart.Trigger.Missed, moment == SpellPart.Trigger.Falls);
        foreach (var name in bearer.Effects.Where(timed => timed.Effect is BattleEffect.Trigger waits && waits.Part.At == moment).Select(timed => NameOf(bearer, timed)).ToList())
        {
            if (!bearer.Alive && !falls || answers && other is not { Alive: true })
                break;
            // As it is by now: one before it may have ended it.
            if (bearer.Effects.FirstOrDefault(timed => NameOf(bearer, timed).Equals(name)) is not { Effect: BattleEffect.Trigger waits } timed
                || kind is { } its && !Counts(waits.Part.AttackKinds ?? [], its) || only?.Invoke(waits.Part) == false
                || waits.Part.UsesEachTurn is { } most && waits.LastIn == bearer.Turns && waits.TimesThen >= most)
                continue;
            // A blow is answered by whoever bore it, as thorns and traps are theirs; what somebody is given is its caster's, as a Blessing's healing is, or its bearer's own once
            // that one has fallen. What lies on an enemy is its caster's always, what one who was called has by its spell its own.
            var owner = OwnerOf(timed);
            var caster = waits.Harms ? owner : waits.Part.To == SpellPart.Summoned || owner is not { Alive: true } || answers || moment is SpellPart.Trigger.Hits or SpellPart.Trigger.Attacks ? bearer : owner;
            if (caster is null || !_playing.Add(name))
                continue;
            if (waits is not { Left: null, Part.UsesEachTurn: null })
                Swap(bearer, timed, waits.Left <= 1 ? null : waits with { Left = waits.Left - 1, LastIn = bearer.Turns, TimesThen = waits.LastIn == bearer.Turns ? waits.TimesThen + 1 : 1 });
            var cast = Played(timed, waits.Cast, waits.Part.Then, caster, waits.Harms ? bearer : other,
                new(bearer, other, kind, owner, waits.Cast.Place) { Strikes = moment == SpellPart.Trigger.TurnStart && !waits.Harms, Toll = waits.Harms || falls, Falls = falls });
            PlayAt(cast, moment, amount);
            _playing.Remove(name);
        }
        AtMomentOfFields(bearer, moment, other, kind, amount, only);
        AtMomentOfOthers(bearer, moment, other, kind, amount, only);
    }

    // What waited plays, with what the blow or the healing it waited for has done.
    void PlayAt(Casting cast, string moment, double amount)
    {
        if (amount > 0 && moment != SpellPart.Trigger.Heals)
        {
            var struck = moment == SpellPart.Trigger.Hits ? cast.At!.Other! : cast.At!.Bearer;
            Count(cast, [struck], [amount]);
            cast.OfTheBlow = true;
            cast.Struck.Add(struck);
        }
        cast.Done = amount;
        Happens(cast);
    }

    // A blow or a spell has struck an enemy: what waits on the striker for that, then what the one struck answers. By one that a guard has turned aside nothing comes for the striker (GM7-103).
    void Answer(Fighter striker, Fighter struck, HitKind kind, double dealt, bool stopped = false)
    {
        if (striker.Side == struck.Side)
            return;
        if (!stopped)
            AtMoment(striker, SpellPart.Trigger.Hits, struck, kind, dealt);
        AtMoment(struck, SpellPart.Trigger.Struck, striker, kind, dealt);
    }

    // An attack has missed: the one it was for answers. One with two weapons has if neither hand hit (GM7-101).
    void Missed(Fighter attacker, Fighter target, Weapon weapon) => AtMoment(target, SpellPart.Trigger.Missed, attacker, KindOf(weapon));

    // Somebody has put a status on somebody: their own moment, then that of everybody on their side.
    void HasPut(string? by, Fighter fighter, string status)
    {
        if (by is null || Find(by) is not { } caster)
            return;
        AtMoment(caster, SpellPart.Trigger.PutsStatus, fighter, only: waits => waits.Status == status);
        foreach (var ally in AlliesOf(caster).ToList())
            AtMoment(ally, SpellPart.Trigger.SidePutsStatus, fighter, only: waits => waits.Status == status);
    }

    // ---------- Charges on the weapon ----------

    // What charges a strike with this weapon, what came first first. The off hand's too, for its share (GM7-93): it is the same attack, which uses a charge once.
    static List<TimedEffect> ChargesOn(Fighter fighter, Weapon weapon) =>
        [.. fighter.Effects.Where(timed => timed.Effect is BattleEffect.Charge charge && WeaponFit.Fits(charge.Part.WeaponType ?? "", weapon.Item))];

    // The Armor a charged strike passes by.
    static double PierceOf(List<TimedEffect> charges) => charges.Sum(timed => ((BattleEffect.Charge)timed.Effect).Part.ArmorPiercePercent ?? 0);

    // The damage a charge adds to a strike on this one: a blow's in all but Armor, which doesn't stop it, and resistances, which are those to spells. It is never critical. The first part of its cast is that
    // damage, so that what it leaves comes with it as with a spell's hit.
    (Hit Hit, Casting Cast) AddedBy(TimedEffect timed, Fighter attacker, Fighter target, Weapon weapon, bool offHand, double factor)
    {
        var charge = (BattleEffect.Charge)timed.Effect;
        var cast = Played(timed, offHand ? charge.Cast with { Power = charge.Cast.Power * OffHandShare } : charge.Cast, [new SpellPart.Damage { To = SpellPart.Other, Percent = charge.Part.Percent }, .. charge.Part.Then ?? []],
            attacker, target, new(attacker, target, KindOf(weapon), OwnerOf(timed), charge.Cast.Place));
        var power = SpellNumbers.Exact(PowerOf(cast, charge.Part.Percent) * Math.Max(0, 1 + MoreFor(charge.Part.More, target, cast) / 100));
        return (HitOf(cast, power) with { Kind = KindOf(weapon), Charged = true, Charge = factor, Penetration = charge.Cast.Penetration }, cast);
    }

    // What the charges would add to a strike, each with the reactions it sets off; one that is over by one of them is met by none after it.
    double ForeseenCharges(Fighter attacker, Fighter target, Weapon weapon, bool offHand, double factor)
    {
        var (sum, borne) = (0.0, StatusesOn(target));
        foreach (var timed in ChargesOn(attacker, weapon))
        {
            var hit = AddedBy(timed, attacker, target, weapon, offHand, factor).Hit with { Foreseen = true };
            if (hit.Power <= 0)
                continue;
            var met = Meetings(hit.Elements[0], target, borne);
            sum += Landing(Strengthened(hit, met, new()), target);
            borne.ExceptWith(met.Where(meeting => meeting.Reaction.Ends).SelectMany(meeting => meeting.Statuses).Select(ended => ((BattleEffect.Status)ended.Effect).Id));
        }
        return sum;
    }

    // A strike has landed: each charge adds its damage, which reacts with what the one struck bore as a spell's would (GM7-90), and does what else it brings. A status's share is of the whole attack (GM7-64), as
    // what the striker's weapon attacks heal them by is (GM7-100); a drain goes by what the charge added.
    void Discharge(Fighter attacker, Fighter target, Weapon weapon, bool offHand, double blow, double factor)
    {
        var (whole, borne) = (blow, _borne.GetValueOrDefault(attacker.Id));
        // It is no part of a spell that strikes with the weapon: whom a guard keeps that from, what this sets off reaches.
        var spell = _casting;
        _casting = null;
        foreach (var timed in ChargesOn(attacker, weapon))
        {
            if (!attacker.Alive)
                break;
            _discharged.Add(NameOf(attacker, timed));
            if (borne is null)
                _borne[attacker.Id] = borne = _fighters.ToDictionary(fighter => fighter, StatusesOn);
            var (hit, cast) = AddedBy(timed, attacker, target, weapon, offHand, factor);
            cast.Struck.Add(target);
            Count(cast, [target], [StrikeOne(hit, target, borne.GetValueOrDefault(target, []), TouchOf(cast, 0, target) with { Beside = blow, Reacts = hit.Power > 0 })]);
            cast.Done = blow + cast.Dealt;
            FeedByGear(attacker, whole, whole + cast.Dealt);
            FeedByClasses(attacker, whole, whole + cast.Dealt);
            whole += cast.Dealt;
            Happens(cast, part => !ReferenceEquals(part, cast.Parts[0]));
        }
        _casting = spell;
    }

    // An attack is over, however many it struck: the charges it hit with have one attack fewer. One that missed keeps them.
    void AttackMade(Fighter fighter)
    {
        foreach (var timed in fighter.Effects.Where(timed => timed.Effect is BattleEffect.Charge).ToList())
            if (_discharged.Contains(NameOf(fighter, timed)) && timed.Effect is BattleEffect.Charge { Left: { } left } charge)
                Swap(fighter, timed, left > 1 ? charge with { Left = left - 1 } : null);
        _discharged.RemoveWhere(one => one.Bearer == fighter.Id);
        _borne.Remove(fighter.Id);
        AtMoment(fighter, SpellPart.Trigger.Attacks);
    }

    // ---------- The next spell ----------

    static bool IsFor(SpellPart.NextSpell next, string element) => next.Elements is not { Count: > 0 } elements || elements.Contains(element);

    // What waits for a fighter's next spell adds to its power or takes off its cost, for each element it is for.
    static IEnumerable<SpellPercent> OfTheNext(Fighter fighter, Func<SpellPart.NextSpell, double?> amount) =>
        from next in fighter.Effects.Select(timed => timed.Effect).OfType<BattleEffect.NextSpell>()
        let percent = amount(next.Part) ?? 0
        where percent != 0
        from spells in next.Part.Elements is { Count: > 0 } elements ? elements.Distinct().Select(element => SpellScope.All with { Element = element }) : [SpellScope.All]
        select new SpellPercent(percent, spells);

    // What waited for this spell is gone with it, whether it strikes or misses. Gives how often it is cast again for nothing, each with the share of its power and by what.
    List<(double Percent, Cause By)> SpendNext(Fighter caster, Spell spell)
    {
        var again = new List<(double, Cause)>();
        foreach (var timed in caster.Effects.Where(timed => timed.Effect is BattleEffect.NextSpell next && IsFor(next.Part, spell.Element)).ToList())
        {
            Swap(caster, timed, null);
            if (((BattleEffect.NextSpell)timed.Effect).Part.RepeatPercent is { } percent)
                again.Add((percent, SpellOf(timed)));
        }
        return again;
    }

    // Whether anybody is left whom a cast would do something to, without a draw: the first of two may have felled them all (GM5-7). What goes by the cast's own damage finds nobody by itself.
    bool Finds(Casting cast) => Enumerable.Range(0, cast.Parts.Count).Any(at => cast.Parts[at] switch
    {
        var part when WaitsForAStep(part) || GivesNothing(cast, part) => false,
        SpellPart.Drain or SpellPart.ManaBurn or SpellPart.Damage { DamagePercent: not null } => false,
        SpellPart.Summon call => HasRoom(cast.Caster, cast.Cause.Id, call),
        SpellPart.Heal { Percent: null, MaxHpPercent: null, Amount: null } heal => RecipientsOf(cast, heal).Any(one => TouchOf(cast, at, one).Statuses.Count > 0),
        SpellPart.PutStatus { To: SpellPart.RandomEnemy or SpellPart.AnotherEnemy } drawn when cast.Parts.Take(at).Any(before => Brings(before, drawn)) => false,
        { To: SpellPart.RandomEnemy or SpellPart.AnotherEnemy } part => WithinReachOf(cast.Caster).Any(foe => IsReached(cast, foe) && Holds(part.When, foe, cast)),
        SpellPart.PutStatus status => RecipientsOf(cast, status).Any(one => BringerOf(cast, at, one) == at),
        var part => RecipientsOf(cast, part).Count > 0,
    });
}
