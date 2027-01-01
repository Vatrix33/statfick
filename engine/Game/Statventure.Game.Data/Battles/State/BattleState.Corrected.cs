using System.Collections;
using Statventure.Game.Data.Actors;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

// A saved battle that is broken, or names what is no longer there (the old restore, combat.js 6694–6751).
public sealed partial record BattleState
{
    // More than any number of a battle, and still exact.
    const double Most = 1e15;

    // The most turns anybody has had, and the most an effect still lasts: so that no battle runs on for hours by itself.
    const int MostTurns = 1_000_000;

    /// <summary>The most turns from now anything lasts, as it is put on (<see cref="Battle.TurnIn"/>) and out of a save.</summary>
    internal const int Longest = 1000;

    const double MostActionPoints = 100;

    const int MostOfADrop = 1000;

    /// <summary>
    /// The battle as it can go on, everybody with a sheet, or none if it can't: silently, as the old game. A state the rules made comes
    /// out as it went in.
    /// <para>No battle: without a hero or without an enemy, with somebody who has no name, no sheet or an id another has, called by
    /// nobody who is there; when it is nobody's turn, or that of one who can't have it; with a number that is none.</para>
    /// <para>Put right: numbers out of their range (the sheets' by <see cref="SheetCorrection"/>); gone are statuses the data no
    /// longer has, weathers too, what never ends and would hold the battle up, answers nobody can give any more, fields that are nobody's, what went with a barrier, a hold or a field that is gone, lines without words, and the items
    /// the data doesn't know, among the loot and on those whose sheets the battle keeps (GM5-150). A creature or a skill it doesn't know stays and does
    /// nothing: its mod may come back; so do the items on the sheets the save has elsewhere, the hero's (Q11 of Docs/Game/Arms.md).</para>
    /// </summary>
    /// <param name="sheets">The sheets of those the save has elsewhere, by their ids: taken as they are, in place of the state's own.</param>
    public BattleState? Corrected(BattleRules rules, IReadOnlyDictionary<string, ActorSheet>? sheets = null)
    {
        var ids = Fighters.Select(fighter => fighter.Id).ToHashSet(StringComparer.Ordinal);
        if (!IsSound(this) || Fighters.Count > Battle.MostFighters || ids.Count != Fighters.Count
            || !Fighters.Any(fighter => fighter is { Side: BattleSide.Party, SummonedBy: null }) || Fighters.All(fighter => fighter.Side == BattleSide.Party)
            || Fighters.Any(fighter => string.IsNullOrWhiteSpace(fighter.Id) || string.IsNullOrWhiteSpace(fighter.Name) || fighter.SummonedBy is { } caller && (caller == fighter.Id || !ids.Contains(caller))))
            return null;
        var fighters = new Dictionary<string, FighterState>(StringComparer.Ordinal);
        foreach (var fighter in Fighters)
            if (sheets?.GetValueOrDefault(fighter.Id) is { } handed)
                fighters.Add(fighter.Id, fighter.Corrected(rules) with { Sheet = handed });
            else if (fighter.Sheet is not null)
                fighters.Add(fighter.Id, fighter.Corrected(rules));
            else
                return null;
        // A field needs somebody whose it is, and as a weather does one who counts its turns. What holds as long as it lies has to be something.
        List<BattleField> fields = [.. Fields.Where(field => ids.Contains(field.Caster) && Counts(field.By) && field.Part.While.Count > 0).DistinctBy(field => field.Tie)
            .Select(field => field with { Ends = Turn(field.Ends, fighters[field.By].Turns), Cast = field.Cast with { Power = Math.Max(0, field.Cast.Power) } })];
        // What goes with a barrier, a hold, a status or a field that isn't there any more is over.
        var barriers = fighters.Values.SelectMany(fighter => fighter.Effects.Where(Battle.HasCompany).Select(timed => Battle.TieOf(fighter.Id, timed.Key))).Concat(fields.Select(field => field.Tie)).ToHashSet(StringComparer.Ordinal);
        bool Stays(TimedEffect timed) => timed.With is not { } barrier || barriers.Contains(barrier);
        foreach (var fighter in fighters.Values.Where(fighter => !fighter.Effects.All(Stays)).ToList())
            fighters[fighter.Id] = fighter with { Effects = [.. fighter.Effects.Where(Stays)] };

        // One that was set needs somebody who counts its turns: one of the battle who stands, or who fell as the last of its side (GM5-153: else
        // another would have gone on counting). Without, the place's own is back.
        WeatherState? Known(WeatherState weather)
        {
            var place = weather.Place is { } own && rules.Weather(own) is not null ? own : null;
            var set = weather.Set is { } over && rules.Weather(over.Kind) is not null && Counts(over.By) ? over with { Ends = Turn(over.Ends, fighters[over.By].Turns) } : null;
            return place is null && set is null ? null : new() { Place = place, Set = set };
        }

        bool Counts(string id) => Stands(id) || fighters.GetValueOrDefault(id) is { } fallen && !fighters.Values.Any(other => other.Side == fallen.Side && Stands(other.Id));
        bool Stands(string id) => fighters.GetValueOrDefault(id) is { Sheet.Hp: > 0 };
        // The one that is asked about is a hero's, and can be given.
        List<Reaction> answers = Outcome is not null || Current is null ? [] : [.. Answers.Where(answer => ids.Contains(answer.Fighter) && ids.Contains(answer.Attacker) && answer.ManaCost >= 0).Take(Battle.MostReactions)
            .SkipWhile(answer => !(fighters[answer.Fighter] is { Side: BattleSide.Party, SummonedBy: null } hero && hero.Sheet!.Mana >= answer.ManaCost && Stands(answer.Fighter) && Stands(answer.Attacker)))];
        if (Outcome is null && !(Current is null ? fighters.Values.All(fighter => fighter.Turns == 0)
            : fighters.GetValueOrDefault(Current) is { Traits.Inert: false, Turns: > 0 } && (Stands(Current) || answers.Count > 0)))
            return null;
        return this with
        {
            Fighters = [.. fighters.Values],
            Current = Outcome is null ? Current : null,
            ActionPoints = Outcome is null && Current is not null ? Math.Clamp(ActionPoints, 0, MostActionPoints) : 0,
            Plumes = new Dictionary<string, Plume>(Plumes.Where(plume => ids.Contains(plume.Key) && ids.Contains(plume.Value.Fallen))),
            Answers = answers,
            // No later one gets the id of one that is there.
            Summoned = Math.Max(Summoned, ids.Select(Battle.NumberOfSummon).Max()),
            ArmorBreaks = Math.Max(0, ArmorBreaks),
            Spoils = Spoils with
            {
                Experience = Math.Max(0, Spoils.Experience), Silver = Math.Max(0, Spoils.Silver),
                Learned = new Dictionary<string, double>(Spoils.Learned.Where(one => ids.Contains(one.Key) && one.Value >= 0)),
                Loot = Outcome is null or BattleOutcome.Victory ? [.. Spoils.Loot.Where(loot => rules.Items.Get(loot.Item) is not null)] : [],
            },
            Weather = Weather is { } weather ? Known(weather) : null,
            Fields = fields,
            Page = new()
            {
                Target = Page.Target is { } target && ids.Contains(target) ? target : null,
                EscapeChance = Page.EscapeChance is { } chance ? Math.Clamp(chance, 0, 100) : null,
                Log = [.. Page.Log.Where(line => line.Text.Length > 0).TakeLast(BattlePage.MostSavedLines)],
                EndedIn = Outcome is not null && Page.EndedIn is { } last && ids.Contains(last) ? last : null,
            },
        };
    }

    // Whether every number in a record is one, and none beyond reason. The kinds of effects are many, so it looks at them by their fields.
    static bool IsSound(object? value) => value switch
    {
        null or string or bool or int or long or Enum => true,
        double number => Math.Abs(number) <= Most,
        IDictionary map => map.Values.Cast<object?>().All(IsSound),
        IEnumerable list => list.Cast<object?>().All(IsSound),
        _ => RecordShape.Of(value.GetType()).Fields.All(field => IsSound(field.Get(value))),
    };

    /// <summary>One turn a saved battle names, held to what can be.</summary>
    internal static int Turn(int turn, int now) => Math.Min(turn, now + Longest);

    /// <summary>A count of turns, hits or falls, held to what can be.</summary>
    internal static int Turns(int turns) => Math.Clamp(turns, 0, MostTurns);

    internal static Bounty Corrected(Bounty bounty) =>
        bounty with { Drops = [.. bounty.Drops.Select(drop => drop with { Minimum = Math.Min(drop.Minimum, MostOfADrop), Maximum = Math.Min(drop.Maximum, MostOfADrop) })] };
}
