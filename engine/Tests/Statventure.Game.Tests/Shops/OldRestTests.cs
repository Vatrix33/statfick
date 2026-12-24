using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>One step of an old visit to an inn or a camp: the party and the place as the old game had them before it, and what it did.</summary>
sealed record OldRestStep(string Name, JsonElement Action, JsonElement Step, JsonElement Max, ActorSheet Hero, IReadOnlyList<Drinker> Companions, RestPlace? Place, double KeepChance);

/// <summary>The old game's visits to its inns and its camps (the oracle's <c>town-rest</c>), step by step.</summary>
static class OldRests
{
    static readonly Dictionary<string, string> Names = OldGameReference.Load("town-data").Cases.First(c => c.Input.TryGetProperty("list", out var list) && list.GetString() == "settlements")
        .Output.EnumerateArray().ToDictionary(place => place.GetProperty("id").GetString()!, place => place.GetProperty("name").GetString()!);

    // What the classes' levels in the old visits give, in percent.
    static readonly Dictionary<string, (int Level, double Chance)> Keepers = new() { ["traveler"] = (2, 50), ["pilgrim"] = (2, 25), ["cartographer"] = (4, 20) };

    public static IEnumerable<OldRestStep> Steps()
    {
        foreach (var (input, output) in OldGameReference.Load("town-rest").Cases)
        {
            var start = output.GetProperty("start");
            var person = input.GetProperty("hero");
            var hero = Sheet(person, start) with { Purse = PurseOf(start.GetProperty("purse")) };
            IReadOnlyList<Drinker> companions = [.. Many(input, "companions").Select((one, at) => new Drinker($"companion-{at + 1}", $"Companion {at + 1}", Sheet(one, start.GetProperty("companions").GetProperty($"companion-{at + 1}"))))];
            var place = input.GetProperty("place")[1].GetString() is { } id ? new RestPlace(Names[id], OldTowns.Settlements[id].CastleCity) : null;
            var levels = person.TryGetProperty("classes", out var classes) ? classes.EnumerateObject().ToDictionary(one => one.Name, one => one.Value.GetInt32()) : [];
            var chance = Keepers.Where(keeper => levels.GetValueOrDefault(keeper.Key) >= keeper.Value.Level).Sum(keeper => keeper.Value.Chance);
            foreach (var (action, step) in input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray()))
            {
                yield return new(input.GetProperty("name").GetString()!, action, step, start.GetProperty("max"), hero, companions, place, chance);
                (hero, companions) = (After(hero, step), After(companions, step));
            }
        }
    }

    static IEnumerable<JsonElement> Many(JsonElement of, string name) => of.TryGetProperty(name, out var list) ? list.EnumerateArray() : [];
    static string[] Texts(JsonElement of, string name) => [.. Many(of, name).Select(one => one.GetString()!)];
    static int Number(JsonElement of, string name, int otherwise) => of.TryGetProperty(name, out var number) ? number.GetInt32() : otherwise;

    static Purse PurseOf(JsonElement coins)
    {
        int At(int place) => coins[place].ValueKind == JsonValueKind.Number ? coins[place].GetInt32() : 0;
        return new() { Silver = At(0), Gold = At(1), Platinum = At(2) };
    }

    static ActorSheet Sheet(JsonElement person, JsonElement start)
    {
        var worn = new ActorEquipment();
        if (person.TryGetProperty("equipment", out var slots))
            foreach (var slot in EquipmentSlots.All)
                worn = worn.With(slot, slots.TryGetProperty(EquipmentSlots.Key(slot), out var id) ? id.GetString() : null);
        return new()
        {
            Race = person.TryGetProperty("race", out var race) ? race.GetString() : "human", Level = Number(person, "level", 1),
            Attributes = person.TryGetProperty("attributes", out var own) ? AttributeSet.From(key => Number(own, key, 0)) : AttributeSet.All(40),
            // The old results leave out a number that is 0.
            Hp = Number(start, "hp", 0), Mana = Number(start, "mana", 0),
            Gear = new() { Items = Texts(start, "pack"), Favourites = Texts(start, "favourites"), Equipment = worn },
        };
    }

    public static ActorSheet After(ActorSheet sheet, JsonElement step) => sheet with
    {
        Hp = Number(step, "hp", sheet.Hp), Mana = Number(step, "mana", sheet.Mana),
        Purse = step.TryGetProperty("purse", out var purse) ? PurseOf(purse) : sheet.Purse,
        Gear = sheet.GearOrEmpty with
        {
            Items = step.TryGetProperty("pack", out _) ? Texts(step, "pack") : sheet.GearOrEmpty.Items,
            Favourites = step.TryGetProperty("favourites", out _) ? Texts(step, "favourites") : sheet.GearOrEmpty.Favourites,
        },
    };

    public static IReadOnlyList<Drinker> After(IReadOnlyList<Drinker> companions, JsonElement step) => !step.TryGetProperty("companions", out var changed) ? companions
        : [.. companions.Select(one => changed.TryGetProperty(one.Id, out var now) ? one with { Sheet = After(one.Sheet, now) } : one)];
}

