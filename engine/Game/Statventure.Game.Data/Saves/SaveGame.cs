using System.Globalization;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Data.Saves;

/// <summary>
/// The save (Docs/Game/Foundation.md, "The records and files GM1 adds"; GM1-P5): one character's whole state, the record
/// <c>save.game</c>. A slot's file holds its binary form behind the engine's save header (<c>saves/&lt;slot&gt;.dat</c>),
/// a character file its JSON form. Version 1 (GM1) held the character's name (Q1); version 2 (GM2-P5; Docs/Game/Hero.md,
/// "The save, version 2" and "How it works", step 6) adds the hero: its sheet (<see cref="ActorSheet"/>) and its look
/// (<see cref="LookHero"/>, none until the maker confirms it: a hero without a race and a look opens on the new hero's
/// flow, Q26); version 3 (GM4-P1; Docs/Game/World.md, "The save (B3)") adds the hero's world (<see cref="WorldState"/>, none:
/// a new one is made when the character opens); version 4 (GM6-202; Docs/Game/Combat.md and Towns.md) the battle they are in
/// (<see cref="BattleState"/>, none: in none) and what they left in the towns (<see cref="TownState"/>, none: nothing yet). Version 1 is kept as <see cref="V1"/>, its <c>Upgrade()</c> giving the old
/// game's new hero with no race and no look, so a GM1 character opens on that flow, version 2 as <see cref="V2"/>, its
/// <c>Upgrade()</c> giving no world, and version 3 as <see cref="V3"/>, its <c>Upgrade()</c> giving no battle and no towns; each later milestone adds its part so. Not a kind of mods: no
/// <see cref="KindAttribute"/>, and marked <see cref="NotAPackKindAttribute"/> so the editor offers no New entry of it
/// (the user's Q26 of GM1). The theme and Dev Mode are settings (GM1-4, GM1-13), the random state isn't saved (GM1-5),
/// and the slot's last write time is its file's. A save the game opens is first <see cref="Corrected"/> (Q45).
/// </summary>
[NotAPackKind]
[Record("save.game", 4)]
public sealed record SaveGame
{
    /// <summary>The longest name (Q1: the old companions' name field's <c>maxlength</c>, counted as it counts, in UTF-16 units).</summary>
    public const int MaxNameLength = 80;

    /// <summary>The character's name as the player gave it (Q1), kept exactly as typed.</summary>
    [Field(1)] [Help("The character's name, as the slot list shows it.")] public string Name { get; init; } = "";

    /// <summary>The hero's sheet (GM2-P5): a new hero's (the old <c>defaultCharacter</c>) until it is played.</summary>
    [Field(2)] [Help("The hero's sheet: race, level, EXP, points, attributes, bonuses, HP, Mana and purse.")] public ActorSheet Hero { get; init; } = new();

    /// <summary>The hero's look (GM2-P5, GM2-P6), or null until the maker confirms one (a hero of an enemy-only race chosen in Dev Mode has none, Q27).</summary>
    [Field(3)] [Help("The hero's look as the character maker made it (none: not made yet, or an enemy-only race chosen in Dev Mode).")] public LookHero? Look { get; init; }

    /// <summary>The hero's world (GM4-P1), or null for one not made yet: a character of GM1 to GM3, until it is next opened.</summary>
    [Field(4)] [Help("The character's world: the time, the place, the journey and what they have opened (none: made anew when the character is next opened).")] public WorldState? World { get; init; }

    /// <summary>The battle the hero is in (GM5-2), until its result was seen and its items taken or left; or null. The hero's own sheet isn't in it: it is <see cref="Hero"/>.</summary>
    [Field(5)] [Help("The battle the character is in, as it stands (none: they are in none).")] public BattleState? Battle { get; init; }

    /// <summary>What the hero left and did in the towns (GM6), or null for nothing yet.</summary>
    [Field(6)] [Help("The shops' goods, the recipes learned and what was sold, brewed and reforged (none: nothing yet).")] public TownState? Towns { get; init; }

    /// <summary>Version 1 (GM1): the character's name only.</summary>
    [Record("save.game", 1)]
    public sealed record V1
    {
        [Field(1)] public string Name { get; init; } = "";

        /// <summary>The name kept; the old game's new hero (<see cref="ActorSheet"/>'s defaults: HP 31, Mana 20, 5 gold) with no race and no look.</summary>
        public V2 Upgrade() => new() { Name = Name };
    }

