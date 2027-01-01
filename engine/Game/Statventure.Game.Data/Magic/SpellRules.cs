using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Races;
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
    /// <param name="Deadly">What comes before it could have defeated somebody, or the blow that what it is inside of waits for.</param>
    /// <param name="Resistible">A part before it says how likely a boss resists.</param>
    /// <param name="Resting">A hold before it can't be put on the same one again for some turns.</param>
    readonly record struct Place(SpellPart? Holder, bool Held, bool Summoning, bool Hit, bool Healing, bool Deadly, bool Resistible, bool Resting)
    {
        /// <summary>What it is inside of waits for an attack or a spell, so that there is one to be asked about.</summary>
        public bool Attack => Holder is SpellPart.Charge or SpellPart.Trigger { At: SpellPart.Trigger.Struck or SpellPart.Trigger.Missed or SpellPart.Trigger.Hits };
    }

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
                foreach (var inside in Of(part.Parts, here.Field(InsideOf(part)), new(part, part.HoldsWhileItStands, place.Summoning || part is SpellPart.Summon, blow, heals, blow, false, false)))
                    yield return inside;
                place = place with
                {
                    Hit = place.Hit || part is SpellPart.Damage or SpellPart.WeaponAttack, Healing = place.Healing || part is SpellPart.Heal,
                    Deadly = place.Deadly || part is SpellPart.Damage or SpellPart.WeaponAttack or SpellPart.SpendStatus or SpellPart.Defeat,
                    Resistible = place.Resistible || part is SpellPart.PutStatus { BossResistsPercent: not null } or SpellPart.Hold { BossResistsPercent: not null },
                    Resting = place.Resting || part is SpellPart.Hold { RestTurns: not null },
                };
            }
        }
        return spell.PartLists.SelectMany(list => Of(list.Parts, list.At, default));
    }

    /// <summary>The creatures the spell calls, each once.</summary>
    public static IEnumerable<string> CreaturesOf(Spell spell) => Walk(spell).Select(found => found.Part).OfType<SpellPart.Summon>().Select(summon => summon.Creature).Distinct(StringComparer.Ordinal);

    /// <summary>The JSON name of the field a part holds others in.</summary>
    internal static string InsideOf(SpellPart part) => part.HoldsWhileItStands ? "while" : "then";

    /// <summary>What is added to what a part does (<see cref="SpellMore"/>), for a kind that has such a field; else nothing.</summary>
    internal static IReadOnlyList<SpellMore> MoreOf(SpellPart part) => RecordShape.Of(part.GetType()).Field("more")?.Get(part) as IReadOnlyList<SpellMore> ?? [];

    // The conditions of a part and of what is added to it, each with whether there is an attack to ask about: what a charge adds is added to one.
    static IEnumerable<(RecordPath At, SpellCondition Condition, bool Attack)> Conditions(RecordPath at, SpellPart part, Place place)
    {
        if (part.When is { } when)
            yield return (at.Field("when"), when, place.Attack);
        var more = MoreOf(part);
        for (var i = 0; i < more.Count; i++)
            if (more[i].When is { } only)
                yield return (at.Field("more").Index(i).Field("when"), only, place.Attack || part is SpellPart.Charge);
    }

    /// <summary>All that is wrong with the parts as this spell's.</summary>
    public static IEnumerable<(RecordPath At, string Problem)> Problems(Spell spell)
    {
        foreach (var (at, part, place) in Walk(spell))
        {
            // What a part holds is so meanwhile; what happens once says when by a trigger.
            if (place.Held && !part.CanBeHeld)
                yield return (at, "it happens once: put it in a trigger that says when");
            // For how long: a status may have a time of its own, which the record alone doesn't know (OfItsStatuses).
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
            if (part is SpellPart.Mana { BearerMaxHpPercent: not null } && place.Holder is null)
                yield return (at.Field("bearerMaxHpPercent"), "it isn't inside a part that somebody bears");
            if (part is SpellPart.Heal { PaidPercent: not null } or SpellPart.Barrier { PaidPercent: not null } && spell.HpPercent is null)
                yield return (at.Field("paidPercent"), "a share of the HP paid, but the spell costs none (hpPercent)");
            if (part is SpellPart.Drain or SpellPart.ManaBurn && !place.Hit)
                yield return (at, "it goes by the damage of a hit, but none comes before it");
            if (part is SpellPart.Damage { DamagePercent: not null } or SpellPart.Heal { DamagePercent: not null } or SpellPart.Barrier { DamagePercent: not null } && !place.Hit)
                yield return (at.Field("damagePercent"), "it goes by the damage of a hit, but none comes before it");
            if (part is SpellPart.Heal { SurplusPercent: not null } or SpellPart.Barrier { SurplusPercent: not null } && !place.Healing)
                yield return (at.Field("surplusPercent"), "it goes by what a healing left over, but none comes before it");
            if (part is SpellPart.PutStatus { OfElement: true } && !place.Hit)
                yield return (at.Field("ofElement"), "it goes by the element of a hit, but none comes before it");
            if (part is SpellPart.PutStatus { SharePercent: not null } && !place.Hit && !place.Healing)
                yield return (at.Field("sharePercent"), "a share of the hit or the healing it comes with, but none comes before it");
            foreach (var (when, condition, attack) in Conditions(at, part, place))
            {
                if (condition.Defeated is true && !place.Deadly)
                    yield return (when.Field("defeated"), "nothing before it could have defeated anybody");
                if (condition.Resisted is true && !place.Resistible)
                    yield return (when.Field("resisted"), "no part before it says how likely a boss resists it (bossResistsPercent)");
                if (condition.Resting is true && !place.Resting)
                    yield return (when.Field("resting"), "no hold before it can't be put on the same one again for some turns (restTurns)");
                if (condition.AttackKinds is { Count: > 0 } && !attack)
                    yield return (when.Field("attackKinds"), "it isn't inside a part that waits for an attack (a trigger at struck, missed or hits, or a weapon charge)");
            }
        }
        foreach (var unused in Unused(spell))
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
        SpellPart.Bearer when place.Holder is SpellPart.SpellField => "a field lies on nobody: say whom it is for (all-allies, all-enemies …)",
        SpellPart.Bearer when place.Holder is SpellPart.Summon => "nobody bears what a summon holds: say the creature (summon) or the caster (self)",
        SpellPart.Other when place.Holder is not (SpellPart.Charge or SpellPart.Trigger { At: SpellPart.Trigger.Struck or SpellPart.Trigger.Missed or SpellPart.Trigger.Hits
            or SpellPart.Trigger.Heals or SpellPart.Trigger.PutsStatus or SpellPart.Trigger.SidePutsStatus or SpellPart.Trigger.EnemyFalls }) => "there is no other one: it isn't inside a part that waits for a blow, a healing or a status",
        SpellPart.Summoned when !place.Summoning => "it isn't inside a part that summons",
        _ => null,
    };

    // Whom the caster may pick, but nothing is for them.
    static IEnumerable<string> Unused(Spell spell)
    {
        const string AnEnemy = "an enemy", AnAlly = "an ally", AFallenAlly = "a fallen ally";
        (string Whom, string To)[] picked = spell.Target switch
        {
            Spell.Enemy => [(AnEnemy, SpellPart.Target)],
            Spell.Ally or Spell.OtherAlly => [(AnAlly, SpellPart.Ally)],
            Spell.FallenAlly => [(AFallenAlly, SpellPart.FallenAlly)],
            Spell.AnyAlly => [(AnAlly, SpellPart.Ally), (AFallenAlly, SpellPart.FallenAlly)],
            Spell.EnemyOrAlly => [(AnEnemy, SpellPart.Target), (AnAlly, SpellPart.Ally)],
            _ => [],
        };
        var named = Walk(spell).SelectMany(found => new[] { found.Part.To, (found.Part as SpellPart.Link)?.Onto }).ToHashSet();
        return picked.Where(one => !named.Contains(one.To)).Select(one => $"the caster {(picked.Length > 1 ? "may pick" : "picks")} {one.Whom}, but no part is for it ({one.To})");
    }

    /// <summary>
    /// What is wrong with a status that a part puts on somebody or spends, as the status is: without turns only one with a time of its own can be
    /// put on somebody, outside a part that holds (Frozen; Shocked, which the next turn's start ends); one that takes or heals something each turn must be told
    /// how much, any other can't be; and only one that takes HP can be spent. One that isn't among <paramref name="statuses"/> is
    /// passed over: that is the reference's to say.
    /// </summary>
    public static IEnumerable<(RecordPath At, string Problem)> OfItsStatuses(Spell spell, Func<string, BattleStatus?> statuses)
    {
        foreach (var (at, part, place) in Walk(spell))
            if (part is SpellPart.PutStatus { Status: { } put } given && statuses(put) is { } status)
            {
                if (given.Turns is null && !place.Held && status is { FixedTurns: null, ActionPoints: <= 0 })
                    yield return (at.Field("turns"), $"{status.Name} lasts: for how many turns?");
                if (status.EachTurn != BattleStatus.Nothing && !given.HasAnAmount)
                    yield return (at, $"{status.Name} {(status.EachTurn == BattleStatus.Damage ? "takes HP" : "heals")} each turn: say how much (sharePercent, percent or maxHpPercent)");
                if (status.EachTurn == BattleStatus.Nothing)
                    foreach (var (field, isSet) in new[] { ("sharePercent", given.SharePercent is not null), ("percent", given.Percent is not null), ("maxHpPercent", given.MaxHpPercent is not null), ("more", given.More is { Count: > 0 }) })
                        if (isSet)
                            yield return (at.Field(field), $"no spell says how much {status.Name} takes or heals: leave it out");
            }
            else if (part is SpellPart.SpendStatus spent && statuses(spent.Status) is { EachTurn: not BattleStatus.Damage, MaxHpLossPercent: <= 0 } idle)
                yield return (at.Field("status"), $"{idle.Name} takes no HP each turn, so nothing is left of it to deal");
    }

    /// <summary>
    /// What a check that has the game's data asks beside what the references say themselves: the statuses as they are, and the races of an effect that
    /// names them in a list any race or item may write as it likes.
    /// </summary>
    public static void AgainstTheData(Spell spell, CheckContext check)
    {
        if (check.Data is not { } data)
            return;
        foreach (var (at, problem) in OfItsStatuses(spell, id => StatusIn(data, id)))
            check.Report(at, problem);
        foreach (var (at, race) in RacesOfEffects(spell))
            if (!IsThere<Race>(data, race))
                check.Report(at, $"no race \"{race}\"");
    }

    /// <summary>Whether the game's data has an entry of that kind by that id.</summary>
    public static bool IsThere<T>(VirtualFileSystem data, string id) => NameRule.Plain.PathOf(RecordShape.Of(typeof(T)).Folder!, id) is { } path && data.Exists(path) && data.IsRecord(path);

    // The races that an effect somebody has for a while asks for: its list has no reference.
    static IEnumerable<(RecordPath At, string Id)> RacesOfEffects(Spell spell) =>
        from found in Walk(spell)
        let races = ((found.Part as SpellPart.Lasting)?.Effect as IncomingRaceDamagePercent)?.RaceIds ?? []
        from i in Enumerable.Range(0, races.Count)
        select (found.At.Field("effect").Field("raceIds").Index(i), races[i]);

    /// <summary>The ids of a kind of the game's data that the spell names anywhere, each with where.</summary>
    public static IEnumerable<(RecordPath At, string Id)> Named<T>(Spell spell)
    {
        var named = spell.PartLists.SelectMany(list => list.Parts.SelectMany((part, i) => In(part, list.At.Index(i))));
        return typeof(T) == typeof(Race) ? named.Concat(RacesOfEffects(spell)) : named;

        static IEnumerable<(RecordPath, string)> In(object record, RecordPath at)
        {
            foreach (var field in RecordShape.Of(record.GetType()).Fields)
            {
                var (value, here) = (field.Get(record), at.Field(field.JsonName));
                if (field.References.Any(reference => reference.Kind.Type == typeof(T)))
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
            return IsThere<BattleStatus>(data, id) ? data.Load<BattleStatus>(NameRule.Plain.PathOf(BattleStatus.Folder, id)!) : null;
        }
        catch (DataFileException)
        {
            return null;
        }
    }
}
