using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The artifacts' and key items' rules against the old game's (GM3 step 8, GM3-P56; Docs/Game/Arms.md, "How it works",
/// step 8), as the <c>artifact-rules</c> oracle measured them: the catalogue as the old loaders made it, the effects'
/// labels (the 85 artifacts', the 37 masterworks', every kind's with its fields varied), the masterwork artifacts at
/// Levels 1–200, the fold of worn artifacts with the purse and the Relic Warden, the weapon and spell modifiers, and the
/// two loaders' refusals.
/// </summary>
public class ArtifactRulesTests
{
    static string DataFolder => Path.Combine(RaceOracle.Engine, "Assets", "Data");

    static readonly string[] RampKeys = ["ramp", "rampDecimals"];

    /// <summary>The old effect and the port's alike, but the members the record can't tell from absent and those of <paramref name="skip"/>.</summary>
    static string? EffectDifference(JsonElement old, Effect effect, IReadOnlyCollection<string>? skip = null) =>
        ForgeOldForms.Difference(OldEffects.Comparable(old, skip), OldEffects.ToOld(effect));

    static double Number(JsonElement value) => OldGameReference.Number(value);

    static bool Flag(JsonElement item, string key) => !(item.TryGetProperty(key, out var flag) && flag.ValueKind == JsonValueKind.False);

    /// <summary>The loaded artifact's fields the old loader made, as the old item has them (the effects without their ramps, which stay the record's).</summary>
    static void SameArtifact(JsonElement old, ItemArtifact port, string what)
    {
        Assert.Equal((what, old.GetProperty("name").GetString()), (what, port.Name));
        Assert.Equal((what, old.GetProperty("rarity").GetString()), (what, port.Rarity));
        Assert.Equal((what, old.GetProperty("description").GetString()), (what, port.Description));
        Assert.True(OldGameReference.Same(Number(old.GetProperty("priceSilver")), port.PriceSilver), $"{what}: the price {old.GetProperty("priceSilver")}, the port's {port.PriceSilver}");
        Assert.Equal((what, Flag(old, "catalogueAvailable"), Flag(old, "shopAvailable"), Flag(old, "playerSellable"), Flag(old, "droppable"), Flag(old, "automaticDrop")),
            (what, port.CatalogueAvailable, port.ShopAvailable, port.PlayerSellable, port.Droppable, port.AutomaticDrop));
        if (old.TryGetProperty("shopOffer", out var offer))
            Assert.Equal((what, offer.GetProperty("regionId").GetString(), offer.GetProperty("settlementId").GetString(), offer.GetProperty("costItemId").GetString(), Number(offer.GetProperty("costQuantity"))),
                (what, port.ShopOffer?.RegionId, port.ShopOffer?.SettlementId, port.ShopOffer?.CostItemId, port.ShopOffer?.CostQuantity ?? double.NaN));
        else
            Assert.Null(port.ShopOffer);
        var effects = old.GetProperty("effects").EnumerateArray().ToList();
        Assert.Equal((what, effects.Count), (what, port.Effects.Count));
        for (var i = 0; i < effects.Count; i++)
            if (EffectDifference(effects[i], port.Effects[i], RampKeys) is { } difference)
                Assert.Fail($"{what}'s effect {i + 1}: {difference}");
    }

    /// <summary>The 85 artifacts and 5 key items as the old loaders made them, each artifact effect's label the old one; the races' names the labels read are the game's.</summary>
    [Fact]
    public void TheCatalogueIsAsTheOldLoadersMadeIt()
    {
        var catalogue = ArtifactOracle.Part("catalogue");
        var items = ItemDataTests.Committed();
        var names = ArtifactOracle.Names;
        var old = catalogue.GetProperty("artifacts").EnumerateArray().ToList();
        Assert.Equal(old.Select(a => a.GetProperty("item").GetProperty("id").GetString()), items.Artifacts.Keys);
        foreach (var entry in old)
        {
            var item = entry.GetProperty("item");
            var id = item.GetProperty("id").GetString()!;
            var loaded = ArtifactLoading.Load(id, items.Artifacts[id]);
            SameArtifact(item, loaded, id);
            Assert.Equal(entry.GetProperty("labels").EnumerateArray().Select(l => l.GetString()), loaded.Effects.Select(e => EffectLabels.Label(e, names)));
            Assert.Equal(item.TryGetProperty("masterworkArtifactBaseId", out _), items.Artifacts[id].Levelled);
        }
        var keyItems = catalogue.GetProperty("keyItems").EnumerateArray().ToList();
        Assert.Equal(keyItems.Select(k => k.GetProperty("id").GetString()), items.KeyItems.Keys);
        foreach (var item in keyItems)
        {
            var id = item.GetProperty("id").GetString()!;
            SameKeyItem(item, KeyItemLoading.Load(items.KeyItems[id]), id);
        }
        // The races' names the labels read are the game's own races' (the classes' are GM8's: the oracle's for now).
        using var data = new VirtualFileSystem([Mount.Folder(DataFolder)]);
        Assert.Equal(names.Races, RaceCatalogue.Load(data).ToDictionary(r => r.Id, r => r.Race.Name, StringComparer.Ordinal));
    }

