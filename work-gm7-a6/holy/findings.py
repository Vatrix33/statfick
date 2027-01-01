p='/tmp/claude-0/s/554588943032/scratchpad/wt/gm7b/engine/Tests/Statventure.Game.Tests/Magic/SpellFindings.cs'
s=open(p).read()
def sub(old,new,n=1):
    global s
    assert s.count(old)==n,(s.count(old),old)
    s=s.replace(old,new)
# A field that strikes some races only.
sub('''yield return Said("field", [OfPower(hit.Percent), Turns(field.Turns), "start of each of their turns", "damage", spell.Element, "on " + Whom(spell, each.To)], "to", "percent");''',
'''yield return Said("field", [OfPower(hit.Percent), Turns(field.Turns), "start of each of their turns", "damage", spell.Element, hit.When is { } those ? If(those) : null, "on " + Whom(spell, each.To)], "to", "when", "percent");''')
# What holds as long as a barrier does.
sub('''            case (SpellPart.PutStatus status, _):
''','''            case (SpellPart.PutStatus { To: SpellPart.Bearer, MaxHpPercent: { } each } held, [SpellPart.Barrier]):
                yield return Said("while-barrier", [held.Status, $"{each} % of max. HP"], "to", "status", "maxHpPercent");
                break;
            case (SpellPart.PutStatus status, _):
''')
sub('''status.Stacks is { } stacks ? $"{stacks} stacks" : null, status.Turns is { } turns ? $"{turns} t" : null,
                    status.SharePercent is { } share ? $"{share} %" : null, status.Percent is { } ofPower ? OfPower(ofPower) : null, status.When is { } has ? If(has) : null,
''','''status.Stacks is { } stacks ? $"{stacks} stacks" : null,
                    (status.Turns ?? (around is [SpellPart.SpellField field] ? field.Turns : null)) is { } turns ? $"{turns} t" : null, status.SharePercent is { } share ? $"{share} %{OfWhat(status, beside, around)}" : null,
                    status.Percent is { } ofPower ? OfPower(ofPower) : null, status.MaxHpPercent is { } ofMost ? $"{ofMost} % of max. HP" : null, status.More is [{ When.Races: { } hated } hotter] ? ShareOn(hotter, hated) : null,
                    status.When is { } has ? If(has) : null,
''')
sub('''                        [SpellPart.SpellField, SpellPart.Trigger { At: SpellPart.Trigger.TurnStart }] => "as field",
''','''                        [SpellPart.SpellField] or [SpellPart.SpellField, SpellPart.Trigger { At: SpellPart.Trigger.TurnStart }] => "as field",
''')
sub('''"turns", "sharePercent", "percent", "bossResistsPercent", "while", status.Ignores is [SpellPart.Immunity] ? "ignores" : "");
''','''"turns", "sharePercent", "percent", "maxHpPercent", status.More is [{ When.Races: not null }] ? "more" : "", "bossResistsPercent", "while", status.Ignores is [SpellPart.Immunity] ? "ignores" : "");
''')
# A stun of some races only.
sub('''yield return Said("stun", [stun.Chance is { } stuns ? $"{stuns} %" : "always", Turns(stun.Turns), around is [] ?''','''yield return Said("stun", [stun.Chance is { } stuns ? $"{stuns} %" : "always", Turns(stun.Turns), stun.When?.Races is not null ? If(stun.When) : null, around is [] ?''')
sub('''"to", "as", "chance", "turns", stun.Weakening is true ? "weakening" : "");''','''"to", "as", "chance", "turns", stun.When?.Races is not null ? "when" : "", stun.Weakening is true ? "weakening" : "");''')
# Healing.
sub('''yield return Said("heal", [heal.Percent is { } healed ? OfPower(healed) : null, heal.MaxHpPercent is { } ofAll ? $"{ofAll} % of max. HP" : null, lives, on], "to", "percent", "maxHpPercent", "more");
''','''yield return Said("heal",
                [
                    heal.Percent is { } healed ? OfPower(healed) : null, heal.Amount is { } points ? $"+{points} HP" : null, heal.MaxHpPercent is { } ofAll ? $"{ofAll} % of max. HP" : null,
                    heal.DamagePercent is { } regained ? $"{regained} % of the damage" : null, heal.Shared is true ? "split" : null, lives, on,
                ], "to", "percent", "amount", "maxHpPercent", "damagePercent", heal.Shared is true ? "shared" : "", "more");
''')
sub('''            case (SpellPart.Heal { To: SpellPart.Bearer } heal, [SpellPart.Hold hold,''','''            case (SpellPart.Heal { To: SpellPart.Bearer } heal, [SpellPart.Trigger { At: SpellPart.Trigger.Hurt } hurt]):
                yield return Said("heal-when-hurt", [OfPower(heal.Percent), hurt.Uses == 1 ? "once" : $"{hurt.Uses} times", Turns(hurt.Turns), "on " + Whom(spell, hurt.To)], "to", "percent");
                break;
            case (SpellPart.Heal { To: SpellPart.Bearer } heal, [SpellPart.Hold hold,''')
