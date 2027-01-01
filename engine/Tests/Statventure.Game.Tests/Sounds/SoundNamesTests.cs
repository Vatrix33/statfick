using Statventure.Audio;
using Statventure.Game.Sounds;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests.Sounds;

/// <summary>
/// The game's sounds' names: GM1's eight interface sounds (GM1-11, Q13; Docs/Game/Foundation.md, "The sounds"), final
/// since GM1 step 2, GM2's seven for the hero (Q38, GM2 step 12; Docs/Game/Hero.md, "How it works", step 12) and GM3's
/// five for the gear (Q13, Q151–Q155, GM3 step 17; Docs/Game/Arms.md, "How it works", step 17), GM6's eight for the towns (GM6-2, step
/// C7; Docs/Game/Towns.md).
/// </summary>
public class SoundNamesTests
{
    [Fact]
    public void TheEightNamesAndWhereTheirPatchesAre()
    {
        Assert.Equal(
            ["ui-press", "ui-toggle", "ui-open", "ui-close", "game-saved", "game-opened", "ui-refused", "game-deleted"],
            [SoundNames.Press, SoundNames.Toggle, SoundNames.Open, SoundNames.Close, SoundNames.Saved, SoundNames.Opened, SoundNames.Refused, SoundNames.Deleted]);
        Assert.Equal("audio/effects/ui-press", SoundNames.PatchPath(SoundNames.Press));
    }

    /// <summary>GM2's seven, in Q38's order (a race chosen, a maker choice changed, the random roll, a point spent, a level up, a respec, the hero confirmed).</summary>
    [Fact]
    public void TheHerosSevenNames()
    {
        Assert.Equal(
            ["race-chosen", "maker-choice", "maker-random", "point-spent", "level-up", "respec", "hero-confirmed"],
            [SoundNames.RaceChosen, SoundNames.MakerChoice, SoundNames.MakerRandom, SoundNames.PointSpent, SoundNames.LevelUp, SoundNames.Respec, SoundNames.HeroConfirmed]);
        Assert.Equal(["race-chosen", "maker-choice", "maker-random", "point-spent", "level-up", "respec", "hero-confirmed"], SoundNames.Hero);
        Assert.Equal("audio/effects/hero-confirmed", SoundNames.PatchPath(SoundNames.HeroConfirmed));
    }

    /// <summary>GM3's five, in the order they were asked (Q151–Q155: a weapon, armour, an artifact equipped; an item unequipped; a piece forged).</summary>
    [Fact]
    public void TheGearsFiveNames()
    {
        Assert.Equal(
            ["weapon-equipped", "armor-equipped", "artifact-equipped", "item-unequipped", "item-forged"],
            [SoundNames.WeaponEquipped, SoundNames.ArmorEquipped, SoundNames.ArtifactEquipped, SoundNames.ItemUnequipped, SoundNames.ItemForged]);
        Assert.Equal(["weapon-equipped", "armor-equipped", "artifact-equipped", "item-unequipped", "item-forged"], SoundNames.Gear);
        Assert.Equal("audio/effects/item-forged", SoundNames.PatchPath(SoundNames.ItemForged));
    }

    /// <summary>GM6's eight, in the order they were made (coins, a piece on the anvil, an ingredient, a brew, a shop's door; a sale, a recipe learnt, a potion from the pack), none of them a name there was.</summary>
    [Fact]
    public void TheTownsEightNames()
    {
        Assert.Equal(
            ["coins", "piece-laid", "ingredient-added", "potion-brewed", "shop-door", "item-sold", "recipe-learnt", "potion-uncorked"],
            [SoundNames.Coins, SoundNames.PieceLaid, SoundNames.IngredientAdded, SoundNames.PotionBrewed, SoundNames.ShopDoor,
                SoundNames.ItemSold, SoundNames.RecipeLearnt, SoundNames.PotionUncorked]);
        Assert.Equal(["coins", "piece-laid", "ingredient-added", "potion-brewed", "shop-door", "item-sold", "recipe-learnt", "potion-uncorked"], SoundNames.Towns);
        Assert.Equal("audio/effects/shop-door", SoundNames.PatchPath(SoundNames.ShopDoor));
    }

