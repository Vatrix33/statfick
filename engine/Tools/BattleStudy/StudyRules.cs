using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Game.Tests;
using Statventure.Packs;

namespace Statventure.Tools.BattleStudy;

/// <summary>The rules a study's fights are played by: the game's own, from the repo's data, or with a folder of changed entries over it, as a mod's.</summary>
sealed record StudyRules(BattleRules Rules, IReadOnlyList<BattleWeather> Weathers)
{
    /// <param name="data">The game's data (<c>Assets/Data</c>).</param>
    /// <param name="changes">A folder with entries under the same paths (<c>data/battle/statuses/shocked.json</c>); none: the game's as it is.</param>
    public static StudyRules Load(string data, string? changes = null)
    {
        // Not closed: the catalogues read an entry when it is first asked for.
        var files = new VirtualFileSystem(changes is null ? [Mount.Folder(data)] : [Mount.Folder(data), Mount.Folder(changes)]);
        var items = new ItemRules(ItemCatalogue.Load(files), new ForgeRules(ForgeTables.Load(files)));
        return new(new(items, SheetContext.Plain.WithRaces(RaceCatalogue.Load(files))) { Elements = BattleElements.Load(files) },
            [.. TestWeatherInBattle.Kinds.Keys.Select(TestWeatherInBattle.Of)]);
    }

    /// <summary>The same without one reaction: what it is worth is the difference.</summary>
    public BattleRules Without(string reaction) => new(Rules.Items, Rules.Sheets) { Elements = Rules.Elements.Without(reaction) };
}
