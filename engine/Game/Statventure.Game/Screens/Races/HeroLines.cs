using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Looks;

namespace Statventure.Game.Screens.Races;

/// <summary>
/// A hero as the log says it (GM2 step 13; Docs/Game/Hero.md, "How it works", step 13): one form of a look and one of a
/// hero's numbers, written alike by the maker's, the sheet's and the live views' lines, so <c>end-to-end.sh</c> can hold
/// what one screen logged to what another did (the look made in the maker to the hero's sheet, a run's sheet to the next
/// run's after Continue).
/// </summary>
public static class HeroLines
{
    /// <summary>
    /// A look: <c>&lt;race&gt;, &lt;sex&gt;, body &lt;body&gt;[, preset &lt;preset&gt;]; &lt;category&gt; &lt;part&gt;, …;
    /// &lt;slot&gt; &lt;swatch&gt;, …</c>, the categories and the slots in <see cref="LookNames"/>' order (a key it doesn't
    /// name after them, ordinally), so two equal looks are one text whatever their maps' order.
    /// </summary>
    public static string Look(LookHero look)
    {
        var head = $"{look.Race}, {look.Sex}, body {look.Body}" + (look.Preset is { } preset ? $", preset {preset}" : "");
        return $"{head}; {Pairs(look.Parts, LookNames.Categories)}; {Pairs(look.Colours, LookNames.Slots)}";
    }

    static string Pairs(IReadOnlyDictionary<string, string> pairs, IReadOnlyList<string> order) =>
        string.Join(", ", pairs.OrderBy(p => Rank(order, p.Key)).ThenBy(p => p.Key, StringComparer.Ordinal).Select(p => $"{p.Key} {p.Value}"));

    static int Rank(IReadOnlyList<string> order, string key)
    {
        for (var i = 0; i < order.Count; i++)
            if (order[i] == key)
                return i;
        return order.Count;
    }

    /// <summary>
    /// A hero's numbers as the sheet shows them (<see cref="ActorRules.Evaluate"/>'s): <c>level 2, EXP 0, 4 free points,
    /// HP 47/62, Mana 30/40; STR 12 VIT 11 …; with the race STR 14 VIT 11 …</c> (the eight base attributes, then the current
    /// ones, in the old order: <see cref="HeroTexts.Attributes"/>), numbers as the sheet writes them.
    /// </summary>
    public static string Numbers(ActorSheet hero, SheetValues values)
    {
        // JavaScript's String(n), as the sheet writes its numbers.
        static string N(double n) => Sheet.SheetTexts.Number(n);
        var based = string.Join(" ", HeroTexts.Attributes.Select(a => $"{a.Short} {N(values.BaseAttributes[a.Key])}"));
        var current = string.Join(" ", HeroTexts.Attributes.Select(a => $"{a.Short} {N(values.CurrentAttributes[a.Key])}"));
        return $"level {hero.Level}, EXP {N(hero.Experience)}, {hero.FreePoints} free points, HP {N(values.Hp)}/{N(values.MaxHp)}, " +
               $"Mana {N(values.Mana)}/{N(values.MaxMana)}; {based}; with the race {current}";
    }
}