    static void SameKeyItem(JsonElement old, ItemKeyItem port, string what)
    {
        Assert.Equal((what, old.GetProperty("name").GetString(), old.GetProperty("rarity").GetString(), old.GetProperty("description").GetString()),
            (what, port.Name, port.Rarity, port.Description));
        Assert.True(OldGameReference.Same(Number(old.GetProperty("priceSilver")), port.PriceSilver), what);
        Assert.Equal((what, Flag(old, "catalogueAvailable"), Flag(old, "playerSellable"), Flag(old, "droppable"), Flag(old, "automaticDrop")),
            (what, port.CatalogueAvailable, port.PlayerSellable, port.Droppable, port.AutomaticDrop));
        Assert.Equal(JsonValueKind.False, old.GetProperty("shopAvailable").ValueKind);
    }

    /// <summary>The 37 masterworks' effects are the old ones, each with the old label (GM3-P44).</summary>
    [Fact]
    public void TheMasterworksEffectsAreTheOldOnesWithTheOldLabels()
    {
        using var data = new VirtualFileSystem([Mount.Folder(DataFolder)]);
        var masterworks = ForgeTables.Load(data).Masterworks;
        var names = ArtifactOracle.Names;
        var old = ArtifactOracle.Part("masterworks").EnumerateArray().ToList();
        Assert.Equal(old.Select(m => m.GetProperty("key").GetString()), masterworks.Keys);
        var labelled = 0;
        foreach (var entry in old)
        {
            var key = entry.GetProperty("key").GetString()!;
            var effects = entry.GetProperty("effects").EnumerateArray().ToList();
            var port = masterworks[key].Effects;
            Assert.Equal((key, effects.Count), (key, port.Count));
            for (var i = 0; i < effects.Count; i++)
                if (EffectDifference(effects[i], port[i]) is { } difference)
                    Assert.Fail($"the masterwork {key}'s effect {i + 1}: {difference}");
            Assert.Equal(entry.GetProperty("labels").EnumerateArray().Select(l => l.GetString()), port.Select(e => EffectLabels.Label(e, names)));
            labelled += port.Count;
        }
        // 48 effects on 36 of the 37 (the Plasma Blade has none of its own).
        Assert.Equal((48, 36), (labelled, masterworks.Values.Count(m => m.Effects.Count > 0)));
    }

