using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Tests;

/// <summary>
/// What a fighter chooses (GM5 step A10) beside the old judgement in Node: sixty fights it played on both sides
/// (Reference/old-game/battle-ai-fights.json; Tools/OldGameOracle/modules/battle-ai-fights.cjs), each choice asked again from the
/// state the old game was in. Where the port chooses otherwise, it is by what is mended (faults 22 to 24) or by the user's word (nobody
/// without spells drinks for Mana, GM5-78: no recorded fight has a moment where it matters, a scene by hand has), and each such place is counted by its reason.
/// </summary>
public class OldMindTests
{
    /// <summary>
    /// Beside the recorded choice stands the old judgement written once more over the port's battle (<see cref="OldJudgement"/>): it must
    /// choose what the old game did every time, or the comparison would say nothing. With one part of it taken from the port the
    /// reason of a difference shows.
    /// </summary>
    [Fact]
    public void ChoicesAreTheOldOnesButForWhatIsMended()
    {
        var (told, wrong) = (new SortedDictionary<string, int>(StringComparer.Ordinal), new List<string>());
        void Count(string what) => told[what] = told.GetValueOrDefault(what) + 1;
        foreach (var (input, output) in OldGameReference.Load("battle-ai-fights").Cases)
            foreach (var (step, battle, chosen) in Moments(input, output))
            {
                Count("asked");
                var was = Said(chosen);
                var old = OldJudgement.Choices(battle).FirstOrDefault();
                if (Said(old, battle) != was)
                    wrong.Add($"{input.GetProperty("name")}, step {step}: the old game chose {was}, its judgement here {Said(old, battle)}");
                var score = chosen.ValueKind == JsonValueKind.Null ? 0 : chosen[3].GetDouble();
                if (Math.Abs((old?.Score ?? 0) - score) > 1e-9 * Math.Max(1, score))
                    Count($"worth more or less: {WhyWorthOtherwise(battle)}");
                var ours = Said(Mind.Choices(battle).FirstOrDefault(), battle);
                Count(ours == was ? "the same" : $"otherwise: {WhyOtherwise(battle, ours)}");
            }
        Assert.Empty(wrong);
        Assert.Equal(
            ["asked 1414", "otherwise: two of them together 3", "otherwise: what a blow does 5", "otherwise: what an item does 86", "otherwise: what the others will do 2", "the same 1318",
             "worth more or less: First Light Pin 8", "worth more or less: a Lamia's envy 19"],
            told.Select(one => $"{one.Key} {one.Value}").Order(StringComparer.Ordinal));
    }

    /// <summary>Where nothing better is left to do, the old game's enemies drank for Mana they had no use for; the port's end their turn.</summary>
    [Fact]
    public void TheOldGamesEnemiesDrankForMana()
    {
        var potion = "consumable-potion-of-mana";
        var foe = ClassScenes.Carrying(ClassScenes.Foe(worn: new() { PrimaryHand = ClassScenes.Sword }), potion);
        var battle = ClassScenes.Begun(ClassScenes.Hero(), foe).Battle.InTurnOf(foe, Battle.ItemCost);
        battle.Current!.Sheet = battle.Current.Sheet with { Mana = 0 };
        Assert.Equal([potion], OldJudgement.Choices(battle).Select(choice => choice.Name));
        Assert.Empty(Mind.Choices(battle));
        Assert.Equal("no Mana without spells (GM5-78)", WhyOtherwise(battle, Said(null, battle)));
    }

    // Its first hit's part was left out of the old forecast (fault 24); her Accuracy counts for what is held too (GM5-5).
    static string WhyWorthOtherwise(Battle battle) =>
        battle.Fighters.Any(fighter => battle.Rules.Items.WornArtifacts(fighter.Sheet).Any(item => item.Id == "artifact-first-light-pin-artifact")) ? "First Light Pin"
        : battle.Fighters.Any(fighter => fighter.Sheet.Race == "lamia") ? "a Lamia's envy" : "?";

    // Which parts of the old judgement have to be the port's for the port's choice. Mana that nobody can use comes first: it alone, then with another.
    static string WhyOtherwise(Battle battle, string ours)
    {
        bool With(OldJudgement.Parts mended) => Said(OldJudgement.Choices(battle, OldJudgement.Parts.All & ~mended).FirstOrDefault(), battle) == ours;
        var (blows, items, others) = (OldJudgement.Parts.Attacks, OldJudgement.Parts.Items, OldJudgement.Parts.Stances);
        if (With(OldJudgement.Parts.Mana))
            return "no Mana without spells (GM5-78)";
        return With(items) ? "what an item does" : With(blows) ? "what a blow does" : With(others) ? "what the others will do"
            : With(items | blows) || With(blows | others) || With(items | others) ? "two of them together" : "?";
    }

