using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The kinds "Status" and "Reaction" (GM5 step A6): their fixtures and checks, the catalogue over them, and that the game's
/// thirteen statuses and twelve reactions say what the approved list says
/// (Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md; SP14, SP16).
/// </summary>
public class BattleElementsRecordTests
{
    internal static VirtualFileSystem Shipped() => new([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);

    /// <summary>The game's own statuses and reactions, from the repo's data.</summary>
    internal static BattleElements Game => LazyGame.Value;

    static readonly Lazy<BattleElements> LazyGame = new(() =>
    {
        using var data = Shipped();
        return BattleElements.Load(data);
    });

    static BattleStatus EveryStatus() => new()
    {
        Name = "Every field", Element = "ice", Helps = true, MostStacks = 4, Effects = [.. BattleStatus.Kinds.OrderBy(kind => kind.Name, StringComparer.Ordinal).Select(kind => kind switch
        {
            _ when kind == typeof(StatPercent) => new StatPercent { Target = "speed", Amount = -10 },
            _ when kind == typeof(StatPermanentPercent) => new StatPermanentPercent { Target = "luck", Amount = 5 },
            _ when kind == typeof(DefensePercent) => new DefensePercent { Target = "armor", Amount = -8 },
            _ when kind == typeof(DefensePermanentPercent) => new DefensePermanentPercent { Target = "evasion", Amount = 3 },
            _ => (Effect)Activator.CreateInstance(kind)!,
        })],
        EachTurn = BattleStatus.Healing, MaxHpLossPercent = 2.5, CasterHealPercent = 50, ActionPoints = 1, Stuns = true, HoldsFast = true, FixedTurns = 2, Becomes = "frozen",
        Respite = new() { Name = "Thawed", Statuses = ["chilled", "frozen"], Turns = 3 }, Order = 70,
    };

    static BattleReaction EveryReaction() => new()
    {
        Name = "Every field", Element = "dark", Statuses = ["exposed", "hexed"], DamagePercent = 15, DamagePer = BattleReaction.Stack, MostDamagePercent = 40, Ends = true,
        EndsOnAllies = true, ActionPoints = 1, Effects = [new WeaponHitPercent { Amount = -30 }], Turns = 2, Certain = "rooted", Feeds = "chilled", MoreStacks = 1, Spreads = true,
        OthersPercent = 50, StruckGet = "shocked", DealsRest = true, CasterHealPercent = 30, Order = 90,
    };

    [Fact]
    public void TheKindsFixturesExist()
    {
        LibraryRecords.Ensure("every-field", EveryStatus());
        LibraryRecords.Ensure("every-field", EveryReaction());
        LibraryRecords.Ensure("chilled", Game.Statuses["chilled"]);
        LibraryRecords.Ensure("steam", Game.Reactions["steam"]);
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Equal(LibraryRecords.Json(typeof(BattleStatus), EveryStatus()), LibraryRecords.Json(typeof(BattleStatus), LibraryRecords.Load("battle.status", "every-field", form)));
            Assert.Equal(LibraryRecords.Json(typeof(BattleReaction), EveryReaction()), LibraryRecords.Json(typeof(BattleReaction), LibraryRecords.Load("battle.reaction", "every-field", form)));
        }
    }

    [Fact]
    public void TheKindsAreKindsOfTheGamesData()
    {
        void Kind(Type type, string name, string display, string folder, params string[] fields)
        {
            var shape = RecordShape.Of(type);
            Assert.Equal((name, display, folder, true), (shape.Name, shape.DisplayName, shape.Folder, shape.IsPackKind));
            Assert.Equal(fields, shape.Fields.Select(field => field.JsonName));
        }
        Kind(typeof(BattleStatus), "battle.status", "Status", "data/battle/statuses", "name", "element", "helps", "mostStacks", "effects", "eachTurn", "maxHpLossPercent",
            "casterHealPercent", "actionPoints", "stuns", "holdsFast", "fixedTurns", "becomes", "respite", "order");
        Kind(typeof(BattleReaction), "battle.reaction", "Reaction", "data/battle/reactions", "name", "element", "statuses", "damagePercent", "damagePer", "mostDamagePercent",
            "ends", "endsOnAllies", "actionPoints", "effects", "turns", "certain", "feeds", "moreStacks", "spreads", "othersPercent", "struckGet", "dealsRest", "casterHealPercent", "order");
        foreach (var type in new[] { typeof(BattleStatus), typeof(BattleReaction) })
            Assert.Equal(ForgeNames.Elements, RecordShape.Of(type).Field("element")!.Choices);
        Assert.Equal(["nothing", "damage", "healing"], RecordShape.Of(typeof(BattleStatus)).Field("eachTurn")!.Choices);
        Assert.Equal(["hit", "status", "stack"], RecordShape.Of(typeof(BattleReaction)).Field("damagePer")!.Choices);
        Assert.Null(RecordShape.Of(typeof(BattleStatusRespite)).Folder);
    }

