using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// Whom a spell is for (GM7 step A8; the old recipientsFor and lamentEligible, combat.js 4024–4049): whom its caster can pick, and whom each of its parts reaches.
public sealed partial class Battle
{
    // Whether a spell can be cast with this one picked. Whoever is picked for one that is for nobody in particular doesn't matter.
    bool CanPick(Fighter caster, Spell spell, Fighter? target) => spell.Target == Spell.Nobody || target is not null && spell.Target switch
    {
        Spell.Enemy => OpponentsOf(caster).Contains(target),
        Spell.Ally => AlliesOf(caster).Contains(target),
        Spell.OtherAlly => target != caster && AlliesOf(caster).Contains(target),
        Spell.FallenAlly => FallenOf(caster).Contains(target),
        Spell.AnyAlly => AlliesOf(caster).Contains(target) || FallenOf(caster).Contains(target),
        _ => OpponentsOf(caster).Contains(target) || AlliesOf(caster).Contains(target),
    };

    // Lament carries on a spell that is for one alone, whoever that is, to another who stands on the same side. What somebody else gets by what it did to that one doesn't matter (GM7-82).
    bool CanPickSecond(Fighter caster, Spell spell, IReadOnlyList<SpellPart> parts, Fighter? target, Fighter second) =>
        CarrierOf(caster) is not null && target is { Alive: true } && second != target && second.Alive && second.Side == target.Side && CanPick(caster, spell, second)
            && parts.Any(part => part.To is SpellPart.Target or SpellPart.Ally)
            && parts.All(part => part.IsTheCasters || part.To is SpellPart.Target or SpellPart.Ally or SpellPart.FallenAlly or SpellPart.Self || IsGain(part));

    // What the second one gets too: what was for the first, and what the caster regains by that.
    static bool IsCarried(SpellPart part) => part.To is SpellPart.Target or SpellPart.Ally || part is SpellPart.Drain;

    // What the caster or another ally gets by what the spell did: the damage, a healing's surplus or that it felled somebody. Carried on, it counts both and comes once, after them (GM7-82).
    static bool IsGain(SpellPart part) => !IsCarried(part) && (part is SpellPart.Heal { DamagePercent: not null } or SpellPart.Heal { SurplusPercent: not null } or SpellPart.Barrier { DamagePercent: not null }
        or SpellPart.Barrier { SurplusPercent: not null } or SpellPart.PutStatus { SharePercent: > 0 } || part is not SpellPart.Damage && (part.When?.Defeated is true || SpellRules.MoreOf(part).Any(more => more.When?.Defeated is true)));

    IEnumerable<Fighter> FallenOf(Fighter fighter) => _fighters.Where(other => !other.Alive && other.Side == fighter.Side);

    // The fallen a spell can use: the other side's, but no hero and nothing that never lived. (A12 keeps which were used.)
    IEnumerable<Fighter> BodiesFor(Fighter fighter) => _fighters.Where(other => !other.Alive && other.Side != fighter.Side && !other.IsHero && !other.Traits.Inert);

