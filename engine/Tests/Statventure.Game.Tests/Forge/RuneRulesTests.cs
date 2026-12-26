using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Tests;

/// <summary>
/// The runes in a piece (<c>ForgeRules.Runes.cs</c>, GM7 step A18) against the old forge's on the cases of
/// Reference/old-game/magic-runes.json that are the forge's alone (Tools/OldGameOracle/modules/magic-runes.cjs); the visits to the
/// circles are <see cref="OldRuneTests"/>'.
/// </summary>
public class RuneRulesTests
{
    static ForgeRules Rules => ForgeItemForms.Rules;

    static List<(JsonElement Input, JsonElement Output)> Cases(string kind) =>
        [.. OldGameReference.Load("magic-runes").Cases.Where(one => one.Input.TryGetProperty(kind, out _))];

    static string Name(JsonElement input) => input.GetProperty("name").GetString()!;

    /// <summary>Which of the runes go beside what a piece holds, and why the others don't: every type, the staffs and wands, the masterworks, fixed runes (W 13).</summary>
    [Fact]
    public void WhatGoesBesideWhatIsTheOldForges()
    {
        var cases = Cases("beside");
        Assert.Equal(187, cases.Count);
        var wrong = new List<string>();
        var reasons = new Dictionary<string, int>();
        foreach (var (input, output) in cases)
        {
            var spec = Rules.Decode(input.GetProperty("beside").GetString())!;
            var ours = Rules.RuneIds.ToLookup(rune => Rules.RuneConflict(spec, rune) is { Length: > 0 } why ? why : "fits");
            foreach (var reason in ours.Select(one => one.Key).Union(output.EnumerateObject().Select(one => one.Name)))
            {
                var theirs = output.TryGetProperty(reason, out var runes) ? string.Join(" ", runes.EnumerateArray()) : "";
                reasons[reason] = reasons.GetValueOrDefault(reason) + ours[reason].Count();
                if (theirs != string.Join(" ", ours[reason]))
                    wrong.Add($"{Name(input)}, {reason}: {theirs}, port {string.Join(" ", ours[reason])}");
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(20)));
        Assert.Equal(["A rune of this kind is already slotted", "No empty rune slot", "This rune is already slotted", "fits"], reasons.Keys.Order(StringComparer.Ordinal));
        Assert.All(reasons.Values, count => Assert.True(count > 20, string.Join(", ", reasons)));
        Assert.Equal("Unknown rune", Rules.RuneConflict(Rules.Decode(cases[0].Input.GetProperty("beside").GetString())!, "nothing"));
    }

    /// <summary>A piece as the cases tell of it: its id, name, rarity and price, or that there is none.</summary>
    static JsonObject Said(string? id) => id is not null && Rules.Item(id) is { } item
        ? new() { ["id"] = id, ["name"] = item.Name, ["rarity"] = item.Rarity, ["price"] = item.PriceSilver } : new() { ["nothing"] = true };

    // Its numbers, without what Said tells.
    static JsonObject Numbers(string id)
    {
        var item = Rules.Item(id)!;
        var numbers = ForgeItemForms.Lean(ForgeItemForms.Item(Rules, item)!, item.Category == "armor" ? "armor" : "weapon", 0, texts: false);
        foreach (var told in new[] { "name", "rarity", "priceSilver" })
            Assert.True(numbers.Remove(told));
        return numbers;
    }