    /// <summary>Version 2 (GM2 and GM3): the name, the hero and the look.</summary>
    [Record("save.game", 2)]
    public sealed record V2
    {
        [Field(1)] public string Name { get; init; } = "";
        [Field(2)] public ActorSheet Hero { get; init; } = new();
        [Field(3)] public LookHero? Look { get; init; }

        /// <summary>Everything kept; no world yet.</summary>
        public V3 Upgrade() => new() { Name = Name, Hero = Hero, Look = Look };
    }

    /// <summary>Version 3 (GM4 step B3): the name, the hero, the look and the world.</summary>
    [Record("save.game", 3)]
    public sealed record V3
    {
        [Field(1)] public string Name { get; init; } = "";
        [Field(2)] public ActorSheet Hero { get; init; } = new();
        [Field(3)] public LookHero? Look { get; init; }
        [Field(4)] public WorldState? World { get; init; }

        /// <summary>Everything kept; in no battle, and nothing of the towns (neither was saved before).</summary>
        public SaveGame Upgrade() => new() { Name = Name, Hero = Hero, Look = Look, World = World };
    }

    /// <summary>
    /// The save as the game opens it (the user's Q45, 2026-11-16: out-of-range numbers corrected silently, as the old
    /// game's <c>normalizeCharacter</c>): the hero's sheet through <see cref="SheetCorrection.Correct"/>; the name and the
    /// look as they are (the look's checks refuse what the maker couldn't make). With the game's item rules and races
    /// (<paramref name="items"/>, <paramref name="context"/>; GM3-P31) a slot holding an item the hero's race can't wear is
    /// emptied too, silently, as the old <c>enforceRaceEquipmentRestrictions</c> (<c>app.js</c> 3027) on the catalogue's
    /// load; an id the data doesn't know stays (Q11). With the game's <paramref name="spells"/> the ranks a spell no longer
    /// offers go (GM7-45). With the <paramref name="continent"/> the world is corrected
    /// (<see cref="WorldState.Corrected"/>); a world that is none stays none, for its seed is drawn by whoever opens the save. The towns are
    /// corrected always (<see cref="TownState.Corrected"/>), goods nobody knows only by the <paramref name="items"/>; the battle by
    /// whoever has its rules (<see cref="BattleState.Corrected"/>).
    /// </summary>
    public SaveGame Corrected(ItemRules? items = null, SheetContext? context = null, Continent? continent = null, SpellCatalogue? spells = null)
    {
        var hero = SheetCorrection.Correct(Hero, spells: spells);
        if (items is not null && context is not null && hero.Gear is not null)
            hero = items.EnforceRaceRestrictions(hero, context);
        return this with { Hero = hero, World = continent is null ? World : World?.Corrected(continent), Towns = Towns?.Corrected(items) };
    }

    /// <summary>
    /// What is wrong with <paramref name="name"/> as a character's name, or null: empty once trimmed, longer than
    /// <see cref="MaxNameLength"/>, or holding a control character. Each problem a phrase naming the name (the editor shows
    /// it on the field, the game after "That file is not a valid character save: ").
    /// </summary>
    public static IEnumerable<string> NameProblems(string name)
    {
        if (name.Trim().Length == 0)
            yield return "the name is empty";
        if (name.Length > MaxNameLength)
            yield return $"the name has {name.Length} characters, more than {MaxNameLength}";
        foreach (var c in name)
            if (char.IsControl(c))
            {
                yield return $"the name holds a control character (U+{((int)c).ToString("X4", CultureInfo.InvariantCulture)})";
                break;
            }
    }

    /// <summary>The first of <see cref="NameProblems"/>, or null when the name is a good one.</summary>
    public static string? NameProblem(string name) => NameProblems(name).FirstOrDefault();

    [Check]
    static void GoodName(SaveGame save, CheckContext check)
    {
        foreach (var problem in NameProblems(save.Name))
            check.Report(RecordPath.Root.Field(nameof(Name)), problem);
    }

    /// <summary>The look is the hero's race's (the race and the look are chosen together, Q25, Q26).</summary>
    [Check]
    static void LookOfTheHerosRace(SaveGame save, CheckContext check)
    {
        if (save.Look is { } look && look.Race != save.Hero.Race)
            check.Report(RecordPath.Root.Field(nameof(Look)).Field(nameof(LookHero.Race)),
                save.Hero.Race is { } race ? $"the look is a {look.Race}'s, but the hero is a {race}" : $"the look is a {look.Race}'s, but the hero has no race");
    }
}
