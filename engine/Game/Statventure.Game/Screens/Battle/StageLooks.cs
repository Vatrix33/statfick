using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// Which figure a fighter has on the stage (GM5 step C4): the hero their own look (<c>look.hero</c>), everybody else one of the
/// maker's presets of their race, always the same for the same fighter. <b>Stand-in until GM9</b> (GM5-P15), whose enemies bring
/// figures of their own: races nobody can choose are shown as the one nearest to them in size and shape, else as humans.
/// </summary>
static class StageLooks
{
    static readonly Dictionary<string, string> Nearest = new(StringComparer.Ordinal) { ["goblin"] = "hobbit", ["wolf"] = "half-beast" };

    const string Human = "human";

    /// <summary>The look of <paramref name="fighter"/>; none: the data has no preset for anybody.</summary>
    /// <param name="hero">The open character's own look, if it has one.</param>
    public static LookHero? Of(Fighter fighter, LookHero? hero, LookData looks)
    {
        if (fighter.Id == Session.GameSession.HeroInBattle && hero is not null)
            return hero;
        var race = fighter.Sheet.Race ?? Human;
        foreach (var shown in new[] { race, Nearest.GetValueOrDefault(race, Human), Human })
            if (looks.PresetsOf(shown) is { Count: > 0 } presets)
                // Neighbours in a row differ: every third of the list, the men first and the women after them.
                return looks.Presets[presets[Number(fighter.Id) * 3 % presets.Count]].Look;
        return null;
    }

    // "enemy-12": 12; an id without a number at its end counts by its letters.
    static int Number(string id)
    {
        var digits = id.Length - id.AsSpan().TrimEnd("0123456789").Length;
        return digits is > 0 and < 9 ? int.Parse(id.AsSpan(id.Length - digits), System.Globalization.CultureInfo.InvariantCulture) : id.Sum(letter => letter);
    }
}
