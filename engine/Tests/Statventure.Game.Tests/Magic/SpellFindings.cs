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
        if (spell.RepeatManaPercent is { } dearer)
            lines.Add(new("cost-more", $"{dearer} % for each {CastInARow}"));
        return
        [
            .. lines.Where(line => line.What is null).Select(line => line.How.Length > 0 ? $"{line.Kind}: {line.How}" : line.Kind),
            // Two attributes raised alike are one line there and two parts: "strength, dexterity: an ally or the caster, +8 %, 3 t".
            .. lines.Where(line => line.What is not null).GroupBy(line => line.How).Select(same => $"{string.Join(", ", same.Select(line => line.What))}: {same.Key}"),
        ];
    }

    const string CastInARow = "cast of this spell in a row before this one, by this caster";

    /// <summary>One line: its kind and what it says of it, or instead of the kind what a percentage is of.</summary>
    readonly record struct Line(string Kind, string How, string? What = null);

    static IEnumerable<Line> Of(Spell spell, IReadOnlyList<SpellPart> parts, SpellPart[] around)
    {
        for (var i = 0; i < parts.Count; i++)
        {
            var lines = Of(spell, parts[i], parts, around);
            // The statuses, drains and splashes of a hit are those behind it.
            if (!IsTheHit(parts[i]) && parts.Skip(i + 1).Any(IsTheHit))
                lines = lines.Append(new("something before the hit", RecordShape.Of(parts[i].GetType()).Name));
            foreach (var line in lines)
                yield return line;
            foreach (var inside in Of(spell, parts[i].Parts, [.. around, parts[i]]))
                yield return inside;
        }
    }

    static bool IsTheHit(SpellPart part) => part is SpellPart.Damage { To: not (SpellPart.OtherEnemies or SpellPart.AnotherEnemy) };

    static IEnumerable<Line> Of(Spell spell, SpellPart part, IReadOnlyList<SpellPart> beside, SpellPart[] around)
    {
        // A line with what else the part has behind it. The fields it tells are named, not the values: a value the words don't show is seen by the test that changes it.
        Line Said(string kind, IEnumerable<string?> how, params string[] tells) => new(kind, string.Join(", ", how.OfType<string>()) + Rest(part, tells));
        var on = part.To == SpellPart.Target ? null : "on " + Whom(spell, part.To);
        // A spell for an ally, fallen or not: its other parts are for the fallen.
        var lives = spell.Target == Spell.AnyAlly && part.To == SpellPart.Ally ? "if the target lives" : null;
        switch (part, around)
        {
            // A. The hit and its size.
            case (SpellPart.Damage { To: SpellPart.OtherEnemies or SpellPart.AnotherEnemy } splash, []):
                yield return Said("splash", [OfPower(splash.Percent), splash.When is { } it ? If(it).Replace("if target", "if that enemy", StringComparison.Ordinal) : null, splash.To == SpellPart.AnotherEnemy ? "1" : null, on], "to", "when", "percent");
                break;
            case (SpellPart.Damage { When: { } when } again, []) when beside.TakeWhile(one => !ReferenceEquals(one, part)).Any(one => one is SpellPart.Damage && one.To == part.To):
                yield return Said("damage-again", [OfPower(again.Percent), If(when), on], "to", "when", "percent");
                break;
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
                    yield return new("damage-more", More(spell, more));
                break;
            case (SpellPart.Damage hit, [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.TurnStart } again]):
                yield return Said("damage-later", [OfPower(hit.Percent), again.Turns == 1 ? "start of caster's next turn" : "start of each of caster's next turns", $"{again.Turns} ×", on], "to", "percent");
                break;
            case (SpellPart.Damage { To: SpellPart.Bearer } hit, [SpellPart.Trigger { To: SpellPart.Target, At: SpellPart.Trigger.TurnStart } again]):
                yield return Said("damage-later", [OfPower(hit.Percent), again.Turns == 1 ? "start of target's next turn" : "start of each of target's next turns", $"{again.Turns} ×"], "to", "percent");
                break;
            case (SpellPart.Damage { To: SpellPart.Bearer } hit, [SpellPart.PutStatus { To: SpellPart.Target, Status: "frozen" }, SpellPart.Trigger { To: SpellPart.Bearer, At: SpellPart.Trigger.Ends }]):
                yield return Said("damage-later", [OfPower(hit.Percent), "when it thaws", "1 ×"], "to", "percent");
                break;
            case (SpellPart.Damage { To: SpellPart.Other } hit, [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.Missed } missed]):
                yield return Said("answer-to-a-miss", [OfPower(hit.Percent), spell.Element, Turns(missed.Turns), "on the attacker"], "to", "percent");
                break;
            case (SpellPart.Damage { To: SpellPart.Other } hit, [SpellPart.Trigger { At: SpellPart.Trigger.Struck, AttackKinds: { } kinds } struck]):
                yield return Said("retaliation", [OfPower(hit.Percent), string.Join(", ", kinds), spell.Element, Turns(struck.Turns), "on " + Whom(spell, struck.To)], "to", "percent");
                break;
            case (SpellPart.Damage { To: SpellPart.Bearer } hit, [SpellPart.SpellField field, SpellPart.Trigger { At: SpellPart.Trigger.TurnStart, Turns: null } each]):
                yield return Said("field", [OfPower(hit.Percent), Turns(field.Turns), "start of each of their turns", "damage", spell.Element, hit.When is { } some ? If(some) : null, "on " + Whom(spell, each.To)], "to", "when", "percent");
                break;
            case (SpellPart.Damage { To: SpellPart.Bearer } hit, [SpellPart.SpellField field, SpellPart.Trigger { At: SpellPart.Trigger.Casts, Turns: null } each]):
                yield return Said("field", [OfPower(hit.Percent), Turns(field.Turns), $"when {(each.To == SpellPart.AllEnemies ? "an enemy" : Whom(spell, each.To))} casts a spell", "damage", spell.Element, "on " + Whom(spell, each.To)], "to", "percent");
                break;
            case (SpellPart.Damage { To: SpellPart.AnotherEnemy } arc, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Hits }]):
                yield return Said("summon-strikes-second", [$"{arc.DamagePercent} % of the damage", "when each attack", on], "to", "damagePercent");
                break;
            case (SpellPart.Damage hit, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.AllAllies, At: SpellPart.Trigger.Casts, Element: { } cast }]):
                yield return Said("while-summon-stands", [OfPower(hit.Percent), "damage", spell.Element, $"its side casts a {Capital(cast)} spell", on], "to", "percent");
                break;
            case (SpellPart.Damage hit, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Falls }]):
                yield return Said("when-summon-falls", [OfPower(hit.Percent), "damage", spell.Element, on], "to", "percent");
                break;
            case (SpellPart.Damage hit, [SpellPart.Barrier, SpellPart.Trigger { To: SpellPart.Bearer, At: SpellPart.Trigger.Ends }]):
                yield return Said("barrier-ends-burst", [OfPower(hit.Percent), hit.Element ?? spell.Element, on], "to", "percent", "element");
                break;

            // B. The elements' statuses.
            // Always the first, then the same once more with a chance.
            case (SpellPart.PutStatus { Chance: { } twice, Stacks: null } second, []) when beside.TakeWhile(one => !ReferenceEquals(one, part)).Any(one => one is SpellPart.PutStatus && one == second with { Chance = null }):
                yield return Said("second-stack", [StatusName(second.Status), $"{twice} %", on], "to", "status", "chance", "turns");
                break;
            // The first tells of all.
            case (SpellPart.PutStatus, []) when IsEachOneStruck(beside) && !ReferenceEquals(part, beside[1]):
                break;
            case (SpellPart.PutStatus { To: SpellPart.Bearer, MaxHpPercent: { } each } held, [SpellPart.Barrier]):
                yield return Said("while-barrier", [held.Status, $"{each} % of max. HP"], "to", "status", "maxHpPercent");
                break;
            case (SpellPart.PutStatus status, _):
                var ofElement = status is { OfElement: true, Status: null };
                yield return Said(ofElement ? "The status of the element it strikes as" : StatusName(status.Status),
                [
                    Whom(spell, status, beside, around), status.Chance is { } chance ? $"{chance} %" : "always", status.Stacks is { } stacks ? $"{stacks} stacks" : null,
                    (status.Turns ?? (around is [SpellPart.SpellField hallowed] ? hallowed.Turns : null)) is { } turns ? $"{turns} t" : null, status.SharePercent is { } share ? $"{share} %{OfWhat(status, beside, around)}" : null,
                    status.Percent is { } ofPower ? OfPower(ofPower) : null, status.MaxHpPercent is { } ofMost ? $"{ofMost} % of max. HP" : null, status.More is [{ When.Races: { } hated } hotter] ? ShareOn(hotter, hated) : null,
                    status.When is { } has ? If(has) : null,
                    status.BossResistsPercent is { } resisted ? $"a boss resists {resisted} %" : null,
                    status.Ignores is [SpellPart.Immunity] ? "even on the immune" : null,
                    around switch
                    {
                        [SpellPart.SpellField] or [SpellPart.SpellField, SpellPart.Trigger { At: SpellPart.Trigger.TurnStart }] => "as field",
                        // Where damage comes back too, its line says of which attacks.
                        [SpellPart.Trigger { At: SpellPart.Trigger.Struck, AttackKinds: [var kind] }] when !beside.Any(one => one is SpellPart.Damage) => $"{kind} only",
                        [SpellPart.Hold, SpellPart.Trigger { To: SpellPart.Bearer, At: SpellPart.Trigger.Ends }] => "when it wakes",
                        // "Each single strike" says when.
                        [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.TurnStart }] when status.To == SpellPart.RandomEnemy => null,
                        [.., SpellPart.Trigger { At: SpellPart.Trigger.TurnStart } each] => beside.Any(one => one is SpellPart.Damage) ? "as damage-later" : $"start of each of target's next turns, {each.Turns} times",
                        _ => null,
                    },
                ], "to", ofElement ? "ofElement" : "status", "when", "chance", "stacks", "turns", "sharePercent", "percent", "maxHpPercent", status.More is [{ When.Races: not null }] ? "more" : "", "bossResistsPercent", "while", status.Ignores is [SpellPart.Immunity] ? "ignores" : "");
                break;
            case (SpellPart.ChangeStatus { MoreTurns: { } longer } stays, []):
                yield return Said("status-longer", [StatusName(stays.Status), Turns(longer), stays.When is { } only ? If(only) : null, on], "to", "when", "status", "moreTurns");
                break;
            case (SpellPart.ChangeStatus { Renews: true } renewed, []):
                yield return Said("status-renewed", [StatusName(renewed.Status), $"if target has {renewed.Status}", on], "to", "status", "renews");
                break;
            case (SpellPart.SpendStatus spent, []):
                yield return Said("status-spent", [$"{100 + (spent.MorePercent ?? 0)} % of its remaining damage", StatusName(spent.Status), on], "to", "status", "morePercent");
                break;
            // Whoever has the status loses it and is stunned: the stun tells both.
            case (SpellPart.EndStatuses ends, []) when beside.OfType<SpellPart.Hold>().Any(stun => TurnsInto(stun, beside) == ends):
                break;
            case (SpellPart.Hold stun, []) when TurnsInto(stun, beside) is { } ended:
                yield return Said("status-turns-into", [$"from {ended.Statuses[0]}", Turns(stun.Turns), on], "to", "when", "as", "turns");
                break;
            case (SpellPart.EndStatuses ends, []):
                yield return Said("end-statuses", [.. ends.Statuses, ends.When is { } those ? If(those) : null, on], "to", "when", "statuses");
                break;

            // C. Numbers of a fighter, for some turns.
            case (SpellPart.Lasting lasting, _):
                yield return Lasting(spell, lasting, around, on);
                break;

            // D. Turns and Action Points.
            case (SpellPart.Hold { As: SpellPart.Hold.Stunned } stun, [] or [SpellPart.Charge]):
                yield return Said("stun", [stun.Chance is { } stuns ? $"{stuns} %" : "always", Turns(stun.Turns), stun.When?.Races is not null ? If(stun.When) : null, around is [] ? on : stun.To == SpellPart.Other ? "on whom the blow hits" : $"on \"{stun.To}\", whom nobody here knows",
                    stun.Weakening is true ? SpellSurvey.WhatABreathWeakens : null], "to", "as", "chance", "turns", stun.When?.Races is not null ? "when" : "", stun.Weakening is true ? "weakening" : "");
                break;
            case (SpellPart.Hold hold, []):
                yield return Said("hold",
                [
                    Turns(hold.Turns), hold.As == SpellPart.Hold.Stone ? "petrified" : hold.As, hold.BossResistsPercent is { } resists ? $"a boss resists {resists} %" : null,
                    hold.RestTurns is { } spared ? $"not the same target for {Turns(spared)}" : null, on,
                ], "to", "as", "turns", "bossResistsPercent", "restTurns", "while");
                break;
            // "30 %, a Soaked one for certain": one with the status loses it always, one without it perhaps. The first tells both.
            case (SpellPart.ActionPoints { Amount: < 0, When.Status: not null } certain, []) when beside.Any(one => one is SpellPart.ActionPoints perhaps && Surely(perhaps) == certain):
                break;
            case (SpellPart.ActionPoints { Amount: < 0 } perhaps, []) when Surely(perhaps) is { } sure && beside.Contains(sure):
                yield return Said("lose-ap", [$"{-perhaps.Amount}", "its next turn", $"{perhaps.Chance} %", $"certain {If(sure.When!)}", on], "to", "when", "chance", "amount");
                break;
            case (SpellPart.ActionPoints { Amount: < 0 } loss, []):
                yield return Said("lose-ap", [$"{-loss.Amount}", "its next turn", loss.When is { } dragged ? If(dragged) : null, loss.Chance is { } likely ? $"{likely} %" : "always", on], "to", "when", "chance", "amount");
                break;
            case (SpellPart.ActionPoints { Amount: > 0, When: { } when } gain, []):
                yield return Said("gain-ap", [$"{gain.Amount}", If(when), on], "to", "when", "amount");
                break;
            case (SpellPart.TurnMeter meter, []):
                yield return Said("turn-gauge", [Signed(meter.Percent), on], "to", "percent");
                break;
            case (SpellPart.TurnMeter { To: SpellPart.Other } meter, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Hits }]):
                yield return Said("summon-hit-turn-gauge", [Signed(meter.Percent)], "to", "percent");
                break;

            // E. Healing, barriers and Mana.
            case (SpellPart.Heal { SurplusPercent: { } over }, []):
                yield return Said("overflow-heal", [$"{over} % of healing past maximum HP", on], "to", "surplusPercent");
                break;
            case (SpellPart.Heal heal, []):
                yield return Said("heal",
                [
                    heal.Percent is { } healed ? OfPower(healed) : null, heal.Amount is { } flat ? $"+{flat} HP" : null, heal.MaxHpPercent is { } ofAll ? $"{ofAll} % of max. HP" : null,
                    heal.DamagePercent is { } regained ? $"{regained} % of the damage" : null, heal.Shared is true ? "split" : null, lives, on,
                ], "to", "percent", "amount", "maxHpPercent", "damagePercent", heal.Shared is true ? "shared" : "", "more");
                foreach (var more in heal.More ?? [])
                    yield return new("heal-more", More(spell, more));
                break;
            case (SpellPart.Heal { To: SpellPart.Bearer } heal, [SpellPart.Trigger { At: SpellPart.Trigger.Hurt } hurt]):
                yield return Said("heal-when-hurt", [OfPower(heal.Percent), hurt.Uses == 1 ? "once" : $"{hurt.Uses} times", Turns(hurt.Turns), "on " + Whom(spell, hurt.To)], "to", "percent");
                break;
            case (SpellPart.Heal { To: SpellPart.Bearer } heal, [SpellPart.Hold hold, SpellPart.Trigger { To: SpellPart.Bearer, At: SpellPart.Trigger.Ends }]):
                yield return Said("when-it-ends", ["heal", $"{heal.MaxHpPercent} % of max. HP", "on " + Whom(spell, hold.To)], "to", "maxHpPercent");
                break;
            case (SpellPart.Cure { To: SpellPart.Bearer } cure, [SpellPart.Hold hold, SpellPart.Trigger { To: SpellPart.Bearer, At: SpellPart.Trigger.Ends }]):
                yield return Said("when-it-ends", ["end-debuffs", HowMany(cure), "on " + Whom(spell, hold.To)], "to", "amount");
                break;
            case (SpellPart.Heal heal, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Falls }]):
                yield return Said("when-summon-falls", [OfPower(heal.Percent), "heal", on], "to", "percent");
                break;
            case (SpellPart.Barrier { SurplusPercent: { } full } barrier, []):
                yield return Said("overheal-barrier", [$"{full} % of it", Turns(barrier.Turns), on], "to", "surplusPercent", "turns");
                break;
            case (SpellPart.Barrier barrier, []):
                yield return Said("barrier", [barrier.Percent is { } raised ? OfPower(raised) : null, barrier.DamagePercent is { } dealt ? $"{dealt} % of the damage" : null, Turns(barrier.Turns), on], "to", "percent", "damagePercent", "turns", "while");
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
            case (SpellPart.Mana { To: SpellPart.Self, CostPercent: { } back, When: { } when } refund, []):
                yield return Said("mana-refund", [$"{back} % of its cost", If(when)], "to", "when", "costPercent");
                break;
            case (SpellPart.Mana mana, []):
                yield return Said("mana-restore", [mana.Percent is { } restored ? OfPower(restored) : null, mana.MaxManaPercent is { } ofMana ? $"{ofMana} % of max. Mana" : null, on], "to", "percent", "maxManaPercent");
                break;
            case (SpellPart.Mana mana, [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.SidePutsStatus } each]):
                yield return Said("mana-restore", [$"{mana.MaxManaPercent} % of max. Mana", $"its side {(each.Status == "shocked" ? "Shocks" : $"puts {each.Status} on")} an enemy", Turns(each.Turns), on], "to", "maxManaPercent");
                break;
            case (SpellPart.Mana mana, [SpellPart.Summon summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Falls }]):
                yield return Said("when-summon-falls", ["mana", Signed(mana.BearerMaxHpPercent), $"of {Creature(summon.Creature).Name.Split(' ')[^1].ToLowerInvariant()}'s maximum HP", on], "to", "bearerMaxHpPercent");
                break;

            // F. Guards.
            case (SpellPart.SpellGuard { ReflectPercent: { } reflect } guard, []):
                yield return Said("next-enemy-spell-reflected", [$"{reflect} % of it", "once", Turns(guard.Turns), on], "to", "turns", "reflectPercent");
                break;
            case (SpellPart.HitGuard great, []):
                yield return Said("next-big-hit-nothing", [$"over {great.OverMaxHpPercent} % of max. HP", "once", Turns(great.Turns), on], "to", "turns", "overMaxHpPercent");
                break;
            case (SpellPart.DeathGuard saves, []):
                yield return Said("saved-at-1-hp", ["once", Turns(saves.Turns), saves.Percent is { } then ? $"healed for {then} %, of [X]" : null, on], "to", "turns", "percent");
                break;
            case (SpellPart.DebuffGuard next, []):
                yield return Said("debuff-ward", ["once", Turns(next.Turns), on], "to", "turns");
                break;
            case (SpellPart.Images images, []):
                yield return Said("decoy", [$"{images.Uses} times", $"{images.CatchPercent} %", Turns(images.Turns), "single-target attacks and spells", on], "to", "turns", "uses", "catchPercent");
                break;
            case (SpellPart.Link { Moves: false } link, []):
                var (linked, others) = link is { To: SpellPart.AllEnemies, Onto: SpellPart.OtherEnemies } ? ("a linked enemy", "the other linked ones") : (link.To == SpellPart.Target ? "target" : Whom(spell, link.To), Whom(spell, link.Onto));
                yield return Said("damage-shared", [$"{link.Percent} % of it", $"when {linked} takes {Elements(link.Elements)} damage", Turns(link.Turns), Elements(link.Elements), "on " + others],
                    "to", "onto", "turns", "percent", "elements");
                break;
            case (SpellPart.DrawSpells draws, []):
                yield return Said("draw-spells", [Elements(draws.Elements), Turns(draws.Turns), Signed(draws.Percent), draws.ManaPercent is { } absorbed ? $"{absorbed} % of the damage back as Mana" : null, on],
                    "to", "turns", "elements", "percent", "manaPercent");
                break;

            // G. Ending and stealing effects.
            case (SpellPart.Dispel dispel, []):
                yield return Said(dispel.Steals ? "steal-buffs" : "end-buffs", [dispel.Amount is { } buffs ? $"{buffs}, newest" : "all", spell.Target == Spell.EnemyOrAlly && on is null ? "if aimed at an enemy" : null, on], "to", "amount", "steals");
                break;
            // Not so many debuffs, but what lowers one attribute.
            case (SpellPart.Cure { Lowers: { } attribute } cure, []):
                yield return Said($"end-{attribute}-loss", [on], "to", "lowers");
                break;
            case (SpellPart.Cure cure, []):
                yield return Said("end-debuffs", [HowMany(cure), (cure.First, cure.Newest) switch
                    {
                        ({ } before, true) => $"{string.Join(" or ", before)} first, else the newest",
                        ({ } before, _) => $"{string.Join(", ", before)} first{(cure.Newest is null ? "" : ", not the newest")}",
                        (null, { } newest) => newest ? "newest" : "not the newest",
                        _ => null,
                    },
                    spell.Target == Spell.EnemyOrAlly && cure.To == SpellPart.Ally ? "if aimed at an ally or oneself" : lives, on], "to", "amount", "newest", "first");
                break;
            case (SpellPart.Cure { To: SpellPart.Bearer } cure, [SpellPart.Trigger { At: SpellPart.Trigger.TurnStart } each]):
                yield return Said("end-debuffs-over-turns", [HowMany(cure), "start of each of their turns", Turns(each.Turns), "on " + Whom(spell, each.To)], "to", "amount");
                break;
            case (SpellPart.Cure cure, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.TurnStart, Turns: null }]):
                yield return Said("while-summon-stands", ["end-debuffs", HowMany(cure), "start of the summon's turns", on], "to", "amount");
                break;

            // H. The next blow and the next spell.
            case (SpellPart.Charge charge, []):
                yield return Said("weapon-charge", [OfPower(charge.Percent), charge.Attacks is { } attacks ? $"{attacks} attack{(attacks == 1 ? "" : "s")}" : null, charge.Turns is { } charged ? Turns(charged) : null, spell.Element,
                    charge.WeaponType is { } weapon ? $"only {weapon}" : null, on], "to", "percent", "attacks", "turns", "weaponType", "more", "then");
                foreach (var more in charge.More ?? [])
                    yield return new("damage-more", More(spell, more) + ", on weapon-charge");
                break;
            case (SpellPart.NextSpell next, []):
                yield return Said("next-spell",
                [
                    next.PowerPercent is { } power ? $"{Signed(power)} power" : null, next.ManaPercent is { } cost ? $"{Signed(cost)} Mana cost" : null, next.RepeatPercent is { } repeat ? $"cast once more, at {repeat} % of its power, at no cost" : null,
                    next.Elements is null ? null : Elements(next.Elements), "once", Turns(next.Turns), on,
                ], "to", "turns", "powerPercent", "manaPercent", "repeatPercent", "elements");
                break;

            // I. Falling and rising.
            case (SpellPart.Revive revive, []):
                yield return Said("revive", [revive.Percent is { } risen ? OfPower(risen) : null, revive.MaxHpPercent is { } most ? $"{most} % of max. HP" : null, on], "to", "percent", "maxHpPercent");
                break;
            case (SpellPart.RiseAgain rises, []):
                yield return Said("rise-again", [OfPower(rises.Percent), "once", Turns(rises.Turns), on], "to", "turns", "percent");
                break;
            case (SpellPart.Defeat { HpBelowPercent: { } below } defeat, []):
                yield return Said("defeat-below", [$"below {below} % of max. HP", beside.Any(one => one is SpellPart.Damage) ? "after the hit" : null, on], "to", "hpBelowPercent");
                break;

            // J. The weather: which there are is the world's, and that it is cast on the map too is the kind's own doing; a record says neither.
            case (SpellPart.Weather weather, []):
                yield return Said("weather", ["events the shared set of 23", Turns(weather.Turns), "castable on map"], "turns");
                break;

            // K. Summons.
            case (SpellPart.Summon summon, []):
                yield return Said("summon", [Creature(summon.Creature) is var (name, level) ? $"{name}, Level {level}" : null, summon.Count > 1 ? $"{summon.Count} at once" : null, summon.MostActive != 1 ? $"at most {summon.MostActive}" : null],
                    "creature", "count", "mostActive", "maxHpOfPower", "hitsOfPower", "while");
                yield return new("summon-grows", $"maximum HP + {OfPower(summon.MaxHpOfPower)}, each hit + {OfPower(summon.HitsOfPower)}");
                break;

            // The parts inside a trigger say when, and those at the start of a turn how many times; what comes back at whoever strikes or misses says also for how long, and to which strikes. What else it has stands alone.
            case (SpellPart.Trigger trigger, _):
                // "Its side casts a Lightning spell", "its side Shocks an enemy, 3 turns".
                string[] told = trigger switch
                {
                    { To: SpellPart.AllAllies, At: SpellPart.Trigger.Casts, Element: not null } when around is [SpellPart.Summon] && trigger.Then.Any(one => one is SpellPart.Damage) => ["element"],
                    { To: SpellPart.Self, At: SpellPart.Trigger.SidePutsStatus } when around is [] && trigger.Then.Any(one => one is SpellPart.Mana) => ["status", "turns"],
                    _ => [],
                };
                // How often it heals, for how long and whom, the healing says.
                if (trigger.At == SpellPart.Trigger.Hurt && around is [] && trigger.Then.Any(one => one is SpellPart.Heal))
                    told = ["turns", "uses"];
                var answers = trigger is { At: SpellPart.Trigger.Struck, AttackKinds: not null } or { At: SpellPart.Trigger.Missed } && trigger.Then.Any(one => one is SpellPart.Damage { To: SpellPart.Other });
                // A status that whoever strikes gets says to which strikes, if they are of one kind; on whom it waits and for how long stands alone.
                var chills = trigger is { At: SpellPart.Trigger.Struck, AttackKinds: not null } && !answers;
                if (Rest(trigger, [chills ? "" : "to", "at", trigger.At == SpellPart.Trigger.TurnStart || answers ? "turns" : "", answers && trigger.At == SpellPart.Trigger.Struck || chills && trigger.AttackKinds!.Count == 1 ? "attackKinds" : "", "then", .. told]) is { Length: > 0 } rest)
                    yield return new("trigger", rest.TrimStart(',', ' '));
                break;
            // J. The field: a hit at the start of each turn, or as one casts, says for how long.
            case (SpellPart.SpellField { While: [SpellPart.Trigger { At: SpellPart.Trigger.TurnStart, Turns: null, Then: [SpellPart.PutStatus] } each] } field, []):
                yield return Said("field", [Turns(field.Turns), "start of each of their turns", "status", "on " + Whom(spell, each.To)], "turns", "while");
                break;
            case (SpellPart.SpellField field, []):
                var burns = field.While.OfType<SpellPart.Trigger>().Any(begins => begins.At is SpellPart.Trigger.TurnStart or SpellPart.Trigger.Casts && begins.Then.Any(one => one is SpellPart.Damage));
                if (Rest(field, burns ? "turns" : "", "while") is { Length: > 0 } unsaid)
                    yield return new("field", unsaid);
                break;
            default:
                yield return Said($"nobody here knows {RecordShape.Of(part.GetType()).Name}{In(around)}", []);
                break;
        }
    }

    /// <summary>What a loss that is likely for one without a status is for one with it: the same, and always. Null for any other.</summary>
    static SpellPart.ActionPoints? Surely(SpellPart.ActionPoints perhaps) =>
        perhaps is { Chance: not null, When: { Without: { } status } when } && when == new SpellCondition { Without = status } ? perhaps with { Chance = null, When = new() { Status = status } } : null;

    static Line Lasting(Spell spell, SpellPart.Lasting part, SpellPart[] around, string? on)
    {
        // What its effect has beside the fields named, and what it has itself.
        string And(params string[] tells) => Rest(part.Effect, tells) + Rest(part, "to", "effect", "turns");
        var turns = Turns(part.Turns);
        switch (part.Effect, around)
        {
            case (IncomingSpellDamagePercent { Element: "" } spells, [SpellPart.Barrier]) when part.To == SpellPart.Bearer:
                return new("while-barrier", $"{Signed(spells.Amount)}, spell-damage-taken{Rest(part.Effect, "amount")}{Rest(part, "to", "effect")}");
            case (StatusImmune ward, [SpellPart.Barrier]) when part.To == SpellPart.Bearer:
                return new("while-barrier", $"status-ward, {string.Join(", ", ward.Statuses)}{Rest(part.Effect, "statuses")}{Rest(part, "to", "effect")}");
            case (IncomingAttackDamagePercent { AttackKinds: [] } all, [SpellPart.Hold hold]) when part.To == SpellPart.Bearer:
                return new("damage-taken", $"{Signed(all.Amount)}, {Turns(hold.Turns)}, while {hold.As}{Rest(part.Effect, "amount")}{Rest(part, "to", "effect")}");
            case (DamageImmune, [SpellPart.Hold hold]) when part.To == SpellPart.Bearer:
                return new("no-damage", $"{Turns(hold.Turns)}, on {Whom(spell, hold.To)}{Rest(part, "to", "effect")}");
            case (DebuffsWait, [SpellPart.Hold hold]) when part.To == SpellPart.Bearer:
                return new("debuffs-wait", $"on {Whom(spell, hold.To)}{Rest(part, "to", "effect")}");
            case (StatusFullAt full, [SpellPart.Summon]):
                return new("while-summon-stands", $"{BattleElementsRecordTests.Game.Statuses.GetValueOrDefault(full.Status)?.Becomes}-at-stacks, stacks {full.Stacks}{Comma(on)}{Rest(part, "to", "effect")}");
            case (HealingGivenPercent heals, [SpellPart.Summon]):
                return new("while-summon-stands", $"healing-given, {Signed(heals.Amount)}{Comma(on)}{Rest(part.Effect, "amount")}{Rest(part, "to", "effect")}");
            case (SpellPowerPercent power, [SpellPart.Summon]):
                return new("while-summon-stands", $"spell-power, {power.Element}, {Signed(power.Amount)}{Comma(on)}{Rest(part.Effect, "amount", "element")}{Rest(part, "to", "effect")}");
            case (DefensePercent defense, [SpellPart.Summon]) when part.To == SpellPart.Summoned:
                return new("summon-has", $"{defense.Target}, {Signed(defense.Amount)}{Rest(part.Effect, "target", "amount")}{Rest(part, "to", "effect")}");
            case (StatPercent stat, [SpellPart.Summon]):
                return new("while-summon-stands", $"stat-percent, {stat.Target}, {Signed(stat.Amount)}{Comma(on)}{Rest(part.Effect, "target", "amount")}{Rest(part, "to", "effect")}");
            case (DefensePercent defense, [SpellPart.Summon]):
                return new("while-summon-stands", $"stat-percent, {defense.Target}, {Signed(defense.Amount)}{Comma(on)}{Rest(part.Effect, "target", "amount")}{Rest(part, "to", "effect")}");
            // The summon steps in, and it does for whoever called it.
            case (InterceptAllyAttackChance { AttackKinds: ["melee", "ranged"], OnlySummoner: true } guard, [SpellPart.Summon]) when part.To == SpellPart.Summoned:
                return new("while-summon-stands", $"intercepts-weapon-attacks, {guard.Amount} %, on the caster{Rest(part.Effect, "amount", "attackKinds", "onlySummoner")}{Rest(part, "to", "effect")}");
            case (IncomingSpellDamagePercent spells, []):
                return new("spell-damage-taken", $"{Signed(spells.Amount)}, {(spells.Element == "" ? "all" : spells.Element)}, {turns}{Comma(on)}{And("amount", "element")}");
            case (IncomingElementDamagePercent { AttackKinds: ["spell"] } spells, []):
                var others = ForgeNames.Elements.Except(spells.Elements).ToList();
                return new("spell-damage-taken", $"{Signed(spells.Amount)}, {(others.Count == 1 && spells.Elements.Count == 11 ? $"all-but-{others[0]}" : string.Join(", ", spells.Elements))}, {turns}{Comma(on)}{And("amount", "elements", "attackKinds")}");
            case (IncomingElementDamagePercent { AttackKinds: [] } any, []):
                return new("spell-damage-taken", $"{Signed(any.Amount)}, {Elements(any.Elements)}, {turns}{Comma(on)}, {SpellSurvey.WhateverItComesFrom}{And("amount", "elements")}");
            case (StatusImmune ward, []):
                return new("status-ward", $"{string.Join(", ", ward.Statuses)}, {turns}{Comma(on)}{And("statuses")}");
            case (SpeedLossImmune, []):
                return new("speed-loss-ward", $"{turns}{Comma(on)}{And()}");
            // Only weapons ask for Accuracy; the survey says so where it is the whole side.
            case (IncomingWeaponHitPercent aim, []) when part.To is SpellPart.AllAllies or SpellPart.Ally:
                var (side, aimed) = (part.To == SpellPart.AllAllies, aim.WeaponType.Length > 0 ? aim.WeaponType + " " : "");
                return new("accuracy", $"every enemy, {Signed(aim.Amount)}, {part.Turns} t, {(side && aimed.Length == 0 ? "weapon " : aimed)}attacks against {(side ? "your side" : "the target")}{And("amount", "weaponType")}");
            case (IncomingSpellMissChance miss, []):
                return new("spells-miss", $"{miss.Amount} %, {turns}{Comma(on)}{And("amount")}");
            case (IncomingAttackMissChance { AttackKinds: ["ranged"] } miss, []):
                return new("ranged-attacks-miss", $"{miss.Amount} %, {turns}{Comma(on)}{And("amount", "attackKinds")}");
            case (TurnStartMaxHpLossPercent loss, []) when part.To == SpellPart.Self:
                return new("hp-price", $"{loss.Amount} % of max. HP, start of each of caster's turns, {turns}{(loss.LeavesLastHp ? ", never the last HP" : "")}{And("amount", "leavesLastHp")}");
            case (IncomingWeaponDamagePercent weapons, []):
                return new("weapon-damage-taken", $"{Signed(weapons.Amount)}, {turns}{Comma(on)}{And("amount")}");
            case (IncomingAttackDamagePercent { AttackKinds: ["ranged"] } shots, []):
                return new("weapon-damage-taken", $"{Signed(shots.Amount)}, {turns}, only ranged{Comma(on)}{And("amount", "attackKinds")}");
            case (IncomingAttackDamagePercent { AttackKinds: ["melee", "ranged"], Hits: > 0 } blows, []):
                return new("weapon-damage-taken", $"{Signed(blows.Amount)}, {blows.Hits} times{(part.Turns is null ? "" : $", {turns}")}{Comma(on)}{And("amount", "attackKinds", "hits")}");
            case (IncomingRaceDamagePercent races, []):
                return new("race-damage-taken", $"{Signed(races.Amount)}, {string.Join(", ", races.RaceIds)}, {turns}{Comma(on)}{And("amount", "raceIds")}");
            case (DamageDealtPercent { AgainstCaster: true } dealt, []):
                return new("damage-dealt", $"{Signed(dealt.Amount)}, {turns}, against the caster{Comma(on)}{And("amount", "againstCaster")}");
            case (DamageDealtPercent { AgainstCaster: false, Hits: 1 } dealt, []) when part.Turns is null:
                return new("damage-dealt", $"{Signed(dealt.Amount)}, once, its next attack or spell against your side{Comma(on)}{And("amount", "hits")}");
            case (IncomingAttackDamagePercent { AttackKinds: [] } all, []):
                return new("damage-taken", $"{Signed(all.Amount)}, {turns}{Comma(on)}{And("amount")}");
            case (TauntChance taunt, []):
                return new("taunt", $"{taunt.Amount} %, {turns}, single-target attacks{Comma(on)}{And("amount")}");
            case (IncomingAttackDamagePercent { AttackKinds: ["spell"], Hits: 1 } next, []):
                return new("next-enemy-spell", $"{Signed(next.Amount)}, once, {turns}{Comma(on)}{And("amount", "attackKinds", "hits")}");
            case (SpellPowerPercent power, []):
                return new("spell-power", $"{Signed(power.Amount)}, {(power.Element == "" ? $"{turns}, all" : $"{power.Element}, {turns}")}{Comma(on)}{And("amount", "element")}");
            // The record says how much less.
            case (SpellCostPercent cost, []):
                return new("spell-cost", $"{Signed(-cost.Amount)}, {(cost.Element == "" ? "all" : cost.Element)}, {turns}{Comma(on)}{And("amount", "element")}");
            case (TurnStartRestorePercent each, []):
                return new("restore-over-turns", $"{each.Hp} % of max. HP, {each.Mana} % of max. Mana, {turns}, start of each of their turns{Comma(on)}{And("hp", "mana")}");
            case (HealingManaPercent healing, []):
                return new("mana-for-healing", $"{healing.Amount} % of healing given, {turns}{Comma(on)}{And("amount")}");
            case (HealingDisabled, []):
                return new("no-healing", $"{turns}{Comma(on)}{And()}");
            case (DebuffImmune, []):
                return new("debuff-immune", $"{turns}{Comma(on)}{And()}");
            case (Undying, []):
                return new("hp-not-below-1", $"{turns}{Comma(on)}{And()}");
            case (FleeDisabled, []):
                return new("no-flee", $"{turns}{Comma(on)}{And()}");
            case (SpellcastingDisabled, []):
                return new("no-spells", $"{part.Chance} %, {turns}{Comma(on)}{Rest(part, "to", "effect", "turns", "chance")}");
        }
        (string What, double Amount)? of = around is not [] ? null : part.Effect switch
        {
            StatPercent stat => (stat.Target, stat.Amount),
            DefensePercent defense => (defense.Target, defense.Amount),
            AllStatsPercent all => ("all", all.Amount),
            HealingReceivedPercent healing => ("healing-received", healing.Amount),
            WeaponHitPercent aim => ("accuracy", aim.Amount),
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

    /// <summary>What is added if something holds, "+20 %, if target had no buff", or for each one of something: "15 % for each cracked stack, at most 45 %".</summary>
    static string More(Spell spell, SpellMore more) => more.Per switch
    {
        null when more.When is { Races: not null } some => $"{If(some)}, {Signed(more.Percent)}{Rest(more, "percent", "when")}",
        null => Signed(more.Percent) + (more.When is { } when ? ", " + If(when) : "") + Rest(more, "percent", "when"),
        SpellMore.CastsInARow => $"{more.Percent} % for each {CastInARow}{Rest(more, "percent", "per")}",
        SpellMore.Stacks => $"{more.Percent} % for each {more.Status} stack{AtMost(more)}{Rest(more, "percent", "per", "status", "most")}",
        SpellMore.SpeedAhead => $"{more.Percent} % for each point of Speed of the caster over the target's{AtMost(more)}{Rest(more, "percent", "per", "most")}",
        SpellMore.ElementCasts => $"{more.Percent} % for each {Capital(spell.Element)} spell the caster has cast this battle{AtMost(more)}{Rest(more, "percent", "per", "most")}",
        SpellMore.TargetArmor => $"{more.Percent} % for each {more.Every} Armor of the target{AtMost(more)}{Rest(more, "percent", "per", "every", "most")}",
        _ => "nobody here knows" + Rest(more),
    };

    /// <summary>What some races take of a status each turn: "twice the share on Devils, Demons and Undead".</summary>
    static string ShareOn(SpellMore more, IReadOnlyList<string> races) =>
        $"{(more.Percent == 100 ? "twice" : $"{1 + more.Percent / 100} times")} the share on {string.Join(" and ", string.Join(", ", races.SkipLast(1).Select(Folk)), Folk(races[^1]))}{Rest(more, "percent", "when")}{Rest(more.When!, "races")}";

    static string Folk(string race) => Capital(race) + (race == "undead" ? "" : "s");

    /// <summary>What a status's share is a share of. Nothing is said of the hit it comes with; what the caster's side gets goes by all the damage before it, or by the healing it comes with.</summary>
    static string OfWhat(SpellPart.PutStatus status, IReadOnlyList<SpellPart> beside, SpellPart[] around) => around switch
    {
        [SpellPart.Summon, SpellPart.Trigger { At: SpellPart.Trigger.Heals }] => " of the heal",
        [] when status.To is SpellPart.Self or SpellPart.Ally or SpellPart.AllAllies =>
            beside.TakeWhile(one => !ReferenceEquals(one, status)).Any(one => one is SpellPart.Heal && one.To == status.To) ? " of the heal" : " of the damage",
        _ => "",
    };

    static string AtMost(SpellMore more) => more.Most is { } most ? $", at most {most} %" : "";

    /// <summary>How many debuffs a cure takes off.</summary>
    static string HowMany(SpellPart.Cure cure) => cure.Amount is { } debuffs ? $"{debuffs}" : "all";

    static string If(SpellCondition when) =>
        when == new SpellCondition { NoBuff = true } ? "if target had no buff"
        // One can have a Chill, but is Frozen.
        : when == new SpellCondition { Status = "frozen" } ? "if target is frozen"
        : when == new SpellCondition { Without = "frozen" } ? "if target isn't frozen"
        : when == new SpellCondition { Status = when.Status } ? $"if target has {when.Status}"
        : when == new SpellCondition { Without = when.Without } ? $"if target didn't have {when.Without}"
        : when == new SpellCondition { HpBelowPercent = when.HpBelowPercent } ? $"if target below {when.HpBelowPercent}% HP"
        : when.Races is { } races && when == new SpellCondition { Races = races } ? string.Join(", ", races)
        : when == new SpellCondition { Defeated = true } ? "if it defeats its target"
        : when == new SpellCondition { Resisted = true } ? "if a boss resists it"
        : when.AttackKinds is [var kind] && when == new SpellCondition { AttackKinds = when.AttackKinds } ? $"{kind} only"
        : when == new SpellCondition { Resting = true } ? "if it can't be held again yet"
        : "if" + Rest(when);

    static string Whom(Spell spell, string? to) => to switch
    {
        SpellPart.Target => "the target",
        SpellPart.AllEnemies => "every enemy",
        SpellPart.OtherEnemies => "every other enemy",
        SpellPart.RandomEnemy => "a random enemy",
        SpellPart.AnotherEnemy => "one other enemy at random",
        SpellPart.Self => "the caster",
        SpellPart.Ally => spell.Target == Spell.OtherAlly ? "an ally, not the caster" : "an ally or the caster",
        SpellPart.AllAllies => "every ally",
        SpellPart.OtherAllies => "every ally but the caster",
        SpellPart.MostWoundedAlly => "the most wounded ally",
        SpellPart.MostWoundedOtherAlly => "the most wounded other ally",
        SpellPart.MostAfflictedAlly => "the ally with the most debuffs",
        SpellPart.FallenAlly => "a fallen ally",
        SpellPart.AllFallenAllies => "every fallen ally",
        _ => $"\"{to}\", whom nobody here knows",
    };

    /// <summary>Whom a status is put on, by what brings it.</summary>
    static string Whom(Spell spell, SpellPart.PutStatus status, IReadOnlyList<SpellPart> beside, SpellPart[] around) => (status.To, around) switch
    {
        (SpellPart.Target or SpellPart.RandomEnemy or SpellPart.AllEnemies, []) when beside.OfType<SpellPart.Damage>().Any(hit => hit.To == status.To && hit.Strikes > 1) => "each single strike",
        (SpellPart.Target, []) when IsEachOneStruck(beside) => Whom(spell, SpellPart.AllEnemies),
        (SpellPart.Target or SpellPart.AllEnemies or SpellPart.Self or SpellPart.Ally or SpellPart.AllAllies, []) => Whom(spell, status.To),
        (SpellPart.AllAllies, [SpellPart.SpellField]) => Whom(spell, status.To),
        (SpellPart.RandomEnemy, [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.TurnStart }]) when beside.Any(one => one is SpellPart.Damage { To: SpellPart.RandomEnemy }) => "each single strike",
        (SpellPart.AllEnemies, [SpellPart.Trigger { To: SpellPart.Self, At: SpellPart.Trigger.TurnStart }]) when beside.Any(one => one is SpellPart.Damage) => Whom(spell, status.To),
        (SpellPart.Bearer, [SpellPart.Trigger { To: SpellPart.Target, At: SpellPart.Trigger.TurnStart }]) => "the target",
        (SpellPart.Bearer, [SpellPart.Hold hold, SpellPart.Trigger { To: SpellPart.Bearer, At: SpellPart.Trigger.Ends }]) => Whom(spell, hold.To),
        (SpellPart.Bearer, [SpellPart.SpellField, SpellPart.Trigger { To: SpellPart.AllEnemies, At: SpellPart.Trigger.TurnStart }]) when !beside.Any(one => one is SpellPart.Damage) => "each enemy, at its turn",
        (SpellPart.Bearer, [SpellPart.SpellField, SpellPart.Trigger { At: SpellPart.Trigger.TurnStart } each]) => Whom(spell, each.To),
        (SpellPart.Bearer, [SpellPart.SpellField, SpellPart.Trigger { To: SpellPart.AllEnemies, At: SpellPart.Trigger.Casts }]) => "an enemy that casts",
        (SpellPart.Other, [SpellPart.Trigger { At: SpellPart.Trigger.Struck }]) => "who attacks the bearer",
        (SpellPart.Other, [SpellPart.Charge]) => "whom the charged blow hits",
        (SpellPart.Other, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Hits }]) => "whom the summon hits",
        (SpellPart.Other, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Heals }]) => "whom the summon heals",
        (SpellPart.AnotherEnemy, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Hits }]) => "whom the summon strikes second",
        _ => $"\"{status.To}\"{In(around)}, whom nobody here knows",
    };

    /// <summary>Whether a spell strikes one after the other and puts the same status on each: a hit on the target, one on others, and behind each hit the status for whomever it struck.</summary>
    static bool IsEachOneStruck(IReadOnlyList<SpellPart> parts) => parts.Count > 2 && parts.Count % 2 == 0 && parts[1] is SpellPart.PutStatus first
        && Enumerable.Range(0, parts.Count / 2).All(i => parts[2 * i] is SpellPart.Damage hit && parts[2 * i + 1] is SpellPart.PutStatus status && status == first with { To = hit.To });

    /// <summary>The part that ends the one status a stun asks for, on whoever is stunned for it. Null: there is none.</summary>
    static SpellPart.EndStatuses? TurnsInto(SpellPart.Hold stun, IReadOnlyList<SpellPart> beside) => stun is { As: SpellPart.Hold.Stunned, Chance: null, When: { Status: { } from } when } && when == new SpellCondition { Status = from }
        ? beside.OfType<SpellPart.EndStatuses>().FirstOrDefault(ends => ends.To == stun.To && ends.When == when && ends.Chance is null && ends.Statuses is [var only] && only == from) : null;

    /// <summary>What a part lies in: " in spell.summon, spell.trigger (summon, falls)".</summary>
    static string In(SpellPart[] around) => around is [] ? "" : " in " + string.Join(", ", around.Select(outer => RecordShape.Of(outer.GetType()).Name + (outer is SpellPart.Trigger trigger ? $" ({trigger.To}, {trigger.At})" : "")));

    /// <summary>A creature by its id: "mana-golem-level-18". Some old ids say behind the name what it is: "fire-spirit-mage-level-8".</summary>
    static (string Name, string Level) Creature(string id) =>
        id.Split("-level-") is [var name, var level] ? (string.Join(' ', name.Split('-').Where((word, at) => at == 0 || word is not ("mage" or "beast" or "monster" or "impid")).Select(Capital)), level) : (id, "?");

    /// <summary>A status by its id: "Off-Balance".</summary>
    static string StatusName(string? id) => string.Join('-', (id ?? "").Split('-').Select(Capital));

    static string Elements(IReadOnlyList<string>? some) => some is null ? "all" : string.Join(", ", some);

    static string Capital(string word) => word.Length == 0 ? "" : char.ToUpperInvariant(word[0]) + word[1..];

    static string OfPower(double? percent) => $"{percent} % of [X]";

    static string Signed(double? percent) => $"{(percent < 0 ? "−" : "+")}{Math.Abs(percent ?? 0)} %";

    static string Turns(int? turns) => turns == 1 ? "1 turn" : $"{turns} turns";

    static string Comma(string? on) => on is null ? "" : ", " + on;
}