    static string[] Problems(object record) => [.. RecordChecks.Check(record).Select(problem => problem.ToString())];

    [Fact]
    public void AStatusIsOneAFighterCanBear()
    {
        var good = new BattleStatus { Name = "Damp", MostStacks = 3, Effects = [new DefensePercent { Target = "armor", Amount = -8 }] };
        Assert.Empty(Problems(good));
        Assert.Equal(["the status has no name (at $.name)"], Problems(good with { Name = " " }));
        Assert.Equal(["one has 1 stack of it or more (at $.mostStacks)"], Problems(good with { MostStacks = 0 }));
        // Two of what is handed in: the larger stays, so there are no stacks of it.
        foreach (var each in new[] { "damage", "healing" })
        {
            Assert.Equal(["what a spell hands in doesn't stack: the larger stays (at $.mostStacks)"], Problems(good with { EachTurn = each }));
            Assert.Empty(Problems(good with { EachTurn = each, MostStacks = 1 }));
        }
        Assert.Equal(["it lasts 1 turn or more (at $.fixedTurns)"], Problems(good with { FixedTurns = 0 }));
        Assert.Empty(Problems(good with { FixedTurns = 1 }));
        foreach (var bad in new[] { -1, double.NaN, double.PositiveInfinity })
        {
            Assert.Single(Problems(good with { MaxHpLossPercent = bad }), problem => problem.EndsWith("(at $.maxHpLossPercent)", StringComparison.Ordinal));
            Assert.Single(Problems(good with { CasterHealPercent = bad }), problem => problem.EndsWith("(at $.casterHealPercent)", StringComparison.Ordinal));
            Assert.Single(Problems(good with { ActionPoints = bad }), problem => problem.EndsWith("(at $.actionPoints)", StringComparison.Ordinal));
        }
        // A stun that waits for a turn never ends.
        Assert.Single(Problems(good with { Stuns = true, ActionPoints = 1 }), problem => problem.EndsWith("(at $.stuns)", StringComparison.Ordinal));
        Assert.Empty(Problems(good with { Stuns = true }));
        // A stack only changes numbers: neither a race's effect, nor a poison, a barrier, an immunity or what acts at once.
        foreach (var effect in new Effect[] { new PoisonDot { Amount = 5 }, new RootAp { Amount = 1 } })
            Assert.Equal([$"{effect.Type} does more than change a number: a stack can't hold it (at $.effects[0])"], Problems(good with { Effects = [effect] }));
        Assert.Equal(["stat-flat is an effect of a race or of what is worn: it can't be put on somebody for a while (at $.effects[0])"],
            Problems(good with { Effects = [new StatFlat { Target = "luck", Amount = 5 }] }));
        Assert.EndsWith("(at $.effects[1].target)", Assert.Single(Problems(good with { Effects = [good.Effects[0], new StatPercent { Target = "charm", Amount = 5 }] })));
        Assert.Subset(AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key).ToHashSet(), BattleStatus.Kinds.ToHashSet());