    /// <summary>
    /// The 1,516 crafted effects (every kind with each field varied: amounts negative, zero, a tenth's halves, past 10²¹;
    /// fields at their defaults, unset, empty; the tiers' and summons' ends) have the old labels; those with categories or an
    /// excluded element take the forge's text, which the port asks for (step 12's <c>ForgeRules.SpellEffectText</c>). An
    /// empty category list is the one difference (Docs/Game/Arms.md, "How it works", step 8): the old label took the forge's
    /// branch for it (JavaScript's <c>[]</c> is true), the record can't tell it from none and takes the plain one, the old
    /// label of the same effect without the list (the forge's tables never write an empty one, forge-engine.js 695).
    /// </summary>
    [Fact]
    public void EveryKindHasTheOldLabel()
    {
        var names = ArtifactOracle.Names;
        var entries = ArtifactOracle.Part("labels").EnumerateArray().ToList();
        var byEffect = entries.ToDictionary(e => e.GetProperty("effect").GetRawText(), e => e.GetProperty("label").GetString()!, StringComparer.Ordinal);
        var failures = new List<string>();
        var (forge, emptyCategories) = (0, 0);
        foreach (var entry in entries)
        {
            var raw = entry.GetProperty("effect");
            var expected = entry.GetProperty("label").GetString()!;
            var effect = OldEffects.FromOld(raw, raw.GetRawText());
            string actual;
            if (effect is SpellCostPercent { Categories.Count: > 0 } or SpellCostPercent { ExcludeElement.Length: > 0 }
                or SpellPowerPercent { Categories.Count: > 0 } or SpellPowerPercent { ExcludeElement.Length: > 0 })
            {
                forge++;
                Assert.Throws<InvalidOperationException>(() => EffectLabels.Label(effect, names));
                // The forge's text in small letters: the label is it with a capital.
                actual = EffectLabels.Label(effect, names with { SpellEffectText = _ => char.ToLowerInvariant(expected[0]) + expected[1..] });
            }
            else
            {
                actual = EffectLabels.Label(effect, names);
                if (raw.TryGetProperty("categories", out var categories) && categories.GetArrayLength() == 0)
                {
                    emptyCategories++;
                    var without = JsonNode.Parse(raw.GetRawText())!.AsObject();
                    without.Remove("categories");
                    Assert.NotEqual(expected, actual);
                    expected = byEffect[without.ToJsonString()];
                }
            }
            if (actual != expected)
                failures.Add($"{raw.GetRawText()}: \"{expected}\", the port's \"{actual}\"");
        }
        Assert.True(failures.Count == 0, $"{failures.Count} labels differ:\n" + string.Join("\n", failures.Take(30)));
        Assert.Equal((1519, 5, 4), (entries.Count, forge, emptyCategories));
    }

    /// <summary>
    /// The forge's text with a capital first letter (<c>text.charAt(0).toUpperCase()</c>, app.js 3789): the forge's own begins
    /// with its sign (forge-engine.js 705–706), so the oracle can't show it; the text is given to the labels (step 12 passes
    /// the forge's), and the label keeps the old rule whatever it is given.
    /// </summary>
    [Fact]
    public void TheForgesTextGetsACapital()
    {
        var names = ArtifactOracle.Names with { SpellEffectText = _ => "fewer spells cost more" };
        Assert.Equal("Fewer spells cost more", EffectLabels.Label(new SpellCostPercent { Amount = 5, ExcludeElement = "ice" }, names));
        Assert.Equal("Fewer spells cost more", EffectLabels.Label(new SpellPowerPercent { Amount = 5, Categories = ["damage"] }, names));
    }

    /// <summary>110 kinds have a label of their own (all the items'), the races' other 16 their type string, as the old function's table (the consumables' 27 are never on what is worn: their words are EffectWords').</summary>
    [Fact]
    public void A110KindsHaveALabelOfTheirOwn()
    {
        var bases = ArtifactOracle.Part("labels").EnumerateArray()
            .GroupBy(e => e.GetProperty("effect").GetProperty("kind").GetString()!)
            .ToDictionary(g => g.Key, g => g.First().GetProperty("label").GetString()!, StringComparer.Ordinal);
        Assert.Equal(Effect.Types.Keys.Take(126).Order(StringComparer.Ordinal), bases.Keys.Order(StringComparer.Ordinal));
        var own = bases.Where(b => b.Value != b.Key).Select(b => b.Key).ToHashSet();
        Assert.Equal(110, own.Count);
        var v1 = RaceRecordTests.Version1Types.Select(Effect.TypeOf).ToHashSet();
        Assert.Equal(16, bases.Keys.Count(k => !own.Contains(k)));
        Assert.All(bases.Keys.Where(k => !own.Contains(k)), k => Assert.Contains(k, v1));
        Assert.All(ItemArtifact.ArtifactKindNames, k => Assert.Contains(k, own));
    }

