using System.Reflection;
using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// A battle that is written and opened again before every action goes as one that never was (GM5 step A11, GM5-2): many seeded battles
/// (<see cref="SeededPlay"/>), with spells, each played twice with the same draws, and after every action every event and everything either battle
/// holds is the same (<see cref="BattleWhole"/>). The state is what the rules made, so nothing in it is put right, and a save can hold it.
/// </summary>
public class BattleStatePlayTests
{
    /// <summary>The most actions a battle is followed for.</summary>
    const int Longest = 60;

    // Scenes that bring what is rare, and without spells, which would crowd it out: a banner, a plume, broken Armor, seasons, an echo, a duel, standards, thralls, a foretelling …
    static readonly HashSet<string> Rare = [
        "artifact-artifact-banner-of-kings-artifact", "artifact-artifact-phoenix-plume-artifact", "masterwork-hellish-rebuke", "masterwork-seventh-cycle", "masterwork-rootbark", "masterwork-noble-hero",
        "effect-crits-harder", "class-knight", "alone-chronomancer", "alone-enlightened", "hero-flagbearer:raise-standard", "enemy-flagbearer:raise-standard", "behind-a-standard",
        "hero-necromancer:raise-thrall", "enemy-necromancer:army-of-the-dead", "hero-beastmaster:call-the-pack", "hero-bulwark:interpose", "enemy-bulwark:interpose", "guards", "fight-20", "hero-gladiator:duel", "hero-hunter:hunters-mark", "enemy-gladiator:duel", "hero-death-paladin:final-rite",
        "foretell-skill", "foretell-defend", "masterwork-claw-of-beowulf", "uses-consumable-wraithstep-elixir", "run-from-120-6", "mixed-56", "mixed-32", "mixed-69", "mixed-78", "two-marks", "loses", "roster-11", "fight-36", "carries-2",
    ];

    static bool IsRare(string name) => Rare.Contains(name[(name.IndexOf(' ') + 1)..]);

    /// <summary>What the battles that were followed had in them.</summary>
    sealed class Tried
    {
        public List<string> Wrong { get; } = [];
        public int Actions { get; set; }
        public HashSet<BattleOutcome> Outcomes { get; } = [];
        public HashSet<Type> Events { get; } = [];
        public HashSet<Type> Effects { get; } = [];
        public HashSet<string> Done { get; } = [];
        public SortedSet<string> Held { get; } = new(StringComparer.Ordinal);
        public HashSet<WeatherState?> Weathers { get; } = [];
    }

    [Fact]
    public void ABattleWrittenAndOpenedAtEveryPointGoesAsOneThatWasNot()
    {
        var tried = new Tried();
        foreach (var (name, scene) in SeededPlay.Scenes(17).Concat(SeededPlay.Scenes(1).Where(one => IsRare(one.Name))).DistinctBy(one => one.Name))
            if (tried.Wrong.Count <= 20)
                Follow(name, scene, tried, spells: !IsRare(name));
        Assert.True(tried.Wrong.Count == 0, string.Join("\n", tried.Wrong));
        // What came along: were the play to change, this says what it no longer tries.
        Assert.Equal(Enum.GetValues<BattleOutcome>().Order(), tried.Outcomes.Order());
        Assert.InRange(tried.Actions, 3000, 20_000);
        Assert.InRange(tried.Events.Count, 50, 200);
        Assert.InRange(tried.Done.Count, 100, 1000);
        Assert.Superset(SeededPlay.Spells.Keys.Select(spell => $"cast {spell}").ToHashSet(), tried.Done);
        Assert.Equal(Kept(new()).Select(one => one.What).Order(StringComparer.Ordinal), tried.Held);
        // (No item, class or spell of these scenes brings those; as records they are BattleStateTests'.)
        Assert.Equal(["MeleeRetaliation", "PermanentAttributePercent", "PermanentDefensePercent", "RaceDamageTakenPercent", "SpellDamagePercent", "WeaponDamageTakenPercent"],
            typeof(BattleEffect).GetCustomAttributes<SubtypeAttribute>().Select(subtype => subtype.Type).Except(tried.Effects).Select(type => type.Name).Order(StringComparer.Ordinal));
        // What only a spell's effects hold as the data says them (GM7 step A24).
        Assert.Superset(new HashSet<Type>
        {
            typeof(FleeDisabled), typeof(SpellcastingDisabled), typeof(Untargetable), typeof(DamageDealtPercent), typeof(MaxHpPercent), typeof(IncomingElementDamagePercent), typeof(IncomingAttackMissChance), typeof(IncomingWeaponHitPercent),
            typeof(TurnStartRestorePercent), typeof(StatusFullAt), typeof(HealingGivenPercent), typeof(InterceptAllyAttackChance), typeof(LowHpFury), typeof(SpeedLossImmune),
        }, tried.Effects);
        // Each guard met what it waits for (step A11).
        Assert.Superset(new HashSet<Type> { typeof(SpellStopped), typeof(SpellDrawn), typeof(ImageStruck), typeof(HitStopped) }, tried.Events);
    }

