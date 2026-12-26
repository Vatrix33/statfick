using Statventure.Game.Data.Battles;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>What must be right between a spell and its parts, and between a part and those inside it (GM7 step A3; the checks of <see cref="Spell"/>).</summary>
static class SpellRules
{
    /// <summary>Where a part stands.</summary>
    /// <param name="Holder">The part it is inside of; null: the spell's own.</param>
    /// <param name="Held">It lasts as long as a part around it, so it needs no turns of its own.</param>
    /// <param name="Summoning">A summon is around it.</param>
    /// <param name="Hit">A hit comes before it, or what it is inside of waits for one.</param>
    /// <param name="Healing">The same of a healing.</param>
    readonly record struct Place(SpellPart? Holder, bool Held, bool Summoning, bool Hit, bool Healing);

    /// <summary>Every part of the spell with where it lies, those inside others after them.</summary>
    static IEnumerable<(RecordPath At, SpellPart Part, Place Place)> Walk(Spell spell)
    {
        static IEnumerable<(RecordPath, SpellPart, Place)> Of(IReadOnlyList<SpellPart> parts, RecordPath at, Place place)
        {
            for (var i = 0; i < parts.Count; i++)
            {
                var (part, here) = (parts[i], at.Index(i));
                yield return (here, part, place);
                var (blow, heals) = (part is SpellPart.Charge or SpellPart.Trigger { At: SpellPart.Trigger.Struck or SpellPart.Trigger.Hurt or SpellPart.Trigger.Hits }, part is SpellPart.Trigger { At: SpellPart.Trigger.Heals });
                foreach (var inside in Of(part.Parts, here.Field(InsideOf(part)), new(part, part.HoldsWhileItStands, place.Summoning || part is SpellPart.Summon, blow, heals)))
                    yield return inside;
                place = place with { Hit = place.Hit || part is SpellPart.Damage or SpellPart.WeaponAttack, Healing = place.Healing || part is SpellPart.Heal };
            }
        }
        return spell.PartLists.SelectMany(list => Of(list.Parts, list.At, default));
    }

    /// <summary>The JSON name of the field a part holds others in.</summary>
    internal static string InsideOf(SpellPart part) => part.HoldsWhileItStands ? "while" : "then";

    /// <summary>All that is wrong with the parts as this spell's.</summary>
    public static IEnumerable<(RecordPath At, string Problem)> Problems(Spell spell)
    {
        foreach (var (at, part, place) in Walk(spell))
        {
            // For how long: a status may have a time of its own, which the record alone doesn't know (StatusesWithoutTurns).
            if (part.Lasts && part.ForTurns is null && !place.Held && part is not SpellPart.PutStatus { OfElement: not true })
                yield return (at.Field("turns"), "it lasts: for how many turns?");
            if (place.Held && part.Lasts && part.ForTurns is not null && part is SpellPart.Trigger { At: SpellPart.Trigger.Ends })
                yield return (at.Field("turns"), "it waits for the end of the part around it, whenever that is: leave its turns out");
            if (part.ShareOfPower is { } field && spell.Power is null)
                yield return (at.Field(field), "a share of the spell's power, but it has none: give it a power");
            if (part.To is { } to && Reaches(spell, to, place) is { } problem)
                yield return (at.Field("to"), problem);
            if (part is SpellPart.Link { Onto: SpellPart.Target } && Reaches(spell, SpellPart.Target, place) is { } nobody)
                yield return (at.Field("onto"), nobody);
            if (part is SpellPart.Trigger { At: SpellPart.Trigger.Ends } && place is not { Held: true })
                yield return (at.Field("at"), "it isn't inside a part that could end");
            if (part is SpellPart.Damage { DamagePercent: not null } && place.Holder is not SpellPart.Trigger)
                yield return (at.Field("damagePercent"), "it isn't inside a part that waits for a blow");
            if (part is SpellPart.Mana { BearerMaxHpPercent: not null } && place.Holder is null)
                yield return (at.Field("bearerMaxHpPercent"), "it isn't inside a part that somebody bears");
            if (part is SpellPart.Heal { PaidPercent: not null } or SpellPart.Barrier { PaidPercent: not null } && spell.HpPercent is null)
                yield return (at.Field("paidPercent"), "a share of the HP paid, but the spell costs none (hpPercent)");
            if (part is SpellPart.Drain or SpellPart.ManaBurn && !place.Hit)
                yield return (at, "it goes by the damage of a hit, but none comes before it");
            if (part is SpellPart.Heal { DamagePercent: not null } or SpellPart.Barrier { DamagePercent: not null } && !place.Hit)
                yield return (at.Field("damagePercent"), "it goes by the damage of a hit, but none comes before it");
            if (part is SpellPart.Heal { SurplusPercent: not null } or SpellPart.Barrier { SurplusPercent: not null } && !place.Healing)
                yield return (at.Field("surplusPercent"), "it goes by what a healing left over, but none comes before it");
            if (part is SpellPart.PutStatus { OfElement: true } && !place.Hit)
                yield return (at.Field("ofElement"), "it goes by the element of a hit, but none comes before it");
            if (part is SpellPart.PutStatus { SharePercent: not null } && !place.Hit && !place.Healing)
                yield return (at.Field("sharePercent"), "a share of the hit or the healing it comes with, but none comes before it");
        }
        if (Unused(spell) is { } unused)
            yield return (RecordPath.Root.Field("target"), unused);
    }

