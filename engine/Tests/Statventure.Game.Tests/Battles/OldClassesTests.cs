using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// What classes are made of (GM5 step A8) against the old battle in Node: every old class in the port's records
/// (<see cref="OldClasses"/>), in blows (Reference/old-game/battle-classes.json) and with its skills (battle-skills.json;
/// Tools/OldGameOracle/modules/), step by step with the draws the old game took: numbers, HP and Mana, turn meters, what lasts on
/// whom, the skills' states. Where the port mends a rule on purpose a scene is followed up to there, and counted by the reason;
/// what only lasts a turn longer (GM5-16) is taken off as the old game did, and counted too.
/// </summary>
public class OldClassesTests
{
    [Fact]
    public void ClassesWorkAsInTheOldGame() => Play("battle-classes",
        "301 scenes to their end, 9733 steps, 0 skills used, 0 actions refused, 1594 looks at the numbers, 3 effects a turn longer (GM5-16); "
        + "a blow that gets through does 1 at the least (fault 13) 4, a bonus counts for a held weapon (GM5-5) 17, a bow is a bow for what it scales with too (GM5-6) 1, healing that is too much wards, wherever it comes from (GM5-6) 1, the fallen's spikes strike (fault 20) 2, what a class finds on the fallen is GM8's 1");

    [Fact]
    public void SkillsWorkAsInTheOldGame() => Play("battle-skills",
        "228 scenes to their end, 8287 steps, 538 skills used, 2266 actions refused, 543 looks at the numbers, 89 effects a turn longer (GM5-16); "
        + "Lullaby stuns its target, not its user (GM5-6) 5, a blow that gets through does 1 at the least (fault 13) 8, a bonus counts for a held weapon (GM5-5) 26, a bow is a bow for what it scales with too (GM5-6) 2, a creature comes, whose enemy file is GM9's 6, a mark counts though its skill is over at once (GM5-6) 4, a skill doesn't miss as a spell can (GM7) 2, a skill's own stun lasts as long as it says (fault 30) 1, all its HP restored are an enemy's fifth of all, not of what is missing 1, an enemy knows of what race You are (GM5-6) 1, the fallen's spikes strike (fault 20) 3, the old game breaks off: a Standard is of no race 1, what lasts and lowers all damage taken counts (GM5-6) 12, what strengthens spells strengthens skills (GM7) 6");

    static void Play(string module, string expected)
    {
        var wrong = new List<string>();
        var mended = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var tally = new Tally();
        var beasts = OldGameReference.Load("battle-skills").Cases[0].Output.EnumerateArray().Select(OldScenes.Creature).ToList();
        foreach (var (input, output) in OldGameReference.Load(module).Cases)
        {
            if (input.TryGetProperty("class", out _))
                continue;
            var before = wrong.Count;
            var reason = Follow(input, output, beasts, wrong, tally);
            if (reason is not null)
                mended[reason] = mended.GetValueOrDefault(reason) + 1;
            else if (wrong.Count == before)
                tally.Whole++;
            if (wrong.Count > before + 3)
                wrong.RemoveRange(before + 3, wrong.Count - before - 3);
        }
        var told = $"{tally.Whole} scenes to their end, {tally.Steps} steps, {tally.Skills} skills used, {tally.Refused} actions refused, {tally.Numbers} looks at the numbers, {tally.Longer} effects a turn longer (GM5-16); "
            + string.Join(", ", mended.Select(one => $"{one.Key} {one.Value}"));
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ; {told}\n" + string.Join("\n", wrong.Take(int.Parse(Environment.GetEnvironmentVariable("SHOW") ?? "60"))));
        Assert.Equal(expected, told);
    }

    sealed class Tally
    {
        public int Whole, Steps, Skills, Refused, Numbers, Longer;
    }

