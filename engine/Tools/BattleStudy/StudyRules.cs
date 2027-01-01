using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Packs;

namespace Statventure.Tools.BattleStudy;

/// <summary>The rules a study's fights are played by: the game's own, from the repo's data, or with a folder of changed entries over it, as a mod's.</summary>
sealed record StudyRules(BattleRules Rules)
{
    /// <summary>The kinds of weather, in their order.</summary>
    public IEnumerable<BattleWeather> Weathers => Rules.Weathers.Kinds.Values;

    /// <param name="assets">The folder with the game's data and its world (<c>Assets</c>).</param>
    /// <param name="changes">A folder with entries under the same paths (<c>data/battle/statuses/shocked.json</c>, <c>world/weather/fog.json</c>); none: the game's as it is.</param>
    public static StudyRules Load(string assets, string? changes = null)
    {
        // Not closed: the catalogues read an entry when it is first asked for.
        var files = new VirtualFileSystem([Mount.Folder(Path.Combine(assets, "Data")), Mount.Folder(Path.Combine(assets, "World")), .. changes is null ? Array.Empty<Mount>() : [Mount.Folder(changes)]]);
        var items = new ItemRules(ItemCatalogue.Load(files), new ForgeRules(ForgeTables.Load(files)));
        return new(new BattleRules(items, SheetContext.Plain.WithRaces(RaceCatalogue.Load(files))) { Elements = BattleElements.Load(files), Weathers = BattleWeathers.Load(files) });
    }

    /// <summary>The same without one reaction: what it is worth is the difference.</summary>
    public BattleRules Without(string reaction) => new(Rules.Items, Rules.Sheets) { Elements = Rules.Elements.Without(reaction) };
}
