using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Tests;

/// <summary>
/// The blows (GM5 step A4) against the old battle in Node: scenes of attacks with the game's own weapons, armour, artifacts,
/// masterworks and races (Reference/old-game/battle-blows.json; Tools/OldGameOracle/modules/battle-blows.cjs), step by step
/// with the draws the old game took. Where the port mends a rule on purpose a scene is followed up to there, and each such
/// place is counted by its reason.
/// </summary>
public partial class OldBlowsTests
{
    [Fact]
    public void BlowsLandAsInTheOldGame()
    {
        var wrong = new List<string>();
        var mended = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var (steps, whole, foreseen) = (0, 0, 0);
        foreach (var (input, output) in OldGameReference.Load("battle-blows").Cases)
        {
            var before = wrong.Count;
            var reason = Follow(input, output, wrong, ref steps, ref foreseen);
            if (reason is not null)
                mended[reason] = mended.GetValueOrDefault(reason) + 1;
            else if (wrong.Count == before)
                whole++;
            if (wrong.Count > before + 3)
                wrong.RemoveRange(before + 3, wrong.Count - before - 3);
        }
        var told = $"{whole} scenes to their end, {steps} steps; " + string.Join(", ", mended.Select(one => $"{one.Key} {one.Value}"));
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ; {told}\n" + string.Join("\n", wrong.Take(60)));
        Assert.Equal((258, "a bonus counts for a held weapon (GM5-5) 2, a golem comes, whose enemy file is GM9's 1, an effect lasts its whole turns (GM5-16) 4, the fallen's spikes strike (fault 20) 5"),
            (whole, string.Join(", ", mended.Select(one => $"{one.Key} {one.Value}"))));
        Assert.True(steps >= 6900 && foreseen >= 3000, $"{steps} steps, {foreseen} blows foreseen");
    }