    // Plays a scene beside the old game's record; gives why the port parts from it on purpose, if it does.
    static string? Follow(JsonElement input, JsonElement output, IReadOnlyList<Creature> beasts, List<string> wrong, Tally tally)
    {
        var name = input.GetProperty("name").GetString()!;
        var draws = new Queue<double>();
        var ranDry = false;
        double Draw()
        {
            if (draws.Count > 0)
                return draws.Dequeue();
            ranDry = true;
            return 0.999;
        }

        void Expect(JsonElement state)
        {
            draws.Clear();
            foreach (var draw in OldTurnsTests.Numbers(state.GetProperty("draws")))
                draws.Enqueue(draw);
        }

        var start = output.GetProperty("start");
        Expect(start);
        var old = new Dictionary<string, Dictionary<string, JsonElement>>();
        OldTurnsTests.Merge(old, start.GetProperty("fighters"));
        var (battle, happened) = OldScenes.Start(input, Draw, OldScenes.RulesWith(input, beasts));
        // How many HP a hero with classes has outside a battle is its sheet's to say (GM8).
        foreach (var hero in battle.Fighters.Where(fighter => fighter.IsHero))
            hero.Sheet = hero.Sheet with { Hp = (int)old[hero.Id]["hp"].GetDouble(), Mana = old[hero.Id].TryGetValue("mana", out var mana) ? (int)mana.GetDouble() : 0 };
        string? fallen = null;
        var earlier = battle.Copy();
        // What a turn's start took for a skill: damage taken here, and not in the old game (as a burn's).
        var burned = new Dictionary<string, double>();
        var (actions, step) = (input.GetProperty("actions"), -1);
        var differ = new List<string>();
        var log = Log(start);
        if (draws.Count > 0 || ranDry)
            differ.Add($"{draws.Count} draws left as it began, ran dry {ranDry}");
        if (!Same(start))
            return Told();
        foreach (var state in output.GetProperty("steps").EnumerateArray())
        {
            var action = actions[++step];
            if (state.TryGetProperty("broke", out _))
                return "the old game breaks off: a Standard is of no race";
            string? Text(string field) => action.TryGetProperty(field, out var value) ? value.GetString() : null;
            var what = Text("do")!;
            earlier = battle.Copy();
            if (what == "values")
            {
                var one = battle.Find(Text("target")!)!;
                FighterValuesTests.Compare($"{name} {step}", battle, one, state.GetProperty("numbers"), differ);
                if (differ.Count > 0 && differ.All(line => line.Contains(" weapon power: ")) && one.Classes.Kit.Passives.Any(passive => passive.Effects.Any(standing => standing.Effect is WeaponScaling { WeaponType: WeaponFit.Bow })))
                    return "a bow is a bow for what it scales with too (GM5-6)";
                if (differ.Count > 0)
                    return Told();
                tally.Numbers++;
                continue;
            }
            log = Log(state);
            var done = state.GetProperty("ok").GetBoolean();
            // The old scenes go on in the turn of one who fell in it, until they end it.
            if (fallen is not null)
            {
                OldTurnsTests.Merge(old, state.GetProperty("fighters"));
                if (what != "end" && done)
                    return "the fallen strikes on (fault 7)";
                if (what == "end")
                {
                    fallen = null;
                    if (!Same(state))
                        return Told();
                }
                continue;
            }
            Expect(state);
            ranDry = false;
            while (battle.Waiting is not null)
                battle.Answer(false);
            var actor = battle.Current!;
            var others = battle.Fighters.Where(other => other.Alive && other.Side == actor.Side && other != actor).ToList();
            Fighter? At(string field, List<Fighter> among) => action.TryGetProperty(field, out var at) && among.Count > 0 ? among[at.GetInt32() % among.Count] : null;
            var used = state.TryGetProperty("used", out var chosen) ? chosen.GetString() : Text("key");
            var skill = what == "skill" && used is not null ? actor.Classes.Kit.Skill(used) : null;
            var target = Text("target") is { } id ? battle.Find(id) : skill?.Target == ClassSkill.Ally || !action.TryGetProperty("pick", out _) ? At("friend", others) : At("pick", [.. battle.OpponentsOf(actor)]);
            var option = Text("option") ?? (action.TryGetProperty("any", out _) ? "attack" : null);
            var why = what switch
            {
                "attack" => target is null ? Refusal.NoTarget : battle.WhyNotAttack(target),
                "skill" => battle.WhyNotUseSkill(used ?? "", target, option),
                "item" => battle.WhyNotUse(used!, target),
                "guard" => battle.WhyNotGuard,
                "evade" => battle.WhyNotEvade,
                "meditate" => battle.WhyNotMeditate,
                _ => null,
            };
            if (done == why is not null)
            {
                differ.Add($"{actor.Id}'s {what} {used} {(done ? "was done" : "was refused")}, port {why}");
                return Told();
            }
            if (!done)
            {
                tally.Refused++;
                continue;
            }
            try
            {
                happened = what switch
                {
                    "attack" => battle.Attack(target!),
                    "skill" => battle.UseSkill(used!, target, option),
                    "item" => battle.Use(used!, target),
                    "guard" => battle.Guard(),
                    "evade" => battle.Evade(),
                    "meditate" => battle.Meditate(),
                    _ => battle.EndTurn(),
                };
            }
            catch (InvalidOperationException error)
            {
                differ.Add($"{what} {used}: {error.Message}");
                return Told();
            }
            foreach (var burn in happened.OfType<HpLost>().Where(lost => lost.By is null && battle.Find(lost.Fighter)!.Classes.Kit.Skill(lost.Cause.Id)?.Effects.Any(standing => standing.Effect is TurnStartMaxHpLossPercent) == true))
                burned[burn.Fighter] = burned.GetValueOrDefault(burn.Fighter) + burn.Amount;
            tally.Steps++;
            if (what == "skill")
                tally.Skills++;
            OldTurnsTests.Merge(old, state.GetProperty("fighters"));
            if (what != "end" && !actor.Alive && battle.Outcome is null)
            {
                fallen = actor.Id;
                continue;
            }
            if (!Same(state))
                return Told();
            if (state.TryGetProperty("result", out _))
                return null;
        }
        return null;

        static List<string> Log(JsonElement state) => [.. state.GetProperty("log").EnumerateArray().Select(line => line.GetString()!)];

        string? Told()
        {
            if (Reason(step < 0, earlier, battle, old, happened, log, differ) is { } reason)
                return reason;
            if (Environment.GetEnvironmentVariable("DEBUG_SCENE") == name)
                foreach (var one in earlier.Fighters.Where(one => one.Id is "enemy-1"))
                    wrong.Add($"{one.Id}: {earlier.ValuesOf(one)} {earlier.NumbersOf(one, earlier.LoadoutOf(one).Primary)} " + string.Join(", ", one.Effects.Select(effect => effect.ToString())) + $" | meter {one.Meter}, damage {one.DamageSum} | {string.Join(" / ", happened)}");
            wrong.AddRange(differ.Select(one => $"{name} {step}: {one}   [{string.Join(" / ", log)}]"));
            return null;
        }

        bool Same(JsonElement state)
        {
            var over = state.TryGetProperty("result", out _);
            if (ranDry)
                differ.Add("the old game took fewer draws");
            if (draws.Count > 0 && !over)
                differ.Add($"{draws.Count} draws left");
            Differences(battle, old, burned, over, differ, tally);
            if (over != battle.Outcome is not null)
                differ.Add($"over {over}, port {battle.Outcome}");
            if (!over && (state.GetProperty("current").GetString(), OldGameReference.Number(state.GetProperty("ap"))) is var turn && turn != (battle.Current?.Id, battle.ActionPoints))
                differ.Add($"turn {turn}, port {(battle.Current?.Id, battle.ActionPoints)}");
            return differ.Count == 0;
        }
    }

