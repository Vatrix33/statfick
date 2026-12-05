using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Forge;
using Statventure.Game.Random;

namespace Statventure.Game.Tests;

/// <summary>
/// The forge's rules (<see cref="ForgeRules"/>, GM3 step 7; Docs/Game/Arms.md, "How it works", step 7) against the old
/// forge's own code (forge-engine.js in Node) on every case of the seven forge modules (Reference/old-game/forge-ids,
/// forge-items-weapons, -armour, -casters, -masterworks, forge-curves, forge-generate), on the committed forge records:
/// the ids read and written, the built items field by field in the old forms (<see cref="ForgeItemForms"/>; their own
/// effects, GM3-P54), the level curves, and the generators replaying each case's draws (the same spec from the same draws,
/// every draw taken). Where the old code throws (a TypeError), the port throws <see cref="ForgeRulesException"/>.
/// </summary>
public class ForgeRulesOracleTests
{
    static ForgeRules Rules => ForgeItemForms.Rules;

    static double N(JsonElement e) => OldGameReference.Number(e);

    static string R(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    static void NoneWrong(List<string> wrong, int total, string what)
    {
        if (wrong.Count > 0)
            Assert.Fail($"{wrong.Count} of {total} {what} differ from the old forge's:\n{string.Join("\n", wrong.Take(25))}");
    }

    /// <summary>Where the expected and the port's values differ, and the order of every resistance map (the old texts' order).</summary>
    static string? Difference(JsonElement expected, JsonNode? actual)
    {
        if (ForgeOldForms.Difference(expected, actual) is { } difference)
            return difference;
        return OrderDifference(expected, actual, "$");
    }

    static string? OrderDifference(JsonElement expected, JsonNode? actual, string at)
    {
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object when actual is JsonObject o:
                if (at.EndsWith(".resistances", StringComparison.Ordinal) && !expected.EnumerateObject().Select(p => p.Name).SequenceEqual(o.Select(p => p.Key)))
                    return $"{at}: the order {string.Join(", ", expected.EnumerateObject().Select(p => p.Name))}, the port's {string.Join(", ", o.Select(p => p.Key))}";
                foreach (var p in expected.EnumerateObject())
                    if (OrderDifference(p.Value, o[p.Name], $"{at}.{p.Name}") is { } inner)
                        return inner;
                return null;
            case JsonValueKind.Array when actual is JsonArray a:
                var i = 0;
                foreach (var item in expected.EnumerateArray())
                    if (OrderDifference(item, a[i], $"{at}[{i++}]") is { } inner)
                        return inner;
                return null;
            default:
                return null;
        }
    }

    // ---- forge-ids ----

    static JsonNode? Template(ForgeTemplateSpec? t) => t is null ? null : new JsonObject
    {
        ["category"] = t.Category, ["handed"] = t.Handed, ["types"] = new JsonArray([.. t.Types.Select(type => (JsonNode)JsonValue.Create(type)!)]), ["rarity"] = t.Rarity,
        ["element"] = t.Element,
    };