    // Plays a scene beside the old game's record; gives why the port parts from it on purpose, if it does.
    static string? Follow(JsonElement input, JsonElement output, List<string> wrong, ref int steps, ref int foreseen)
    {
        var name = input.GetProperty("name").GetString();
        var draws = new Queue<double>();
        var ranDry = false;
        double Draw()
        {
            if (draws.Count > 0)
                return draws.Dequeue();
            ranDry = true;
            return 0.999;
        }

        void Expect(JsonElement state)
        {
            draws.Clear();
            foreach (var draw in OldTurnsTests.Numbers(state.GetProperty("draws")))
                draws.Enqueue(draw);
        }

        var old = new Dictionary<string, Dictionary<string, JsonElement>>();
        // The HP lost to burns, which the old game's sum of damage leaves out, and the kills by them, which it credited to nobody
        // (fault 5).
        var burned = new Dictionary<string, double>();
        var burnt = new Dictionary<string, double>();
        // The old scenes go on in the turn of one who fell in it, until they end it.
        string? fallen = null;
        Expect(output.GetProperty("start"));
        var (battle, _) = OldScenes.Start(input, Draw);
        OldTurnsTests.Merge(old, output.GetProperty("start").GetProperty("fighters"));
        var (actions, step) = (input.GetProperty("actions"), -1);
        foreach (var state in output.GetProperty("steps").EnumerateArray())
        {
            var action = actions[++step];
            if (state.TryGetProperty("ok", out var done) && !done.GetBoolean())
                continue;
            Expect(state);
            IReadOnlyList<BattleEvent> happened;
            var differ = new List<string>();
            try
            {
                // The old scenes let what a hero is asked wait, and act on.
                while (battle.Waiting is not null)
                    battle.Answer(false);
                if (fallen is not null)
                    (happened, fallen) = ([], null);
                else if (action.GetProperty("do").GetString() == "attack")
                {
                    var attacker = battle.Current!;
                    var foes = battle.FoesOf(attacker).ToList();
                    var target = foes[action.GetProperty("pick").GetInt32() % foes.Count];
                    var outlook = battle.OutlookOf(attacker, target)[0];
                    var hp = target.Sheet.Hp;
                    happened = battle.Attack(target);
                    // What a strike was said to do is what it does (GM5-P5), as far as nobody softens it or falls.
                    if (happened.OfType<StrikeLanded>().FirstOrDefault() is { OffHand: false } landed && !happened.Any(one => one is DamageSoftened or LightSplit or Saved or RoseAgain)
                        && (landed.Critical ? outlook.CriticalDamage : outlook.Damage) is var said && said < hp)
                    {
                        foreseen++;
                        if (happened.OfType<HpLost>().FirstOrDefault(lost => lost.Fighter == target.Id) is var first && (first?.Amount + first?.Absorbed ?? 0) != said)
                            differ.Add($"a blow of {said} was foretold, {first?.Amount} came");
                    }
                    fallen = attacker.Alive || state.TryGetProperty("result", out _) ? null : attacker.Id;
                }
                else
                    happened = battle.EndTurn();
            }
            catch (InvalidOperationException error)
            {
                wrong.Add($"{name} {step}: {error.Message}");
                return null;
            }
            steps++;
            OldTurnsTests.Merge(old, state.GetProperty("fighters"));
            var over = state.TryGetProperty("result", out _);
            var log = state.GetProperty("log").EnumerateArray().Select(line => line.GetString()!).ToList();
            foreach (var burn in happened.OfType<HpLost>().Where(lost => lost.Cause.Id.StartsWith("artifact-burn:")))
            {
                burned[burn.Fighter] = burned.GetValueOrDefault(burn.Fighter) + burn.Amount;
                if (happened.OfType<KillCredited>().FirstOrDefault(kill => kill.Fallen == burn.Fighter) is { } kill)
                    burnt[kill.Fighter] = burnt.GetValueOrDefault(kill.Fighter) + 1;
            }
            if (fallen is not null && Reason(input, old, battle, log) is null)
                continue;
            if (ranDry)
                differ.Add("the old game took fewer draws");
            if (draws.Count > 0)
                differ.Add($"{draws.Count} draws left");
            Differences(battle, old, burned, burnt, over, differ);
            if (!over && (state.GetProperty("current").GetString(), OldGameReference.Number(state.GetProperty("ap"))) is var turn && turn != (battle.Current?.Id, battle.ActionPoints))
                differ.Add($"turn {turn}, port {(battle.Current?.Id, battle.ActionPoints)}");
            var (theirs, ours) = (OldLines(log), PortLines(battle, happened));
            if (differ.Count == 0 && happened.Count > 0 && !theirs.SequenceEqual(ours))
                differ.Add($"log {string.Join(" / ", theirs.Except(ours))}, port {string.Join(" / ", ours.Except(theirs))}");
            if (differ.Count > 0)
            {
                if (Reason(input, old, battle, log) is { } reason)
                    return reason;
                wrong.AddRange(differ.Select(one => $"{name} {step}: {one}   [{string.Join(" / ", log)}]"));
                return null;
            }
            if (over)
                return null;
        }
        return null;
    }

    // Why the port parts from an old scene here, by what the old log and state show; none: it shouldn't.
    static string? Reason(JsonElement input, Dictionary<string, Dictionary<string, JsonElement>> old, Battle battle, List<string> log)
    {
        // The one who struck fell, or the one who was struck, before the line.
        bool After(string fall, Func<string, string, bool> line) =>
            log.Index().Where(one => one.Item.EndsWith(fall)).Any(one => log.Skip(one.Index + 1).Any(later => line(one.Item[..^fall.Length], later)));
        if (log.Any(line => line.Contains("summons Steelguard Golem")))
            return "a golem comes, whose enemy file is GM9's";
        if (After(" falls.", (who, line) => line.Contains($" damage from {who}'s ")))
            return "the fallen's spikes strike (fault 20)";
        if (After(" falls.", (who, line) => line.StartsWith($"{who} attacks ") || line.StartsWith($"{who} misses ")))
            return "the fallen strikes on (fault 7)";
        // What a blow put on somebody is still there: the old game ended it before its whole turns were over.
        foreach (var fighter in battle.Fighters)
            if (old.TryGetValue(fighter.Id, out var fields) && fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array
                && fighter.Effects.Count > effects.GetArrayLength() && Regex.IsMatch(fighter.Effects[0].Key, "^(artifact-|equipment:)"))
                return "an effect lasts its whole turns (GM5-16)";
        // The Lamia's envy strengthens a held weapon as well.
        if (log.FirstOrDefault(line => line.Contains(" attacks ")) is { } blow && battle.Fighters.First(fighter => blow.StartsWith(fighter.Name + " ")).Sheet.Race == "lamia")
            return "a bonus counts for a held weapon (GM5-5)";
        return null;
    }

