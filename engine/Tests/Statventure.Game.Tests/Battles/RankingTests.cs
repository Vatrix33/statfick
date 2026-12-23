using System.Text.Json;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Tests;

/// <summary>
/// The order of what a fighter could do (GM5 step A10) against the old module in Node: 400 random situations and the ties
/// (Reference/old-game/battle-ai-ranking.json; Tools/OldGameOracle/modules/battle-ai-ranking.cjs).
/// </summary>
public class RankingTests
{
    [Fact]
    public void TheOrderIsTheOldOne()
    {
        var wrong = new List<string>();
        var cases = OldGameReference.Load("battle-ai-ranking").Cases;
        foreach (var (index, (input, output)) in cases.Index())
        {
            var choices = input.GetProperty("candidates").EnumerateArray().Select(ChoiceOf).ToList();
            var now = SituationOf(input.GetProperty("context"));
            void Same(string what, object? theirs, object? ours)
            {
                if (!Equals(theirs, ours))
                    wrong.Add($"{index}: {what} {theirs}, port {ours}");
            }
            Same("intent", output.GetProperty("intent").GetString(), Ranking.IntentOf(now, choices).ToString().ToLowerInvariant());
            var ranked = Ranking.Order(choices, now);
            // The scores to their last digit but the very last ones, which the order of a product's factors moves.
            Same("order", string.Join("\n", output.GetProperty("ranked").EnumerateArray().Select(one => $"{one.GetProperty("candidate")} {one.GetProperty("score").GetDouble():G13} {one.GetProperty("reason")}")),
                string.Join("\n", ranked.Select(one => $"{choices.FindIndex(choice => ReferenceEquals(choice.Tactics, one.Tactics))} {one.Score:G13} {one.Reason}")));
            var after = now.Memory.Remember(ranked.FirstOrDefault() ?? choices[0], now.Turn, now.Phase, 12.5);
            var remembered = MemoryOf(output.GetProperty("remembered"));
            Same("memory", (remembered.Focus, remembered.Plan, string.Join("\n", remembered.History)), (after.Focus, after.Plan, string.Join("\n", after.History)));
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(20)));
        Assert.Equal(401, cases.Count);
    }

    static string? Text(JsonElement parent, string name) => parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    static double Number(JsonElement parent, string name, double fallback = 0) => parent.TryGetProperty(name, out var value) ? value.GetDouble() : fallback;
    static bool Flag(JsonElement parent, string name) => parent.TryGetProperty(name, out var value) && value.GetBoolean();
    static string? Id(JsonElement parent, string name) => parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? Text(value, "id") : null;
    static ChoiceKind Kind(JsonElement parent) => Enum.Parse<ChoiceKind>(Text(parent, "kind")!, ignoreCase: true);

    static Choice ChoiceOf(JsonElement form)
    {
        var tactics = form.GetProperty("tactics");
        return new(Kind(form), Text(form, "key") ?? Id(form, "spell") ?? Id(form, "item") ?? Text(form, "stance"), Id(form, "target"), Number(form, "score"),
            new(Number(tactics, "ap"), Number(tactics, "mana"))
            {
                Damage = Number(tactics, "damage"), KillChance = Number(tactics, "killChance"), AtEnemy = Flag(tactics, "hostileTarget"),
                Healing = Number(tactics, "healing"), RecipientHealth = Number(tactics, "recipientHealth", 1), SelfHeal = Flag(tactics, "selfHeal"),
                RecipientMaxHp = tactics.TryGetProperty("recipientMaxHp", out var most) ? most.GetDouble() : null, ManaRecovery = Flag(tactics, "manaRecovery"),
                Support = Flag(tactics, "support"), Control = Flag(tactics, "control"), FreshControl = Flag(tactics, "freshControl"),
                TargetActsSoon = Flag(tactics, "targetActingSoon"), TargetHeals = Flag(tactics, "healerTarget"), Prepares = Text(tactics, "followupKey"),
                FollowUp = tactics.TryGetProperty("followup", out var next) ? new(Text(next, "key")!, Number(next, "ap"), Number(next, "mana")) : null, Risk = Number(tactics, "risk"),
            });
    }

    static Situation SituationOf(JsonElement form) => new()
    {
        Turn = (int)Number(form, "turn"), Phase = (int)Number(form, "phase"), ActionPoints = Number(form, "ap"), Hp = Number(form, "hp"), MaxHp = Number(form, "maxHp"),
        Mana = Number(form, "mana"), MaxMana = Number(form, "maxMana"), Pressure = Number(form, "pressure"), Role = Text(form, "role")!, Enemies = (int)Number(form, "enemyCount"),
        Spells = (int)Number(form, "spellCount"), AllyInNeed = Flag(form, "allyEmergency"), TeamFocus = Text(form, "teamFocus"), Memory = MemoryOf(form.GetProperty("memory")),
    };

    static MindMemory MemoryOf(JsonElement form) => form.ValueKind == JsonValueKind.Null ? MindMemory.None : new()
    {
        Focus = Text(form, "focusId"), Plan = Text(form, "planKey"),
        // The old module cuts an older save's longer list as it reads it.
        History = [.. form.GetProperty("history").EnumerateArray().TakeLast(MindMemory.Remembered)
            .Select(one => new Deed(Text(one, "key")!, Kind(one), (int)Number(one, "turn"), (int)Number(one, "phase"), Text(one, "targetId"), Number(one, "damage")))],
    };
}
