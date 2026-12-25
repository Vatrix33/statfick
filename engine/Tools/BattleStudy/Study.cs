using System.Globalization;
using Statventure.Game.Data.Battles;

namespace Statventure.Tools.BattleStudy;

/// <summary>A line of a table: what it is about, and the numbers.</summary>
sealed record Row(string Name, params IReadOnlyList<string> Cells);

/// <summary>
/// The tables: each thing played in the same fights with and without it (<see cref="Comparison"/>). What there is comes from the
/// data: a new weather, status or reaction has its row by itself.
/// </summary>
/// <param name="play">The outcomes of a setting (told apart by its key) over a set of cases, in the cases' and seeds' order.</param>
sealed class Study(StudyRules game, Func<string, string, Setting, IReadOnlyList<Outcome>> play)
{
    /// <summary>The sets of cases (<c>cases.cjs</c>): a party of fighters; with one caster; with two; fighters against enemies with a caster.</summary>
    public const string Fighters = "fighters", Caster = "caster", Casters = "casters", Against = "against";

    /// <summary>The chance beside the certain one: about what the first spells have (Spell-Augmentation.md).</summary>
    public const double Likely = 20;

    /// <summary>The tables by name, with their heads.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Tables { get; } = new OrderedDictionary<string, IReadOnlyList<string>>
    {
        ["weathers"] = ["Weather", "without spells: HP", "won", "longer", "one caster, its best element: HP", "its worst: HP"],
        ["statuses"] = ["Status", "one caster, certain: HP", "won", $"one caster, {Likely} %: HP", "two casters, certain: HP", "won", "an enemy caster, certain: HP", "won"],
        ["reactions"] = ["Reaction", "two casters: HP", "won", "reactions a fight", "fights unchanged by it"],
    };

    public IEnumerable<Row> RowsOf(string table, IReadOnlyCollection<string> only)
    {
        bool Asked(string id) => only.Count == 0 || only.Contains(id);
        return table switch
        {
            "weathers" => game.Weathers.Where(weather => Asked(weather.Id)).Select(Weather),
            "statuses" => game.Rules.Elements.Statuses.Where(status => Asked(status.Key)).Select(status => Status(status.Key, status.Value)),
            "reactions" => game.Rules.Elements.Reactions.Where(reaction => Asked(reaction.Key)).Select(reaction => Reaction(reaction.Key, reaction.Value)),
            _ => throw new ArgumentException($"no table \"{table}\""),
        };
    }

    Row Weather(BattleWeather weather)
    {
        var (does, plain) = (weather.Does, new Spell(Spell.Plain));
        Comparison In(string set, string element) =>
            Comparison.Of(play($"{element} {weather.Id}", set, new(game.Rules, weather, new Spell(element))), play(element, set, new(game.Rules, null, new Spell(element))));
        // What acts on no spell and no caster changes nothing there: a dash.
        var alone = does.Effects.Count == 0 ? null : In(Fighters, Spell.Plain);
        var byDamage = does.SpellDamage.OrderByDescending(spell => spell.Value).ToList();
        var best = byDamage.FirstOrDefault() is { Value: > 0 } most ? most.Key : does.EverySpellDamage != 0 ? "basic" : Spell.Plain;
        var worst = byDamage.LastOrDefault() is { Value: < 0 } least ? least.Key : null;
        var nothing = alone is null && byDamage.Count == 0 && does.EverySpellDamage == 0;
        return new(weather.Name, alone is null ? "–" : Text(alone.Hp), alone is null ? "–" : Text(alone.Odds), alone is null ? "–" : $"{Number(alone.Length)} %",
            nothing ? "–" : $"{Text(In(Caster, best).Hp)} ({best})", worst is null ? "–" : $"{Text(In(Caster, worst).Hp)} ({worst})");
    }

    Row Status(string id, BattleStatus status)
    {
        // Without it: the same spell whose chance is 0, so that both draw alike.
        Comparison With(string set, double chance)
        {
            Spell Of(double percent) => new(Spell.Plain, ChanceOf(id, status, percent)) { Heals = status.Helps };
            return Comparison.Of(play($"{id} {chance}", set, new(game.Rules, null, Of(chance))), play(status.Helps ? "no blessing" : "no status", set, new(game.Rules, null, Of(0))));
        }
        var (certain, likely, two, enemy) = (With(Caster, 100), With(Caster, Likely), With(Casters, 100), With(Against, 100));
        return new(status.Name, Text(certain.Hp), Text(certain.Odds), Text(likely.Hp), Text(two.Hp), Text(two.Odds), Text(enemy.Hp), Text(enemy.Odds));
    }

    Row Reaction(string id, BattleReaction reaction)
    {
        var setting = SettingOf(reaction);
        var with = play($"{id} on", Casters, setting);
        var worth = Comparison.Of(with, play($"{id} off", Casters, setting with { Rules = game.Without(id) }));
        return new(reaction.Name, Text(worth.Hp), Text(worth.Odds), with.Average(one => one.Reactions).ToString("0.00", CultureInfo.InvariantCulture), $"{worth.Same} of {worth.Fights}");
    }

    /// <summary>What two casters cast for a reaction to come about: the first puts on the status it needs, the other answers with its element.</summary>
    public Setting SettingOf(BattleReaction reaction)
    {
        // One that reacts with any status: the plainest.
        var needed = reaction.Statuses.Count > 0 ? reaction.Statuses[0] : "soaked";
        StatusChance Chance(string status, double percent) => ChanceOf(status, game.Rules.Elements.Statuses[status], percent);
        var answer = reaction.Feeds is { } fed ? new Spell(reaction.Element, Chance(fed, 50)) : reaction.Certain is { } certain ? new(reaction.Element, Chance(certain, Likely)) : new(reaction.Element);
        return new(game.Rules, null, new Spell(Spell.Plain, Chance(needed, 100)) { AtAll = reaction.OthersPercent > 0 }, answer) { Wanted = needed };
    }

    /// <summary>
    /// A status as a spell of the study puts it on: <b>made up until GM7</b>, whose spells say it: 3 turns for the slow ones, 1 for a lost turn or Action
    /// Point, else 2; a turn's share of 15 % of the damage or 20 % of the healing.
    /// </summary>
    public static StatusChance ChanceOf(string id, BattleStatus status, double percent) =>
        new(id, percent, id is "cracked" or "hexed" or "bleeding" ? 3 : status.Stuns || status.ActionPoints > 0 ? 1 : 2)
        { SharePercent = status.EachTurn switch { BattleStatus.Damage => 15, BattleStatus.Healing => 20, _ => 0 } };

    static string Number(double value) => (value >= 0 ? "+" : "−") + Math.Abs(value).ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>A mean with its error: "+2.3 ± 0.4".</summary>
    public static string Text(Measured measured) => $"{Number(measured.Mean)} ± {measured.Error.ToString("0.0", CultureInfo.InvariantCulture)}";
}
