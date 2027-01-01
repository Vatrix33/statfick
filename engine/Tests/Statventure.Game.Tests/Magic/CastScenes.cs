using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What the tests of casting share (GM7 step A8): spells made of a few parts, and <see cref="ElementScenes"/>' battle with fighters who know them. A spell's
/// power is 1000 and its element, unless a test says so, one no reaction knows, so a hit does what its part says.
/// </summary>
static class CastScenes
{
    /// <summary>The spell's id where there is only one.</summary>
    public const string Id = "test-spell";

    /// <summary>The draw of a miss that isn't one, and of a chance that comes.</summary>
    public const double Hits = 0.5, Comes = 0;

    public static Spell Casts(string target, params SpellPart[] parts) => new() { Name = "Test Spell", Element = "none", Target = target, Mana = 10, Power = new() { Base = 1000 }, Parts = parts };

    public static SpellPart.Damage Strikes(string to, double percent = 100, int? times = null) => new() { To = to, Percent = percent, Strikes = times };
    public static SpellPart.Heal Heals(string to, double percent = 100) => new() { To = to, Percent = percent };
    public static SpellPart.PutStatus Puts(string to, string status, int? turns = 3) => new() { To = to, Status = status, Turns = turns };
    public static SpellPart.Lasting Lasts(string to, Effect effect, int turns = 2) => new() { To = to, Effect = effect, Turns = turns };
    public static SpellPart.Lasting Slows(string to, double percent = -10) => Lasts(to, new StatPercent { Target = "speed", Amount = percent });

    /// <summary>The rules with these spells, all of them known to whoever <see cref="Begun(Spell, Fighter[])"/> takes.</summary>
    public static BattleRules RulesWith(IReadOnlyDictionary<string, Spell> spells, bool unfinished = false, Func<string, Creature?>? creature = null, Func<Data.Actors.ActorSheet, ClassKit>? classes = null) =>
        new(Rules.Items, Rules.Sheets)
        {
            Elements = Rules.Elements, Weathers = Rules.Weathers, Spells = new(spells), PlaysUnfinishedSpells = unfinished, Creature = creature ?? (_ => null), Classes = classes ?? (_ => ClassKit.None),
        };

    /// <summary>A battle whose fighters all know the spell, in the first one's turn.</summary>
    public static Table Begun(Spell spell, params Fighter[] fighters) => Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell }), fighters);

    /// <summary>A battle whose fighters know every spell there is, in the first one's turn.</summary>
    public static Table Begun(BattleRules rules, params Fighter[] fighters)
    {
        var table = new Table(rules, [.. fighters.Select(fighter => Knowing(fighter, [.. rules.Spells.Spells.Keys.Select(id => new KnownSpell { Id = id })]))]);
        if (table.Battle.Current != fighters[0])
            table.UntilNextTurnOf(fighters[0]);
        return table;
    }

    public static Fighter Knowing(Fighter fighter, params KnownSpell[] spells)
    {
        fighter.Sheet = fighter.Sheet with { Spells = spells };
        return fighter;
    }

    /// <summary>One whose turn it is casts the spell.</summary>
    public static IReadOnlyList<BattleEvent> Cast(this Table table, Fighter? target = null, params double[] draws) => table.Do(battle => battle.Cast(Id, target), draws);

    /// <summary>The same in the caster's next turn, with all its Mana.</summary>
    public static IReadOnlyList<BattleEvent> CastAgain(this Table table, Fighter caster, Fighter? target = null, params double[] draws)
    {
        table.UntilNextTurnOf(caster);
        caster.Sheet = caster.Sheet with { Mana = (int)caster.MaxMana!.Value };
        return table.Cast(target, draws);
    }

    public static double Damage(IEnumerable<BattleEvent> happened, Fighter fighter) => Losses(happened, fighter.Id).Sum(lost => lost.Amount);

    /// <summary>What happened, each by its name.</summary>
    public static string Told(IEnumerable<BattleEvent> happened) => string.Join(" ", happened.Select(one => one.GetType().Name));

    /// <summary>A share of what a hit or a healing does more.</summary>
    public static SpellMore More(double percent, SpellCondition? when = null, string? per = null) => new() { Percent = percent, When = when, Per = per };
}
