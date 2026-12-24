using Statventure.Game.Sounds;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests.Sounds;

/// <summary>
/// The game's sounds' names: GM1's eight interface sounds (GM1-11, Q13; Docs/Game/Foundation.md, "The sounds"), final
/// since GM1 step 2, GM2's seven for the hero (Q38, GM2 step 12; Docs/Game/Hero.md, "How it works", step 12) and GM3's
/// five for the gear (Q13, Q151–Q155, GM3 step 17; Docs/Game/Arms.md, "How it works", step 17), GM6's five for the towns (GM6-2, step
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

    /// <summary>GM6's five, in the order of its candidates (coins, a piece on the anvil, an ingredient, a brew, a shop's door), none of them a name there was.</summary>
    [Fact]
    public void TheTownsSixNames()
    {
        Assert.Equal(
            ["coins", "piece-laid", "ingredient-added", "potion-brewed", "shop-door"],
            [SoundNames.Coins, SoundNames.PieceLaid, SoundNames.IngredientAdded, SoundNames.PotionBrewed, SoundNames.ShopDoor]);
        Assert.Equal(["coins", "piece-laid", "ingredient-added", "potion-brewed", "shop-door"], SoundNames.Towns);
        Assert.Equal("audio/effects/shop-door", SoundNames.PatchPath(SoundNames.ShopDoor));
    }

    /// <summary>All of them: GM1's eight in its design's order, then GM2's seven, GM3's five and GM6's five; no name twice.</summary>
    [Fact]
    public void AllIsEverySound()
    {
        Assert.Equal(
            ["ui-press", "ui-toggle", "ui-open", "ui-close", "game-saved", "game-opened", "ui-refused", "game-deleted",
             "race-chosen", "maker-choice", "maker-random", "point-spent", "level-up", "respec", "hero-confirmed",
             "weapon-equipped", "armor-equipped", "artifact-equipped", "item-unequipped", "item-forged",
             "coins", "piece-laid", "ingredient-added", "potion-brewed", "shop-door",
             "hit-blade", "hit-blunt", "hit-point", "hit-fist", "critical-hit", "miss", "bow-release", "guard", "evade", "fall", "potion-drunk",
             "flask-broken", "trap-laid", "trap-sprung", "battle-begun", "hero-turn", "step", "meditate", "flight", "victory", "defeat", "reaction-resonance",
             "reaction-melt", "reaction-steam", "reaction-topple", "reaction-wildfire", "reaction-electrocute", "reaction-flash-freeze", "reaction-purify",
             "reaction-devour", "reaction-overgrowth", "reaction-exsanguinate", "reaction-blood-harvest"],
            SoundNames.All);
        Assert.Equal(SoundNames.All.Count, SoundNames.All.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>
    /// GM5's thirty-three for the battle, in the order the user is asked, the last twelve the data's reactions; none is one of
    /// the interface's. Those the user wants to hear are among <see cref="SoundNames.All"/>.
    /// </summary>
    [Fact]
    public void TheBattlesThirtyThree()
    {
        Assert.Equal(
            ["hit-blade", "hit-blunt", "hit-point", "hit-fist", "critical-hit", "miss", "bow-release", "guard", "evade", "fall", "potion-drunk", "flask-broken", "trap-laid", "trap-sprung",
             "battle-begun", "hero-turn", "step", "meditate", "flight", "victory", "defeat"],
            SoundNames.Battle.Take(21));
        using var pack = PackFile.Open(Path.Combine(TestPaths.Packs, "data.pak"));
        const string reactions = "data/battle/reactions/";
        Assert.Equal(pack.Entries.Where(e => e.Path.StartsWith(reactions, StringComparison.Ordinal)).Select(e => SoundNames.Reaction(e.Path[reactions.Length..])).Order(StringComparer.Ordinal),
            SoundNames.Battle.Skip(21).Order(StringComparer.Ordinal));
        Assert.Equal((33, 33), (SoundNames.Battle.Distinct(StringComparer.Ordinal).Count(), SoundNames.Battle.Intersect(SoundNames.All).Count()));
        Assert.Empty(SoundNames.BattleSilent);
    }

    /// <summary>The committed <c>audio.pak</c> (GM1 step 4's, GM2 step 12's and GM3 step 17's patches) holds a record at each name's patch path, and no other effect.</summary>
    [Fact]
    public void TheCommittedSoundPackHasAPatchForEachName()
    {
        using var pack = PackFile.Open(Path.Combine(TestPaths.Packs, "audio.pak"));
        var effects = pack.Entries.Where(e => e.Path.StartsWith("audio/effects/", StringComparison.Ordinal)).ToList();
        Assert.Equal(SoundNames.All.Select(SoundNames.PatchPath).Order(StringComparer.Ordinal), effects.Select(e => e.Path).Order(StringComparer.Ordinal));
        Assert.All(effects, e => Assert.True(e.IsRecord, e.Path));
    }
}
