using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// Items, traps, stances, Meditate and Run (GM5 step A5) against the old battle in Node: every consumable used by one who is
/// hurt and carries four debuffs, thrown at a boss and used twice, the traps two and two, and rounds of blows after each
/// (Reference/old-game/battle-items.json; Tools/OldGameOracle/modules/battle-items.cjs), step by step with the draws the
/// old game took. Where the port mends a rule on purpose a scene is followed up to there, and counted by the reason;
/// what the user gave another number since has the old one here (<see cref="OldScenes.OldItems"/>).
/// </summary>
public partial class OldItemsTests
{
    [Fact]
    public void ItemsWorkAsInTheOldGame()
    {
        var wrong = new List<string>();
        var mended = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var tally = new Tally();
        foreach (var (input, output) in OldGameReference.Load("battle-items").Cases)
        {
            var before = wrong.Count;
            var reason = Follow(input, output, wrong, tally);
            if (reason is not null)
                mended[reason] = mended.GetValueOrDefault(reason) + 1;
            else if (wrong.Count == before)
                tally.Whole++;
            if (wrong.Count > before + 3)
                wrong.RemoveRange(before + 3, wrong.Count - before - 3);
        }
        var told = $"{tally.Whole} scenes to their end, {tally.Steps} steps, {tally.Used} items used, {tally.Refused} actions refused, {tally.Numbers} looks at the numbers; " + string.Join(", ", mended.Select(one => $"{one.Key} {one.Value}"));
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ; {told}\n" + string.Join("\n", wrong.Take(60)));
        Assert.Equal("192 scenes to their end, 4112 steps, 245 items used, 47 actions refused, 215 looks at the numbers; "
            + "Action Points taken from the same turn add up (GM7-98) 1, a healing bonus counts for all healing (fault 10) 2, an effect lasts its whole turns (GM5-16) 21", told);
    }

    sealed class Tally
    {
        public int Whole, Steps, Used, Refused, Numbers;
    }

    // Plays a scene beside the old game's record; gives why the port parts from it on purpose, if it does.
    static string? Follow(JsonElement input, JsonElement output, List<string> wrong, Tally tally)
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