    [Fact]
    public void TheIdsAreReadAndWrittenAsTheOldForgeDoes()
    {
        var cases = OldGameReference.Load("forge-ids").Cases;
        Assert.True(cases.Count >= 600, $"{cases.Count} cases");
        var wrong = new List<string>();
        var (refused, thrown) = (0, 0);
        foreach (var (input, output) in cases)
        {
            if (input.TryGetProperty("encode", out var toEncode))
            {
                var id = Rules.Encode(ForgeItemForms.ReadSpec(toEncode));
                if (id != output.GetString())
                    wrong.Add($"encode {toEncode.GetRawText()}: {output.GetString()}, port {id}");
                continue;
            }
            if (input.TryGetProperty("runeItemId", out var rune))
            {
                if (Rules.RuneItemId(rune.GetString()!) != output.GetString())
                    wrong.Add($"runeItemId {rune}: {output}, port {Rules.RuneItemId(rune.GetString()!)}");
                continue;
            }
            if (input.TryGetProperty("masterworkTemplateId", out var key))
            {
                if (Rules.MasterworkTemplateId(key.GetString()!) != output.GetString())
                    wrong.Add($"masterworkTemplateId {key}: {output}, port {Rules.MasterworkTemplateId(key.GetString()!)}");
                continue;
            }
            var given = ForgeItemForms.Text(input, "id");
            var problems = new List<string>();
            var decoded = output.GetProperty("decoded");
            ForgeSpec? spec = null;
            if (ForgeItemForms.Throws(decoded))
            {
                thrown++;
                try
                {
                    spec = Rules.Decode(given);
                    problems.Add("the old forge throws, the port decodes " + (spec is null ? "nothing" : Rules.Encode(spec)));
                }
                catch (ForgeRulesException)
                {
                }
            }
            else
            {
                spec = Rules.Decode(given);
                if (decoded.ValueKind == JsonValueKind.Null)
                    refused++;
                if (Difference(decoded, spec is null ? null : ForgeItemForms.Spec(spec)) is { } difference)
                    problems.Add("decoded " + difference);
                var encoded = spec is null ? null : Rules.Encode(spec);
                if (encoded != ForgeItemForms.Text(output, "encoded"))
                    problems.Add($"encoded {ForgeItemForms.Text(output, "encoded")}, port {encoded}");
            }
            if (ForgeRules.IsForgedId(given) != output.GetProperty("forged").GetBoolean())
                problems.Add($"forged {output.GetProperty("forged")}");
            if (Difference(output.GetProperty("template"), Template(Rules.TemplateSpec(given))) is { } template)
                problems.Add("template " + template);
            if (Rules.IsTemplateId(given) != (output.GetProperty("template").ValueKind != JsonValueKind.Null))
                problems.Add("isTemplateId");
            if (Rules.RuneOfItem(given) != ForgeItemForms.Text(output, "rune"))
                problems.Add($"rune {output.GetProperty("rune")}, port {Rules.RuneOfItem(given)}");
            if (Rules.MasterworkTemplateKey(given) != ForgeItemForms.Text(output, "masterworkTemplate"))
                problems.Add($"masterwork template {output.GetProperty("masterworkTemplate")}, port {Rules.MasterworkTemplateKey(given)}");
            if (problems.Count > 0)
                wrong.Add($"{JsonSerializer.Serialize(given)}: {string.Join("; ", problems)}");
        }
        NoneWrong(wrong, cases.Count, "ids");
        Assert.True(refused >= 150 && thrown >= 2, $"{refused} refusals, {thrown} throws");
    }

    // ---- the items modules ----

    /// <summary>The item an id names in the case's form, or "throws" when the port threw <see cref="ForgeRulesException"/>.</summary>
    static (JsonNode? Form, bool Threw) ItemForm(JsonElement input)
    {
        try
        {
            var whole = ForgeItemForms.Item(Rules, Rules.Item(ForgeItemForms.Text(input, "id")));
            if (ForgeItemForms.Text(input, "lean") is not { } kind)
                return (whole, false);
            var texts = input.TryGetProperty("texts", out var t) && t.GetBoolean();
            var slot = input.TryGetProperty("slot", out var s) ? s.GetInt32() : 0;
            return (ForgeItemForms.Lean(whole!, kind, slot, texts || kind == "caster"), false);
        }
        catch (ForgeRulesException)
        {
            return (null, true);
        }
    }

    static void ItemsAreTheOldForges(string module, int atLeast, int throwsAtLeast = 0)
    {
        var cases = OldGameReference.Load(module).Cases;
        Assert.True(cases.Count >= atLeast, $"{cases.Count} cases");
        var wrong = new List<string>();
        var thrown = 0;
        foreach (var (input, output) in cases)
        {
            var id = ForgeItemForms.Text(input, "id");
            var (form, threw) = ItemForm(input);
            if (ForgeItemForms.Throws(output))
            {
                thrown++;
                if (!threw)
                    wrong.Add($"{id}: the old forge throws ({output.GetProperty("message").GetString()}), the port builds it");
            }
            else if (threw)
                wrong.Add($"{id}: the port throws");
            else if (Difference(output, form) is { } difference)
                wrong.Add($"{id}: {difference}");
        }
        NoneWrong(wrong, cases.Count, "items");
        Assert.True(thrown >= throwsAtLeast, $"{thrown} throws");
    }

