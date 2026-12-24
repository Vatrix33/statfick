using System.Text.Json;
using Statventure.Core;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The items' kinds and the <c>effect</c> union's version 2 as records (GM3 step 8; Docs/Game/Arms.md, "How it works",
/// step 8): their fixtures for the layout guard (<see cref="LibraryRecordLayoutTests"/>: an artifact holding one of each of
/// the 126 effects, the game's masterwork artifact and a key item), the union's version-1 fixtures (GM2's races) read as
/// version 2 with every effect kept, the kinds as the editor and New entry see them, their name rules, and the catalogue's
/// order.
/// </summary>
public class ItemRecordTests
{
    /// <summary>One effect of each of the 126 kinds a race or an artifact can have (the union's version 2; the consumables' 27 are <see cref="ConsumableRecordTests"/>'), each field set (the oracle's first crafted label effect of each kind).</summary>
    internal static IReadOnlyList<Effect> OneOfEach() =>
        [.. ArtifactOracle.Cases("labels").EnumerateArray()
            .GroupBy(e => e.GetProperty("kind").GetString()!)
            .Select(g => OldEffects.FromOld(g.First(), g.Key))
            .OrderBy(e => Array.IndexOf(Effect.Types.Values.ToArray(), e.GetType()))];

    /// <summary>An artifact holding every effect, a ramp of two decimals, a price ramp and a shop offer.</summary>
    internal static ItemArtifact EveryEffect() => new()
    {
        Name = "every effect",
        Rarity = "masterwork",
        PriceSilver = 12000,
        PriceRamp = [900, 36000],
        Description = "Heals {amount}% and {amount2}.",
        Effects = OneOfEach(),
        Ramps =
        [
            new ItemArtifactRamp { Effect = 0, Ramp = new Dictionary<string, IReadOnlyList<double>> { ["amount"] = [1, 12] } },
            new ItemArtifactRamp { Effect = 40, Ramp = new Dictionary<string, IReadOnlyList<double>> { ["amount"] = [0.5, 4], ["strengthPercent"] = [50, 130] }, RampDecimals = 2 },
        ],
        ShopAvailable = false,
        AutomaticDrop = false,
        PlayerSellable = false,
        ShopOffer = new ItemShopOffer { RegionId = "north", SettlementId = "frosthold", CostItemId = "key-item-shadow-crystal", CostQuantity = 3 },
        Order = 860,
    };

    static string DataFolder => Path.Combine(RaceOracle.Engine, "Assets", "Data");

    [Fact]
    public void TheItemsFixturesExist()
    {
        var every = EveryEffect();
        Assert.Equal(Effect.Types.Values.Take(126), every.Effects.Select(e => e.GetType()));
        Assert.IsType<LowHpSummon>(every.Effects[40]);
        LibraryRecords.Ensure("every-effect", every);
        var table = LibraryRecords.Table("item.artifact", "every-effect", ".json").Select(e => e.Name).ToHashSet();
        Assert.Superset(Effect.Types.Keys.Take(126).Select(k => Effect.Prefix + k).Concat(["effect", "effect.turning-seasons.season", "effect.turning-seasons.timed", "item.artifact.ramp", "item.shop-offer"]).ToHashSet(), table);
        // The game's own: a masterwork artifact with its ramps, and a key item.
        var items = ItemDataTests.Committed();
        LibraryRecords.Ensure("second-wind-artifact", items.Artifacts["artifact-second-wind-artifact"]);
        LibraryRecords.Ensure("shadow-crystal", items.KeyItems["key-item-shadow-crystal"]);
        Assert.Equal(("effect", 2), LibraryRecords.Table("item.artifact", "second-wind-artifact", ".rec").Single(e => e.Name == "effect"));
    }

    /// <summary>
    /// GM2's races, written with the union at version 1 (the 23 types; <c>spell-cost-percent</c> and <c>spell-power-percent</c>
    /// at their version 1), read today as version 2 with every effect kept and the two grown kinds' new fields at their
    /// defaults (not limited by tier, summons, category or an excluded element), in both forms; written again, at the current version, 4.
    /// </summary>
    [Fact]
    public void TheVersion1EffectsReadAsVersion2()
    {
        foreach (var label in new[] { "goliath", "every-effect", "colour-titles" })
            foreach (var form in new[] { ".json", ".rec" })
            {
                var table = LibraryRecords.Table("race", label, form);
                Assert.Contains(("effect", 1), table);
                Assert.DoesNotContain(table, e => e.Name == "effect" && e.Version != 1);
            }
        var everyEffect = (Race)LibraryRecords.Load("race", "every-effect", ".rec");
        Assert.Contains(("effect.spell-cost-percent", 1), LibraryRecords.Table("race", "every-effect", ".json"));
        Assert.Contains(("effect.spell-power-percent", 1), LibraryRecords.Table("race", "every-effect", ".rec"));
        Assert.Equal(RaceRecordTests.EveryEffect().Passive.Effects.Select(e => RecordSerializer.ToJson(e.GetType(), e)),
            everyEffect.Passive.Effects.Select(e => RecordSerializer.ToJson(e.GetType(), e)));
        var cost = everyEffect.Passive.Effects.OfType<SpellCostPercent>().Single();
        Assert.Equal(new SpellCostPercent { Amount = 80, NamePrefix = "Dragonbreath", Element = "fire" }, cost with { Categories = [] });
        Assert.Equal((null, null, false, 0, ""), (cost.MinTier, cost.MaxTier, cost.SummonOnly, cost.Categories.Count, cost.ExcludeElement));
        var power = everyEffect.Passive.Effects.OfType<SpellPowerPercent>().Single();
        Assert.Equal((20.0, "nature", (double?)null, 0, ""), (power.Amount, power.Element, power.MaxTier, power.Categories.Count, power.ExcludeElement));
        var again = RecordSerializer.ToJson(typeof(Race), everyEffect);
        Assert.Contains("\"effect\": 4", again);
        Assert.Contains("\"effect.spell-cost-percent\": 2", again);
        Assert.Contains("\"effect.spell-power-percent\": 2", again);
        // The goliath as converted reads as the race converted today (its effects the same in either version).
        Assert.Equal(LibraryRecords.Json(typeof(Race), RaceOracle.FileRaces.Single(r => r.Id == "goliath").Race),
            LibraryRecords.Json(typeof(Race), (Race)LibraryRecords.Load("race", "goliath", ".rec")));
    }

    /// <summary>The two kinds as the editor sees them: their names, folders and fields in order; the rarity a select of the seven; the shop offer the forge's fields.</summary>
    [Fact]
    public void TheItemKindsAreKindsOfTheGamesData()
    {
        var artifact = RecordShape.Of(typeof(ItemArtifact));
        Assert.Equal(("item.artifact", "Artifact", "data/items/artifacts", true), (artifact.Name, artifact.DisplayName, artifact.Folder, artifact.IsPackKind));
        Assert.Equal(["name", "rarity", "priceSilver", "priceRamp", "description", "effects", "ramps", "shopAvailable", "automaticDrop", "catalogueAvailable",
            "playerSellable", "droppable", "shopOffer", "order"], artifact.Fields.Select(f => f.JsonName));
        var keyItem = RecordShape.Of(typeof(ItemKeyItem));
        Assert.Equal(("item.key-item", "Key item", "data/items/key-items", true), (keyItem.Name, keyItem.DisplayName, keyItem.Folder, keyItem.IsPackKind));
        Assert.Equal(["name", "rarity", "description", "priceSilver", "catalogueAvailable", "playerSellable", "droppable", "automaticDrop", "order"],
            keyItem.Fields.Select(f => f.JsonName));
        Assert.Equal(ItemNames.Rarities, artifact.Field("rarity")!.Choices);
        Assert.Equal(ItemNames.Rarities, keyItem.Field("rarity")!.Choices);
        // The artifact's shop offer has the forge masterwork's fields (GM6 may fold the two).
        var offer = RecordShape.Of(typeof(ItemShopOffer));
        Assert.Equal(RecordShape.Of(typeof(ForgeShopOffer)).Fields.Select(f => (f.JsonName, f.Value.ToString())), offer.Fields.Select(f => (f.JsonName, f.Value.ToString())));
        // Every flag the old loaders read with "!== false" is true when absent.
        Assert.All(new[] { "shopAvailable", "automaticDrop", "catalogueAvailable", "playerSellable", "droppable" }, f => Assert.Equal(true, artifact.Field(f)!.Default));
        Assert.All(new[] { "catalogueAvailable", "playerSellable", "droppable", "automaticDrop" }, f => Assert.Equal(true, keyItem.Field(f)!.Default));
    }

    /// <summary>The name rules (the old ids' starts): one segment, the kind's start and more.</summary>
    [Fact]
    public void TheItemsAreNamedByTheOldIds()
    {
        Assert.Equal("data/items/artifacts/artifact-x", ItemNames.ArtifactPath("artifact-x"));
        Assert.Equal("data/items/key-items/key-item-x", ItemNames.KeyItemPath("key-item-x"));
        foreach (var bad in new[] { "x", "artifact-", "artifact-a/b", "key-item-x", "Artifact-x", "" })
            Assert.Throws<ArgumentException>(() => ItemNames.ArtifactPath(bad));
        foreach (var bad in new[] { "x", "key-item-", "key-item-a/b", "artifact-x" })
            Assert.Throws<ArgumentException>(() => ItemNames.KeyItemPath(bad));
        var rule = ArtifactNameRule.Instance;
        Assert.Equal("artifact-x", rule.NameOf(ItemNames.ArtifactsFolder, "data/items/artifacts/artifact-x"));
        Assert.Null(rule.NameOf(ItemNames.ArtifactsFolder, "data/items/artifacts/x"));
        Assert.Null(rule.NameOf(ItemNames.ArtifactsFolder, "data/items/artifacts/deeper/artifact-x"));
        Assert.Null(rule.NameOf(ItemNames.ArtifactsFolder, "data/items/key-items/artifact-x"));
        Assert.Equal("key-item-x", KeyItemNameRule.Instance.NameOf(ItemNames.KeyItemsFolder, "data/items/key-items/key-item-x"));
        Assert.Null(KeyItemNameRule.Instance.NameOf(ItemNames.KeyItemsFolder, "data/items/key-items/x"));
    }

    /// <summary>
    /// The catalogue's order: by <c>order</c>, the same number by id (ordinal), whatever the paths' order; only the entries
    /// directly in each folder with its start; an entry there of another kind the data's own refusal (the checks' reading
    /// passes it over).
    /// </summary>
    [Fact]
    public void TheCatalogueIsInTheItemsOrderThenByTheirIds()
    {
        using var folder = new ScratchFolder();
        void Write(string path, object record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[path])!);
            File.WriteAllText(folder[path], RecordSerializer.ToJson(record.GetType(), record));
        }
        ItemArtifact A(string name, int order) => new() { Name = name, Rarity = "rare", Order = order };
        Write("data/items/artifacts/artifact-a.json", A("A", 30));
        Write("data/items/artifacts/artifact-b.json", A("B", 10));
        Write("data/items/artifacts/artifact-c-2.json", A("C2", 20));
        Write("data/items/artifacts/artifact-c-10.json", A("C10", 20));
        Write("data/items/artifacts/artifact-d.json", A("D", -5));
        Write("data/items/artifacts/deeper/artifact-e.json", A("E", 0));
        Write("data/items/artifacts/f.json", A("F", 0));
        Write("data/items/key-items/key-item-z.json", new ItemKeyItem { Name = "Z", Order = 20 });
        Write("data/items/key-items/key-item-y.json", new ItemKeyItem { Name = "Y", Order = 20 });
        using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
        {
            var items = ItemCatalogue.Load(data);
            Assert.Equal(["artifact-d", "artifact-b", "artifact-c-10", "artifact-c-2", "artifact-a"], items.Artifacts.Keys);
            Assert.Equal(["D", "B", "C10", "C2", "A"], items.Artifacts.Values.Select(a => a.Name));
            Assert.Equal(["key-item-y", "key-item-z"], items.KeyItems.Keys);
        }
        Write("data/items/artifacts/artifact-z.json", new ItemKeyItem { Name = "Not an artifact" });
        using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
        {
            Assert.Contains("not item.artifact", Assert.Throws<DataFileException>(() => ItemCatalogue.Load(data)).Message);
            Assert.Equal(["artifact-d", "artifact-b", "artifact-c-10", "artifact-c-2", "artifact-a"], ItemCatalogue.Read(data).Artifacts.Keys);
        }
    }

    /// <summary>
    /// The ramps' own shape (the old effect held its ramp, the record's list names the effect by its place): a ramp of an
    /// effect the artifact has, one an effect, of the fields the old ramp took with two numbers each, rounding to 1 or 2
    /// decimals; on a masterwork artifact only, as the price ramp of two whole prices.
    /// </summary>
    [Fact]
    public void TheRampsAreOfTheArtifactsEffects()
    {
        string[] Problems(ItemArtifact artifact) => [.. RecordChecks.Check(artifact).Select(p => p.ToString())];
        ItemArtifactRamp Ramp(int effect, string field = "amount", double[]? pair = null, double? decimals = null) =>
            new() { Effect = effect, Ramp = new Dictionary<string, IReadOnlyList<double>> { [field] = pair ?? [1, 2] }, RampDecimals = decimals };
        var good = ItemDataTests.Committed().Artifacts["artifact-second-wind-artifact"];
        Assert.True(good.Levelled);
        Assert.Empty(Problems(good));
        var one = good with { Ramps = [Ramp(0)] };
        Assert.Empty(Problems(one));
        Assert.Equal(["no effect 1: the artifact's effects are numbered from 0 to 0 (at $.ramps[0].effect)"], Problems(one with { Ramps = [Ramp(1)] }));
        Assert.Equal(["no effect -1: the artifact's effects are numbered from 0 to 0 (at $.ramps[0].effect)"], Problems(one with { Ramps = [Ramp(-1)] }));
        Assert.Equal(["effect 0 has a ramp already (at $.ramps[1].effect)"], Problems(one with { Ramps = [Ramp(0), Ramp(0, "strengthPercent")] }));
        Assert.Equal(["a ramp ramps amount or strengthPercent, not \"turns\" (at $.ramps[0].ramp[\"turns\"])"], Problems(one with { Ramps = [Ramp(0, "turns")] }));
        foreach (var pair in new[] { new double[] { 1 }, [1, 2, 3], [1, double.NaN], [double.PositiveInfinity, 2] })
            Assert.Equal(["a ramp gives its field's values at Levels 1 and 80: two numbers (at $.ramps[0].ramp[\"amount\"])"], Problems(one with { Ramps = [Ramp(0, pair: pair)] }));
        Assert.Empty(Problems(one with { Ramps = [Ramp(0, decimals: 2)] }));
        Assert.Empty(Problems(one with { Ramps = [Ramp(0, decimals: 1)] }));
        foreach (var decimals in new[] { 0, 3, 1.5 })
            Assert.Equal([$"a ramp rounds to 1 or 2 decimals, not {decimals.ToString(System.Globalization.CultureInfo.InvariantCulture)} (at $.ramps[0].rampDecimals)"],
                Problems(one with { Ramps = [Ramp(0, decimals: decimals)] }));
        // Only a masterwork artifact ramps.
        Assert.Equal(["only a masterwork artifact has level ramps (at $.ramps)"], Problems(one with { Rarity = "legendary", PriceRamp = null }));
        Assert.Equal(["only a masterwork artifact has a price ramp (at $.priceRamp)"], Problems(one with { Rarity = "legendary", Ramps = [] }));
        foreach (IReadOnlyList<double> price in new double[][] { [1], [1, 2, 3], [1.5, 2], [-100, 200] })
            Assert.Equal(["a price ramp is two whole numbers of silver, 0 or more: the prices at Levels 1 and 80 (at $.priceRamp)"], Problems(one with { PriceRamp = price }));
    }

    /// <summary>
    /// What the oracle's five masterwork artifacts don't reach of <c>masterworkArtifactAt</c>: a falling price ramp stops at 0
    /// (<c>Math.max(0, …)</c>); a ramp's decimals of 0 or not set round to one (<c>rampDecimals || 1</c>).
    /// </summary>
    [Fact]
    public void AFallingPriceStopsAtNothingAndNoDecimalsAreOne()
    {
        var second = ItemDataTests.Committed().Artifacts["artifact-second-wind-artifact"];
        var falling = second with { PriceRamp = [36000, 2000] };
        Assert.Equal([36000.0, 2000, 0, 0], new[] { 1, 80, 120, 200 }.Select(level => MasterworkArtifacts.At("artifact-x", falling, level).Artifact.PriceSilver));
        var fine = second with { Ramps = [second.Ramps[0] with { Ramp = new Dictionary<string, IReadOnlyList<double>> { ["amount"] = [3.33, 9.17] } }] };
        double AmountAt(ItemArtifact artifact, int level) => ((LowHpTurnStartHealPercent)MasterworkArtifacts.At("artifact-x", artifact, level).Artifact.Effects[0]).Amount;
        Assert.Equal(3.3, AmountAt(fine, 1));
        Assert.Equal(3.33, AmountAt(fine with { Ramps = [fine.Ramps[0] with { RampDecimals = 2 }] }, 1));
        Assert.Equal(3.3, AmountAt(fine with { Ramps = [fine.Ramps[0] with { RampDecimals = 0 }] }, 1));
        Assert.Equal("artifact-x-lv80", MasterworkArtifacts.At("artifact-x", fine, 80).Id);
    }

    /// <summary>
    /// An effect's numbers are finite (the old loader's <c>Number.isFinite</c>): an infinite or NaN amount, Mana share or
    /// summon's strength is refused at its field. JSON can't write either; a mod made in code or a binary record can.
    /// </summary>
    [Fact]
    public void AnEffectsNumbersAreFinite()
    {
        string[] Problems(ItemArtifact artifact) => [.. RecordChecks.Check(artifact).Select(p => p.ToString())];
        var second = ItemDataTests.Committed().Artifacts["artifact-second-wind-artifact"];
        var plain = second with { Rarity = "rare", PriceRamp = null, Ramps = [] };
        Assert.Empty(Problems(plain with { Effects = [new StatFlat { Target = "luck", Amount = 3 }, new KillRestorePercent { Amount = 5, Mana = 2 }] }));
        foreach (var bad in new[] { double.PositiveInfinity, double.NegativeInfinity, double.NaN })
        {
            Assert.Equal(["the amount is a number (at $.effects[0].amount)", "the mana is a number (at $.effects[1].mana)"],
                Problems(plain with { Effects = [new StatFlat { Target = "luck", Amount = bad }, new KillRestorePercent { Amount = 5, Mana = bad }] }));
        }
    }

    /// <summary>A key item's checks: a name, and a price of whole silver (the old loader's refusals; the rest are the record's own form).</summary>
    [Fact]
    public void AKeyItemNeedsANameAndAWholePrice()
    {
        string[] Problems(ItemKeyItem item) => [.. RecordChecks.Check(item).Select(p => p.ToString())];
        var good = new ItemKeyItem { Name = "Gem", Rarity = "rare", PriceSilver = 0 };
        Assert.Empty(Problems(good));
        Assert.Equal(["the key item has no name (at $.name)"], Problems(good with { Name = " \t" }));
        foreach (var price in new[] { -1, 2.5, double.NaN, double.PositiveInfinity })
            Assert.Single(Problems(good with { PriceSilver = price }), p => p.EndsWith("(at $.priceSilver)", StringComparison.Ordinal));
        Assert.Equal("Gem", KeyItemLoading.Load(good with { Name = "  Gem " }).Name);
    }
}