    /// <summary>The five masterwork artifacts at every level from 1 to 200 (the old <c>leveledMasterworkArtifact</c>): id, price, description, effects.</summary>
    [Fact]
    public void TheMasterworkArtifactsRiseWithTheirLevelAsTheOldOnes()
    {
        var ramp = ArtifactOracle.Part("ramp");
        var items = ItemDataTests.Committed();
        Assert.Equal(ramp.GetProperty("masterworkIds").EnumerateArray().Select(i => i.GetString()), items.Artifacts.Where(a => a.Value.Levelled).Select(a => a.Key));
        var count = 0;
        foreach (var entry in ramp.GetProperty("levels").EnumerateArray())
        {
            var baseId = entry.GetProperty("base").GetString()!;
            var level = entry.GetProperty("level").GetInt32();
            var made = MasterworkArtifacts.At(baseId, ArtifactLoading.Clean(items.Artifacts[baseId]), level);
            var what = $"{baseId} at Level {level}";
            Assert.Equal((what, entry.GetProperty("id").GetString()), (what, made.Id));
            Assert.Equal((what, level), (what, made.Level));
            Assert.True(OldGameReference.Same(Number(entry.GetProperty("priceSilver")), made.Artifact.PriceSilver), $"{what}: the price {entry.GetProperty("priceSilver")}, the port's {made.Artifact.PriceSilver}");
            Assert.Equal((what, entry.GetProperty("description").GetString()), (what, made.Artifact.Description));
            var effects = entry.GetProperty("effects").EnumerateArray().ToList();
            for (var i = 0; i < effects.Count; i++)
                if (EffectDifference(effects[i], made.Artifact.Effects[i], RampKeys) is { } difference)
                    Assert.Fail($"{what}'s effect {i + 1}: {difference}");
            count++;
        }
        Assert.Equal(1000, count);
        // The levelled ids read (a level from 1 to 200 of a masterwork artifact the catalogue has; the plain id the catalogue's
        // own, at Level 80), and made.
        foreach (var entry in ramp.GetProperty("parsed").EnumerateArray())
        {
            var id = entry.GetProperty("id").GetString()!;
            (string? Id, int? Level) found = (null, null);
            if (items.Artifacts.TryGetValue(id, out var plain))
                found = (id, plain.Levelled ? ItemNames.MasterworkArtifactBaseLevel : null);
            else if (MasterworkArtifacts.ParseId(id) is var (baseId, level) && items.Artifacts.TryGetValue(baseId, out var artifact) && artifact.Levelled)
                found = (MasterworkArtifacts.At(baseId, ArtifactLoading.Clean(artifact), level).Id, level);
            var expected = (entry.GetProperty("found").GetString(), entry.GetProperty("level").ValueKind == JsonValueKind.Null ? (int?)null : entry.GetProperty("level").GetInt32());
            Assert.Equal((id, expected), (id, found));
        }
        foreach (var entry in ramp.GetProperty("made").EnumerateArray())
        {
            var level = entry.GetProperty("level") is { ValueKind: JsonValueKind.String } text
                ? text.GetString() == "NaN" ? double.NaN : double.Parse(text.GetString()!, CultureInfo.InvariantCulture)
                : entry.GetProperty("level").GetDouble();
            Assert.Equal(entry.GetProperty("id").GetString(), MasterworkArtifacts.IdAt(entry.GetProperty("base").GetString()!, level));
        }
    }

    /// <summary>The crafted artifacts of the case file, loaded, by id.</summary>
    static Dictionary<string, ItemArtifact> Crafted() =>
        ArtifactOracle.Cases("crafted").EnumerateArray().Select(raw => OldItemFiles.Artifact(raw, 0, raw.GetProperty("id").GetString()!))
            .ToDictionary(e => e.Id, e => WithoutDroppedLimits(ArtifactLoading.Load(e.Id, e.Record)), StringComparer.Ordinal);

    /// <summary>
    /// An artifact without the limits of a percentage on spells that the old loader dropped. The port keeps them (GM7 step A7;
    /// <see cref="SpellNumbersTests.AWornArtifactIsForTheSpellsItsFileSays"/>); no artifact of the game has one.
    /// </summary>
    static ItemArtifact WithoutDroppedLimits(ItemArtifact artifact) => artifact with
    {
        Effects = [.. artifact.Effects.Select(effect => effect switch
        {
            SpellCostPercent e => new SpellCostPercent { Amount = e.Amount, Element = e.Element, MaxTier = e.MaxTier },
            SpellPowerPercent e => new SpellPowerPercent { Amount = e.Amount, Element = e.Element, MaxTier = e.MaxTier },
            _ => effect,
        })],
    };

