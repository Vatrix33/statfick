using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// The old potions outside a battle (the oracle's <c>town-potions</c>; GM6 step A6; Docs/Game/Towns.md, "How it works") beside
/// <see cref="PotionRules"/>: every consumable on a hurt hero, a healthy one, an undead and three companions, then the edges, each
/// use from the state the old game was in. Where the port parts from it on purpose the test names the fault or decision and
/// counts the uses.
/// </summary>
public class OldPotionTests
{
    static readonly ItemRules Items = ItemRulesTests.Rules;

    /// <summary>What the port does otherwise on purpose, and how often.</summary>
    static readonly Dictionary<string, int> OnPurpose = new()
    {
        ["GM6-12, A 4: the three cures work only in battle, and it says so"] = 129,
        ["A 5: nothing heals an undead, who isn't at full strength"] = 10,
        ["GM6-13, A 24: an undead companion isn't healed either"] = 6,
        ["GM6-13, A 25: Shared Supplies' 5 % count outside a battle too"] = 10,
        ["what nobody can drink isn't of use in a battle either"] = 9,
    };

    [Fact]
    public void EveryPotionDoesWhatItDid()
    {
        var context = Items.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));
        var rules = new PotionRules(Items, context);
        var (wrong, differs, same) = (new List<string>(), new SortedDictionary<string, int>(StringComparer.Ordinal), 0);
        var cases = OldGameReference.Load("town-potions").Cases;
        Assert.Equal(330, cases.Count);
        foreach (var (input, output) in cases)
        {
            var name = input.GetProperty("name").GetString()!;
            var start = output.GetProperty("start");
            var person = input.GetProperty("hero");
            var hero = Sheet(person, start);
            IReadOnlyList<Drinker> companions = [.. Many(input, "companions").Select((one, at) => new Drinker($"companion-{at + 1}", $"Companion {at + 1}", Sheet(one, start.GetProperty("companions").GetProperty($"companion-{at + 1}"))))];
            var bonuses = person.TryGetProperty("classes", out _) ? new PotionBonuses(RestorePercent: 5) : PotionBonuses.None;
            var max = start.GetProperty("max");
            Assert.Equal((name, max.GetProperty("hero").ToString()), (name, Full(hero)));
            Assert.Equal((name, max.GetProperty("companions").ToString()), (name, $"[{string.Join(",", companions.Select(one => Full(one.Sheet)))}]"));

            foreach (var (action, step) in input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray()))
            {
                if (action.GetProperty("do").GetString() == "use")
                {
                    var id = action.GetProperty("id").GetString()!;
                    var on = action.TryGetProperty("on", out var other) ? other.GetString() : null;
                    var ours = rules.Drink(id, on, hero, companions, bonuses, () => throw new InvalidOperationException("no draw"));
                    var said = step.GetProperty("said").GetString()!;
                    if (ours.Refusal is not null)
                        Assert.True(ReferenceEquals(ours.Hero, hero) && ReferenceEquals(ours.Companions, companions), name);
                    var (theirs, others) = (After(hero, step), After(companions, step));
                    if (said == ours.Message)
                    {
                        same++;
                        Assert.Equal((name, step.TryGetProperty("refused", out _)), (name, ours.Refusal is not null));
                        Assert.True(ours.Hero == theirs && ours.Companions.SequenceEqual(others), $"{name}: {action}: {ours}");
                    }
                    else if (Reason(id, said, on is null ? hero : companions.FirstOrDefault(one => one.Id == on)?.Sheet, bonuses, ours) is { } why)
                        differs[why] = differs.GetValueOrDefault(why) + 1;
                    else
                        wrong.Add($"{name}: {action}: \"{said}\", port \"{ours.Message}\"");
                }
                (hero, companions) = (After(hero, step), After(companions, step));
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count}\n" + string.Join("\n", wrong));
        Assert.Equal(OnPurpose.OrderBy(one => one.Key, StringComparer.Ordinal), differs);
        Assert.Equal(804, same);

        string Full(ActorSheet sheet) => $"[{ActorRules.MaxHp(sheet, context)},{ActorRules.MaxMana(sheet, context)}]";
    }

    // Why the port says something else, or null when nothing explains it.
    static string? Reason(string id, string said, ActorSheet? drinker, PotionBonuses bonuses, PotionUse ours)
    {
        var (undead, change) = (drinker?.Race == "undead", ours.Message[(ours.Message.IndexOf(':') + 1)..]);
        return ours.Refusal switch
        {
            PotionRefusal.OnlyInBattle when id is "consumable-antidote" or "consumable-clarity-draught" && said == "Nothing to cure outside battle."
                || id == "consumable-purging-elixir" && said == "Already at full strength." => "GM6-12, A 4: the three cures work only in battle, and it says so",
            PotionRefusal.CantBeHealed when undead && said == "Already at full strength." => "A 5: nothing heals an undead, who isn't at full strength",
            PotionRefusal.CantBeHealed when undead && said.StartsWith("Companion 2 drinks", StringComparison.Ordinal) => "GM6-13, A 24: an undead companion isn't healed either",
            null when undead && ours.Hp == 0 && said.StartsWith("Companion 2 drinks", StringComparison.Ordinal) && said.EndsWith("," + change, StringComparison.Ordinal) => "GM6-13, A 24: an undead companion isn't healed either",
            null when bonuses.RestorePercent > 0 && said.StartsWith("You drink", StringComparison.Ordinal) => "GM6-13, A 25: Shared Supplies' 5 % count outside a battle too",
            PotionRefusal.NotAPotion when said == "Only in battle." => "what nobody can drink isn't of use in a battle either",
            _ => null,
        };
    }

    static IEnumerable<JsonElement> Many(JsonElement of, string name) => of.TryGetProperty(name, out var list) ? list.EnumerateArray() : [];
    static string[] Texts(JsonElement of, string name) => [.. Many(of, name).Select(one => one.GetString()!)];
    static int Number(JsonElement of, string name, int otherwise) => of.TryGetProperty(name, out var number) ? number.GetInt32() : otherwise;

    static string? Worn(JsonElement of, string slot) => of.TryGetProperty(slot, out var id) ? id.GetString() : null;

    static ActorSheet Sheet(JsonElement person, JsonElement start) => new()
    {
        Race = person.TryGetProperty("race", out var race) ? race.GetString() : "human", Level = Number(person, "level", 1),
        Attributes = person.TryGetProperty("attributes", out var own) ? AttributeSet.From(key => Number(own, key, 0)) : AttributeSet.All(40),
        Hp = start.GetProperty("hp").GetInt32(), Mana = start.GetProperty("mana").GetInt32(),
        Gear = new()
        {
            Items = Texts(person, "items"), Favourites = Texts(person, "favourites"),
            Equipment = person.TryGetProperty("equipment", out var worn) ? new() { Artifact1 = Worn(worn, "artifact1"), Artifact2 = Worn(worn, "artifact2") } : new(),
        },
    };

    static ActorSheet After(ActorSheet sheet, JsonElement step) => sheet with
    {
        Hp = Number(step, "hp", sheet.Hp), Mana = Number(step, "mana", sheet.Mana),
        Gear = sheet.GearOrEmpty with
        {
            Items = step.TryGetProperty("pack", out _) ? Texts(step, "pack") : sheet.GearOrEmpty.Items,
            Favourites = step.TryGetProperty("favourites", out _) ? Texts(step, "favourites") : sheet.GearOrEmpty.Favourites,
        },
    };

    static IReadOnlyList<Drinker> After(IReadOnlyList<Drinker> companions, JsonElement step) => !step.TryGetProperty("companions", out var changed) ? companions
        : [.. companions.Select(one => changed.TryGetProperty(one.Id, out var now) ? one with { Sheet = After(one.Sheet, now) } : one)];
}
