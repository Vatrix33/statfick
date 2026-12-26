using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// What a spell's record does, a line for each thing, in the words of the survey of the drafts (<see cref="SpellSurvey"/>), so that the two can be compared. Whatever a part has and its line doesn't tell stands behind
/// it by the field's name, and a part nobody has put into words yet says so: neither can be in the survey, so nothing in a record goes unseen
/// (<see cref="SpellPartsTests.NothingInARecordGoesUnseen"/>). The step that brings such a part gives it its words here.
/// </summary>
static class SpellFindings
{
    public static IEnumerable<string> Of(Spell spell)
    {
        var lines = spell.PartLists.SelectMany(list => Of(spell, list.Parts, [])).ToList();
        return
        [
            .. lines.Where(line => line.What is null).Select(line => line.How.Length > 0 ? $"{line.Kind}: {line.How}" : line.Kind),
            // Two attributes raised alike are one line there and two parts: "strength, dexterity: an ally or the caster, +8 %, 3 t".
            .. lines.Where(line => line.What is not null).GroupBy(line => line.How).Select(same => $"{string.Join(", ", same.Select(line => line.What))}: {same.Key}"),
        ];
    }

    /// <summary>One line: its kind and what it says of it, or instead of the kind what a percentage is of.</summary>
    readonly record struct Line(string Kind, string How, string? What = null);