        var (battle, _) = OldScenes.Start(input, Draw, new(OldScenes.OldItems, OldScenes.Rules.Sheets));
        var old = new Dictionary<string, Dictionary<string, JsonElement>>();
        OldTurnsTests.Merge(old, output.GetProperty("start").GetProperty("fighters"));
        var pack = battle.Find("player")!.Sheet.GearOrEmpty.Items.ToList();
        var (actions, step) = (input.GetProperty("actions"), -1);
        foreach (var state in output.GetProperty("steps").EnumerateArray())
        {
            var action = actions[++step];
            string? Text(string field) => action.TryGetProperty(field, out var value) ? value.GetString() : null;
            var target = Text("target") is { } id ? battle.Find(id) : action.TryGetProperty("pick", out var pick) && battle.Current is { } picker
                ? battle.FoesOf(picker).ElementAt(pick.GetInt32() % battle.FoesOf(picker).Count()) : null;
            var what = Text("do")!;
            if (what == "values")
            {
                FighterValuesTests.Compare($"{name} {step}", battle, target!, state.GetProperty("numbers"), wrong);
                tally.Numbers++;
                continue;
            }
            draws.Clear();
            foreach (var draw in OldTurnsTests.Numbers(state.GetProperty("draws")))
                draws.Enqueue(draw);
            var done = state.GetProperty("ok").GetBoolean();
            var why = what switch
            {
                "attack" => target is null ? Refusal.NoTarget : battle.WhyNotAttack(target),
                "item" => battle.WhyNotUse(Text("key")!, target),
                "guard" => battle.WhyNotGuard,
                "evade" => battle.WhyNotEvade,
                "meditate" => battle.WhyNotMeditate,
                "run" => battle.WhyNotRun,
                _ => null,
            };
            if (done == why is not null)
            {
                wrong.Add($"{name} {step}: {what} {(done ? "was done" : "was refused")}, port {why}");
                return null;
            }
            if (!done)
            {
                tally.Refused++;
                continue;
            }
            var happened = what switch
            {
                "attack" => battle.Attack(target!),
                "item" => battle.Use(Text("key")!, target),
                "guard" => battle.Guard(),
                "evade" => battle.Evade(),
                "meditate" => battle.Meditate(),
                "run" => battle.Run(),
                _ => battle.EndTurn(),
            };
            tally.Steps++;
            if (what == "item")
            {
                tally.Used++;
                pack.Remove(Text("key")!);
            }
            OldTurnsTests.Merge(old, state.GetProperty("fighters"));
            var over = state.TryGetProperty("result", out _);
            var log = state.GetProperty("log").EnumerateArray().Select(line => line.GetString()!).ToList();
            var differ = new List<string>();
            if (ranDry)
                differ.Add("the old game took fewer draws");
            if (draws.Count > 0 && !(over && log.Any(line => line.EndsWith(" falls."))))
                differ.Add($"{draws.Count} draws left");
            if (!battle.Find("player")!.Sheet.GearOrEmpty.Items.SequenceEqual(pack))
                differ.Add("another pack");
            Differences(battle, old, over, differ);
            if (!over && (state.GetProperty("current").GetString(), OldGameReference.Number(state.GetProperty("ap"))) is var turn && turn != (battle.Current?.Id, battle.ActionPoints))
                differ.Add($"turn {turn}, port {(battle.Current?.Id, battle.ActionPoints)}");
            if (over != (battle.Current is null) || battle.Outcome == BattleOutcome.Escaped != log.Any(line => line.StartsWith("Escaped")))
                differ.Add($"over {over}, port {battle.Current?.Id ?? "nobody"}'s turn, outcome {battle.Outcome}");
            var (theirs, ours) = (OldLines(log), PortLines(battle, happened));
            if (!theirs.SequenceEqual(ours))
                differ.Add($"log {string.Join(" / ", theirs.Except(ours))}, port {string.Join(" / ", ours.Except(theirs))}");
            if (differ.Count > 0)
            {
                if (Reason(battle, happened) is { } reason)
                    return reason;
                wrong.AddRange(differ.Select(one => $"{name} {step}: {one}   [{string.Join(" / ", log)}]"));
                return null;
            }
            if (over)
                return null;
        }
        return null;
    }

    // Why the port parts from an old scene here; none: it shouldn't.
    static string? Reason(Battle battle, IReadOnlyList<BattleEvent> happened)
    {
        if (happened.OfType<HpRestored>().Any(restored => restored.Cause is { Kind: CauseKind.Effect, Name: "Elixir of Renewal" } && battle.Find(restored.Fighter)!.Bears<BattleEffect.HealingPercent>()))
            return "a healing bonus counts for all healing (fault 10)";
        if (happened.OfType<LossAwaits>().Any(awaits => battle.Find(awaits.Fighter)!.Waiting.Roots > awaits.Amount))
            return "Action Points taken from the same turn add up (GM7-98)";
        if (battle.Fighters.Any(fighter => fighter.Effects.Any(timed => Longer(timed, fighter) > 0 && timed.Ends <= fighter.Turns + 1)))
            return "an effect lasts its whole turns (GM5-16)";
        return null;
    }

    // How many turns longer than in the old game an item's effect lasts, whose end came as the last of its turns began when
    // somebody else had put it on, or which gives Action Points (GM5-16). What strikes or heals as a turn starts did it as often.
    static int Longer(TimedEffect timed, Fighter bearer) =>
        timed.Key.StartsWith("item:") && (timed.Effect is BattleEffect.TurnActionPoints
            || timed.By != bearer.Id && timed.Effect is not (BattleEffect.Poison or BattleEffect.Regeneration or BattleEffect.Stun)) ? 1 : 0;

    static bool IsOldEffect(JsonElement effect, string type) => effect.GetProperty("type").GetString() == type;

    static void Differences(Battle battle, Dictionary<string, Dictionary<string, JsonElement>> old, bool over, List<string> differ)
    {
        foreach (var (id, fields) in old)
        {
            var fighter = battle.Find(id)!;
            double Old(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
            void Same<T>(string what, T theirs, T ours)
            {
                if (!Equals(theirs, ours))
                    differ.Add($"{id}'s {what} {theirs}, port {ours}");
            }
            Same("HP", Old("hp"), fighter.Sheet.Hp);
            Same("Mana", Old("mana"), fighter.Sheet.Mana);
            Same("meter", Old("counter"), fighter.Meter);
            Same("turns", Old("turns"), (double)fighter.Turns);
            Same("lost turn", Old("lastStunnedTurn"), (double)fighter.LastLostTurn);
            Same("barrier", Old("barrierHp"), fighter.BarrierTotal);
            Same("roots", Old("rootedAp"), fighter.Waiting.Roots);
            Same("traps", Old("trapApLoss"), fighter.Waiting.Traps);
            Same("damage taken", Old("damageTaken"), fighter.DamageSum);
            Same("hits without a critical one", Old("critMisses"), (double)fighter.Tally.HitsWithoutCrit);
            if (over)
                continue;
            // What lasts on it, as the old battle holds it: each effect's name, what it does and its end. The marker of roots is
            // the port's Waiting, and a barrier that is used up is gone here (their sum is above).
            var theirs = fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array
                ? string.Join(", ", effects.EnumerateArray().Where(effect => !IsOldEffect(effect, "rooted") && !IsOldEffect(effect, "potion-barrier"))
                    .Select(effect => $"{effect.GetProperty("name")} {Told(OldScenes.Effect(effect))} @{(effect.GetProperty("expiresTurn").GetDouble() is < 1e9 and var end ? end : "")}")) : "";
            Same("effects", theirs, string.Join(", ", fighter.Effects.Where(timed => timed.Effect is not BattleEffect.TimedBarrier).Select(timed => $"{timed.Name} {Told(timed.Effect)} @{timed.Ends - Longer(timed, fighter)}")));
        }
    }

    // An effect with all its numbers, a list's entries too.
    static string Told(BattleEffect effect) => effect is BattleEffect.ResistancePercent ward ? $"Resistance {string.Join("+", ward.Elements)} {ward.Amount}" : effect.ToString();

    static List<string> OldLines(List<string> log) => [.. log.Where(line => !Elsewhere().IsMatch(line)).Order(StringComparer.Ordinal)];

    // Turns and what a turn's start does (OldTurnsTests), rewards and the outcome (step A9).
    [GeneratedRegex("^Combat begins|^Victory|^Defeat|^The party is carried|grants [0-9]+ EXP|finishes combat without|earns a victory|has defeated at least|ends their turn| turn — |loses their turn|poison damage")]
    private static partial Regex Elsewhere();

    static List<string> PortLines(Battle battle, IReadOnlyList<BattleEvent> happened)
    {
        string L(string id) => battle.Find(id)!.Name;
        static string Of(double value) => value.ToString(CultureInfo.InvariantCulture);
        // What a trap prevents is told in the trap's own line.
        var lines = OldBlowsTests.PortLines(battle, [.. happened.Where(one => one is not DamageSoftened { Cause.Kind: CauseKind.Effect })]);
        foreach (var (at, one) in happened.Index())
        {
            // What the next loss of HP to a cause was, if there was one.
            double Lost(string id, Cause cause) => happened.Skip(at).OfType<HpLost>().FirstOrDefault(lost => lost.Fighter == id && lost.Cause == cause)?.Amount ?? 0;
            string Names(IEnumerable<string> ids) => string.Join(", ", ids.Select(L));
            lines.AddRange(one switch
            {
                ItemUsed use => Uses(use),
                EffectBegan(var id, { Key: var key } timed) when key.StartsWith("item:") => timed.Effect switch
                {
                    BattleEffect.Poison => [$"{timed.Name} poisons {L(id)}."],
                    BattleEffect.TimedBarrier barrier => [$"{timed.Name} wraps {L(id)} in a {barrier.Amount} HP barrier."],
                    BattleEffect.Stun => [$"{key} stuns {L(id)}."],
                    _ => [$"{L(id)} gains {timed.Name} for {timed.Ends - Longer(timed, battle.Find(id)!) - battle.Find(id)!.Turns} turns."],
                },
                EffectBegan(var id, { Key: var key } toll) when key.EndsWith(":aftermath") => [$"{toll.Name.Replace(" (toll)", "")} fades and takes its toll on {L(id)}."],
                EffectBegan(var id, { Effect: BattleEffect.Trap } trap) => [$"{L(trap.By!)} places {trap.Name}{(id == trap.By ? "" : $" around {L(id)}")}."],
                EffectCured(var id, _, var cause) when at == 0 || happened[at - 1] is not EffectCured =>
                    [$"{cause.Name} removes {string.Join(", ", happened.OfType<EffectCured>().Where(cured => cured.Fighter == id).Select(cured => cured.Effect.Name))} from {L(id)}."],
                NothingToCure(var id, var cause) => [$"{cause.Name} finds nothing to cure on {L(id)}."],
                // (Of a boss the old log said it with half the strength, though it lost all of it: GM5-194.)
                LossAwaits(var id, var amount, ActionPointLoss.Roots, var cause) => [$"{cause.Name}{(battle.Find(id)!.Traits.Boss ? " (half strength)" : "")} roots {L(id)}: {amount} AP lost on their next turn."],
                TrapSprung(var id, var attacker, var kind, var cause) => kind switch
                {
                    TrapKind.Spring or TrapKind.Sentry => [$"{cause.Name} triggers against {L(attacker)} and deals {Lost(attacker, cause)} damage."],
                    TrapKind.SpellRune => [$"{cause.Name} prevents {happened.Skip(at).OfType<DamageSoftened>().First().Amount} damage and deals {Lost(attacker, cause)} damage to {L(attacker)}."],
                    TrapKind.Tripwire => [$"{cause.Name} trips {L(attacker)}: {happened.Skip(at).OfType<LossAwaits>().First().Amount} AP lost on its next turn."],
                    TrapKind.WeightedNet => [$"{cause.Name} entangles {L(attacker)}: stunned for 1 turn."],
                    TrapKind.Smoke => [$"{cause.Name} bursts around {L(id)}: {Names(happened.Skip(at).OfType<EffectBegan>().Where(began => began.Effect.Key.EndsWith(":smoke")).Select(began => began.Fighter))} gain +20% Evasion until {L(id)}'s next turn."],
                    TrapKind.GravityWell => [$"{cause.Name} collapses: every enemy loses {happened.OfType<LossAwaits>().Last().Amount} AP on its next turn."],
                    _ => [],
                },
                ActionPointsLost(var id, var amount, var loss) => [$"{L(id)} {(loss == ActionPointLoss.Roots ? "struggles against the binding roots" : "is caught in the traps")} and loses {amount} AP."],
                HpRestored(var id, var amount, { Kind: CauseKind.Effect, Name: "Undying Draught" } cause, _) => [$"{cause.Name} ends: {L(id)} recovers {amount} HP."],
                StanceTaken(var id, var stance, _) => [$"{L(id)} uses {stance} until their next turn."],
                Meditated(var id, _) => [$"{L(id)} meditates and restores {happened.OfType<ManaRestored>().Sum(restored => restored.Amount)} Mana."],
                EscapeTried(var id, var chance, var escaped, _) => [escaped ? $"Escaped — you fled the battle ({Of(chance)}% chance)." : $"{L(id)} fails to escape ({Of(chance)}% chance)."],
                _ => (string[])[],
            });
        }

        // The throw's line, and what is restored: the old log has a line also where it is nothing.
        IEnumerable<string> Uses(ItemUsed use)
        {
            var item = OldScenes.Rules.Items.Get(use.Item.Id)!.Consumable!;
            if (item.Use == "poison")
                yield return $"{L(use.Fighter)} throws {use.Item.Name} {(use.Target is null ? "among the enemies" : $"at {L(use.Target)}")}.";
            foreach (var applied in item.Effects)
                foreach (var id in applied.Recipient == AppliedEffect.AllAllies ? battle.Fighters.Where(fighter => fighter.Side == BattleSide.Party && fighter.Alive).Select(fighter => fighter.Id) : [use.Target!])
                    if (applied.Effect is Heal)
                        yield return $"{L(id)} restores {happened.OfType<HpRestored>().Where(restored => restored.Fighter == id).Sum(restored => restored.Amount)} HP with {use.Item.Name}.";
                    else if (applied.Effect is RestoreMana)
                        yield return $"{L(id)} restores {happened.OfType<ManaRestored>().Where(restored => restored.Fighter == id).Sum(restored => restored.Amount)} Mana with {use.Item.Name}.";
        }
        return [.. lines.Order(StringComparer.Ordinal)];
    }
}