    /// <summary>The same under each kind of weather that changes something (step A7), somebody setting another over it now and then.</summary>
    [Fact]
    public void SoItGoesUnderEveryWeather()
    {
        var (tried, kinds) = (new Tried(), TestWeatherInBattle.ThatDoSomething.ToList());
        Assert.Equal(21, kinds.Count);
        foreach (var (at, (name, scene)) in SeededPlay.Scenes(17).Index())
            if (tried.Wrong.Count <= 20)
                Follow($"{name} in {kinds[at % kinds.Count]}", scene, tried, kinds[at % kinds.Count]);
        Assert.True(tried.Wrong.Count == 0, string.Join("\n", tried.Wrong));
        // Each was the place's own while nobody had set one, and one that was set.
        Assert.Equal(kinds.Order(StringComparer.Ordinal), tried.Weathers.Where(weather => weather is { Set: null }).Select(weather => weather!.Place!).Order(StringComparer.Ordinal));
        Assert.Empty(kinds.Except(tried.Weathers.Select(weather => weather?.Set?.Kind).OfType<string>()));
        Assert.Superset(new HashSet<Type> { typeof(WeatherSet), typeof(WeatherOver) }, tried.Events);
    }

    /// <summary>Plays a scene twice, once written and opened again before every action, and compares the two.</summary>
    static void Follow(string name, JsonElement scene, Tried tried, string? weather = null, bool spells = true)
    {
        var (seed, draws, drawn, rules) = (new System.Random(SeededPlay.SeedOf(name)), new System.Random(SeededPlay.SeedOf(name) + 1), new List<double>(), SeededPlay.RulesOf(scene, spells));
        var kept = SeededPlay.Start(scene, rules, seed, () =>
        {
            drawn.Add(draws.NextDouble());
            return drawn[^1];
        }, weather is null ? null : TestWeatherInBattle.Of(weather));
        var (state, whole, before) = (Written(kept, binary: true), BattleWhole.Of(kept), tried.Wrong.Count);
        for (var step = 0; step < Longest; step++)
        {
            tried.Effects.UnionWith(state.State.Fighters.SelectMany(fighter => fighter.Effects).SelectMany(timed => timed.Effect is BattleEffect.Held held ? new[] { held.GetType(), held.Effect.GetType() } : [timed.Effect.GetType()]));
            tried.Held.UnionWith(Kept(state.State).Where(one => one.Is).Select(one => one.What));
            tried.Weathers.Add(state.State.Weather);
            if (NotAsItWas(state, rules) is { } changed)
                tried.Wrong.Add($"{name}, step {step}: {changed}");
            var again = new Queue<double>();
            if (Battle.Open(rules, state.State, state.Sheets, () => again.Count > 0 ? again.Dequeue() : throw new InvalidOperationException("the battle opened again takes more draws")) is not { } opened)
            {
                tried.Wrong.Add($"{name}, step {step}: it can't be opened");
                return;
            }
            if (BattleWhole.Difference(whole, BattleWhole.Of(opened)) is { } atOnce)
                tried.Wrong.Add($"{name}, step {step}, as it is opened: {atOnce}");
            if (kept.Outcome is { } outcome)
            {
                tried.Outcomes.Add(outcome);
                return;
            }
            var (what, act) = SeededPlay.Choose(kept, seed, weathers: weather is not null);
            drawn.Clear();
            var happened = act(kept);
            foreach (var draw in drawn)
                again.Enqueue(draw);
            var other = act(opened);
            tried.Actions++;
            tried.Done.Add(what);
            tried.Events.UnionWith(happened.Select(one => one.GetType()));
            if (again.Count > 0)
                tried.Wrong.Add($"{name}, step {step}, {what}: {again.Count} draws fewer");
            if (BattleWhole.Difference(happened, other) is { } told)
                tried.Wrong.Add($"{name}, step {step}, {what}, what happened: {told}");
            whole = BattleWhole.Of(kept);
            if (BattleWhole.Difference(whole, BattleWhole.Of(opened)) is { } after)
                tried.Wrong.Add($"{name}, step {step}, after {what}: {after}");
            if (tried.Wrong.Count > before)
                return;
            state = Written(opened, step % 2 == 0);
        }
    }