    // The old log's lines as far as they are the blows', in an order that doesn't matter: it told of a blow after what the blow
    // had caused.
    static List<string> OldLines(List<string> log) =>
        [.. log.Where(line => !Elsewhere().IsMatch(line)).Select(line => Regex.Replace(line, " \\([0-9]+(% chance| charges)\\)", "")).Order(StringComparer.Ordinal)];

    // Turns, what a turn's start does (OldTurnsTests), the way to a settlement (GM4), and what the effects' comparison holds.
    [GeneratedRegex("^Combat begins|^The party is carried|ends their turn| turn — |loses their turn|"
        + "Morning Dew Vial|Worldtree Acorn|Creature of Gluttony|Second Wind|Hourglass of Haste|poison damage|spells cost|comes down|loses .*HP to|enemy|weapon power")]
    private static partial Regex Elsewhere();

    /// <summary>The lines the old log would have for what happened, as far as it is the blows' doing, sorted.</summary>
    internal static List<string> PortLines(Battle battle, IReadOnlyList<BattleEvent> happened)
    {
        string L(string id) => battle.Find(id)!.Name;
        string N(string id, double amount) => battle.Find(id)!.Side == BattleSide.Party ? $"{amount} " : "";
        var lines = new List<string>();
        StrikeLanded? strike = null;
        StruckAgain? again = null;
        void Attack(double amount)
        {
            if (strike is { } s)
                lines.Add($"{L(s.Fighter)} attacks {L(s.Target)}{With(s.Fighter, s.Weapon, s.OffHand)}: {amount} damage{(s.Critical ? " (critical)" : "")}.");
            strike = null;
        }
        string With(string id, Weapon weapon, bool offHand) => battle.Find(id)!.Side == BattleSide.Party ? $" with {weapon.Name}{(offHand ? " (off-hand)" : "")}" : "";
        foreach (var one in happened)
        {
            switch (one)
            {
                case StrikeLanded landed:
                    strike = landed;
                    continue;
                case StruckAgain twice:
                    Attack(0);
                    again = twice;
                    continue;
                case HpLost lost when strike is { } s && lost.Fighter == s.Target && lost.By == s.Fighter && lost.Cause.Name == s.Weapon.Name:
                    Attack(lost.Amount);
                    continue;
                case HpLost lost when again is { } t && lost.Fighter == t.Target && lost.Cause.Name == t.Weapon.Name:
                    lines.Add($"{t.Weapon.Name} strikes {L(t.Target)} again: {lost.Amount} damage.");
                    again = null;
                    continue;
                case AttackBegan or TurnBegan or TurnEnded or StrikeMissed:
                    Attack(0);
                    break;
            }
            lines.AddRange((one switch
            {
                StrikeMissed(var id, var target, var weapon, var offHand) => $"{L(id)} misses {L(target)}{With(id, weapon, offHand)}.",
                // The old game said nothing of a burn's fall (fault 5).
                Fell(var id, _) => happened.OfType<HpLost>().Last(lost => lost.Fighter == id).Cause.Id.StartsWith("artifact-burn:") ? null : $"{L(id)} falls.",
                Saved(var id, _, { Kind: CauseKind.Race }) => $"{L(id)} defies death.",
                Saved(var id, var hp, { Kind: CauseKind.Item } cause) => $"{cause.Name}: {L(id)} clings on at {hp} HP.",
                Saved(var id, _, var cause) => $"{cause.Name}: {L(id)} will not fall and holds on at 1 HP.",
                RoseAgain(var id, var hp, { Kind: CauseKind.Item } cause) => $"{cause.Name}: {L(id)} rises again at {hp} HP.",
                RoseAgain(var id, var hp, var cause) => $"{cause.Name}: {L(id)} falls, and rises again at {hp} HP.",
                PlumeKindled(var id, _, var cause) => $"{cause.Name} smoulders for {L(id)}.",
                DamageSoftened(var id, _, var cause) => $"{cause.Name} softens the first blow against {L(id)}.",
                AttackReadied(var id, var percent, var cause) => $"{cause.Name}: {L(id)}'s next weapon attack deals +{percent}% damage.",
                PowerReleased(_, var percent, { Name: "Exalted Quasar Jet" } cause) => $"{cause.Name} releases its gathered light: +{percent}% damage.",
                PowerReleased(_, var percent, { Name: "Exalted Moneyshot" } cause) => $"{cause.Name}'s fifth attack pays out: +{percent}% damage.",
                PowerReleased(var id, var percent, var cause) => $"{L(id)} releases {cause.Name}: +{percent}% damage.",
                BarrierRaised(var id, var barrier, { Name: "Warden's Bell" }) => $"You's Warden's Bell rings: {L(id)} gains a {barrier} HP barrier.",
                SeasonTurned(var id, var season, var cause) => $"{L(id)}'s {cause.Name} turns to {season}.",
                ReactionDeclined => null,
                Reacted({ ManaCost: var mana } answer) => $"{L(answer.Fighter)} spends {mana} Mana on {answer.Item.Name}, returning {happened.OfType<HpLost>().First(lost => lost.Cause == answer.Item).Amount} Fire damage to {L(answer.Attacker)}.",
                HpLost { Cause.Name: "Greater Hellish Rebuke" } => null,
                ManaLost(_, var amount, { Name: "Exalted Sunder" } cause, _) => $"{cause.Name} drains {amount} Mana and shares it among the party.",
                HpRestored(var id, var amount, { Name: "Bloodmoon Chalice" }, _) => $"{L(id)} drinks {N(id, amount)}HP through the Bloodmoon Chalice.",
                HpRestored(var id, var amount, { Name: "Leech Hook" or "Vampire's Fang" } cause, _) => $"{L(id)} drains {N(id, amount)}HP through {cause.Name}.",
                HpRestored(var id, var amount, { Name: "Battle Hymn Chime" or "Soulharvest Sickle" } cause, _) => $"{cause.Name}: {L(id)} restores {amount} HP.",
                HpRestored(var id, var amount, { Name: "Fleeting Rootbark" } cause, _) => $"{L(id)} regains {amount} HP with {cause.Name}.",
                HpLost { Cause.Name: "Starfall Orb" } star => $"Starfall Orb: a falling star deals {star.Amount} Holy damage to {L(star.Fighter)}.",
                HpLost { Cause.Name: "Fleeting Rootbark: Autumn" } back => $"{back.Cause.Name} turns {back.Amount} nature damage back on {L(back.Fighter)}.",
                HpLost { Cause: { Kind: CauseKind.Item, Name: "Thornknot Brooch" } } prick => $"{L(prick.Fighter)} takes {prick.Amount} damage from {L(prick.By!)}'s Thornknot Brooch.",
                HpLost { Cause: { Kind: CauseKind.Item, Id: var item } } prick when item.StartsWith("armor-") => $"{L(prick.Fighter)} takes {prick.Amount} damage from {L(prick.By!)}'s spiked armor.",
                HpLost { Cause.Name: "Exalted Anvil Hammer" } extra => $"{extra.Cause.Name} deals {extra.Amount} additional damage from Armor.",
                HpLost { Cause.Name: "Exalted Moneyshot" } echo => $"{echo.Cause.Name} echoes {echo.Amount} damage to {L(echo.Fighter)}.",
                HpLost { Cause.Name: "Rending Keening" } echo => $"{echo.Cause.Name} echoes {echo.Amount} unreducible damage to {L(echo.Fighter)}.",
                HpLost { Cause: { Kind: CauseKind.Item, Id: var item } } splash when item.StartsWith("weapon-") => $"{splash.Cause.Name} splashes {splash.Amount} damage to {L(splash.Fighter)}.",
                EffectBegan(var id, { Key: var key } effect) => key.Split(':') switch
                {
                    ["artifact-burn", ..] => $"{effect.Name} sets {L(id)} burning.",
                    ["artifact-slow", ..] => $"{effect.Name} slows {L(id)}.",
                    ["artifact-poison", ..] => $"{effect.Name} poisons {L(id)}.",
                    ["artifact-stun", ..] => $"Thunderhead Crown stuns {L(id)}.",
                    ["artifact-shred", ..] => $"{effect.Name} cracks {L(id)}'s Armor ({((BattleEffect.DefensePercent)effect.Effect).Amount / -5}×).",
                    ["equipment", _, "stun"] => $"Exalted First Comet stuns {L(id)}.",
                    ["equipment", _, "mark"] => $"{L(id)} is marked by Exalted Claw of Beowulf for 2 turns.",
                    _ => null,
                },
                _ => null,
            }) is { } line ? [line] : []);
        }
        Attack(0);
        return [.. lines.Concat(OldRewardsTests.OldLinesOf(battle, happened)).Order(StringComparer.Ordinal)];
    }