    /// <summary>An artifact worn by its id: a crafted one, the catalogue's, or a masterwork artifact at a level.</summary>
    static ItemArtifact Worn(string id, ItemCatalogue items, IReadOnlyDictionary<string, ItemArtifact> crafted)
    {
        if (crafted.TryGetValue(id, out var made))
            return made;
        if (items.Artifacts.TryGetValue(id, out var artifact))
            return ArtifactLoading.Load(id, artifact);
        var (baseId, level) = MasterworkArtifacts.ParseId(id) ?? throw new KeyNotFoundException(id);
        return MasterworkArtifacts.At(baseId, ArtifactLoading.Clean(items.Artifacts[baseId]), level).Artifact;
    }

    /// <summary>The totals in the old <c>emptyArtifactEffects</c>' form.</summary>
    static JsonObject OldForm(ArtifactSheetTotals t)
    {
        JsonObject Attributes(AttributeValues v) => new()
        {
            ["strength"] = v.Strength, ["vitality"] = v.Vitality, ["mind"] = v.Mind, ["dexterity"] = v.Dexterity,
            ["intelligence"] = v.Intelligence, ["wisdom"] = v.Wisdom, ["speed"] = v.Speed, ["luck"] = v.Luck,
        };
        JsonArray Effects(IEnumerable<Effect> effects) => new([.. effects.Select(e => (JsonNode)OldEffects.ToOld(e))]);
        return new JsonObject
        {
            ["statFlat"] = Attributes(t.StatFlat), ["statPercent"] = Attributes(t.StatPercent), ["statPermanentPercent"] = Attributes(t.StatPermanentPercent),
            ["maxHpFlat"] = t.MaxHpFlat, ["maxHpPercent"] = t.MaxHpPercent, ["maxManaFlat"] = t.MaxManaFlat, ["maxManaPercent"] = t.MaxManaPercent,
            ["weaponPowerFlat"] = t.WeaponPowerFlat, ["weaponPowerPercent"] = t.WeaponPowerPercent, ["weaponCritFlat"] = t.WeaponCritFlat,
            ["weaponModifiers"] = Effects(t.WeaponModifiers), ["armorFlat"] = t.ArmorFlat, ["armorPercent"] = t.ArmorPercent,
            ["evasionFlat"] = t.EvasionFlat, ["evasionPercent"] = t.EvasionPercent, ["weaponHitFlat"] = t.WeaponHitFlat, ["weaponHitPercent"] = t.WeaponHitPercent,
            ["spellCostFlat"] = t.SpellCostFlat, ["spellCostPercent"] = t.SpellCostPercent, ["spellPowerFlat"] = t.SpellPowerFlat,
            ["spellPowerPercent"] = t.SpellPowerPercent, ["spellModifiers"] = Effects(t.SpellModifiers), ["trapLimitFlat"] = t.TrapLimitFlat,
        };
    }

    /// <summary>
    /// The fold of the worn artifacts: each catalogue artifact alone and in pairs, crafted ones of every summed kind and of the
    /// kept modifiers, Treasure Seeker at three levels with five purses, the Relic Warden's class level about 4.
    /// </summary>
    [Fact]
    public void TheFoldIsTheOldOne()
    {
        var items = ItemDataTests.Committed();
        var crafted = Crafted();
        var count = 0;
        foreach (var entry in ArtifactOracle.Part("fold").EnumerateArray())
        {
            var worn = entry.GetProperty("worn").EnumerateArray().Select(i => Worn(i.GetString()!, items, crafted)).ToList();
            var totals = ArtifactFold.Of(worn, Number(entry.GetProperty("wallet")), Number(entry.GetProperty("relicWarden")));
            var expected = JsonNode.Parse(entry.GetProperty("totals").GetRawText())!.AsObject();
            foreach (var list in new[] { "weaponModifiers", "spellModifiers" })
                expected[list] = new JsonArray([.. entry.GetProperty("totals").GetProperty(list).EnumerateArray()
                    .Select(e => JsonNode.Parse(OldEffects.Comparable(e, RampKeys).GetRawText()))]);
            using var document = JsonDocument.Parse(expected.ToJsonString());
            if (ForgeOldForms.Difference(document.RootElement, OldForm(totals)) is { } difference)
                Assert.Fail($"{entry.GetProperty("worn")} (purse {entry.GetProperty("wallet")}, Relic Warden {entry.GetProperty("relicWarden")}): {difference}");
            count++;
        }
        Assert.Equal(85 + 85 + 36, count);
    }

