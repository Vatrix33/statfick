using System.Reflection;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// A battle that is written and opened again before every action goes as one that never was (GM5 step A11, GM5-2): many seeded battles
/// (<see cref="SeededPlay"/>), each played twice with the same draws, and after every action every event and everything either battle
/// holds is the same (<see cref="BattleWhole"/>). The state is what the rules made, so nothing in it is put right, and a save can hold it.
/// </summary>
public class BattleStatePlayTests
{
    /// <summary>The most actions a battle is followed for.</summary>
    const int Longest = 60;

    // Scenes that bring what is rare: a banner, a plume, broken Armor, seasons, an echo, a duel, standards, thralls, a foretelling …
    static readonly HashSet<string> Rare = [
        "artifact-artifact-banner-of-kings-artifact", "artifact-artifact-phoenix-plume-artifact", "masterwork-hellish-rebuke", "masterwork-seventh-cycle", "masterwork-rootbark", "masterwork-noble-hero",
        "effect-crits-harder", "class-knight", "alone-chronomancer", "alone-enlightened", "hero-flagbearer:raise-standard", "enemy-flagbearer:raise-standard", "behind-a-standard",
        "hero-necromancer:raise-thrall", "enemy-necromancer:army-of-the-dead", "hero-beastmaster:call-the-pack", "hero-gladiator:duel", "enemy-gladiator:duel", "hero-death-paladin:final-rite",
        "foretell-skill", "foretell-defend", "masterwork-claw-of-beowulf", "uses-consumable-wraithstep-elixir", "run-from-120-6", "mixed-56", "mixed-32", "mixed-69", "mixed-78", "loses", "roster-11", "fight-36", "carries-2",
    ];

