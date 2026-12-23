using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// The turns (GM5 step A3) against the old battle in Node: battles in which everybody only ends its turn
/// (Reference/old-game/battle-turns.json; Tools/OldGameOracle/modules/battle-turns.cjs), and the turn meter alone.
/// </summary>
public partial class OldTurnsTests
{
    [Fact]
    public void TheTurnMeterIsTheOldGames()
    {
        var (cases, turns) = (0, 0);
        foreach (var (input, output) in OldGameReference.Load("battle-formulas").Cases)
        {
            if (input.GetProperty("rule").GetString() != "nextTurn")
                continue;
            var args = input;
            var speeds = Numbers(args.GetProperty("speeds"));
            var meters = Numbers(args.GetProperty("counters"));
            var fallen = args.TryGetProperty("fallen", out var list) ? list.EnumerateArray().Select(one => one.GetInt32()).ToHashSet() : [];
            var standing = Enumerable.Range(0, speeds.Length).Where(i => !fallen.Contains(i)).ToArray();
            var (own, rates) = (standing.Select(i => meters[i]).ToArray(), standing.Select(i => speeds[i]).ToArray());
            foreach (var turn in output.EnumerateArray())
            {
                var next = TurnMeter.Next(own, rates);
                Assert.Equal(turn.GetProperty("next") is { ValueKind: JsonValueKind.Number } winner ? winner.GetInt32() : -1, next < 0 ? -1 : standing[next]);
                for (var i = 0; i < standing.Length; i++)
                    meters[standing[i]] = own[i];
                Assert.Equal(Numbers(turn.GetProperty("counters")), meters);
                turns++;
            }
            cases++;
        }
        // A Speed below nothing stands still, and moves nobody back.
        double[] slow = [100, 500];
        Assert.Equal(1, TurnMeter.Next(slow, [-5, 10]));
        Assert.Equal([100.0, 0], slow);
        Assert.Equal(46, cases);
        Assert.True(turns > 400, $"{turns} turns");
    }

    internal static double[] Numbers(JsonElement list) => [.. list.EnumerateArray().Select(OldGameReference.Number)];

    [Fact]
    public void TurnsPassAsInTheOldGame()
    {
        var wrong = new List<string>();
        var (steps, scenes, mended, sooner) = (0, 0, 0, 0);
        foreach (var (input, output) in OldGameReference.Load("battle-turns").Cases)
        {
            scenes++;
            try
            {
                var before = wrong.Count;
            steps += Compare(input, output, wrong, ref mended, ref sooner);
            // What differs once differs on: the first few of a scene tell.
            if (wrong.Count > before + 4)
                wrong.RemoveRange(before + 4, wrong.Count - before - 4);
            }
            catch (InvalidOperationException error)
            {
                wrong.Add(error.Message);
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(40)));
        Assert.True(scenes >= 140 && steps >= 1500, $"{scenes} scenes, {steps} turns");
        Assert.True(mended >= 30, $"the old forecast was wrong {mended} times");
        Assert.True(sooner >= 1, $"{sooner} battles end sooner than the old ones");
    }