    // Why the port parts from an old scene here, each by what only that can be; none: it shouldn't.
    static string? Reason(bool begins, Battle earlier, Battle battle, Dictionary<string, Dictionary<string, JsonElement>> old, IReadOnlyList<BattleEvent> happened, List<string> log, List<string> differ)
    {
        bool After(string fall, Func<string, string, bool> line) =>
            log.Index().Where(one => one.Item.EndsWith(fall)).Any(one => log.Skip(one.Index + 1).Any(later => line(one.Item[..^fall.Length], later)));
        if (log.Any(line => line.Contains(" summons Undead Thrall") || line.Contains(" summons Steelguard Golem")))
            return "a creature comes, whose enemy file is GM9's";
        if (After(" falls.", (who, line) => line.Contains($" damage from {who}'s ")))
            return "the fallen's spikes strike (fault 20)";
        // The old game drew for each it struck whether it missed.
        if (happened.OfType<SkillUsed>().FirstOrDefault() is { } use && earlier.Find(use.Fighter) is { } sweeper
            && sweeper.Classes.Kit.Skill(use.Skill.Id)!.Triggers.SelectMany(trigger => trigger.Effects).Any(applied => applied is { Effect: SkillDamage, Recipient: AppliedEffect.AllEnemies }))
        {
            differ = [.. differ.Where(line => line != $"{earlier.OpponentsOf(sweeper).Count()} draws left")];
            if (differ.Count == 0)
                return "a skill doesn't miss as a spell can (GM7)";
        }
        if (log.Any(line => line.EndsWith(" is stunned by Lullaby.")))
            return "Lullaby stuns its target, not its user (GM5-6)";
        if (begins && battle.Fighters.Any(one => one.Side == BattleSide.Enemies && one.Classes.Kit.Passives.SelectMany(passive => passive.Effects).Any(standing =>
            standing.While is { EnemyRaces: { Count: > 0 } races } && races.Contains(battle.Find("player")!.Sheet.Race) != races.Contains(one.Sheet.Race))))
            return "an enemy knows of what race You are (GM5-6)";
        if (happened.OfType<SkillUsed>().Any(used => battle.Find(used.Fighter)! is { Side: BattleSide.Enemies } user && user.Classes.Kit.Skill(used.Skill.Id)!.Triggers.SelectMany(trigger => trigger.Effects).Any(applied => applied.Effect is Heal { MaxPercent: 100 })))
            return "all its HP restored are an enemy's fifth of all, not of what is missing";
        if (happened.OfType<SkillEnded>().Any(ended => battle.Find(ended.Fighter) is { } user && user.Bears<BattleEffect.Stun>() && differ.All(line => line.StartsWith($"{user.Id}'s effects") || line.StartsWith("turn")))
            || happened.OfType<EffectEnded>().Any(ended => ended.Effect is { Effect: BattleEffect.Stun, By: { } by } && by == ended.Fighter))
            return "a skill's own stun lasts as long as it says (fault 30)";
        if (differ.All(line => line.Contains("'s barrier ")) && happened.OfType<BarrierRaised>().Any())
            return "healing that is too much wards, wherever it comes from (GM5-6)";
        if (log.Any(line => line.EndsWith(" falls.")) && battle.Fighters.Any(one => one.Classes.Kit.Levels.GetValueOrDefault("scavenger") >= 3) && differ.All(line => line.EndsWith(" draws left")))
            return "what a class finds on the fallen is GM8's";
        // A mark's and a held weapon's Accuracy decide whether a strike lands.
        if (happened.OfType<AttackBegan>().FirstOrDefault() is { } attack && (earlier.Find(attack.Fighter)!, earlier.Find(attack.Target)!) is var (striker, foe) && differ.Any(line => line.Contains("draws")))
        {
            if (foe.Effects.Any(timed => timed.By == striker.Id && timed.Effect is BattleEffect.Mark { MoreAccuracy: > 0, Skill: { } skill } && striker.Classes.Kit.Skill(skill) is { Runs: false }))
                return "a mark counts though its skill is over at once (GM5-6)";
            if (earlier.LoadoutOf(striker).Primary is { Unarmed: false } held && OnSheet(earlier, striker, held) != earlier.NumbersOf(striker, held))
                return "a bonus counts for a held weapon (GM5-5)";
        }
        // The rest is about how much a hit did, and nothing else may differ.
        if (!differ.All(line => line.Contains("'s HP ") || line.Contains("'s damage taken ")))
            return null;
        // What was struck: how much of the port's damage the old game would have come to, and why.
        string? reason = null;
        var shares = new Dictionary<(string, string), double>();
        foreach (var struck in happened.OfType<HpLost>().Where(lost => lost.By is not null && lost.By != lost.Fighter).GroupBy(lost => (lost.Fighter, By: lost.By!)))
        {
            var (target, attacker) = (earlier.Find(struck.Key.Fighter), earlier.Find(struck.Key.By));
            if (target is null || attacker is null)
                continue;
            var (ours, theirs) = (battle.Find(target.Id)!.DamageSum - target.DamageSum, (old[target.Id].TryGetValue("damageTaken", out var taken) ? OldGameReference.Number(taken) : 0) - target.DamageSum);
            if (ours == theirs)
                continue;
            if (theirs < ours && ours - theirs <= struck.Count() && log.Any(line => line.EndsWith(": 0 damage.")))
                reason ??= "a blow that gets through does 1 at the least (fault 13)";
            // Spikes give back a share of what the blow did.
            else if (shares.TryGetValue((attacker.Id, target.Id), out var blow) && struck.All(lost => lost.Cause.Kind != CauseKind.Class) && Math.Abs(ours * blow - theirs) <= 1)
                continue;
            else if (OldShare(earlier, attacker, target, old[target.Id], struck.First()) is (var share, { } why) && Math.Abs(ours * share - theirs) <= 1 + 0.02 * theirs)
                (reason, shares[(target.Id, attacker.Id)]) = (reason ?? why, theirs / ours);
            else
                return null;
        }
        return reason;
    }

