using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;

namespace Statventure.Game.Screens.Battle;

/// <summary>Which figure stands for a fighter (<see cref="StageLooks.Of"/>).</summary>
/// <param name="Look">Somebody's look; a mannequin's: the one whose body it is as large as.</param>
/// <param name="Mannequin">The mannequin's model; none: the look itself is shown.</param>
readonly record struct StageLook(LookHero Look, string? Mannequin = null);

/// <summary>
/// Which figure a fighter has on the stage (GM5 step C4): the hero their own look (<c>look.hero</c>), a companion one of the
/// maker's presets of their race, everybody else a plain mannequin, always the same for the same fighter. <b>The mannequins are
/// a stand-in until GM9</b> (GM5-P15, GM5-94), whose creatures bring figures of their own: they wear nobody's face, hair or
/// clothes, so that nobody takes a wolf for a person. Each is as large as a body of its race, or of the race the maker has
/// that is nearest to it in size, else as a human's.
/// </summary>
static class StageLooks
{
    static readonly Dictionary<string, string> Nearest = new(StringComparer.Ordinal) { ["goblin"] = "hobbit", ["wolf"] = "half-beast" };

    const string Human = "human";

    /// <summary>The figure of <paramref name="fighter"/>; none: the data has no preset for anybody.</summary>
    /// <param name="hero">The open character's own look, if it has one.</param>
    public static StageLook? Of(Fighter fighter, LookHero? hero, LookData looks)
    {
        if (fighter.Id == Session.GameSession.HeroInBattle && hero is not null)
            return new(hero);
        var race = fighter.Sheet.Race ?? Human;
        var number = Number(fighter.Id);
        foreach (var shown in new[] { race, Nearest.GetValueOrDefault(race, Human), Human })
            if (looks.PresetsOf(shown) is { Count: > 0 } presets)
            {
                // Neighbours in a row differ: every third of the list, the men first and the women after them; the builds in turn.
                var look = looks.Presets[presets[number * 3 % presets.Count]].Look;
                return new(look, fighter.IsHero ? null : $"{ItemPictures.MannequinFolder}/human-{look.Sex}-{LookNames.Builds[number % LookNames.Builds.Count]}");
            }
        return null;
    }

    // "enemy-12": 12; an id without a number at its end counts by its letters.
    static int Number(string id)
    {
        var digits = id.Length - id.AsSpan().TrimEnd("0123456789").Length;
        return digits is > 0 and < 9 ? int.Parse(id.AsSpan(id.Length - digits), System.Globalization.CultureInfo.InvariantCulture) : id.Sum(letter => letter);
    }
}