    [Fact]
    public void AskingChangesNothingAndDrawsNothing()
    {
        // These battles have no number to give (GM5-P6), and everything they hold is the same afterwards.
        var asked = 0;
        foreach (var (input, output) in OldGameReference.Load("battle-ai-fights").Cases)
            foreach (var (_, battle, _) in Moments(input, output))
            {
                var before = Held(battle, "battle").ToList();
                var first = Mind.Choices(battle);
                Assert.Equal(before, Held(battle, "battle"));
                // And asked again it says the same.
                if (asked++ % 50 == 0)
                    Assert.Equal(first, Mind.Choices(battle));
            }
        Assert.True(asked > 1000);
    }

    // All a battle holds, field by field: what is never changed only by which object it is. Not what a fighter keeps worked out of its effects.
    static IEnumerable<string> Held(object? value, string path)
    {
        switch (value)
        {
            case Delegate:
                return [];
            case Battle or Fighter:
                return value.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Where(field => field.Name != "_timed").SelectMany(field => Held(field.GetValue(value), $"{path}.{field.Name}"));
            case null or string or ValueType:
                return [$"{path} = {value}"];
            case IEnumerable list:
                return list.Cast<object?>().SelectMany((one, i) => Held(one, $"{path}[{i}]")).Append($"{path} #{RuntimeHelpers.GetHashCode(value)}");
            default:
                return [$"{path} #{RuntimeHelpers.GetHashCode(value)}"];
        }
    }

    static string Said(JsonElement chosen) => chosen.ValueKind == JsonValueKind.Null ? "end"
        : $"{chosen[0].GetString()}:{chosen[1]}:{(chosen[1].ValueKind == JsonValueKind.String && chosen[2].ToString().Length == 0 ? "" : chosen[2])}";

    static string Said(Choice? choice, Battle battle) => choice is null ? "end" : $"{choice.Kind.ToString().ToLowerInvariant()}:{choice.Name}:{choice.Target ?? (choice.Kind == ChoiceKind.Item ? battle.Current!.Id : null)}";

    /// <summary>Every moment of a fight in which the old judgement chose: the battle as the old game had it, and its choice.</summary>
    internal static IEnumerable<(int Step, Battle Battle, JsonElement Chosen)> Moments(JsonElement input, JsonElement output)
    {
        var battle = OldScenes.Battle(input);
        var known = new Dictionary<string, Dictionary<string, JsonElement>>();
        var state = output.GetProperty("start");
        OldTurnsTests.Merge(known, state.GetProperty("fighters"));
        foreach (var (step, next) in output.GetProperty("steps").EnumerateArray().Index())
        {
            foreach (var (id, fields) in known)
                Take(battle.Find(id)!, fields);
            var moment = battle.InTurnOf(battle.Find(state.GetProperty("current").GetString()!)!, OldGameReference.Number(state.GetProperty("ap")));
            var chosen = next.GetProperty("chosen");
            // The old scenes go on in the turn of one who fell in it, until they end it.
            if (moment.Current!.Alive)
                yield return (step, moment, chosen);
            Remember(battle, moment, chosen);
            state = next;
            OldTurnsTests.Merge(known, state.GetProperty("fighters"));
        }
    }

    // What the actor remembers and has used up isn't in the record.
    static void Remember(Battle battle, Battle moment, JsonElement chosen)
    {
        if (chosen.ValueKind == JsonValueKind.Null)
            return;
        var actor = battle.Find(moment.Current!.Id)!;
        var kind = Enum.Parse<ChoiceKind>(chosen[0].GetString()!, ignoreCase: true);
        var target = chosen[2].GetString();
        actor.Memory = actor.Memory.Remember(new(kind, chosen[1].GetString(), target, 0, new(1) { AtEnemy = target is not null && battle.Find(target)!.Side != actor.Side }), actor.Turns, 0, 0);
        if (kind == ChoiceKind.Item)
            actor.Sheet = actor.Sheet with { Gear = actor.Sheet.GearOrEmpty.Without(chosen[1].GetString()!) };
    }

    static void Take(Fighter fighter, Dictionary<string, JsonElement> fields)
    {
        double Old(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
        bool Once(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.True;
        fighter.Sheet = fighter.Sheet with { Hp = (int)Old("hp"), Mana = (int)Old("mana") };
        (fighter.Meter, fighter.Turns) = (Old("counter"), (int)Old("turns"));
        fighter.Effects = fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array ? [.. effects.EnumerateArray().Select(OldScenes.Timed)] : [];
        fighter.Barrier = Old("barrierHp") - (fighter.BarrierTotal - fighter.Barrier);
        var once = new[] { ("firstHitGuarded", "first-hit"), ("deathSaveUsed", "death-save"), ("wardensBellRung", "bell"), ("firstLightSpent", "first-strike") };
        fighter.Tally = FighterTally.None with
        {
            HitsWithoutCrit = (int)Old("critMisses"), CritsInARow = (int)Old("critChain"), CountedAttacks = (int)Old("fifthAttackCount"), EvadedPercent = Old("phantomStepBonus"),
            DefyChance = fields.TryGetValue("raceState", out var race) && race.TryGetProperty("deathSaveChance", out var chance) ? chance.GetDouble() : null,
            Once = [.. once.Where(one => Once(one.Item1)).Select(one => one.Item2)],
        };
    }
}