    // What the old game's rules make of a hit of the port's, as a factor, and the rule that differs (the first of several).
    static (double Share, string? Why) OldShare(Battle battle, Fighter attacker, Fighter target, Dictionary<string, JsonElement> old, HpLost lost)
    {
        var (share, why) = (1.0, (string?)null);
        void Differs(double factor, string because)
        {
            if (factor != 1)
                (share, why) = (share * factor, why ?? because);
        }
        if (attacker.Classes.Kit.Skill(lost.Cause.Id) is not null)
            Differs(1 + OldClasses.SpellDamagePercent(attacker.Classes.Kit, lost.Element ?? "") / 100, "what strengthens spells strengthens skills (GM7)");
        foreach (var timed in target.Effects)
            if (timed.Effect is BattleEffect.Mark { Shared: false } mark && attacker.Classes.Kit.Skill(mark.Skill!) is { Runs: false })
                Differs(1 / (1 + mark.MoreDamage / 100), "a mark counts though its skill is over at once (GM5-6)");
        // The old game read what lasts on somebody and changes all damage taken nowhere.
        if (old.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array
            && effects.EnumerateArray().Where(effect => effect.GetProperty("type").GetString() == "incoming-damage-percent").Sum(effect => effect.GetProperty("amount").GetDouble()) is not 0 and var less)
            Differs(1 / (1 + less / 100), "what lasts and lowers all damage taken counts (GM5-6)");
        if (battle.LoadoutOf(attacker).Primary is { Unarmed: false } weapon)
            Differs(OnSheet(battle, attacker, weapon).Power / battle.NumbersOf(attacker, weapon).Power, "a bonus counts for a held weapon (GM5-5)");
        return (share, why);
    }

