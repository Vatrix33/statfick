using System.Text.Json;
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
    public void ClassesWorkAsInTheOldGame() => Play("battle-classes", "");

    [Fact]
    public void SkillsWorkAsInTheOldGame() => Play("battle-skills", "");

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
        var (battle, _) = OldScenes.Start(input, Draw, OldScenes.RulesWith(input, beasts));
        // How many HP a hero with classes has outside a battle is its sheet's to say (GM8).
        foreach (var hero in battle.Fighters.Where(fighter => fighter.IsHero))
            hero.Sheet = hero.Sheet with { Hp = (int)old[hero.Id]["hp"].GetDouble(), Mana = old[hero.Id].TryGetValue("mana", out var mana) ? (int)mana.GetDouble() : 0 };
        string? fallen = null;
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
            if (what == "values")
            {
                FighterValuesTests.Compare($"{name} {step}", battle, battle.Find(Text("target")!)!, state.GetProperty("numbers"), differ);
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
            IReadOnlyList<BattleEvent> happened;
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
            if (Reason(battle, log, differ) is { } reason)
                return reason;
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
            Differences(battle, old, over, differ, tally);
            if (over != battle.Outcome is not null)
                differ.Add($"over {over}, port {battle.Outcome}");
            if (!over && (state.GetProperty("current").GetString(), OldGameReference.Number(state.GetProperty("ap"))) is var turn && turn != (battle.Current?.Id, battle.ActionPoints))
                differ.Add($"turn {turn}, port {(battle.Current?.Id, battle.ActionPoints)}");
            return differ.Count == 0;
        }
    }

    // Why the port parts from an old scene here; none: it shouldn't.
    static string? Reason(Battle battle, List<string> log, List<string> differ)
    {
        return null;
    }

    static void Differences(Battle battle, Dictionary<string, Dictionary<string, JsonElement>> old, bool over, List<string> differ, Tally tally)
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
            Same("damage taken", Old("damageTaken"), fighter.DamageSum);
            Same("hits without a critical one", Old("critMisses"), (double)fighter.Tally.HitsWithoutCrit);
            Same("Blood Supplies", Old("bloodSupplies"), (double)fighter.Classes.BloodSupplies);
            Same("maximum HP", fields.TryGetValue("resourceMax", out var most) ? most.GetProperty("hp").GetDouble() : 0, fighter.MaxHp);
            if (over)
                continue;
            Same("meter", Old("counter"), fighter.Meter);
            Same("Ki", Old("ki"), fighter.Classes.Ki);
            Same("barrier", Old("barrierHp"), fighter.BarrierTotal);
            Skills(fighter, fields, Same);
            Effects(fighter, fields, differ, tally);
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
    static void Effects(Fighter fighter, Dictionary<string, JsonElement> fields, List<string> differ, Tally tally)
    {
        var theirs = (fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array ? effects.EnumerateArray() : [])
            .Where(effect => !effect.GetProperty("key").GetString()!.EndsWith(":turn-loss"))
            .Select(effect => (What: $"{effect.GetProperty("name")} {Told(OldScenes.Effect(effect))}", Ends: effect.GetProperty("expiresTurn").GetDouble() is < 1e9 and var end ? (int?)end : null)).ToList();
        if (fields.TryGetValue("predictions", out var told) && told.ValueKind == JsonValueKind.Array)
            theirs.AddRange(told.EnumerateArray().Select(one => ($"Foretell {one.GetProperty("guess")}", (int?)null)));
        var left = new List<TimedEffect>();
        foreach (var timed in fighter.Effects)
        {
            var what = timed.Effect is BattleEffect.Foretold foretold ? $"Foretell {foretold.Action}" : $"{timed.Name} {Told(timed.Effect)}";
            var at = theirs.FindIndex(one => one.What == what && one.Ends == timed.Ends);
            if (at < 0)
                at = theirs.FindIndex(one => one.What == what && one.Ends + 1 == timed.Ends && timed.By != fighter.Id);
            if (at >= 0)
                theirs.RemoveAt(at);
            else
                left.Add(timed);
        }
        if (theirs.Count == 0 && left.Count > 0 && left.All(timed => timed.Ends == fighter.Turns + 1 && timed.By != fighter.Id))
        {
            fighter.Effects = [.. fighter.Effects.Where(timed => !left.Contains(timed))];
            tally.Longer += left.Count;
        }
        else if (theirs.Count > 0 || left.Count > 0)
            differ.Add($"{fighter.Id}'s effects {string.Join(", ", theirs)}, port {string.Join(", ", left.Select(timed => $"{timed.Name} {Told(timed.Effect)} @{timed.Ends} by {timed.By}"))}");
    }

    static string Told(BattleEffect effect) => effect switch
    {
        BattleEffect.ResistancePercent ward => $"Resistance {string.Join("+", ward.Elements)} {ward.Amount}",
        BattleEffect.Poison poison => $"Poison {poison.Amount} {poison.PercentMaxHp}",
        BattleEffect.Held { Effect: IncomingAttackDamagePercent taken } held => $"Taken {string.Join("+", taken.AttackKinds)} {taken.Amount} for {held.Hits}",
        _ => effect.ToString(),
    };
}