# Guards.
sub('''            case (SpellPart.DebuffGuard next, []):
''','''            case (SpellPart.HitGuard great, []):
                yield return Said("next-big-hit-nothing", [$"over {great.OverMaxHpPercent} % of max. HP", "once", Turns(great.Turns), on], "to", "turns", "overMaxHpPercent");
                break;
            case (SpellPart.DeathGuard saves, []):
                yield return Said("saved-at-1-hp", ["once", Turns(saves.Turns), saves.Percent is { } then ? $"healed for {then} %, of [X]" : null, on], "to", "turns", "percent");
                break;
            case (SpellPart.DebuffGuard next, []):
''')
# A cure that looks for some first, and then for the newest.
sub('''yield return Said("end-debuffs", [HowMany(cure), cure.Newest is { } newest ? newest ? "newest" : "not the newest" : null, cure.First is { } before ? $"{string.Join(", ", before)} first" : null,
''','''yield return Said("end-debuffs", [HowMany(cure), (cure.First, cure.Newest) switch
                    {
                        ({ } before, true) => $"{string.Join(" or ", before)} first, else the newest",
                        ({ } before, _) => $"{string.Join(", ", before)} first{(cure.Newest is null ? "" : ", not the newest")}",
                        (null, { } newest) => newest ? "newest" : "not the newest",
                        _ => null,
                    },
''')
# A charged blow's more.
sub('''charge.WeaponType is { } weapon ? $"only {weapon}" : null, on], "to", "percent", "attacks", "turns", "weaponType", "then");
''','''charge.WeaponType is { } weapon ? $"only {weapon}" : null, on], "to", "percent", "attacks", "turns", "weaponType", "more", "then");
                foreach (var more in charge.More ?? [])
                    yield return new("damage-more", More(spell, more) + ", on weapon-charge");
''')
# A trigger that heals who is hurt; a field with more in it than one that strikes.
sub('''                var answers = trigger is { At''','''                // How often it heals, for how long and whom, the healing says.
                if (trigger.At == SpellPart.Trigger.Hurt && around is [] && trigger.Then.Any(one => one is SpellPart.Heal))
                    told = ["turns", "uses"];
                var answers = trigger is { At''')