    [Fact]
    public void TheForgedWeaponsAreTheOldForges() => ItemsAreTheOldForges("forge-items-weapons", 5000, throwsAtLeast: 18);

    [Fact]
    public void TheForgedArmourIsTheOldForges() => ItemsAreTheOldForges("forge-items-armour", 5400);

    [Fact]
    public void TheStaffsAndWandsAreTheOldForges() => ItemsAreTheOldForges("forge-items-casters", 450);

    [Fact]
    public void TheMasterworksAndTemplatesAreTheOldForges() => ItemsAreTheOldForges("forge-items-masterworks", 240);

    /// <summary>
    /// Every built masterwork and template names its masterwork by key (GM3-P54: the item rules put its effects first), the
    /// armour's too, which the old armour item shows only in its details and its template not at all.
    /// </summary>
    [Fact]
    public void EveryMasterworkAndTemplateNamesItsMasterwork()
    {
        foreach (var key in Rules.Tables.Masterworks.Keys)
        {
            var template = Rules.Item(Rules.MasterworkTemplateId(key))!;
            Assert.Equal((key, key), (template.Masterwork, template.MasterworkTemplate));
            Assert.Empty(template.OwnEffects);
            var piece = Rules.Item(Rules.Encode(Rules.GenerateMasterwork(key, 100, () => 0.7)!))!;
            Assert.Equal((key, null), (piece.Masterwork, piece.MasterworkTemplate));
        }
        Assert.Null(Rules.Item("weapon-forged-longsword-50-rtste-rtiro-rtoak-s0")!.Masterwork);
        Assert.Null(Rules.Item("armor-forged-chainmail-40-dwdam-dwwoo-dwste-s1")!.Masterwork);
    }

    /// <summary>The numbers in the forge's texts as JavaScript writes them: as the sheet's (held to V8 there) at every scale.</summary>
    [Fact]
    public void TheTextsWriteNumbersAsJavaScriptDoes()
    {
        double[] values = [0, -0.0, 1, -1, 0.5, 2.5, 1.4, 0.1 + 0.2, 1e-6, 1.5e-6, 1e-7, 0.000123, 0.00999, 123456789, 1e20, 1.5e20,
            1e21, 1.5e21, 1.2345678901234568e20, -1e-7, -2.5e21, 1 / 3.0, 5e-324, double.MaxValue, double.NaN, double.PositiveInfinity,
            double.NegativeInfinity];
        foreach (var value in values)
            Assert.Equal(Statventure.Game.Screens.Sheet.SheetTexts.Number(value), ForgeRules.Js(value));
        Assert.Equal(["1e-7", "0.000001", "1e+21", "100000000000000000000", "0.30000000000000004"],
            [ForgeRules.Js(1e-7), ForgeRules.Js(1e-6), ForgeRules.Js(1e21), ForgeRules.Js(1e20), ForgeRules.Js(0.1 + 0.2)]);
    }

    /// <summary>
    /// FE's <c>weightedIndex</c> (305–310) where the forge's own weights never take it: weights at or below 0 count as 0,
    /// and with none above 0 the last index; the same picks as GM2-P15's <c>RandomPicks.WeightedIndex</c>, draw for draw.
    /// </summary>
    [Fact]
    public void AWeightedPickIsTheOldEnginesOnAnyWeights()
    {
        double[][] lists = [[0, 0, 0], [-1, -2], [0], [3, 1, 1], [0, 2, 0], [-5, 1, -5, 1], [1.5, 1, 1, 1]];
        double[] draws = [0, 0.2, 0.5, 0.75, 0.999];
        foreach (var weights in lists)
            foreach (var draw in draws)
                Assert.Equal(new ScriptedRandom([draw]).WeightedIndex(weights), ForgeRules.WeightedIndex(weights, () => draw));
        Assert.Equal(2, ForgeRules.WeightedIndex([0, 0, 0], () => 0.5));
    }