    // Plays a scene beside the old game's record of it; gives the turns compared.
    static int Compare(JsonElement input, JsonElement output, List<string> wrong, ref int oldForecastWrong, ref int endedSooner)
    {
        var name = input.GetProperty("name").GetString();
        var draws = new Queue<double>();
        double Draw() => draws.Count > 0 ? draws.Dequeue() : throw new InvalidOperationException($"{name}: a draw the old game didn't take");
        void Expect(JsonElement step)
        {
            foreach (var draw in Numbers(step.GetProperty("draws")))
                draws.Enqueue(draw);
        }

        Expect(output.GetProperty("start"));
        var (battle, began) = OldScenes.Start(input, Draw);
        var old = new Dictionary<string, Dictionary<string, JsonElement>>();
        var (actions, compared) = (input.GetProperty("actions"), 0);
        var foretold = new List<(int Step, IReadOnlyList<string> Ours, string Theirs)>();
        var came = new List<string>();
        var step = -1;
        void Differ(string what, object? theirs, object? ours) => wrong.Add($"{name} {step}: {what}: {theirs}, port {ours}");
        var sooner = 0;
        bool Look(JsonElement state, IReadOnlyList<BattleEvent> happened)
        {
            Merge(old, state.GetProperty("fighters"));
            var log = state.GetProperty("log").EnumerateArray().Select(line => line.GetString()!).ToList();
            // What keeps one from falling is step A4's; and the old game gives up after as many turns lost as there are
            // fighters and one (fault 19), where the port goes on.
            if (log.Any(line => line.Contains("will not fall") || line.StartsWith("No counters can advance")))
                return false;
            var over = state.TryGetProperty("result", out _);
            // Once the last of a side falls as its turn starts the battle is over; the old one went on to the next one's start (GM5-26).
            if (battle.Outcome is not null && happened.OfType<TurnBegan>().FirstOrDefault() is null && OldLines(battle, log) is var more && PortLines(battle, happened) is var fewer && more.Count > fewer.Count)
            {
                sooner++;
                if (!over || !more.Take(fewer.Count).SequenceEqual(fewer))
                    Differ("log", string.Join(" / ", more), string.Join(" / ", fewer));
                return false;
            }
            if (draws.Count > 0)
                Differ("draws left", draws.Count, 0);
            draws.Clear();
            Differences(battle, old, over, Differ);
            // The first turn's line names the usual Action Points in the old log, without what the Hourglass of Haste gave.
            if (step < 0 && log[^1].Contains(" turn — "))
                log[^1] = Regex.Replace(log[^1], "[0-9]+ AP", $"{state.GetProperty("ap")} AP");
            var (theirs, ours) = (OldLines(battle, log), PortLines(battle, happened));
            if (!theirs.SequenceEqual(ours))
                Differ("log", string.Join(" / ", theirs), string.Join(" / ", ours));
            // Whom only a burn or a poison had hurt was unhurt to the old game.
            var spared = battle.Fighters.Where(fighter => fighter.DamageSum > 0 && !old[fighter.Id].ContainsKey("damageTaken")).Select(fighter => $"{Label(fighter)} finishes combat without taking damage.");
            var (paid, pays) = (OldRewardsTests.Rewards(log).Except(spared).ToList(), OldRewardsTests.OldLinesOf(battle, happened));
            if (!paid.SequenceEqual(pays))
                Differ("rewards", string.Join(" / ", paid), string.Join(" / ", pays));
            if (!over && (state.GetProperty("current").GetString(), OldGameReference.Number(state.GetProperty("ap"))) is var (current, ap) && (current, ap) != (battle.Current?.Id, battle.ActionPoints))
                Differ("turn", (current, ap), (battle.Current?.Id, battle.ActionPoints));
            return !over;
        }

        if (!Look(output.GetProperty("start"), began))
            return 0;
        foreach (var result in output.GetProperty("steps").EnumerateArray())
        {
            if (actions[++step].GetProperty("do").GetString() == "forecast")
            {
                foretold.Add((compared, battle.Forecast(), string.Join(" ", result.GetProperty("forecast").EnumerateArray().Select(id => id.GetString()))));
                continue;
            }
            Expect(result);
            if (draws.Count > 0)
                foretold.RemoveAll(one => one.Step + one.Ours.Count > compared);
            compared++;
            if (!Look(result, battle.EndTurn()))
                break;
            came.Add(battle.Current!.Id);
        }
        // The port's forecast is what came in the old game (GM5-17), whose own list often wasn't. Where chance had a part (a
        // Cleansing Bead) none was foretold.
        foreach (var (at, ours, theirs) in foretold)
        {
            var then = came.Skip(at).Take(10).ToList();
            if (!ours.Take(then.Count).SequenceEqual(then))
                wrong.Add($"{name}: forecast before turn {at + 1}: {string.Join(" ", then)} came, port {string.Join(" ", ours)}");
            if (!theirs.StartsWith(string.Join(" ", then)))
                oldForecastWrong++;
        }
        endedSooner += sooner;
        return compared;
    }

    internal static void Merge(Dictionary<string, Dictionary<string, JsonElement>> known, JsonElement changes)
    {
        foreach (var fighter in changes.EnumerateObject())
        {
            if (!known.TryGetValue(fighter.Name, out var fields))
                known[fighter.Name] = fields = [];
            foreach (var field in fighter.Value.EnumerateObject())
                fields[field.Name] = field.Value;
        }
    }

