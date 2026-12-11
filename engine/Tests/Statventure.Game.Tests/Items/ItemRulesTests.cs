using System.Globalization;
using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Packs;

namespace Statventure.Game.Tests;

/// <summary>
/// The item rules against the old game's (GM3 step 12; Docs/Game/Arms.md, "How it works", step 12), as the
/// <c>item-rules</c> oracle measured them in its page: <c>getItem</c> per family with its labels, prices and availability;
/// a sheet wearing real gear (what the sheet shows, the equipment's defence, caps and Speed lock, each worn item's power,
/// accuracy, crit and details' rows); the equip rules, each action's message and the gear after it.
/// </summary>
public class ItemRulesTests
{
    static readonly Lazy<ItemRules> LazyRules = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var catalogue = ItemCatalogue.Load(data);
        _ = (catalogue.Artifacts, catalogue.KeyItems);
        // The classes' names the old labels used (GM8's catalogue's, as the artifact-rules oracle read them).
        return new ItemRules(catalogue, ForgeItemForms.Rules) { ClassNames = ArtifactOracle.Names.Classes };
    });

    /// <summary>The rules on the committed records (Assets/Data), as data.pak ships them.</summary>
    internal static ItemRules Rules => LazyRules.Value;

    static IEnumerable<(JsonElement Input, JsonElement Output)> Part(string part) =>
        OldGameReference.Load("item-rules").Cases.Where(c => c.Input.GetProperty("part").GetString() == part);

    static double N(JsonElement e) => OldGameReference.Number(e);

    static string? S(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    static string R(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>The gear of a case's input (the port's <c>actor.gear</c> in the old keys).</summary>
    internal static ActorGear Gear(JsonElement gear) => new()
    {
        Items = [.. gear.GetProperty("items").EnumerateArray().Select(id => id.GetString()!)],
        Equipment = new ActorEquipment
        {
            PrimaryHand = S(gear.GetProperty("equipment"), "primaryHand"), OffHand = S(gear.GetProperty("equipment"), "offHand"),
            Armor = S(gear.GetProperty("equipment"), "armor"), Artifact1 = S(gear.GetProperty("equipment"), "artifact1"),
            Artifact2 = S(gear.GetProperty("equipment"), "artifact2"),
        },
        Favourites = [.. gear.GetProperty("favourites").EnumerateArray().Select(id => id.GetString()!)],
    };

    /// <summary>A case's sheet with its gear and its context reading that gear (the shipped races, Limitless as the case says).</summary>
    static (ActorSheet Sheet, SheetContext Context) Wearer(JsonElement input)
    {
        var sheet = SheetCases.Sheet(input.GetProperty("sheet")) with { Gear = Gear(input.GetProperty("gear")) };
        var context = Rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)) with
        {
            Limitless = input.TryGetProperty("limitless", out var l) && l.GetBoolean(),
        };
        return (sheet, context);
    }

    /// <summary>The sheet the items part's descriptions were measured on: a human at Level 40 with 50 in each attribute.</summary>
    static ActorSheet ItemsSheet => new()
    {
        Race = "human", Level = 40, ClassPoints = 0, Attributes = AttributeSet.All(50), Hp = 100, Mana = 100,
    };

    static readonly string[] RampKeys = ["ramp", "rampDecimals"];

    /// <summary>The old effect and the port's alike, a masterwork artifact's ramps left out (they stay the artifact record's, step 8).</summary>
    static string? EffectDifference(JsonElement old, Effect effect) =>
        ForgeOldForms.Difference(OldEffects.Comparable(old, RampKeys), OldEffects.ToOld(effect));

    [Fact]
    public void EveryIdIsTheOldGamesItemWithItsLabels()
    {
        var rules = Rules;
        var context = rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));
        var wrong = new List<string>();
        var families = new HashSet<string>(StringComparer.Ordinal);
        var count = 0;
        foreach (var (_, output) in Part("items"))
            foreach (var entry in output.EnumerateArray())
            {
                count++;
                var id = entry.GetProperty("id").GetString()!;
                var found = rules.Get(id);
                var problems = new List<string>();
                void Same<T>(string what, T expected, T actual)
                {
                    if (!EqualityComparer<T>.Default.Equals(expected, actual))
                        problems.Add($"{what}: {expected}, port {actual}");
                }
                Same("found", entry.GetProperty("found").GetBoolean(), found is not null);
                var item = found ?? ItemRules.Unavailable(id);
                families.Add(item.Unavailable ? "unavailable" : item.Forge is not null ? item.Forge.GetType().Name : item.Category);
                var old = entry.GetProperty("item");
                Same("id", S(old, "id"), item.Id);
                Same("category", S(old, "category"), item.Category);
                Same("name", S(old, "name"), item.Name);
                Same("type", S(old, "type"), item.Type);
                Same("rarity", S(old, "rarity"), item.Rarity);
                Same("description", S(old, "description"), item.Description);
                Same("unavailable", old.GetProperty("unavailable").GetBoolean(), item.Unavailable);
                if (!item.Unavailable)
                {
                    Same("price", R(N(old.GetProperty("priceSilver"))), R(item.PriceSilver));
                    foreach (var (key, value) in new[] { ("catalogueAvailable", item.CatalogueAvailable), ("shopAvailable", item.ShopAvailable),
                        ("playerSellable", item.PlayerSellable), ("droppable", item.Droppable), ("automaticDrop", item.AutomaticDrop) })
                        if (old.GetProperty(key).ValueKind != JsonValueKind.Null)
                            Same(key, old.GetProperty(key).ValueKind == JsonValueKind.True, value);
                }
                var offer = old.GetProperty("shopOffer");
                Same("shop offer", offer.ValueKind == JsonValueKind.Null ? null : $"{S(offer, "regionId")}/{S(offer, "settlementId")}/{S(offer, "costItemId")}/{N(offer.GetProperty("costQuantity"))}",
                    item.ShopOffer is { } o ? $"{o.RegionId}/{o.SettlementId}/{o.CostItemId}/{o.CostQuantity}" : null);
                Same("sold at", S(old, "soldAt"), item.SoldAt);
                Same("level", old.GetProperty("level").ValueKind == JsonValueKind.Null ? (double?)null : N(old.GetProperty("level")), item.ArtifactLevel);
                Same("base", S(old, "masterworkArtifactBaseId"), item.ArtifactBaseId);
                Same("handed", old.GetProperty("handed").ValueKind == JsonValueKind.Null ? (int?)null : old.GetProperty("handed").GetInt32(), item.Handed);
                Same("forged level", old.GetProperty("forgedLevel").ValueKind == JsonValueKind.Null ? (int?)null : old.GetProperty("forgedLevel").GetInt32(), item.ForgedSpec?.Level);
                Same("masterwork", S(old, "masterwork"), item.ForgedSpec is { } spec ? (string.IsNullOrEmpty(spec.Masterwork) ? null : spec.Masterwork) : item.Forge?.MasterworkTemplate);
                var effects = old.GetProperty("effects").EnumerateArray().ToList();
                Same("effects", effects.Count, item.Effects.Count);
                for (var i = 0; i < Math.Min(effects.Count, item.Effects.Count); i++)
                    if (EffectDifference(effects[i], item.Effects[i]) is { } difference)
                        problems.Add($"effect {i}: {difference}");
                var labels = entry.GetProperty("labels");
                Same("kind", S(labels, "kind"), ItemRules.ItemKindLabel(item));
                Same("category label", S(labels, "category"), ItemRules.ItemCategoryLabel(item.Category));
                Same("type label", S(labels, "type"), ItemRules.ItemTypeLabel(item.Type));
                Same("rarity label", S(labels, "rarity"), ItemRules.ItemRarityLabel(item.Rarity));
                Same("is masterwork", labels.GetProperty("masterwork").GetBoolean(), ItemRules.IsMasterworkEquipment(item));
                Same("is exotic", labels.GetProperty("exotic").GetBoolean(), ItemRules.IsExoticEquipment(item));
                Same("item level", N(labels.GetProperty("itemLevel")), ItemRules.ItemLevel(item));
                Same("wearable", labels.GetProperty("wearable").GetBoolean(), ItemRules.Wearable(item, false));
                Same("note", S(labels, "note"), ItemRules.LimitlessNote(item, false));
                if (S(labels, "purchasePrice") is { } purchase)
                    Same("purchase price", purchase, rules.PurchasePriceLabel(item));
                Same("sale price", S(labels, "salePrice"), ItemRules.SalePriceLabel(item));
                Same("availability", S(labels, "availability"), item.IsForged ? rules.ForgedAvailability(item, (_, _) => S(labels, "place")) : null);
                var description = labels.GetProperty("description");
                Same("description with power", description.ValueKind == JsonValueKind.String ? description.GetString() : "error",
                    rules.ItemDescription(item, ItemsSheet, context));
                var oldRows = labels.GetProperty("stats");
                if (oldRows.ValueKind == JsonValueKind.Array)
                {
                    var rows = rules.EquipmentItemStats(item, ItemsSheet, context);
                    Same("rows", string.Join("; ", oldRows.EnumerateArray().Select(r => $"{S(r, "label")} = {S(r, "value")} ({S(r, "title")})")),
                        string.Join("; ", rows.Select(r => $"{r.Label} = {r.Value} ({r.Title})")));
                }
                else
                    problems.Add($"the old details' rows threw: {oldRows.GetRawText()}");
                var effectLabels = labels.GetProperty("effects").EnumerateArray().ToList();
                for (var i = 0; i < Math.Min(effectLabels.Count, item.Effects.Count); i++)
                    Same($"effect label {i}", effectLabels[i].ValueKind == JsonValueKind.String ? effectLabels[i].GetString() : "error", rules.EffectLabel(item.Effects[i], context));
                if (problems.Count > 0)
                    wrong.Add($"{id}: {string.Join("; ", problems)}");
            }
        Assert.True(count > 500, $"{count} items");
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {count} items differ:\n" + string.Join("\n", wrong.Take(25)));
        Assert.Superset(new HashSet<string> { "artifact", "key-item", "unavailable", "ForgeWeaponItem", "ForgeArmorItem", "ForgeRuneItem", "ForgePlaceholderItem" }, families);
    }

    [Fact]
    public void ASheetWearingGearIsTheOldGamesSheet()
    {
        var wrong = new List<string>();
        var count = 0;
        foreach (var (input, output) in Part("values"))
        {
            count++;
            var (sheet, context) = Wearer(input);
            var problems = new List<string>();
            void Number(string what, double expected, double actual)
            {
                if (!OldGameReference.Same(expected, actual))
                    problems.Add($"{what}: {R(expected)}, port {R(actual)}");
            }
            void Same<T>(string what, T expected, T actual)
            {
                if (!EqualityComparer<T>.Default.Equals(expected, actual))
                    problems.Add($"{what}: {expected}, port {actual}");
            }
            var values = ActorRules.Evaluate(sheet, context, false);
            var old = output.GetProperty("sheet");
            foreach (var a in AttributeKeys.All)
                Number($"current {a}", N(old.GetProperty("currentAttributes").GetProperty(a)), values.CurrentAttributes[a]);
            foreach (var d in DefenseKeys.All)
            {
                var shown = d == DefenseKeys.Armor ? values.Defenses.Armor : values.Defenses.Evasion;
                Number($"{d} modified", N(old.GetProperty(d).GetProperty("modified")), shown.Modified);
                Number($"{d} current", N(old.GetProperty(d).GetProperty("current")), shown.Current);
            }
            Number("max HP", N(old.GetProperty("maxHp")), values.MaxHp);
            Number("max Mana", N(old.GetProperty("maxMana")), values.MaxMana);
            Number("HP", N(old.GetProperty("hp")), values.Hp);
            Number("Mana", N(old.GetProperty("mana")), values.Mana);
            var current = ActorRules.CurrentAttributes(sheet, context);
            var defense = Rules.EquipmentDefense(sheet, context, current);
            var oldDefense = output.GetProperty("defense");
            Number("equipment armor", N(oldDefense.GetProperty("armor")), defense.Armor);
            Number("equipment evasion debuff", N(oldDefense.GetProperty("evasionDebuff")), defense.EvasionDebuff);
            Number("equipment evasion flat", N(oldDefense.GetProperty("evasionFlat")), defense.EvasionFlat);
            Number("equipment evasion percent", N(oldDefense.GetProperty("evasionPercent")), defense.EvasionPercent);
            var totals = Rules.EquipmentTotals(sheet);
            Number("armor cap", N(output.GetProperty("caps").GetProperty("armor")), totals.DefenseCap.Armor);
            Number("evasion cap", N(output.GetProperty("caps").GetProperty("evasion")), totals.DefenseCap.Evasion);
            Same("speed lock", output.GetProperty("speedLock").GetBoolean(), totals.SpeedLock);
            foreach (var probe in output.GetProperty("items").EnumerateArray())
            {
                var id = probe.GetProperty("id").GetString()!;
                var item = Rules.Get(id);
                if (item is null)
                {
                    problems.Add($"{id}: the port finds no item");
                    continue;
                }
                Number($"{id} power", N(probe.GetProperty("power")), Rules.ItemPower(item, sheet, context));
                if (probe.TryGetProperty("hit", out var hit))
                {
                    Number($"{id} hit", N(hit), Rules.HitChance(item, sheet, context));
                    Number($"{id} crit rating", N(probe.GetProperty("critRating")), Rules.CritRatingOf(item, sheet, context).Total);
                    Number($"{id} crit chance", N(probe.GetProperty("critChance")), Rules.CritChance(item, sheet, context));
                    Same($"{id} crit title", S(probe, "critTitle"), Rules.CritChanceTitle(item, sheet, context));
                    Same($"{id} crit damage", S(probe, "critDamage"), ItemRules.CritDamageLabel(item));
                }
                if (probe.TryGetProperty("armorValue", out var armorValue))
                    Number($"{id} armor value", N(armorValue), Rules.ForgedArmorValue(item, sheet, context));
                Same($"{id} description", S(probe, "description"), Rules.ItemDescription(item, sheet, context));
                var rows = Rules.EquipmentItemStats(item, sheet, context);
                var oldRows = probe.GetProperty("stats").EnumerateArray().ToList();
                Same($"{id} rows", oldRows.Count, rows.Count);
                for (var i = 0; i < Math.Min(oldRows.Count, rows.Count); i++)
                    Same($"{id} row {i}", $"{S(oldRows[i], "label")} = {S(oldRows[i], "value")} ({S(oldRows[i], "title")})", $"{rows[i].Label} = {rows[i].Value} ({rows[i].Title})");
            }
            if (problems.Count > 0)
                wrong.Add($"case {count} ({input.GetProperty("sheet").GetProperty("race")}): {string.Join("; ", problems)}");
        }
        Assert.True(count > 100, $"{count} cases");
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {count} sheets differ:\n" + string.Join("\n", wrong.Take(15)));
    }

    [Fact]
    public void TheEquipRulesAndTheirMessagesAreTheOldGames()
    {
        var wrong = new List<string>();
        var count = 0;
        foreach (var (input, output) in Part("equip"))
        {
            count++;
            var (sheet, context) = Wearer(input);
            var action = input.GetProperty("action");
            var problems = new List<string>();
            void Same<T>(string what, T expected, T actual)
            {
                if (!EqualityComparer<T>.Default.Equals(expected, actual))
                    problems.Add($"{what}: {expected}, port {actual}");
            }
            var before = output.GetProperty("before");
            var equipment = sheet.GearOrEmpty.Equipment;
            Same("two-handed", before.GetProperty("twoHanded").GetBoolean(), Rules.IsTwoHandedEquipped(equipment));
            Same("counts", string.Join(",", before.GetProperty("counts").EnumerateObject().Select(p => $"{p.Name}={p.Value}").Order(StringComparer.Ordinal)),
                string.Join(",", Rules.RequiredCounts(equipment).Select(c => $"{c.Id}={c.Count}").Order(StringComparer.Ordinal)));
            var item = S(action, "id") is { } id ? Rules.Get(id) : null;
            if (S(action, "id") is not null)
            {
                Same("found", before.GetProperty("found").GetBoolean(), item is not null);
                Same("slots", string.Join(",", before.GetProperty("slots").EnumerateArray().Select(s => s.GetString())),
                    string.Join(",", ItemRules.EquipSlots(item, sheet, context).Select(EquipmentSlots.Key)));
                foreach (var slot in EquipmentSlots.All)
                {
                    var key = EquipmentSlots.Key(slot);
                    Same($"can equip {key}", before.GetProperty("canEquip").GetProperty(key).GetBoolean(), Rules.CanEquip(item, slot, sheet, context));
                    var candidate = before.GetProperty("candidates").GetProperty(key);
                    Same($"candidate {key}", candidate.ValueKind == JsonValueKind.Null ? null : Slots(candidate), Rules.Candidate(item, slot, sheet, context) is { } c ? Slots(c) : null);
                }
            }
            GearAction? result = S(action, "kind") switch
            {
                "equip" => item is null ? null : Rules.Equip(item, EquipmentSlots.OfKey(S(action, "slot"))!.Value, sheet, context),
                "unequip" => Rules.Unequip(EquipmentSlots.OfKey(S(action, "slot"))!.Value, sheet),
                "favourite" => Rules.ToggleFavourite(S(action, "id")!, sheet),
                "enforce" => new GearAction(Rules.EnforceRaceRestrictions(sheet, context), null, false),
                var kind => throw new InvalidDataException("an action the test doesn't know: " + kind),
            };
            var after = result?.Sheet ?? sheet;
            Same("message", S(output, "message"), result?.Message);
            if (output.GetProperty("success").ValueKind != JsonValueKind.Null)
                Same("success", output.GetProperty("success").GetBoolean(), result?.Success);
            if (output.GetProperty("changed").ValueKind != JsonValueKind.Null)
                Same("changed", output.GetProperty("changed").GetBoolean(), after != sheet);
            Same("equipment after", Slots(output.GetProperty("equipment")), Slots(after.GearOrEmpty.Equipment));
            Same("favourites after", string.Join(",", output.GetProperty("favourites").EnumerateArray().Select(f => f.GetString())), string.Join(",", after.GearOrEmpty.Favourites));
            if (problems.Count > 0)
                wrong.Add($"case {count} {action.GetRawText()}: {string.Join("; ", problems)}");
        }
        Assert.True(count > 200, $"{count} cases");
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {count} cases differ:\n" + string.Join("\n", wrong.Take(20)));
    }

    /// <summary>
    /// Rules no shipped item shows, on data a mod could ship (masterworks replaced by an overlay mounted over the game's):
    /// a two-handed weapon's Evasion percent counted once though its id is in both hands (the old
    /// <c>equippedWeaponItems</c>, 1254–1261, and 1323), an armour cap on the Armor a weapon's power reads (the old
    /// <c>calculateArmorForWeapon</c>, 3651, through <c>equippedDefenseCap</c>, 1238–1242), and a standalone X in a
    /// description standing for the power, every one (3709).
    /// </summary>
    [Fact]
    public void ModdedItemsFollowTheOldRules()
    {
        using var scratch = new ScratchFolder();
        var masterworks = Path.Combine(RaceOracle.Engine, "Assets", "Data", "data", "forge", "masterworks");
        var overlay = scratch["overlay/data/forge/masterworks"];
        Directory.CreateDirectory(overlay);
        // Giantslayer (a greatsword) with +10% Evasion; Godforged Plate capping Armor at 50 instead of Evasion at 0.
        var giant = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(masterworks, "giantslayer.json")))!.AsObject();
        giant["$types"]!["effect.evasion-percent"] = 1;
        giant["effects"]!.AsArray().Add(new System.Text.Json.Nodes.JsonObject { ["$type"] = "effect.evasion-percent", ["amount"] = 10 });
        File.WriteAllText(Path.Combine(overlay, "giantslayer.json"), giant.ToJsonString());
        var plate = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(masterworks, "godforged-plate.json")))!.AsObject();
        plate["effects"]![0]!["target"] = "armor";
        plate["effects"]![0]!["amount"] = 50;
        File.WriteAllText(Path.Combine(overlay, "godforged-plate.json"), plate.ToJsonString());
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(scratch["overlay"])]);
        var rules = ItemRules.Load(data);
        var forge = rules.Forge;
        string Forged(string key, int level) => forge.Encode(forge.GenerateMasterwork(key, level, () => 0.5)!);
        var context = rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));
        ActorSheet Wearing(ActorEquipment equipment, params string[] items) =>
            new() { Race = "human", Level = 100, Attributes = AttributeSet.All(60), Gear = new ActorGear { Items = items, Equipment = equipment } };

        var sword = Forged("giantslayer", 60);
        Assert.True(rules.Get(sword)!.TwoHanded);
        var both = Wearing(new() { PrimaryHand = sword, OffHand = sword }, sword);
        Assert.Equal(10, rules.EquipmentDefense(both, context, ActorRules.CurrentAttributes(both, context)).EvasionPercent);

        var hammer = Forged("jackhammer", 100);
        var plateId = Forged("godforged-plate", 100);
        var armoured = Wearing(new() { PrimaryHand = hammer, OffHand = hammer, Armor = plateId }, hammer, plateId);
        var values = ActorRules.CurrentAttributes(armoured, context);
        Assert.True(rules.EquipmentDefense(armoured, context, values).Armor > 50, "the plate gives more than the cap");
        Assert.Equal(50, rules.ArmorForWeapon(armoured, context, values));
        Assert.Equal(50, rules.EquipmentTotals(armoured).DefenseCap.Armor);

        var described = new GameItem { Id = "artifact-x", Category = "artifact", Description = "X and [X], X-ray, XX, X." };
        Assert.Equal("0 and 0, 0-ray, XX, 0.", rules.ItemDescription(described, Wearing(new()), context));
    }

    /// <summary>The equip buttons' words (app.js 4229: "Armor", else the slot's label without " hand" and its first "-").</summary>
    [Fact]
    public void TheEquipButtonsAreTheOldWords() =>
        Assert.Equal(["Primary", "Off hand", "Armor", "Artifact I", "Artifact II"], EquipmentSlots.All.Select(ItemRules.EquipButtonLabel));

    static string Slots(JsonElement equipment) =>
        string.Join("|", EquipmentSlots.All.Select(slot => S(equipment, EquipmentSlots.Key(slot)) ?? "-"));

    static string Slots(ActorEquipment equipment) =>
        string.Join("|", EquipmentSlots.All.Select(slot => equipment[slot] ?? "-"));
}