    /// <summary>
    /// Whom a part of a cast is for now, in the battle's order: those who stand (the fallen where it says so), whom the spell didn't miss, and for whom its condition
    /// holds. One that is drawn is drawn here, once for a call.
    /// </summary>
    List<Fighter> RecipientsOf(Casting cast, SpellPart part)
    {
        var (caster, picked) = (cast.Caster, cast.Target);
        IEnumerable<Fighter> Foes() => WithinReachOf(caster).Where(foe => !cast.Missed.Contains(foe) && IsReached(cast, foe));
        IEnumerable<Fighter> Picked(bool friend, bool alive = true) => picked is not null && picked.Side == caster.Side == friend && picked.Alive == alive ? [picked] : [];
        IEnumerable<Fighter> All() => part.To switch
        {
            SpellPart.Target => Picked(friend: false).Where(foe => !cast.Missed.Contains(foe)),
            SpellPart.Ally => Picked(friend: true),
            SpellPart.FallenAlly => Picked(friend: true, alive: false),
            SpellPart.AllEnemies => Foes(),
            SpellPart.OtherEnemies => Foes().Where(foe => foe != picked),
            // Any of them, whom an earlier strike missed too. Nobody aims what strikes one drawn, so it takes one in a Shadow Step as well (GM7-94).
            SpellPart.RandomEnemy => Found(cast, part, Drawn([.. WithinReachOf(caster).Where(foe => IsReached(cast, foe))])),
            SpellPart.AnotherEnemy => Found(cast, part, Drawn([.. Foes().Where(foe => foe != picked && !cast.Struck.Contains(foe))])),
            SpellPart.AllAllies => AlliesOf(caster),
            SpellPart.OtherAllies => AlliesOf(caster).Where(ally => ally != caster),
            SpellPart.MostWoundedAlly => MostWounded(AlliesOf(caster)),
            SpellPart.MostWoundedOtherAlly => MostWounded(AlliesOf(caster).Where(ally => ally != picked && ally != cast.Second)),
            SpellPart.MostAfflictedAlly => AlliesOf(caster).OrderByDescending(ally => ally.Effects.Count(timed => timed.Effect.Harmful)).Take(1),
            SpellPart.AllFallenAllies => FallenOf(caster),
            // The bearer and the other one of a moment are only there where a part has waited for one (Battle.SpellCharges.cs), what a spell summoned only where it does something itself (Battle.Summons.cs).
            SpellPart.Bearer => Standing(cast.At?.Bearer),
            SpellPart.Other => Standing(cast.At?.Other),
            SpellPart.Summoned => cast.Caster.CalledWith is not null ? Standing(caster) : [],
            _ => cast.At is { } moment ? Standing(moment.Owner) : [caster],
        };
        // What comes with a hit that a guard has turned aside doesn't take hold; another hit strikes (GM7-103).
        return [.. All().Where(one => Holds(part.When, one, cast) && (part is SpellPart.Damage or SpellPart.WeaponAttack || !cast.Stopped.Contains(one)))];

        static IEnumerable<Fighter> Standing(Fighter? one) => one is { Alive: true } ? [one] : [];

        // One draw, however few there are. Who it will be isn't foretold.
        IEnumerable<Fighter> Drawn(List<Fighter> among) => among.Count == 0 || _foretelling && among.Count > 1 ? [] : [Pick(among)];

        // Of several alike the first. Never a Battle Standard (GM7-85).
        static IEnumerable<Fighter> MostWounded(IEnumerable<Fighter> allies) => allies.Where(ally => !ally.Traits.Inert).OrderBy(ally => ally.Sheet.Hp / Math.Max(1, MaximaOf(ally).Hp)).Take(1);
    }

    // Whether a condition holds for somebody as they were before the spell. Only what it has just done is asked as it is now, whether it defeated somebody, a boss resisted or somebody couldn't be held again yet: of one
    // it struck themselves, for anybody else of any of those.
    static bool Holds(SpellCondition? condition, Fighter who, Casting cast)
    {
        if (condition is null)
            return true;
        var was = cast.Before.Find(who.Id) ?? who;
        return (condition.Status is not { } status || StatusOn(was, status) is not null) && (condition.Without is not { } without || StatusOn(was, without) is null)
            && (condition.NoBuff is not true || !was.Effects.Any(IsBuff)) && (condition.HpBelowPercent is not { } share || IsWounded(was, share)) && (condition.Races is not { Count: > 0 } races || IsOfRace(was, races))
            && (condition.AttackKinds is not { Count: > 0 } kinds || cast.At?.Kind is { } kind && Counts(kinds, kind))
            && (condition.Resisted is not true || cast.Befell(cast.Resisted, who)) && (condition.Resting is not true || cast.Befell(cast.Resting, who))
            && (condition.Defeated is not true || (cast.Struck.Contains(who) ? !who.Alive : cast.Struck.Any(struck => !struck.Alive)));
    }

    /// <summary>What is added to what a part does for somebody, in percent (or in points of a lasting effect): what counts, counted as it was before the spell.</summary>
    static double MoreFor(IReadOnlyList<SpellMore>? more, Fighter who, Casting cast)
    {
        // What a guard turned back is as large as it would have been for the guard's bearer, whose it is now.
        if (cast.TurnedBack is { } first)
            return MoreFor(more, cast.Caster, first);
        var (before, spell) = (cast.Before, cast.Numbers.Spell);
        var (was, caster) = (before.Find(who.Id) ?? who, before.Find(cast.Caster.Id)!);
        double CountOf(SpellMore one) => one.Per switch
        {
            SpellMore.CastsInARow => caster.Tally.InARow(cast.Cause.Id),
            SpellMore.Stacks => (StatusOn(was, one.Status ?? "")?.Effect as BattleEffect.Status)?.Stacks ?? 0,
            SpellMore.TargetArmor => before.ValuesOf(was).Armor,
            SpellMore.SpeedAhead => before.AttributesOf(caster).Speed - before.AttributesOf(was).Speed,
            SpellMore.ElementCasts => caster.Tally.CastsByElement.GetValueOrDefault(spell.Element),
            SpellMore.HpMissing => 100 - 100 * (caster.Sheet.Hp / Math.Max(1, MaximaOf(caster).Hp)),
            _ => 1,
        };
        return (more ?? []).Where(one => Holds(one.When, who, cast)).Sum(one =>
        {
            var percent = one.Percent * SpellNumbers.Down(Math.Max(0, CountOf(one)) / (one.Every ?? 1));
            return one.Most is { } most ? Math.Clamp(percent, -most, most) : percent;
        });
    }
}