    // What of a state is there to be forgotten.
    static IEnumerable<(string What, bool Is)> Kept(BattleState state) =>
        [
            ("a banner", state.Banners.Count > 0), ("a plume", state.Plumes.Count > 0), ("a question", state.Answers.Count > 0), ("somebody called in", state.Summoned > 0), ("one a spell called", state.Fighters.Any(fighter => fighter.CalledWith is not null)), ("broken Armor", state.ArmorBreaks > 0),
            ("loot", state.Spoils.Loot.Count > 0), ("a companion", state.Fighters.Count(fighter => fighter is { Side: BattleSide.Party, SummonedBy: null }) > 1), ("a Standard", state.Fighters.Any(fighter => fighter.Passives.Count > 0)),
            ("a number", state.Fighters.Any(fighter => fighter.Number > 1)), ("one who fell", state.Fighters.Any(fighter => fighter.Sheet is { Hp: 0 })), ("a barrier", state.Fighters.Any(fighter => fighter.Barrier > 0)),
            ("lost points waiting", state.Fighters.Any(fighter => fighter.Waiting != WaitingLosses.None)), ("a lost turn", state.Fighters.Any(fighter => fighter.LastLostTurn > 0)), ("a skill that runs", state.Fighters.Any(fighter => fighter.Classes.Skills.Values.Any(skill => skill.Running))),
            ("Ki", state.Fighters.Any(fighter => fighter.Classes.Ki > 0)), ("Blood Supplies", state.Fighters.Any(fighter => fighter.Classes.BloodSupplies > 0)), ("something resting", state.Fighters.Any(fighter => fighter.Classes.Resting.Count > 0)),
            ("a charge", state.Fighters.Any(fighter => fighter.Tally.Charges.Count > 0)), ("something done once", state.Fighters.Any(fighter => fighter.Tally.Once.Count > 0)), ("a memory", state.Fighters.Any(fighter => fighter.Memory.History.Count > 0)),
            ("a spell again and again", state.Fighters.Any(fighter => fighter.Tally.CastsInARow > 1)), ("spells counted", state.Fighters.Any(fighter => fighter.Tally.CastsByElement.Count > 1)),
            ("points a spell took", state.Fighters.Any(fighter => fighter.Waiting.Spells > 0)), ("HP above the fixed maximum", state.Fighters.Any(fighter => fighter.Sheet?.Hp > fighter.MaxHp)),
            ("a blow counted down", state.Fighters.Any(fighter => fighter.Effects.Any(timed => timed.Effect is BattleEffect.Held { Hits: 1, Effect: DamageDealtPercent { Hits: 2 } }))),
            ("an aftermath", state.Fighters.Any(fighter => fighter.Effects.Any(timed => timed.Aftermath.Count > 0))),
            ("a barrier's company", state.Fighters.Any(fighter => fighter.Effects.Any(timed => timed.With is not null))),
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