    /// <summary>All of them: GM1's eight in its design's order, then GM2's seven, GM3's five, GM6's eight and GM5's; no name twice.</summary>
    [Fact]
    public void AllIsEverySound()
    {
        Assert.Equal(
            ["ui-press", "ui-toggle", "ui-open", "ui-close", "game-saved", "game-opened", "ui-refused", "game-deleted",
             "race-chosen", "maker-choice", "maker-random", "point-spent", "level-up", "respec", "hero-confirmed",
             "weapon-equipped", "armor-equipped", "artifact-equipped", "item-unequipped", "item-forged",
             "coins", "piece-laid", "ingredient-added", "potion-brewed", "shop-door", "item-sold", "recipe-learnt", "potion-uncorked",
             "hit-blade", "hit-blunt", "hit-point", "hit-fist", "critical-hit", "blow-guarded", "miss", "bow-release", "guard", "evade", "fall", "potion-drunk",
             "flask-broken", "trap-laid", "trap-sprung", "trap-sprung-cord", "trap-sprung-rune", "trap-sprung-smoke", "battle-begun", "hero-turn", "step", "meditate", "flight", "victory", "defeat", "reaction-resonance",
             "reaction-melt", "reaction-steam", "reaction-topple", "reaction-wildfire", "reaction-electrocute", "reaction-flash-freeze", "reaction-purify",
             "reaction-devour", "reaction-overgrowth", "reaction-exsanguinate", "reaction-blood-harvest"],
            SoundNames.All);
        Assert.Equal(SoundNames.All.Count, SoundNames.All.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>
    /// GM5's thirty-seven for the battle, in the order the user was asked, the four of the second page beside those they go with, the last twelve the data's reactions; none is one of
    /// the interface's. Those the user wants to hear are among <see cref="SoundNames.All"/>.
    /// </summary>
    [Fact]
    public void TheBattlesThirtySeven()
    {
        Assert.Equal(
            ["hit-blade", "hit-blunt", "hit-point", "hit-fist", "critical-hit", "blow-guarded", "miss", "bow-release", "guard", "evade", "fall", "potion-drunk", "flask-broken", "trap-laid", "trap-sprung",
             "trap-sprung-cord", "trap-sprung-rune", "trap-sprung-smoke", "battle-begun", "hero-turn", "step", "meditate", "flight", "victory", "defeat"],
            SoundNames.Battle.Take(25));
        using var pack = PackFile.Open(Path.Combine(TestPaths.Packs, "data.pak"));
        const string reactions = "data/battle/reactions/";
        Assert.Equal(pack.Entries.Where(e => e.Path.StartsWith(reactions, StringComparison.Ordinal)).Select(e => SoundNames.Reaction(e.Path[reactions.Length..])).Order(StringComparer.Ordinal),
            SoundNames.Battle.Skip(25).Order(StringComparer.Ordinal));
        Assert.Equal((37, 37), (SoundNames.Battle.Distinct(StringComparer.Ordinal).Count(), SoundNames.Battle.Intersect(SoundNames.All).Count()));
        Assert.Empty(SoundNames.BattleSilent);
    }

    /// <summary>
    /// The map's and the weather's eighteen (GM4 step C9; Docs/Game/World.md, "How it works", C9), in the order the user was asked;
    /// none of them an action's sound, and the held ones those the data holds.
    /// </summary>
    [Fact]
    public void TheMapsEighteenNames()
    {
        Assert.Equal(
            ["travel-step", "travel-hoof", "boat-waves", "boat-swell", "boat-creak", "caravan-wheels", "caravan-goods", "rain", "rain-heavy", "rain-drop", "thunder",
             "wind", "wind-gale", "hail", "hail-grain", "destination-set", "arrival", "region-entered"],
            MapSoundNames.All);
        Assert.Equal(18, MapSoundNames.All.Except(SoundNames.All, StringComparer.Ordinal).Count());
        using var data = new VirtualFileSystem([Mount.Pack(Path.Combine(TestPaths.Packs, "audio.pak"))]);
        Assert.Equal(MapSoundNames.Held, MapSoundNames.All.Where(name => data.Load<EffectPatch>(SoundNames.PatchPath(name)).Held));
    }

    /// <summary>
    /// The committed <c>audio.pak</c> (GM1 step 4's, GM2 step 12's, GM3 step 17's, GM5 step D5's, GM6 step C7's and GM4 step C9's patches) holds
    /// a record at each name's patch path, and no other effect.
    /// </summary>
    [Fact]
    public void TheCommittedSoundPackHasAPatchForEachName()
    {
        using var pack = PackFile.Open(Path.Combine(TestPaths.Packs, "audio.pak"));
        var effects = pack.Entries.Where(e => e.Path.StartsWith("audio/effects/", StringComparison.Ordinal)).ToList();
        Assert.Equal(SoundNames.All.Concat(MapSoundNames.All).Select(SoundNames.PatchPath).Order(StringComparer.Ordinal), effects.Select(e => e.Path).Order(StringComparer.Ordinal));
        Assert.All(effects, e => Assert.True(e.IsRecord, e.Path));
    }
}
