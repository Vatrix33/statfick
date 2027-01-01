using System.Reflection;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Records;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What a save holds of a battle (GM5 step A11; <see cref="BattleState"/>): nothing a battle, a fighter or one of their parts holds is
/// forgotten, whoever adds it. How a battle goes on is <see cref="BattleStatePlayTests"/>', what is broken <see cref="BattleStateCorrectedTests"/>'.
/// </summary>
public class BattleStateTests
{
    /// <summary>A kit the filled fighters' sheets are said to have.</summary>
    static readonly ClassKit SomeKit = Kit(new ArmorPercent { Amount = 5 });

    static BattleRules RulesOf(ClassKit kit, params BattleWeather[] kinds) => new(OldScenes.Rules.Items, OldScenes.Rules.Sheets)
    {
        Classes = _ => kit, Elements = BattleElementsRecordTests.Game,
        // What the data says of a kind and no more: whatever else a battle's weather gets has to be kept.
        Weather = id => kinds.FirstOrDefault(kind => kind.Id == id) is { } known ? new(known.Id, known.Name, known.Does) { Called = known.Called } : null,
    };

    /// <summary>A battle with a value of its own in every field, two fighters in it.</summary>
    static Battle Filled(ClassKit kit)
    {
        var filler = new BattleWhole.Filler { Given = { [typeof(ActorSheet)] = ActorSheetTests.Learned, [typeof(ClassKit)] = kit } };
        // The place's own is nobody's.
        var (sky, set) = ((BattleWeather)filler.Make(typeof(BattleWeather)) with { By = null, Ends = null }, (BattleWeather)filler.Make(typeof(BattleWeather)));
        var battle = new Battle(RulesOf(kit, sky, set), [Hero(), Foe()], () => 0.5);
        filler.Fill(battle);
        battle.TakeWeather(sky, set);
        foreach (var fighter in battle.Fighters)
            filler.Fill(fighter);
        return battle;
    }

    /// <summary>
    /// The guard: every field of a <see cref="Battle"/> and a <see cref="Fighter"/>, and of all they hold, is given a value no new battle
    /// has, and is there again after the way through a save; but for those <see cref="BattleWhole.Passing"/> names with a reason. If this
    /// fails for a field you added: write it in <see cref="Battle.ToState"/> and read it as the battle is opened, or name it there.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EverythingABattleHoldsIsThereAgain(bool binary)
    {
        var battle = Filled(SomeKit);
        var state = Through(battle.ToState(page: (BattlePage)BattleWhole.Filled(typeof(BattlePage))), binary);
        Assert.Null(BattleWhole.Difference(BattleWhole.Filled(typeof(BattlePage)), state.Page));
        Assert.Null(BattleWhole.Difference(battle, new Battle(battle.Rules, state, null)));
    }

    [Fact]
    public void TheGuardFillsEveryField()
    {
        var (battle, plain) = (Filled(SomeKit), new Battle(RulesOf(ClassKit.None), [Hero(), Foe()]));
        foreach (var (filled, other) in new (object, object)[] { (battle, plain), (battle.Fighters[0], new Fighter("", "", BattleSide.Party, new())) })
            Assert.All(BattleWhole.PartsOf(filled).Zip(BattleWhole.PartsOf(other)), pair => Assert.NotNull(BattleWhole.Difference(pair.First, pair.Second)));
        Assert.Contains("_plumes", BattleWhole.NamesOf(typeof(Battle)));
        Assert.Contains("Barrier", BattleWhole.NamesOf(typeof(Fighter)));
        // A name nobody has any more would let a new field of that name go by.
        Assert.All(BattleWhole.Passing.Keys, name => Assert.True(BattleWhole.Has(name), $"nothing is called {name} any more"));
    }

    static IEnumerable<Type> Parts => LibraryRecords.Types.Where(one => one.Key.StartsWith("battle.", StringComparison.Ordinal) && !one.Value.IsAbstract
        && !one.Key.StartsWith("battle.stage", StringComparison.Ordinal) && one.Key is not ("battle.status" or "battle.status.respite" or "battle.reaction" or "battle.weather")).Select(one => one.Value);