    /// <summary>FE's <c>casterItemEffects</c> (691–699): the spell effects of one kind added up, those that come to 0 dropped.</summary>
    [Fact]
    public void SpellEffectsThatCancelAreDropped()
    {
        var fire = new ForgeCasterEffect { Stat = "cost", Amount = 5, Element = "fire" };
        var merged = ForgeRules.MergeSpellEffects([fire, fire with { Amount = -5 }, fire with { Stat = "power", Amount = 3 }, fire with { Element = "ice" }]);
        Assert.Equal(["power 3 fire", "cost 5 ice"], merged.Select(effect => $"{effect.Stat} {effect.Amount} {effect.Element}"));
    }

    // ---- forge-curves ----

    static bool WithinAnUlp(double expected, double actual) =>
        expected.Equals(actual) || Math.Abs(BitConverter.DoubleToInt64Bits(expected) - BitConverter.DoubleToInt64Bits(actual)) <= 1;

    [Fact]
    public void TheLevelCurvesAreTheOldForges()
    {
        var cases = OldGameReference.Load("forge-curves").Cases;
        Assert.True(cases.Count >= 230, $"{cases.Count} cases");
        var plain = cases.Single(c => c.Input.TryGetProperty("plainIds", out _)).Output;
        string PlainId(string type, int level) => $"{plain.GetProperty(type)[0].GetString()}{level}-{plain.GetProperty(type)[1].GetString()}";
        var wrong = new List<string>();
        foreach (var (input, output) in cases)
        {
            if (input.TryGetProperty("plainIds", out _))
                continue;
            var level = N(input.GetProperty("level"));
            var problems = new List<string>();
            void Numbers(string what, JsonElement expected, IReadOnlyList<double> actual)
            {
                var values = expected.EnumerateArray().Select(N).ToList();
                if (!values.SequenceEqual(actual))
                    problems.Add($"{what} [{string.Join(", ", values.Select(R))}], port [{string.Join(", ", actual.Select(R))}]");
            }
            if (input.TryGetProperty("natural", out var natural))
            {
                if (Difference(output, ForgeItemForms.Item(Rules, Rules.NaturalWeapon(natural.GetString()!, level))) is { } difference)
                    problems.Add(difference);
            }
            else if (input.TryGetProperty("type", out var type))
            {
                if (Difference(output, ForgeItemForms.Item(Rules, Rules.Item(PlainId(type.GetString()!, (int)level)))) is { } difference)
                    problems.Add(difference);
            }
            else
            {
                // The curve itself through the platform's pow (glibc's here, as V8's; within an ulp elsewhere); all it makes exactly.
                var curve = ForgeRules.LevelCurve(level);
                if (!WithinAnUlp(N(output.GetProperty("levelCurve")), curve))
                    problems.Add($"levelCurve {R(N(output.GetProperty("levelCurve")))}, port {R(curve)}");
                Numbers("rarityOdds", output.GetProperty("rarityOdds"), ForgeRules.RarityOdds(level));
                Numbers("tierOdds", output.GetProperty("tierOdds"), ForgeRules.TierOdds(level));
                var kinds = Rules.Tables.NaturalWeapons.Keys.ToList();
                var naturals = output.GetProperty("naturals").EnumerateArray().ToList();
                Assert.Equal(kinds.Count, naturals.Count);
                for (var i = 0; i < kinds.Count; i++)
                {
                    var item = Rules.NaturalWeapon(kinds[i], level)!;
                    Numbers(kinds[i], naturals[i], [item.Level, item.BasePower, item.Primary.Ratio, item.Secondary.Ratio]);
                }
                if (output.TryGetProperty("weapons", out var weapons))
                {
                    var at = (int)level;
                    var rows = weapons.EnumerateArray().ToList();
                    Assert.Equal(Rules.RegularIds.Count, rows.Count);
                    for (var i = 0; i < rows.Count; i++)
                    {
                        var item = (ForgeWeaponItem)Rules.Item(PlainId(Rules.RegularIds[i], at))!;
                        Numbers(Rules.RegularIds[i], rows[i], [item.BasePower, item.Primary.Ratio, item.Secondary.Ratio, item.PriceSilver]);
                    }
                    rows = [.. output.GetProperty("casters").EnumerateArray()];
                    Assert.Equal(Rules.CasterIds.Count, rows.Count);
                    for (var i = 0; i < rows.Count; i++)
                    {
                        var item = (ForgeWeaponItem)Rules.Item(PlainId(Rules.CasterIds[i], at))!;
                        Numbers(Rules.CasterIds[i], rows[i], [item.BasePower, item.Primary.Ratio, item.PriceSilver]);
                    }
                    rows = [.. output.GetProperty("armor").EnumerateArray()];
                    Assert.Equal(Rules.ArmorIds.Count, rows.Count);
                    for (var i = 0; i < rows.Count; i++)
                    {
                        var item = (ForgeArmorItem)Rules.Item(PlainId(Rules.ArmorIds[i], at))!;
                        Numbers(Rules.ArmorIds[i], rows[i], [item.ArmorValue, item.Scaling.Ratio, item.PriceSilver]);
                    }
                }
                else if (level == Math.Floor(level) && level is >= 1 and <= ForgeRules.MaxLevel)
                    problems.Add("no pieces at a level 1–200");
            }
            if (problems.Count > 0)
                wrong.Add($"{input.GetRawText()}: {string.Join("; ", problems)}");
        }
        NoneWrong(wrong, cases.Count, "levels");
    }