    /// <summary>
    /// Runes fitted one after another and taken out again: the new piece each time, with its id, name, rarity and price, its numbers with
    /// all of them in, what fitting and taking out costs, and why one doesn't go in.
    /// </summary>
    [Fact]
    public void RunesFittedAndTakenOutAreTheOldForges()
    {
        var cases = Cases("fit");
        Assert.Equal(184, cases.Count);
        var wrong = new List<string>();
        var (fitted, refused) = (0, new HashSet<string>());
        foreach (var (input, output) in cases)
        {
            var id = input.GetProperty("fit").GetString()!;
            var (steps, runes) = (new JsonArray(), new List<string>());
            foreach (var rune in input.GetProperty("runes").EnumerateArray().Select(one => one.GetString()!))
            {
                if (Rules.WithRune(id, rune) is { } next)
                {
                    runes.Add(rune);
                    steps.Add(Said(id = next));
                    continue;
                }
                var why = Rules.Decode(id) is { } spec ? Rules.RuneConflict(spec, rune) : null;
                refused.Add(why ?? "no piece");
                steps.Add(new JsonObject { ["why"] = why });
            }
            var ours = new JsonObject { ["steps"] = steps };
            if (runes.Count > 0)
            {
                fitted += runes.Count;
                ours["numbers"] = Numbers(id);
                (ours["fitting"], ours["removal"]) = (runes.Sum(Rules.RuneFitPrice), runes.Sum(Rules.RuneRemovalPrice));
                ours["out"] = new JsonArray([.. runes.Select(rune => Said(id = Rules.WithoutRune(id, rune)!))]);
                if (Rules.FixedRunes(Rules.Decode(id)!).Count > 0)
                    ours["bare"] = Numbers(id);
            }
            if (ForgeOldForms.Difference(output, ours) is { } difference)
                wrong.Add($"{Name(input)}: {difference}");
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(20)));
        Assert.Equal(["A rune of this kind is already slotted", "No empty rune slot", "This rune is already slotted", "Unknown rune", "no piece"], refused.Order(StringComparer.Ordinal));
        Assert.Equal(314, fitted);
        foreach (var (input, output) in Cases("take"))
            Assert.Null(ForgeOldForms.Difference(output, Said(Rules.WithoutRune(input.GetProperty("take").GetString(), input.GetProperty("rune").GetString()!)), Name(input)));
        Assert.Equal(4, Cases("take").Count);
    }

    /// <summary>
    /// A fixed rune is a masterwork's own: in no slot and not in its id, never taken out, yet it counts beside the others, and gives what it
    /// gives (the old <c>runMasterworkElementalRuneChecks</c>, masterwork-elementals-browser.js 70–90, but for its window).
    /// </summary>
    [Theory]
    [InlineData("tidepiercer", "humidity", "water")]
    [InlineData("first-comet", "basalt", "earth")]
    [InlineData("peace-and-balance", "breeze", "wind")]
    [InlineData("kugelblitz", "charge", "lightning")]
    public void AWeaponsFixedRuneIsPartOfIt(string key, string rune, string element)
    {
        var spec = Slotted(key);
        var id = Rules.Encode(spec);
        Assert.Equal([rune], Rules.FixedRunes(spec));
        Assert.DoesNotContain(rune, spec.Runes);
        Assert.DoesNotContain(Rules.Tables.Runes[rune].Code, id[id.LastIndexOf("-s", StringComparison.Ordinal)..]);
        var share = ((ForgeWeaponItem)Rules.Item(id)!).ElementShare!;
        Assert.Equal((element, 50), (share.Element, share.Percent));
        Assert.Null(Rules.WithoutRune(id, rune));
        foreach (var other in new[] { "cinder", "tarot" })
            Assert.Equal("A rune of this kind is already slotted", Rules.RuneConflict(spec, other));
        Assert.Equal("", Rules.RuneConflict(spec, Rules.RuneIds.First(other => Rules.Tables.Runes[other].Group != "element")));
    }

    /// <summary>The same check's part about Avalanche and the Plasma Blade.</summary>
    [Fact]
    public void AnArmoursFixedRuneIsPartOfIt()
    {
        var spec = Slotted("avalanche");
        Assert.Equal(["still"], Rules.FixedRunes(spec));
        Assert.DoesNotContain("still", spec.Runes);
        Assert.Equal(25, Rules.ArmorTotals(spec).Resist["ice"] - Rules.ArmorTotals(spec with { Masterwork = null }).Resist.GetValueOrDefault("ice"));
        Assert.Equal(("This rune is already slotted", ""), (Rules.RuneConflict(spec, "still"), Rules.RuneConflict(spec, "cinder")));
        var slotted = Rules.Decode(Rules.WithRune(Rules.Encode(spec), "cinder"))!;
        Assert.Equal("still, cinder", string.Join(", ", Rules.FixedRunes(slotted).Concat(slotted.Runes)));
        var plasma = Rules.GenerateMasterwork("plasma-blade", 40, Draws.From(1).Next)!;
        Assert.Equal((0, 0), (plasma.Slots, Rules.FixedRunes(plasma).Count));
    }

    // A masterwork of Level 90 with an empty slot.
    static ForgeSpec Slotted(string key) => Rules.GenerateMasterwork(key, 90, Draws.From(3).Next)! with { Slots = 2, Runes = [] };
}