    static void Differences(Battle battle, Dictionary<string, Dictionary<string, JsonElement>> old, bool over, Action<string, object?, object?> differ)
    {
        foreach (var (id, fields) in old)
        {
            var fighter = battle.Find(id)!;
            double Old(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
            void Same(string what, double theirs, double ours)
            {
                if (theirs != ours)
                    differ($"{id}'s {what}", theirs, ours);
            }
            var (hp, mana) = over ? OldScenes.After(fighter, Old("hp"), Old("mana")) : (Old("hp"), Old("mana"));
            Same("HP", hp, fighter.Sheet.Hp);
            Same("Mana", mana, fighter.Sheet.Mana);
            Same("meter", Old("counter"), fighter.Meter);
            Same("turns", Old("turns"), fighter.Turns);
            Same("kills", Old("combatKills"), fighter.Tally.Kills);
            Same("lost turn", Old("lastStunnedTurn"), fighter.LastLostTurn);
            // With the battle everything it put on somebody is over (step A9); the old game forgot some of it with the battle itself.
            if (over)
            {
                Same("effects, barrier and losses", 0, fighter.Effects.Count + fighter.BarrierTotal + (fighter.Waiting == WaitingLosses.None ? 0 : 1));
                continue;
            }
            Same("barrier", Old("barrierHp"), fighter.BarrierTotal);
            Same("roots", Old("rootedAp"), fighter.Waiting.Roots);
            Same("stagger", Old("staggerAp"), fighter.Waiting.Stagger);
            Same("traps", Old("trapApLoss"), fighter.Waiting.Traps);
            // A potion's barrier that is used up: its empty effect stays to its end in the old game.
            var theirs = fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array
                ? string.Join(" ", effects.EnumerateArray().Where(effect => effect.GetProperty("type").GetString() != "potion-barrier")
                    // An effect the rules put has its kind and target in its key, which the port keeps apart.
                    .Select(effect => $"{Regex.Replace(effect.GetProperty("key").GetString()!, "(?<!^scene):" + effect.GetProperty("type").GetString() + ":.*", "")}@{effect.GetProperty("expiresTurn")}")) : "";
            var ours = string.Join(" ", fighter.Effects.Where(timed => timed.Effect is not BattleEffect.TimedBarrier).Select(timed => $"{timed.Key}@{timed.Ends}"));
            if (theirs != ours)
                differ($"{id}'s effects", theirs, ours);
        }
    }

    // The old log's lines as far as they are the turns': no rewards and no outcome (compared by themselves), not the way to a settlement (GM4), no enemy healed by its race (told
    // even when it was full), and no number for what one lost who fell (the old line has the whole blow).
    static List<string> OldLines(Battle battle, List<string> log) =>
        [.. Joined(log).Where(line => !OldRewardsTests.Told.IsMatch(line) && !line.StartsWith("The party is carried") && !line.Contains("restores HP with Creature of Gluttony") && !line.Contains("restores 0 HP"))
            .Select(line => battle.Fighters.Where(fighter => !fighter.Alive).Aggregate(line, (text, fallen) =>
                text.StartsWith(Label(fallen) + " loses ") && text.Contains(" HP") ? Regex.Replace(text, "loses [0-9]+ HP", "loses HP") : text))];

    // The old log told of a fall before the poison that caused it, and of delayed losses after it, of nothing.
    static IEnumerable<string> Joined(List<string> log)
    {
        var fallen = "";
        for (var i = 0; i < log.Count; i++)
            if (log[i].EndsWith(" falls.") && i + 1 < log.Count && log[i + 1].Contains("poison damage"))
            {
                fallen = log[i].Replace(" falls.", "");
                yield return $"{log[i]} {log[++i]}";
            }
            else if (fallen.Length == 0 || !log[i].StartsWith($"{fallen} loses"))
                yield return log[i];
    }

    static string Label(Fighter fighter) => fighter.Name;

    static List<string> PortLines(Battle battle, IReadOnlyList<BattleEvent> happened)
    {
        string L(string id) => Label(battle.Find(id)!);
        // The old log keeps an enemy's numbers to itself.
        string N(string id, double amount) => battle.Find(id)!.Side == BattleSide.Party ? $"{amount} " : "";
        static string Of(double value) => value.ToString(CultureInfo.InvariantCulture);
        var lines = new List<string?>();
        foreach (var one in happened)
        {
            lines.Add(one switch
            {
                BattleBegan => $"Combat begins against {string.Join(", ", battle.Fighters.Where(f => f.Side == BattleSide.Enemies).Select(Label))}.",
                TurnEnded(var id) => $"{L(id)} ends their turn.",
                TurnBegan(var id, var points) => $"{(id == "player" ? "Your" : L(id) + "'s")} turn — {Of(points)} AP.",
                TurnLost(var id) => $"{L(id)} is stunned and loses their turn.",
                WentHome(var id) => $"{L(id)} returns from where it was summoned.",
                HpRestored(var id, var amount, { Kind: CauseKind.Item, Name: "Second Wind" }, _) => $"{L(id)} recovers {amount} HP with Second Wind.",
                HpRestored(var id, _, { Kind: CauseKind.Race }, _) when N(id, 0) == "" => null,
                HpRestored(var id, var amount, { Kind: CauseKind.Race or CauseKind.Item } cause, _) => $"{L(id)} restores {N(id, amount)}HP with {cause.Name}.",
                HpRestored(var id, var amount, { Kind: CauseKind.Effect } cause, _) => cause.Id.Contains("undying") ? $"{cause.Name} ends: {L(id)} recovers {N(id, amount)}HP." : null,
                ManaRestored(var id, var amount, { Kind: CauseKind.Item } cause) => $"{L(id)} restores {amount} Mana with {cause.Name}.",
                ManaRestored(var id, var amount, { Kind: CauseKind.Nature }) => $"{L(id)} restores {amount} Mana.",
                HpLost(var id, var amount, _, _, { Name: "Starfall Orb" }, _) => $"Starfall Orb: a falling star deals {amount} Holy damage to {L(id)}.",
                HpLost(var id, var amount, var absorbed, _, var cause, _) => (cause.Id, !happened.Any(later => later is Fell(var fallen, _) && fallen == id)) switch
                {
                    (var key, var stands) when key.Contains("poison") => amount == 0 ? null : stands ? $"{L(id)} suffers {amount} poison damage." : $"{L(id)} falls. {L(id)} suffers {amount} poison damage.",
                    (var key, var stands) => $"{L(id)} loses {(stands ? N(id, amount + absorbed) : "")}HP {(key.Contains("delayed") ? $"as {cause.Name} ends" : $"to {cause.Name}")}.",
                },
                EffectBegan(var id, { Key: var key } effect) when key.EndsWith(":aftermath") => $"{effect.Name.Replace(" (toll)", "")} fades and takes its toll on {L(id)}.",
                EffectBegan(var id, { Key: var key, Effect: BattleEffect.WeaponDamagePercent power } effect) when key.EndsWith(":warcry") =>
                    $"{effect.Name}: {L(id)}'s weapon power +{Of(power.Amount)}% for {effect.Ends - 1} turns.",
                EffectBegan(var id, { Key: var key, Effect: BattleEffect.AttributePercent all } effect) when key.EndsWith(":rally") => id != battle.Fighters.First(f => f.Side == battle.Find(id)!.Side).Id ? null
                    : $"{effect.Name}: {L(effect.By!)} and every ally gain +{Of(all.Amount)}% to all attributes for {effect.Ends - 1} turns.",
                EffectCured(var id, var effect, var cause) => $"{cause.Name} washes {effect.Name} from {L(id)}.",
                BarrierRaised(var id, var barrier, var cause) => $"{cause.Name} wraps {L(id)} in a {barrier} HP barrier.",
                BannerRaised(var id, _, var damage, var armor, var cause) => $"{cause.Name} rises over {L(id)}'s side: +{Of(damage)}% damage and +{Of(armor)}% Armor for the battle.",
                ActionPointsLost(var id, var amount, var loss) => $"{L(id)} {loss switch
                {
                    ActionPointLoss.Roots => "struggles against the binding roots",
                    ActionPointLoss.Stagger => "reels",
                    _ => "is caught in the traps",
                }} and loses {Of(amount)} AP.",
                ActionPointsGained(var id, var amount, var cause) => $"{L(id)} gains {Of(amount)} AP from the {cause.Name}.",
                FootingKept(var id) => $"{L(id)} keeps their footing: no AP lost.",
                _ => null,
            });
        }
        return [.. lines.OfType<string>()];
    }
}