    // ---- forge-generate ----

    static bool Flag(JsonElement e, string name) => e.TryGetProperty(name, out var value) && value.GetBoolean();

    static double? Number(JsonElement e, string name) => e.TryGetProperty(name, out var value) ? N(value) : null;

    static ForgeBearer Bearer(JsonElement c) => new()
    {
        Equipment = c.TryGetProperty("equipment", out var e)
            ? new ForgeEquipment(ForgeItemForms.Text(e, "primaryHand"), ForgeItemForms.Text(e, "offHand"), ForgeItemForms.Text(e, "armor")) : null,
        Inventory = c.TryGetProperty("inventory", out var inventory) ? [.. inventory.EnumerateArray().Select(id => id.GetString()!)] : null,
        NoDropItems = c.TryGetProperty("noDropItems", out var marks) ? [.. marks.EnumerateArray().Select(id => id.GetString()!)] : null,
        Vampire = c.TryGetProperty("classLevels", out var levels) && levels.TryGetProperty("vampire", out var vampire)
            && (vampire.ValueKind == JsonValueKind.String ? double.Parse(vampire.GetString()!, CultureInfo.InvariantCulture) : vampire.GetDouble()) > 0,
    };

    static JsonArray? Ids(IReadOnlyList<string>? ids) => ids is null ? null : new JsonArray([.. ids.Select(id => (JsonNode)JsonValue.Create(id)!)]);

