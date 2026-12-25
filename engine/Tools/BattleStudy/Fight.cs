using System.Diagnostics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;

namespace Statventure.Tools.BattleStudy;

/// <summary>What a fight is played with: the rules, the weather, and what each side's casters cast, the first of a side the first spell, the second the next.</summary>
sealed record Setting(BattleRules Rules, BattleWeather? Weather, params IReadOnlyList<Spell> Spells)
{
    /// <summary>The status the first caster spreads and the others look for; none: all take the weakest enemy.</summary>
    public string? Wanted { get; init; }
}

/// <summary>How a fight went. <see cref="Party"/> and <see cref="Foes"/>: the share of their HP the sides have left, 0 to 1; not <see cref="Ended"/>: cut off at <see cref="Fight.Longest"/>.</summary>
sealed record Outcome(bool Ended, bool Won, double Party, double Foes, int Turns, int Actions, int Reactions)
{
    /// <summary>The finer measure: what the party has left of its HP less what its enemies have.</summary>
    public double Margin => Party - Foes;

    /// <summary>1 won, 0 lost, a fight cut off half of it.</summary>
    public double Win => !Ended ? 0.5 : Won ? 1 : 0;
}

/// <summary>A whole battle by the game's rules, both sides led by <see cref="Mind"/>, its casters by <see cref="Spell"/>.</summary>
static class Fight
{
    /// <summary>The actions after which a fight is cut off.</summary>
    public const int Longest = 600;

    /// <summary>The time all choices of <see cref="Mind"/> took in this process, and how many there were.</summary>
    public static (long Ticks, long Count) Thinking => (_ticks, _count);
    static long _ticks, _count;

    /// <summary>The same case, setting and seed give the same fight.</summary>
    public static Outcome Play(StudyCase one, Setting setting, int seed)
    {
        var source = new Random(seed * 100003 + one.Index);
        double Draw() => source.NextDouble();
        var battle = new Battle(setting.Rules, [.. Side(one.Heroes, BattleSide.Party, setting), .. Side(one.Foes, BattleSide.Enemies, setting)], Draw, setting.Weather);
        foreach (var hero in battle.Fighters.Where(fighter => fighter.Side == BattleSide.Party))
            hero.Sheet = hero.Sheet with { Hp = (int)hero.MaxHp!.Value, Mana = (int)hero.MaxMana!.Value };
        var began = battle.Fighters.ToDictionary(fighter => fighter.Id, fighter => fighter.MaxHp!.Value);
        // Each caster's place among its side's.
        var places = one.Heroes.Select((form, i) => (form, Id: IdOf(BattleSide.Party, i))).Where(pair => pair.form.Casts).Select((pair, place) => (pair.Id, place))
            .Concat(one.Foes.Select((form, i) => (form, Id: IdOf(BattleSide.Enemies, i))).Where(pair => pair.form.Casts).Select((pair, place) => (pair.Id, place)))
            .ToDictionary(pair => pair.Id, pair => pair.place);
        var (happened, actions) = (new List<BattleEvent>(), 0);
        battle.Start();
        for (; battle.Outcome is null && actions < Longest; actions++)
        {
            if (places.TryGetValue(battle.Current!.Id, out var place)
                && setting.Spells[place % setting.Spells.Count].Cast(battle, setting.Wanted, spreads: place % setting.Spells.Count == 0, Draw, happened))
                continue;
            var start = Stopwatch.GetTimestamp();
            var choice = Mind.Choices(battle).FirstOrDefault();
            Interlocked.Add(ref _ticks, Stopwatch.GetTimestamp() - start);
            Interlocked.Increment(ref _count);
            Mind.Act(battle, choice);
        }
        // Whoever came later, a summon, isn't counted.
        double Left(BattleSide side) => battle.Fighters.Where(fighter => fighter.Side == side && began.ContainsKey(fighter.Id)).Sum(fighter => Math.Max(0, fighter.Sheet.Hp))
            / battle.Fighters.Where(fighter => fighter.Side == side && began.ContainsKey(fighter.Id)).Sum(fighter => began[fighter.Id]);
        return new(battle.Outcome is not null, battle.Outcome == BattleOutcome.Victory, Left(BattleSide.Party), Left(BattleSide.Enemies), battle.Fighters.Sum(fighter => fighter.Turns), actions,
            happened.OfType<ElementsReacted>().Count());
    }

    static string IdOf(BattleSide side, int place) => side == BattleSide.Enemies ? $"enemy-{place + 1}" : place == 0 ? "player" : $"ally-{place}";

    static IEnumerable<Fighter> Side(IReadOnlyList<Combatant> forms, BattleSide side, Setting setting) => forms.Select((form, i) =>
        new Fighter(IdOf(side, i), form.Name ?? (i == 0 ? "You" : $"Ally {i}"), side, form.Sheet) { Traits = form.Traits });
}