    /// <summary><c>artifactWeaponModifier</c> for each weapon type and kind, <c>artifactSpellModifier</c> for each spell's element and tier and kind.</summary>
    [Fact]
    public void TheModifiersAreTheOldOnes()
    {
        var modifiers = ArtifactOracle.Part("modifiers");
        var totals = new ArtifactSheetTotals
        {
            WeaponModifiers = [.. ArtifactOracle.Cases("weaponModifiers").EnumerateArray().Select(e => OldEffects.FromOld(e, "a weapon modifier"))],
            SpellModifiers = [.. ArtifactOracle.Cases("spellModifiers").EnumerateArray().Select(e => OldEffects.FromOld(e, "a spell modifier"))],
        };
        foreach (var entry in modifiers.GetProperty("weapons").EnumerateArray())
        {
            var (type, kind) = (entry.GetProperty("type").GetString()!, entry.GetProperty("kind").GetString()!);
            Assert.True(OldGameReference.Same(Number(entry.GetProperty("total")), ArtifactFold.WeaponModifier(totals, type, Effect.Types[kind])), $"\"{type}\" {kind}");
        }
        // A spell's tier is a whole number (GM7 step A3): the old rule asked for one of 3.5 too.
        var spells = modifiers.GetProperty("spells").EnumerateArray().Where(entry => double.IsInteger(Number(entry.GetProperty("tier")))).ToList();
        foreach (var entry in spells)
        {
            var (element, tier, kind) = (entry.GetProperty("element").GetString()!, Number(entry.GetProperty("tier")), entry.GetProperty("kind").GetString()!);
            Assert.True(OldGameReference.Same(Number(entry.GetProperty("total")), ArtifactFold.SpellModifier(totals, Effect.Types[kind], new() { Element = element, Tier = (int)tier })), $"\"{element}\" tier {tier} {kind}");
        }
        Assert.Equal((55, 168), (modifiers.GetProperty("weapons").GetArrayLength(), spells.Count));
    }

    /// <summary>
    /// What the records' form keeps from the oracle: an amount that isn't a number (only code can make one, the checks refuse
    /// it) counts as 0 in the fold, as <c>toNumber(effect.amount)</c> made it; the loader's cleaning of a rarity in capitals
    /// and spaces (which the select refuses: a difference the loaders' test holds) is still the old one's.
    /// </summary>
    [Fact]
    public void WhatTheRecordsCantHoldIsStillTheOldRule()
    {
        var second = ItemDataTests.Committed().Artifacts["artifact-second-wind-artifact"];
        var worn = second with { Rarity = "rare", PriceRamp = null, Ramps = [], Effects = [new StatFlat { Target = "luck", Amount = double.NaN }, new StatFlat { Target = "luck", Amount = 3 }] };
        Assert.Equal(3, ArtifactFold.Of([worn]).StatFlat.Luck);
        Assert.Equal("rare", ArtifactLoading.Clean(worn with { Rarity = " RaRe " }).Rarity);
    }

    /// <summary>
    /// Where the port parts from the old loaders on purpose (Docs/Game/Arms.md, "How it works", step 8): a rarity is the
    /// select's, in small letters (the old loaders made any case small, the artifacts' trimmed it too); an empty weapon type
    /// or element is none (the old artifacts' loader refused it).
    /// </summary>
    static readonly IReadOnlyDictionary<string, (bool OldRefused, bool PortRefused)> ArtifactDifferences = new Dictionary<string, (bool, bool)>
    {
        ["rarity in capitals"] = (false, true), ["rarity padded"] = (false, true), ["weapon type \"\""] = (true, false), ["spell element \"\""] = (true, false),
    };

    static readonly IReadOnlyDictionary<string, (bool OldRefused, bool PortRefused)> KeyItemDifferences = new Dictionary<string, (bool, bool)>
    {
        ["rarity in capitals"] = (false, true),
    };

    /// <summary>How the port refuses a record the converter makes of an old entry: the converter (a value it can't hold), the kind's name rule, a check; null when it takes it.</summary>
    static string? Refusal<T>(Func<(string Id, T Record)> convert, NameRule rule, string folder, out (string Id, T Record) converted) where T : notnull
    {
        converted = default;
        try
        {
            converted = convert();
        }
        catch (InvalidDataException e)
        {
            return "the converter: " + e.Message;
        }
        if (rule.PathOf(folder, converted.Id) is null)
            return "the name rule";
        var problems = RecordChecks.Check(converted.Record);
        return problems.Count > 0 ? "the checks: " + string.Join("; ", problems) : null;
    }