/// <summary>
/// The old game's rests and camps (GM6 step A7; Docs/Game/Towns.md, "How it works") made again with <see cref="RestRules"/>, each from
/// the state the old game was in: the purse, the pack, everybody's HP and Mana, the minutes, the draw and the words after it. Where
/// the port parts from it on purpose the test names the fault or decision and counts how often. What the hours themselves
/// give back (the steps that only wait) is the clock's, GM4.
/// </summary>
public class OldRestTests
{
    static readonly SheetContext Context = ItemRulesTests.Rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));

    /// <summary>What the port does otherwise on purpose, and how often.</summary>
    static readonly Dictionary<string, int> OnPurpose = new()
    {
        ["GM6-9, T 9: too poor, it says so"] = 22,
        ["GM6-16: an undead companion isn't healed"] = 9,
        ["T 12: the star goes with the last set"] = 1,
        ["T 16: whom nothing heals isn't \"fully restored\""] = 11,
        ["the old game said nothing when it did nothing"] = 33,
    };

    [Fact]
    public void EveryRestAndCampIsTheOldGames()
    {
        var rules = new RestRules(Context);
        var differs = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var (rests, camps, refused, classes, same) = (0, 0, 0, 0, 0);
        foreach (var old in OldRests.Steps())
        {
            var what = old.Action.GetProperty("do").GetString();
            if (what is not ("rest" or "camp"))
                continue;
            var name = $"{old.Name}: {old.Action} -> {old.Step}";
            var taken = old.Step.TryGetProperty("draws", out var steps) ? steps.EnumerateArray().SelectMany(step => step[1].EnumerateArray()).Select(draw => draw.GetDouble()).ToList() : [];
            var draws = Draws.Of(taken);
            var ours = what == "rest" ? rules.Rest(old.Place, old.Hero, old.Companions) : rules.Camp(old.Hero, old.Companions, old.KeepChance, draws.Next);
            Assert.True(taken.Count == draws.Taken.Count, name);
            if (!old.Step.TryGetProperty("said", out var said))
            {
                refused++;
                Assert.True(ReferenceEquals(ours.Hero, old.Hero) && ReferenceEquals(ours.Companions, old.Companions) && ours.Minutes == 0, name);
                Count(ours.Refusal == RestRefusal.TooFewCoins ? "GM6-9, T 9: too poor, it says so" : "the old game said nothing when it did nothing");
                continue;
            }
            Assert.True(ours.Refusal is null, $"{name}: {ours.Message}");
            _ = what == "rest" ? rests++ : camps++;
            Assert.Equal((name, what == "rest" ? 600 : 480), (name, ours.Minutes));
            Assert.Equal((name, said.GetString()!.Contains("recovered", StringComparison.Ordinal)), (name, ours.Kept));

            var (theirs, others) = (OldRests.After(old.Hero, old.Step), OldRests.After(old.Companions, old.Step));
            if (theirs.GearOrEmpty.Favourites.Count > ours.Hero.GearOrEmpty.Favourites.Count)
            {
                Count("T 12: the star goes with the last set");
                theirs = theirs with { Gear = ours.Hero.Gear };
            }
            theirs = WithoutClasses(old.Hero, theirs, old.Max.GetProperty("hero"));
            Assert.True(ours.Hero == theirs, $"{name}: {ours}");
            Assert.Equal(others.Count, ours.Companions.Count);
            for (var at = 0; at < others.Count; at++)
            {
                var (before, our) = (old.Companions[at], ours.Companions[at]);
                var their = others[at] with { Sheet = WithoutClasses(before.Sheet, others[at].Sheet, old.Max.GetProperty("companions")[at]) };
                if (before.Sheet.Race == "undead" && their.Sheet.Hp > before.Sheet.Hp)
                {
                    Count("GM6-16: an undead companion isn't healed");
                    their = their with { Sheet = their.Sheet with { Hp = before.Sheet.Hp } };
                }
                Assert.True(our == their, $"{name}: {our.Sheet.Hp} HP, {our.Sheet.Mana} Mana, old {their.Sheet.Hp}, {their.Sheet.Mana}");
            }

            if (ours.Message == said.GetString())
                same++;
            else if (Plain(ours.Message) == Plain(said.GetString()!) && old.Companions.Select(one => one.Sheet).Prepend(old.Hero).Any(sheet => sheet.Race == "undead"))
                Count("T 16: whom nothing heals isn't \"fully restored\"");
            else
                Assert.Fail($"{name}: {ours.Message}");
        }
        Assert.Equal((25, 87, 55, 6, 101), (rests, camps, refused, classes, same));
        Assert.Equal(OnPurpose.OrderBy(one => one.Key, StringComparer.Ordinal), differs);

        void Count(string why) => differs[why] = differs.GetValueOrDefault(why) + 1;
        // A message without what it says of those whom nothing heals.
        static string Plain(string message) => message.Split(", but nothing heals ")[0].TrimEnd('.').Replace("HP and Mana", "Mana", StringComparison.Ordinal);

        // A class's attributes come with GM8: until then somebody is full by our own numbers, as the old one was by theirs.
        ActorSheet WithoutClasses(ActorSheet before, ActorSheet after, JsonElement max)
        {
            var full = (Hp: JsNumbers.ToInt(ActorRules.MaxHp(before, Context)), Mana: JsNumbers.ToInt(ActorRules.MaxMana(before, Context)));
            if ((max[0].GetInt32(), max[1].GetInt32()) == full)
                return after;
            classes++;
            Assert.Equal((max[0].GetInt32(), max[1].GetInt32()), (after.Hp, after.Mana));
            return after with { Hp = full.Hp, Mana = full.Mana };
        }
    }
}