    /// <summary>One generator case on the port: its output in the case's form.</summary>
    static JsonObject Generated(JsonElement input, Func<double> random)
    {
        switch (input.GetProperty("generator").GetString())
        {
            case "generate":
            {
                var o = input.GetProperty("options");
                var spec = Rules.Generate(new ForgeWeaponOptions
                {
                    Type = ForgeItemForms.Text(o, "type"), Level = Number(o, "level") ?? 1, Source = ForgeItemForms.Text(o, "source") ?? "shop",
                    RuneFillChance = Number(o, "runeFillChance") ?? 0, CasterShare = Number(o, "casterShare") ?? 0.25, AllowVampiric = Flag(o, "allowVampiric"),
                    MaxRarity = ForgeItemForms.Text(o, "maxRarity"), Rarity = ForgeItemForms.Text(o, "rarity"), Element = ForgeItemForms.Text(o, "element"),
                    Maker = ForgeItemForms.Text(o, "maker"),
                }, random);
                return new JsonObject { ["spec"] = ForgeItemForms.Spec(spec), ["id"] = Rules.Encode(spec) };
            }
            case "generateArmor":
            {
                var o = input.GetProperty("options");
                var spec = Rules.GenerateArmor(new ForgeArmorOptions
                {
                    Type = ForgeItemForms.Text(o, "type"), Level = Number(o, "level") ?? 1, Source = ForgeItemForms.Text(o, "source") ?? "shop",
                    RuneFillChance = Number(o, "runeFillChance") ?? 0, AllowVampiric = Flag(o, "allowVampiric"), MaxRarity = ForgeItemForms.Text(o, "maxRarity"),
                    Rarity = ForgeItemForms.Text(o, "rarity"), Maker = ForgeItemForms.Text(o, "maker"),
                    Types = o.TryGetProperty("types", out var types) ? [.. types.EnumerateArray().Select(t => t.GetString()!)] : null,
                }, random);
                return new JsonObject { ["spec"] = ForgeItemForms.Spec(spec), ["id"] = Rules.Encode(spec) };
            }
            case "generateMasterwork":
            {
                var spec = Rules.GenerateMasterwork(input.GetProperty("key").GetString()!, N(input.GetProperty("level")), random);
                return new JsonObject { ["spec"] = spec is null ? null : ForgeItemForms.Spec(spec), ["id"] = spec is null ? null : Rules.Encode(spec) };
            }
            case "armCharacter":
            {
                var armed = Rules.ArmCharacter(Bearer(input.GetProperty("character")), N(input.GetProperty("enemyLevel")), Rules.Item, random,
                    Number(input, "runeFillChance") ?? 0.3);
                return new JsonObject
                {
                    ["equipment"] = armed.Equipment is { } e
                        ? new JsonObject { ["primaryHand"] = e.PrimaryHand, ["offHand"] = e.OffHand, ["armor"] = e.Armor } : null,
                    ["inventory"] = Ids(armed.Inventory), ["noDropItems"] = Ids(armed.NoDropItems),
                };
            }
            default:
                throw new ArgumentException("no generator " + input.GetProperty("generator"));
        }
    }

    [Fact]
    public void TheGeneratorsMakeTheOldForgesPiecesFromTheSameDraws()
    {
        var cases = OldGameReference.Load("forge-generate").Cases;
        Assert.True(cases.Count >= 1200, $"{cases.Count} cases");
        var wrong = new List<string>();
        var thrown = 0;
        var generators = new HashSet<string>();
        foreach (var (input, output) in cases)
        {
            var draws = input.GetProperty("draws").EnumerateArray().Select(N).ToList();
            var scripted = new ScriptedRandom(draws);
            var label = input.GetProperty("generator").GetString()!;
            generators.Add(label);
            JsonObject? form = null;
            var threw = false;
            try
            {
                form = Generated(input, scripted.Next);
            }
            catch (ForgeRulesException)
            {
                threw = true;
            }
            var used = draws.Count - scripted.Remaining;
            var what = $"{label} {input.GetRawText()[..Math.Min(160, input.GetRawText().Length)]}";
            if (ForgeItemForms.Throws(output))
            {
                // Where the old code throws, the port throws too (sometimes a step sooner: the draws taken aren't compared).
                thrown++;
                if (!threw)
                    wrong.Add($"{what}: the old forge throws ({output.GetProperty("message").GetString()}), the port makes {form!.ToJsonString()}");
                continue;
            }
            if (threw)
            {
                wrong.Add($"{what}: the port throws");
                continue;
            }
            form!["used"] = used;
            if (Difference(output, form) is { } difference)
                wrong.Add($"{what}: {difference}");
        }
        NoneWrong(wrong, cases.Count, "generator cases");
        Assert.Equal(["armCharacter", "generate", "generateArmor", "generateMasterwork"], generators.Order(StringComparer.Ordinal));
        Assert.True(thrown >= 3, $"{thrown} throws");
    }
}