sub('''                var burns = field.While is [SpellPart.Trigger { At: SpellPart.Trigger.TurnStart or SpellPart.Trigger.Casts } begins] && begins.Then.Any(one => one is SpellPart.Damage);
''','''                var burns = field.While.OfType<SpellPart.Trigger>().Any(begins => begins.At is SpellPart.Trigger.TurnStart or SpellPart.Trigger.Casts && begins.Then.Any(one => one is SpellPart.Damage));
''')
# What lasts.
sub('''            case (SpellPowerPercent power, [SpellPart.Summon]):
''','''            case (HealingGivenPercent heals, [SpellPart.Summon]):
                return new("while-summon-stands", $"healing-given, {Signed(heals.Amount)}{Comma(on)}{Rest(part.Effect, "amount")}{Rest(part, "to", "effect")}");
            case (SpellPowerPercent power, [SpellPart.Summon]):
''')
sub('''$"{Signed(blows.Amount)}, {blows.Hits} times, {turns}{Comma(on)}{And("amount", "attackKinds", "hits")}");
''','''$"{Signed(blows.Amount)}, {blows.Hits} times{(part.Turns is null ? "" : $", {turns}")}{Comma(on)}{And("amount", "attackKinds", "hits")}");
            case (IncomingRaceDamagePercent races, []):
                return new("race-damage-taken", $"{Signed(races.Amount)}, {string.Join(", ", races.RaceIds)}, {turns}{Comma(on)}{And("amount", "raceIds")}");
            case (DamageDealtPercent { AgainstCaster: true } dealt, []):
                return new("damage-dealt", $"{Signed(dealt.Amount)}, {turns}, against the caster{Comma(on)}{And("amount", "againstCaster")}");
            case (DamageDealtPercent { AgainstCaster: false, Hits: 1 } dealt, []) when part.Turns is null:
                return new("damage-dealt", $"{Signed(dealt.Amount)}, once, its next attack or spell against your side{Comma(on)}{And("amount", "hits")}");
''')
sub('''            case (FleeDisabled, []):
''','''            case (HealingDisabled, []):
                return new("no-healing", $"{turns}{Comma(on)}{And()}");
            case (DebuffImmune, []):
                return new("debuff-immune", $"{turns}{Comma(on)}{And()}");
            case (Undying, []):
                return new("hp-not-below-1", $"{turns}{Comma(on)}{And()}");
            case (FleeDisabled, []):
''')
# Some races.
sub('''        null => Signed(more.Percent) + (more.When''','''        null when more.When is { Races: not null } some => $"{If(some)}, {Signed(more.Percent)}{Rest(more, "percent", "when")}",
        null => Signed(more.Percent) + (more.When''')
sub('''        : when == new SpellCondition { Defeated = true } ?''','''        : when.Races is { } races && when == new SpellCondition { Races = races } ? string.Join(", ", races)
        : when == new SpellCondition { Defeated = true } ?''')
sub('''    static string AtMost(SpellMore more) =>''','''    /// <summary>What some races take of a status each turn: "twice the share on Devils, Demons and Undead".</summary>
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

    static string AtMost(SpellMore more) =>''')
# Whom.
sub('''        SpellPart.MostWoundedOtherAlly => "the most wounded other ally",
''','''        SpellPart.MostWoundedAlly => "the most wounded ally",
        SpellPart.MostWoundedOtherAlly => "the most wounded other ally",
''')
sub('''        SpellPart.FallenAlly => "a fallen ally",
''','''        SpellPart.FallenAlly => "a fallen ally",
        SpellPart.AllFallenAllies => "every fallen ally",
''')
sub('''        (SpellPart.Target or SpellPart.AllEnemies, []) => Whom(spell, status.To),
''','''        (SpellPart.Target or SpellPart.AllEnemies or SpellPart.Self or SpellPart.Ally or SpellPart.AllAllies, []) => Whom(spell, status.To),
        (SpellPart.AllAllies, [SpellPart.SpellField]) => Whom(spell, status.To),
''')
sub('''        (SpellPart.AnotherEnemy, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Hits }]) =>''','''        (SpellPart.Other, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Heals }]) => "whom the summon heals",
        (SpellPart.AnotherEnemy, [SpellPart.Summon, SpellPart.Trigger { To: SpellPart.Summoned, At: SpellPart.Trigger.Hits }]) =>''')
open(p,'w').write(s)