    [Fact]
    public void ABattleWrittenAndOpenedAtEveryPointGoesAsOneThatWasNot()
    {
        var (wrong, actions, outcomes) = (new List<string>(), 0, new HashSet<BattleOutcome>());
        var (events, effects, done, held) = (new HashSet<Type>(), new HashSet<Type>(), new HashSet<string>(), new SortedSet<string>(StringComparer.Ordinal));
        foreach (var (name, scene) in SeededPlay.Scenes(17).Concat(SeededPlay.Scenes(1).Where(one => Rare.Contains(one.Name[(one.Name.IndexOf(' ') + 1)..]))).DistinctBy(one => one.Name))
        {
            var (seed, draws, drawn, rules) = (new System.Random(SeededPlay.SeedOf(name)), new System.Random(SeededPlay.SeedOf(name) + 1), new List<double>(), SeededPlay.RulesOf(scene));
            var kept = SeededPlay.Start(scene, rules, seed, () =>
            {
                drawn.Add(draws.NextDouble());
                return drawn[^1];
            });
            var (state, whole) = (Written(kept, binary: true), BattleWhole.Of(kept));
            for (var step = 0; step < Longest; step++)
            {
                effects.UnionWith(state.State.Fighters.SelectMany(fighter => fighter.Effects).Select(timed => timed.Effect.GetType()));
                held.UnionWith(Kept(state.State).Where(one => one.Is).Select(one => one.What));
                if (NotAsItWas(state, rules) is { } changed)
                    wrong.Add($"{name}, step {step}: {changed}");
                var again = new Queue<double>();
                if (Battle.Open(rules, state.State, state.Sheets, () => again.Count > 0 ? again.Dequeue() : throw new InvalidOperationException("the battle opened again takes more draws")) is not { } opened)
                {
                    wrong.Add($"{name}, step {step}: it can't be opened");
                    break;
                }
                if (BattleWhole.Difference(whole, BattleWhole.Of(opened)) is { } atOnce)
                    wrong.Add($"{name}, step {step}, as it is opened: {atOnce}");
                if (kept.Outcome is { } outcome)
                {
                    outcomes.Add(outcome);
                    break;
                }
                var (what, act) = SeededPlay.Choose(kept, seed);
                drawn.Clear();
                var happened = act(kept);
                foreach (var draw in drawn)
                    again.Enqueue(draw);
                var other = act(opened);
                actions++;
                done.Add(what);
                events.UnionWith(happened.Select(one => one.GetType()));
                if (again.Count > 0)
                    wrong.Add($"{name}, step {step}, {what}: {again.Count} draws fewer");
                if (BattleWhole.Difference(happened, other) is { } told)
                    wrong.Add($"{name}, step {step}, {what}, what happened: {told}");
                whole = BattleWhole.Of(kept);
                if (BattleWhole.Difference(whole, BattleWhole.Of(opened)) is { } after)
                    wrong.Add($"{name}, step {step}, after {what}: {after}");
                if (wrong.Count > 0)
                    break;
                state = Written(opened, step % 2 == 0);
            }
            if (wrong.Count > 20)
                break;
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        // What came along: were the play to change, this says what it no longer tries.
        Assert.Equal(Enum.GetValues<BattleOutcome>().Order(), outcomes.Order());
        Assert.InRange(actions, 3000, 20_000);
        Assert.InRange(events.Count, 50, 200);
        Assert.InRange(done.Count, 100, 1000);
        Assert.Equal(Kept(new()).Select(one => one.What).Order(StringComparer.Ordinal), held);
        // (No item, class or spell of these scenes brings those; as records they are BattleStateTests'.)
        Assert.Equal(["MeleeRetaliation", "PermanentAttributePercent", "PermanentDefensePercent", "RaceDamageTakenPercent", "SpellDamagePercent", "WeaponDamageTakenPercent"],
            typeof(BattleEffect).GetCustomAttributes<SubtypeAttribute>().Select(subtype => subtype.Type).Except(effects).Select(type => type.Name).Order(StringComparer.Ordinal));
    }

    // What of a state is there to be forgotten.
    static IEnumerable<(string What, bool Is)> Kept(BattleState state) =>
        [
            ("a banner", state.Banners.Count > 0), ("a plume", state.Plumes.Count > 0), ("a question", state.Answers.Count > 0), ("somebody called in", state.Summoned > 0), ("broken Armor", state.ArmorBreaks > 0),
            ("loot", state.Spoils.Loot.Count > 0), ("a companion", state.Fighters.Count(fighter => fighter is { Side: BattleSide.Party, SummonedBy: null }) > 1), ("a Standard", state.Fighters.Any(fighter => fighter.Passives.Count > 0)),
            ("a number", state.Fighters.Any(fighter => fighter.Number > 1)), ("one who fell", state.Fighters.Any(fighter => fighter.Sheet is { Hp: 0 })), ("a barrier", state.Fighters.Any(fighter => fighter.Barrier > 0)),
            ("lost points waiting", state.Fighters.Any(fighter => fighter.Waiting != WaitingLosses.None)), ("a lost turn", state.Fighters.Any(fighter => fighter.LastLostTurn > 0)), ("a skill that runs", state.Fighters.Any(fighter => fighter.Classes.Skills.Values.Any(skill => skill.Running))),
            ("Ki", state.Fighters.Any(fighter => fighter.Classes.Ki > 0)), ("Blood Supplies", state.Fighters.Any(fighter => fighter.Classes.BloodSupplies > 0)), ("something resting", state.Fighters.Any(fighter => fighter.Classes.Resting.Count > 0)),
            ("a charge", state.Fighters.Any(fighter => fighter.Tally.Charges.Count > 0)), ("something done once", state.Fighters.Any(fighter => fighter.Tally.Once.Count > 0)), ("a memory", state.Fighters.Any(fighter => fighter.Memory.History.Count > 0)),
            ("an aftermath", state.Fighters.Any(fighter => fighter.Effects.Any(timed => timed.Aftermath.Count > 0))),
        ];

    /// <summary>The battle through one of the record's two forms, the hero's sheet beside it as a save has it.</summary>
    static (BattleState State, Dictionary<string, ActorSheet> Sheets) Written(Battle battle, bool binary)
    {
        var state = battle.ToState(["player"]);
        return (binary ? RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(state)) : RecordSerializer.FromJson<BattleState>(RecordSerializer.ToJson(state)),
            new() { ["player"] = battle.Find("player")!.Sheet });
    }

    // What a state the rules made mustn't show: something put right, or something a save's checks refuse.
    static string? NotAsItWas((BattleState State, Dictionary<string, ActorSheet> Sheets) saved, BattleRules rules)
    {
        if (saved.State.Corrected(rules, saved.Sheets) is not { } good)
            return "it is dropped";
        good = good with { Fighters = [.. good.Fighters.Zip(saved.State.Fighters, (now, was) => was.Sheet is null ? now with { Sheet = null } : now)] };
        if (!RecordSerializer.ToBinary(saved.State).AsSpan().SequenceEqual(RecordSerializer.ToBinary(good)))
            return $"put right: {BattleWhole.Difference(saved.State, good)}";
        return RecordChecks.Check(saved.State) is [var problem, ..] ? $"refused: {problem}" : null;
    }
}