    /// <summary>Every part of a saved battle keeps every field it has: one without a <c>[Field]</c> is found here, of a lasting effect too.</summary>
    [Fact]
    public void EveryPartKeepsEveryFieldItHas()
    {
        Assert.InRange(Parts.Count(), 65, 200);
        foreach (var type in Parts)
        {
            // The classes a sheet has are asked again; EverythingABattleHoldsIsThereAgain sees that they are.
            var value = new BattleWhole.Filler { Given = { [typeof(ActorSheet)] = ActorSheetTests.Learned, [typeof(ClassKit)] = ClassKit.None } }.Make(type);
            Assert.True(BattleWhole.Difference(value, RecordSerializer.FromBinary(type, RecordSerializer.ToBinary(type, value))) is null,
                $"{type.Name}: {BattleWhole.Difference(value, RecordSerializer.FromBinary(type, RecordSerializer.ToBinary(type, value)))}");
            Assert.Null(BattleWhole.Difference(value, RecordSerializer.FromJson(type, RecordSerializer.ToJsonUtf8(type, value))));
        }
    }

    [Fact]
    public void EveryKindOfLastingEffectCanBeSaved()
    {
        var kinds = typeof(BattleEffect).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(BattleEffect)) && !type.IsAbstract).ToHashSet();
        // A status is saved as what the battle made of it.
        Assert.True(kinds.Remove(typeof(BattleEffect.Status)));
        Assert.Equal(kinds.Select(kind => kind.Name).Order(StringComparer.Ordinal),
            typeof(BattleEffect).GetCustomAttributes<SubtypeAttribute>().Select(subtype => subtype.Type.Name).Order(StringComparer.Ordinal));
    }

    /// <summary>None of a battle's parts is something a pack could have a file of: the editor doesn't offer them.</summary>
    [Fact]
    public void NoPartIsAPacksKind() => Assert.All(Parts.Append(typeof(BattleEffect)), type => Assert.True(type.IsDefined(typeof(NotAPackKindAttribute), inherit: false), type.Name));

    static BattleState Through(BattleState state, bool binary) => binary
        ? RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(state)) : RecordSerializer.FromJson<BattleState>(RecordSerializer.ToJson(state));

    [Fact]
    public void ABattlesStateDoesntChangeWithIt()
    {
        foreach (var (_, scene) in SeededPlay.Scenes(150))
        {
            var (rules, seed, draws) = (SeededPlay.RulesOf(scene), new System.Random(3), new System.Random(4));
            var battle = SeededPlay.Start(scene, rules, seed, draws.NextDouble);
            for (var part = 0; part < 4 && battle.Outcome is null; part++)
            {
                var state = battle.ToState();
                var was = BattleWhole.Of(state);
                for (var step = 0; step < 8 && battle.Outcome is null; step++)
                    SeededPlay.Choose(battle, seed).Do(battle);
                Assert.Null(BattleWhole.Difference(was, BattleWhole.Of(state)));
            }
        }
    }

    /// <summary>A battle that ends takes its banners down, not those of the state written before.</summary>
    [Fact]
    public void AStateKeepsItsBanners()
    {
        var state = Begun(Hero(), Foe()).Battle.ToState() with { Banners = new Dictionary<BattleSide, DefenseBanner> { [BattleSide.Party] = new(5, 6) } };
        var battle = Battle.Open(Rules, state, random: () => 0)!;
        var before = battle.ToState();
        battle.Find("foe")!.Sheet = battle.Find("foe")!.Sheet with { Hp = 1 };
        battle.Attack(battle.Find("foe")!);
        Assert.Equal((0, 1, 1), (battle.ToState().Banners.Count, before.Banners.Count, state.Banners.Count));
    }

    [Fact]
    public void AStatusKeepsItsStacksAndItsStrength()
    {
        var state = Begun(Hero(), Foe()).Battle.ToState();
        var saved = new BattleEffect.SavedStatus("chilled", 2, 1.5, 7) { Turns = 3, Strengthened = true };
        state = state with { Fighters = [state.Fighters[0], state.Fighters[1] with { Effects = [new("status:chilled", "Chilled", saved) { Ends = 4 }] }] };
        var battle = Battle.Open(ElementScenes.Rules, state)!;
        var chilled = ElementScenes.Status(battle.Find("foe")!, "chilled");
        Assert.Equal((2, 1.5, 7.0, 3, true), (chilled.Stacks, chilled.Strength, chilled.Amount, chilled.Turns, chilled.Strengthened));
        Assert.Equal(saved, battle.ToState().Fighters[1].Effects.Single().Effect);
    }

    [Fact]
    public void TheHerosSheetIsTheSavesAndTheOthersTheBattles()
    {
        var table = Begun(Hero(), Friend(), Foe());
        var state = table.Battle.ToState(["hero"]);
        Assert.Equal([null, table.Battle.Fighters[1].Sheet, table.Battle.Fighters[2].Sheet], state.Fighters.Select(fighter => fighter.Sheet));
        // Without it there is no battle; with it, it is the hero's as the save has it now.
        Assert.Null(Battle.Open(Rules, state));
        var sheet = table.Battle.Fighters[0].Sheet with { Hp = 7 };
        Assert.Same(sheet, Battle.Open(Rules, state, new Dictionary<string, ActorSheet> { ["hero"] = sheet })!.Find("hero")!.Sheet);
        Assert.All(table.Battle.ToState().Fighters, fighter => Assert.NotNull(fighter.Sheet));
    }

    [Fact]
    public void ABattleOpenedAgainDoesntStartAnewAndPays()
    {
        var table = Begun(Hero(), Foe());
        table.Battle.Find("foe")!.Sheet = table.Battle.Find("foe")!.Sheet with { Hp = 1 };
        var battle = Battle.Open(Rules, table.Battle.ToState(), random: () => 0)!;
        Assert.Throws<InvalidOperationException>(battle.Start);
        Assert.Equal((1, "hero"), (battle.Find("foe")!.Sheet.Hp, battle.Current!.Id));
        var happened = battle.Attack(battle.Find("foe")!);
        Assert.Contains(happened, one => one is Paid);
        Assert.Equal(BattleOutcome.Victory, battle.Outcome);
        Assert.True(battle.Spoils.Experience > 0);
    }

    [Fact]
    public void WithoutRandomNumbersABattleOpenedAgainOnlyShows()
    {
        var battle = Battle.Open(Rules, Begun(Hero(), Foe()).Battle.ToState())!;
        Assert.Throws<InvalidOperationException>(() => battle.Attack(battle.Find("foe")!));
    }

    [Fact]
    public void ABattleNotBegunCanBeSavedToo()
    {
        var battle = new Battle(Rules, [Hero(), Foe()], () => 0);
        var opened = Battle.Open(Rules, battle.ToState(), random: () => 0)!;
        Assert.Null(BattleWhole.Difference(battle, opened));
        Assert.Null(BattleWhole.Difference(battle.Start(), opened.Start()));
        Assert.Null(BattleWhole.Difference(battle, opened));
    }

    /// <summary>A Battle Standard has no classes to be asked for its passive, so that comes along.</summary>
    [Fact]
    public void AStandardStillHelpsItsSide()
    {
        var table = Begun(Hero(Skills(Does(Self(new RaiseStandard { HpPercent = 20, DamagePercent = 50 })))), Foe());
        table.Use();
        var opened = Battle.Open(table.Battle.Rules, Through(table.Battle.ToState(), binary: true), random: () => 0)!;
        var (was, now) = (table.Battle.Find("summon-1")!, opened.Find("summon-1")!);
        Assert.Single(was.Classes.Kit.Passives);
        Assert.Null(BattleWhole.Difference(was, now));
    }

    /// <summary>What the data says is asked anew: a status whose numbers another version of the game or a mod changed has the new ones.</summary>
    [Fact]
    public void AStatusHasTheNumbersTheDataHasNow()
    {
        var scene = new ElementScenes.Table(ElementScenes.Hero(), ElementScenes.Foe());
        scene.Lay(scene.Battle.Find("hero")!, scene.Battle.Find("foe")!, "burning");
        var state = Through(scene.Battle.ToState(), binary: true);
        Assert.Contains(state.Fighters[1].Effects, timed => timed.Effect is BattleEffect.SavedStatus { Id: "burning", Amount: 10 });
        var burning = scene.Battle.Rules.Elements.Statuses["burning"] with { Name = "Ablaze", MaxHpLossPercent = 9 };
        var rules = new BattleRules(scene.Battle.Rules.Items, scene.Battle.Rules.Sheets) { Elements = new BattleElements(new Dictionary<string, BattleStatus>(scene.Battle.Rules.Elements.Statuses) { ["burning"] = burning }, scene.Battle.Rules.Elements.Reactions) };
        var now = ElementScenes.Status(Battle.Open(rules, state)!.Find("foe")!, "burning");
        Assert.Equal((burning, 10.0), (now.Kind, now.Amount));
    }

    /// <summary>A state with something in every field and every kind of lasting effect: no battle's, for the layouts' fixture.</summary>
    internal static BattleState Every
    {
        get
        {
            var state = (BattleState)new BattleWhole.Filler { Given = { [typeof(ActorSheet)] = ActorSheetTests.Learned, [typeof(ClassKit)] = ClassKit.None } }.Make(typeof(BattleState));
            return state with { Fighters = [state.Fighters[0] with { Effects = [state.Fighters[0].Effects[0], .. LastingEffects().Select((effect, i) => new TimedEffect($"key {i}", "Effect", effect))] }] };
        }
    }

    // ---------- How large it is ----------

    /// <summary>Sixteen fighters of the old scenes with ten effects each, and a full log.</summary>
    internal static BattleState Large()
    {
        var scene = SeededPlay.Scenes(1).First(one => one.Name.StartsWith("battle-classes", StringComparison.Ordinal)).Scene;
        var battle = SeededPlay.Start(scene, SeededPlay.RulesOf(scene), new System.Random(1), () => 0.5);
        var state = battle.ToState(["player"]);
        var kinds = LastingEffects();
        var fighters = Enumerable.Range(0, 16).Select(i => (i == 0 ? state.Fighters[0] : state.Fighters[^1] with { Id = $"enemy-{i}", Number = i }) with
        {
            Effects = [.. Enumerable.Range(0, 10).Select(at => new TimedEffect($"key {i} {at}", "An effect", kinds[(i * 10 + at) % kinds.Count]) { Ends = 5, By = "player" })],
            DamageHistory = [.. Enumerable.Range(0, 30).Select(at => new DamageTaken("physical", at))],
        });
        return state with { Fighters = [.. fighters], Page = new() { Log = [.. Enumerable.Range(0, 200).Select(i => new LogLine(LineKind.Hit, $"Grey Wolf {i} hits You with its Fangs for {i} damage, and You bleed for 3 turns."))] } };
    }

    /// <summary>One of each kind of lasting effect a save can hold, every field filled.</summary>
    internal static IReadOnlyList<BattleEffect> LastingEffects() =>
        [.. typeof(BattleEffect).GetCustomAttributes<SubtypeAttribute>().Select(subtype => (BattleEffect)BattleWhole.Filled(subtype.Type))];

    [Fact]
    public void ALargeBattleIsSmall()
    {
        var state = Large();
        var (binary, json) = (RecordSerializer.ToBinary(state).Length, RecordSerializer.ToJsonUtf8(typeof(BattleState), state).Length);
        Assert.True(binary < 64 * 1024 && json < 256 * 1024, $"{binary} bytes, {json} as JSON");
    }
}