    /// <summary>
    /// The old artifacts' loader's refusals (<c>parseItemFile</c>, its 127 cases: one rule broken at a time, and its edges):
    /// the port refuses the same entries (by the converter, the name rule or a check), but the listed differences; what both
    /// take loads as the old loader made it.
    /// </summary>
    [Fact]
    public void TheArtifactLoadersRefusalsAreTheOldOnes()
    {
        var records = ArtifactOracle.Cases("artifacts").EnumerateArray().ToDictionary(c => c.GetProperty("name").GetString()!, c => c.GetProperty("record"));
        var failures = new List<string>();
        var differences = new List<string>();
        var limited = new List<string>();
        foreach (var entry in ArtifactOracle.Part("artifact-files").EnumerateArray())
        {
            var name = entry.GetProperty("name").GetString()!;
            var oldRefused = entry.TryGetProperty("error", out var error);
            var refusal = Refusal(() => OldItemFiles.Artifact(records[name], 10, name), ArtifactNameRule.Instance, ItemNames.ArtifactsFolder, out var converted);
            if (ArtifactDifferences.TryGetValue(name, out var expected))
            {
                Assert.Equal((name, expected.OldRefused, expected.PortRefused), (name, oldRefused, refusal is not null));
                differences.Add(name);
                continue;
            }
            if (oldRefused != refusal is not null)
                failures.Add($"{name}: the old loader {(oldRefused ? "refused it (" + error.GetString() + ")" : "took it")}, the port {refusal ?? "took it"}");
            else if (!oldRefused)
            {
                var loaded = ArtifactLoading.Load(converted.Id, converted.Record);
                SameArtifact(entry.GetProperty("value"), WithoutDroppedLimits(loaded), name);
                if (RecordSerializer.ToJson(WithoutDroppedLimits(loaded)) != RecordSerializer.ToJson(loaded))
                    limited.Add(name);
            }
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
        Assert.Equal(ArtifactDifferences.Keys.Order(StringComparer.Ordinal), differences.Order(StringComparer.Ordinal));
        // The two whose limits the old loader dropped; the port has them all.
        Assert.Equal(["spell cost drops the forge fields", "spell power drops the forge fields"], limited);
        Assert.Equal(127, records.Count);
    }

    /// <summary>The old key items' loader's refusals (<c>loadConsumables</c>, its 17 cases), likewise.</summary>
    [Fact]
    public void TheKeyItemLoadersRefusalsAreTheOldOnes()
    {
        var records = ArtifactOracle.Cases("keyItems").EnumerateArray().ToDictionary(c => c.GetProperty("name").GetString()!, c => c.GetProperty("record"));
        var failures = new List<string>();
        var differences = new List<string>();
        foreach (var entry in ArtifactOracle.Part("key-item-files").EnumerateArray())
        {
            var name = entry.GetProperty("name").GetString()!;
            var oldRefused = entry.TryGetProperty("refused", out _);
            var refusal = Refusal(() => OldItemFiles.KeyItem(records[name], 10, name), KeyItemNameRule.Instance, ItemNames.KeyItemsFolder, out var converted);
            if (KeyItemDifferences.TryGetValue(name, out var expected))
            {
                Assert.Equal((name, expected.OldRefused, expected.PortRefused), (name, oldRefused, refusal is not null));
                differences.Add(name);
                continue;
            }
            if (oldRefused != refusal is not null)
                failures.Add($"{name}: the old loader {(oldRefused ? "refused it" : "took it")}, the port {refusal ?? "took it"}");
            else if (!oldRefused)
                SameKeyItem(entry.GetProperty("value"), KeyItemLoading.Load(converted.Record), name);
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
        Assert.Equal(KeyItemDifferences.Keys, differences);
        Assert.Equal(17, records.Count);
    }

    [Fact]
    public void TheResultsAreOfTheOldGameAsItIs()
    {
        foreach (var (path, then) in OldGameReference.Load(ArtifactOracle.Module).Sources)
            Assert.True(then == OldGameReference.Hash(path), $"old-game/{path} changed since the artifacts' rules were measured: run Tools/Scripts/make-old-game-references.sh artifact-rules");
    }
}