    static void Differences(Battle battle, Dictionary<string, Dictionary<string, JsonElement>> old, Dictionary<string, double> burned, Dictionary<string, double> burnt, bool over, List<string> differ)
    {
        foreach (var (id, fields) in old)
        {
            if (battle.Find(id) is not { } fighter)
            {
                differ.Add($"{id} isn't there");
                continue;
            }
            double Old(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
            bool Once(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.True;
            void Same<T>(string what, T theirs, T ours)
            {
                if (!Equals(theirs, ours))
                    differ.Add($"{id}'s {what} {theirs}, port {ours}");
            }
            Same("HP and Mana", over ? OldScenes.After(fighter, Old("hp"), Old("mana")) : (Old("hp"), Old("mana")), (fighter.Sheet.Hp, fighter.Sheet.Mana));
            Same("kills", Old("combatKills"), fighter.Tally.Kills - burnt.GetValueOrDefault(id));
            Same("meter", Old("counter"), fighter.Meter);
            Same("turns", Old("turns"), (double)fighter.Turns);
            // The old game forgets a barrier with the battle itself.
            Same("barrier", over ? 0 : Old("barrierHp"), fighter.BarrierTotal);
            Same("damage taken", Old("damageTaken"), fighter.DamageSum - burned.GetValueOrDefault(id));
            Same("hits without a critical one", Old("critMisses"), (double)fighter.Tally.HitsWithoutCrit);
            Same("critical hits in a row", Old("critChain"), (double)fighter.Tally.CritsInARow);
            Same("counted attacks", Old("fifthAttackCount"), (double)fighter.Tally.CountedAttacks);
            Same("readied attack", Old("phantomStepBonus"), fighter.Tally.EvadedPercent);
            Same("first hit", Once("firstHitGuarded"), fighter.Tally.Once.Contains("first-hit"));
            Same("death save", Once("deathSaveUsed"), fighter.Tally.Once.Contains("death-save"));
            Same("bell", Once("wardensBellRung"), fighter.Tally.Once.Contains("bell"));
            Same("first strike", Once("firstLightSpent"), fighter.Tally.Once.Contains("first-strike"));
            Same("history", fields.TryGetValue("damageHistory", out var history) && history.ValueKind == JsonValueKind.Array
                ? string.Join(" ", history.EnumerateArray().Select(one => $"{one.GetProperty("element")}@{one.GetProperty("turn")}")) : "",
                string.Join(" ", fighter.DamageHistory.Select(one => $"{one.Element}@{one.Turn}")));
            if (over)
                continue;
            var theirs = fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array
                ? string.Join(" ", effects.EnumerateArray().Select(effect => Key(effect.TryGetProperty("key", out var key) ? key.GetString()! : "", effect.GetProperty("type").GetString()!))) : "";
            Same("effects", theirs, string.Join(" ", fighter.Effects.Select(timed => timed.Key)));
        }
    }

    // An effect the rules put has its kind and target in its key, which the port keeps apart.
    static string Key(string key, string type) => Regex.Replace(key, "(?<!^scene):" + type + ":.*", "");
}