    // Whether there is somebody of that word here: nobody is picked by a spell that lets nobody be picked, and only a part inside another
    // has a bearer.
    static string? Reaches(Spell spell, string to, Place place) => to switch
    {
        SpellPart.Target when spell.Target is not (Spell.Enemy or Spell.EnemyOrAlly) => $"the caster picks no enemy (the spell's target is {spell.Target})",
        SpellPart.Ally or SpellPart.MostWoundedOtherAlly when spell.Target is not (Spell.Ally or Spell.OtherAlly or Spell.AnyAlly or Spell.EnemyOrAlly)
            => $"the caster picks no ally (the spell's target is {spell.Target})",
        SpellPart.FallenAlly when spell.Target is not (Spell.FallenAlly or Spell.AnyAlly) => $"the caster picks no fallen ally (the spell's target is {spell.Target})",
        SpellPart.OtherEnemies or SpellPart.AnotherEnemy when place.Holder is null && spell.Target is not (Spell.Enemy or Spell.EnemyOrAlly)
            => $"other than whom? The caster picks no enemy (the spell's target is {spell.Target})",
        SpellPart.Bearer when place.Holder is null => "it isn't inside a part that somebody bears",
        SpellPart.Other when place.Holder is not (SpellPart.Charge or SpellPart.Trigger { At: SpellPart.Trigger.Struck or SpellPart.Trigger.Missed or SpellPart.Trigger.Hits
            or SpellPart.Trigger.Heals or SpellPart.Trigger.PutsStatus or SpellPart.Trigger.EnemyFalls }) => "there is no other one: it isn't inside a part that waits for a blow, a healing or a status",
        SpellPart.Summoned when !place.Summoning => "it isn't inside a part that summons",
        _ => null,
    };

    // Somebody is picked, but nothing is for them.
    static string? Unused(Spell spell)
    {
        var named = Walk(spell).SelectMany(found => new[] { found.Part.To, (found.Part as SpellPart.Link)?.Onto }).ToHashSet();
        return spell.Target switch
        {
            Spell.Enemy when !named.Contains(SpellPart.Target) => "the caster picks an enemy, but no part is for it (target)",
            Spell.Ally or Spell.OtherAlly when !named.Contains(SpellPart.Ally) => "the caster picks an ally, but no part is for it (ally)",
            Spell.FallenAlly when !named.Contains(SpellPart.FallenAlly) => "the caster picks a fallen ally, but no part is for it (fallen-ally)",
            _ => null,
        };
    }

    /// <summary>
    /// The statuses without turns that aren't inside a part that holds: only one with a time of its own can be put on somebody so
    /// (Frozen; Shocked, which the next turn's start ends). One that isn't among <paramref name="statuses"/> is passed over: that is the
    /// reference's to say.
    /// </summary>
    public static IEnumerable<(RecordPath At, string Problem)> StatusesWithoutTurns(Spell spell, Func<string, BattleStatus?> statuses) =>
        from found in Walk(spell)
        let named = (found.Part as SpellPart.PutStatus)?.Status
        where named is not null && found.Part.ForTurns is null && !found.Place.Held
        let status = statuses(named)
        where status is { FixedTurns: null, ActionPoints: <= 0 }
        select (found.At.Field("turns"), $"{status.Name} lasts: for how many turns?");

    /// <summary>The same as a check asks it: of the data, and only if there is such a status.</summary>
    public static void StatusesWithoutTurns(Spell spell, CheckContext check)
    {
        if (!Walk(spell).Any(found => found.Part is SpellPart.PutStatus { Turns: null } && !found.Place.Held) || check.Data is not { } data)
            return;
        foreach (var (at, problem) in StatusesWithoutTurns(spell, id => StatusIn(data, id)))
            check.Report(at, problem);
    }

    /// <summary>The statuses' ids that the spell names anywhere, each with where.</summary>
    public static IEnumerable<(RecordPath At, string Status)> StatusesNamed(Spell spell)
    {
        return spell.PartLists.SelectMany(list => list.Parts.SelectMany((part, i) => In(part, list.At.Index(i))));

        static IEnumerable<(RecordPath, string)> In(object record, RecordPath at)
        {
            foreach (var field in RecordShape.Of(record.GetType()).Fields)
            {
                var (value, here) = (field.Get(record), at.Field(field.JsonName));
                if (field.References.Any(reference => reference.Kind.Type == typeof(BattleStatus)))
                {
                    if (value is string one)
                        yield return (here, one);
                    else if (value is IReadOnlyList<string> several)
                        for (var i = 0; i < several.Count; i++)
                            yield return (here.Index(i), several[i]);
                }
                else if (field.Value.HoldsRecords && value is System.Collections.IEnumerable list)
                {
                    var i = 0;
                    foreach (var inside in list)
                        foreach (var found in In(inside, here.Index(i++)))
                            yield return found;
                }
                else if (field.Value.HoldsRecords && value is not null)
                    foreach (var found in In(value, here))
                        yield return found;
            }
        }
    }

    static BattleStatus? StatusIn(VirtualFileSystem data, string id)
    {
        try
        {
            return NameRule.Plain.PathOf(BattleStatus.Folder, id) is { } path && data.IsRecord(path) ? data.Load<BattleStatus>(path) : null;
        }
        catch (DataFileException)
        {
            return null;
        }
    }
}