    // A held weapon's numbers as the old game had them: from the sheet's attributes, without what auras make of them.
    static WeaponNumbers OnSheet(Battle battle, Fighter fighter, Weapon weapon) =>
        battle.NumbersOf(fighter, weapon, battle.ValuesOf(fighter) with { Attributes = ActorRules.CurrentAttributes(fighter.Sheet, battle.ContextOf(fighter)) });

    static void Differences(Battle battle, Dictionary<string, Dictionary<string, JsonElement>> old, Dictionary<string, double> burned, bool over, List<string> differ, Tally tally)
    {
        foreach (var (id, fields) in old)
        {
            if (battle.Find(id.Replace("standard-", "summon-")) is not { } fighter)
            {
                differ.Add($"{id} isn't there");
                continue;
            }
            double Old(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
            void Same<T>(string what, T theirs, T ours)
            {
                if (!Equals(theirs, ours))
                    differ.Add($"{id}'s {what} {theirs}, port {ours}");
            }
            // As it ends the old game cuts a hero to its sheet's own maxima, which are GM8's.
            if (!over || !fighter.IsHero)
            {
                Same("HP", Old("hp"), fighter.Sheet.Hp);
                Same("Mana", Old("mana"), fighter.Sheet.Mana);
            }
            Same("turns", Old("turns"), (double)fighter.Turns);
            Same("lost turn", Old("lastStunnedTurn"), (double)fighter.LastLostTurn);
            Same("damage taken", Old("damageTaken"), fighter.DamageSum - burned.GetValueOrDefault(id));
            Same("hits without a critical one", Old("critMisses"), (double)fighter.Tally.HitsWithoutCrit);
            // A scene's hero without a class may carry some all the same.
            if (!ReferenceEquals(fighter.Classes.Kit, ClassKit.None))
                Same("Blood Supplies", Old("bloodSupplies"), (double)fighter.Classes.BloodSupplies);
            Same("maximum HP", fields.TryGetValue("resourceMax", out var most) ? most.GetProperty("hp").GetDouble() : 0, fighter.MaxHp);
            if (over || !fighter.Alive)
                continue;
            Same("meter", Old("counter"), fighter.Meter);
            Same("Ki", Old("ki"), fighter.Classes.Ki);
            Same("barrier", Old("barrierHp"), fighter.BarrierTotal);
            Skills(fighter, fields, Same);
            // The Hero's skill protects its side by one effect on the Hero in the old game, by one on each of them here.
            var saved = fighter.Alive && old.Any(other => battle.Find(other.Key) is { } hero && hero.Side == fighter.Side && hero.Alive && other.Value.TryGetValue("effects", out var lasting) && lasting.ValueKind == JsonValueKind.Array
                && lasting.EnumerateArray().Any(effect => effect.GetProperty("type").GetString() == "team-incoming-damage-percent"));
            Effects(fighter, fields, saved, differ, tally);
        }
        foreach (var fighter in battle.Fighters.Where(fighter => !old.ContainsKey(fighter.Id) && !old.ContainsKey(fighter.Id.Replace("summon-", "standard-"))))
            differ.Add($"{fighter.Id} came");
    }

    // A skill's state in the old form: whether it runs, for how many attacks, how often it was used, whether it rests.
    static void Skills(Fighter fighter, Dictionary<string, JsonElement> fields, Action<string, string, string> same)
    {
        foreach (var skill in fighter.Classes.Kit.Skills)
        {
            var state = fighter.Classes.Of(skill.Id);
            var (active, attacks, uses, rests) = (false, 0, 0, false);
            if (fields.TryGetValue("skills", out var skills) && skills.ValueKind == JsonValueKind.Object && skills.TryGetProperty(skill.Id, out var one))
                (active, attacks, uses, rests) = (one[0].GetBoolean(), one[1].ValueKind == JsonValueKind.Number ? one[1].GetInt32() : 0, one[2].GetInt32(), one[3].GetBoolean());
            var ends = active && skill.Turns > 0 && fields.TryGetValue("skillExpiry", out var expiry) && expiry.TryGetProperty(skill.Id, out var end) ? end.GetInt32() : (int?)null;
            // A mark's skill runs on in the old game, though nothing is left of it to do.
            same(skill.Id, $"runs {active && skill.Runs} to {(skill.Runs ? ends : null)} for {(active && skill.Attacks > 0 ? attacks : 0)}, used {(skill.UsesPerBattle > 0 ? uses : 0)}, rests {rests && skill.RestDays > 0}",
                $"runs {state.Running} to {state.Ends} for {state.AttacksLeft ?? 0}, used {(skill.UsesPerBattle > 0 ? state.Uses : 0)}, rests {fighter.Classes.Resting.Contains(skill.Id)}");
        }
    }

    // What lasts on a fighter. What somebody else put on it ends a turn later here (GM5-16): as the old game's has ended, so does it.
    static void Effects(Fighter fighter, Dictionary<string, JsonElement> fields, bool saved, List<string> differ, Tally tally)
    {
        var theirs = (fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array ? effects.EnumerateArray() : [])
            .Where(effect => !(effect.TryGetProperty("key", out var key) && key.GetString()!.EndsWith(":turn-loss")) && effect.GetProperty("type").GetString() is var type && type != "team-incoming-damage-percent" && type != "target-priority-flat")
            .Select(effect => (What: Named(effect.TryGetProperty("name", out var name) ? name.GetString()! : "", OldScenes.Effect(effect)), Ends: effect.GetProperty("expiresTurn").GetDouble() is < 1e9 and var end ? (int?)end : null)).ToList();
        if (fields.TryGetValue("predictions", out var told) && told.ValueKind == JsonValueKind.Array)
            theirs.AddRange(told.EnumerateArray().Select(one => ($"Foretell {one.GetProperty("guess")}", (int?)null)));
        if (saved)
            theirs.Add(("World Saver Taken  -35 for ", null));
        var left = new List<TimedEffect>();
        foreach (var timed in fighter.Effects)
        {
            var what = timed.Effect is BattleEffect.Foretold foretold ? $"Foretell {foretold.Action}" : Named(timed.Name, timed.Effect);
            var at = theirs.FindIndex(one => one.What == what && one.Ends == timed.Ends);
            if (at < 0)
                at = theirs.FindIndex(one => one.What == what && (one.Ends + 1 == timed.Ends && LastsLonger(timed, fighter) || one.Ends is null && timed.Name == "World Saver"));
            if (at >= 0)
                theirs.RemoveAt(at);
            else
                left.Add(timed);
        }
        if (theirs.Count == 0 && left.Count > 0 && left.All(timed => timed.Name == "World Saver" || timed.Ends == fighter.Turns + 1 && LastsLonger(timed, fighter)))
        {
            fighter.Effects = [.. fighter.Effects.Where(timed => !left.Contains(timed))];
            tally.Longer += left.Count;
        }
        else if (theirs.Count > 0 || left.Count > 0)
            differ.Add($"{fighter.Id}'s effects {string.Join(", ", theirs)}, port {string.Join(", ", left.Select(timed => $"{timed.Name} {Told(timed.Effect)} @{timed.Ends} by {timed.By}"))}");
    }

    // What is put on somebody in another's turn has all its own turns to go; what a foretelling gives comes in the one's turn it was told of.
    static bool LastsLonger(TimedEffect timed, Fighter bearer) => timed.By != bearer.Id || timed.Key == "foretelling";

    // The old game called hits' poison Poisoned, a stun Stunned and what a Diviner's upgrade adds after the upgrade; the port calls each after what it comes from.
    static string Named(string name, BattleEffect effect) => effect switch
    {
        BattleEffect.Poison poison => $"Poison {poison.Amount} {poison.PercentMaxHp}",
        BattleEffect.Stun => "Stun",
        BattleEffect.DamageTakenPercent taken => $"Foretell Taken  {taken.Amount} for ",
        _ => $"{(name == "Perfect Foresight" ? "Foretell" : name)} {Told(effect)}",
    };

    static string Told(BattleEffect effect) => effect switch
    {
        BattleEffect.ResistancePercent ward => $"Resistance {string.Join("+", ward.Elements)} {ward.Amount}",
        BattleEffect.Held { Effect: IncomingAttackDamagePercent taken } held => $"Taken {string.Join("+", taken.AttackKinds)} {taken.Amount} for {held.Hits}",
        _ => effect.ToString(),
    };
}