    static IEnumerable<Line> Of(Spell spell, IReadOnlyList<SpellPart> parts, SpellPart[] around)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            var lines = Of(spell, parts[i], parts, around);
            // The statuses and drains of a hit are those behind it.
            if (parts[i] is not SpellPart.Damage && parts.Skip(i + 1).Any(later => later is SpellPart.Damage))
                lines = lines.Append(new("something before the hit", RecordShape.Of(parts[i].GetType()).Name));
            foreach (var line in lines)
                yield return line;
            foreach (var inside in Of(spell, parts[i].Parts, [.. around, parts[i]]))
                yield return inside;
        }
    }

    static IEnumerable<Line> Of(Spell spell, SpellPart part, IReadOnlyList<SpellPart> beside, SpellPart[] around)
    {
        // A line with what else the part has behind it. The fields it tells are named, not the values: a value the words don't show is seen by the test that changes it.
        Line Said(string kind, IEnumerable<string?> how, params string[] tells) => new(kind, string.Join(", ", how.OfType<string>()) + Rest(part, tells));
        var on = part.To == SpellPart.Target ? null : "on " + Whom(spell, part.To);
        switch (part, around)
        {
            // A. The hit and its size.
            case (SpellPart.Damage hit, []):
                yield return Said("damage", [Whom(spell, hit.To), hit.Percent == 100 ? null : OfPower(hit.Percent)], "to", "percent", "strikes", "penetration", "ignores", "element", "more", "reactionStrength");
                if (hit.Strikes is { } strikes)
                    yield return new("strikes", $"{strikes} strikes, {Whom(spell, hit.To)}{hit.To switch { SpellPart.RandomEnemy => " each", SpellPart.AllEnemies => " each time", _ => "" }}");
                if (hit.Penetration is { } points)
                    yield return new("resistance-lower", $"{points} points");
                foreach (var ignored in hit.Ignores ?? [])
                    yield return new($"{ignored}-ignored", "");
                if (hit.Element is { } element)
                    yield return new($"element-{element}", "");
                if (hit.ReactionStrength is { } strength)
                {
                    var (id, reaction) = BattleElementsRecordTests.Game.Reactions.First(one => one.Value.Element == spell.Element);
                    yield return new("reaction-changed", $"{id}, {Signed(strength * reaction.DamagePercent)} for each {reaction.DamagePer}, at most {strength * reaction.MostDamagePercent} %");
                }
                foreach (var more in hit.More ?? [])
                    yield return new("damage-more", Signed(more.Percent) + (more.When is { } when ? ", " + If(when) : "") + Rest(more, "percent", "when"));
                break;
            case (SpellPart.Damage hit, [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.TurnStart } again]):
                yield return Said("damage-later", [OfPower(hit.Percent), again.Turns == 1 ? "start of caster's next turn" : "start of each of caster's next turns", $"{again.Turns} ×", on], "to", "percent");
                break;
            case (SpellPart.Damage hit, [SpellPart.Barrier, SpellPart.Trigger { To: SpellPart.Bearer, At: SpellPart.Trigger.Ends }]):
                yield return Said("barrier-ends-burst", [OfPower(hit.Percent), hit.Element ?? spell.Element, on], "to", "percent", "element");
                break;

            // B. The elements' statuses.
            case (SpellPart.PutStatus status, _):
                var ofElement = status is { OfElement: true, Status: null };
                yield return Said(ofElement ? "The status of the element it strikes as" : string.Join('-', (status.Status ?? "").Split('-').Select(Capital)),
                [
                    Whom(spell, status, beside, around), status.Chance is { } chance ? $"{chance} %" : "always", status.Stacks is { } stacks ? $"{stacks} stacks" : null, status.Turns is { } turns ? $"{turns} t" : null,
                    status.SharePercent is { } share ? $"{share} %" : null,
                    around is not [.., SpellPart.Trigger { At: SpellPart.Trigger.TurnStart } each] ? null : beside.Any(one => one is SpellPart.Damage) ? "as damage-later" : $"start of each of target's next turns, {each.Turns} times",
                ], "to", ofElement ? "ofElement" : "status", "chance", "stacks", "turns", "sharePercent");
                break;

            // C. Numbers of a fighter, for some turns.
            case (SpellPart.Lasting lasting, _):
                yield return Lasting(spell, lasting, around, on);
                break;

            // E. Barriers and Mana.
            case (SpellPart.Barrier barrier, []):
                yield return Said("barrier", [OfPower(barrier.Percent), Turns(barrier.Turns), on], "to", "percent", "turns", "while");
                break;
            case (SpellPart.Drain drain, []):
                yield return Said("mana-gain", [$"{drain.ManaPercent} % of the damage"], "manaPercent");
                break;
            case (SpellPart.ManaBurn burn, []):
                yield return Said(burn.Steals ? "mana-steal" : "mana-burn", [$"{burn.Percent} % of the damage", on], "to", "percent", "steals");
                break;
            case (SpellPart.GiveMana gift, []):
                yield return Said("mana-give", [OfPower(gift.Percent), $"the ally gets {gift.GainPercent} % of that", on], "to", "percent", "gainPercent");
                break;
            case (SpellPart.Mana mana, [SpellPart.Summon summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Falls }]):
                yield return Said("when-summon-falls", ["mana", Signed(mana.BearerMaxHpPercent), $"of {Creature(summon.Creature).Name.Split(' ')[^1].ToLowerInvariant()}'s maximum HP", on], "to", "bearerMaxHpPercent");
                break;

            // F. Guards.
            case (SpellPart.SpellGuard { ReflectPercent: { } reflect } guard, []):
                yield return Said("next-enemy-spell-reflected", [$"{reflect} % of it", "once", Turns(guard.Turns), on], "to", "turns", "reflectPercent");
                break;

            // G. Ending and stealing effects.
            case (SpellPart.Dispel dispel, []):
                yield return Said(dispel.Steals ? "steal-buffs" : "end-buffs", [dispel.Amount is { } buffs ? $"{buffs}, newest" : "all", spell.Target == Spell.EnemyOrAlly && on is null ? "if aimed at an enemy" : null, on], "to", "amount", "steals");
                break;
            case (SpellPart.Cure cure, []):
                yield return Said("end-debuffs", [cure.Amount is { } debuffs ? $"{debuffs}" : "all", cure.Newest is { } newest ? newest ? "newest" : "not the newest" : null,
                    spell.Target == Spell.EnemyOrAlly && cure.To == SpellPart.Ally ? "if aimed at an ally or oneself" : null, on], "to", "amount", "newest");
                break;

            // H. The next blow and the next spell.
            case (SpellPart.Charge charge, []):
                yield return Said("weapon-charge", [OfPower(charge.Percent), charge.Attacks is { } attacks ? $"{attacks} attack{(attacks == 1 ? "" : "s")}" : null, spell.Element, on], "to", "percent", "attacks", "then");
                break;
            case (SpellPart.NextSpell next, []):
                yield return Said("next-spell",
                [
                    next.PowerPercent is { } power ? $"{Signed(power)} power" : null, next.ManaPercent is { } cost ? $"{Signed(cost)} Mana cost" : null, next.RepeatPercent is { } repeat ? $"cast once more, at {repeat} % of its power, at no cost" : null,
                    "once", Turns(next.Turns), on,
                ], "to", "turns", "powerPercent", "manaPercent", "repeatPercent");
                break;

            // I. Falling.
            case (SpellPart.Defeat { HpBelowPercent: { } below } defeat, []):
                yield return Said("defeat-below", [$"below {below} % of max. HP", beside.Any(one => one is SpellPart.Damage) ? "after the hit" : null, on], "to", "hpBelowPercent");
                break;

            // K. Summons.
            case (SpellPart.Summon summon, []):
                yield return Said("summon", [Creature(summon.Creature) is var (name, level) ? $"{name}, Level {level}" : null, summon.Count > 1 ? $"{summon.Count} at once" : null, summon.MostActive != 1 ? $"at most {summon.MostActive}" : null],
                    "creature", "count", "mostActive", "maxHpOfPower", "hitsOfPower", "while");
                yield return new("summon-grows", $"maximum HP + {OfPower(summon.MaxHpOfPower)}, each hit + {OfPower(summon.HitsOfPower)}");
                break;

            // The parts inside a trigger say when, and those at the start of a turn how many times; what else it has stands alone.
            case (SpellPart.Trigger trigger, _):
                if (Rest(trigger, "to", "at", trigger.At == SpellPart.Trigger.TurnStart ? "turns" : "", "then") is { Length: > 0 } rest)
                    yield return new("trigger", rest);
                break;
            default:
                yield return Said($"nobody here knows {RecordShape.Of(part.GetType()).Name}{In(around)}", []);
                break;
        }
    }

    static Line Lasting(Spell spell, SpellPart.Lasting part, SpellPart[] around, string? on)
    {
        // What its effect has beside the fields named, and what it has itself.
        string And(params string[] tells) => Rest(part.Effect, tells) + Rest(part, "to", "effect", "turns");
        var turns = Turns(part.Turns);
        switch (part.Effect, around)
        {
            case (IncomingSpellDamagePercent { Element: "" } spells, [SpellPart.Barrier]) when part.To == SpellPart.Bearer:
                return new("while-barrier", $"{Signed(spells.Amount)}, spell-damage-taken{Rest(part.Effect, "amount")}{Rest(part, "to", "effect")}");
            case (IncomingSpellDamagePercent spells, []):
                return new("spell-damage-taken", $"{Signed(spells.Amount)}, {(spells.Element == "" ? "all" : spells.Element)}, {turns}{Comma(on)}{And("amount", "element")}");
            case (IncomingElementDamagePercent { AttackKinds: ["spell"] } spells, []):
                var others = ForgeNames.Elements.Except(spells.Elements).ToList();
                return new("spell-damage-taken", $"{Signed(spells.Amount)}, {(others.Count == 1 && spells.Elements.Count == 11 ? $"all-but-{others[0]}" : string.Join(", ", spells.Elements))}, {turns}{Comma(on)}{And("amount", "elements", "attackKinds")}");
            case (IncomingWeaponDamagePercent weapons, []):
                return new("weapon-damage-taken", $"{Signed(weapons.Amount)}, {turns}{Comma(on)}{And("amount")}");
            case (IncomingAttackDamagePercent { AttackKinds: ["spell"], Hits: 1 } next, []):
                return new("next-enemy-spell", $"{Signed(next.Amount)}, once, {turns}{Comma(on)}{And("amount", "attackKinds", "hits")}");
            case (SpellPowerPercent power, []):
                return new("spell-power", $"{Signed(power.Amount)}, {turns}, {(power.Element == "" ? "all" : power.Element)}{Comma(on)}{And("amount", "element")}");
            case (SpellcastingDisabled, []):
                return new("no-spells", $"{part.Chance} %, {turns}{Comma(on)}{Rest(part, "to", "effect", "turns", "chance")}");
        }
        (string What, double Amount)? of = around is not [] ? null : part.Effect switch
        {
            StatPercent stat => (stat.Target, stat.Amount),
            DefensePercent defense => (defense.Target, defense.Amount),
            AllStatsPercent all => ("all", all.Amount),
            HealingReceivedPercent healing => ("healing-received", healing.Amount),
            MaxHpPercent hp => ("max-hp", hp.Amount),
            _ => null,
        };
        return of is { } found
            ? new("percentage", $"{Whom(spell, part.To)}, {Signed(found.Amount)}, {part.Turns} t{(part.Weakening is true ? " (D)" : "")}{Rest(part.Effect, "target", "amount")}{Rest(part, "to", "effect", "turns", part.Weakening is true ? "weakening" : "")}", found.What)
            : new($"nobody here knows {RecordShape.Of(part.Effect.GetType()).Name}{In(around)}", Rest(part.Effect) + Rest(part, "effect"));
    }

    /// <summary>Everything a record has that a new one hasn't, but for the fields named: ", chance 30, fromFallen True".</summary>
    static string Rest(object record, params string[] told) => string.Concat(
        from field in RecordShape.Of(record.GetType()).Fields
        let value = field.Get(record)
        where !told.Contains(field.JsonName) && !Equals(value, field.Default) && value is not System.Collections.ICollection { Count: 0 }
        select $", {field.JsonName} {(value is IEnumerable<object> some ? $"[{string.Join(", ", some)}]" : value)}");

    static string If(SpellCondition when) => when == new SpellCondition { NoBuff = true } ? "if target had no buff" : "if" + Rest(when);

    static string Whom(Spell spell, string? to) => to switch
    {
        SpellPart.Target => "the target",
        SpellPart.AllEnemies => "every enemy",
        SpellPart.RandomEnemy => "a random enemy",
        SpellPart.Self => "the caster",
        SpellPart.Ally => spell.Target == Spell.OtherAlly ? "an ally, not the caster" : "an ally or the caster",
        SpellPart.AllAllies => "every ally",
        _ => $"\"{to}\", whom nobody here knows",
    };

    /// <summary>Whom a status is put on, by what brings it.</summary>
    static string Whom(Spell spell, SpellPart.PutStatus status, IReadOnlyList<SpellPart> beside, SpellPart[] around) => (status.To, around) switch
    {
        (SpellPart.Target or SpellPart.RandomEnemy, []) when beside.OfType<SpellPart.Damage>().Any(hit => hit.To == status.To && hit.Strikes > 1) => "each single strike",
        (SpellPart.Target or SpellPart.AllEnemies, []) => Whom(spell, status.To),
        (SpellPart.AllEnemies, [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.TurnStart }]) when beside.Any(one => one is SpellPart.Damage) => Whom(spell, status.To),
        (SpellPart.Bearer, [SpellPart.Trigger { To: SpellPart.Target, At: SpellPart.Trigger.TurnStart }]) => "the target",
        (SpellPart.Other, [SpellPart.Charge]) => "whom the charged blow hits",
        (SpellPart.Other, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Hits }]) => "whom the summon hits",
        _ => $"\"{status.To}\"{In(around)}, whom nobody here knows",
    };

    /// <summary>What a part lies in: " in spell.summon, spell.trigger (summon, falls)".</summary>
    static string In(SpellPart[] around) => around is [] ? "" : " in " + string.Join(", ", around.Select(outer => RecordShape.Of(outer.GetType()).Name + (outer is SpellPart.Trigger trigger ? $" ({trigger.To}, {trigger.At})" : "")));

    /// <summary>A creature by its id, as every one so far is named: "mana-golem-level-18".</summary>
    static (string Name, string Level) Creature(string id) =>
        id.Split("-level-") is [var name, var level] ? (string.Join(' ', name.Split('-').Select(Capital)), level) : (id, "?");

    static string Capital(string word) => word.Length == 0 ? "" : char.ToUpperInvariant(word[0]) + word[1..];

    static string OfPower(double? percent) => $"{percent} % of [X]";

    static string Signed(double? percent) => $"{(percent < 0 ? "−" : "+")}{Math.Abs(percent ?? 0)} %";

    static string Turns(int? turns) => turns == 1 ? "1 turn" : $"{turns} turns";

    static string Comma(string? on) => on is null ? "" : ", " + on;
}