        var respite = new BattleStatusRespite { Name = "Thawed", Statuses = ["chilled"] };
        Assert.Empty(Problems(good with { Respite = respite }));
        Assert.Equal(["the respite has no name (at $.respite.name)"], Problems(good with { Respite = respite with { Name = "" } }));
        Assert.Equal(["a respite is from a status at least (at $.respite.statuses)"], Problems(good with { Respite = respite with { Statuses = [] } }));
        Assert.Equal(["it lasts 1 turn or more (at $.respite.turns)"], Problems(good with { Respite = respite with { Turns = 0 } }));
    }

    [Fact]
    public void AReactionDoesWhatItCan()
    {
        var good = new BattleReaction { Name = "Hiss", Statuses = ["burning"], DamagePercent = 10 };
        Assert.Empty(Problems(good));
        Assert.Equal(["the reaction has no name (at $.name)"], Problems(good with { Name = "" }));
        foreach (var bad in new[] { -1, double.NaN, double.PositiveInfinity })
            foreach (var (reaction, field) in new[]
            {
                (good with { DamagePercent = bad }, "damagePercent"), (good with { MostDamagePercent = bad }, "mostDamagePercent"), (good with { ActionPoints = bad }, "actionPoints"),
                (good with { OthersPercent = bad }, "othersPercent"), (good with { CasterHealPercent = bad }, "casterHealPercent"),
            })
                Assert.Single(Problems(reaction), problem => problem.EndsWith($"(at $.{field})", StringComparison.Ordinal));
        Assert.Equal(["it lasts 1 turn or more (at $.turns)"], Problems(good with { Turns = 0 }));
        var feeding = good with { DamagePercent = 0, Feeds = "chilled", MoreStacks = 1 };
        Assert.Empty(Problems(feeding));
        Assert.Equal(["a status that is fed gets 1 stack more at least, and no other does (at $.moreStacks)"], Problems(feeding with { MoreStacks = 0 }));
        Assert.Equal(["a status that is fed gets 1 stack more at least, and no other does (at $.moreStacks)"], Problems(good with { MoreStacks = 1 }));
        Assert.Equal(["a reaction that feeds a status comes after the hit: it makes that no larger (at $.damagePercent)"], Problems(feeding with { DamagePercent = 5 }));
        // What it leaves lasts: a poison may, a root's one loss may not.
        Assert.Empty(Problems(good with { Effects = [new PoisonDot { Amount = 5 }] }));
        Assert.Equal(["root-ap acts at once: what a reaction leaves lasts for turns (at $.effects[0])"], Problems(good with { Effects = [new RootAp { Amount = 1 }] }));
    }

    /// <summary>
    /// The approved list, field by field: what each status and reaction is.
    /// </summary>
    [Fact]
    public void TheGamesAreTheApprovedOnes()
    {
        static string Effects(IEnumerable<Effect> effects) => string.Join(", ", effects.Select(effect => effect switch
        {
            StatPercent stat => $"{stat.Target} {stat.Amount}",
            DefensePercent defence => $"{defence.Target} {defence.Amount}",
            WeaponHitPercent hit => $"weapon hit {hit.Amount}",
            IncomingSpellDamagePercent { Element: "" } spells => $"spell damage taken {spells.Amount}",
            OutgoingAttackDamagePercent { AttackKinds.Count: 0 } damage => $"damage dealt {damage.Amount}",
            HealingReceivedPercent healing => $"healing received {healing.Amount}",
            _ => effect.ToString(),
        }));
        static string Said(params (bool Is, string Says)[] said) => string.Join("; ", said.Where(one => one.Is).Select(one => one.Says));
        string Status(BattleStatus status) => Said((true, $"{status.Name}: {status.Element}"), (status.Helps, "helps"), (status.MostStacks != 1, $"{status.MostStacks} stacks"),
            (status.Effects.Count > 0, Effects(status.Effects)), (status.EachTurn != "nothing", $"{status.EachTurn} each turn"), (status.MaxHpLossPercent != 0, $"loses {status.MaxHpLossPercent} % of maximum HP"),
            (status.CasterHealPercent != 0, $"heals the caster by {status.CasterHealPercent} %"), (status.ActionPoints != 0, $"{status.ActionPoints} AP"), (status.Stuns, "stuns"), (status.HoldsFast, "holds fast"),
            (status.FixedTurns is not null, $"always {status.FixedTurns} turn"), (status.Becomes is not null, $"becomes {status.Becomes}"),
            (status.Respite is not null, $"then {status.Respite?.Turns} turn without {string.Join('+', status.Respite?.Statuses ?? [])}, \"{status.Respite?.Name}\""));
        string Reaction(BattleReaction reaction) => Said((true, $"{reaction.Name}: {reaction.Element} on {(reaction.Statuses.Count == 0 ? "any" : string.Join('+', reaction.Statuses))}"),
            (reaction.DamagePercent != 0, $"+{reaction.DamagePercent} % per {reaction.DamagePer}"), (reaction.MostDamagePercent is not null, $"most {reaction.MostDamagePercent} %"), (reaction.Ends, "ends"),
            (reaction.EndsOnAllies, "ends on allies"), (reaction.ActionPoints != 0, $"{reaction.ActionPoints} AP"), (reaction.Effects.Count > 0, $"{Effects(reaction.Effects)} for {reaction.Turns} turn"),
            (reaction.Certain is not null, $"certain {reaction.Certain}"), (reaction.Feeds is not null, $"{reaction.Feeds} +{reaction.MoreStacks}"), (reaction.Spreads, "spreads"),
            (reaction.OthersPercent != 0, $"{reaction.OthersPercent} % to others"), (reaction.StruckGet is not null, $"all struck get {reaction.StruckGet}"), (reaction.DealsRest, "deals the rest"),
            (reaction.CasterHealPercent != 0, $"heals the caster by {reaction.CasterHealPercent} %"));

        Assert.Equal(
            ["exposed Exposed: basic; 3 stacks; spell damage taken 5",
             "burning Burning: fire; damage each turn",
             "soaked Soaked: water; speed -10, evasion -10",
             "cracked Cracked: earth; 3 stacks; armor -8",
             "off-balance Off-Balance: wind; evasion -15, weapon hit -15",
             "shocked Shocked: lightning; 2 AP",
             "chilled Chilled: ice; 3 stacks; speed -10; becomes frozen",
             "frozen Frozen: ice; speed -30; stuns; always 1 turn; then 1 turn without chilled, \"Thawed\"",
             "blessed Blessed: holy; helps; healing each turn",
             "hexed Hexed: dark; 3 stacks; damage dealt -5",
             "rooted Rooted: nature; evasion -50; holds fast",
             "withered Withered: death; healing received -30",
             "bleeding Bleeding: blood; loses 3 % of maximum HP; heals the caster by 50 %"],
            Game.Statuses.Select(status => $"{status.Key} {Status(status.Value)}"));
        Assert.Equal(
            ["resonance Resonance: basic on any; +10 % per status; most 30 %",
             "melt Melt: fire on chilled+frozen; +40 % per hit; ends",
             "steam Steam: water on burning; ends; ends on allies; weapon hit -30 for 1 turn; deals the rest",
             "topple Topple: earth on off-balance; +30 % per hit; ends; 2 AP",
             "wildfire Wildfire: wind on burning; spreads",
             "electrocute Electrocute: lightning on soaked; 50 % to others; all struck get shocked",
             "flash-freeze Flash Freeze: ice on soaked; ends; chilled +1",
             "purify Purify: holy on hexed+withered; +30 % per hit; ends; ends on allies",
             "devour Devour: dark on exposed; +15 % per stack; ends",
             "overgrowth Overgrowth: nature on cracked; certain rooted",
             "exsanguinate Exsanguinate: death on bleeding; ends; deals the rest",
             "blood-harvest Blood Harvest: blood on withered; heals the caster by 30 %"],
            Game.Reactions.Select(reaction => $"{reaction.Key} {Reaction(reaction.Value)}"));
        Assert.Equal(ForgeNames.Elements, Game.Statuses.Values.Select(status => status.Element).Distinct());
        Assert.Equal(ForgeNames.Elements, Game.Reactions.Values.Select(reaction => reaction.Element));
        Assert.Equal(Enumerable.Range(1, 13).Select(i => i * 10), Game.Statuses.Values.Select(status => status.Order));
        Assert.Equal(Enumerable.Range(1, 12).Select(i => i * 10), Game.Reactions.Values.Select(reaction => reaction.Order));
    }

    /// <summary>
    /// In their order, then by id; an entry that doesn't read, or that names a status there isn't, keeps out only itself and what
    /// names it (GM6-P6; the game's own loading refuses it).
    /// </summary>
    [Fact]
    public void OneBadEntryKeepsOnlyItselfOut()
    {
        using var folder = new ScratchFolder();
        void Text(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[path])!);
            File.WriteAllText(folder[path], text);
        }
        void Write(string path, object record) => Text($"data/battle/{path}.json", RecordSerializer.ToJson(record.GetType(), record));
        foreach (var (name, order) in new[] { ("b", 20), ("a", 20), ("c", 10) })
        {
            Write($"statuses/{name}", new BattleStatus { Name = name, Order = order });
            Write($"reactions/{name}", new BattleReaction { Name = name, Statuses = [name], Order = order });
        }
        void Whole(BattleElements elements)
        {
            Assert.Equal(["c", "a", "b"], elements.Statuses.Keys);
            Assert.Equal(["c", "a", "b"], elements.Reactions.Keys);
        }
        using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            Whole(BattleElements.Load(data));
        void OnlyOut(string refusal, params string[] paths)
        {
            using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            {
                Assert.Contains(refusal, Assert.Throws<DataFileException>(() => BattleElements.Load(data)).Message);
                Whole(BattleElements.Read(data));
            }
            foreach (var path in paths)
                File.Delete(folder[$"data/battle/{path}.json"]);
        }
        Text("data/battle/statuses/d.json", "{ \"$types\": { \"battle.status\": 1 }, \"name\": 5 }");
        OnlyOut("statuses/d", "statuses/d");
        Write("reactions/d", new BattleStatus { Name = "Not a reaction" });
        OnlyOut("not battle.reaction", "reactions/d");
        var status = new BattleStatus { Name = "d" };
        Write("statuses/d", status with { Becomes = "e" });
        OnlyOut("no status \"e\"", "statuses/d");
        Write("statuses/d", status with { Respite = new() { Name = "Rest", Statuses = ["a", "e"] } });
        OnlyOut("no status \"e\"", "statuses/d");
        // One that is left out takes with it what names it, and that what names that.
        Write("statuses/d", status with { Becomes = "e" });
        Write("statuses/e", status with { Becomes = "f" });
        Write("reactions/d", new BattleReaction { Name = "d", Statuses = ["a", "d"] });
        OnlyOut("no status \"f\"", "statuses/d", "statuses/e", "reactions/d");
        var reaction = new BattleReaction { Name = "d" };
        foreach (var bad in new[] { reaction with { Statuses = ["a", "e"] }, reaction with { Certain = "e" }, reaction with { Feeds = "e" }, reaction with { StruckGet = "e" } })
        {
            Write("reactions/d", bad);
            OnlyOut("no status \"e\"", "reactions/d");
        }
        // A battle whose data has neither folder has none.
        using (var empty = new ScratchFolder())
        using (var data = new VirtualFileSystem([Mount.Folder(empty.Root)]))
            Assert.Empty(BattleElements.Load(data).Statuses);
        Assert.Empty(BattleElements.None.Reactions);
    }
}

/// <summary>The game's own statuses' and reactions' files.</summary>
public class BattleElementsFilesTests
{
    /// <summary>Each passes the checks, the statuses it names are there, and it is written as the editor writes it.</summary>
    [Fact]
    public void EachIsSoundAndWrittenAsTheEditorDoes()
    {
        using var data = BattleElementsRecordTests.Shipped();
        var lookup = TestLooks.Lookup(data);
        void File<T>(string folder, string id, T entry) where T : notnull
        {
            Assert.Empty(RecordChecks.Check(entry, data, lookup));
            var path = Path.Combine(RaceOracle.Engine, "Assets", "Data", folder, id + ".json");
            Assert.Equal(RecordSerializer.ToJson(typeof(T), entry), System.IO.File.ReadAllText(path));
        }
        foreach (var (id, status) in BattleElementsRecordTests.Game.Statuses)
            File(BattleStatus.Folder, id, status);
        foreach (var (id, reaction) in BattleElementsRecordTests.Game.Reactions)
            File(BattleReaction.Folder, id, reaction);
    }
}
